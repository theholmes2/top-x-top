using System;

namespace TopXTop.Enemy
{
    /// <summary>실제 스폰 성공 시각을 기준으로 다음 정기 스폰을 예약합니다.</summary>
    public sealed class SpawnScheduleBrick
    {
        /// <summary>스폰 성공 후 다음 정기 스폰까지 기다릴 밀리초입니다.</summary>
        private readonly int intervalMs;

        /// <summary>다음 정기 스폰이 게임 시계의 표현 범위를 넘었는지 기록합니다.</summary>
        private bool beyondClockRange;

        /// <summary>다음 정기 스폰 시각입니다. 최초 값은 0이며 시계 범위를 넘으면 최댓값을 표시합니다.</summary>
        public long NextSpawnAtMs { get; private set; }

        /// <summary>게임 시각과 동일한 기준으로 적용할 스폰 간격을 받습니다.</summary>
        /// <param name="intervalMs">1 이상의 간격 밀리초입니다.</param>
        public SpawnScheduleBrick(int intervalMs)
        {
            if (intervalMs < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(intervalMs));
            }

            this.intervalMs = intervalMs;
        }

        /// <summary>현재 게임 시각에 정기 스폰이 가능한지 예약을 소모하지 않고 확인합니다.</summary>
        public bool IsDue(long nowMs)
        {
            if (nowMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nowMs));
            }

            return !beyondClockRange && nowMs >= NextSpawnAtMs;
        }

        /// <summary>정기 스폰이나 전멸 보충이 성공한 실제 게임 시각에서 다음 예약을 계산합니다.</summary>
        public void ConfirmSpawn(long nowMs)
        {
            if (nowMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nowMs));
            }

            beyondClockRange = nowMs > long.MaxValue - intervalMs;
            NextSpawnAtMs = beyondClockRange ? long.MaxValue : nowMs + intervalMs;
        }
    }
}
