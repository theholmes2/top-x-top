using System;
using R3;

namespace TopXTop.Player
{
    /// <summary>선택한 검의 장착 조건과 강화 전후 값을 제공하고 사용자 명령을 실행합니다.</summary>
    public sealed class WeaponInventoryViewModel : IDisposable
    {
        private readonly WeaponInventoryBrick inventory;
        private readonly PlayerGrowthBrick growth;
        private readonly GoldWalletBrick wallet;
        private readonly PlayerState player;
        private readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        internal SwordId Selected { get; private set; }
        private int Rank => inventory.Rank(Selected);
        private SwordDefinition Sword => inventory.Definition(Selected);
        internal bool CanEquip => Selected != inventory.Equipped &&
            inventory.MeetsRequirements(Selected, growth.Level, player.Strength);
        internal bool CanUpgrade => Rank < WeaponInventoryBrick.MaxRank && wallet.Balance >= inventory.Cost(Selected);

        /// <summary>현재 세션의 장비·성장·골드 변화를 관찰합니다.</summary>
        public WeaponInventoryViewModel(WeaponInventoryBrick inventory, PlayerGrowthBrick growth,
            GoldWalletBrick wallet, PlayerState player)
        {
            this.inventory = inventory;
            this.growth = growth;
            this.wallet = wallet;
            this.player = player;
            inventory.Changed += Refresh;
            growth.Changed += Refresh;
            wallet.Changed += OnGold;
        }

        internal string Row(SwordId id)
        {
            string equipped = id == inventory.Equipped ? " [장착 중]" : "";
            string cursor = id == Selected ? "> " : "";
            return $"{cursor}{inventory.Definition(id).Name} +{inventory.Rank(id)}{equipped}";
        }

        private long Preview(int rank)
        {
            return Math.Min(int.MaxValue, inventory.Attack(Selected, rank, player.InvestedStrength));
        }

        internal string Details()
        {
            string conditions = $"레벨 {growth.Level}/{Sword.Level}    힘 {player.Strength}/{Sword.Strength}";
            string comparison = $"현재 공격력 {player.Attack}    장착 시 {Preview(Rank)}";
            decimal scale = inventory.Scale(Selected, Rank) / 10m;
            string balance = $"보유 골드 {wallet.Balance}";
            if (Rank == WeaponInventoryBrick.MaxRank)
            {
                return $"{conditions}\n{comparison}\n힘 계수 {scale:0.0}    최대 강화\n{balance}";
            }
            decimal next = inventory.Scale(Selected, Rank + 1) / 10m;
            long cost = inventory.Cost(Selected);
            string missing = wallet.Balance < cost ? $" ({cost - wallet.Balance} 부족)" : "";
            return $"{conditions}\n{comparison}\n강화 시 공격력 {Preview(Rank)} → {Preview(Rank + 1)}" +
                $"    힘 계수 {scale:0.0} → {next:0.0}\n{balance}    비용 {cost}{missing}";
        }

        internal void Select(SwordId id)
        {
            Selected = id;
            Refresh();
        }

        internal void Equip()
        {
            inventory.TryEquip(Selected, growth.Level, player.Strength);
        }

        internal void Upgrade()
        {
            inventory.TryUpgrade(Selected, wallet);
        }

        private void OnGold(long _) => Refresh();
        private void Refresh() => changed.OnNext(Unit.Default);

        /// <summary>화면 Scope가 종료되면 상태 관찰을 정리합니다.</summary>
        public void Dispose()
        {
            inventory.Changed -= Refresh;
            growth.Changed -= Refresh;
            wallet.Changed -= OnGold;
            changed.Dispose();
        }
    }
}
