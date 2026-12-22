using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace TopXTop.Skill
{
    /// <summary>스킬 이름 버튼과 자동·대시 상태를 표시합니다.</summary>
    public sealed class CombatActionView : MonoBehaviour
    {
        /// <summary>스킬 목록만큼 복제할 버튼입니다.</summary>
        public Button SkillButton;
        /// <summary>스킬 버튼을 배치할 기존 가로 목록입니다.</summary>
        public RectTransform ButtonParent;
        /// <summary>자동 평타를 켜거나 끕니다.</summary>
        public Button Auto;
        /// <summary>대시 접근을 켜거나 끕니다.</summary>
        public Button Dash;
        private CombatActionViewModel model;
        private Button[] buttons;
        private IDisposable subscription;

        internal void Bind(CombatActionViewModel next)
        {
            Unbind();
            if (!SkillButton || !ButtonParent || !Auto || !Dash || !SkillButton.GetComponentInChildren<TMP_Text>(true))
            {
                Debug.LogError("전투 버튼 프리팹·부모·자동·대시 참조를 확인하세요.", this);
                return;
            }
            model = next;
            buttons = new Button[model.Slots.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                string id = model.Slots[i].Id;
                var button = Instantiate(SkillButton, ButtonParent, false);
                buttons[i] = button;
                button.gameObject.SetActive(true);
                button.transform.SetSiblingIndex(i);
                button.onClick.AddListener(() => model.Press(id));
            }
            Auto.onClick.AddListener(model.ToggleAuto);
            Dash.onClick.AddListener(model.ToggleDash);
            subscription = model.Changed.Subscribe(_ => Render());
            Render();
        }

        private void Render()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].GetComponentInChildren<TMP_Text>().text =
                    model.Slots[i].Name + (model.Pending == model.Slots[i].Id ? " [예약]" : "");
            }
            Auto.GetComponentInChildren<TMP_Text>().text = model.Auto ? "자동 켜짐" : "자동 꺼짐";
            Dash.GetComponentInChildren<TMP_Text>().text = model.Dash ? "대시 켜짐" : "대시 꺼짐";
        }

        internal void Unbind()
        {
            if (model == null)
            {
                return;
            }
            subscription?.Dispose();
            if (Auto)
            {
                Auto.onClick.RemoveListener(model.ToggleAuto);
            }
            if (Dash)
            {
                Dash.onClick.RemoveListener(model.ToggleDash);
            }
            foreach (var button in buttons)
            {
                if (!button)
                {
                    continue;
                }
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            model = null;
        }

        private void OnDestroy() => Unbind();
    }
}
