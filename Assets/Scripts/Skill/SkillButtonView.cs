using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Skill
{
    /// <summary>스킬 원본, 남은 쿨타임과 선입력 테두리를 분리해 표시합니다.</summary>
    public sealed class SkillButtonView : MonoBehaviour
    {
        /// <summary>설정에 등록한 아이콘입니다.</summary>
        [SerializeField] internal Image icon;
        /// <summary>남은 기본 쿨타임 비율입니다.</summary>
        [SerializeField] internal Image shade;
        /// <summary>실제 선입력 한 칸에 들어간 동안 켜는 테두리입니다.</summary>
        [SerializeField] internal Image pending;
    }
}
