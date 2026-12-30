using System.Collections.Generic;
using TopXTop.Difficulty;
using System;

namespace TopXTop.Player
{
    /// <summary>무기 묶음별 수량과 장착 상태를 소유하고 무기의 공격력을 계산합니다.</summary>
    public sealed class WeaponInventoryBrick
    {
        public const int MaxRank = 10;
        private readonly SwordDefinition[] swords = new SwordDefinition[4];
        private readonly Dictionary<WeaponKey, int> counts = new Dictionary<WeaponKey, int>();
        private readonly LocationBrick location;
        internal IEnumerable<WeaponKey> Keys => counts.Keys;

        private readonly int referenceStrength;
        internal event Action Changed;
        public WeaponKey? Equipped { get; private set; } = new WeaponKey(SwordId.Basic);

        /// <summary>시작 전에 네 종류의 정의와 기본 검 착용 조건을 확인합니다.</summary>
        public WeaponInventoryBrick(
            SwordDefinition[] definitions,
            int referenceStrength,
            int startingStrength,
            LocationBrick location)
        {
            if (definitions == null || definitions.Length != swords.Length || referenceStrength < 0)
            {
                throw new ArgumentException("검 네 종류와 기준 힘을 확인하세요.");
            }

            this.location = location ?? throw new ArgumentNullException(nameof(location));
            counts.Add(Equipped.Value, 1);
            Layout.Add(Equipped.Value);
            this.referenceStrength = referenceStrength;
            foreach (var sword in definitions)
            {
                int index = (int)sword.Id;
                if ((uint)index >= swords.Length || swords[index].Name != null || string.IsNullOrWhiteSpace(sword.Name) || sword.Level < 1 || sword.Strength < 0 || sword.BaseAttack < 0 || sword.ScaleTenths < 1 || sword.GainTenths < 1 || sword.SellPrice < 1 || sword.FirstCost < 1 || (long)sword.GainTenths * MaxRank + sword.ScaleTenths > int.MaxValue)
                {
                    throw new ArgumentException($"검 정의 오류: {sword.Name} ({sword.Id})");
                }

                swords[index] = sword;
            }

            if (!MeetsRequirements(Equipped.Value.Id, 1, startingStrength))
            {
                throw new ArgumentException("시작 레벨과 힘으로 기본 검을 장착할 수 있어야 합니다.");
            }
        }

        internal SwordDefinition Definition(SwordId id) => swords[(int)id];
        internal int Count(WeaponKey key) => counts.TryGetValue(key, out int count) ? count : 0;
        internal long Cost(WeaponKey key) => (key.Rank + 1L) * Definition(key.Id).FirstCost;
        internal long Price(WeaponKey key)
        {
            var sword = Definition(key.Id);
            long spent = (long)sword.FirstCost * key.Rank * (key.Rank + 1) / 2;
            return sword.SellPrice + spent * 3 / 10;
        }

        internal void Export(ProgressSnapshot state)
        {
            foreach (var key in Keys)
            {
                state.weapons.Add(new ProgressSnapshot.Stack
                {
                    id = (int)key.Id, rank = key.Rank, quantity = Count(key),
                    equipped = Equipped.Equals(key), locked = IsLocked(key), fresh = IsFresh(key),
                    slot = Layout.Index(key), order = Layout.Sequence(key)
                });
            }
        }

        internal void Import(ProgressSnapshot state, int strength)
        {
            var keys = new HashSet<WeaponKey>();
            var slots = new HashSet<int>();
            WeaponKey? selected = null;
            foreach (var row in state.weapons)
            {
                if (row == null || (uint)row.id >= swords.Length || (uint)row.rank > MaxRank ||
                    row.quantity <= 0 || row.quantity == int.MaxValue || (uint)row.slot > 4096 ||
                    row.order < 1 || row.order >= long.MaxValue || !keys.Add(row.Key) || !slots.Add(row.slot))
                {
                    throw new ArgumentException("무기 저장 데이터 오류");
                }
                if (row.equipped)
                {
                    if (selected.HasValue || !MeetsRequirements(row.Key.Id, state.level, strength))
                    {
                        throw new ArgumentException("장착 조건 오류");
                    }
                    selected = row.Key;
                }
            }
            Equipped = selected ?? throw new ArgumentException("장착 무기 누락");
            counts.Clear();
            Locked.Clear();
            Fresh.Clear();
            Layout = new WeaponLayoutBrick();
            foreach (var row in state.weapons)
            {
                counts.Add(row.Key, row.quantity);
                Layout.Add(row.Key, row.slot, row.order);
                if (row.locked)
                {
                    Locked.Add(row.Key);
                }
                if (row.fresh)
                {
                    Fresh.Add(row.Key);
                }
            }
            Changed?.Invoke();
        }

        internal void Acquire(SwordId id)
        {
            var key = new WeaponKey(id);
            Layout.Add(key);
            Fresh.Add(key);
            counts[key] = checked(Count(key) + 1);
            Changed?.Invoke();
        }

        internal WeaponLayoutBrick Layout { get; private set; } = new WeaponLayoutBrick();
        private readonly HashSet<WeaponKey> Fresh = new HashSet<WeaponKey>();
        private readonly HashSet<WeaponKey> Locked = new HashSet<WeaponKey>();
        internal bool InCustody { get; private set; }

        internal void Take(WeaponKey key, bool equipped)
        {
            InCustody = true;
            if (equipped)
            {
                Equipped = null;
            }

            Remove(key, 1);
            Changed?.Invoke();
        }

        internal void Restore(WeaponKey key, int slot, long sequence, bool equipped, bool locked)
        {
            Layout.Add(key, slot, sequence);
            counts[key] = Count(key) + 1;
            if (locked)
            {
                Locked.Add(key);
            }

            if (equipped)
            {
                Equipped = key;
            }

            InCustody = false;
            Changed?.Invoke();
        }

        void Remove(WeaponKey key, int quantity)
        {
            counts[key] -= quantity;
            if (counts[key] == 0)
            {
                counts.Remove(key);
                Layout.Remove(key);
                Locked.Remove(key);
                Fresh.Remove(key);
            }
        }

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

        internal bool CanEquip(WeaponKey key, int level, int strength)
        {
            return !location.Busy && location.Current != LocationType.Title && Count(key) > 0 && !Equipped.Equals(key) && !InCustody && MeetsRequirements(key.Id, level, strength);
        }

        internal void Equip(WeaponKey key, int level, int strength)
        {
            if (CanEquip(key, level, strength))
            {
                Equipped = key;
                Changed?.Invoke();
            }
        }

        internal int Available(WeaponKey key)
        {
            if (location.Busy || location.Current == LocationType.Title || InCustody || Locked.Contains(key))
            {
                return 0;
            }

            return Count(key) - (Equipped.Equals(key) ? 1 : 0);
        }

        internal bool IsLocked(WeaponKey key) => Locked.Contains(key);
        internal bool IsFresh(WeaponKey key) => Fresh.Contains(key);
        internal void Read(WeaponKey key)
        {
            if (Fresh.Remove(key))
                {
                Changed?.Invoke();
            }
        }

        internal void ToggleLock(WeaponKey key)
        {
            if (location.Busy || InCustody || Count(key) == 0)
                {
                return;
            }
            if (!Locked.Add(key))
                {
                Locked.Remove(key);
            }
            Changed?.Invoke();
        }

        internal void Sort(int mode, bool reverse, int strength)
        {
            Layout.Sort(mode, reverse, this, strength);
            Changed?.Invoke();
        }

        internal void Compact()
        {
            Layout.Compact();
            Changed?.Invoke();
        }

        internal void Move(WeaponKey key, int index)
        {
            if (location.Busy || InCustody || Count(key) == 0)
                {
                return;
            }
            Layout.Move(key, index);
            Changed?.Invoke();
        }

        /// <summary>보여 준 수량과 처분 가능 수량을 보관해 확정 직전에 다시 대조합니다.</summary>
        internal sealed class Quote
        {
            internal readonly Dictionary<WeaponKey, int> Items;
            internal readonly Dictionary<WeaponKey, (int, int)> Before = new Dictionary<WeaponKey, (int, int)>();
            internal readonly decimal Total;
            internal readonly long Quantity;
            internal readonly bool Sale;
            internal Quote(WeaponInventoryBrick owner, Dictionary<WeaponKey, int> items, bool sale)
            {
                Items = new Dictionary<WeaponKey, int>(items);
                Sale = sale;
                foreach (var pair in Items)
                {
                    Before.Add(pair.Key, (owner.Count(pair.Key), owner.Available(pair.Key)));
                    Quantity += pair.Value;
                    Total += (decimal)owner.Price(pair.Key) * pair.Value;
                }
            }
        }

        internal bool Release(Quote quote, GoldWalletBrick wallet)
        {
            var request = quote.Items;
            bool sell = quote.Sale;
            foreach (var pair in quote.Before)
            {
                if (pair.Value != (Count(pair.Key), Available(pair.Key)))
                    {
                    return false;
                }
            }

            if (request.Count == 0 || (sell && !location.InForge))
            {
                return false;
            }

            long total = 0;
            foreach (var item in request)
            {
                if (item.Value <= 0 || item.Value > Available(item.Key))
                {
                    return false;
                }

                if (sell)
                {
                    long price = Price(item.Key);
                    if (item.Value > (long.MaxValue - wallet.Balance - total) / price)
                    {
                        return false;
                    }

                    total += price * item.Value;
                }
            }

            foreach (var item in request)
            {
                Remove(item.Key, item.Value);
            }

            if (sell)
            {
                wallet.Credit(total);
            }

            Changed?.Invoke();
            return true;
        }
    }
}
