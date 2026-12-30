using System;
using R3;
using TopXTop.Player;

namespace TopXTop.Difficulty
{
    /// <summary>장소별 화면과 이동 버튼의 상태를 구독자에게 전달합니다.</summary>
    public sealed class LocationViewModel : IDisposable
    {
        readonly ProgressCloudGlue cloud;
        internal string Status => cloud.Status;
        internal bool Loading => cloud.Loading;
        private readonly LocationBrick location;
        private readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        internal LocationType Current => location.Current;
        internal bool Busy => location.Busy;
        internal bool Choosing => location.Choosing;

        /// <summary>전투와 같은 장소 상태를 관찰합니다.</summary>
        public LocationViewModel(LocationBrick location, ProgressCloudGlue cloud)
        {
            this.location = location;
            this.cloud = cloud;
            cloud.Changed += Refresh;
            location.Changed += Refresh;
        }

        private void Refresh() => changed.OnNext(Unit.Default);
        internal void Home()
        {
            if (Current == LocationType.Title)
            {
                cloud.Enter();
                return;
            }
            location.Request(LocationType.Home);
        }
        internal void City() => location.ChooseCity();
        internal void Forge() => location.Request(LocationType.Blacksmith);

        /// <summary>장소 관찰을 종료합니다.</summary>
        public void Dispose()
        {
            cloud.Changed -= Refresh;
            location.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
