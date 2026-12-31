using System;
using System.Collections.Generic;
using TopXTop.Difficulty;

namespace TopXTop.Combat
{
    /// <summary>도감에 표시하는 조력자의 기본 등급입니다.</summary>
    public enum CompanionGrade { Common, Rare, Hero, Legendary }

    /// <summary>편성 시 헌터에게 주는 효과입니다.</summary>
    public enum CompanionEffect { Critical, SkillDamage, FatigueReduction }

    internal readonly struct DrawResult
    {
        internal readonly int Id;
        internal readonly bool First;
        internal readonly bool Common;

        internal DrawResult(int id, bool first, bool common)
        {
            Id = id;
            First = first;
            Common = common;
        }
    }

    /// <summary>한 세션의 보유 정보와 획득·각성 명령을 공급합니다.</summary>
    internal interface ICompanionRoster
    {
        int Count { get; }
        int IndexOf(int id);
        CompanionGrade Grade(int id);
        IReadOnlyList<int> Owned { get; }
        int Gems { get; }
        int Price { get; }
        int Common { get; }
        bool Available { get; }
        int Stars(int id);
        int Pieces(int id);
        int Cost(int id);
        bool CanAwaken(int id);
        int Tickets { get; }
        int Materials { get; }
        int TicketCost { get; }
        int MaterialCost { get; }
        int Pity { get; }
        int LegendaryAt { get; }
        int Duplicate { get; }
        int Weight(CompanionGrade grade);
        bool CanDraw(int count);
        DrawResult[] Draw(int count);
        bool Exchange(bool material);
        bool UseMaterial(int id);
        bool Awaken(int id);
    }

    /// <summary>집에서만 쓰는 로컬 테스트 지갑과 전용 조각을 관리합니다. 서버 저장에는 포함하지 않습니다.</summary>
    internal sealed class CompanionRosterBrick : ICompanionRoster
    {
        const int MaxStars = 5;
        readonly LocationBrick location;
        readonly Dictionary<int, int> indices = new();
        readonly List<int> owned = new();
        readonly (int id, CompanionGrade grade)[] entries;
        readonly int[] stars;
        readonly int[] pieces;
        readonly int[] costs;
        readonly int[] weights;
        readonly List<int>[] pools = { new(), new(), new(), new() };

        /// <summary>중복 획득 시 받는 조각입니다.</summary>
        public int Duplicate { get; }
        /// <summary>보석보다 먼저 사용하는 뽑기권입니다.</summary>
        public int Tickets { get; private set; }
        /// <summary>전용 조각 대신 사용할 수 있는 확정 각성 재료입니다.</summary>
        public int Materials { get; private set; }
        /// <summary>공용 조각으로 구매하는 뽑기권 가격입니다.</summary>
        public int TicketCost { get; }
        /// <summary>공용 조각으로 구매하는 각성 재료 가격입니다.</summary>
        public int MaterialCost { get; }
        /// <summary>마지막 전설 이후의 누적 추첨 횟수입니다.</summary>
        public int Pity { get; private set; }
        /// <summary>전설이 보장되는 추첨 순번입니다.</summary>
        public int LegendaryAt { get; }
        /// <summary>기본 등급별 추첨 비율입니다.</summary>
        public int Weight(CompanionGrade grade) => weights[(int)grade];
        readonly Random random;

        /// <summary>출전 슬롯과 독립적인 도감 크기입니다.</summary>
        public int Count => entries.Length;
        /// <summary>최초 획득 순서로 보유 ID만 제공합니다.</summary>
        public IReadOnlyList<int> Owned => owned;
        /// <summary>고유 번호로 세션 내부 저장 위치를 찾습니다. 미등록이면 -1입니다.</summary>
        public int IndexOf(int id) => indices.TryGetValue(id, out int index) ? index : -1;
        /// <summary>정렬과 표시에 사용할 등록 등급입니다.</summary>
        public CompanionGrade Grade(int id) => entries[indices[id]].grade;
        /// <summary>테스트 보석 잔액입니다.</summary>
        public int Gems { get; private set; }
        /// <summary>한 번 뽑을 때 지불하는 보석입니다.</summary>
        public int Price { get; }
        /// <summary>최대 각성 이후 중복으로 받은 공용 조각입니다.</summary>
        public int Common { get; private set; }
        /// <summary>집에서 이동이나 편성을 시작하지 않았을 때만 허용합니다.</summary>
        public bool Available => location.Current == LocationType.Home && !location.Busy && !location.Choosing;

        internal CompanionRosterBrick(LocationBrick location, (int id, CompanionGrade grade)[] definitions,
            int gems, int price,
            int duplicate, int[] costs, Random random, int[] weights,
            int legendaryAt, int ticketCost, int materialCost)
        {
            int count = definitions?.Length ?? 0;
            if (count < 1 || price < 1 || gems < 0 || duplicate < 1 ||
                (long)(gems / price) * duplicate > int.MaxValue ||
                costs == null || costs.Length != MaxStars - 1 || Array.Exists(costs, n => n <= 0))
            {
                throw new ArgumentException("조력자 도감 크기와 보석, 중복 조각, 4단계 각성 비용을 확인하세요.");
            }
            if (weights == null || weights.Length != 4 || Array.Exists(weights, n => n <= 0 || n > 100) ||
                weights[0] + weights[1] + weights[2] + weights[3] != 100 ||
                legendaryAt < 1 || ticketCost <= duplicate || materialCost < 1 ||
                (long)(gems / price) * duplicate * ticketCost / (ticketCost - duplicate) > int.MaxValue)
            {
                throw new ArgumentException("조력자 등급 확률과 천장, 조각 교환 비용을 확인하세요.");
            }
            this.weights = (int[])weights.Clone();
            LegendaryAt = legendaryAt;
            TicketCost = ticketCost;
            MaterialCost = materialCost;
            entries = ((int, CompanionGrade)[])definitions.Clone();
            for (int i = 0; i < count; i++)
            {
                var entry = entries[i];
                if (entry.id < 0 || !indices.TryAdd(entry.id, i) ||
                    !Enum.IsDefined(typeof(CompanionGrade), entry.grade))
                {
                    throw new ArgumentException($"조력자 ID {entry.id} 중복 또는 등급 오류입니다.");
                }
                pools[(int)entry.grade].Add(entry.id);
            }
            if (Array.Exists(pools, list => list.Count == 0))
            {
                throw new ArgumentException("일반부터 전설까지 모든 등급에 조력자가 필요합니다.");
            }
            this.location = location;
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            Gems = gems;
            Price = price;
            Duplicate = duplicate;
            this.costs = (int[])costs.Clone();
            stars = new int[count];
            pieces = new int[count];
        }

        /// <summary>미보유는 0성입니다.</summary>
        public int Stars(int id) => stars[indices[id]];
        /// <summary>해당 조력자에게만 쓸 수 있는 조각입니다.</summary>
        public int Pieces(int id) => pieces[indices[id]];
        /// <summary>다음 각성 비용이며 미보유 또는 최대 단계에서는 0입니다.</summary>
        public int Cost(int id) => stars[indices[id]] is > 0 and < MaxStars ? costs[stars[indices[id]] - 1] : 0;

        /// <summary>집에서 전용 조각이 충분한 1~4성만 각성할 수 있습니다.</summary>
        public bool CanAwaken(int id) => Available && indices.ContainsKey(id) && Cost(id) > 0 && pieces[indices[id]] >= Cost(id);

        /// <summary>집에서 뽑기권과 보석으로 요청 횟수 전체를 지불할 수 있는지 확인합니다.</summary>
        public bool CanDraw(int count) => Available && (count == 1 || count == 10) &&
            Math.Max(0, count - Tickets) <= Gems / Price;

        /// <summary>뽑기권 우선으로 일괄 결제하고 매 결과마다 전설 천장을 갱신합니다.</summary>
        public DrawResult[] Draw(int count)
        {
            if (!CanDraw(count))
            {
                return Array.Empty<DrawResult>();
            }
            var results = new DrawResult[count];
            int used = Math.Min(Tickets, count);
            Tickets -= used;
            Gems -= (count - used) * Price;
            bool hasRare = false;
            for (int i = 0; i < count; i++)
            {
                int grade = RollGrade(i == 9 && !hasRare);
                hasRare |= grade > 0;
                Pity = grade == (int)CompanionGrade.Legendary ? 0 : Pity + 1;
                var pool = pools[grade];
                int id = pool[random.Next(pool.Count)];
                int index = indices[id];
                bool first = stars[index] == 0;
                bool common = stars[index] == MaxStars;
                if (first)
                {
                    stars[index] = 1;
                    owned.Add(id);
                }
                else if (common)
                {
                    Common += Duplicate;
                }
                else
                {
                    pieces[index] += Duplicate;
                }
                results[i] = new DrawResult(id, first, common);
            }
            return results;
        }

        int RollGrade(bool rareFloor)
        {
            if (Pity >= LegendaryAt - 1)
            {
                return (int)CompanionGrade.Legendary;
            }
            int roll = random.Next(rareFloor ? weights[0] : 0, 100);
            int grade = 0;
            while (roll >= weights[grade])
            {
                roll -= weights[grade++];
            }
            return grade;
        }

        /// <summary>원하는 교환품 한 개 가격만 차감합니다.</summary>
        public bool Exchange(bool material)
        {
            int cost = material ? MaterialCost : TicketCost;
            if (!Available || Common < cost)
            {
                return false;
            }
            Common -= cost;
            if (material)
            {
                Materials++;
            }
            else
            {
                Tickets++;
            }
            return true;
        }

        /// <summary>보유한 1~4성 조력자에게 재료 하나만 사용합니다.</summary>
        public bool UseMaterial(int id)
        {
            if (!Available || Materials == 0 || !indices.ContainsKey(id) || Cost(id) == 0)
            {
                return false;
            }
            Materials--;
            stars[indices[id]]++;
            return true;
        }

        /// <summary>전용 조각만 소모해 한 단계 확정 각성합니다.</summary>
        public bool Awaken(int id)
        {
            if (!CanAwaken(id))
            {
                return false;
            }
            pieces[indices[id]] -= Cost(id);
            stars[indices[id]]++;
            return true;
        }
    }
}
