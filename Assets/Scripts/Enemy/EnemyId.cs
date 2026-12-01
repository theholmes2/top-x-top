namespace TopXTop.Enemy
{
    /// <summary>표시명·프리팹 경로가 바뀌어도 유지하는 적 종류의 고정 번호입니다.</summary>
    public enum EnemyId
    {
        /// <summary>정의되지 않은 기본값이며 등장에 사용할 수 없습니다.</summary>
        None = 0,
        /// <summary>슬라임 종류입니다.</summary>
        Slime = 1,
        /// <summary>늑대 종류입니다.</summary>
        Wolf = 2,
        /// <summary>쥐 종류입니다.</summary>
        Rat = 3,
        /// <summary>고블린 종류입니다.</summary>
        Goblin = 4,
        /// <summary>골렘 종류입니다.</summary>
        Golem = 5
    }
}
