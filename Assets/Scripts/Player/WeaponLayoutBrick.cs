using System;
using System.Collections.Generic;

namespace TopXTop.Player
{
    /// <summary>보유량과 별도로 가방의 빈칸, 획득 순서와 수동 배치를 보관합니다.</summary>
    internal sealed class WeaponLayoutBrick
    {
        readonly List<WeaponKey?> slots = new List<WeaponKey?>();
        readonly Dictionary<WeaponKey, long> order = new Dictionary<WeaponKey, long>();
        long serial;
        bool sorted;
        internal int Rows => Math.Max(3, (slots.Count + 3) / 4);

        internal WeaponKey? At(int i) => i >= 0 && i < slots.Count ? slots[i] : null;
        internal int Index(WeaponKey key) => slots.IndexOf(key);
        internal void Add(WeaponKey key, int preferred = -1, long sequence = 0)
        {
            if (order.ContainsKey(key))
            {
                return;
            }
            serial = Math.Max(serial, sequence);
            order.Add(key, sequence == 0 ? ++serial : sequence);
            int slot = preferred >= 0 && !At(preferred).HasValue ? preferred : sorted && preferred < 0 ? -1 : slots.IndexOf(null);
            Put(slot < 0 ? slots.Count : slot, key);
        }

        void Put(int index, WeaponKey? key)
        {
            while (slots.Count <= index)
                {
                slots.Add(null);
            }
            slots[index] = key;
        }

        internal long Sequence(WeaponKey key) => order[key];
        internal void Remove(WeaponKey key)
        {
            slots[Index(key)] = null;
            order.Remove(key);
        }

        internal void Move(WeaponKey key, int index)
        {
            int from = Index(key);
            if (from < 0 || index < 0 || index >= Rows * 4)
            {
                return;
            }
            slots[from] = At(index);
            Put(index, key);
            sorted = false;
        }

        internal void Compact()
        {
            slots.RemoveAll(k => !k.HasValue);
        }

        internal void Sort(int mode, bool reverse, WeaponInventoryBrick bag, long strength)
        {
            Compact();
            slots.Sort((a, b) => Compare(a.Value, b.Value, mode, reverse, bag, strength));
            sorted = true;
        }

        /// <summary>가방의 빈칸과 수동 배치를 보존하며 대장간 표시 목록만 정렬합니다.</summary>
        internal void CopyForForge(List<WeaponKey> result, int mode, bool reverse,
            WeaponInventoryBrick bag, long strength)
        {
            result.Clear();
            foreach (var slot in slots)
            {
                if (slot.HasValue)
                {
                    result.Add(slot.Value);
                }
            }
            if (mode >= 0)
            {
                result.Sort((x, y) => Compare(x, y, mode, reverse, bag, strength));
            }
        }

        private int Compare(WeaponKey x, WeaponKey y, int mode, bool reverse,
            WeaponInventoryBrick bag, long strength)
        {
            int diff = mode switch
            {
                0 => string.CompareOrdinal(bag.Definition(x.Id).Name, bag.Definition(y.Id).Name),
                1 => bag.Attack(x.Id, x.Rank, strength).CompareTo(bag.Attack(y.Id, y.Rank, strength)),
                2 => x.Rank.CompareTo(y.Rank),
                _ => 0
            };
            if (diff == 0)
            {
                diff = order[x].CompareTo(order[y]);
            }
            return reverse ? -diff : diff;
        }
    }
}
