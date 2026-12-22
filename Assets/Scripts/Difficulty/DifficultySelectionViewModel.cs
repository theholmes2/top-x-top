using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using R3;

namespace TopXTop.Difficulty
{
    /// <summary>선택한 난이도와 전투에 적용된 난이도를 구분하고 확정 요청을 중앙 Tick에 전달합니다.</summary>
    public sealed class DifficultySelectionViewModel : IDisposable
    {
        public const int HomeId = 0;
        private readonly ReadOnlyCollection<int> difficultyIds;
        private readonly ReactiveProperty<(int Applied, int Selected, bool Busy)> values;
        private bool requestPending;
        private bool disposed;

        /// <summary>선택할 수 있는 난이도 번호를 오름차순으로 제공합니다.</summary>
        public IReadOnlyList<int> DifficultyIds => difficultyIds;

        /// <summary>구독 즉시 현재 적용 번호·선택 번호·전환 중 여부를 한 번에 전달합니다.</summary>
        public Observable<(int Applied, int Selected, bool Busy)> Values => values;

        /// <summary>등록된 난이도 번호를 복사하고 시작 난이도를 최초 선택값으로 설정합니다.</summary>
        public DifficultySelectionViewModel(IReadOnlyList<int> difficultyIds, int startingId)
        {
            if (difficultyIds == null)
            {
                throw new ArgumentNullException(nameof(difficultyIds));
            }

            var options = new List<int>(difficultyIds.Count);
            foreach (int id in difficultyIds)
            {
                if (id < DifficultySelectionViewModel.HomeId || options.Contains(id))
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
            values = new ReactiveProperty<(int Applied, int Selected, bool Busy)>((startingId, startingId, false));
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

            requestPending = true;
            values.Value = (current.Applied, current.Selected, true);
        }

        /// <summary>중앙 Tick이 퇴각을 시작하도록 대기 중인 요청 한 건을 꺼냅니다.</summary>
        public bool TryBeginRetreat(out int id)
        {
            id = 0;
            if (!requestPending)
            {
                return false;
            }

            requestPending = false;
            id = values.Value.Selected;
            return true;
        }

        /// <summary>암전 중 스포너가 새 난이도 설정을 적용하면 화면의 적용 번호도 갱신합니다.</summary>
        public void MarkApplied(int id)
        {
            if (disposed)
            {
                return;
            }

            var current = values.Value;
            if (!current.Busy || requestPending || id != current.Selected)
            {
                throw new InvalidOperationException($"진행 중인 난이도 전환과 적용 번호 {id}가 일치해야 합니다.");
            }

            values.Value = (id, id, true);
        }

        /// <summary>밝아지는 연출이 끝나고 적용이 완료되면 다음 난이도 입력을 허용합니다.</summary>
        public void FinishTransition()
        {
            if (!disposed && values.Value.Busy && values.Value.Applied == values.Value.Selected)
            {
                values.Value = (values.Value.Applied, values.Value.Applied, false);
            }
        }

        /// <summary>남은 요청을 버리고 실제 전투에 적용된 번호로 선택을 복원합니다.</summary>
        public void CancelTransition()
        {
            if (disposed)
            {
                return;
            }

            requestPending = false;
            values.Value = (values.Value.Applied, values.Value.Applied, false);
        }

        /// <summary>전투 Scope 종료 시 남은 요청과 화면 상태 스트림을 정리합니다.</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            requestPending = false;
            values.Dispose();
        }
    }
}
