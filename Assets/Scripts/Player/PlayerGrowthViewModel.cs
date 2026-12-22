using System;
using R3;

namespace TopXTop.Player
{
    /// <summary>성장 화면이 함께 표시할 수치를 캡처하고 힘 투자 명령을 전달합니다.</summary>
    public sealed class PlayerGrowthViewModel : IDisposable
    {
        /// <summary>한 번의 처치 또는 투자 확정 이후의 표시값입니다.</summary>
        public readonly struct Values
        {
            public readonly int Level;
            public readonly long Xp;
            public readonly long RequiredXp;
            public readonly int StatPoints;
            public readonly int SkillPoints;
            public readonly int Strength;
            public readonly int Attack;
            public readonly bool CanInvestStrength;

            internal Values(PlayerGrowthBrick growth)
            {
                Level = growth.Level;
                Xp = growth.Xp;
                RequiredXp = growth.RequiredXp;
                StatPoints = growth.StatPoints;
                SkillPoints = growth.SkillPoints;
                Strength = growth.Strength;
                Attack = growth.Attack;
                CanInvestStrength = growth.CanInvestStrength;
            }
        }

        private readonly PlayerGrowthBrick growth;
        private readonly WeaponInventoryBrick inventory;
        private readonly GoldWalletBrick wallet;
        private readonly ReactiveProperty<long> gold;
        public Observable<long> Gold => gold;
        private readonly ReactiveProperty<Values> state;
        public Observable<Values> State => state;

        /// <summary>현재 성장 상태부터 관찰합니다.</summary>
        public PlayerGrowthViewModel(PlayerGrowthBrick growth, GoldWalletBrick wallet,
            WeaponInventoryBrick inventory = null)
        {
            this.growth = growth ?? throw new ArgumentNullException(nameof(growth));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            gold = new ReactiveProperty<long>(wallet.Balance);
            wallet.Changed += RefreshGold;
            state = new ReactiveProperty<Values>(new Values(growth));
            growth.Changed += Refresh;
            this.inventory = inventory;
            if (inventory != null)
            {
                inventory.Changed += Refresh;
            }
        }

        private void RefreshGold(long balance) => gold.Value = balance;

        private void Refresh()
        {
            state.Value = new Values(growth);
        }

        /// <summary>클릭 시점의 잔액과 투자 한도를 검사합니다.</summary>
        public void InvestStrength()
        {
            growth.TryInvestStrength();
        }

        /// <summary>전투 화면 수명이 끝나면 관찰을 종료합니다.</summary>
        public void Dispose()
        {
            if (inventory != null)
            {
                inventory.Changed -= Refresh;
            }
            growth.Changed -= Refresh;
            wallet.Changed -= RefreshGold;
            gold.Dispose();
            state.Dispose();
        }
    }
}
