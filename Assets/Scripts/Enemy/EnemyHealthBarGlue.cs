using System;
using R3;
using UnityEngine;

namespace TopXTop.Enemy
{
    /// <summary>대여별 체력을 표시하고 표시 오류가 발생하면 체력바만 비활성화합니다.</summary>
    public sealed class EnemyHealthBarGlue : MonoBehaviour
    {
        /// <summary>왼쪽부터 체력 비율만큼 표시되는 채움 영역입니다.</summary>
        [SerializeField]
        private RectTransform fill;

        /// <summary>피격 전 체력을 잠시 남기는 뒤쪽 채움입니다.</summary>
        [SerializeField] private RectTransform delayedFill;
        /// <summary>두 바가 맞닿은 뒤 첫 피해에만 적용하는 대기 시간입니다.</summary>
        [SerializeField, Min(0)] private float delaySeconds = .2f;
        /// <summary>초당 따라잡는 최대 체력 비율입니다.</summary>
        [SerializeField, Min(.01f)] private float recoveryRate = 1.5f;
        private float remainingDelay;
        private float target;
        private float shown;
        private bool initialized;

        internal void Advance(float seconds)
        {
            if (!initialized || presentationFailed || shown <= target || target <= 0)
            {
                return;
            }

            try
            {
                float wait = Mathf.Min(seconds, remainingDelay);
                remainingDelay -= wait;
                shown = Mathf.MoveTowards(shown, target, recoveryRate * (seconds - wait));
                delayedFill.anchorMax = new Vector2(shown, 1);
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }
        }

        /// <summary>전용 체력바 루트의 투명도입니다.</summary>
        [SerializeField]
        private CanvasGroup opacity;

        /// <summary>체력바 정렬을 적용할 전용 월드 Canvas입니다.</summary>
        [SerializeField]
        private Canvas displayCanvas;

        /// <summary>이번 대여의 체력 원본을 구독하는 ViewModel입니다.</summary>
        private EnemyHealthViewModel viewModel;

        /// <summary>이번 대여의 화면 구독입니다.</summary>
        private IDisposable subscription;

        /// <summary>현재 대여에서 표시를 중단했는지 나타냅니다.</summary>
        private bool presentationFailed;

        /// <summary>체력바가 전용 자식 루트에 연결되어 있는지 검사합니다.</summary>
        public void ValidateReferences()
        {
            if (!delayedFill || delayedFill == fill || !delayedFill.IsChildOf(transform) ||
                fill == null || opacity == null || displayCanvas == null ||
                opacity.gameObject != gameObject || displayCanvas.gameObject != gameObject ||
                fill == transform || !fill.IsChildOf(transform))
            {
                throw new InvalidOperationException($"체력바 '{name}'의 전용 루트·Fill·Opacity·Canvas 참조가 필요합니다.");
            }
        }

        /// <summary>표시를 시도하며 실패하더라도 유효한 전투 상태의 대여를 중단하지 않습니다.</summary>
        public bool TryBind(EnemyState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            ReleaseBindings();
            presentationFailed = false;
            try
            {
                ValidateReferences();
                opacity.alpha = 1f;
                viewModel = new EnemyHealthViewModel(state);
                subscription = viewModel.Values.Subscribe(Render);
                if (presentationFailed)
                {
                    ReleaseBindings();
                    return false;
                }

                return true;
            }
            catch (Exception error)
            {
                DisablePresentation(error);
                ReleaseBindings();
                return false;
            }
        }

        /// <summary>표시 오류 여부와 관계없이 View 구독과 VM을 각각 정리합니다.</summary>
        public void Unbind()
        {
            ReleaseBindings();
            if (!presentationFailed)
            {
                SetOpacity(1f);
            }
        }

        /// <summary>부모 적의 수명은 유지하며 이 대여의 체력바 표시를 끕니다.</summary>
        public void DisablePresentation(Exception error)
        {
            if (!presentationFailed)
            {
                presentationFailed = true;
                Debug.LogWarning($"체력바 '{name}' 표시를 중단합니다. {error}", this);
            }

            HidePresentation();
        }

        /// <summary>전용 UI 루트만 끄고 잘못된 배치에서도 적 본체의 활성 상태는 유지합니다.</summary>
        private void HidePresentation()
        {
            // 잘못된 배치로 적 본체를 포함한 루트가 지정되어도 전투 객체는 끄지 않습니다.
            var owner = GetComponentInParent<EnemyGlue>(true);
            bool containsBody = owner != null && owner.Body != null &&
                owner.Body.transform.IsChildOf(transform);
            if (owner != null && (owner.gameObject == gameObject || containsBody))
            {
                foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
                {
                    canvas.enabled = false;
                }

                return;
            }

            gameObject.SetActive(false);
        }

        /// <summary>본체 페이드의 투명도를 적용하며 실패하면 체력바를 끕니다.</summary>
        public void SetOpacity(float alpha)
        {
            if (presentationFailed)
            {
                return;
            }

            try
            {
                ValidateReferences();
                opacity.alpha = alpha;
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }
        }

        /// <summary>정렬을 적용하며 표시 실패가 본체 정렬과 풀 반환에 전파되지 않게 합니다.</summary>
        public void SetDisplayOrder(int order)
        {
            if (presentationFailed)
            {
                return;
            }

            try
            {
                ValidateReferences();
                displayCanvas.sortingOrder = (int)Math.Max(short.MinValue, Math.Min(short.MaxValue, 20L + order));
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }
        }

        /// <summary>한 번 실패한 표시를 재실행하지 않고 이후 HP 변경은 전투 상태에서 계속 처리합니다.</summary>
        private void Render((int Current, int Max) value)
        {
            if (presentationFailed)
            {
                return;
            }

            try
            {
                ValidateReferences();
                float next = (float)value.Current / value.Max;
                if (!initialized || next >= shown || next <= 0)
                {
                    initialized = true;
                    shown = next;
                    remainingDelay = 0;
                    delayedFill.anchorMax = new Vector2(next, 1);
                }
                else if (shown == target)
                {
                    remainingDelay = delaySeconds;
                }
                target = next;
                fill.anchorMax = new Vector2(next, 1);
                gameObject.SetActive(value.Current > 0);
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }
        }

        /// <summary>한 정리 작업의 예외가 나머지 구독 해제를 막지 않게 합니다.</summary>
        private void ReleaseBindings()
        {
            initialized = false;
            remainingDelay = 0;
            IDisposable previousSubscription = subscription;
            EnemyHealthViewModel previousModel = viewModel;
            subscription = null;
            viewModel = null;
            try
            {
                previousSubscription?.Dispose();
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }

            try
            {
                previousModel?.Dispose();
            }
            catch (Exception error)
            {
                DisablePresentation(error);
            }
        }

        /// <summary>소유자가 연결하지 않은 체력바가 적 활성화와 함께 노출되지 않게 합니다.</summary>
        private void OnEnable()
        {
            if (Application.isPlaying && (viewModel == null || presentationFailed))
            {
                HidePresentation();
            }
        }

        /// <summary>씬에서 먼저 파괴되더라도 대여 구독을 해제합니다.</summary>
        private void OnDestroy()
        {
            ReleaseBindings();
        }
    }
}
