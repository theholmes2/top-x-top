using System;
using System.Collections.Generic;
using TopXTop.Character;
using TopXTop.Combat;
using TopXTop.Difficulty;
using TopXTop.Enemy;
using TopXTop.Skill;
using UnityEngine;
using VContainer.Unity;

namespace TopXTop.Simulation
{
    /// <summary>하나의 게임 시각으로 스폰 기회·대상 선택·공격·사망 반환을 순서대로 연결합니다.</summary>
    public sealed class SimulationTickGlue : IStartable, ITickable, IDisposable
    {
        private readonly SkillCatalog catalog;
        private readonly CombatActionBrick actions;
        private readonly List<(EnemyGlue Enemy, EnemyState Lease)> areaTargets =
            new List<(EnemyGlue, EnemyState)>();
        private SkillEntry reserved;
        private bool reservedAutomatically;
        private bool atHome;
        private bool returningHome;
        private readonly BattleCameraGlue world;

        private SkillEntry Selected => actions.Pending != null ? catalog[actions.Pending] :
            actions.Auto ? catalog.Basic : null;

        private long ReadyAt(SkillEntry entry, bool automatic)
        {
            long ready = entry.Use.NextUseAtMs;
            return automatic && ready > 0 ? AttackTimingBrick.AddTime(ready, actions.AutoDelayMs) : ready;
        }

        /// <summary>등장 순서·상한·반환을 관리하는 공통 스폰 담당입니다.</summary>
        private readonly EnemySpawnGlue spawner;

        /// <summary>스폰 성공 시각을 기준으로 정기 스폰의 다음 예약을 관리합니다.</summary>
        private readonly SpawnScheduleBrick spawnSchedule;

        private enum TransitionPhase
        {
            Combat,
            Retreating,
            BlackoutReady,
            Revealing,
            RevealFinished
        }

        /// <summary>화면에서 확정한 요청과 실제 적용 결과를 이어 주는 상태입니다.</summary>
        private readonly DifficultySelectionViewModel difficultySelection;

        /// <summary>퇴각·암전과 복귀 연출을 소유하는 씬 연결부입니다.</summary>
        private readonly DifficultyTransitionGlue difficultyTransition;

        /// <summary>조립 단계에서 모든 적 정의와 대조한 난이도 목록입니다.</summary>
        private readonly IReadOnlyDictionary<int, DifficultyConfig> difficulties;

        private TransitionPhase transitionPhase;
        private DifficultyConfig requestedDifficulty;
        private bool transitionInterrupted;

        /// <summary>취소된 퇴각이나 이전 밝아짐 신호가 새 전환을 진행시키지 않게 구분합니다.</summary>
        private int transitionGeneration;

        /// <summary>이 Scope 시작 시 적용할 난이도 정의입니다.</summary>
        private readonly DifficultyConfig startingDifficulty;

        /// <summary>적을 등장시킬 씬의 우측 지점입니다.</summary>
        private readonly Transform spawnPoint;

        /// <summary>스폰과 분리된 0번 전투 위치입니다.</summary>
        private readonly Transform frontPoint;

        /// <summary>난이도 전체 상한으로 칸 간격을 구할 뒤쪽 경계입니다.</summary>
        private readonly Transform backPoint;

        /// <summary>적 이동과 같은 프레임 거리를 받는 배경입니다.</summary>
        private readonly BackgroundScrollGlue background;

        /// <summary>배경과 이동 중인 적이 공유하는 초당 월드 이동 속도입니다.</summary>
        private readonly float moveSpeed;

        /// <summary>새 전방 대상의 달리기와 대시 구간을 결정합니다.</summary>
        private readonly ApproachBrick approach;

        /// <summary>대시 중인 자세를 표시하고 수명을 정리합니다.</summary>
        private readonly DashGhostTrailGlue ghosts;

        /// <summary>접근과 연속공격의 대상인 현재 대여입니다.</summary>
        private EnemyState frontLease;

        /// <summary>이번 대여의 첫 접근 구간입니다.</summary>
        private ApproachBrick.Plan approachPlan;

        /// <summary>새 대상에 접근을 시작한 뒤 흐른 이동 시간입니다.</summary>
        private double approachElapsed;


        /// <summary>이번 프레임에 대시 잔상을 남길지 표시합니다.</summary>
        private bool sampleDash;

        /// <summary>플레이어 실행 단위의 순수 공격 시간 상태입니다.</summary>
        private readonly AttackTimingBrick timing;

        /// <summary>공격 성공 시 직접 재생 요청을 받을 플레이어 외형입니다.</summary>
        private readonly CharacterAnimationGlue playerAnimation;

        /// <summary>확정된 실제 피해를 방송하는 현재 전투 Scope의 버스입니다.</summary>
        private readonly CombatHitBus hitBus;

        /// <summary>Unity 초 단위 게임 시각을 밀리초로 바꾸는 계수입니다.</summary>
        private const long MillisecondsPerSecond = 1000;

        /// <summary>마지막으로 Animator에 알린 배경 이동 상태입니다.</summary>
        private bool playerMoving;

        /// <summary>시작 중복과 시작 전 Tick을 방지하는 상태입니다.</summary>
        private bool started;

        /// <summary>Scope 종료 후 호출을 차단하는 상태입니다.</summary>
        private bool disposed;

        /// <summary>Root에서 조립한 서비스와 Inspector 참조를 받습니다.</summary>
        /// <param name="catalog">동일 캐릭터가 유지할 스킬 실행 객체입니다.</param>
        /// <param name="actions">Root에서 화면과 중앙 Tick에 함께 공급하는 전투 입력 상태입니다.</param>
        /// <param name="spawner">활성 적과 풀 반환을 관리하는 서비스입니다.</param>
        /// <param name="spawnSchedule">스폰 시도의 시간 간격을 판정하는 객체입니다.</param>
        /// <param name="startingDifficulty">시작 난이도 에셋입니다.</param>
        /// <param name="spawnPoint">등장 위치를 제공하는 씬 참조입니다.</param>
        /// <param name="hitBus">확정 피해 이벤트 버스입니다.</param>
        /// <param name="playerAnimation">플레이어 공격 모션을 재생하는 씬 참조입니다.</param>
        public SimulationTickGlue(
            SkillCatalog catalog,
            EnemySpawnGlue spawner,
            SpawnScheduleBrick spawnSchedule,
            DifficultyConfig startingDifficulty,
            Transform spawnPoint,
            CombatHitBus hitBus,
            CharacterAnimationGlue playerAnimation,
            Transform frontPoint,
            Transform backPoint,
            BackgroundScrollGlue background,
            float moveSpeed,
            AttackTimingBrick timing,
            CombatActionBrick actions,
            ApproachBrick approach = null,
            DashGhostTrailGlue ghosts = null,
            DifficultySelectionViewModel difficultySelection = null,
            DifficultyTransitionGlue difficultyTransition = null,
            IReadOnlyDictionary<int, DifficultyConfig> difficulties = null,
            BattleCameraGlue world = null)
        {
            this.world = world;
            if (world != null)
            {
                world.Initialize(playerAnimation.transform, frontPoint.position.x);
            }
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.actions = actions ?? throw new ArgumentNullException(nameof(actions));
            this.hitBus = hitBus ?? throw new ArgumentNullException(nameof(hitBus));
            this.playerAnimation = playerAnimation;
            this.frontPoint = frontPoint != null ? frontPoint : throw new ArgumentNullException(nameof(frontPoint));
            this.backPoint = backPoint != null ? backPoint : throw new ArgumentNullException(nameof(backPoint));
            this.background = background;
            this.moveSpeed = moveSpeed;
            this.approach = approach;
            this.ghosts = ghosts;
            this.timing = timing ?? throw new ArgumentNullException(nameof(timing));
            this.spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
            this.spawnSchedule = spawnSchedule ?? throw new ArgumentNullException(nameof(spawnSchedule));
            this.startingDifficulty = startingDifficulty != null
                ? startingDifficulty
                : throw new ArgumentNullException(nameof(startingDifficulty));
            this.spawnPoint = spawnPoint != null
                ? spawnPoint
                : throw new ArgumentNullException(nameof(spawnPoint));

            if ((difficultySelection != null) != (difficultyTransition != null) ||
                (difficultySelection != null) != (difficulties != null))
            {
                throw new ArgumentException("난이도 선택 모델, 전환 연출, 난이도 목록을 함께 연결해야 합니다.");
            }

            this.difficultySelection = difficultySelection;
            this.difficultyTransition = difficultyTransition;
            this.difficulties = difficulties;
            if (difficultyTransition != null)
            {
                difficultyTransition.Interrupted += OnTransitionInterrupted;
            }
        }

        /// <summary>VContainer 시작 시 난이도를 설정하고 즉시 한 번의 스폰·공격 기회를 처리합니다.</summary>
        public void Start()
        {
            if (disposed || started)
            {
                return;
            }

            spawner.Configure(startingDifficulty, frontPoint.position.x, backPoint.position.x);
            started = true;
            TickAt(ReadGameTimeMs());
        }

        /// <summary>중앙 PlayerLoop에서 동일한 게임 시각을 읽어 프레임 처리를 요청합니다.</summary>
        public void Tick()
        {
            TickAt(ReadGameTimeMs(), Time.deltaTime);
        }

        /// <summary>공급한 게임 시각으로 이동과 스폰을 진행하고 예약한 기본공격을 최대 한 번 확정합니다.</summary>
        /// <param name="nowMs">timeScale·일시정지 영향을 받는 게임 시각 밀리초입니다. 서버 UTC가 아닙니다.</param>
        /// <param name="deltaSeconds">이번 프레임의 게임 시간 간격입니다.</param>
        public void TickAt(long nowMs, float deltaSeconds = 0f)
        {
            if (nowMs < 0 || deltaSeconds < 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "게임 시각과 프레임 시간은 유한한 0 이상이어야 합니다.");
            }

            if (disposed || !started || spawner.IsDisposed || spawnPoint == null)
            {
                return;
            }

            if (AdvanceDifficultyTransition(nowMs) || atHome)
            {
                actions.UpdateWindow(nowMs, false);
                return;
            }

            actions.UpdateWindow(nowMs, true);
            bool manualReplacement = actions.Pending != null;
            bool autoDisabled = reservedAutomatically && !actions.Auto;
            if (!timing.Started && reserved != null && (manualReplacement || autoDisabled))
            {
                CancelStrike();
            }
            bool wasRecovering = timing.RecoveryStage != 0;
            bool recovering = UpdateRecovery(nowMs);
            double availableMovementSeconds = timing.GetMovementSeconds(nowMs, deltaSeconds);
            EnemyGlue leading = spawner.GetFirstLivingEnemy();
            SetFrontLease(leading);

            float distance = GetMovementDistance(leading, nowMs, availableMovementSeconds);
            float travelled;
            if (world != null)
            {
                travelled = world.Walk(distance);
                spawner.AdvanceMovement(0f, nowMs, deltaSeconds);
                if (world.Advance(deltaSeconds, moveSpeed, background) && transitionPhase == TransitionPhase.Combat)
                {
                    difficultySelection.Select(DifficultySelectionViewModel.HomeId);
                    difficultySelection.Confirm();
                    AdvanceDifficultyTransition(nowMs);
                    return;
                }
            }
            else
            {
                travelled = spawner.AdvanceMovement(distance, nowMs, deltaSeconds);
            }
            if (world == null && travelled > 0f && background != null)
            {
                background.Advance(travelled);
            }

            bool moving = travelled > 0f;
            if (playerMoving != moving)
            {
                playerMoving = moving;
                if (playerAnimation != null)
                {
                    try
                    {
                        playerAnimation.SetMoving(moving);
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                    }
                }
            }

            bool spawnedBeforeStrike = TrySpawnIfReady(nowMs, out EnemyGlue spawned);
            if (spawnedBeforeStrike && leading == null)
            {
                SetFrontLease(spawned);
            }

            int activeBeforeStrike = spawner.ActiveCount;
            bool compressedWindup = !recovering && AdvanceStrike(nowMs);
            if (wasRecovering && !recovering && !timing.HasWindup && timing.RecoveryStage == 0 && playerAnimation)
            {
                playerAnimation.FinishRecovery(moving);
            }
            if (!spawnedBeforeStrike && spawner.ActiveCount < activeBeforeStrike)
            {
                // 타격으로 지금 생긴 빈자리도 같은 Tick의 정기 스폰 또는 전멸 보충에 사용합니다.
                TrySpawnIfReady(nowMs, out _);
            }

            bool leaveGhost = compressedWindup || (sampleDash && travelled > 0f);
            SpriteRenderer ghostSource = leaveGhost && playerAnimation != null ? playerAnimation.Body : null;
            ghosts?.Advance(world == null ? travelled : 0f, deltaSeconds, ghostSource, compressedWindup, travelled <= 0f);
        }

        /// <summary>전환 신호를 먼저 소비합니다. 퇴각·암전 적용 Tick에서는 일반 전투를 건너뜁니다.</summary>
        private bool AdvanceDifficultyTransition(long nowMs)
        {
            if (difficultySelection == null)
            {
                return false;
            }

            try
            {
                if (transitionInterrupted)
                {
                    CancelDifficultyTransition();
                    return true;
                }

                switch (transitionPhase)
                {
                    case TransitionPhase.Retreating:
                        return true;
                    case TransitionPhase.BlackoutReady:
                        ApplyBlackout(nowMs);
                        return true;
                    case TransitionPhase.Revealing:
                        return false;
                    case TransitionPhase.RevealFinished:
                        transitionPhase = TransitionPhase.Combat;
                        difficultySelection.FinishTransition();
                        return false;
                }

                if (!difficultySelection.TryBeginRetreat(out int id))
                {
                    return false;
                }

                returningHome = id == DifficultySelectionViewModel.HomeId;
                if ((!returningHome && (!difficulties.TryGetValue(id, out requestedDifficulty) || requestedDifficulty == null)) ||
                    difficultyTransition == null || !difficultyTransition.isActiveAndEnabled)
                {
                    throw new InvalidOperationException($"난이도 {id}의 설정과 활성 전환 연출을 확인해야 합니다.");
                }

                // 이전 대여의 예약과 자세만 정리합니다. 기본공격의 다음 사용 가능 시각은 유지합니다.
                actions.UpdateWindow(nowMs, false);
                CancelStrike(true);
                SetFrontLease(null);
                playerMoving = false;
                ghosts?.ClearTrail();
                transitionPhase = TransitionPhase.Retreating;
                int generation = ++transitionGeneration;
                difficultyTransition.BeginRetreat(playerAnimation, () =>
                {
                    if (generation == transitionGeneration && transitionPhase == TransitionPhase.Retreating)
                    {
                        transitionPhase = TransitionPhase.BlackoutReady;
                    }
                }, returningHome);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                CancelDifficultyTransition();
                return true;
            }
        }

        private void ApplyBlackout(long nowMs)
        {
            int id = returningHome ? DifficultySelectionViewModel.HomeId : requestedDifficulty.DifficultyId;
            world?.ResetRun(background);
            atHome = returningHome;
            if (atHome)
            {
                spawner.ReturnAllLeases();
            }
            else
            {
                spawner.SwitchDifficulty(requestedDifficulty, frontPoint.position.x, backPoint.position.x);
            }
            // 실제 전투의 난이도는 이 시점부터 바뀝니다. 이후 표시 또는 대여 오류에도 같은 값을 유지합니다.
            difficultySelection.MarkApplied(id);
            if (disposed)
            {
                return;
            }

            EnemyGlue first = null;
            if (!atHome && !TrySpawnIfReady(nowMs, out first))
            {
                throw new InvalidOperationException($"난이도 {id}의 빈 전투 줄에 첫 적을 스폰할 수 없습니다.");
            }

            SetFrontLease(first);
            requestedDifficulty = null;
            transitionPhase = TransitionPhase.Revealing;
            int generation = transitionGeneration;
            difficultyTransition.BeginReveal(id, () =>
            {
                if (generation == transitionGeneration && transitionPhase == TransitionPhase.Revealing)
                {
                    transitionPhase = TransitionPhase.RevealFinished;
                }
            }, atHome ? playerAnimation : null);
        }

        private void OnTransitionInterrupted()
        {
            transitionInterrupted = !disposed && transitionPhase != TransitionPhase.Combat;
        }

        private void CancelDifficultyTransition()
        {
            transitionGeneration++;
            transitionInterrupted = false;
            requestedDifficulty = null;
            transitionPhase = TransitionPhase.Combat;
            try
            {
                if (difficultyTransition != null)
                {
                    difficultyTransition.CancelTransition();
                }
            }
            finally
            {
                difficultySelection?.CancelTransition();
            }
        }

        /// <summary>전멸 또는 정기 예약 도래 시 한 마리를 시도하고, 성공한 경우만 다음 예약을 확정합니다.</summary>
        private bool TrySpawnIfReady(long nowMs, out EnemyGlue spawned)
        {
            spawned = null;
            if (spawner.IsDisposed || (spawner.ActiveCount > 0 && !spawnSchedule.IsDue(nowMs)))
            {
                return false;
            }

            Vector3 spawn = spawnPoint.position;
            if (world != null)
            {
                spawn.x += world.Offset;
                spawn.x = Mathf.Max(spawn.x, world.HunterX + world.Reach);
            }
            if (!spawner.TrySpawnNext(spawn, out spawned))
            {
                return false;
            }

            spawnSchedule.ConfirmSpawn(nowMs);
            return true;
        }

        /// <summary>순수 시간 판정 결과를 후딜 자세 또는 Idle로 표시합니다.</summary>
        private bool UpdateRecovery(long nowMs)
        {
            int stage = timing.RecoveryStage;
            bool recovering = timing.AdvanceRecovery(nowMs, out float progress);
            if (recovering)
            {
                ShowAttack(stage, progress, true);
            }
            return recovering;
        }

        private bool AdvanceStrike(long nowMs)
        {
            var target = spawner.GetFirstLivingEnemy();
            var skill = reserved ?? Selected;
            if (!target || skill == null || !ReferenceEquals(target.State, frontLease) ||
                !skill.Use.ValidTarget(frontLease))
            {
                if (reserved != null)
                {
                    CancelStrike();
                }
                return false;
            }

            bool inRange = InRange(target, skill);
            if (reserved == null && inRange)
            {
                long ready = ReadyAt(skill, actions.Pending == null);
                long start = timing.NextStart(nowMs, ready);
                ReserveStrike(skill, start, timing.GetStationaryStrikeAt(nowMs, ready));
            }
            if (reserved == null)
            {
                return false;
            }

            bool contactDue = timing.IsStrikeDue(nowMs);
            bool canShowDashSlash = sampleDash && approach.CanStartSlash(approachPlan, approachElapsed);
            if (contactDue && !inRange)
            {
                CancelStrike();
                return false;
            }

            bool showWindup = timing.AdvanceWindup(nowMs, inRange || canShowDashSlash, out float progress, out bool compressed);
            if (!timing.Started && (showWindup || contactDue) && !StartCast(nowMs))
            {
                CancelStrike();
                return false;
            }
            if (contactDue)
            {
                CommitStrike(target, nowMs);
            }
            else if (showWindup)
            {
                ShowAttack(timing.NextAttack, progress, false);
            }
            return compressed;
        }

        /// <summary>시작 가능 여부를 확인한 뒤 접촉 시각만 예약합니다. 실제 동작 전에는 쿨타임을 쓰지 않습니다.</summary>
        private bool ReserveStrike(SkillEntry entry, long start, long contact)
        {
            if (!entry.Use.CanUse(start, frontLease))
            {
                return false;
            }
            reservedAutomatically = actions.Pending == null;
            reserved = entry;
            timing.Reserve(contact);
            actions.Consume(entry.Id);
            return true;
        }

        /// <summary>대시에 진입하거나 선딜을 시작할 때 한 번만 쿨타임을 소비합니다.</summary>
        private bool StartCast(long now)
        {
            if (!reserved.Use.TryStart(now, frontLease))
            {
                return false;
            }
            timing.MarkStarted();
            return true;
        }

        /// <summary>Unity 표시 실패를 보고하면서 이미 유효한 게임 판정은 계속합니다.</summary>
        private void ShowAttack(int stage, float progress, bool recovery)
        {
            if (playerAnimation == null)
            {
                return;
            }

            try
            {
                int contactMs = timing.GetContactMs(stage);
                if (recovery)
                {
                    playerAnimation.ShowRecovery(stage, progress, contactMs);
                }
                else
                {
                    playerAnimation.ShowWindup(stage, progress, contactMs);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

        /// <summary>예약 취소 또는 후딜 완료의 기본 자세를 안전하게 표시합니다.</summary>
        private void ResetPlayerPose()
        {
            try
            {
                if (playerAnimation != null)
                {
                    playerAnimation.ResetToIdle();
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

        /// <summary>접촉 자세·스킬·후딜·피격 통지·사망 정리를 동일 Tick에서 연결합니다.</summary>
        private void CommitStrike(EnemyGlue target, long nowMs)
        {
            int stage = timing.NextAttack;
            SkillEntry cast = reserved;
            if (!timing.Started || !ReferenceEquals(target.State, frontLease) || !cast.Use.ValidTarget(frontLease))
            {
                CancelStrike();
                return;
            }

            ShowAttack(stage, 0f, true);
            float origin = world == null ? frontPoint.position.x - cast.CastRange : world.HunterX;
            spawner.CollectTargets(target, origin, cast, areaTargets);
            foreach (var entry in areaTargets)
            {
                if (!entry.Enemy || !ReferenceEquals(entry.Enemy.State, entry.Lease) || !entry.Lease.IsAlive)
                {
                    continue;
                }
                try
                {
                    entry.Enemy.FinishSpawnFade();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
                if (cast.Use.ApplyHit(entry.Lease, out int damage))
                {
                    PublishHit(entry.Enemy, entry.Lease, damage, nowMs);
                }
            }
            areaTargets.Clear();
            timing.ConfirmHit(nowMs);
            reserved = null;
            reservedAutomatically = false;
        }

        private void PublishHit(EnemyGlue target, EnemyState state, int appliedDamage, long nowMs)
        {
            try
            {
                if (appliedDamage > 0)
                {
                    hitBus.Publish(state, appliedDamage);
                }
            }
            finally
            {
                if (!state.IsAlive)
                {
                    spawner.TryBeginDeath(target, state, nowMs);
                }
            }
        }

        /// <summary>미확정 예약만 취소하고 표시한 선딜을 해제합니다.</summary>
        private void CancelStrike(bool resetPose = false)
        {
            if (resetPose || timing.HasWindup)
            {
                ResetPlayerPose();
            }

            timing.Cancel();
            reservedAutomatically = false;
            reserved = null;
        }

        /// <summary>State 동일성이 바뀌면 이전 예약과 연계를 초기화합니다.</summary>
        private void SetFrontLease(EnemyGlue leading)
        {
            EnemyState lease = leading == null ? null : leading.State;
            if (ReferenceEquals(frontLease, lease))
            {
                return;
            }

            CancelStrike();
            frontLease = lease;
            timing.ChangeTarget();
            approachElapsed = 0d;
            ghosts?.ResetSampling();
            approachPlan = default;
        }

        /// <summary>월드 전투에서는 전방 시전 거리 안에 있으면 true, 고정 위치 검사에서는 앞칸 대상이 일치하면 true이며 나머지는 false입니다.</summary>
        private bool InRange(EnemyGlue target, SkillEntry entry)
        {
            if (world == null)
            {
                return spawner.GetCombatTarget() == target;
            }
            return ApproachBrick.InReach(target.transform.position.x - world.HunterX, entry.CastRange);
        }

        /// <summary>남은 전방 거리에서 걷기와 대시를 구분하고 시전 중에는 기존 계획을 유지합니다.</summary>
        private float GetMovementDistance(EnemyGlue leading, long nowMs, double seconds)
        {
            sampleDash = false;
            if (!leading || seconds <= 0 || !catalog.Basic.Use.ValidTarget(leading.State))
            {
                return 0;
            }
            var skill = reserved ?? Selected;
            var reach = skill ?? catalog.Basic;
            if (InRange(leading, reach))
            {
                return 0;
            }
            double remaining = world == null
                ? Math.Max(0, leading.transform.position.x - frontPoint.position.x)
                : ApproachBrick.Remaining(leading.transform.position.x - world.HunterX, reach.CastRange);

            // 달리는 동안 입력·토글이 바뀌면 현재 거리에서 대시 진입 지점을 다시 계산합니다.
            if (!timing.Started)
            {
                bool canDash = actions.Dash && skill == catalog.Basic && approach != null;
                if (!canDash)
                {
                    return (float)ApproachBrick.Step(remaining, moveSpeed, seconds);
                }

                decimal frameStart = Math.Max(timing.RecoveryUntilMs, nowMs - (decimal)(seconds * MillisecondsPerSecond));
                long ready = ReadyAt(skill, actions.Pending == null);
                double wait = (double)Math.Max(0m, ready - frameStart) / MillisecondsPerSecond;
                approachPlan = approach.Create(remaining, wait);
                approachElapsed = 0;
                if (approachPlan.DashSeconds <= 0 || seconds <= approachPlan.RunSeconds || nowMs < ready)
                {
                    return (float)ApproachBrick.Step(remaining, moveSpeed, seconds);
                }

                long start = AttackTimingBrick.GetDashStrikeAt(nowMs, ready, frameStart, approachPlan.RunSeconds);
                long contact = AttackTimingBrick.GetDashStrikeAt(nowMs, ready, frameStart, approachPlan.ArrivalSeconds);
                if (!ReserveStrike(skill, start, contact) || !StartCast(start))
                {
                    CancelStrike();
                    return 0;
                }
            }
            if (approachPlan.DashSeconds <= 0)
            {
                return 0;
            }
            double distance = approach.Step(approachPlan, approachElapsed, seconds, remaining);
            approachElapsed += seconds;
            sampleDash = true;
            return (float)distance;
        }

        /// <summary>Scope 종료 시 중앙 처리만 중단합니다. 풀·스폰은 컨테이너가 각각 정리합니다.</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            actions.UpdateWindow(0, false);
            if (!ReferenceEquals(difficultyTransition, null))
            {
                difficultyTransition.Interrupted -= OnTransitionInterrupted;
            }

            CancelDifficultyTransition();
            CancelStrike();
            frontLease = null;
        }

        /// <summary>스폰과 공격이 공유하는 Unity 게임 시각을 밀리초로 읽습니다.</summary>
        private static long ReadGameTimeMs()
        {
            return (long)(Time.timeAsDouble * MillisecondsPerSecond);
        }
    }
}
