using System;
using R3;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Player
{
    /// <summary>도시 HUD에 성장 수치를 표시하고 힘 버튼을 연결합니다.</summary>
    public sealed class PlayerGrowthView : MonoBehaviour
    {
        /// <summary>현재 레벨입니다.</summary>
        [SerializeField] private TMP_Text level;

        /// <summary>경험치 진행 수치입니다.</summary>
        [SerializeField] private TMP_Text xp;

        /// <summary>경험치 바 채움입니다.</summary>
        [SerializeField] private Image fill;

        /// <summary>남은 스탯 포인트입니다.</summary>
        [SerializeField] private TMP_Text points;
        /// <summary>남은 스킬 포인트입니다.</summary>
        [SerializeField] private TMP_Text skillPoints;

        /// <summary>현재 힘과 공격력입니다.</summary>
        [SerializeField] private TMP_Text stats;

        /// <summary>힘 투자 버튼입니다.</summary>
        [SerializeField] private Button invest;

        /// <summary>현재 로컬 지갑 잔액입니다.</summary>
        [SerializeField] private TMP_Text gold;

        /// <summary>경험치 바가 한 구간을 채우는 시간입니다. 0이면 즉시 표시합니다.</summary>
        [SerializeField, Min(0)] private float fillSeconds = .3f;

        /// <summary>경험치 채움 속도 곡선입니다.</summary>
        [SerializeField] private Ease fillEase = Ease.OutQuad;

        private Tween fillTween;
        private bool fillingToEnd;
        private int displayedLevel;
        private int targetLevel;
        private float targetRatio;

        private IDisposable goldSubscription;
        private IDisposable subscription;
        private PlayerGrowthViewModel model;

        /// <summary>전투 시작 전에 성장 HUD 연결을 검사합니다.</summary>
        public void ValidateReferences()
        {
            if (!level || !xp || !fill || !points || !skillPoints || !stats || !gold || !invest)
            {
                throw new InvalidOperationException("성장 HUD의 레벨·XP·포인트·능력치·골드·버튼 연결을 확인하세요.");
            }
        }

        /// <summary>이전 바인딩을 정리하고 최신 상태와 버튼을 한 번 연결합니다.</summary>
        public void Bind(PlayerGrowthViewModel next)
        {
            Unbind();
            model = next ?? throw new ArgumentNullException(nameof(next));
            subscription = model.State.Subscribe(Render);
            goldSubscription = model.Gold.Subscribe(balance => gold.text = $"골드 {balance}");
            invest.onClick.AddListener(model.InvestStrength);
        }

        private void Render(PlayerGrowthViewModel.Values value)
        {
            level.text = $"레벨 {value.Level}";
            xp.text = value.RequiredXp == 0 ? "MAX" : $"XP  {value.Xp} / {value.RequiredXp}";
            DisplayExperience(value);
            points.text = $"스탯 포인트   <b><color=#FFCE73>{value.StatPoints}</color></b>";
            skillPoints.text = $"스킬 포인트   <b><color=#86D9FF>{value.SkillPoints}</color></b>";
            stats.text = $"힘 {value.Strength}    공격력 {value.Attack}";
            invest.interactable = value.CanInvestStrength;
        }

        private void DisplayExperience(PlayerGrowthViewModel.Values value)
        {
            bool maximum = value.RequiredXp == 0;
            float ratio = maximum ? 1f : Mathf.Clamp01((float)value.Xp / value.RequiredXp);
            bool restored = value.Level < targetLevel || (value.Level == targetLevel && ratio < targetRatio);
            bool changed = value.Level != targetLevel || ratio != targetRatio;
            targetLevel = value.Level;
            targetRatio = ratio;

            if (displayedLevel == 0 || restored || !isActiveAndEnabled || fillSeconds <= 0)
            {
                SnapExperience();
                return;
            }
            if (!changed)
            {
                return;
            }

            // 다음 레벨로 넘어가는 중이면 현재 채움을 마친 뒤 최신 목표를 읽습니다.
            if (fillTween != null && displayedLevel < targetLevel && fillingToEnd)
            {
                return;
            }
            StopFill();
            AnimateSegment();
        }

        private void AnimateSegment()
        {
            fillingToEnd = displayedLevel < targetLevel;
            float destination = fillingToEnd ? 1f : targetRatio;
            if (!fillingToEnd && fill.fillAmount == destination)
            {
                return;
            }

            fillTween = DOTween.To(() => fill.fillAmount, amount => fill.fillAmount = amount,
                    destination, fillSeconds)
                .SetTarget(fill)
                .SetEase(fillEase)
                .OnComplete(FinishSegment);
        }

        private void FinishSegment()
        {
            fillTween = null;
            if (!fillingToEnd)
            {
                return;
            }

            displayedLevel++;
            if (displayedLevel == targetLevel && targetRatio == 1f)
            {
                return;
            }
            fill.fillAmount = 0f;
            AnimateSegment();
        }

        private void StopFill()
        {
            fillTween?.Kill();
            fillTween = null;
        }

        private void SnapExperience()
        {
            StopFill();
            displayedLevel = targetLevel;
            fill.fillAmount = targetRatio;
        }

        private void OnDisable()
        {
            if (model != null && fill)
            {
                SnapExperience();
            }
        }

        /// <summary>화면 소유권이 끝나면 클릭과 상태 구독을 정리합니다.</summary>
        public void Unbind()
        {
            if (model != null && invest)
            {
                invest.onClick.RemoveListener(model.InvestStrength);
            }
            StopFill();
            displayedLevel = 0;
            goldSubscription?.Dispose();
            goldSubscription = null;
            subscription?.Dispose();
            subscription = null;
            model = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
