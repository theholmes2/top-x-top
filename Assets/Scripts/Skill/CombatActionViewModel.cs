using System;
using System.Collections.Generic;
using R3;

namespace TopXTop.Skill
{
    /// <summary>전투 화면의 자동·대시 선택과 다음 수동 입력 한 칸을 관리합니다.</summary>
    public sealed class CombatActionViewModel : IDisposable
    {
        internal const string Basic = "basic_attack";
        internal readonly Dictionary<string, SkillUseBrick> Skills;
        internal readonly Dictionary<string, float> Ranges;
        internal readonly string[] Ids;
        internal readonly string[] Names;
        internal readonly int BufferMs;
        internal readonly int AutoDelayMs;
        internal Func<string, bool> Accept;
        private readonly Subject<Unit> changed = new Subject<Unit>();
        internal Observable<Unit> Changed => changed;
        internal string Pending { get; private set; }
        internal bool Auto { get; private set; } = true;
        internal bool Dash { get; private set; } = true;

        internal CombatActionViewModel(Dictionary<string, SkillUseBrick> skills, Dictionary<string, float> ranges,
            string[] ids, string[] names, int bufferMs, int autoDelayMs)
        {
            Skills = skills;
            Ranges = ranges;
            Ids = ids;
            Names = names;
            BufferMs = bufferMs;
            AutoDelayMs = autoDelayMs;
        }

        internal void Press(string id)
        {
            if (Accept?.Invoke(id) == true)
            {
                Pending = id;
                changed.OnNext(Unit.Default);
            }
        }

        internal void Clear()
        {
            if (Pending != null)
            {
                Pending = null;
                changed.OnNext(Unit.Default);
            }
        }

        internal void ToggleAuto()
        {
            Auto = !Auto;
            changed.OnNext(Unit.Default);
        }

        internal void ToggleDash()
        {
            Dash = !Dash;
            changed.OnNext(Unit.Default);
        }

        /// <summary>전투 화면 종료 시 입력과 구독을 해제합니다.</summary>
        public void Dispose()
        {
            Accept = null;
            changed.Dispose();
        }
    }
}
