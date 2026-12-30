using System;
using TopXTop.Combat;

namespace TopXTop.Skill
{
    /// <summary>현재 전투의 입력 한 칸과 자동 평타·대시 허용 상태를 소유합니다.</summary>
    public sealed class CombatActionBrick
    {
        private readonly SkillCatalog catalog;
        internal readonly SkillLoadoutBrick Loadout;
        private readonly AttackTimingBrick timing;
        private readonly int bufferMs;
        private long now;
        private bool enabled;
        internal event Action Changed;
        internal event Action ClockAdvanced;

        internal void RefreshClock() => ClockAdvanced?.Invoke();

        internal int PendingStage { get; private set; }
        internal long Now => now;
        internal int Indicator(string id) => catalog[id].Indicator(now);

        internal float Remaining(string id)
        {
            var use = catalog[id].Use;
            return Math.Max(0L, use.NextUseAtMs - now) / (float)use.LastInterval;
        }
        internal string SelectedId => Pending ?? (Auto ? Loadout.At(0) : null);
        internal int AutoDelayMs { get; }
        public string Pending { get; private set; }
        public bool Auto { get; private set; } = true;
        public bool Dash { get; private set; } = true;

        /// <summary>자동 간격이 수동 간격보다 긴지 확인합니다.</summary>
        public CombatActionBrick(SkillCatalog catalog, AttackTimingBrick timing, int bufferMs, int autoIntervalMs, SkillLoadoutBrick loadout)
        {
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
            this.catalog = catalog;
            this.timing = timing;
            this.bufferMs = bufferMs;
            AutoDelayMs = autoIntervalMs - catalog.Basic.Use.CooldownMs;
            if (bufferMs < 1 || autoIntervalMs <= catalog.Basic.Use.CooldownMs)
            {
                throw new ArgumentException("입력 창과 자동 평타 간격을 확인하세요.");
            }
        }

        internal void UpdateWindow(long gameTime, bool allow)
        {
            now = gameTime;
            enabled = allow;
            if (Pending != null && (!allow || Loadout.Index(Pending) < 0 || catalog[Pending].Use.Stage(now) != PendingStage))
            {
                Consume(Pending);
            }
        }

        /// <summary>다음 시작 시각이 입력 창 안에 있는 마지막 수동 명령을 기억합니다.</summary>
        /// <returns>입력이 허용되고 등록된 스킬의 시작 시각이 선입력 창 안이면 true입니다. false이면 기존 예약을 유지합니다.</returns>
        public bool Press(string id)
        {
            if (!enabled || Loadout.Index(id) < 0 || !catalog.Contains(id))
            {
                return false;
            }
            var use = catalog[id].Use;
            long start = timing.NextStart(now, use.Ready(now));
            if (start - now > bufferMs || use.Stage(now) != use.Stage(start))
            {
                return false;
            }
            PendingStage = use.Stage(now);
            Pending = id;
            Changed?.Invoke();
            return true;
        }

        internal void Consume(string id)
        {
            if (Pending == id)
            {
                Pending = null;
                Changed?.Invoke();
            }
        }

        internal void ToggleAuto()
        {
            Auto = !Auto;
            Changed?.Invoke();
        }

        internal void ToggleDash()
        {
            Dash = !Dash;
            Changed?.Invoke();
        }
    }
}
