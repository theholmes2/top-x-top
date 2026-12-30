using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TopXTop.Skill
{
    /// <summary>세로 목록 스크롤과 슬롯을 향한 드래그를 구분합니다.</summary>
    public sealed class SkillDragGlue : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal SkillInventoryView Owner;
        internal int Slot;
        internal string Id;
        internal ScrollRect List;
        bool scrolling;

        /// <summary>아이템을 잡거나 긴 목록을 스크롤합니다.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            var delta = e.position - e.pressPosition;
            scrolling = List && List.content.rect.height > List.viewport.rect.height &&
                Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
            e.eligibleForClick = false;
            if (scrolling)
            {
                List.OnBeginDrag(e);
                return;
            }
            Owner.Begin(this, e);
        }

        /// <summary>스크롤 또는 드래그 표시를 이동합니다.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (scrolling)
            {
                List.OnDrag(e);
                return;
            }
            Owner.Move(this, e);
        }

        /// <summary>같은 입력의 마지막 위치에서만 장착을 요청합니다.</summary>
        public void OnEndDrag(PointerEventData e)
        {
            if (scrolling)
            {
                List.OnEndDrag(e);
                scrolling = false;
                return;
            }
            Owner.End(this, e);
        }
    }
}
