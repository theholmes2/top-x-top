using System;

namespace TopXTop.Player
{
    /// <summary>회차 경험치·레벨·포인트를 소유하고 같은 전투 상태에 힘 투자를 적용합니다.</summary>
    public sealed class PlayerGrowthBrick
    {
        private readonly PlayerState player;
        private readonly int maxLevel;
        private readonly int baseXp;
        private readonly int xpStep;
        private readonly int statGrant;
        private readonly int skillGrant;
        private readonly int maxStrength;

        public int Level { get; private set; } = 1;
        public long Xp { get; private set; }
        public int StatPoints { get; private set; }
        public int SkillPoints { get; private set; }
        public int Strength => player.Strength;
        public int Attack => player.Attack;
        public long RequiredXp => Level == maxLevel ? 0 : baseXp + (long)(Level - 1) * xpStep;
        public bool CanInvestStrength => StatPoints > 0 && Strength < maxStrength && player.CanRaiseAttackWithStrength;
        public event Action Changed;

        /// <summary>회차 시작 전에 수치 범위와 획득 가능한 총 포인트를 검증합니다.</summary>
        public PlayerGrowthBrick(PlayerState player, int maxLevel, int baseXp, int xpStep,
            int statGrant, int skillGrant, int maxStrength)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            if (maxLevel < 1 || baseXp < 1 || xpStep < 0 || statGrant < 0 || skillGrant < 0 ||
                maxStrength < player.Strength ||
                (long)(maxLevel - 1) * Math.Max(statGrant, skillGrant) > int.MaxValue)
            {
                throw new ArgumentException("성장 설정의 레벨·XP·포인트·힘 범위를 확인하세요.");
            }
            this.maxLevel = maxLevel;
            this.baseXp = baseXp;
            this.xpStep = xpStep;
            this.statGrant = statGrant;
            this.skillGrant = skillGrant;
            this.maxStrength = maxStrength;
        }

        /// <summary>처치 보상을 적용하고 초과 XP로 오른 모든 레벨의 포인트를 함께 지급합니다.</summary>
        public void GrantKillXp(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0 || Level == maxLevel)
            {
                return;
            }

            Xp += amount;
            while (Level < maxLevel && Xp >= RequiredXp)
            {
                Xp -= RequiredXp;
                Level++;
                StatPoints += statGrant;
                SkillPoints += skillGrant;
            }

            if (Level == maxLevel)
            {
                Xp = 0;
            }

            NotifyChanged();
        }

        /// <summary>남은 포인트와 상한이 허용하면 포인트 하나를 힘 하나로 바꿉니다.</summary>
        public bool TryInvestStrength()
        {
            if (!CanInvestStrength)
            {
                return false;
            }

            StatPoints--;
            player.ChangeStrength(1);
            NotifyChanged();
            return true;
        }

        internal ProgressSnapshot Capture(long balance)
        {
            return new ProgressSnapshot
            {
                schema = 1, level = Level, xp = Xp, stats = StatPoints, skills = SkillPoints,
                invested = player.InvestedStrength, gold = balance
            };
        }

        internal void Restore(ProgressSnapshot data, WeaponInventoryBrick bag, GoldWalletBrick wallet)
        {
            if (data.schema != 1 || data.level < 1 || data.level > maxLevel || data.gold < 0 ||
                data.xp < 0 || (data.level == maxLevel ? data.xp != 0 : data.xp >= baseXp + (long)(data.level - 1) * xpStep) ||
                data.stats < 0 || data.invested < 0 || data.invested > maxStrength - Strength ||
                data.stats + (long)data.invested != (data.level - 1) * statGrant ||
                data.skills != (data.level - 1) * skillGrant || data.weapons == null)
            {
                throw new ArgumentException("진행도 형식 또는 성장 규칙 불일치");
            }
            bag.Import(data, Strength + data.invested);
            Level = data.level;
            Xp = data.xp;
            StatPoints = data.stats;
            SkillPoints = data.skills;
            player.ChangeStrength(data.invested);
            wallet.Credit(data.gold);
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (Changed == null)
            {
                return;
            }

            foreach (Action observer in Changed.GetInvocationList())
            {
                try
                {
                    observer();
                }
                catch (Exception error)
                {
                    System.Diagnostics.Trace.TraceError(error.ToString());
                }
            }
        }
    }
}
