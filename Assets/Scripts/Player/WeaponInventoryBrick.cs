using System;

namespace TopXTop.Player
{
    /// <summary>네 자루의 장착과 개별 강화 상태를 소유하고 무기의 공격력을 계산합니다.</summary>
    public sealed class WeaponInventoryBrick
    {
        public const int MaxRank = 10;
        private readonly SwordDefinition[] swords = new SwordDefinition[4];
        private readonly int[] ranks = new int[4];
        private readonly int referenceStrength;
        internal event Action Changed;
        public SwordId Equipped { get; private set; } = SwordId.Basic;

        /// <summary>시작 전에 네 종류의 정의와 기본 검 착용 조건을 확인합니다.</summary>
        public WeaponInventoryBrick(SwordDefinition[] definitions, int referenceStrength, int startingStrength)
        {
            if (definitions == null || definitions.Length != swords.Length || referenceStrength < 0)
            {
                throw new ArgumentException("검 네 종류와 기준 힘을 확인하세요.");
            }

            this.referenceStrength = referenceStrength;
            foreach (var sword in definitions)
            {
                int index = (int)sword.Id;
                if ((uint)index >= swords.Length || swords[index].Name != null ||
                    string.IsNullOrWhiteSpace(sword.Name) || sword.Level < 1 || sword.Strength < 0 ||
                    sword.BaseAttack < 0 || sword.ScaleTenths < 1 || sword.GainTenths < 1 ||
                    sword.FirstCost < 1 || (long)sword.GainTenths * MaxRank + sword.ScaleTenths > int.MaxValue)
                {
                    throw new ArgumentException($"검 정의 오류: {sword.Name} ({sword.Id})");
                }
                swords[index] = sword;
            }

            if (!MeetsRequirements(Equipped, 1, startingStrength))
            {
                throw new ArgumentException("시작 레벨과 힘으로 기본 검을 장착할 수 있어야 합니다.");
            }
        }

        internal SwordDefinition Definition(SwordId id) => swords[(int)id];
        internal int Rank(SwordId id) => ranks[(int)id];
        internal long Cost(SwordId id) => (Rank(id) + 1L) * Definition(id).FirstCost;

        internal int Scale(SwordId id, int rank)
        {
            var sword = Definition(id);
            return sword.ScaleTenths + rank * sword.GainTenths;
        }

        internal long Attack(SwordId id, int rank, long investedStrength)
        {
            long strength = Math.Max(0, referenceStrength + investedStrength);
            return Definition(id).BaseAttack + strength * Scale(id, rank) / 10;
        }

        internal bool MeetsRequirements(SwordId id, int level, int strength)
        {
            var sword = Definition(id);
            return level >= sword.Level && strength >= sword.Strength;
        }

        internal bool TryEquip(SwordId id, int level, int strength)
        {
            if (id == Equipped || !MeetsRequirements(id, level, strength))
            {
                return false;
            }
            Equipped = id;
            Changed?.Invoke();
            return true;
        }

        internal bool TryUpgrade(SwordId id, GoldWalletBrick wallet)
        {
            if (Rank(id) >= MaxRank || wallet.Balance < Cost(id))
            {
                return false;
            }
            long cost = Cost(id);
            ranks[(int)id]++;
            wallet.Spend(cost);
            Changed?.Invoke();
            return true;
        }
    }
}
