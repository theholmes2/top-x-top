using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace TopXTop.Player
{
    public sealed partial class WeaponInventoryView
    {
        ForgeWorkGlue work;
        RectTransform modal;
        void Dismiss()
        {
            if (work)
            {
                work.Release();
            }
            Remove(modal);
            modal = null;
            dialog = null;
            actions = null;
            work = null;
        }

        void Dialog(PanelGlue prefab, Vector2? point = null)
        {
            Dismiss();
            modal = Instantiate(modalPrefab, hud, false).Rect;
            actions = Instantiate(prefab, modal, false);
            dialog = actions.Rect;
            float width = dialog.rect.width;
            float height = dialog.rect.height;
            if (!point.HasValue)
            {
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, point.Value, null, out var pos);
            var bounds = hud.rect;
            float px = pos.x + width > bounds.xMax ? 1 : 0;
            float py = pos.y - height < bounds.yMin ? 0 : 1;
            dialog.pivot = new Vector2(px, py);
            dialog.localPosition = new Vector3(
                Mathf.Clamp(pos.x, bounds.xMin + px * width, bounds.xMax - (1 - px) * width),
                Mathf.Clamp(pos.y, bounds.yMin + py * height, bounds.yMax - (1 - py) * height),
                0);
        }

        void Back()
        {
            Dismiss();
            Render();
        }

        internal void OpenMenu(WeaponKey key, Vector2 point)
        {
            if (dialog || dragging.HasValue || vm.Count(key) == 0 || vm.Busy)
            {
                return;
            }
            SetSortOpen(false);
            Read(key);
            if (mode == Mode.Deposit)
            {
                Dialog(depositPrefab);
                actions.body.text = vm.Details(key);
                actions.Connect(PanelAction.Accept, () =>
                {
                    vm.Accept(key);
                    if (vm.Held.HasValue)
                    {
                        ShowSmith();
                    }
                    else
                    {
                        Back();
                    }
                });
                actions.Connect(PanelAction.Cancel, Back);
                return;
            }

            if (mode == Mode.Sale)
            {
                Dialog(salePrefab, point);
                actions.body.text = $"{vm.Name(key)}   {vm.Price(key)} G";
                bool available = vm.Available(key) > 0;
                actions.Connect(PanelAction.Check, () =>
                {
                    if (!checks.Add(key))
                    {
                        checks.Remove(key);
                    }
                    Back();
                }, checks.Contains(key) ? "선택 해제" : "일괄 판매 선택").interactable = available;
                actions.Connect(PanelAction.Quantity, () => Quantity(key, true)).interactable = available;
                actions.Connect(PanelAction.Cancel, Back);
                return;
            }

            Dialog(itemMenuPrefab, point);
            actions.Connect(PanelAction.Details, () =>
            {
                Dialog(detailsPrefab);
                actions.body.text = vm.Details(key);
                actions.Connect(PanelAction.Close, Back);
            });
            actions.Connect(PanelAction.Equip, () =>
            {
                vm.Equip(key);
                Back();
            }).interactable = vm.Equipable(key);
            actions.Connect(PanelAction.Discard, () => Quantity(key, false)).interactable = vm.Available(key) > 0;
            actions.Connect(PanelAction.Lock, () =>
            {
                vm.ToggleLock(key);
                Back();
            }, vm.IsLocked(key) ? "잠금 해제" : "잠금");
            actions.Connect(PanelAction.Cancel, Back);
        }

        void Quantity(WeaponKey key, bool sell)
        {
            Dialog(quantityPrefab);
            int max = vm.Available(key);
            int count = 1;
            var info = actions.body;
            void UpdateCount(int n)
            {
                count = Mathf.Clamp(n, 1, max);
                info.text = $"{vm.Name(key)}   {count}/{max}\n" + (sell ? $"{count * vm.Price(key)} G" : "버리면 복구할 수 없습니다");
            }

            UpdateCount(1);
            actions.Connect(PanelAction.Minus, () => UpdateCount(count - 1));
            actions.Connect(PanelAction.Plus, () => UpdateCount(count + 1));
            actions.Connect(PanelAction.Max, () => UpdateCount(max));
            actions.Connect(PanelAction.Next, () => Confirm(new Dictionary<WeaponKey, int> { { key, count } }, sell));
            actions.Connect(PanelAction.Cancel, Back);
        }

        void ConfirmBatch()
        {
            var request = new Dictionary<WeaponKey, int>();
            foreach (var key in checks)
            {
                if (vm.Available(key) > 0)
                {
                    request.Add(key, vm.Available(key));
                }
            }

            if (request.Count > 0)
            {
                Confirm(request, true);
            }
        }

        void Confirm(Dictionary<WeaponKey, int> request, bool sale)
        {
            var quote = vm.Preview(request, sale);
            var quantity = quote.Quantity;
            var total = quote.Total;
            Dialog(confirmPrefab);
            string summary = sale ? $"{request.Count}묶음 · {quantity}자루 판매\n총 {total} G" : $"{quantity}자루를 버릴까요?\n골드는 지급되지 않습니다";
            var info = actions.body;
            info.text = summary;
            var confirm = actions.Connect(PanelAction.Confirm, null, sale ? "판매 확정" : "버리기 확정");
            confirm.onClick.AddListener(() =>
            {
                if (!confirm.interactable)
                {
                    return;
                }
                confirm.interactable = false;
                if (!vm.Trade(quote))
                {
                    info.text = "수량 또는 거래 조건이 바뀌었습니다. 다시 선택하세요.";
                    return;
                }
                checks.Clear();
                Back();
            });
            actions.Connect(PanelAction.Cancel, Back);
        }

        void ShowSmith()
        {
            panel.SetActive(true);
            Dialog(smithWorkPrefab);
            work = actions.GetComponent<ForgeWorkGlue>();
            work.Bind(vm, actions);
            actions.Connect(PanelAction.Return, Close);
            Render();
        }
    }
}
