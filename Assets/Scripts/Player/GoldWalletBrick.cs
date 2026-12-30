using System;

namespace TopXTop.Player
{
    /// <summary>현재 로컬 전투 세션의 골드를 0부터 누적합니다.</summary>
    public sealed class GoldWalletBrick
    {
        public long Balance { get; private set; }
        public event Action<long> Changed;

        internal void Spend(long amount)
        {
            if (amount <= 0 || amount > Balance)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }
            Balance -= amount;
            NotifyBalance();
        }

        private void NotifyBalance()
        {
            if (Changed == null)
            {
                return;
            }
            foreach (Action<long> observer in Changed.GetInvocationList())
            {
                try
                {
                    observer(Balance);
                }
                catch (Exception error)
                {
                    System.Diagnostics.Trace.TraceError(error.ToString());
                }
            }
        }

        /// <summary>확정된 골드를 더하고 잔액이 달라졌을 때 알립니다.</summary>
        public void Credit(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            long next = Balance + Math.Min((long)amount, long.MaxValue - Balance);
            if (next == Balance) return;
            Balance = next;
            NotifyBalance();
        }
    }
}
