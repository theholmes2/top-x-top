using System;

namespace TopXTop.Enemy
{
    /// <summary>기존 점유 모델을 참조해 수량 차례만 관리하며 점유 수를 복제하지 않습니다.</summary>
    public sealed class SpawnCycleBrick
    {
        /// <summary>종류별 상한과 점유의 단일 원본입니다.</summary>
        private readonly SpawnCountBrick counts;

        /// <summary>순환에 참여하는 종류 수입니다.</summary>
        private readonly int kindCount;

        /// <summary>현재 종류 차례에 남은 수량입니다.</summary>
        private int remaining;

        /// <summary>다음 등장 시도 종류의 번호입니다.</summary>
        public int NextKind { get; private set; }

        /// <summary>점유 모델과 종류 수로 첫 종류의 차례를 시작합니다.</summary>
        public SpawnCycleBrick(SpawnCountBrick counts, int kindCount)
        {
            this.counts = counts ?? throw new ArgumentNullException(nameof(counts));
            if (kindCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(kindCount));
            }

            this.kindCount = kindCount;
            remaining = counts.GetLimit(0);
        }

        /// <summary>등장 성공한 한 개체만 수량 차례에서 소비합니다.</summary>
        public void ConfirmSpawn()
        {
            remaining--;
            if (remaining == 0)
            {
                SkipKind();
            }
        }

        /// <summary>포화된 종류를 건너뛰거나 완료한 다음 종류를 시작합니다.</summary>
        public void SkipKind()
        {
            NextKind = (NextKind + 1) % kindCount;
            remaining = counts.GetLimit(NextKind);
        }
    }
}
