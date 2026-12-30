using System;
using System.Collections.Generic;
using TopXTop.Character;
using TopXTop.Combat;
using TopXTop.Difficulty;
using TopXTop.Enemy;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>일반 스폰 점유와 분리된 피버 무리를 대여하고 접촉 때 기존 처치 버스로 연결합니다.</summary>
    public sealed class FeverGlue : IDisposable
    {
        private readonly FeverBrick meter;
        private readonly EnemyPoolGlue pool;
        private readonly EnemyCatalogGlue catalog;
        private readonly EnemyDefeatedBus bus;
        private readonly EnemySpawnGlue spawner;
        private readonly CharacterAnimationGlue hunter;
        private readonly AttackTimingBrick timing;
        private readonly BattleCameraGlue world;
        private readonly FeverView view;
        private readonly Queue<EnemyGlue> line = new Queue<EnemyGlue>();
        private readonly List<(EnemyGlue enemy, int hit)> flying = new List<(EnemyGlue, int)>();
        private readonly List<EnemyId> kinds = new List<EnemyId>();
        private readonly BackgroundScrollGlue background;
        private readonly DashGhostTrailGlue ghosts;
        private int nextKind;
        private long startedAt;
        private long pausedMs;
        private Vector3 origin;
        private float cameraStart;
        private bool runningPose;

        /// <summary>함께 사용할 게임 Scope의 전투 서비스와 씬 표시 참조를 받습니다.</summary>
        public FeverGlue(FeverBrick meter, EnemyPoolGlue pool, EnemyCatalogGlue catalog,
            EnemyDefeatedBus bus, EnemySpawnGlue spawner, CharacterAnimationGlue hunter,
            AttackTimingBrick timing, BattleCameraGlue world, FeverView view,
            BackgroundScrollGlue background, DashGhostTrailGlue ghosts)
        {
            this.meter = meter;
            this.pool = pool;
            this.catalog = catalog;
            this.bus = bus;
            this.spawner = spawner;
            this.hunter = hunter;
            this.timing = timing;
            this.world = world;
            this.view = view;
            this.background = background;
            this.ghosts = ghosts;
            bus.Defeated += OnKill;
        }

        private void OnKill(EnemyId id, int xp, int gold, float x, float y)
        {
            meter.Charge();
        }

        internal void Configure(DifficultyConfig config)
        {
            kinds.Clear();
            foreach (var entry in config.Enemies)
            {
                for (int i = 0; i < entry.MaxSpawnCount; i++)
                {
                    kinds.Add(entry.Id);
                }
            }
        }

        // 피버 동안 멈춘 시각을 스폰·쿨타임·후딜 모두에 동일하게 적용합니다.
        internal long CombatTime(long nowMs) => (meter.Running ? startedAt : nowMs) - pausedMs;

        internal bool Advance(long nowMs, bool inCity, float seconds)
        {
            if (!inCity)
            {
                Stop(nowMs);
                return false;
            }

            meter.Advance(nowMs);
            if (meter.Ready && kinds.Count > 0)
            {
                meter.Begin(spawner.ActiveCount);
                startedAt = nowMs;
                origin = hunter.transform.position;
                cameraStart = world.WorldCamera.transform.position.x;
                ghosts.ClearTrail();
                spawner.TransferToFever(line);
                foreach (var enemy in line)
                {
                    Prepare(enemy);
                }
            }
            if (!meter.Running)
            {
                view.Render(meter.Fill, false, 0);
                return false;
            }

            float x = origin.x + meter.Distance;
            hunter.transform.position = new Vector3(x, origin.y, origin.z);
            var camera = world.WorldCamera.transform;
            var position = camera.position;
            position.x = Mathf.Max(world.MinimumCameraX, cameraStart + meter.Distance * .45f);
            camera.position = position;
            background.FollowCamera(world.Offset);

            while (meter.TryStrike())
            {
                if (line.Count == 0)
                {
                    RentNext();
                }
                HitOne();
            }

            float right = world.WorldCamera.ViewportToWorldPoint(new Vector3(1, .5f, 10)).x;
            while (meter.Hits + line.Count < meter.Total && Point(line.Count + meter.Hits + 1).x < right + .6f)
            {
                RentNext();
            }
            int index = meter.Hits;
            foreach (var enemy in line)
            {
                var goal = Point(++index);
                enemy.transform.position = Vector3.Lerp(enemy.transform.position, goal, Mathf.Clamp01(meter.Phase));
            }
            Animate(seconds);
            view.Render(meter.Fill, true, meter.Hits);
            if (meter.Finished)
            {
                Stop(nowMs);
                view.Render(0, false, 0);
            }
            return true;
        }

        private Vector3 Point(int hit) => origin + Vector3.right * (hit * meter.Spacing + .16f);

        private static void Prepare(EnemyGlue enemy)
        {
            enemy.FinishSpawnFade();
            enemy.ShowIdle();
            enemy.SetFeverBarHidden(true);
        }

        private void RentNext()
        {
            var enemy = pool.Rent(catalog.GetRequired(kinds[nextKind]));
            nextKind = (nextKind + 1) % kinds.Count;
            enemy.transform.SetParent(null, false);
            enemy.transform.position = Point(meter.Hits + line.Count + 1);
            enemy.gameObject.SetActive(true);
            Prepare(enemy);
            line.Enqueue(enemy);
        }

        private void HitOne()
        {
            var enemy = line.Dequeue();
            var point = Point(meter.Hits);
            var data = catalog.GetRequired(enemy.EnemyId);
            enemy.State.ChangeHp(-enemy.State.CurrentHp);
            flying.Add((enemy, meter.Hits));
            bus.Publish(data.Id, data.KillXp, data.KillGold, point.x, point.y);
        }

        private void Animate(float seconds)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var (enemy, hit) = flying[i];
                float age = (meter.Phase - hit) / 2.8f;
                if (age >= 1)
                {
                    Release(enemy);
                    flying.RemoveAt(i);
                    continue;
                }
                float direction = hit % 3 == 0 ? 2.4f : -1.2f;
                enemy.transform.position = Point(hit) + new Vector3(direction * age,
                    (.48f + .09f * (hit % 3)) * 4 * age * (1 - age), 0);
                enemy.transform.rotation = Quaternion.Euler(0, 0, -direction * age * 220);
            }

            float phase = meter.Phase - meter.Hits;
            bool recovery = meter.Hits > 0 && phase < .32f;
            int stage = (recovery ? meter.Hits - 1 : meter.Hits) % 3 + 1;
            int contact = timing.GetContactMs(stage);
            bool run = !recovery && (meter.Hits == meter.Total || phase < .60f);
            if (recovery)
            {
                hunter.ShowRecovery(stage, phase / .32f, contact);
            }
            else if (meter.Hits < meter.Total && phase >= .60f)
            {
                hunter.ShowWindup(stage, (phase - .60f) / .4f, contact);
            }
            else
            {
                if (!runningPose)
                {
                    hunter.FinishRecovery(true);
                }
            }

            runningPose = run;
            ghosts.Advance(0, seconds, hunter.Body, recovery);
            view.Flash(world.WorldCamera, Point(meter.Hits) + Vector3.up * .11f,
                meter.Hits == 0 ? 1 : phase * 1.7f, meter.Hits);
        }

        private void Release(EnemyGlue enemy)
        {
            if (enemy)
            {
                enemy.SetFeverBarHidden(false);
                pool.TryReturn(enemy);
            }
        }

        private void Stop(long nowMs)
        {
            if (meter.Running)
            {
                pausedMs += nowMs - startedAt;
                while (line.Count > 0)
                {
                    Release(line.Dequeue());
                }
                foreach (var item in flying)
                {
                    Release(item.enemy);
                }
                flying.Clear();
                ghosts.ClearTrail();
                runningPose = false;
                if (hunter)
                {
                    hunter.FinishRecovery(false);
                }
            }
            nextKind = 0;
            meter.Reset();
            if (view && view.gameObject.activeSelf)
            {
                view.Hide();
            }
        }

        /// <summary>Scope 종료 시 처치 구독과 전용 무리 대여를 해제합니다.</summary>
        public void Dispose()
        {
            bus.Defeated -= OnKill;
            Stop(startedAt);
        }
    }
}
