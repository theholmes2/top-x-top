using System;
using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using TopXTop.Combat;
using TopXTop.Enemy;
using TopXTop.Player;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>확정 피해와 실제 레벨 증가를 머리 위 HUD에 표시하고 글자를 재사용합니다.</summary>
    public sealed class CombatPopupGlue : MonoBehaviour
    {
        /// <summary>월드 머리 위치를 화면으로 투영하는 전투 카메라입니다.</summary>
        [SerializeField] private Camera battleCamera;
        /// <summary>레벨 문구의 시작 위치를 제공하는 플레이어 본체입니다.</summary>
        [SerializeField] private SpriteRenderer playerBody;
        /// <summary>비활성 원본이며 글꼴·정렬·크기를 공유합니다.</summary>
        [SerializeField] private TextMeshProUGUI template;
        /// <summary>확정 피해 숫자의 색입니다.</summary>
        [SerializeField] private Color damageColor = new Color(1f, .84f, .55f);
        /// <summary>레벨 상승 문구의 색입니다.</summary>
        [SerializeField] private Color levelColor = new Color(.45f, 1f, .92f);
        /// <summary>피해 숫자가 사라질 때까지의 초입니다.</summary>
        [SerializeField, Min(.01f)] private float damageSeconds = .65f;
        /// <summary>레벨 상승 문구가 사라질 때까지의 초입니다.</summary>
        [SerializeField, Min(.01f)] private float levelSeconds = 1f;
        /// <summary>문구가 올라가는 HUD 거리입니다.</summary>
        [SerializeField, Min(0f)] private float rise = 48f;

        private readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        private CombatHitBus hits;
        private EnemySpawnGlue enemies;
        private IDisposable levels;
        private int lastLevel;

        /// <summary>현재 레벨을 기준점으로 삼고 전투 Scope의 통지를 관찰합니다.</summary>
        public void Bind(CombatHitBus bus, EnemySpawnGlue spawner, PlayerGrowthViewModel model)
        {
            Unbind();
            if (!battleCamera || !playerBody || !template || !(transform is RectTransform))
            {
                Debug.LogError("전투 문구의 카메라·플레이어·글자 원본 연결을 확인하세요.", this);
                return;
            }

            hits = bus;
            enemies = spawner;
            hits.Hit += OnHit;
            levels = model.State.Subscribe(OnGrowth);
        }

        private void OnHit(EnemyState lease, int damage)
        {
            if (damage > 0 && enemies.TryGetHeadPosition(lease, out Vector3 head))
            {
                Show(head, damage.ToString(), damageColor, damageSeconds);
            }
        }

        private void OnGrowth(PlayerGrowthViewModel.Values value)
        {
            int previous = lastLevel;
            lastLevel = value.Level;
            if (previous > 0 && lastLevel > previous && playerBody)
            {
                Bounds body = playerBody.bounds;
                Show(new Vector3(body.center.x, body.max.y, body.center.z),
                    $"레벨 +{lastLevel - previous}", levelColor, levelSeconds);
            }
        }

        private void Show(Vector3 head, string message, Color color, float duration)
        {
            if (!isActiveAndEnabled || !battleCamera || !template)
            {
                return;
            }

            Vector3 screen = battleCamera.WorldToScreenPoint(head);
            var layer = (RectTransform)transform;
            if (screen.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                layer, screen, null, out Vector2 origin))
            {
                return;
            }

            TextMeshProUGUI label = Rent();
            var rect = label.rectTransform;
            rect.anchoredPosition = origin + Vector2.up * 12f;
            label.text = message;
            label.color = color;
            label.gameObject.SetActive(true);
            duration = Mathf.Max(.01f, duration);
            var sequence = DOTween.Sequence().SetTarget(label);
            sequence.Append(rect.DOAnchorPosY(rect.anchoredPosition.y + rise, duration).SetEase(Ease.OutQuad));
            sequence.Insert(duration * .4f, label.DOFade(0f, duration * .6f));
            sequence.OnKill(() =>
            {
                if (label)
                {
                    label.gameObject.SetActive(false);
                }
            });
        }

        private TextMeshProUGUI Rent()
        {
            foreach (var label in labels)
            {
                if (label && !label.gameObject.activeSelf)
                {
                    return label;
                }
            }

            var created = Instantiate(template, transform);
            labels.Add(created);
            return created;
        }

        /// <summary>관찰과 진행 중인 문구를 정리하고 다음 바인딩의 레벨 기준을 초기화합니다.</summary>
        public void Unbind()
        {
            if (hits != null)
            {
                hits.Hit -= OnHit;
            }
            hits = null;
            enemies = null;
            levels?.Dispose();
            levels = null;
            lastLevel = 0;
            foreach (var label in labels)
            {
                if (label)
                {
                    DOTween.Kill(label);
                    label.gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
