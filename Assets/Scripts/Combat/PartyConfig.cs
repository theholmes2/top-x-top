using UnityEngine;

namespace TopXTop.Combat
{
    /// <summary>궁수, 마법사, 사제의 시연용 공격 설정과 투명 시트입니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Combat/조력자")]
    public sealed class PartyConfig : ScriptableObject
    {
        /// <summary>보유 동료 한 명의 공격과 표시 설정입니다.</summary>
        [System.Serializable]
        public class Member
        {
            /// <summary>목록과 쿨타임 표시 이름입니다.</summary>
            public string Name;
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
        }

        /// <summary>시트 종류를 구분하는 궁수, 마법사, 사제 순서입니다.</summary>
        public Member[] Members;
    }
}
