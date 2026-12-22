using System;
using System.Collections.Generic;
using TopXTop.Character;
using TopXTop.Combat;
using TopXTop.Difficulty;
using TopXTop.Enemy;
using TopXTop.Player;
using TopXTop.Skill;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TopXTop.Simulation
{
    /// <summary>현재 한 게임 Scope에서 플레이어·기본공격·풀·스폰·중앙 Tick을 조립합니다.</summary>
    public sealed class CombatCompositionRoot : LifetimeScope
    {
        /// <summary>플레이어 생성에 사용할 기본 능력치 정의입니다.</summary>
        [SerializeField]
        private PlayerStatsConfig playerConfig;

        /// <summary>네 종류의 검과 강화 계수 정의입니다.</summary>
        [SerializeField] private WeaponCatalogConfig weaponConfig;
        /// <summary>인벤토리 선택 및 장착·강화 화면입니다.</summary>
        [SerializeField] private WeaponInventoryView weaponView;

        /// <summary>현재 회차에 적용할 성장 수치입니다.</summary>
        [SerializeField] private PlayerGrowthConfig growthConfig;

        /// <summary>성장 상태를 표시하고 입력을 받는 도시 HUD입니다.</summary>
        [SerializeField] private PlayerGrowthView growthView;

        /// <summary>확정 피해와 레벨 증가를 표시하는 씬 HUD입니다.</summary>
        [SerializeField] private CombatPopupGlue combatPopups;

        /// <summary>게임을 시작할 난이도와 등장 프리팹·상한 정의입니다.</summary>
        [SerializeField]
        private DifficultyConfig startingDifficulty;

        /// <summary>우측 상단 선택기에 표시할 난이도 에셋입니다. 각 에셋의 ID로 조회합니다.</summary>
        [SerializeField]
        private DifficultyConfig[] selectableDifficulties = Array.Empty<DifficultyConfig>();

        /// <summary>난이도 선택 목록과 확정 버튼을 표시하는 씬 View입니다.</summary>
        [SerializeField]
        private DifficultySelectionView difficultyView;

        /// <summary>플레이어 퇴각, 암전과 새 난이도 문구를 재생하는 씬 참조입니다.</summary>
        [SerializeField]
        private DifficultyTransitionGlue difficultyTransition;

        /// <summary>현재 기본공격의 위력과 쿨타임 고정 정의입니다.</summary>
        [SerializeField]
        private SkillCatalogConfig skillCatalog;
        /// <summary>스킬 버튼과 시험용 자동·대시 스위치입니다.</summary>
        [SerializeField] private CombatActionView combatActions;
        /// <summary>전투 카메라와 헌터의 실제 이동을 연결합니다.</summary>
        [SerializeField] private BattleCameraGlue battleCamera;

        /// <summary>줄이 비었을 때 첫 적이 진입할 씬의 우측 지점입니다.</summary>
        [SerializeField]
        private Transform enemySpawnPoint;

        /// <summary>0번 전투 자리를 표시하는 씬 위치입니다.</summary>
        [SerializeField]
        private Transform frontPoint;

        /// <summary>FIFO 줄의 뒤쪽 경계를 표시하는 씬 위치입니다.</summary>
        [SerializeField]
        private Transform backPoint;

        /// <summary>숲 반복 구간을 이동시키는 씬 연결부입니다.</summary>
        [SerializeField]
        private BackgroundScrollGlue background;

        /// <summary>전투 시간·접근·정기 스폰의 공유 기획 원본입니다.</summary>
        [SerializeField]
        private CombatFlowConfig flowConfig;

        /// <summary>잔상·등장 페이드·사망 제한의 공유 기획 원본입니다.</summary>
        [SerializeField]
        private CombatPresentationConfig presentationConfig;

        /// <summary>전체 적 ID와 프리팹·스탯을 공급하는 중앙 목록입니다.</summary>
        [SerializeField]
        private EnemyCatalogConfig catalogConfig;

        /// <summary>씬에서 공격 성공 연출을 받을 플레이어 외형입니다.</summary>
        [SerializeField]
        private CharacterAnimationGlue playerAnimation;


        /// <summary>모든 등록을 끝낸 뒤 VContainer가 의존성을 해석하도록 기능별 조립을 수행합니다.</summary>
        protected override void Configure(IContainerBuilder builder)
        {
            ValidateSceneReferences();
            PlayerState player = RegisterPlayer(builder);
            RegisterCombat(builder, player);
            RegisterGrowth(builder, player);
            RegisterPresentation(builder);
            RegisterMovement(builder);
            EnemyCatalogGlue catalog = RegisterEnemiesAndSpawn(builder);
            var difficulties = RegisterDifficultySelection(builder, catalog);
            if (combatPopups != null)
            {
                builder.RegisterBuildCallback(scope => combatPopups.Bind(
                    scope.Resolve<CombatHitBus>(), scope.Resolve<EnemySpawnGlue>(),
                    scope.Resolve<PlayerGrowthViewModel>()));
                builder.RegisterDisposeCallback(_ =>
                {
                    if (combatPopups != null)
                    {
                        combatPopups.Unbind();
                    }
                });
            }
            RegisterTick(builder, difficulties);
        }

        /// <summary>조립 전에 필수 원본과 실제 씬 연결을 확인합니다.</summary>
        private void ValidateSceneReferences()
        {
            if (!playerConfig || !startingDifficulty || !skillCatalog || !combatActions || !battleCamera ||
                !flowConfig || !presentationConfig || !catalogConfig ||
                !enemySpawnPoint || !frontPoint || !backPoint || !background)
            {
                throw new InvalidOperationException("플레이어·스킬·전투·연출·적 목록·난이도와 씬 위치·배경 참조가 필요합니다.");
            }

            if (!growthConfig || !growthView || !weaponConfig || !weaponView)
            {
                throw new InvalidOperationException("성장·무기 설정과 각 HUD를 연결하세요.");
            }
            growthView.ValidateReferences();

            if (backPoint.position.x < frontPoint.position.x || enemySpawnPoint.position.x <= backPoint.position.x)
            {
                throw new InvalidOperationException("앞칸·뒤 경계·우측 진입 지점의 위치 순서를 확인해야 합니다.");
            }
        }

        /// <summary>플레이어 정의를 검사하고 이 플레이어만 소유할 상태를 만듭니다.</summary>
        private PlayerState RegisterPlayer(IContainerBuilder builder)
        {
            playerConfig.Validate();
            var player = new PlayerState(
                playerConfig.BaseMaxHp,
                playerConfig.BaseAttack,
                playerConfig.BaseDefense,
                playerConfig.BaseStrength,
                playerConfig.BaseDexterity,
                playerConfig.BaseVitality,
                playerConfig.BaseRegenerationAmount,
                playerConfig.RegenerationIntervalMs, growthConfig.AttackGain);
            player.ObserverError = Debug.LogException;
            builder.RegisterInstance(player);
            return player;
        }

        private void RegisterGrowth(IContainerBuilder builder, PlayerState player)
        {
            var growth = new PlayerGrowthBrick(player, growthConfig.MaxLevel, growthConfig.BaseXp,
                growthConfig.XpStep, growthConfig.StatGrant, growthConfig.SkillGrant,
                growthConfig.MaxStrength);
            var inventory = new WeaponInventoryBrick(weaponConfig.Swords, weaponConfig.ReferenceStrength, player.Strength);
            player.Weapons = inventory;
            builder.RegisterInstance(inventory);
            builder.Register<WeaponInventoryViewModel>(Lifetime.Scoped);
            builder.RegisterBuildCallback(scope => weaponView.Bind(scope.Resolve<WeaponInventoryViewModel>()));
            var wallet = new GoldWalletBrick();
            var bus = new EnemyDefeatedBus { ObserverError = Debug.LogException };
            void Grant(EnemyId id, int xp, int gold)
            {
                growth.GrantKillXp(xp);
            }

            void Credit(EnemyId id, int xp, int gold) => wallet.Credit(gold);

            bus.Defeated += Grant;
            bus.Defeated += Credit;
            builder.RegisterInstance(wallet);
            builder.RegisterInstance(bus);
            builder.RegisterInstance(growth);
            builder.Register<PlayerGrowthViewModel>(Lifetime.Scoped);
            builder.RegisterBuildCallback(scope => growthView.Bind(scope.Resolve<PlayerGrowthViewModel>()));
            builder.RegisterDisposeCallback(_ =>
            {
                if (weaponView != null)
                {
                    weaponView.Unbind();
                }
                bus.Defeated -= Grant;
                bus.Defeated -= Credit;
                bus.Dispose();
                if (growthView != null)
                {
                    growthView.Unbind();
                }
            });
        }

        /// <summary>명시적으로 받은 플레이어의 공격 효과·스킬·시간 상태를 독립 생성합니다.</summary>
        private void RegisterCombat(IContainerBuilder builder, PlayerState player)
        {

            flowConfig.Validate();
            if (playerAnimation != null)
            {
                playerAnimation.ValidateAttackReferences(
                    flowConfig.FirstContactMs,
                    flowConfig.SecondContactMs,
                    flowConfig.ThirdContactMs);
            }

            if (skillCatalog.Skills == null || skillCatalog.BufferMs < 1 || skillCatalog.AutoIntervalMs < 1)
            {
                throw new InvalidOperationException("스킬 목록과 입력·자동 대기 설정을 확인하세요.");
            }
            var skills = new Dictionary<string, SkillUseBrick>(StringComparer.Ordinal);
            var ranges = new Dictionary<string, float>(StringComparer.Ordinal);
            var ids = new List<string>();
            var names = new List<string>();
            var attack = new AttackBrick(player);
            foreach (var config in skillCatalog.Skills)
            {
                if (!config)
                {
                    throw new InvalidOperationException("스킬 목록에 누락된 정의가 있습니다.");
                }
                config.Validate();
                if (!skills.TryAdd(config.SkillId, new SkillUseBrick(attack, config.BaseCooldownMs, config.PowerPermille)))
                {
                    throw new InvalidOperationException($"중복 스킬 ID: {config.SkillId}");
                }
                ids.Add(config.SkillId);
                names.Add(config.DisplayName);
                ranges.Add(config.SkillId, config.ForwardRange);
            }
            if (!skills.TryGetValue(CombatActionViewModel.Basic, out var basicAttack))
            {
                throw new InvalidOperationException("스킬 목록에 기본공격이 필요합니다.");
            }
            int manualInterval = skillCatalog.Skills[ids.IndexOf(CombatActionViewModel.Basic)].BaseCooldownMs;
            if (skillCatalog.AutoIntervalMs <= manualInterval)
            {
                throw new InvalidOperationException("자동 평타 간격은 수동 평타 간격보다 길어야 합니다.");
            }
            var actions = new CombatActionViewModel(skills, ranges, ids.ToArray(), names.ToArray(),
                skillCatalog.BufferMs, skillCatalog.AutoIntervalMs - manualInterval);
            builder.RegisterInstance(actions);
            builder.RegisterBuildCallback(_ => combatActions.Bind(actions));
            builder.RegisterDisposeCallback(_ =>
            {
                if (combatActions)
                {
                    combatActions.Unbind();
                }
                actions.Dispose();
            });
            var timing = new AttackTimingBrick(
                flowConfig.FirstContactMs,
                flowConfig.SecondContactMs,
                flowConfig.ThirdContactMs,
                flowConfig.AttackRecoveryMs,
                flowConfig.MinimumWindupMs);
            builder.RegisterInstance(basicAttack);
            builder.RegisterInstance(timing);
            builder.Register<CombatHitBus>(Lifetime.Singleton);
            builder.RegisterBuildCallback(container =>
            {
                container.Resolve<CombatHitBus>().ObserverError = Debug.LogException;
            });
        }

        /// <summary>공통 연출 원본을 한 번 선택해 상태 없는 계산기를 생성·공급합니다.</summary>
        private void RegisterPresentation(IContainerBuilder builder)
        {
            presentationConfig.Validate();
            var ghosts = new DashGhostTrailBrick(
                presentationConfig.GhostLifetime,
                presentationConfig.SlashInterval,
                presentationConfig.DashInterval,
                presentationConfig.SlashAlpha,
                presentationConfig.DashAlpha);
            var fade = new SpawnFadeBrick(
                presentationConfig.EmptyLaneFadeSeconds,
                presentationConfig.SpawnFadeSeconds);
            builder.RegisterInstance(fade);
            builder.Register<DashGhostTrailGlue>(Lifetime.Singleton)
                .WithParameter(ghosts)
                .WithParameter("stationaryOffset", presentationConfig.StationaryOffset);
        }

        /// <summary>씬 배경과 검증된 이동 값을 접근 계산에 연결합니다.</summary>
        private void RegisterMovement(IContainerBuilder builder)
        {
            background.ValidateReferences();
            var approach = new ApproachBrick(
                flowConfig.MoveSpeed,
                flowConfig.DashSpeed,
                flowConfig.DashDistance.x,
                flowConfig.DashDistance.y,
                flowConfig.SlashSeconds.x,
                flowConfig.SlashSeconds.y);
            builder.RegisterInstance(approach);
        }

        /// <summary>전체 적 정의를 검사·매핑하고 사용할 난이도와 풀·스폰 수명을 연결합니다.</summary>
        private EnemyCatalogGlue RegisterEnemiesAndSpawn(IContainerBuilder builder)
        {
            catalogConfig.Validate();
            var definitions = new List<EnemyCatalogGlue.Definition>();
            for (int i = 0; i < catalogConfig.Entries.Count; i++)
            {
                EnemyDefinitionEntry entry = catalogConfig.Entries[i];
                try
                {
                    entry.Prefab.ValidateRequiredReferences();
                }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException(
                        $"적 목록 '{catalogConfig.name}' {i + 1}번 ID '{entry.Id}': {error.Message}", error);
                }

                entry.Prefab.ReportPresentationReferences();
                definitions.Add(new EnemyCatalogGlue.Definition(
                    entry.Id,
                    entry.Prefab,
                    entry.StatsConfig.BaseMaxHp,
                    entry.StatsConfig.BaseAttack,
                    entry.StatsConfig.BaseDefense,
                    entry.StatsConfig.KillXp, entry.StatsConfig.KillGold));
            }

            var catalog = new EnemyCatalogGlue(definitions);
            catalog.ValidateDifficulty(startingDifficulty);
            builder.RegisterInstance(catalog);
            // IDisposable 서비스는 타입 등록으로 컨테이너가 생성과 종료를 추적합니다.
            builder.Register<EnemyPoolGlue>(Lifetime.Singleton);
            builder.Register<EnemySpawnGlue>(Lifetime.Singleton)
                .WithParameter("deathTimeoutMs", presentationConfig.DeathTimeoutMs);
            builder.Register<SpawnScheduleBrick>(Lifetime.Singleton)
                .WithParameter(flowConfig.SpawnIntervalMs);
            return catalog;
        }

        /// <summary>난이도별 적 정의를 먼저 검증하고 선택 화면과 중앙 Tick이 같은 ViewModel을 쓰도록 연결합니다.</summary>
        private IReadOnlyDictionary<int, DifficultyConfig> RegisterDifficultySelection(
            IContainerBuilder builder,
            EnemyCatalogGlue catalog)
        {
            bool hasList = selectableDifficulties != null && selectableDifficulties.Length > 0;
            if (!hasList && difficultyView == null && difficultyTransition == null)
            {
                // 선택 UI를 아직 배치하지 않은 기존 씬은 시작 난이도로 전투를 계속합니다.
                return null;
            }

            if (!hasList || difficultyView == null || difficultyTransition == null || playerAnimation == null)
            {
                throw new InvalidOperationException("난이도 선택 목록, 선택 View, 전환 연출과 플레이어 외형을 모두 연결해야 합니다.");
            }

            difficultyView.ValidateReferences();
            difficultyTransition.ValidateReferences();
            var byId = new Dictionary<int, DifficultyConfig>(selectableDifficulties.Length);
            foreach (DifficultyConfig config in selectableDifficulties)
            {
                if (config == null)
                {
                    throw new InvalidOperationException("난이도 선택 목록에 비어 있는 에셋 참조가 있습니다.");
                }

                catalog.ValidateDifficulty(config);
                if (!byId.TryAdd(config.DifficultyId, config))
                {
                    throw new InvalidOperationException($"난이도 선택 목록에 ID {config.DifficultyId}가 중복되었습니다.");
                }
            }

            if (!byId.TryGetValue(startingDifficulty.DifficultyId, out var initial) || initial != startingDifficulty)
            {
                throw new InvalidOperationException("난이도 선택 목록에는 씬의 시작 난이도 에셋도 포함해야 합니다.");
            }

            var selectableIds = new List<int>(byId.Keys) { 0 };
            builder.Register<DifficultySelectionViewModel>(Lifetime.Scoped)
                .WithParameter<IReadOnlyList<int>>(selectableIds)
                .WithParameter(startingDifficulty.DifficultyId);
            builder.RegisterBuildCallback(scope => difficultyView.Bind(scope.Resolve<DifficultySelectionViewModel>()));
            builder.RegisterDisposeCallback(_ =>
            {
                if (difficultyView != null)
                {
                    difficultyView.Unbind();
                }
            });
            return byId;
        }

        /// <summary>등록된 서비스와 Inspector 참조를 마지막 중앙 갱신 진입점에 연결합니다.</summary>
        private void RegisterTick(IContainerBuilder builder, IReadOnlyDictionary<int, DifficultyConfig> difficulties)
        {
            var tick = builder.RegisterEntryPoint<SimulationTickGlue>(Lifetime.Scoped)
                .WithParameter(startingDifficulty)
                .WithParameter(battleCamera)
                .WithParameter("spawnPoint", enemySpawnPoint)
                .WithParameter("frontPoint", frontPoint)
                .WithParameter("backPoint", backPoint)
                .WithParameter(background)
                .WithParameter("moveSpeed", flowConfig.MoveSpeed)
                .WithParameter<CharacterAnimationGlue>(playerAnimation)
                .WithParameter(difficultyTransition)
                .WithParameter(difficulties);

            if (difficulties == null)
            {
                tick.WithParameter(typeof(DifficultySelectionViewModel), (object)null);
            }
        }
    }
}
