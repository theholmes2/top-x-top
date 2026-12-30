using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using R3;
using TMPro;
using DG.Tweening;


namespace TopXTop.Player
{
    /// <summary>네 열의 가방과 대장간에서 같은 표시 칸을 재사용합니다.</summary>
    public sealed partial class WeaponInventoryView : MonoBehaviour
    {
        /// <summary>가방 창입니다.</summary>
        [SerializeField]
        GameObject panel;
        /// <summary>가방 열기 버튼입니다.</summary>
        [SerializeField]
        Button toggle;
        /// <summary>가방 창입니다.</summary>
        [SerializeField] internal PanelGlue bagWindowPrefab;
        /// <summary>대장간 작업 선택입니다.</summary>
        [SerializeField] internal PanelGlue smithActionsPrefab;
        /// <summary>드래그 표시입니다.</summary>
        [SerializeField] internal PanelGlue movingPrefab;
        /// <summary>위탁 확인입니다.</summary>
        [SerializeField] internal PanelGlue depositPrefab;
        /// <summary>판매 선택입니다.</summary>
        [SerializeField] internal PanelGlue salePrefab;
        /// <summary>아이템 행동 메뉴입니다.</summary>
        [SerializeField] internal PanelGlue itemMenuPrefab;
        /// <summary>장비 상세입니다.</summary>
        [SerializeField] internal PanelGlue detailsPrefab;
        /// <summary>처분 수량입니다.</summary>
        [SerializeField] internal PanelGlue quantityPrefab;
        /// <summary>최종 확인입니다.</summary>
        [SerializeField] internal PanelGlue confirmPrefab;
        /// <summary>위탁 강화입니다.</summary>
        [SerializeField] internal PanelGlue smithWorkPrefab;
        /// <summary>입력 차단 배경입니다.</summary>
        [SerializeField] internal PanelGlue modalPrefab;
        /// <summary>반복 사용할 가방 칸입니다.</summary>
        [SerializeField] internal WeaponSlotView slotPrefab;
        /// <summary>강화 비용과 무기 단계를 보여주는 두 열 카드입니다.</summary>
        [SerializeField] private WeaponSlotView upgradeCard;
        /// <summary>개당 판매가와 수량을 보여주는 판매 행입니다.</summary>
        [SerializeField] private WeaponSlotView saleRow;
        void ValidatePrefabs()
        {
            if (!panel || !toggle || !slotPrefab || !equippedIcon || !equippedName)
            {
                throw new InvalidOperationException("가방 부모, 열기 버튼, 슬롯을 연결하세요.");
            }
            slotPrefab.Validate();
            upgradeCard.Validate();
            saleRow.Validate();
            if (!bagWindowPrefab)
            {
                throw new InvalidOperationException("가방 창 프리팹이 필요합니다.");
            }
            bagWindowPrefab.Validate(true,
                PanelAction.Name,
                PanelAction.Attack,
                PanelAction.Rank,
                PanelAction.Recent,
                PanelAction.Compact,
                PanelAction.Close,
                PanelAction.Batch,
                PanelAction.Sort,
                PanelAction.Direction,
                PanelAction.Upgrade,
                PanelAction.Sell);
            if (!smithActionsPrefab)
            {
                throw new InvalidOperationException("대장간 작업 선택 프리팹이 필요합니다.");
            }
            smithActionsPrefab.Validate(false,
                PanelAction.Talk,
                PanelAction.Smith);
            if (!movingPrefab)
            {
                throw new InvalidOperationException("드래그 표시 프리팹이 필요합니다.");
            }
            movingPrefab.Validate(true);
            if (!depositPrefab)
            {
                throw new InvalidOperationException("위탁 확인 프리팹이 필요합니다.");
            }
            depositPrefab.Validate(true,
                PanelAction.Accept,
                PanelAction.Cancel);
            if (!salePrefab)
            {
                throw new InvalidOperationException("판매 선택 프리팹이 필요합니다.");
            }
            salePrefab.Validate(true,
                PanelAction.Check,
                PanelAction.Quantity,
                PanelAction.Cancel);
            if (!itemMenuPrefab)
            {
                throw new InvalidOperationException("아이템 행동 메뉴 프리팹이 필요합니다.");
            }
            itemMenuPrefab.Validate(false,
                PanelAction.Details,
                PanelAction.Equip,
                PanelAction.Discard,
                PanelAction.Lock,
                PanelAction.Cancel);
            if (!detailsPrefab)
            {
                throw new InvalidOperationException("장비 상세 프리팹이 필요합니다.");
            }
            detailsPrefab.Validate(true,
                PanelAction.Close);
            if (!quantityPrefab)
            {
                throw new InvalidOperationException("처분 수량 프리팹이 필요합니다.");
            }
            quantityPrefab.Validate(true,
                PanelAction.Minus,
                PanelAction.Plus,
                PanelAction.Max,
                PanelAction.Next,
                PanelAction.Cancel);
            if (!confirmPrefab)
            {
                throw new InvalidOperationException("최종 확인 프리팹이 필요합니다.");
            }
            confirmPrefab.Validate(true,
                PanelAction.Confirm,
                PanelAction.Cancel);
            if (!smithWorkPrefab || !smithWorkPrefab.TryGetComponent<ForgeWorkGlue>(out var forge))
            {
                throw new InvalidOperationException("위탁 강화 프리팹이 필요합니다.");
            }
            forge.Validate();
            smithWorkPrefab.Validate(true,
                PanelAction.Upgrade,
                PanelAction.Return);
            if (!modalPrefab)
            {
                throw new InvalidOperationException("입력 차단 배경 프리팹이 필요합니다.");
            }
            modalPrefab.Validate(false);
            if (!bagWindowPrefab.content || !bagWindowPrefab.content.GetComponent<RectMask2D>())
            {
                throw new InvalidOperationException("가방 창의 뷰포트와 RectMask2D를 확인하세요.");
            }
        }

        /// <summary>장착한 검의 하단 카드 아이콘입니다.</summary>
        [SerializeField] private Image equippedIcon;
        /// <summary>장착 무기 이름과 강화 단계입니다.</summary>
        [SerializeField] private TMP_Text equippedName;
        internal WeaponCatalogConfig Catalog { get; set; }

        enum Mode
        {
            Bag,
            Deposit,
            Sale
        }

        Mode mode;
        WeaponInventoryViewModel vm;


        PanelGlue actions;
        RectTransform hud, window, viewport, tools, dialog, ghost;
        TMP_Text heading, sortCaption;
        Button compact, direction, upgradeTab, saleTab;
        TMP_Text directionCaption;
        GameObject sortOptions;
        Image surface;
        static readonly string[] SortNames = { "이름", "공격력", "강화 단계", "획득순" };
        readonly List<WeaponSlotView> cells = new List<WeaponSlotView>();
        readonly List<WeaponKey> owned = new List<WeaponKey>();
        readonly List<WeaponSlotView> upgrades = new List<WeaponSlotView>();
        readonly List<WeaponSlotView> sales = new List<WeaponSlotView>();
        readonly HashSet<WeaponKey> checks = new HashSet<WeaponKey>();
        IDisposable watch;
        float scroll;
        // 두 탭은 같은 표시 순서를 사용하고 가방의 배치 기준은 별도로 유지합니다.
        int bagSort = -1, forgeSort = -1;
        bool bagReverse, forgeReverse;
        int SortIndex => mode == Mode.Bag ? bagSort : forgeSort;
        bool Descending => mode == Mode.Bag ? bagReverse : forgeReverse;
        WeaponKey? dragging;
        Tween autoScroll;
        int scrollDirection;
        internal float Scale => GetComponentInParent<Canvas>().scaleFactor;
        internal bool CanMove => mode == Mode.Bag && !dialog;

        /// <summary>화면 연결마다 네 행만 생성하고 실제 목록을 투영합니다.</summary>
        public void Bind(WeaponInventoryViewModel next)
        {
            Unbind();
            ValidatePrefabs();
            vm = next;
            hud = (RectTransform)panel.transform.parent;
            var bag = Instantiate(bagWindowPrefab, panel.transform, false);
            window = bag.Rect;
            heading = bag.body;
            viewport = bag.content;
            for (int i = 0; i < 16; i++)
            {
                var cell = Instantiate(slotPrefab, viewport, false);
                cell.Owner = this;
                cells.Add(cell);
            }

            surface = bag.GetComponent<Image>();
            var expand = bag.Connect(PanelAction.Sort, () => SetSortOpen(!sortOptions.activeSelf));
            sortCaption = expand.GetComponentInChildren<TMP_Text>();
            sortOptions = bag.Connect(PanelAction.Name, null).transform.parent.gameObject;
            direction = bag.Connect(PanelAction.Direction, () => ApplySort(SortIndex, !Descending));
            directionCaption = direction.GetComponentInChildren<TMP_Text>();
            upgradeTab = bag.Connect(PanelAction.Upgrade, () => Open(Mode.Deposit));
            saleTab = bag.Connect(PanelAction.Sell, () => Open(Mode.Sale));
            var sorts = new[] { PanelAction.Name, PanelAction.Attack, PanelAction.Rank, PanelAction.Recent };
            for (int i = 0; i < sorts.Length; i++)
            {
                int index = i;
                bag.Connect(sorts[i], () => ApplySort(index, Descending));
            }

            compact = bag.Connect(PanelAction.Compact, () =>
            {
                if (dragging.HasValue)
                {
                    return;
                }
                SetSortOpen(false);
                vm.Compact();
                scroll = 0;
                Render();
            });
            bag.Connect(PanelAction.Close, Close);
            batch = bag.Connect(PanelAction.Batch, ConfirmBatch);
            var smith = Instantiate(smithActionsPrefab, hud, false);
            tools = smith.Rect;
            tools.SetSiblingIndex(panel.transform.GetSiblingIndex());
            smith.Connect(PanelAction.Talk, Talk);
            smith.Connect(PanelAction.Smith, Talk);
            toggle.onClick.AddListener(Toggle);
            watch = vm.Changed.Subscribe(_ => Render());
            if (vm.Held.HasValue)
            {
                ShowSmith();
            }
            Render();
        }

        Button batch;
        void Toggle()
        {
            if (panel.activeSelf)
            {
                Close();
            }
            else
            {
                Open(Mode.Bag);
            }
        }

        void Talk()
        {
            if (vm.InForge && !panel.activeSelf)
            {
                Open(Mode.Deposit);
            }
        }

        void ApplySort(int index, bool descending)
        {
            if (dragging.HasValue || index < 0)
            {
                return;
            }

            scroll = 0;
            if (mode == Mode.Bag)
            {
                bagSort = index;
                bagReverse = descending;
                vm.Sort(index, descending);
            }
            else
            {
                forgeSort = index;
                forgeReverse = descending;
                Render();
            }
            SetSortOpen(false);
        }

        void SetSortOpen(bool open)
        {
            sortOptions.SetActive(open);
            string order = SortIndex < 0 ? "가방 순서" : SortNames[SortIndex];
            sortCaption.text = $"정렬   |   {order}   {(open ? "닫기" : "보기")}";
            direction.interactable = SortIndex >= 0;
            directionCaption.text = Descending ? "내림차순" : "오름차순";
        }

        void Open(Mode next)
        {
            if (vm.Busy || vm.Held.HasValue || (next != Mode.Bag && !vm.InForge))
            {
                return;
            }
            CancelMove();
            Dismiss();
            checks.Clear();
            foreach (var cell in ActiveCells)
            {
                cell.gameObject.SetActive(false);
            }
            mode = next;
            if (ActiveCells.Count == 0)
            {
                var template = mode == Mode.Sale ? saleRow : upgradeCard;
                int capacity = mode == Mode.Sale ? 6 : 10;
                for (int i = 0; i < capacity; i++)
                {
                    var row = Instantiate(template, viewport, false);
                    row.Owner = this;
                    ActiveCells.Add(row);
                }
            }
            SetSortOpen(false);
            compact.gameObject.SetActive(mode == Mode.Bag);
            upgradeTab.gameObject.SetActive(mode != Mode.Bag);
            saleTab.gameObject.SetActive(mode != Mode.Bag);
            upgradeTab.interactable = mode != Mode.Deposit;
            saleTab.interactable = mode != Mode.Sale;
            surface.color = mode switch
            {
                Mode.Deposit => new Color(.23f, .136f, .08f),
                Mode.Sale => new Color(.055f, .18f, .17f),
                _ => new Color(.10f, .13f, .18f)
            };
            scroll = 0;
            panel.SetActive(true);
            Render();
        }

        void Close()
        {
            CancelMove();
            Dismiss();
            checks.Clear();
            panel.SetActive(false);
            vm.Return();
            Render();
        }

        void Render()
        {
            if (vm.CurrentWeapon is WeaponKey equipped)
            {
                equippedIcon.sprite = Catalog.Icon(equipped.Id);
                equippedIcon.enabled = true;
                equippedName.text = vm.Name(equipped);
            }
            else
            {
                equippedIcon.enabled = false;
                equippedName.text = "장비 위탁 중";
            }
            if (vm.Busy)
            {
                CancelMove();
                Dismiss();
                panel.SetActive(false);
            }

            tools.gameObject.SetActive(vm.InForge && !panel.activeSelf);
            toggle.interactable = !vm.Busy && !vm.Held.HasValue;
            if (!panel.activeSelf)
            {
                return;
            }
            bool held = vm.Held.HasValue;
            window.gameObject.SetActive(!held);
            if (held)
            {
                if (work)
                {
                    work.Render();
                }

                return;
            }

            batch.gameObject.SetActive(mode == Mode.Sale);
            batch.interactable = checks.Count > 0;
            heading.gameObject.SetActive(mode == Mode.Bag);
            heading.text = "<color=#A4D9FF>무기 가방</color>   <size=70%>장착 · 관리</size>";
            if (mode != Mode.Bag)
            {
                upgradeTab.GetComponentInChildren<TMP_Text>().text = "장비 강화";
                saleTab.GetComponentInChildren<TMP_Text>().text = checks.Count == 0 ? "무기 판매" : $"무기 판매 ({checks.Count})";
                vm.CopyOwnedTo(owned, forgeSort, forgeReverse);
            }
            Slide(0);
        }

        private List<WeaponSlotView> ActiveCells => mode switch
        {
            Mode.Sale => sales,
            Mode.Deposit => upgrades,
            _ => cells
        };

        private void SlideForge(float delta)
        {
            bool selling = mode == Mode.Sale;
            int columns = selling ? 1 : 2;
            int visible = selling ? 5 : 4;
            int rows = (owned.Count + columns - 1) / columns;
            float pitch = viewport.rect.height / visible;
            if (pitch <= 0f)
            {
                return;
            }

            scroll = Mathf.Clamp(scroll + delta, 0, Mathf.Max(0, rows - visible) * pitch);
            int first = (int)(scroll / pitch);
            var entries = ActiveCells;
            for (int i = 0; i < entries.Count; i++)
            {
                var cell = entries[i];
                int index = first * columns + i;
                cell.gameObject.SetActive(index < owned.Count);
                if (index >= owned.Count)
                {
                    continue;
                }

                var item = owned[index];
                float x = selling ? 0 : (i % 2 - .5f) * viewport.rect.width / 2;
                float y = viewport.rect.height / 2 - (first + i / columns + .5f) * pitch + scroll;
                ((RectTransform)cell.transform).anchoredPosition = new Vector2(x, y);
                cell.Display(item, vm, selling && checks.Contains(item));
                cell.Amount.text = selling
                    ? $"<color=#88F3D1>{vm.Price(item):N0} G</color>   ×{vm.Count(item)}"
                    : item.Rank == WeaponInventoryBrick.MaxRank ? "최대 강화"
                    : $"<color=#FFCE73>비용  {vm.Cost(item):N0} G</color>";
            }
        }

        internal void Slide(float delta)
        {
            if (dialog)
            {
                return;
            }
            if (mode != Mode.Bag)
            {
                SlideForge(delta);
                return;
            }
            int rows = vm.Rows;
            var bounds = viewport.rect;
            float pitch = bounds.height / 3f;
            if (pitch <= 0f)
            {
                return;
            }
            scroll = rows <= 3 ? 0 : Mathf.Repeat(scroll + delta, rows * pitch);
            int first = (int)(scroll / pitch);
            float offset = scroll % pitch;
            for (int i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                int row = i / 4;
                bool show = row < 3 || rows > 3 && offset > 0;
                cell.gameObject.SetActive(show);
                if (!show)
                {
                    continue;
                }

                cell.Index = ((first + row) % rows) * 4 + i % 4;
                var origin = ((RectTransform)slotPrefab.transform).anchoredPosition;
                ((RectTransform)cell.transform).anchoredPosition = origin + new Vector2(
                    (i % 4 - 1.5f) * bounds.width / 4f, (1 - row) * pitch + offset);
                var key = vm.At(cell.Index);
                cell.Display(key, vm, false);
            }
        }

        internal void Read(WeaponKey? key)
        {
            if (key.HasValue)
            {
                vm.Read(key.Value);
            }
        }

        internal void BeginMove(WeaponKey key)
        {
            CancelMove();
            dragging = key;
            var moving = Instantiate(movingPrefab, hud, false);
            ghost = moving.Rect;
            moving.body.text = vm.Name(key);
        }

        internal void Track(Vector2 point)
        {
            if (!dragging.HasValue)
            {
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, point, null, out var pos);
            ghost.anchoredPosition = pos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, point, null, out var local);
            var bounds = viewport.rect;
            local -= bounds.center;
            bool edge = bounds.Contains(local + bounds.center) && Mathf.Abs(local.y) > bounds.height * .385f;
            int direction = edge ? -(int)Mathf.Sign(local.y) : 0;
            if (scrollDirection == direction)
            {
                return;
            }

            scrollDirection = direction;
            autoScroll?.Kill();
            if (direction != 0)
            {
                autoScroll = DOVirtual.DelayedCall(.09f, () => Slide(direction * bounds.height / 9f)).SetLoops(-1);
            }
        }

        internal void EndMove(Vector2 point)
        {
            if (dragging.HasValue && RectTransformUtility.RectangleContainsScreenPoint(viewport, point))
            {
                foreach (var cell in cells)
                {
                    if (cell.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)cell.transform, point))
                    {
                        vm.Move(dragging.Value, cell.Index);
                        bagSort = -1;
                        bagReverse = false;
                        SetSortOpen(false);
                        break;
                    }
                }
            }

            CancelMove();
            Render();
        }

        void CancelMove()
        {
            autoScroll?.Kill();
            autoScroll = null;
            scrollDirection = 0;
            dragging = null;
            Remove(ghost);
            ghost = null;
        }

        void OnDisable() => CancelMove();
        static void Remove(RectTransform target)
        {
            if (!target)
            {
                return;
            }
            target.gameObject.SetActive(false);
            Destroy(target.gameObject);
        }

        /// <summary>화면과 구독만 정리하고 위탁 소유권은 대장간에 유지합니다.</summary>
        public void Unbind()
        {
            if (vm == null)
            {
                return;
            }
            watch?.Dispose();
            CancelMove();
            Dismiss();
            Remove(window);
            Remove(tools);
            if (toggle)
            {
                toggle.onClick.RemoveListener(Toggle);
            }
            cells.Clear();
            upgrades.Clear();
            sales.Clear();
            owned.Clear();
            mode = Mode.Bag;
            checks.Clear();
            vm = null;
        }

        void OnDestroy() => Unbind();
    }
}
