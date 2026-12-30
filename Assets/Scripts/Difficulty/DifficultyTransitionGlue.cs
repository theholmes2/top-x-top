using System;
using DG.Tweening;
using TMPro;
using TopXTop.Character;
using UnityEngine;

namespace TopXTop.Difficulty
{
    /// <summary>플레이어 퇴각과 화면 암전을 재생하고, 전투 Tick에 전환 구간의 완료만 알립니다.</summary>
    public sealed class DifficultyTransitionGlue : MonoBehaviour
    {
        private enum Phase
        {
            Idle,
            Retreat,
            Blackout,
            Reveal
        }

        /// <summary>화면 전체를 덮는 검은 Image의 투명도를 조절합니다.</summary>
        [SerializeField]
        private CanvasGroup blackout;

        /// <summary>암전 패널과 독립적으로 새 난이도를 표시하는 화면 중앙 문구입니다.</summary>
        [SerializeField]
        private TMP_Text difficultyTitle;

        /// <summary>퇴각 중 플레이어가 왼쪽으로 달릴 월드 거리입니다.</summary>
        [SerializeField, Min(0.01f)]
        private float retreatDistance = 1.5f;

        /// <summary>퇴각 시작부터 화면이 완전히 어두워질 때까지 걸리는 게임 초입니다.</summary>
        [SerializeField, Min(0.01f)]
        private float retreatSeconds = 0.45f;

        /// <summary>집 귀환 경계를 넘었을 때 화면이 어두워지는 시간입니다.</summary>
        [SerializeField, Min(.01f)] private float homeDarkenSeconds = .12f;

        /// <summary>새 전투가 시작된 뒤 화면이 밝아지는 데 걸리는 게임 초입니다.</summary>
        [SerializeField, Min(0.01f)]
        private float revealSeconds = 0.35f;

        /// <summary>화면이 밝아진 다음 중앙 문구가 사라지는 데 걸리는 게임 초입니다.</summary>
        [SerializeField, Min(0.01f)]
        private float titleFadeSeconds = 0.75f;

        private Phase phase;
        private Sequence sequence;
        private CharacterAnimationGlue retreatingPlayer;
        private Vector3 originalLocalPosition;
        private bool originalFlipX;

        /// <summary>진행 중 비활성화 또는 외부 Tween 취소로 연출이 중단됐음을 Tick에 알립니다.</summary>
        public event Action Interrupted;

        /// <summary>화면 암전과 난이도 문구의 참조 및 퇴각 시간을 확인합니다.</summary>
        public void ValidateReferences()
        {
            if (blackout == null || difficultyTitle == null ||
                difficultyTitle.transform.IsChildOf(blackout.transform))
            {
                throw new InvalidOperationException(
                    $"난이도 전환 '{name}'에는 암전용 CanvasGroup과 그 바깥의 중앙 TMP 문구가 필요합니다.");
            }

            if (!IsPositiveFinite(retreatDistance) || !IsPositiveFinite(retreatSeconds) ||
                !IsPositiveFinite(homeDarkenSeconds) || !IsPositiveFinite(revealSeconds) || !IsPositiveFinite(titleFadeSeconds))
            {
                throw new InvalidOperationException($"난이도 전환 '{name}'의 거리와 시간은 유한한 양수여야 합니다.");
            }
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsInfinity(value);
        }

        private void Awake()
        {
            if (difficultyTitle != null)
            {
                difficultyTitle.raycastTarget = false;
            }

            HideOverlay();
        }

        /// <summary>플레이어를 왼쪽으로 달리게 하고 완전히 암전된 뒤 한 번 통지합니다.</summary>
        public void BeginRetreat(CharacterAnimationGlue player, Action onBlackout, bool home = false, float? signX = null)
        {
            ValidateReferences();
            if (!isActiveAndEnabled || phase != Phase.Idle)
            {
                throw new InvalidOperationException($"난이도 전환 '{name}'에서 퇴각을 시작할 수 없습니다.");
            }

            if (player == null || player.Body == null || onBlackout == null)
            {
                throw new ArgumentException("퇴각에는 플레이어 외형과 암전 완료 수신자가 필요합니다.");
            }

            phase = Phase.Retreat;
            originalLocalPosition = player.transform.localPosition;
            originalFlipX = player.Body.flipX;
            retreatingPlayer = player;

            try
            {
                player.ResetToIdle();
                player.SetMoving(true);
                // 오른쪽을 향하도록 제작한 스프라이트의 월드 X 방향에는 부모의 반전도 포함됩니다.
                float destinationX = signX ?? player.transform.position.x - retreatDistance;
                bool left = destinationX < player.transform.position.x;
                player.Body.flipX = left == (player.Body.transform.TransformVector(Vector3.right).x > 0f);
                blackout.alpha = 0f;
                blackout.blocksRaycasts = true;
                difficultyTitle.alpha = 0f;

                Sequence current = CreateSequence();
                current.Append(player.transform.DOMoveX(destinationX, retreatSeconds).SetEase(Ease.Linear));
                var fade = DOTween.To(() => blackout.alpha, alpha => blackout.alpha = alpha, 1f,
                    home || signX.HasValue ? Mathf.Min(retreatSeconds, homeDarkenSeconds) : retreatSeconds)
                    .SetEase(Ease.InQuad);
                if (signX.HasValue)
                {
                    current.Append(fade);
                }
                else
                {
                    current.Join(fade);
                }
                current.OnComplete(() =>
                {
                    if (sequence != current)
                    {
                        return;
                    }

                    sequence = null;
                    phase = Phase.Blackout;
                    try
                    {
                        RestorePlayer();
                    }
                    finally
                    {
                        onBlackout();
                    }
                });
                current.Play();
            }
            catch
            {
                CancelTransition();
                throw;
            }
        }

        /// <summary>새 적을 스폰한 Tick에서 화면을 밝히고 중앙 난이도 문구를 지운 뒤 완료를 알립니다.</summary>
        public void BeginReveal(string title, Action onFinished, CharacterAnimationGlue homePlayer = null)
        {
            if (phase != Phase.Blackout || !isActiveAndEnabled || onFinished == null || string.IsNullOrEmpty(title))
            {
                throw new InvalidOperationException("암전 완료 후 유효한 난이도와 수신자로 화면을 복구해야 합니다.");
            }

            try
            {
                phase = Phase.Reveal;
                difficultyTitle.text = title;
                difficultyTitle.alpha = 1f;

                Sequence current = CreateSequence();
                current.Append(DOTween.To(() => blackout.alpha, alpha => blackout.alpha = alpha, 0f, revealSeconds)
                    .SetEase(Ease.Linear));
                if (homePlayer != null)
                {
                    retreatingPlayer = homePlayer;
                    originalLocalPosition = homePlayer.transform.localPosition;
                    originalFlipX = homePlayer.Body != null && homePlayer.Body.flipX;
                    float destination = homePlayer.transform.position.x;
                    homePlayer.transform.position += Vector3.left * retreatDistance;
                    homePlayer.SetMoving(true);
                    current.Join(homePlayer.transform.DOMoveX(destination, revealSeconds).SetEase(Ease.Linear)
                        .OnComplete(RestorePlayer));
                }
                current.Append(DOTween.To(() => difficultyTitle.alpha, alpha => difficultyTitle.alpha = alpha, 0f, titleFadeSeconds)
                    .SetEase(Ease.Linear));
                current.OnComplete(() =>
                {
                    if (sequence != current)
                    {
                        return;
                    }

                    sequence = null;
                    phase = Phase.Idle;
                    HideOverlay();
                    onFinished();
                });
                current.Play();
            }
            catch
            {
                CancelTransition();
                throw;
            }
        }

        private Sequence CreateSequence()
        {
            var current = DOTween.Sequence().SetAutoKill(true).Pause();
            sequence = current;
            current.OnKill(() =>
            {
                // 정상 완료와 명시적 취소는 먼저 소유권을 해제하므로 외부 중단만 통지합니다.
                if (sequence == current)
                {
                    sequence = null;
                    Interrupt();
                }
            });
            return current;
        }

        /// <summary>소유한 연출을 중지하고 플레이어 위치·방향과 화면 입력을 정리합니다.</summary>
        public void CancelTransition()
        {
            phase = Phase.Idle;
            Sequence owned = sequence;
            sequence = null;
            if (owned != null)
            {
                owned.Kill(false);
            }

            RestorePlayer();
            HideOverlay();
        }

        private void RestorePlayer()
        {
            CharacterAnimationGlue player = retreatingPlayer;
            retreatingPlayer = null;
            if (player == null)
            {
                return;
            }

            player.transform.localPosition = originalLocalPosition;
            if (player.Body != null)
            {
                player.Body.flipX = originalFlipX;
            }

            player.SetMoving(false);
            player.ResetToIdle();
        }

        private void HideOverlay()
        {
            if (blackout != null)
            {
                blackout.alpha = 0f;
                blackout.blocksRaycasts = false;
            }

            if (difficultyTitle != null)
            {
                difficultyTitle.alpha = 0f;
            }
        }

        private void Interrupt()
        {
            if (phase != Phase.Idle)
            {
                CancelTransition();
                Interrupted?.Invoke();
            }
        }

        private void OnDisable()
        {
            Interrupt();
        }
    }
}
