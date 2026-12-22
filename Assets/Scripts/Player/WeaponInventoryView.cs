using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TopXTop.Player
{
    /// <summary>무기 목록을 열고 선택·장착·강화 입력을 전달하는 텍스트 화면입니다.</summary>
    public sealed class WeaponInventoryView : MonoBehaviour
    {
        /// <summary>버튼으로 열고 닫는 목록입니다.</summary>
        [SerializeField] private GameObject panel;
        /// <summary>인벤토리를 여닫는 버튼입니다.</summary>
        [SerializeField] private Button toggle;
        /// <summary>고정 검 번호 순서로 연결한 네 선택 버튼입니다.</summary>
        [SerializeField] private Button[] rows;
        /// <summary>착용 조건과 강화 미리보기를 표시합니다.</summary>
        [SerializeField] private TMP_Text details;
        /// <summary>선택한 검을 장착합니다.</summary>
        [SerializeField] private Button equip;
        /// <summary>선택한 검을 한 단계 강화합니다.</summary>
        [SerializeField] private Button upgrade;
        private readonly UnityAction[] select = new UnityAction[4];
        private WeaponInventoryViewModel model;
        private IDisposable subscription;

        /// <summary>화면에 현재 모델을 연결하고 선택 버튼을 한 번씩 등록합니다.</summary>
        public void Bind(WeaponInventoryViewModel next)
        {
            Unbind();
            if (!panel || !toggle || !details || !equip || !upgrade || rows == null ||
                rows.Length != select.Length || Array.Exists(rows, row => !row || !row.GetComponentInChildren<TMP_Text>(true)))
            {
                throw new InvalidOperationException("무기 인벤토리의 목록·버튼·설명 연결을 확인하세요.");
            }
            model = next;
            for (int i = 0; i < rows.Length; i++)
            {
                SwordId id = (SwordId)i;
                select[i] = () => model.Select(id);
                rows[i].onClick.AddListener(select[i]);
            }
            toggle.onClick.AddListener(Toggle);
            equip.onClick.AddListener(model.Equip);
            upgrade.onClick.AddListener(model.Upgrade);
            subscription = model.Changed.Subscribe(_ => Render());
            Render();
        }

        private void Toggle()
        {
            panel.SetActive(!panel.activeSelf);
            Render();
        }

        private void Render()
        {
            if (!panel.activeSelf)
            {
                return;
            }
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].GetComponentInChildren<TMP_Text>().text = model.Row((SwordId)i);
            }
            details.text = model.Details();
            equip.interactable = model.CanEquip;
            upgrade.interactable = model.CanUpgrade;
        }

        /// <summary>기존 화면 입력과 구독의 수명을 종료합니다.</summary>
        public void Unbind()
        {
            if (model == null)
            {
                return;
            }
            subscription?.Dispose();
            toggle.onClick.RemoveListener(Toggle);
            equip.onClick.RemoveListener(model.Equip);
            upgrade.onClick.RemoveListener(model.Upgrade);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].onClick.RemoveListener(select[i]);
            }
            model = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
