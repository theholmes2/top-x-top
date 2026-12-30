using UnityEngine;

namespace TopXTop.Skill
{
    /// <summary>전투 버튼에 표시할 순서와 각 스킬의 고정 정의를 제공합니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Skill/스킬 목록")]
    public sealed class SkillCatalogConfig : ScriptableObject
    {
        /// <summary>같은 ID를 두 번 등록할 수 없는 스킬 목록입니다.</summary>
        public SkillConfig[] Skills;
        /// <summary>세션 시작 시 장착할 자동 한 칸과 수동 네 칸의 스킬 ID입니다.</summary>
        public string[] InitialSlots = { "basic_attack", "smash", "fire_slash", "blood_slash", "hyper_slash" };
        /// <summary>연계 시점 직전에 입력을 기억하는 시간입니다.</summary>
        [Min(1)] public int BufferMs = 250;
        /// <summary>자동 평타의 독립 타격 간격입니다. 수동 평타 간격보다 길어야 합니다.</summary>
        [Min(1)] public int AutoIntervalMs = 1350;
    }
}
