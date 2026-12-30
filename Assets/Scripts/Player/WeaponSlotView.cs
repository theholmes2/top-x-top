using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

namespace TopXTop.Player
{
    /// <summary>재사용되는 한 칸의 터치와 마우스 입력을 눌렀던 무기 키로 전달합니다.</summary>
    public sealed class WeaponSlotView : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        internal WeaponInventoryView Owner;
        /// <summary>공용 검 아이콘입니다.</summary>
        [SerializeField] internal Image Icon;
        /// <summary>무기 이름입니다.</summary>
        [SerializeField] internal TMP_Text WeaponName;
        /// <summary>강화 단계입니다.</summary>
        [SerializeField] internal TMP_Text Rank;
        /// <summary>보유 수량입니다.</summary>
        [SerializeField] internal TMP_Text Amount;
        /// <summary>장착 표시입니다.</summary>
        [SerializeField] internal GameObject Equipped;
        /// <summary>잠금 표시입니다.</summary>
        [SerializeField] internal GameObject Locked;
        /// <summary>신규 획득 표시입니다.</summary>
        [SerializeField] internal GameObject Fresh;
        /// <summary>판매 체크 표시입니다.</summary>
        [SerializeField] internal GameObject Checked;
        internal void Validate()
        {
            if (!Icon || !WeaponName || !Rank || !Amount || !Equipped || !Locked || !Fresh || !Checked)
            {
                throw new System.InvalidOperationException($"{name} 슬롯 아이콘·문구·상태 표시를 연결하세요.");
            }
        }

        internal void Display(WeaponKey? key, WeaponInventoryViewModel model, bool selected)
        {
            Key = key;
            Icon.enabled = key.HasValue;
            Icon.sprite = key.HasValue ? Owner.Catalog.Icon(key.Value.Id) : null;
            var k = key.GetValueOrDefault();
            WeaponName.text = key.HasValue ? model.WeaponName(k) : "";
            Rank.text = key.HasValue ? $"+{k.Rank}" : "";
            Amount.text = key.HasValue ? $"×{model.Count(k)}" : "";
            Equipped.SetActive(key.HasValue && model.Equipped(k));
            Locked.SetActive(key.HasValue && model.IsLocked(k));
            Fresh.SetActive(key.HasValue && model.IsFresh(k));
            Checked.SetActive(key.HasValue && selected);
        }

        internal int Index;
        internal WeaponKey? Key;
        WeaponKey? pressed;
        float down;
        bool moving;
        /// <summary>마우스가 들어온 묶음의 새 표시를 해제합니다.</summary>
        public void OnPointerEnter(PointerEventData e)
        {
            if (!Touch(e))
            {
                Owner.Read(Key);
            }
        }

        /// <summary>재배치 전 원래 키와 누른 시각을 보관합니다.</summary>
        public void OnPointerDown(PointerEventData e)
        {
            pressed = Key;
            down = Time.unscaledTime;
            Owner.Read(Key);
        }

        /// <summary>드래그하지 않은 입력만 메뉴로 보냅니다.</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (pressed.HasValue && !e.dragging)
            {
                Owner.OpenMenu(pressed.Value, e.position);
            }
        }

        /// <summary>터치 밀기와 길게 누른 이동을 구분합니다.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            moving = pressed.HasValue && Owner.CanMove && (!Touch(e) || Time.unscaledTime - down >= .36f);
            if (moving)
            {
                Owner.BeginMove(pressed.Value);
            }
        }

        static bool Touch(PointerEventData e) => e is UnityEngine.InputSystem.UI.ExtendedPointerEventData p ? p.pointerType == UnityEngine.InputSystem.UI.UIPointerType.Touch : e.pointerId >= 0;
        /// <summary>포인터에 맞춰 배치 미리보기 또는 스크롤을 갱신합니다.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (moving)
            {
                Owner.Track(e.position);
            }
            else
            {
                Owner.Slide(e.delta.y / Owner.Scale);
            }
        }

        /// <summary>놓은 순간에만 실제 배치를 바꿉니다.</summary>
        public void OnEndDrag(PointerEventData e)
        {
            if (moving)
            {
                Owner.EndMove(e.position);
            }
            moving = false;
        }

        /// <summary>휠로 행을 탐색합니다.</summary>
        public void OnScroll(PointerEventData e) => Owner.Slide(-e.scrollDelta.y * 55);
    }
}
