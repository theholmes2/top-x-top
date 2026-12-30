using UnityEngine;

namespace TopXTop.Skill
{
    /// <summary>
    /// 기본공격과 강타처럼 같은 공격 효과에서 사용하는 스킬별 고정 정의입니다.
    /// 사용 시각·남은 쿨타임·사용자별 레벨은 저장하지 않습니다.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SkillConfig",
        menuName = "TopXTop/Skill/스킬 정의")]
    public sealed class SkillConfig : ScriptableObject
    {
        /// <summary>표시명이 바뀌어도 유지하는 안정적인 스킬 식별자입니다.</summary>
        [SerializeField]
        [Tooltip("같은 스킬의 ID는 유지합니다. 공격 효과를 이름별로 분기하지 않습니다.")]
        private string skillId = "basic_attack";

        /// <summary>화면에서 사용할 스킬 표시명입니다.</summary>
        [SerializeField]
        private string displayName = "기본공격";

        /// <summary>전투 슬롯에 표시할 스킬 아이콘입니다.</summary>
        public Sprite Icon;

        /// <summary>스킬 기본 쿨타임 정의입니다. 단위는 밀리초이며 최소 1ms입니다.</summary>
        [SerializeField, Min(1)]
        [Tooltip("1000ms는 1초입니다. 사용 시점 검사는 SkillUseBrick이 맡습니다.")]
        private int baseCooldownMs = 1000;

        /// <summary>공격 위력의 천분율입니다. 범위는 0~int.MaxValue, 1000은 1배입니다.</summary>
        [SerializeField, Min(0)]
        [Tooltip("1000=1배, 2000=2배입니다. 공격력에 적용한 뒤 소수점 이하를 버리고 방어력을 뺍니다.")]
        [HideInInspector] private int powerPermille = 1000;

        /// <summary>시전자 앞에서 동작을 시작할 수 있는 거리입니다.</summary>
        [Min(0)] public float CastRange = .4f;
        /// <summary>타격 순간 효과가 닿는 거리입니다.</summary>
        [UnityEngine.Serialization.FormerlySerializedAs("forwardRange")]
        [Min(0)] public float EffectRange;
        /// <summary>피해를 받을 대상의 선택 방식입니다.</summary>
        public TargetType TargetType;

        /// <summary>스킬의 안정 식별자를 제공합니다.</summary>
        /// <summary>한 번 누를 때 재생할 한 단계의 전투 수치와 모션입니다.</summary>
        [System.Serializable]
        public class Step
        {
            /// <summary>한 타격의 공격 배율입니다.</summary>
            public int Power = 1000;
            /// <summary>한꺼번에 합산하는 타격 수입니다.</summary>
            public int Hits = 1;
            /// <summary>다음 단계의 입력 유효 시간입니다.</summary>
            public int WindowMs = 3000;
            /// <summary>한 단계 전체에 적용할 치명 확률입니다.</summary>
            public int CritPercent;
            /// <summary>타격 시점에 맞출 대표 프레임입니다.</summary>
            public int Contact;
            /// <summary>뒷효과, 본체, 앞효과 순서의 헌터 시트입니다.</summary>
            public Texture2D[] Layers;
        }

        /// <summary>수동 재사용 순서대로 나열한 단계입니다.</summary>
        public Step[] Steps;
        public string SkillId => skillId;

        /// <summary>스킬 표시명을 제공합니다.</summary>
        public string DisplayName => displayName;

        /// <summary>기본 쿨타임 정의를 밀리초로 제공합니다. 실제 쿨타임 실행 상태가 아닙니다.</summary>
        public int BaseCooldownMs => baseCooldownMs;

        /// <summary>1회 공격에 전달할 위력 천분율을 제공합니다.</summary>
        public int PowerPermille => Steps != null && Steps.Length > 0 ? Steps[0].Power : powerPermille;
        /// <summary>상태 생성 전에 기획 원본의 잘못된 정의를 진단합니다.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(skillId) || baseCooldownMs < 1 || powerPermille < 0 || !(EffectRange >= 0f) || float.IsInfinity(EffectRange))
            {
                throw new System.InvalidOperationException($"기획 정의 '{name}'의 수치와 식별자를 확인해야 합니다.");
            }
        }
    }
}
