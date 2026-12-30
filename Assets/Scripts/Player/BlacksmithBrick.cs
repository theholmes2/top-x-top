using System;
using TopXTop.Difficulty;

namespace TopXTop.Player
{
    /// <summary>화면과 독립적으로 위탁한 검 한 자루의 강화와 반환을 책임집니다.</summary>
    public sealed class BlacksmithBrick : IDisposable
    {
        readonly WeaponInventoryBrick bag;
        readonly GoldWalletBrick wallet;
        readonly LocationBrick location;
        internal EnhancementBrick Rates { get; }
        bool equipped, locked, working;
        int slot;
        long sequence;
        internal WeaponKey? Held { get; private set; }

        /// <summary>장소를 떠나는 즉시 장비를 돌려주도록 연결합니다.</summary>
        public BlacksmithBrick(WeaponInventoryBrick inventory, GoldWalletBrick wallet, LocationBrick location, EnhancementBrick rates)
        {
            Rates = rates;
            bag = inventory;
            this.wallet = wallet;
            this.location = location;
            location.Changed += OnTravel;
        }

        internal void Export(ProgressSnapshot data)
        {
            bag.Export(data);
            if (Held is not WeaponKey key)
            {
                return;
            }
            var row = data.weapons.Find(item => item.Key.Equals(key));
            if (row == null)
            {
                int index = slot;
                while (data.weapons.Exists(item => item.slot == index))
                {
                    index++;
                }
                row = new ProgressSnapshot.Stack { id = (int)key.Id, rank = key.Rank, slot = index, order = sequence };
                data.weapons.Add(row);
            }
            row.quantity++;
            row.equipped |= equipped;
            row.locked |= locked;
        }

        void OnTravel()
        {
            if (!location.InForge)
            {
                Return();
            }
        }

        internal void Accept(WeaponKey key)
        {
            if (!location.InForge || Held.HasValue || bag.Count(key) == 0)
            {
                return;
            }
            slot = bag.Layout.Index(key);
            sequence = bag.Layout.Sequence(key);
            equipped = bag.Equipped.Equals(key);
            locked = bag.IsLocked(key);
            Held = key;
            bag.Take(key, equipped);
        }

        internal bool CanUpgrade => location.InForge && Held is WeaponKey k && k.Rank < WeaponInventoryBrick.MaxRank && wallet.Balance >= bag.Cost(k);

        internal void Upgrade()
        {
            if (working || !CanUpgrade)
            {
                return;
            }
            working = true;
            try
            {
                var key = Held.Value;
                Held = new WeaponKey(key.Id, Rates.Roll(key.Rank));
                wallet.Spend(bag.Cost(key));
            }
            finally
            {
                working = false;
            }
        }

        internal void Return()
        {
            if (!Held.HasValue)
            {
                return;
            }
            var key = Held.Value;
            Held = null;
            bag.Restore(key, slot, sequence, equipped, locked);
        }

        /// <summary>종료 시 아직 맡고 있는 장비만 반환합니다.</summary>
        public void Dispose()
        {
            location.Changed -= OnTravel;
            Return();
        }
    }
}
