using System;

namespace TopXTop.Combat
{
    /// <summary>교전 중 적의 모션과 적중 시점을 구분하고 적중 한 번마다 피로도를 올립니다.</summary>
    public sealed class FatigueBrick
    {
        internal enum AttackStep { None, Swing, Hit }

        private const int WindupMs = 350;
        private const int AttackIntervalMs = 1900;
        private readonly int firstHitDelayMs;
        private readonly float gainPerHit;
        private readonly float penalty;
        private long nextHitAtMs = -1;
        private bool swingStarted;

        internal float Points { get; private set; }
        internal float Ratio => Points / 100f;
        internal float Speed => 1 - Ratio * penalty;

        /// <summary>첫 피격까지의 시간, 한 번 맞을 때 쌓이는 점수와 최대 감속 비율을 받습니다.</summary>
        public FatigueBrick(int firstHitDelayMs, float gainPerHit, float penalty)
        {
            if (firstHitDelayMs < 500 || !(gainPerHit > 0 && gainPerHit <= 100) ||
                !(penalty >= 0 && penalty <= .5f))
            {
                throw new ArgumentException("첫 피격 시간과 피격당 피로도, 감속 비율을 확인하세요.");
            }
            this.firstHitDelayMs = firstHitDelayMs;
            this.gainPerHit = gainPerHit;
            this.penalty = penalty;
        }

        /// <summary>현재 적을 처음 때렸을 때만 적의 첫 공격을 예약합니다.</summary>
        internal void FirstHit(long now)
        {
            if (nextHitAtMs < 0)
            {
                nextHitAtMs = AttackTimingBrick.AddTime(now, firstHitDelayMs);
            }
        }

        /// <summary>동일한 적이 살아 있는 동안만 호출합니다. 프레임이 밀려도 한 번만 적중합니다.</summary>
        internal AttackStep Advance(long now, int reduction = 0)
        {
            if (nextHitAtMs < 0)
            {
                return AttackStep.None;
            }
            if (now >= nextHitAtMs)
            {
                Points = Math.Min(100f, Points + gainPerHit * ((100 - reduction) / 100f));
                nextHitAtMs = AttackTimingBrick.AddTime(now, AttackIntervalMs);
                swingStarted = false;
                return AttackStep.Hit;
            }
            if (!swingStarted && now >= nextHitAtMs - WindupMs)
            {
                swingStarted = true;
                return AttackStep.Swing;
            }
            return AttackStep.None;
        }

        internal void Disengage()
        {
            nextHitAtMs = -1;
            swingStarted = false;
        }

        internal void Rest()
        {
            Disengage();
            Points = 0;
        }
    }
}
