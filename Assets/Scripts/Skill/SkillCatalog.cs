using System;
using System.Collections.Generic;

namespace TopXTop.Skill
{
    /// <summary>타격 시 단일 대상과 두 종류의 범위 중심을 구분합니다.</summary>
    public enum TargetType
    {
        Single = 0,
        ForwardArea = 1,
        TargetArea = 2
    }

    /// <summary>한 스킬의 고정 판정 값과 해당 플레이어의 실행기를 묶습니다.</summary>
    public sealed class SkillEntry
    {
        public string Id { get; }
        public string DisplayName { get; }
        public float CastRange { get; }
        public float EffectRange { get; }
        public TargetType TargetType { get; }
        public SkillUseBrick Use { get; }

        /// <summary>연계 버튼만 다음 단계 번호를 표시하고 단일 단계는 0으로 숨깁니다.</summary>
        internal int Indicator(long now) => Use.Count > 1 ? Use.Stage(now) + 1 : 0;

        /// <summary>단일은 주 대상, 전방은 시전자 앞, 대상 중심은 중심 양쪽까지 검사합니다. 효과 대상이면 true, 제외하면 false입니다.</summary>
        internal bool Includes(bool primary, float origin, float center, float position)
        {
            switch (TargetType)
            {
                case TargetType.Single:
                    return primary;
                case TargetType.ForwardArea:
                    return Combat.ApproachBrick.InReach(position - origin, EffectRange);
                default:
                    return Combat.ApproachBrick.InReach(Math.Abs(position - center), EffectRange);
            }
        }

        /// <summary>사거리와 효과 범위를 검증하고 실행기를 연결합니다.</summary>
        public SkillEntry(string id, string name, float castRange, float effectRange, TargetType type, SkillUseBrick use)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) ||
                !(castRange > 0) || float.IsInfinity(castRange) || !(effectRange >= 0) ||
                float.IsInfinity(effectRange) || !Enum.IsDefined(typeof(TargetType), type) ||
                (type != TargetType.Single && effectRange == 0))
            {
                throw new ArgumentException($"스킬 {id}의 이름·사거리·효과 범위를 확인하세요.");
            }
            Id = id;
            DisplayName = name;
            CastRange = castRange;
            EffectRange = effectRange;
            TargetType = type;
            Use = use ?? throw new ArgumentNullException(nameof(use));
        }
    }

    /// <summary>같은 실행기를 고정 ID와 버튼 순서 두 경로로 조회합니다.</summary>
    public sealed class SkillCatalog
    {
        public const string BasicId = "basic_attack";
        private readonly Dictionary<string, SkillEntry> entries = new Dictionary<string, SkillEntry>(StringComparer.Ordinal);
        public IReadOnlyList<SkillEntry> Slots { get; }
        public SkillEntry Basic => entries[BasicId];
        public SkillEntry this[string id] => entries[id];

        /// <summary>입력 순서를 유지하며 중복과 필수 평타 누락을 거부합니다.</summary>
        public SkillCatalog(params SkillEntry[] slots)
        {
            foreach (var entry in slots)
            {
                if (entry == null || !entries.TryAdd(entry.Id, entry))
                {
                    throw new ArgumentException($"스킬 누락 또는 중복 ID {entry?.Id}");
                }
            }
            if (!entries.ContainsKey(BasicId))
            {
                throw new ArgumentException("기본공격이 누락되었습니다.");
            }
            Slots = Array.AsReadOnly((SkillEntry[])slots.Clone());
        }

        /// <summary>등록된 ID이면 true, null 또는 미등록 ID이면 false입니다.</summary>
        internal bool Contains(string id) => id != null && entries.ContainsKey(id);
    }
}
