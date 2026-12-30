using TMPro;
using TopXTop.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Simulation
{
    /// <summary>성장 카드의 피로도와 헌터의 상처를 표시합니다. 전투 상태와 애니메이터는 변경하지 않습니다.</summary>
    public sealed class FatigueView : MonoBehaviour
    {
        /// <summary>누적 피로도의 비율을 표시하는 하단 막대입니다.</summary>
        [SerializeField] private Image fill;
        /// <summary>피로도와 실제 공격 속도 감소율입니다.</summary>
        [SerializeField] private TMP_Text caption;

        private MaterialPropertyBlock properties;
        private int previous = -1;
        private long contact = -1;
        private float lastPulse;

        internal void ShowHit(long now) => contact = now;
        internal void CancelSwing() => contact = -1;

        internal void Render(FatigueBrick fatigue, SpriteRenderer body, long now)
        {
            int value = Mathf.FloorToInt(fatigue.Points);
            float pulse = contact < 0 || now < contact ? 0 : Mathf.Clamp01(1 - (now - contact) / 260f);
            if (previous == value && pulse == lastPulse)
            {
                return;
            }
            if (value != previous)
            {
                fill.fillAmount = fatigue.Ratio;
                caption.text = value == 0 ? "피로도  0%" : $"피로도  {value}%    공속 -{(1 - fatigue.Speed) * 100:0.0}%";
                previous = value;
            }
            lastPulse = pulse;
            properties ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(properties);
            properties.SetFloat("_Wear", fatigue.Ratio);
            properties.SetFloat("_WoundFlash", pulse);
            body.SetPropertyBlock(properties);
        }
    }
}
