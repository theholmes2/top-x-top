using UnityEngine;

namespace TopXTop.Combat
{
    /// <summary>목록 순서와 무관한 조력자 한 명의 전투·표시 원본입니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Combat/개별 조력자")]
    public sealed class CompanionConfig : ScriptableObject
    {
        /// <summary>보유, 편성, 쿨타임에 쓰는 고유 번호입니다.</summary>
        public int Id;
        /// <summary>목록과 쿨타임 표시 이름입니다.</summary>
        public string Name;
        /// <summary>도감의 기본 등급입니다.</summary>
        public CompanionGrade Grade = CompanionGrade.Rare;
        /// <summary>편성 확정 시 적용할 패시브 종류입니다.</summary>
        public CompanionEffect Effect;
        /// <summary>1성의 패시브 효과입니다. 치명은 퍼센트포인트, 나머지는 퍼센트입니다.</summary>
        public int BaseBonus;
        /// <summary>별 하나마다 더할 패시브 수치입니다.</summary>
        public int BonusStep;
        /// <summary>지원 공격의 이름입니다.</summary>
        public string Skill;
        /// <summary>출격 시작부터 재사용까지의 밀리초입니다.</summary>
        public int CooldownMs;
        /// <summary>시트의 0 기반 타격 프레임입니다.</summary>
        public int Contact;
        /// <summary>공격 중심을 확정하는 0 기반 시전 프레임입니다.</summary>
        public int Cast;
        /// <summary>첫 불투명 프레임부터 등장할 밀리초입니다. 0이면 즉시 표시합니다.</summary>
        [Min(0)] public int FadeMs;
        /// <summary>착탄 중심에서 양쪽으로 적용하는 월드 거리입니다.</summary>
        public float Radius;
        /// <summary>시전 시 적이 없으면 헌터 앞에 잡을 거리입니다.</summary>
        public float FallbackDistance = .6f;
        /// <summary>헌터 공격력에 적용하는 천분율입니다.</summary>
        public int Power;
        /// <summary>후면 효과, 본체, 전면 효과의 순서입니다.</summary>
        public Texture2D[] Layers;
        /// <summary>인벤토리·뽑기·편성에서 표시할 본체 시트의 0 기반 프레임입니다.</summary>
        [Range(0, PartyBrick.Frames - 1)] public int PortraitFrame = 15;

        /// <summary>본체가 처음 보이는 프레임입니다.</summary>
        public int FirstPixel;
        /// <summary>각 시트의 좌표계와 프레임별 분할 방식입니다.</summary>
        public Segment[] Segments;

        /// <summary>시전자와 착탄점 사이에서 표시할 시트 영역을 분리합니다.</summary>
        [System.Serializable]
        public struct Segment
        {
            /// <summary>전면 또는 후면 시트를 선택합니다.</summary>
            public bool Front;
            /// <summary>구간의 첫 프레임입니다.</summary>
            public int Start;
            /// <summary>구간의 마지막 프레임입니다.</summary>
            public int End;
            /// <summary>왼쪽 아래에서 시전자에 고정할 영역입니다. 나머지는 착탄점 기준입니다.</summary>
            public Vector2Int FixedSize;
            /// <summary>표적 좌표계로 부드럽게 이동하는 프레임 수입니다.</summary>
            public int Travel;
        }
    }
}
