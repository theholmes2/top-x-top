using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using R3;

namespace TopXTop.Difficulty
{
    /// <summary>선택한 난이도와 전투에 적용된 난이도를 구분하고 확정 요청을 중앙 Tick에 전달합니다.</summary>
    public sealed class DifficultySelectionViewModel : IDisposable
    {
        private readonly LocationBrick location;
        private readonly ReadOnlyCollection<int> difficultyIds;
        private readonly ReactiveProperty<(int Applied, int Selected, bool Busy)> values;
        private bool disposed;

        /// <summary>선택할 수 있는 난이도 번호를 오름차순으로 제공합니다.</summary>
        public IReadOnlyList<int> DifficultyIds => difficultyIds;

        /// <summary>구독 즉시 현재 적용 번호·선택 번호·전환 중 여부를 한 번에 전달합니다.</summary>
        public Observable<(int Applied, int Selected, bool Busy)> Values => values;

        /// <summary>등록된 난이도 번호를 복사하고 시작 난이도를 최초 선택값으로 설정합니다.</summary>
        public DifficultySelectionViewModel(IReadOnlyList<int> difficultyIds, int startingId, LocationBrick location)
        {
            if (difficultyIds == null)
            {
                throw new ArgumentNullException(nameof(difficultyIds));
            }

            var options = new List<int>(difficultyIds.Count);
            foreach (int id in difficultyIds)
            {
                if (id <= 0 || options.Contains(id))
                {
                    throw new ArgumentException($"난이도 번호 {id}가 유효하지 않거나 중복되었습니다.", nameof(difficultyIds));
                }

                options.Add(id);
            }

            if (!options.Contains(startingId))
            {
                throw new ArgumentException($"시작 난이도 {startingId}가 선택 목록에 없습니다.", nameof(startingId));
            }

            options.Sort();
            this.difficultyIds = options.AsReadOnly();
            values = new ReactiveProperty<(int Applied, int Selected, bool Busy)>((0, startingId, false));
            this.location = location;
            location.Changed += Refresh;
        }

        /// <summary>전환을 시작하기 전에 드롭다운의 선택값만 변경합니다.</summary>
        public void Select(int id)
        {
            if (disposed || values.Value.Busy || !difficultyIds.Contains(id))
            {
                return;
            }

            values.Value = (values.Value.Applied, id, false);
        }

        /// <summary>현재 적용값과 다른 선택을 한 번 확정하고 다음 중앙 Tick까지 보관합니다.</summary>
        public void Confirm()
        {
            if (disposed)
            {
                return;
            }

            var current = values.Value;
            if (current.Busy || current.Selected == current.Applied)
            {
                return;
            }

            location.Request(LocationType.City, current.Selected);
        }

        private void Refresh()
        {
            int selected = location.Busy && location.Destination == LocationType.City
                ? location.RequestedId : values.Value.Selected;
            if (!location.Busy && location.InCity)
            {
                selected = location.Difficulty;
            }
            values.Value = (location.Difficulty, selected, location.Busy);
        }

        /// <summary>전투 Scope 종료 시 남은 요청과 화면 상태 스트림을 정리합니다.</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            location.Changed -= Refresh;
            values.Dispose();
        }
    }
}
