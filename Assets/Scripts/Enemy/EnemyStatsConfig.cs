using UnityEngine;

namespace TopXTop.Enemy
{
    /// <summary>
    /// 적 종류별 기본 능력치입니다.
    /// 처치 확정 시 지급할 경험치도 함께 제공합니다.
    /// </summary>
    [CreateAssetMenu(
        fileName = "EnemyStatsConfig",
        menuName = "TopXTop/Enemy/기본 능력치")]
    public sealed class EnemyStatsConfig : ScriptableObject
    {
        /// <summary>도시 초상화 전용으로 여백을 제외한 텍스처 UV 영역입니다.</summary>
        public Rect PortraitUV;
        /// <summary>적이 생성될 때 사용할 기본 최대 체력입니다.</summary>
        [SerializeField, Min(1)]
        [Tooltip("적 종류의 기본 최대 HP입니다. 현재 HP와 구분합니다.")]
        private int baseMaxHp = 45;

        /// <summary>적 종류의 기본 공격력입니다.</summary>
        [SerializeField, Min(0)]
        [Tooltip("공격 행동이 사용할 기본 공격력입니다.")]
        private int baseAttack = 7;

        /// <summary>적 종류의 기본 방어력입니다.</summary>
        [SerializeField, Min(0)]
        [Tooltip("피해 계산이 사용할 기본 방어력입니다.")]
        private int baseDefense = 0;

        /// <summary>이 적을 처치했을 때 지급할 경험치입니다.</summary>
        [SerializeField, Min(0)] private int killXp;
        public int KillXp => killXp;

        /// <summary>이 종류의 적을 한 번 처치했을 때 지갑에 더할 골드입니다.</summary>
        [SerializeField, Min(0)] private int killGold;
        public int KillGold => killGold;

        /// <summary>처치당 최대 한 자루를 고르는 만분율 표입니다.</summary>
        public TopXTop.Player.WeaponDrop[] Drops = System.Array.Empty<TopXTop.Player.WeaponDrop>();

        /// <summary>적의 기본 최대 체력을 제공합니다.</summary>
        public int BaseMaxHp => baseMaxHp;

        /// <summary>적의 기본 공격력을 제공합니다.</summary>
        public int BaseAttack => baseAttack;

        /// <summary>적의 기본 방어력을 제공합니다.</summary>
        public int BaseDefense => baseDefense;
        /// <summary>상태 생성 전에 기획 원본의 잘못된 정의를 진단합니다.</summary>
        public void Validate()
        {
            if (baseMaxHp < 1 || baseAttack < 0 || baseDefense < 0 || killXp < 0 || killGold < 0)
            {
                throw new System.InvalidOperationException($"기획 정의 '{name}'의 수치와 식별자를 확인해야 합니다.");
            }
        }
    }
}
