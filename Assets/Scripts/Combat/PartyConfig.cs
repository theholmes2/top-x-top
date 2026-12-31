using UnityEngine;

namespace TopXTop.Combat
{
    /// <summary>조력자 목록과 로컬 획득·각성 설정입니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Combat/조력자")]
    public sealed class PartyConfig : ScriptableObject
    {
        /// <summary>세션 시작 시 지급하는 로컬 보석입니다.</summary>
        public int TestGems = 100000;
        /// <summary>한 번 뽑는 데 쓰는 보석입니다.</summary>
        public int DrawPrice = 100;
        /// <summary>중복 한 번당 지급하는 전용 또는 공용 조각 수입니다.</summary>
        public int DuplicatePieces = 10;
        /// <summary>2~5성으로 각성할 때 필요한 전용 조각 수입니다.</summary>
        public int[] StarCosts = { 10, 20, 40, 80 };
        /// <summary>별 하나마다 1성 지원 위력에 더할 비율입니다.</summary>
        public int PowerStepPercent = 20;

        /// <summary>도감·편성·전투가 공유하는 조력자 목록입니다.</summary>
        public CompanionCatalogConfig Catalog;
        /// <summary>일반부터 전설까지 순서대로 적용하는 백분율입니다.</summary>
        public int[] GradeWeights = { 70, 25, 4, 1 };
        /// <summary>전설 없이 연속 추첨할 수 있는 횟수의 상한입니다.</summary>
        public int LegendaryAt = 100;
        /// <summary>뽑기권 한 장의 공용 조각 가격입니다.</summary>
        public int TicketCost = 30;
        /// <summary>각성 재료 한 개의 공용 조각 가격입니다.</summary>
        public int MaterialCost = 300;
        /// <summary>전설 시전 시 배경 감광의 최대 불투명도입니다.</summary>
        [Range(0, .5f)] public float DimAlpha = .27f;
        /// <summary>시전 이후 감광이 사라질 때까지의 밀리초입니다.</summary>
        public int DimMs = 420;
    }
}
