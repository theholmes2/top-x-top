using System;
using R3;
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

        /// <summary>미사용 스탯·스킬 포인트입니다.</summary>
        [SerializeField] private TMP_Text points;

        /// <summary>현재 힘과 공격력입니다.</summary>
        [SerializeField] private TMP_Text stats;

        /// <summary>힘 투자 버튼입니다.</summary>
        [SerializeField] private Button invest;

        /// <summary>현재 로컬 지갑 잔액입니다.</summary>
        [SerializeField] private TMP_Text gold;

        private IDisposable goldSubscription;
        private IDisposable subscription;
        private PlayerGrowthViewModel model;

        /// <summary>전투 시작 전에 성장 HUD 연결을 검사합니다.</summary>
        public void ValidateReferences()
        {
            if (!level || !xp || !fill || !points || !stats || !gold || !invest)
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
            fill.fillAmount = value.RequiredXp == 0 ? 1f : (float)value.Xp / value.RequiredXp;
            points.text = $"스탯 포인트 {value.StatPoints}    스킬 포인트 {value.SkillPoints}";
            stats.text = $"힘 {value.Strength}    공격력 {value.Attack}";
            invest.interactable = value.CanInvestStrength;
        }

        /// <summary>화면 소유권이 끝나면 클릭과 상태 구독을 정리합니다.</summary>
        public void Unbind()
        {
            if (model != null && invest)
            {
                invest.onClick.RemoveListener(model.InvestStrength);
            }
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
