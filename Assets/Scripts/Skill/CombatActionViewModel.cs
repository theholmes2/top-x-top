using System;
using R3;

namespace TopXTop.Skill
{
    /// <summary>슬롯 순서와 이름을 복사하고 입력 상태 변화를 R3로 알립니다.</summary>
    public sealed class CombatActionViewModel : IDisposable
    {
        private readonly CombatActionBrick actions;
        private readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        internal readonly (string Id, string Name)[] Slots;
        internal bool Auto => actions.Auto;
        internal bool Dash => actions.Dash;
        internal string Pending => actions.Pending;

        /// <summary>표시용 슬롯과 현재 입력 상태를 연결합니다.</summary>
        public CombatActionViewModel(CombatActionBrick actions, SkillCatalog catalog)
        {
            this.actions = actions;
            Slots = new (string, string)[catalog.Slots.Count];
            for (int i = 0; i < Slots.Length; i++)
            {
                var entry = catalog.Slots[i];
                Slots[i] = (entry.Id, entry.DisplayName);
            }
            actions.Changed += Refresh;
        }

        private void Refresh() => changed.OnNext(Unit.Default);
        internal void Press(string id) => actions.Press(id);
        internal void ToggleAuto() => actions.ToggleAuto();
        internal void ToggleDash() => actions.ToggleDash();

        /// <summary>전투 화면 종료 시 상태 알림을 해제합니다.</summary>
        public void Dispose()
        {
            actions.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
