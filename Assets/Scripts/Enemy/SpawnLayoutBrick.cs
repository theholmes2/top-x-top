using System;

namespace TopXTop.Enemy
{
    /// <summary>FIFO 칸 간격과 이동 중인 줄 뒤쪽의 등장 위치를 계산합니다.</summary>
    public sealed class SpawnLayoutBrick
    {
        /// <summary>0번 전투 자리의 X입니다.</summary>
        private readonly float frontX;

        /// <summary>상한에 따라 정한 고정 칸 간격입니다.</summary>
        private readonly float spacing;

        /// <summary>유한한 앞·뒤 경계와 전체 상한을 받습니다.</summary>
        public SpawnLayoutBrick(float frontX, float backX, int maximum)
        {
            if (float.IsNaN(frontX) || float.IsInfinity(frontX) ||
                float.IsNaN(backX) || float.IsInfinity(backX) || backX < frontX || float.IsInfinity(backX - frontX) || maximum < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(frontX));
            }

            this.frontX = frontX;
            spacing = maximum > 1 ? (backX - frontX) / (maximum - 1) : 0f;
        }

        /// <summary>목록 번호의 고정 목적지 X입니다.</summary>
        public float GetSlotX(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return frontX + index * spacing;
        }

        /// <summary>줄이 아직 이동 중이면 마지막 적의 남은 오프셋을 포함합니다.</summary>
        public float GetNextX(int activeCount, float tailX)
        {
            if (activeCount < 1 || float.IsNaN(tailX) || float.IsInfinity(tailX))
            {
                throw new ArgumentOutOfRangeException(nameof(activeCount));
            }

            float offset = Math.Max(0f, tailX - GetSlotX(activeCount - 1));
            return GetSlotX(activeCount) + offset;
        }
    }
}
