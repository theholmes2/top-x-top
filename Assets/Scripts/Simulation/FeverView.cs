using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Simulation
{
    /// <summary>도시에서만 게이지와 남은 피버 시간, 연속 처치 수를 표시합니다.</summary>
    public sealed class FeverView : MonoBehaviour
    {
        /// <summary>왼쪽에서 오른쪽으로 차오르는 게이지입니다.</summary>
        [SerializeField] private Image fill;
        /// <summary>피버 발동 전후의 문구입니다.</summary>
        [SerializeField] private TMP_Text label;
        /// <summary>타격 방향으로 뻗는 빛줄기입니다.</summary>
        [SerializeField] private FeverSlashGraphic streak;
        private int shown = -1;
        private bool active;

        internal void Render(float ratio, bool running, int kills)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            fill.fillAmount = ratio;
            int value = running ? kills : Mathf.FloorToInt(ratio * 100);
            if (value == shown && running == active)
            {
                return;
            }
            active = running;
            shown = value;
            fill.color = running ? new Color(1f, .31f, .06f) : new Color(1f, .73f, .2f);
            label.text = running ? $"FEVER!   {kills} 처치" : $"FEVER   {value}%";
        }

        internal void Flash(Camera camera, Vector3 contact, float progress, int stage)
        {
            streak.enabled = progress < 1;
            if (!streak.enabled)
            {
                return;
            }
            var rect = streak.rectTransform;
            var viewport = camera.WorldToViewportPoint(contact);
            rect.anchorMin = rect.anchorMax = new Vector2(viewport.x, viewport.y);
            rect.anchoredPosition = Vector2.zero;
            rect.localRotation = Quaternion.Euler(0, 0, stage % 2 == 0 ? -17 : 17);
            rect.sizeDelta = new Vector2(224 + 160 * progress, 260);
            streak.Sample(progress);
        }

        internal void Hide()
        {
            streak.enabled = false;
            gameObject.SetActive(false);
        }
    }
}
