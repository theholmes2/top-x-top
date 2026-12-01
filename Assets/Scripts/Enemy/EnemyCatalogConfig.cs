using System;
using System.Collections.Generic;
using UnityEngine;

namespace TopXTop.Enemy
{
    /// <summary>적 ID와 프리팹·스탯 정의를 한 목록으로 제공하는 기획 원본입니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Enemy/적 정의 목록")]
    public sealed class EnemyCatalogConfig : ScriptableObject
    {
        /// <summary>고정 ID별 프리팹과 스탯의 작성 목록입니다.</summary>
        [SerializeField]
        private List<EnemyDefinitionEntry> entries = new List<EnemyDefinitionEntry>();

        /// <summary>Root가 시작 시 검사하고 입력으로 매핑할 정의 목록입니다.</summary>
        public IReadOnlyList<EnemyDefinitionEntry> Entries => entries.AsReadOnly();

        /// <summary>중복·미지정 ID와 정의 참조·수치 오류를 항목별로 진단합니다.</summary>
        public void Validate()
        {
            if (entries == null || entries.Count == 0)
            {
                throw new InvalidOperationException($"적 목록 '{name}'에 정의를 한 개 이상 지정해야 합니다.");
            }

            var ids = new HashSet<EnemyId>();
            for (int i = 0; i < entries.Count; i++)
            {
                EnemyDefinitionEntry entry = entries[i];
                if (entry == null || entry.Id == EnemyId.None || !Enum.IsDefined(typeof(EnemyId), entry.Id))
                {
                    throw new InvalidOperationException($"적 목록 '{name}' {i + 1}번의 ID가 유효하지 않습니다.");
                }

                if (!ids.Add(entry.Id))
                {
                    throw new InvalidOperationException($"적 목록 '{name}' {i + 1}번 ID '{entry.Id}'가 중복되었습니다.");
                }

                if (entry.Prefab == null || entry.StatsConfig == null)
                {
                    throw new InvalidOperationException($"적 목록 '{name}' {i + 1}번 ID '{entry.Id}'의 프리팹·스탯 참조가 필요합니다.");
                }

                try
                {
                    entry.StatsConfig.Validate();
                }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException($"적 목록 '{name}' {i + 1}번 ID '{entry.Id}': {error.Message}", error);
                }
            }
        }
    }

    /// <summary>Inspector에서 작성하는 ID·프리팹·능력치 정의 한 항목입니다.</summary>
    [Serializable]
    public sealed class EnemyDefinitionEntry
    {
        /// <summary>이 정의를 선택할 고정 적 ID입니다.</summary>
        [SerializeField]
        private EnemyId id;

        /// <summary>이 종류의 실물 외형을 만드는 프리팹입니다.</summary>
        [SerializeField]
        private EnemyGlue prefab;

        /// <summary>이 종류의 최초 능력치 원본입니다.</summary>
        [SerializeField]
        private EnemyStatsConfig statsConfig;

        /// <summary>고정 적 ID를 제공합니다.</summary>
        public EnemyId Id => id;

        /// <summary>대여할 실물 프리팹을 제공합니다.</summary>
        public EnemyGlue Prefab => prefab;

        /// <summary>시작 시 Root가 읽을 능력치 원본을 제공합니다.</summary>
        public EnemyStatsConfig StatsConfig => statsConfig;
    }
}
