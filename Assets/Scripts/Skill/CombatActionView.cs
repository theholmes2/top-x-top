using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TopXTop.Skill
{
    /// <summary>스킬 이름 버튼과 자동·대시 상태를 표시합니다.</summary>
    public sealed class CombatActionView : MonoBehaviour
    {
        /// <summary>스킬 목록만큼 복제할 버튼입니다.</summary>
        public Button Template;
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
            model = next;
            buttons = new Button[model.Ids.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                string id = model.Ids[i];
                var button = Instantiate(Template, Template.transform.parent, false);
                buttons[i] = button;
                button.gameObject.SetActive(true);
                button.transform.SetSiblingIndex(i);
                button.onClick.AddListener(() => model.Press(id));
            }
            Template.gameObject.SetActive(false);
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
                    model.Names[i] + (model.Pending == model.Ids[i] ? " [예약]" : "");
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
            subscription.Dispose();
            Auto.onClick.RemoveListener(model.ToggleAuto);
            Dash.onClick.RemoveListener(model.ToggleDash);
            foreach (var button in buttons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            model = null;
        }

        private void OnDestroy() => Unbind();
    }
}
