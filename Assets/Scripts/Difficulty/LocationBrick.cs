using System;

namespace TopXTop.Difficulty
{
    /// <summary>난이도와 별개로 전투 및 시설 이용 범위를 결정하는 장소입니다.</summary>
    public enum LocationType
    {
        Title,
        Home,
        City,
        Blacksmith
    }

    /// <summary>집을 경유하는 이동과 암전 시점의 장소 확정을 담당합니다.</summary>
    public sealed class LocationBrick
    {
        internal LocationType Current { get; private set; } = LocationType.Title;
        internal LocationType Destination { get; private set; }
        internal int Difficulty { get; private set; }
        internal int RequestedId { get; private set; }
        internal bool Busy { get; private set; }
        internal bool Choosing { get; private set; }
        internal bool InForge => Current == LocationType.Blacksmith && !Busy;
        internal bool InCity => Current == LocationType.City && !Busy;
        internal event Action Changed;

        internal void ChooseCity()
        {
            if (!Busy && Current == LocationType.Home)
            {
                Choosing = !Choosing;
                Changed?.Invoke();
            }
        }

        internal bool Request(LocationType target, int id = 0)
        {
            bool home = target == LocationType.Home && Current != LocationType.Home;
            bool forge = target == LocationType.Blacksmith && Current == LocationType.Home;
            bool city = target == LocationType.City && id > 0 && id != Difficulty &&
                (Choosing || Current == LocationType.City);
            if (Busy || !(home || forge || city))
            {
                return false;
            }

            Destination = target;
            RequestedId = city ? id : 0;
            Choosing = false;
            Busy = true;
            Changed?.Invoke();
            return true;
        }

        internal void Apply()
        {
            Current = Destination;
            Difficulty = RequestedId;
            Changed?.Invoke();
        }

        internal void Finish()
        {
            Busy = false;
            Destination = Current;
            RequestedId = Difficulty;
            Changed?.Invoke();
        }
    }
}
