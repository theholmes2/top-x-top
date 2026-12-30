using System;

namespace TopXTop.Player
{
    /// <summary>같은 종류와 강화 단계의 무기를 한 묶음으로 식별합니다.</summary>
    public readonly struct WeaponKey : IEquatable<WeaponKey>
    {
        internal readonly SwordId Id;
        internal readonly int Rank;

        internal WeaponKey(SwordId id, int rank = 0)
        {
            Id = id;
            Rank = rank;
        }

        /// <summary>종류와 강화 단계가 모두 같을 때만 같은 묶음입니다.</summary>
        public bool Equals(WeaponKey other) => Id == other.Id && Rank == other.Rank;

        /// <summary>객체가 동일한 무기 묶음인지 확인합니다.</summary>
        public override bool Equals(object obj) => obj is WeaponKey other && Equals(other);

        /// <summary>보유 수량을 조회하는 키를 계산합니다.</summary>
        public override int GetHashCode() => HashCode.Combine(Id, Rank);
    }
}
