using System;

namespace TopXTop.Simulation
{
    /// <summary>동일 폭 배경의 반복 위상과 조각별 월드 X를 계산합니다.</summary>
    public sealed class BackgroundLoopBrick
    {
        /// <summary>배경 조각 하나의 유한한 양수 폭입니다.</summary>
        private readonly float width;

        /// <summary>반복에 참여하는 조각 수입니다.</summary>
        private readonly int count;

        /// <summary>조각 폭과 두 개 이상의 조각 수를 확인합니다.</summary>
        public BackgroundLoopBrick(float width, int count)
        {
            if (!(width > 0f) || float.IsInfinity(width) || count < 2 ||
                float.IsInfinity(width * count))
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            this.width = width;
            this.count = count;
        }

        /// <summary>큰 이동에서도 전체 반복 폭 안의 다음 위상을 계산합니다.</summary>
        public float Advance(float phase, float distance)
        {
            if (phase < 0f || phase >= width * count || float.IsNaN(phase) ||
                distance < 0f || float.IsNaN(distance) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            return (float)(((double)phase + distance) % (width * count));
        }

        /// <summary>유효한 조각 번호에 해당하는 X를 씬의 왼쪽 기준점에서 계산합니다.</summary>
        public float GetX(float phase, int index, float leftX)
        {
            if (index < 0 || index >= count || float.IsNaN(leftX) || float.IsInfinity(leftX))
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            float offset = index * width - phase;
            if (offset <= -width)
            {
                offset += width * count;
            }

            return leftX + offset;
        }
    }
}
