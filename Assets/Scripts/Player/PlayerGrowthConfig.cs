using UnityEngine;

namespace TopXTop.Player
{
    /// <summary>로컬 회차의 성장 규칙과 힘 투자 단위를 제공합니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Player/성장 규칙")]
    public sealed class PlayerGrowthConfig : ScriptableObject
    {
        /// <summary>최고 레벨입니다.</summary>
        [field: SerializeField]
        public int MaxLevel { get; private set; } = 100;

        /// <summary>첫 레벨업 필요 XP입니다.</summary>
        [field: SerializeField]
        public int BaseXp { get; private set; } = 20;

        /// <summary>레벨별 필요 XP 증가량입니다.</summary>
        [field: SerializeField]
        public int XpStep { get; private set; } = 10;

        /// <summary>레벨당 스탯 포인트입니다.</summary>
        [field: SerializeField]
        public int StatGrant { get; private set; } = 3;

        /// <summary>레벨당 스킬 포인트입니다.</summary>
        [field: SerializeField]
        public int SkillGrant { get; private set; } = 1;

        /// <summary>투자 가능한 힘 상한입니다.</summary>
        [field: SerializeField]
        public int MaxStrength { get; private set; } = 300;

        /// <summary>힘 투자당 공격력 증가량입니다.</summary>
        [field: SerializeField]
        public int AttackGain { get; private set; } = 2;
    }
}
