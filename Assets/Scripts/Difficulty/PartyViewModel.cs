using System;
using System.Collections.Generic;
using R3;
using TopXTop.Combat;

namespace TopXTop.Difficulty
{
    /// <summary>도시 입장 전 임시 편성과 장착 위치를 선택 창에 전달합니다.</summary>
    public sealed class PartyViewModel : IDisposable
    {
        readonly PartyBrick party;
        readonly ICompanionRoster roster;
        internal bool Available => roster.Available;
        internal int Gems => roster.Gems;
        internal int Common => roster.Common;
        internal int Price => roster.Price;
        internal int Tickets => roster.Tickets;
        internal int Materials => roster.Materials;
        internal int TicketCost => roster.TicketCost;
        internal int MaterialCost => roster.MaterialCost;
        internal int Pity => roster.Pity;
        internal int LegendaryAt => roster.LegendaryAt;
        internal int Duplicate => roster.Duplicate;
        internal int Weight(CompanionGrade grade) => roster.Weight(grade);
        internal int Focus { get; private set; } = -1;
        internal enum Order { Acquired, Grade, Stars }
        internal Order Sort { get; private set; }
        readonly List<int> sorted = new();
        internal IReadOnlyList<int> Owned => sorted;
        internal DrawResult[] Results { get; private set; } = Array.Empty<DrawResult>();
        internal bool CanDraw(int count) => roster.CanDraw(count);
        internal bool CanUseMaterial => Materials > 0 && Focus >= 0 && Cost(Focus) > 0;
        internal string Payment(int count)
        {
            int tickets = Math.Min(count, Tickets);
            return $"권 {tickets}  +  보석 {(long)(count - tickets) * Price:N0}";
        }

        internal void Choose(int id)
        {
            if (Available && sorted.Contains(id))
            {
                Focus = id;
                Refresh();
            }
        }

        internal void SortBy(Order order)
        {
            Sort = order;
            Refresh();
        }

        internal void Exchange(bool material)
        {
            if (roster.Exchange(material))
            {
                Result = material ? "각성 재료 +1" : "뽑기권 +1";
                Refresh();
            }
        }

        internal void UseMaterial()
        {
            if (roster.UseMaterial(Focus))
            {
                Result = $"재료 사용  ·  {Stars(Focus)}성 각성 완료";
                Refresh();
            }
        }
        internal int Stars(int id) => roster.Stars(id);
        internal int Cost(int id) => roster.Cost(id);
        internal int Pieces(int id) => roster.Pieces(id);
        internal bool CanAwaken(int id) => roster.CanAwaken(id);
        internal string Result { get; private set; }

        internal string Stats(int id, int stars)
        {
            string effect = party.Effect(id) switch
            {
                CompanionEffect.Critical => "치명 확률 +",
                CompanionEffect.SkillDamage => "스킬 피해 +",
                _ => "피로 누적 -"
            };
            string unit = party.Effect(id) == CompanionEffect.Critical ? "%p" : "%";
            return $"지원 {party.PowerAt(id, stars) / 10f:0.#}%   {effect}{party.BonusAt(id, stars)}{unit}";
        }

        internal void Draw(int count)
        {
            if (Results.Length > 0)
            {
                return;
            }
            Results = roster.Draw(count);
            if (Results.Length == 0)
            {
                return;
            }
            if (Focus < 0)
            {
                Focus = Results[0].Id;
            }
            Result = "";
            Refresh();
        }

        internal void CloseResults()
        {
            Results = Array.Empty<DrawResult>();
            Refresh();
        }

        internal void Awaken()
        {
            if (roster.Awaken(Focus))
            {
                Result = $"{Stars(Focus)}성 각성 완료";
                Refresh();
            }
        }

        readonly Subject<Unit> changed = new();
        internal Observable<Unit> Changed => changed;
        internal int Selected => party.Selected;
        internal int Slot(int index) => party.Slot(index);
        internal int Index(int id) => party.Index(id);
        internal void Select(int slot) => party.Select(slot);
        internal void Place(int id) => party.Place(id);
        internal string Effect(int id) =>
            (roster.Grade(id) == CompanionGrade.Common ? "단일" : $"반경 {party.Radius(id):0.##}") +
            $"   {party.Power(id) / 10f:0.#}%    {party.Cooldown(id) / 1000f:0.#}초";

        /// <summary>편성 변경을 구독합니다.</summary>
        internal PartyViewModel(PartyBrick party, ICompanionRoster roster)
        {
            this.party = party;
            this.roster = roster;
            party.Changed += Refresh;
            Refresh();
            if (sorted.Count > 0)
            {
                Focus = sorted[0];
            }
        }

        void Refresh()
        {
            if (!Available)
            {
                Results = Array.Empty<DrawResult>();
            }
            sorted.Clear();
            // 동률은 최초 획득 순서를 유지합니다.
            foreach (int id in roster.Owned)
            {
                int position = sorted.Count;
                while (position > 0 && Rank(sorted[position - 1]) < Rank(id))
                {
                    position--;
                }
                sorted.Insert(position, id);
            }
            changed.OnNext(Unit.Default);
        }

        int Rank(int id) => Sort switch
        {
            Order.Grade => (int)roster.Grade(id),
            Order.Stars => Stars(id),
            _ => 0
        };

        /// <summary>편성 변경 구독을 종료합니다.</summary>
        public void Dispose()
        {
            party.Changed -= Refresh;
            changed.Dispose();
        }
    }
}
