using System;
using UnityEngine;

namespace TopXTop.Player
{
    /// <summary>인벤토리에서 검을 식별하는 고정 번호입니다.</summary>
    public enum SwordId { Basic = 0, Beginner = 1, Intermediate = 2, Advanced = 3 }

    /// <summary>한 종류의 검이 사용하는 착용 조건과 강화 수치입니다.</summary>
    [Serializable]
    public struct SwordDefinition
    {
        /// <summary>검의 고정 번호입니다.</summary>
        public SwordId Id;
        /// <summary>화면에 표시할 이름입니다.</summary>
        public string Name;
        /// <summary>장착 가능한 최소 레벨입니다.</summary>
        public int Level;
        /// <summary>장착 가능한 최소 캐릭터 힘입니다.</summary>
        public int Strength;
        /// <summary>강화와 무관한 검 자체의 공격력입니다.</summary>
        public int BaseAttack;
        /// <summary>힘 계수의 열 배를 정수로 저장합니다.</summary>
        public int ScaleTenths;
        /// <summary>강화 한 단계에서 추가할 계수의 열 배입니다.</summary>
        public int GainTenths;
        /// <summary>첫 강화의 골드 비용입니다.</summary>
        public int FirstCost;
    }

    /// <summary>시작 인벤토리에 지급할 검과 힘 환산 기준을 제공합니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/Player/무기 목록")]
    public sealed class WeaponCatalogConfig : ScriptableObject
    {
        /// <summary>힘 투자 전에도 무기에 반영하는 기준 힘입니다.</summary>
        [Min(0)] public int ReferenceStrength = 3;
        /// <summary>종류별로 한 자루씩 지급하는 검의 정의입니다.</summary>
        public SwordDefinition[] Swords;
    }
}
