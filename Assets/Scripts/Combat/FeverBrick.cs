using System;

namespace TopXTop.Combat
{
    /// <summary>일반 처치로 피버를 충전하고 진격 중 개별 적의 등장과 접촉 순서를 계산합니다.</summary>
    public sealed class FeverBrick
    {
        private const long Full = 100000;
        private readonly long gain;
        private readonly int drain;
        private readonly int interval;
        private readonly int count;
        private long charge;
        private long lastMs;
        private long elapsed;

        internal int Total { get; private set; }
        internal int Hits { get; private set; }
        internal bool Running { get; private set; }
        internal bool Ready => charge == Full && !Running;
        internal float Phase => (float)elapsed / interval;
        internal float Distance => Phase * Spacing;
        internal float Spacing { get; }
        internal bool Finished => Hits == Total && elapsed >= (Total + 3L) * interval;
        internal float Fill => Running ? Math.Max(0, 1 - Phase / (Total + 3)) : (float)charge / Full;

        /// <summary>처치 충전과 초당 감소는 100점 기준이며 한 명씩 베는 간격은 밀리초입니다.</summary>
        public FeverBrick(int perKill, int decay, int count, int intervalMs, float spacing)
        {
            if (perKill < 1 || perKill > 100 || decay < 1 || count < 1 || count > 100 ||
                intervalMs < 80 || intervalMs > 1000 || !(spacing >= .25f && spacing <= 1.5f))
            {
                throw new ArgumentException("피버 충전량과 진격 설정을 확인하세요.");
            }
            gain = perKill * 1000L;
            drain = decay;
            this.count = count;
            interval = intervalMs;
            Spacing = spacing;
        }

        internal void Charge()
        {
            if (!Running)
            {
                charge = Math.Min(Full, charge + gain);
            }
        }

        internal void Advance(long nowMs)
        {
            long delta = Math.Max(0, nowMs - lastMs);
            lastMs = nowMs;
            if (Running)
            {
                long duration = (Total + 3L) * interval;
                elapsed += Math.Min(delta, duration - elapsed);
            }
            else if (!Ready)
            {
                charge = Math.Max(0, charge - Math.Min(delta, Full) * drain);
            }
        }

        internal void Begin(int existing)
        {
            Total = Math.Max(existing, count);
            Running = true;
        }

        internal bool TryStrike()
        {
            if (!Running || Hits >= Total || elapsed < (Hits + 1L) * interval)
            {
                return false;
            }
            Hits++;
            return true;
        }

        internal void Reset()
        {
            Running = false;
            charge = elapsed = 0;
            Hits = 0;
        }
    }
}
