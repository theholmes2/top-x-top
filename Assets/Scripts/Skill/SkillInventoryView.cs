using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TopXTop.Skill
{
    /// <summary>집의 스킬 편성과 도시의 읽기 전용 목록을 공유합니다.</summary>
    public sealed class SkillInventoryView : MonoBehaviour
    {
        /// <summary>보유 목록 스크롤입니다.</summary>
        public ScrollRect List;
        /// <summary>자동 대상과 수동 네 칸을 표시하는 영역입니다.</summary>
        public RectTransform[] Targets;
        /// <summary>집과 도시의 사용 안내입니다.</summary>
        public TMP_Text Hint;
        /// <summary>선택한 스킬의 단계별 설명입니다.</summary>
        public TMP_Text Detail;
        /// <summary>선택한 스킬을 해제하는 버튼입니다.</summary>
        public Button Remove;
        /// <summary>목록을 닫는 버튼입니다.</summary>
        public Button Close;
        /// <summary>포인터를 따라다니는 입력 비차단 아이콘입니다.</summary>
        public Image Ghost;

        CombatActionViewModel model;
        SkillCatalogConfig catalog;
        SkillDragGlue[] cards;
        SkillDragGlue source;
        string selected;
        int pointer;
        Button open;
        IDisposable watch;

        internal void Bind(CombatActionViewModel vm, SkillCatalogConfig icons, Button template, Button toggle)
        {
            model = vm;
            open = toggle;
            catalog = icons;
            open.onClick.AddListener(Show);
            Close.onClick.AddListener(Hide);
            Remove.onClick.AddListener(Unequip);
            cards = new SkillDragGlue[vm.Total + Targets.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i - vm.Total;
                var button = Instantiate(template, slot < 0 ? List.content : Targets[slot], false);
                var card = button.gameObject.AddComponent<SkillDragGlue>();
                cards[i] = card;
                card.Owner = this;
                card.Slot = slot;
                if (slot < 0)
                {
                    card.List = List;
                    card.Id = vm.Id(i);
                }
                else
                {
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.pivot = Vector2.one * .5f;
                    rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
                }
                button.onClick.AddListener(() => Tap(card));
                button.gameObject.SetActive(true);
            }
            Hide();
            watch = vm.Changed.Subscribe(_ => Refresh());
            Refresh();
        }

        void Show()
        {
            if (!model.CanOpen)
            {
                return;
            }
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            List.verticalNormalizedPosition = 1;
            Refresh();
        }

        void Hide()
        {
            selected = null;
            StopDrag();
            List.StopMovement();
            gameObject.SetActive(false);
        }

        void Refresh()
        {
            open.interactable = model.CanOpen;
            if (!model.CanOpen)
            {
                Hide();
                return;
            }
            if (!gameObject.activeSelf)
            {
                return;
            }
            Hint.text = model.CanEdit ? "스킬을 선택한 뒤 원하는 칸을 누르거나 드래그하세요." : "전투 중에는 확인만 가능합니다. 집에서 편성하세요.";
            Detail.text = selected == null ? "스킬을 선택하면 단계별 공격 정보를 확인할 수 있습니다." : model.Details(selected);
            Remove.interactable = model.CanEdit && model.Index(selected) >= 0;
            foreach (var card in cards)
            {
                bool target = card.Slot >= 0;
                if (target)
                {
                    card.Id = model.At(card.Slot);
                }
                string id = card.Id;
                int index = model.Index(id);
                var display = card.GetComponent<SkillButtonView>();
                display.icon.enabled = id != null;
                display.icon.sprite = Icon(id);
                display.shade.enabled = false;
                display.pending.enabled = target ? model.Valid(selected, card.Slot) : selected == id;
                var label = card.GetComponentInChildren<TMP_Text>();
                string assigned = index < 0 ? "" : index == 0 ? "   [자동]" : $"   [{index}]";
                label.text = target ? model.Name(id) : model.Name(id) + assigned;
                label.color = id == null ? Color.gray : id == selected ? new Color(1,.8f,.42f) : Color.white;
            }
        }

        Sprite Icon(string id) => id == null ? null : Array.Find(catalog.Skills, c => c.SkillId == id).Icon;

        void Tap(SkillDragGlue card)
        {
            if (!model.CanOpen || source)
            {
                return;
            }
            if (model.Valid(selected, card.Slot))
            {
                model.Place(selected, card.Slot);
                selected = null;
            }
            else
            {
                selected = card.Id;
            }
            Refresh();
        }

        void Unequip()
        {
            model.Remove(selected);
            selected = null;
            Refresh();
        }

        internal void Begin(SkillDragGlue card, PointerEventData e)
        {
            if (!model.CanEdit || source || card.Id == null || !isActiveAndEnabled)
            {
                return;
            }
            pointer = e.pointerId;
            source = card;
            selected = card.Id;
            Ghost.sprite = Icon(selected);
            Ghost.enabled = true;
            Move(card, e);
            Refresh();
        }

        internal void Move(SkillDragGlue card, PointerEventData e)
        {
            if (source == card && pointer == e.pointerId &&
                RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform,
                    e.position, e.pressEventCamera, out var world))
            {
                Ghost.transform.position = world;
            }
        }

        internal void End(SkillDragGlue card, PointerEventData e)
        {
            if (source != card || pointer != e.pointerId)
            {
                return;
            }
            string id = card.Id;
            StopDrag();
            selected = null;
            for (int i = 0; i < Targets.Length; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(Targets[i], e.position, e.pressEventCamera))
                {
                    model.Place(id, i);
                    break;
                }
            }
            Refresh();
        }

        void StopDrag()
        {
            source = null;
            Ghost.enabled = false;
        }

        internal void Unbind()
        {
            watch?.Dispose();
            if (open)
            {
                open.onClick.RemoveListener(Show);
            }
            Hide();
        }

        void OnDisable() => StopDrag();
        void OnDestroy() => watch?.Dispose();
    }
}
