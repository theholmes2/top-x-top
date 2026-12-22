using System;
using System.Collections.Generic;
using TopXTop.Difficulty;

namespace TopXTop.Enemy
{
    /// <summary>Root가 구성한 적 정의를 고정 ID로 조회하며 종류 선택과 풀 수명은 소유하지 않습니다.</summary>
    public sealed class EnemyCatalogGlue
    {
        /// <summary>시작 시 복사한 프리팹과 능력치 숫자입니다. 실행 체력은 포함하지 않습니다.</summary>
        public readonly struct Definition
        {
            /// <summary>이 정의의 고정 적 ID입니다.</summary>
            public EnemyId Id { get; }

            /// <summary>풀에서 생성·재사용할 원본 프리팹입니다.</summary>
            public EnemyGlue Prefab { get; }

            /// <summary>새 State의 최대 체력입니다.</summary>
            public int MaxHp { get; }

            /// <summary>새 State의 공격력입니다.</summary>
            public int Attack { get; }

            /// <summary>새 State의 방어력입니다.</summary>
            public int Defense { get; }

            public int KillXp { get; }

            /// <summary>확정 처치 한 번의 골드입니다.</summary>
            public int KillGold { get; }

            /// <summary>Root가 매핑한 유효한 정의 값을 받습니다.</summary>
            public Definition(EnemyId id, EnemyGlue prefab, int maxHp, int attack, int defense, int killXp = 0, int killGold = 0)
            {
                if (id == EnemyId.None || !Enum.IsDefined(typeof(EnemyId), id) ||
                    prefab == null || maxHp < 1 || attack < 0 || defense < 0 || killXp < 0 || killGold < 0)
                {
                    throw new ArgumentException($"적 정의 '{id}'의 프리팹·능력치가 유효하지 않습니다.");
                }

                Id = id;
                Prefab = prefab;
                MaxHp = maxHp;
                Attack = attack;
                Defense = defense;
                KillXp = killXp;
                KillGold = killGold;
            }
        }

        /// <summary>외부에서 변경할 수 없는 시작 시 정의 조회표입니다.</summary>
        private readonly Dictionary<EnemyId, Definition> definitions = new Dictionary<EnemyId, Definition>();

        /// <summary>Root가 전달한 정의들을 복사하고 중복 ID를 거부합니다.</summary>
        public EnemyCatalogGlue(IReadOnlyList<Definition> definitions)
        {
            if (definitions == null || definitions.Count == 0)
            {
                throw new ArgumentException("적 정의를 한 개 이상 전달해야 합니다.", nameof(definitions));
            }

            foreach (Definition definition in definitions)
            {
                if (definition.Id == EnemyId.None || definition.Prefab == null || definition.MaxHp < 1)
                {
                    throw new ArgumentException("초기화되지 않은 적 정의를 전달할 수 없습니다.", nameof(definitions));
                }

                if (!this.definitions.TryAdd(definition.Id, definition))
                {
                    throw new ArgumentException($"적 ID '{definition.Id}'가 중복되었습니다.", nameof(definitions));
                }
            }
        }

        /// <summary>정의된 ID만 반환하며 미등록 ID를 임의의 적으로 대체하지 않습니다.</summary>
        public Definition GetRequired(EnemyId id)
        {
            if (!definitions.TryGetValue(id, out Definition definition))
            {
                throw new InvalidOperationException($"적 ID '{id}'({(int)id})가 정의 목록에 등록되어 있지 않습니다.");
            }

            return definition;
        }

        /// <summary>사용할 난이도의 구조와 모든 등장 ID의 등록 여부를 시작 전에 확인합니다.</summary>
        public void ValidateDifficulty(DifficultyConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (!config.TryValidate(out string error))
            {
                throw new InvalidOperationException($"난이도 '{config.name}': {error}");
            }

            for (int i = 0; i < config.Enemies.Count; i++)
            {
                EnemyId id = config.Enemies[i].Id;
                if (!definitions.ContainsKey(id))
                {
                    throw new InvalidOperationException($"난이도 '{config.name}' 출현 {i + 1}번 ID '{id}'가 적 목록에 없습니다.");
                }
            }
        }
    }
}
