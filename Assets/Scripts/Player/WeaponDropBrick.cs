using System;
using System.Collections.Generic;
using TopXTop.Enemy;

namespace TopXTop.Player
{
    /// <summary>한 번의 추첨에서 이 무기가 차지하는 확률 구간입니다.</summary>
    [Serializable]
    public struct WeaponDrop
    {
        /// <summary>획득할 검의 종류입니다.</summary>
        public SwordId Id;
        /// <summary>만분율입니다. 100은 1%입니다.</summary>
        public int Chance;
    }

    /// <summary>처치당 하나의 난수로 최대 한 자루를 선택하고 남는 확률은 미획득으로 둡니다.</summary>
    public sealed class WeaponDropBrick
    {
        private readonly Dictionary<EnemyId, WeaponDrop[]> tables = new Dictionary<EnemyId, WeaponDrop[]>();
        private readonly Random random = new Random();

        internal void Register(EnemyId enemy, WeaponDrop[] table)
        {
            int remaining = 10000;
            var ids = new HashSet<SwordId>();
            foreach (var row in table)
            {
                if (row.Chance < 0 || row.Chance > remaining ||
                    !Enum.IsDefined(typeof(SwordId), row.Id) || !ids.Add(row.Id))
                {
                    throw new ArgumentException($"{enemy}의 {row.Id} 드롭 ID와 중복, 합계 10000 이하를 확인하세요.");
                }
                remaining -= row.Chance;
            }
            tables.Add(enemy, (WeaponDrop[])table.Clone());
        }

        internal SwordId? Roll(EnemyId enemy) => Choose(tables[enemy], random.Next(10000));

        internal static SwordId? Choose(WeaponDrop[] table, int roll)
        {
            foreach (var row in table)
            {
                if (roll < row.Chance)
                {
                    return row.Id;
                }
                roll -= row.Chance;
            }
            return null;
        }
    }
}
