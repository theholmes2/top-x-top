using System;

namespace TopXTop.Simulation
{
    /// <summary>개체별 타이머를 소유하지 않고 잔상의 수명·알파·생성 간격을 계산합니다.</summary>
    public sealed class DashGhostTrailBrick
    {
        /// <summary>잔상의 총 수명 초입니다.</summary>
        public float Lifetime { get; }

        /// <summary>베기 자세의 생성 간격 초입니다.</summary>
        private readonly float slashInterval;

        /// <summary>달리기 자세의 생성 간격 초입니다.</summary>
        private readonly float dashInterval;

        /// <summary>베기 잔상의 초기 알파 배율입니다.</summary>
        private readonly float slashAlpha;

        /// <summary>달리기 잔상의 초기 알파 배율입니다.</summary>
        private readonly float dashAlpha;

        /// <summary>유한한 양수 수명·간격과 0~1 알파를 받습니다.</summary>
        public DashGhostTrailBrick(float lifetime, float slashInterval, float dashInterval,
            float slashAlpha, float dashAlpha)
        {
            if (!(lifetime > 0f) || float.IsInfinity(lifetime) ||
                !(slashInterval > 0f) || float.IsInfinity(slashInterval) ||
                !(dashInterval > 0f) || float.IsInfinity(dashInterval) ||
                !(slashAlpha >= 0f && slashAlpha <= 1f) || !(dashAlpha >= 0f && dashAlpha <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(lifetime), "잔상 수명·간격·알파를 확인해야 합니다.");
            }

            Lifetime = lifetime;
            this.slashInterval = slashInterval;
            this.dashInterval = dashInterval;
            this.slashAlpha = slashAlpha;
            this.dashAlpha = dashAlpha;
        }

        /// <summary>한 잔상의 다음 수명과 알파를 계산합니다.</summary>
        public (float Remaining, float Alpha) CalculateLife(float remaining, float initialAlpha, float seconds)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            float next = Math.Max(0f, remaining - seconds);
            return (next, initialAlpha * (next / Lifetime));
        }

        /// <summary>외부가 보관한 생성 지연을 진행하고 한 Tick에 최대 한 번 생성할지 결정합니다.</summary>
        public (float Delay, bool Emit) CalculateSample(float delay, float seconds, bool slash, bool sameSprite)
        {
            float next = delay - seconds;
            if (next > 0f || (slash && sameSprite))
            {
                return (next, false);
            }

            return (slash ? slashInterval : dashInterval, true);
        }

        /// <summary>현재 자세의 초기 알파 배율을 제공합니다.</summary>
        public float GetInitialAlpha(bool slash)
        {
            return slash ? slashAlpha : dashAlpha;
        }
    }
}
