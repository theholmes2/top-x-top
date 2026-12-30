using System;

namespace TopXTop.Player
{
    /// <summary>현재 강화 단계를 인덱스로 다음 도전의 확률과 단일 추첨을 제공합니다.</summary>
    public sealed class EnhancementBrick
    {
        readonly int[] success;
        readonly int[] down;
        readonly Random random = new Random();

        /// <summary>장비의 최대 단계와 확률 합계를 확인하고 세션의 확률표를 고정합니다.</summary>
        public EnhancementBrick(int[] success, int[] down)
        {
            if (success?.Length != WeaponInventoryBrick.MaxRank ||
                down?.Length != WeaponInventoryBrick.MaxRank || down[0] != 0)
            {
                throw new ArgumentException("강화 확률표의 길이와 +0 하락 금지 설정을 확인하세요.");
            }
            for (int i = 0; i < success.Length; i++)
            {
                if (success[i] < 0 || down[i] < 0 || down[i] > 100 || success[i] > 100 - down[i])
                {
                    throw new ArgumentException($"+{i+1} 도전 확률이 잘못되었습니다.");
                }
            }
            this.success = (int[])success.Clone();
            this.down = (int[])down.Clone();
        }

        internal (int up, int stay, int drop) Odds(int rank) =>
            (success[rank], 100 - success[rank] - down[rank], down[rank]);

        internal int Roll(int rank) => Resolve(rank, random.Next(100));

        internal int Resolve(int rank, int sample)
        {
            if ((uint)sample >= 100)
            {
                throw new ArgumentOutOfRangeException(nameof(sample));
            }
            var odds = Odds(rank);
            return sample < odds.up ? rank + 1 : sample >= 100 - odds.drop ? rank - 1 : rank;
        }
    }
}
