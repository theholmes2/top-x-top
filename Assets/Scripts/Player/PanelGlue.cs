using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

namespace TopXTop.Player
{
    internal enum PanelAction
    {
        Name = 0,
        Attack = 1,
        Rank = 2,
        Recent = 3,
        Compact = 4,
        Close = 5,
        Batch = 6,
        Upgrade = 7,
        Sell = 8,
        Accept = 9,
        Cancel = 10,
        Check = 11,
        Quantity = 12,
        Details = 13,
        Equip = 14,
        Discard = 15,
        Lock = 16,
        Minus = 17,
        Plus = 18,
        Max = 19,
        Next = 20,
        Confirm = 21,
        Return = 22,
        Enter = 23,
        Select = 24,
        Sort = 25,
        Direction = 26,
        Talk = 27,
        Smith = 28
    }

    /// <summary>프리팹 내부의 버튼을 이름과 표시 순서에 관계없이 기능별로 연결합니다.</summary>
    public sealed class PanelGlue : MonoBehaviour
    {
        [Serializable]
        internal struct Binding
        {
            /// <summary>버튼이 실행하는 화면 명령입니다.</summary>
            public PanelAction Action;
            /// <summary>클릭을 받을 실제 버튼입니다.</summary>
            public Button Target;
            /// <summary>상태에 따라 문구가 달라지는 버튼의 텍스트입니다.</summary>
            public TMP_Text Caption;
        }

        /// <summary>기능별 버튼 목록입니다.</summary>
        [SerializeField] internal Binding[] bindings;
        /// <summary>상태에 따라 갱신할 본문입니다.</summary>
        [SerializeField] internal TMP_Text body;
        /// <summary>가방 뷰포트 또는 난이도 항목의 부모입니다.</summary>
        [SerializeField] internal RectTransform content;
        /// <summary>몬스터 행을 배치할 부모입니다.</summary>
        [SerializeField] internal RectTransform enemyList;
        /// <summary>획득 가능한 무기 목록입니다.</summary>
        [SerializeField] internal TMP_Text rewards;
        /// <summary>적 프리팹의 스프라이트 표시 영역입니다.</summary>
        [SerializeField] internal RawImage portrait;
        /// <summary>드롭 목록의 검 아이콘 원본입니다.</summary>
        [SerializeField] internal Image rewardIcon;
        internal RectTransform Rect => (RectTransform)transform;

        internal void Validate(bool needsBody, params PanelAction[] required)
        {
            if ((needsBody && !body) || bindings == null || bindings.Length != required.Length)
            {
                throw new InvalidOperationException($"{name} 본문과 버튼 수를 확인하세요.");
            }

            foreach (var role in required)
            {
                var binding = Find(role);
                if (!binding.Target || !binding.Caption ||
                    Array.Exists(bindings, other => other.Action != role && other.Target == binding.Target))
                {
                    throw new InvalidOperationException($"{name}의 {role} 버튼과 문구 참조를 확인하세요.");
                }
            }
        }

        Binding Find(PanelAction role) => Array.Find(bindings, item => item.Action == role);

        internal Button Connect(PanelAction role, UnityAction action, string caption = null)
        {
            var link = Find(role);
            if (caption != null)
            {
                link.Caption.text = caption;
            }
            if (action != null)
            {
                link.Target.onClick.AddListener(action);
            }
            return link.Target;
        }
    }
}
