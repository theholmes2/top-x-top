using System;

namespace TopXTop.Enemy
{
    /// <summary>등장 시간과 접근 비율로 페이드 진행도를 계산하며 개체 상태를 보관하지 않습니다.</summary>
    public sealed class SpawnFadeBrick
    {
        /// <summary>빈 전투 줄에 진입하는 적의 페이드 시간(초)입니다.</summary>
        private readonly float emptyLaneSeconds;

        /// <summary>앞에 적이 있는 줄에 합류하는 적의 페이드 시간(초)입니다.</summary>
        private readonly float queuedSeconds;

        /// <summary>빈 줄 진입과 뒤 칸 합류에 사용할 두 페이드 시간을 받습니다.</summary>
        public SpawnFadeBrick(float emptyLaneSeconds, float queuedSeconds)
        {
            if (!(emptyLaneSeconds > 0f) || float.IsInfinity(emptyLaneSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(emptyLaneSeconds));
            }

            if (!(queuedSeconds > 0f) || float.IsInfinity(queuedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(queuedSeconds));
            }

            this.emptyLaneSeconds = emptyLaneSeconds;
            this.queuedSeconds = queuedSeconds;
        }

        /// <summary>등장 당시 줄 상태에 맞는 시간으로 다음 경과 초와 페이드 진행률을 구합니다.</summary>
        public (float Elapsed, float Fraction) Advance(
            bool hasEnemiesAhead,
            float elapsed,
            float seconds,
            float approachFraction)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds) ||
                !(approachFraction >= 0f && approachFraction <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            float duration = hasEnemiesAhead ? queuedSeconds : emptyLaneSeconds;
            float approached = elapsed + (duration - elapsed) * approachFraction;
            float next = Math.Min(duration, Math.Max(elapsed + seconds, approached));
            return (next, next / duration);
        }
    }
}
