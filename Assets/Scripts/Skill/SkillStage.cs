using System;

namespace TopXTop.Skill
{
    /// <summary>한 번의 수동 시전으로 처리할 타격 묶음과 다음 입력 유효시간입니다.</summary>
    public readonly struct SkillStage
    {
        internal readonly int Power, Hits, WindowMs, CritPercent;

        /// <summary>타격당 천분율, 타격 횟수, 연계 시간과 공통 치명 확률을 검증합니다.</summary>
        public SkillStage(int power, int hits, int windowMs, int critPercent)
        {
            if (power < 0 || hits < 1 || hits > 20 || windowMs < 1 || (uint)critPercent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(power), "스킬 타격 설정을 확인하세요.");
            }
            Power = power;
            Hits = hits;
            WindowMs = windowMs;
            CritPercent = critPercent;
        }
    }
}
