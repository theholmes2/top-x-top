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
        /// <summary>대상이 바뀌어도 유지할 플레이어 기본공격 실행 상태입니다.</summary>
        private readonly SkillUseBrick basicAttack;
        private readonly CombatActionViewModel actions;
        private readonly List<(EnemyGlue Enemy, EnemyState Lease)> areaTargets =
            new List<(EnemyGlue, EnemyState)>();
        private string currentId;
        private bool reservedAutomatically;
        private long lastTickMs;
        private SkillUseBrick CurrentSkill => currentId == null ? basicAttack : actions.Skills[currentId];
        private bool InputAllowed => started && !disposed && !atHome &&
            (transitionPhase == TransitionPhase.Combat || transitionPhase == TransitionPhase.Revealing);
        private bool atHome;
        private bool returningHome;
        private readonly BattleCameraGlue world;

        private bool AcceptInput(string id)
        {
            if (!InputAllowed || !actions.Skills.TryGetValue(id, out var skill))
            {
                return false;
            }

            long nextAction = Math.Max(lastTickMs, timing.RecoveryUntilMs);
            if (timing.HasWindup)
            {
                nextAction = AttackTimingBrick.AddTime(timing.ReservedAtMs, timing.RecoveryDurationMs);
            }
            if (nextAction - lastTickMs > actions.BufferMs ||
                skill.NextUseAtMs > AttackTimingBrick.AddTime(nextAction, timing.ContactMs))
            {
                return false;
            }

            if (timing.HasReservation && !timing.HasWindup)
            {
                CancelStrike();
            }
            if (!timing.HasWindup && id == CombatActionViewModel.Basic && actions.Dash && !sampleDash)
            {
                approachPending = true;
                approachElapsed = 0;
            }
            return true;
        }

        private bool ChooseSkill()
        {
            if (actions == null)
            {
                return true;
            }
            string id = actions.Pending;
            reservedAutomatically = id == null;
            if (reservedAutomatically && !actions.Auto)
            {
                return false;
            }
            currentId = id ?? CombatActionViewModel.Basic;
            return true;
        }

        private long ReadyAt()
        {
            long ready = CurrentSkill.NextUseAtMs;
            return reservedAutomatically && ready > 0
                ? AttackTimingBrick.AddTime(ready, actions.AutoDelayMs) : ready;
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

        /// <summary>현재 대상에 대한 달리기·대시 계획을 계산해야 하는지 표시합니다.</summary>
        private bool approachPending;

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
        /// <param name="basicAttack">동일 캐릭터가 유지할 스킬 실행 객체입니다.</param>
        /// <param name="spawner">활성 적과 풀 반환을 관리하는 서비스입니다.</param>
        /// <param name="spawnSchedule">스폰 시도의 시간 간격을 판정하는 객체입니다.</param>
        /// <param name="startingDifficulty">시작 난이도 에셋입니다.</param>
        /// <param name="spawnPoint">등장 위치를 제공하는 씬 참조입니다.</param>
        /// <param name="hitBus">확정 피해 이벤트 버스입니다.</param>
        /// <param name="playerAnimation">플레이어 공격 모션을 재생하는 씬 참조입니다.</param>
        public SimulationTickGlue(
            SkillUseBrick basicAttack,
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
            ApproachBrick approach = null,
            DashGhostTrailGlue ghosts = null,
            DifficultySelectionViewModel difficultySelection = null,
            DifficultyTransitionGlue difficultyTransition = null,
            IReadOnlyDictionary<int, DifficultyConfig> difficulties = null,
            CombatActionViewModel actions = null, BattleCameraGlue world = null)
        {
            this.world = world;
            if (world != null)
            {
                world.Initialize(playerAnimation.transform, frontPoint.position.x);
            }
            this.actions = actions;
            if (actions != null)
            {
                actions.Accept = AcceptInput;
            }
            this.hitBus = hitBus ?? throw new ArgumentNullException(nameof(hitBus));
            this.playerAnimation = playerAnimation;
            this.frontPoint = frontPoint != null ? frontPoint : throw new ArgumentNullException(nameof(frontPoint));
            this.backPoint = backPoint != null ? backPoint : throw new ArgumentNullException(nameof(backPoint));
            this.background = background;
            this.moveSpeed = moveSpeed;
            this.approach = approach;
            this.ghosts = ghosts;
            this.timing = timing ?? throw new ArgumentNullException(nameof(timing));
            this.basicAttack = basicAttack ?? throw new ArgumentNullException(nameof(basicAttack));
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

            lastTickMs = nowMs;
            if (reservedAutomatically && actions != null && !actions.Auto && !timing.HasWindup)
            {
                CancelStrike();
            }

            if (AdvanceDifficultyTransition(nowMs))
            {
                return;
            }

            if (atHome)
            {
                return;
            }
            bool recovering = UpdateRecovery(nowMs);
            double availableMovementSeconds = timing.GetMovementSeconds(nowMs, deltaSeconds);
            EnemyGlue leading = spawner.GetFirstLivingEnemy();
            SetFrontLease(leading);

            float distance = CanUseAreaInPlace(leading) ? 0f :
                GetMovementDistance(leading, nowMs, availableMovementSeconds);
            float travelled;
            if (world != null)
            {
                travelled = world.Walk(Mathf.Min(distance, Remaining(leading)));
                spawner.AdvanceMovement(0f, nowMs, deltaSeconds);
                if (world.Advance(deltaSeconds, moveSpeed, background) && transitionPhase == TransitionPhase.Combat)
                {
                    difficultySelection.Select(0);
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

                returningHome = id == 0;
                if ((!returningHome && (!difficulties.TryGetValue(id, out requestedDifficulty) || requestedDifficulty == null)) ||
                    difficultyTransition == null || !difficultyTransition.isActiveAndEnabled)
                {
                    throw new InvalidOperationException($"난이도 {id}의 설정과 활성 전환 연출을 확인해야 합니다.");
                }

                // 이전 대여의 예약과 자세만 정리합니다. 기본공격의 다음 사용 가능 시각은 유지합니다.
                actions?.Clear();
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
            int id = returningHome ? 0 : requestedDifficulty.DifficultyId;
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
            else if (stage != 0 && actions?.Pending == null)
            {
                ResetPlayerPose();
            }

            return recovering;
        }

        /// <summary>현재 앞칸과 스킬 유효성을 확인해 예약을 표시하거나 한 번 확정합니다.</summary>
        private bool AdvanceStrike(long nowMs)
        {
            var leading = spawner.GetFirstLivingEnemy();
            EnemyGlue target = CanUseAreaInPlace(leading) ? leading : ContactTarget();
            if (!timing.HasReservation && target != null && ChooseSkill())
            {
                long contact = timing.GetStationaryStrikeAt(nowMs, ReadyAt());
                if (actions != null)
                {
                    contact = Math.Max(contact, AttackTimingBrick.AddTime(nowMs, timing.ContactMs));
                }
                ReserveStrike(contact);
            }

            if (timing.IsStrikeDue(nowMs))
            {
                if (target == null || !ReferenceEquals(target.State, frontLease) ||
                    !CurrentSkill.CanUse(nowMs, frontLease))
                {
                    CancelStrike();
                    return false;
                }

                CommitStrike(target, nowMs);
                return false;
            }

            bool canStart = target != null ||
                (sampleDash && approach.CanStartSlash(approachPlan, approachElapsed));
            if (timing.AdvanceWindup(nowMs, canStart, out float progress, out bool compressed))
            {
                ShowAttack(timing.NextAttack, progress, false);
                return compressed;
            }

            return false;
        }

        /// <summary>피해 없는 사용 검사에 통과한 시각만 예약합니다.</summary>
        private void ReserveStrike(long atMs)
        {
            if (CurrentSkill.CanUse(atMs, frontLease))
            {
                timing.Reserve(atMs);
                if (actions != null && !reservedAutomatically)
                {
                    actions.Clear();
                }
            }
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
            EnemyState state = frontLease;
            try
            {
                target.FinishSpawnFade();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            areaTargets.Clear();
            float range = actions != null && currentId != null ? actions.Ranges[currentId] : 0;
            if (range > 0 && world != null)
            {
                spawner.CollectForwardTargets(world.HunterX, range, areaTargets);
            }
            ShowAttack(stage, 0f, true);

            if (!CurrentSkill.TryUse(nowMs, state, out int appliedDamage))
            {
                CancelStrike(true);
                return;
            }

            SkillUseBrick cast = CurrentSkill;
            timing.ConfirmHit(nowMs);
            reservedAutomatically = false;
            currentId = null;
            PublishHit(target, state, appliedDamage, nowMs);
            foreach (var extra in areaTargets)
            {
                if (ReferenceEquals(extra.Lease, state) || !extra.Enemy ||
                    !ReferenceEquals(extra.Enemy.State, extra.Lease) || !extra.Lease.IsAlive)
                {
                    continue;
                }
                try
                {
                    extra.Enemy.FinishSpawnFade();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
                if (cast.ApplyAdditionalTarget(extra.Lease, out int damage))
                {
                    PublishHit(extra.Enemy, extra.Lease, damage, nowMs);
                }
            }
            areaTargets.Clear();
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
            currentId = null;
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
            approachPending = lease != null;
        }

        private bool CanUseAreaInPlace(EnemyGlue enemy)
        {
            string id = timing.HasReservation ? currentId : actions?.Pending;
            if (!enemy || world == null || id == null || actions.Ranges[id] <= 0)
            {
                return false;
            }
            float distance = enemy.transform.position.x - world.HunterX;
            return distance >= 0 && distance <= actions.Ranges[id];
        }

        private float Remaining(EnemyGlue enemy)
        {
            if (!enemy)
            {
                return 0f;
            }
            float contact = world == null ? frontPoint.position.x : world.HunterX + world.Reach;
            return Mathf.Max(0, enemy.transform.position.x - contact);
        }

        private EnemyGlue ContactTarget()
        {
            if (world == null)
            {
                return spawner.GetCombatTarget();
            }
            var enemy = spawner.GetFirstLivingEnemy();
            return enemy && Remaining(enemy) <= .0001f ? enemy : null;
        }

        /// <summary>실제 거리와 접근 계획을 읽어 이번 프레임의 이동만 적용합니다.</summary>
        private float GetMovementDistance(EnemyGlue leading, long nowMs, double availableMovementSeconds)
        {
            sampleDash = false;
            if (availableMovementSeconds <= 0d || (timing.HasWindup && ContactTarget() != null))
            {
                return 0f;
            }

            float remaining = Remaining(leading);
            if (approachPending)
            {
                approachPending = false;
                // 이번 Tick에서 후딜이 끝난 뒤 실제로 움직일 수 있는 구간의 시작입니다.
                decimal planStartMs = Math.Max(timing.RecoveryUntilMs,
                    nowMs - (decimal)(availableMovementSeconds * MillisecondsPerSecond));
                bool maySlash = ChooseSkill() && (currentId == null || currentId == CombatActionViewModel.Basic);
                long nextUseAtMs = maySlash ? ReadyAt() : basicAttack.NextUseAtMs;
                double remainingCooldownSeconds = (double)Math.Max(0m, nextUseAtMs - planStartMs) / MillisecondsPerSecond;
                approachPlan = approach == null || actions?.Dash == false || !maySlash ? default : approach.Create(remaining, remainingCooldownSeconds);
                if (maySlash && approachPlan.DashSeconds > 0d)
                {
                    long strikeAtMs = AttackTimingBrick.GetDashStrikeAt(
                        nowMs, nextUseAtMs, planStartMs, approachPlan.ArrivalSeconds);
                    ReserveStrike(strikeAtMs);
                }
            }

            if (actions?.Dash == false && approachPlan.DashSeconds > 0d)
            {
                approachPlan = default;
                if (!timing.HasWindup && timing.HasReservation)
                {
                    // 달리기로 바뀌면 기존 대시 도착 예약을 접촉 위치에서 새로 잡습니다.
                    string manual = reservedAutomatically ? null : currentId;
                    CancelStrike();
                    if (manual != null)
                    {
                        actions.Press(manual);
                    }
                }
            }
            if (remaining > 0f && approachPlan.DashSeconds > 0d && approachElapsed < approachPlan.ArrivalSeconds)
            {
                double before = approachElapsed;
                approachElapsed += availableMovementSeconds;
                sampleDash = approachElapsed > approachPlan.RunSeconds && approachElapsed < approachPlan.ArrivalSeconds;
                if (approachElapsed >= approachPlan.ArrivalSeconds)
                {
                    return remaining;
                }

                return (float)(approach.DistanceAt(approachPlan, approachElapsed) - approach.DistanceAt(approachPlan, before));
            }

            return (float)(moveSpeed * availableMovementSeconds);
        }

        /// <summary>Scope 종료 시 중앙 처리만 중단합니다. 풀·스폰은 컨테이너가 각각 정리합니다.</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (actions != null)
            {
                actions.Accept = null;
                actions.Clear();
            }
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
