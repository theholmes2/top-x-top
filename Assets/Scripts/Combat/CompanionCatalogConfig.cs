using UnityEngine;

namespace TopXTop.Combat
{
    /// <summary>로컬 추첨과 편성에 사용할 조력자 정의 목록입니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Combat/조력자 목록")]
    public sealed class CompanionCatalogConfig : ScriptableObject
    {
        /// <summary>중복 ID를 허용하지 않는 개별 조력자 원본입니다.</summary>
        public CompanionConfig[] Entries;
    }
}
