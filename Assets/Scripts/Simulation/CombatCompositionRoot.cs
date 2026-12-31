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
        /// <summary>집의 도시 미리보기입니다.</summary>
        [SerializeField]
        private CityPopupView cityPopup;
        /// <summary>보상 일괄 표시입니다.</summary>
        [SerializeField]
        private LootGraphic lootGraphic;
        /// <summary>금화 도착점입니다.</summary>
        [SerializeField]
        private RectTransform coinIcon;
        /// <summary>무기 도착점입니다.</summary>
        [SerializeField]
        private RectTransform bagIcon;
        /// <summary>플레이어 생성에 사용할 기본 능력치 정의입니다.</summary>
        [SerializeField]
        private PlayerStatsConfig playerConfig;
        /// <summary>네 종류의 검과 강화 계수 정의입니다.</summary>
        [SerializeField]
        private WeaponCatalogConfig weaponConfig;
        /// <summary>인벤토리 선택 및 장착·강화 화면입니다.</summary>
        [SerializeField]
        private WeaponInventoryView weaponView;
        /// <summary>타이틀, 집과 대장간의 화면 및 이동 기준점입니다.</summary>
        [SerializeField]
        private LocationView locationView;
        /// <summary>현재 회차에 적용할 성장 수치입니다.</summary>
        [SerializeField]
        private PlayerGrowthConfig growthConfig;
        /// <summary>성장 상태를 표시하고 입력을 받는 도시 HUD입니다.</summary>
        [SerializeField]
        private PlayerGrowthView growthView;
        /// <summary>확정 피해와 레벨 증가를 표시하는 씬 HUD입니다.</summary>
        [SerializeField]
        private CombatPopupGlue combatPopups;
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
        /// <summary>조력자 시트와 공격 수치입니다.</summary>
        [SerializeField] private PartyConfig partyConfig;
        /// <summary>집에서 열 수 있는 조력자 도감과 뽑기 화면입니다.</summary>
        [SerializeField] private CompanionView companions;
        /// <summary>현재 출격과 재사용 대기를 표시합니다.</summary>
        [SerializeField] private TMPro.TMP_Text partyStatus;
        /// <summary>스킬 버튼과 시험용 자동·대시 스위치입니다.</summary>
        [SerializeField]
        private CombatActionView combatActions;
        /// <summary>전투 카메라와 헌터의 실제 이동을 연결합니다.</summary>
        [SerializeField]
        private BattleCameraGlue battleCamera;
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
        /// <summary>도시 피버 게이지와 타격 섬광을 표시하는 씬 참조입니다.</summary>
        [SerializeField] private FeverView feverView;
        /// <summary>헌터 상처와 성장 카드 피로 표시를 연결합니다.</summary>
        [SerializeField] private FatigueView fatigueView;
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
            catalogConfig.Validate();
            PlayerState player = RegisterPlayer(builder);
            var location = new LocationBrick();
            RegisterCombat(builder, player, location);
            builder.RegisterInstance(location);
            builder.Register<ProgressCloudGlue>(Lifetime.Scoped);
            builder.Register<LocationViewModel>(Lifetime.Scoped);
            builder.RegisterBuildCallback(scope => locationView.Bind(scope.Resolve<LocationViewModel>()));
            builder.RegisterDisposeCallback(_ =>
            {
                if (locationView)
                {
                    locationView.Unbind();
                }
            });
            if (!cityPopup || !lootGraphic || !coinIcon || !bagIcon)
            {
                throw new InvalidOperationException("도시와 보상 화면을 연결하세요.");
            }
            weaponConfig.ValidateIcons();
            weaponView.Catalog = weaponConfig;
            lootGraphic.Catalog = weaponConfig;
            if (!(presentationConfig.LootFall > 0 && presentationConfig.LootWait > 0 &&
                presentationConfig.LootFly > 0 && presentationConfig.LootSize > 0 &&
                presentationConfig.LootHeight > 0))
            {
                throw new InvalidOperationException("보상 연출 시간, 높이와 크기는 양수여야 합니다.");
            }

            var loot = new LootGlue(
                presentationConfig,
                battleCamera.WorldCamera,
                lootGraphic,
                coinIcon,
                bagIcon);
            builder.RegisterInstance(loot);
            builder.RegisterDisposeCallback(_ => loot.Clear());
            RegisterGrowth(builder, player, location, loot);
            RegisterPresentation(builder);
            RegisterMovement(builder);
            EnemyCatalogGlue catalog = RegisterEnemiesAndSpawn(builder);
            var difficulties = RegisterDifficultySelection(builder, catalog);
            if (combatPopups != null)
            {
                builder.RegisterBuildCallback(
                    scope => combatPopups.Bind(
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
            if (!playerConfig || !startingDifficulty || !skillCatalog || !battleCamera || !flowConfig || !presentationConfig || !catalogConfig || !enemySpawnPoint || !frontPoint || !backPoint || !background)
            {
                throw new InvalidOperationException("플레이어·스킬·전투·연출·적 목록·난이도와 씬 위치·배경 참조가 필요합니다.");
            }

            if (!locationView || !growthConfig || !growthView || !weaponConfig || !weaponView)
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
                playerConfig.RegenerationIntervalMs,
                growthConfig.AttackGain);
            player.ObserverError = Debug.LogException;
            builder.RegisterInstance(player);
            return player;
        }

        private void RegisterGrowth(IContainerBuilder builder, PlayerState player, LocationBrick location, LootGlue loot)
        {
            var growth = new PlayerGrowthBrick(
                player,
                growthConfig.MaxLevel,
                growthConfig.BaseXp,
                growthConfig.XpStep,
                growthConfig.StatGrant,
                growthConfig.SkillGrant,
                growthConfig.MaxStrength);
            var inventory = new WeaponInventoryBrick(weaponConfig.Swords, weaponConfig.ReferenceStrength, player.Strength, location);
            player.Weapons = inventory;
            builder.RegisterInstance(inventory);
            builder.RegisterInstance(new EnhancementBrick(weaponConfig.Success, weaponConfig.Down));
            builder.Register<BlacksmithBrick>(Lifetime.Scoped);
            builder.Register<WeaponInventoryViewModel>(Lifetime.Scoped);
            builder.RegisterBuildCallback(scope => weaponView.Bind(scope.Resolve<WeaponInventoryViewModel>()));
            var wallet = new GoldWalletBrick();
            var bus = new EnemyDefeatedBus
            {
                ObserverError = Debug.LogException
            };
            var drops = new WeaponDropBrick();
            foreach (var entry in catalogConfig.Entries)
            {
                drops.Register(entry.Id, entry.StatsConfig.Drops);
            }
            builder.RegisterInstance(drops);
            void Grant(EnemyId id, int xp, int gold, float x, float y)
            {
                if (location.InCity)
                {
                    growth.GrantKillXp(xp);
                }
            }

            void Reward(EnemyId id, int xp, int gold, float x, float y)
            {
                if (!location.InCity)
                {
                    return;
                }
                var sword = drops.Roll(id);
                long before = wallet.Balance;
                wallet.Credit(gold);
                if (sword.HasValue)
                {
                    inventory.Acquire(sword.Value);
                }
                loot.Award(x, y, (int)(wallet.Balance - before), sword);
            }

            bus.Defeated += Grant;
            bus.Defeated += Reward;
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

                bus.Defeated -= Reward;
                bus.Defeated -= Grant;
                bus.Dispose();
                if (growthView != null)
                {
                    growthView.Unbind();
                }
            });
        }

        /// <summary>명시적으로 받은 플레이어의 공격 효과·스킬·시간 상태를 독립 생성합니다.</summary>
        private void RegisterCombat(IContainerBuilder builder, PlayerState player, LocationBrick location)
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

            var entries = new List<SkillEntry>();
            var attack = new AttackBrick(player);
            builder.RegisterInstance(attack);
            if (!companions || !companions.Dim || !partyConfig || !partyStatus || !partyConfig.Catalog ||
                partyConfig.Catalog.Entries == null || partyConfig.DimMs < 1 || !(partyConfig.DimAlpha >= 0 && partyConfig.DimAlpha <= .5f))
            {
                throw new InvalidOperationException("조력자 목록과 감광, 전투 표시 연결을 확인하세요.");
            }
            var members = partyConfig.Catalog.Entries;
            var definitions = new Dictionary<int, CompanionConfig>();
            foreach (var m in members)
            {
                if (!m || !definitions.TryAdd(m.Id, m) || string.IsNullOrWhiteSpace(m.Name) ||
                    m.FadeMs < 0 || m.Layers == null || m.Layers.Length != 3 ||
                    Array.Exists(m.Layers, t => !t || t.width != 1600 || t.height != 800) ||
                    m.Segments == null || Array.Exists(m.Segments, segment =>
                        segment.Start < 0 || segment.End >= PartyBrick.Frames || segment.End < segment.Start ||
                        segment.Travel < 0 || (uint)segment.FixedSize.x > 160 || (uint)segment.FixedSize.y > 100))
                {
                    throw new InvalidOperationException($"조력자 {m}의 ID와 전투 시트를 확인하세요.");
                }
            }
            ICompanionRoster roster = new CompanionRosterBrick(location,
                Array.ConvertAll(members, m => (m.Id, m.Grade)),
                partyConfig.TestGems, partyConfig.DrawPrice, partyConfig.DuplicatePieces,
                partyConfig.StarCosts, new System.Random(), partyConfig.GradeWeights,
                partyConfig.LegendaryAt, partyConfig.TicketCost, partyConfig.MaterialCost);
            builder.RegisterInstance<ICompanionRoster>(roster);
            var effects = Array.ConvertAll(members, m => (m.Effect, m.BaseBonus, m.BonusStep));
            var party = new PartyBrick(location, roster, effects, partyConfig.PowerStepPercent,
                Array.ConvertAll(members, m =>
                    (m.CooldownMs, m.Contact, m.Power, m.Cast, m.Radius, m.FallbackDistance)));
            builder.RegisterInstance<IReadOnlyDictionary<int, CompanionConfig>>(definitions);
            builder.RegisterInstance(party);
            builder.RegisterDisposeCallback(_ => party.Dispose());
            builder.Register(scope => new PartyViewModel(party, scope.Resolve<ICompanionRoster>()), Lifetime.Scoped);
            builder.RegisterBuildCallback(scope => companions.Bind(scope.Resolve<PartyViewModel>(), definitions));
            builder.RegisterDisposeCallback(_ =>
            {
                if (companions)
                {
                    companions.Unbind();
                }
            });
            builder.Register<SupportGlue>(Lifetime.Scoped)
                .WithParameter(partyConfig)
                .WithParameter(companions.Dim)
                .WithParameter(playerAnimation)
                .WithParameter(battleCamera.WorldCamera)
                .WithParameter<TMPro.TMP_Text>(partyStatus);
            foreach (var config in skillCatalog.Skills)
            {
                if (!config)
                {
                    throw new InvalidOperationException("스킬 정의가 누락되었습니다.");
                }

                config.Validate();
                var steps = config.Steps;
                if (steps == null || steps.Length == 0)
                {
                    steps = new[] { new SkillConfig.Step { Power = config.PowerPermille } };
                }
                var data = Array.ConvertAll(steps, step =>
                    new SkillStage(step.Power, step.Hits, step.WindowMs, step.CritPercent));
                var use = new SkillUseBrick(attack, config.BaseCooldownMs, data);
                if (playerAnimation)
                {
                    playerAnimation.RegisterMotion(config.SkillId, steps);
                }
                entries.Add(
                    new SkillEntry(
                    config.SkillId,
                    config.DisplayName,
                    config.CastRange,
                    config.EffectRange,
                    config.TargetType,
                    use));
            }

            var catalog = new SkillCatalog(entries.ToArray());
            var timing = new AttackTimingBrick(
                flowConfig.FirstContactMs,
                flowConfig.SecondContactMs,
                flowConfig.ThirdContactMs,
                flowConfig.AttackRecoveryMs,
                flowConfig.MinimumWindupMs,
                flowConfig.CompressionMs);
            var loadout = new SkillLoadoutBrick(catalog, location, skillCatalog.InitialSlots);
            builder.RegisterInstance(loadout);
            var actions = new CombatActionBrick(catalog, timing, skillCatalog.BufferMs, skillCatalog.AutoIntervalMs, loadout);
            builder.RegisterInstance(catalog);
            builder.RegisterInstance(actions);
            if (combatActions)
            {
                combatActions.Icons = skillCatalog;
                builder.Register<CombatActionViewModel>(Lifetime.Scoped);
                builder.RegisterBuildCallback(scope => combatActions.Bind(scope.Resolve<CombatActionViewModel>()));
                builder.RegisterDisposeCallback(_ =>
                {
                    if (combatActions)
                    {
                        combatActions.Unbind();
                    }
                });
            }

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
            var fade = new SpawnFadeBrick(presentationConfig.EmptyLaneFadeSeconds, presentationConfig.SpawnFadeSeconds);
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
                        $"적 목록 '{catalogConfig.name}' {i + 1}번 ID '{entry.Id}': {error.Message}",
                        error);
                }

                entry.Prefab.ReportPresentationReferences();
                definitions.Add(
                    new EnemyCatalogGlue.Definition(
                    entry.Id,
                    entry.Prefab,
                    entry.StatsConfig.BaseMaxHp,
                    entry.StatsConfig.BaseAttack,
                    entry.StatsConfig.BaseDefense,
                    entry.StatsConfig.KillXp,
                    entry.StatsConfig.KillGold));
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
        private IReadOnlyDictionary<int, DifficultyConfig> RegisterDifficultySelection(IContainerBuilder builder, EnemyCatalogGlue catalog)
        {
            bool hasList = selectableDifficulties != null && selectableDifficulties.Length > 0;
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

            var selectableIds = new List<int>(byId.Keys);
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
            builder.RegisterBuildCallback(
                scope => cityPopup.Bind(
                scope.Resolve<LocationViewModel>(),
                scope.Resolve<DifficultySelectionViewModel>(),
                byId,
                catalogConfig,
                weaponConfig, scope.Resolve<PartyViewModel>(), scope.Resolve<IReadOnlyDictionary<int, CompanionConfig>>()));
            builder.RegisterDisposeCallback(_ =>
            {
                if (cityPopup)
                {
                    cityPopup.Unbind();
                }
            });
            return byId;
        }

        /// <summary>등록된 서비스와 Inspector 참조를 마지막 중앙 갱신 진입점에 연결합니다.</summary>
        private void RegisterTick(IContainerBuilder builder, IReadOnlyDictionary<int, DifficultyConfig> difficulties)
        {
            if (!feverView || !fatigueView)
            {
                throw new InvalidOperationException("도시 피버와 피로도 표시를 연결하세요.");
            }
            builder.RegisterInstance(new FeverBrick(flowConfig.FeverGain, flowConfig.FeverDrain,
                flowConfig.FeverTargets, flowConfig.FeverStrikeMs, flowConfig.FeverSpacing));
            builder.RegisterInstance(new FatigueBrick(flowConfig.FatigueGraceMs,
                flowConfig.FatiguePerHit, flowConfig.FatigueSlow));
            builder.Register<FeverGlue>(Lifetime.Scoped)
                .WithParameter(playerAnimation)
                .WithParameter(battleCamera)
                .WithParameter(background)
                .WithParameter(feverView);
            builder.RegisterEntryPoint<SimulationTickGlue>(Lifetime.Scoped)
                .WithParameter(startingDifficulty)
                .WithParameter(battleCamera)
                .WithParameter("spawnPoint", enemySpawnPoint)
                .WithParameter("frontPoint", frontPoint)
                .WithParameter("backPoint", backPoint)
                .WithParameter(background)
                .WithParameter("moveSpeed", flowConfig.MoveSpeed)
                .WithParameter<CharacterAnimationGlue>(playerAnimation)
                .WithParameter(difficultyTransition)
                .WithParameter(locationView)
                .WithParameter<CombatPopupGlue>(combatPopups)
                .WithParameter(fatigueView)
                .WithParameter(difficulties);
        }
    }
}
