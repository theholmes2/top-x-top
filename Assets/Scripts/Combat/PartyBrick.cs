using System;
using TopXTop.Difficulty;

namespace TopXTop.Combat
{
    /// <summary>세션 편성, 동료별 재사용 시각과 한 번에 한 명인 출격 순서를 관리합니다.</summary>
    public sealed class PartyBrick : IDisposable
    {
        internal const int Size = 3;
        internal const int Frames = 80;
        internal const int FrameMs = 50;
        readonly LocationBrick location;
        readonly int[] party = { -1, -1, -1 };
        readonly int[] draft = { -1, -1, -1 };
        readonly long[] ready;
        readonly ICompanionRoster roster;
        readonly (CompanionEffect effect, int bonus, int step)[] effects;
        readonly int powerStep;
        readonly (int cooldown, int contact, int power, int cast, float radius, float fallback)[] rules;
        int cursor;
        bool editing, struck;
        long started;
        internal int Active { get; private set; } = -1;
        internal int Frame { get; private set; }
        internal long Departure { get; private set; }
        internal bool Cast { get; private set; }
        internal float Center { get; private set; }
        internal long Elapsed(long now) => now - started;
        internal bool Single => Active >= 0 && roster.Grade(Active) == CompanionGrade.Common;
        internal float Radius(int id) => rules[roster.IndexOf(id)].radius;

        // 시전 시점의 고정 중심만 사용합니다. 헌터 위치와 최초 대상의 이후 이동은 무관합니다.
        internal bool Includes(float x) => Active >= 0 && Cast &&
            ApproachBrick.InReach(Math.Abs(x - Center), Radius(Active));
        internal event Action Changed;
        internal int Selected { get; private set; } = -1;
        internal int Slot(int i) => (uint)i < Size ? (editing ? draft[i] : party[i]) : -1;
        internal int Index(int id) => Array.IndexOf(editing ? draft : party, id);
        internal int Power(int id) => PowerAt(id, roster.Stars(id));
        internal int PowerAt(int id, int stars) =>
            (int)((long)rules[roster.IndexOf(id)].power * (100 + Math.Max(0, stars - 1) * powerStep) / 100);
        internal CompanionEffect Effect(int id) => effects[roster.IndexOf(id)].effect;
        internal int BonusAt(int id, int stars) => effects[roster.IndexOf(id)].bonus + Math.Max(0, stars - 1) * effects[roster.IndexOf(id)].step;

        // 항상 확정된 세 칸만 읽습니다. 출격 순서와 재사용 대기는 패시브에 영향이 없습니다.
        internal int Bonus(CompanionEffect effect)
        {
            int total = 0;
            foreach (int id in party)
            {
                if (id >= 0 && Effect(id) == effect)
                {
                    total += BonusAt(id, roster.Stars(id));
                }
            }
            return Math.Min(100, total);
        }
        internal int Cooldown(int id) => rules[roster.IndexOf(id)].cooldown;
        internal long Remaining(int id, long now) => Math.Max(0, ready[roster.IndexOf(id)] - now);

        /// <summary>시트 프레임과 쿨타임 범위를 확인하고 도시 입장 요청에만 편성을 확정합니다.</summary>
        internal PartyBrick(LocationBrick location, ICompanionRoster roster,
            (CompanionEffect effect, int bonus, int step)[] effects, int powerStep,
            (int cooldown, int contact, int power, int cast, float radius, float fallback)[] rules)
        {
            if (rules.Length != roster.Count || effects.Length != rules.Length ||
                powerStep is < 1 or > 100 ||
                Array.Exists(effects, e => e.bonus < 1 || e.step < 1 || e.bonus + 4L * e.step > 100 ||
                    !Enum.IsDefined(typeof(CompanionEffect), e.effect)) ||
                Array.Exists(rules, r => r.cooldown < 1 || r.power > int.MaxValue / 5 ||
                (uint)r.contact >= Frames || r.power < 1 || (uint)r.cast > r.contact ||
                !(r.radius > 0 && r.radius < float.PositiveInfinity) ||
                !(r.fallback > 0 && r.fallback < float.PositiveInfinity)))
            {
                throw new ArgumentException("조력자의 쿨타임, 타격 프레임과 위력을 확인하세요.");
            }
            this.location = location;
            this.rules = rules;
            this.roster = roster;
            this.effects = effects;
            this.powerStep = powerStep;
            ready = new long[roster.Count];
            location.Changed += Sync;
            Sync();
        }

        void Sync()
        {
            bool choosing = location.Current == LocationType.Home && location.Choosing && !location.Busy;
            if (choosing && !editing)
            {
                Array.Copy(party, draft, Size);
            }
            if (editing && !choosing && location.Busy && location.Destination == LocationType.City)
            {
                Array.Copy(draft, party, Size);
                cursor = 0;
            }
            editing = choosing;
            Selected = -1;
            if (!location.InCity)
            {
                Cancel();
            }
            Changed?.Invoke();
        }

        internal void Select(int slot)
        {
            if (editing && slot >= -1 && slot < Size)
            {
                Selected = slot;
                Changed?.Invoke();
            }
        }

        internal void Place(int id)
        {
            if (!editing || Selected < 0 || id < -1 || (id >= 0 && roster.IndexOf(id) < 0) ||
                (id >= 0 && roster.Stars(id) == 0))
            {
                return;
            }
            int from = id < 0 ? -1 : Array.IndexOf(draft, id);
            if (from >= 0)
            {
                draft[from] = draft[Selected];
            }
            draft[Selected] = id;
            Select(-1);
        }

        internal void Cancel()
        {
            Active = -1;
            Cast = false;
            Center = 0;
            Frame = 0;
            struck = false;
        }

        // 실제 타격할 한 Tick만 true입니다. 퇴장 경계에서 다음 출격까지 함께 처리합니다.
        internal bool Advance(long now, float hunterX, float? forwardX)
        {
            if (!location.InCity)
            {
                Cancel();
                return false;
            }
            if (Active >= 0 && now - started >= Frames * FrameMs)
            {
                Cancel();
            }
            if (Active < 0 && forwardX.HasValue)
            {
                for (int i = 0; i < Size; i++)
                {
                    int slot = (cursor + i) % Size;
                    int id = party[slot];
                    if (id < 0 || ready[roster.IndexOf(id)] > now)
                    {
                        continue;
                    }
                    Active = id;
                    cursor = (slot + 1) % Size;
                    started = now;
                    Departure++;
                    ready[roster.IndexOf(id)] = AttackTimingBrick.AddTime(now, rules[roster.IndexOf(id)].cooldown);
                    break;
                }
            }
            if (Active < 0)
            {
                return false;
            }
            int contact = rules[roster.IndexOf(Active)].contact;
            Frame = (int)Math.Min(Frames - 1, (now - started) / FrameMs);
            // 긴 프레임에서도 시전과 착탄을 순서대로 한 번만 판정합니다.
            if (!Cast && Frame >= rules[roster.IndexOf(Active)].cast)
            {
                Center = forwardX ?? hunterX + rules[roster.IndexOf(Active)].fallback;
                Cast = true;
            }
            if (!struck && Frame >= contact)
            {
                // 범위가 비어 있어도 이 착탄 기회는 소비합니다.
                struck = true;
                return true;
            }
            return false;
        }

        /// <summary>전투 범위 종료 시 편집 관찰과 진행 중인 출격을 해제합니다.</summary>
        public void Dispose()
        {
            location.Changed -= Sync;
            Cancel();
        }
    }
}
