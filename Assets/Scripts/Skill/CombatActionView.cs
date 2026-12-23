using System;
using R3;
using DG.Tweening;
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
        /// <summary>자동 평타가 켜진 동안 제자리에서 회전할 아이콘입니다.</summary>
        [SerializeField] private RectTransform autoIcon;
        /// <summary>자동 아이콘이 한 바퀴 도는 시간입니다.</summary>
        [SerializeField, Min(.05f)] private float rotationSeconds = 1.6f;
        /// <summary>대시 잔상 두 장의 원본 아이콘입니다.</summary>
        [SerializeField] private Image dashIcon;
        /// <summary>대시 본체 뒤에 미리 배치한 두 장의 잔상입니다.</summary>
        [SerializeField] private Image[] dashCopies;
        /// <summary>잔상 한 장이 이동하며 사라지는 시간입니다.</summary>
        [SerializeField, Min(.05f)] private float trailSeconds = .75f;
        /// <summary>두 잔상의 시간차입니다. 겹침을 유지하도록 한 주기의 35~65%로 제한합니다.</summary>
        [SerializeField, Min(0)] private float trailInterval = .375f;
        /// <summary>아이콘 왼쪽으로 이동하는 최대 UI 거리입니다.</summary>
        [SerializeField, Min(0)] private float trailDistance = 80f;
        /// <summary>잔상 최대 불투명도입니다.</summary>
        [SerializeField, Range(0, 1)] private float trailAlpha = .38f;

        private Quaternion restRotation;
        private Tween rotation;
        private Tween trail;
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
            if (autoIcon)
            {
                restRotation = autoIcon.localRotation;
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
            RefreshEffects();
        }

        private void RefreshEffects()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }
            if (!model.Auto)
            {
                StopRotation();
            }
            else if (autoIcon && rotation == null)
            {
                rotation = DOTween.To(() => 0f, angle =>
                    autoIcon.localRotation = restRotation * Quaternion.Euler(0, 0, -angle),
                    360f, Mathf.Max(.05f, rotationSeconds))
                    .SetTarget(autoIcon)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1);
            }

            if (!model.Dash)
            {
                StopTrail();
            }
            else if (trail == null && dashIcon && dashCopies != null && dashCopies.Length == 2 &&
                dashCopies[0] && dashCopies[1])
            {
                StartTrail();
            }
        }

        private void StartTrail()
        {
            foreach (var copy in dashCopies)
            {
                copy.sprite = dashIcon.sprite;
                copy.raycastTarget = false;
                copy.enabled = true;
            }

            float duration = Mathf.Max(.05f, trailSeconds);
            float offset = Mathf.Clamp(trailInterval / duration, .35f, .65f);

            // 같은 시계에서 각 잔상을 따로 순환시켜 두 장이 함께 멈추는 구간을 없앱니다.
            RenderTrail(0f, offset);
            trail = DOTween.To(() => 0f, phase => RenderTrail(phase, offset), 1f, duration)
                .SetTarget(dashIcon)
                .SetEase(Ease.Linear)
                .SetLoops(-1);
        }

        private void RenderTrail(float phase, float offset)
        {
            Vector2 start = dashIcon.rectTransform.anchoredPosition;
            Color tint = dashIcon.color;

            for (int i = 0; i < dashCopies.Length; i++)
            {
                Image copy = dashCopies[i];
                float progress = Mathf.Repeat(phase + i * offset, 1f);

                // 왼쪽 경계는 잔상 전용 RectMask2D가 자르고, 남은 부분은 서서히 지웁니다.
                copy.rectTransform.anchoredPosition = start + Vector2.left * (trailDistance * progress);
                float fadeIn = Mathf.SmoothStep(0f, 1f, progress / .1f);
                float fadeOut = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.48f, 1f, progress));
                tint.a = trailAlpha * fadeIn * fadeOut;
                copy.color = tint;
            }
        }

        private void StopRotation()
        {
            rotation?.Kill();
            rotation = null;
            if (autoIcon)
            {
                autoIcon.localRotation = restRotation;
            }
        }

        private void StopTrail()
        {
            trail?.Kill();
            trail = null;
            if (dashCopies == null)
            {
                return;
            }
            foreach (var copy in dashCopies)
            {
                if (copy)
                {
                    copy.enabled = false;
                    if (dashIcon)
                    {
                        copy.rectTransform.anchoredPosition = dashIcon.rectTransform.anchoredPosition;
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (model != null)
            {
                StopRotation();
                StopTrail();
            }
        }

        private void OnEnable()
        {
            if (model != null)
            {
                RefreshEffects();
            }
        }

        internal void Unbind()
        {
            if (model == null)
            {
                return;
            }
            StopRotation();
            StopTrail();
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
