using System;
using R3;
using TopXTop.Difficulty;

namespace TopXTop.Skill
{
    /// <summary>슬롯 순서와 이름을 복사하고 입력 상태 변화를 R3로 알립니다.</summary>
    public sealed class CombatActionViewModel : IDisposable
    {
        private readonly CombatActionBrick actions;
        private readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        readonly SkillCatalog catalog;
        readonly LocationBrick location;
        readonly SkillLoadoutBrick loadout;
        internal int Total => catalog.Slots.Count;
        internal string Id(int i) => catalog.Slots[i].Id;
        internal string At(int i) => loadout.At(i);
        internal int Index(string id) => loadout.Index(id);
        internal string Name(string id) => id == null ? "빈 슬롯" : catalog[id].DisplayName;
        internal bool CanOpen => loadout.Visible;
        internal bool CanEdit => loadout.Editable;
        internal bool Valid(string id, int slot) => loadout.CanPlace(id, slot);
        internal void Place(string id, int slot) => loadout.Place(id, slot);
        internal void Remove(string id) => loadout.Remove(id);

        internal string Details(string id)
        {
            var use = catalog[id].Use;
            string text = $"{Name(id)}    기본 쿨타임 {use.CooldownMs / 1000f:0.##}초";
            for (int i = 0; i < use.Count; i++)
            {
                var step = use.Definition(i);
                text += $"\n{i+1}단계    {step.Power / 10f:0.#}% × {step.Hits}회";
            }
            return text;
        }
        internal event Action ClockAdvanced
        {
            add => actions.ClockAdvanced += value;
            remove => actions.ClockAdvanced -= value;
        }

        internal int Indicator(int index) => At(index) == null ? 0 : actions.Indicator(At(index));
        internal float Remaining(int index) => At(index) == null ? 0 : actions.Remaining(At(index));
        internal bool Auto => actions.Auto;
        internal bool Dash => actions.Dash;
        internal string Pending => actions.Pending;

        /// <summary>표시용 슬롯과 현재 입력 상태를 연결합니다.</summary>
        public CombatActionViewModel(CombatActionBrick actions, SkillCatalog catalog, LocationBrick location)
        {
            this.actions = actions;
            this.catalog = catalog;
            this.location = location;
            loadout = actions.Loadout;
            location.Changed += Refresh;
            loadout.Changed += Refresh;
            actions.Changed += Refresh;
        }

        private void Refresh() => changed.OnNext(Unit.Default);
        internal void Press(string id) => actions.Press(id);
        internal void ToggleAuto() => actions.ToggleAuto();
        internal void ToggleDash() => actions.ToggleDash();

        /// <summary>전투 화면 종료 시 상태 알림을 해제합니다.</summary>
        public void Dispose()
        {
            location.Changed -= Refresh;
            loadout.Changed -= Refresh;
            actions.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
