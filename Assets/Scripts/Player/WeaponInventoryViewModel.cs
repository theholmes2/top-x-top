using System;
using System.Collections.Generic;
using TopXTop.Difficulty;
using R3;

namespace TopXTop.Player
{
    /// <summary>무기 보유 상태와 시설 명령, 거래 미리보기를 화면에 전달합니다.</summary>
    public sealed class WeaponInventoryViewModel : IDisposable
    {
        private readonly WeaponInventoryBrick Bag;
        private readonly BlacksmithBrick Smith;
        readonly GoldWalletBrick wallet;
        readonly PlayerGrowthBrick growth;
        readonly PlayerState player;
        readonly LocationBrick location;
        readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        internal bool InForge => location.InForge;
        internal bool Busy => location.Busy || location.Current == LocationType.Title;
        internal long Balance => wallet.Balance;

        /// <summary>보유량과 성장 및 장소 변경을 관찰합니다.</summary>
        public WeaponInventoryViewModel(
            WeaponInventoryBrick inventory,
            BlacksmithBrick smith,
            GoldWalletBrick wallet,
            PlayerGrowthBrick growth,
            PlayerState player,
            LocationBrick location)
        {
            Bag = inventory;
            Smith = smith;
            this.wallet = wallet;
            this.growth = growth;
            this.player = player;
            this.location = location;
            Bag.Changed += Refresh;
            growth.Changed += Refresh;
            wallet.Changed += Gold;
            location.Changed += Refresh;
        }

        internal void Sort(int mode, bool reverse)
        {
            Bag.Sort(mode, reverse, player.InvestedStrength);
        }

        internal bool Equipable(WeaponKey key) => Bag.CanEquip(key, growth.Level, player.Strength);
        internal void Equip(WeaponKey key) => Bag.Equip(key, growth.Level, player.Strength);
        internal string WeaponName(WeaponKey key) => Bag.Definition(key.Id).Name;
        internal string Name(WeaponKey k) => Bag.Definition(k.Id).Name + " +" + k.Rank;
        internal string Details(WeaponKey key)
        {
            var d = Bag.Definition(key.Id);
            long Attack(int rank) => Math.Min(int.MaxValue, Bag.Attack(key.Id, rank, player.InvestedStrength));
            string next = key.Rank == WeaponInventoryBrick.MaxRank ? "최대 강화" : $"강화 후 공격력 {Attack(key.Rank + 1)}   비용 {Bag.Cost(key)} G";
            return $"{Name(key)}   공격력 {Attack(key.Rank)}\n레벨 {growth.Level}/{d.Level}   힘 {player.Strength}/{d.Strength}\n{next}\n보유 {Balance} G";
        }

        internal WeaponKey? CurrentWeapon => Bag.Equipped;
        internal WeaponKey? Held => Smith.Held;
        internal bool CanUpgrade => Smith.CanUpgrade;

        internal void Accept(WeaponKey key) => Smith.Accept(key);
        internal void Return() => Smith.Return();
        internal (int up, int stay, int drop) Odds(int rank) => Smith.Rates.Odds(rank);
        internal long Cost(WeaponKey key) => Bag.Cost(key);
        internal long Attack(WeaponKey key, int rank) => Math.Min(int.MaxValue, Bag.Attack(key.Id, rank, player.InvestedStrength));
        internal void Upgrade() => Smith.Upgrade();
        internal void ToggleLock(WeaponKey key) => Bag.ToggleLock(key);
        internal void Read(WeaponKey key) => Bag.Read(key);
        internal bool IsLocked(WeaponKey key) => Bag.IsLocked(key);
        internal bool IsFresh(WeaponKey key) => Bag.IsFresh(key);
        internal bool Equipped(WeaponKey key) => Bag.Equipped.Equals(key);
        internal long Price(WeaponKey key) => Bag.Price(key);
        internal int Count(WeaponKey key) => Bag.Count(key);
        internal int Available(WeaponKey key) => Bag.Available(key);
        internal WeaponKey? At(int index) => Bag.Layout.At(index);
        internal int Rows => Bag.Layout.Rows;

        /// <summary>가방의 빈칸을 건너뛰고 배치 순서대로 대장간 목록을 채웁니다.</summary>
        internal void CopyOwnedTo(List<WeaponKey> destination, int sort, bool reverse)
        {
            Bag.Layout.CopyForForge(destination, sort, reverse, Bag, player.InvestedStrength);
        }

        internal void Move(WeaponKey key, int index) => Bag.Move(key, index);
        internal void Compact()
        {
            Bag.Compact();
        }

        internal WeaponInventoryBrick.Quote Preview(Dictionary<WeaponKey, int> request, bool sale) => new WeaponInventoryBrick.Quote(Bag, request, sale);
        internal bool Trade(WeaponInventoryBrick.Quote quote) => Bag.Release(quote, wallet);
        void Gold(long value) => Refresh();
        internal void Refresh() => changed.OnNext(Unit.Default);
        /// <summary>모델 수명에 맞춰 모든 관찰을 해제합니다.</summary>
        public void Dispose()
        {
            Bag.Changed -= Refresh;
            growth.Changed -= Refresh;
            wallet.Changed -= Gold;
            location.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
