using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Difficulty
{
    /// <summary>탑과 마을을 바라보는 시작 화면의 대기 모션과 마을 진입 연출을 관리합니다.</summary>
    public sealed class TitleView : MonoBehaviour
    {
        /// <summary>암전 시 검은 바탕 위에서 사라지는 풍경입니다.</summary>
        [SerializeField] private CanvasGroup landscape;
        /// <summary>성문을 기준으로 확대할 배경과 헌터의 부모입니다.</summary>
        [SerializeField] private RectTransform vista;
        /// <summary>시작할 때 먼저 사라지는 검 로고입니다.</summary>
        [SerializeField] private CanvasGroup crest;
        /// <summary>절벽 위에 서 있는 헌터입니다.</summary>
        [SerializeField] private Image hunter;
        /// <summary>전투 캐릭터와 공유하는 대기 스프라이트입니다.</summary>
        [SerializeField] private Sprite[] idleFrames;
        /// <summary>마을 성문으로 다가가는 동안 적용할 최종 배율입니다.</summary>
        [SerializeField, Range(1f, 4f)] private float zoom = 2.2f;

        private Tween idle;

        internal void Show()
        {
            if (idle != null) return;
            landscape.alpha = crest.alpha = 1f;
            vista.localScale = Vector3.one;
            vista.anchoredPosition = Vector2.zero;
            hunter.sprite = idleFrames[0];
            idle = DOTween.To(() => 0f, frame =>
            {
                int index = Mathf.Min((int)frame, idleFrames.Length - 1);
                hunter.sprite = idleFrames[index];
            }, idleFrames.Length, .72f).SetEase(Ease.Linear).SetLoops(-1).SetUpdate(true);
        }

        internal Sequence EnterVillage(CanvasGroup title, CanvasGroup prompt)
        {
            // 풍경만 지우면 검은 바탕이 남고, 마지막에 바탕을 걷어 실제 집 화면을 보여줍니다.
            return DOTween.Sequence().SetUpdate(true)
                .Append(crest.DOFade(0f, .28f))
                .Join(prompt.DOFade(0f, .2f))
                .Insert(.12f, vista.DOScale(zoom, .92f).SetEase(Ease.InOutSine))
                .Insert(.12f, vista.DOAnchorPos(Vector2.Scale(vista.rect.size, Vector2.one * .5f - vista.pivot), .92f)
                    .SetEase(Ease.InOutSine))
                .Insert(.72f, landscape.DOFade(0f, .32f))
                .AppendInterval(.08f)
                .Append(title.DOFade(0f, .38f));
        }

        internal void StopIdle()
        {
            idle?.Kill();
            idle = null;
        }

        private void OnDestroy() => StopIdle();
    }
}