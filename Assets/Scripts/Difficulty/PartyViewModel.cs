using System;
using R3;
using TopXTop.Combat;

namespace TopXTop.Difficulty
{
    /// <summary>도시 입장 전 임시 편성과 장착 위치를 선택 창에 전달합니다.</summary>
    public sealed class PartyViewModel : IDisposable
    {
        readonly PartyBrick party;
        readonly Subject<Unit> changed = new();
        internal Observable<Unit> Changed => changed;
        internal int Selected => party.Selected;
        internal int Slot(int index) => party.Slot(index);
        internal int Index(int id) => party.Index(id);
        internal void Select(int slot) => party.Select(slot);
        internal void Place(int id) => party.Place(id);
        internal string Effect(int id) => $"광역 반경 {party.Radius(id):0.##}   {party.Power(id) / 10f:0.#}%    {party.Cooldown(id) / 1000f:0.#}초";

        /// <summary>편성 변경을 구독합니다.</summary>
        public PartyViewModel(PartyBrick party)
        {
            this.party = party;
            party.Changed += Refresh;
        }

        void Refresh() => changed.OnNext(Unit.Default);

        /// <summary>편성 변경 구독을 종료합니다.</summary>
        public void Dispose()
        {
            party.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
