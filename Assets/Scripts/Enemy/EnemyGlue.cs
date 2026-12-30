using System;
using TopXTop.Character;
using TopXTop.Combat;
using VContainer;
using UnityEngine;

namespace TopXTop.Enemy
{
    /// <summary>종류별 프리팹의 정의를 읽어 대여마다 새 적 상태를 연결합니다.</summary>
    public sealed class EnemyGlue : MonoBehaviour
    {
        /// <summary>이 적이 지원하는 피격 연출 연결부입니다.</summary>
        [SerializeField]
        private CharacterAnimationGlue animationGlue;

        /// <summary>현재 대여에서 마지막으로 전달한 이동 상태입니다.</summary>
        private bool moving;

        /// <summary>현재 대여의 체력을 표시할 월드 체력바입니다.</summary>
        [SerializeField]
        private EnemyHealthBarGlue healthBar;

        /// <summary>컴포넌트 참조가 누락되어도 비활성화할 전용 체력바 루트입니다.</summary>
        [SerializeField]
        private GameObject healthBarRoot;

        /// <summary>색·정렬·페이드에 공통으로 사용할 본체입니다.</summary>
        [SerializeField]
        private SpriteRenderer body;

        /// <summary>개체 실행 상태를 저장하지 않는 페이드 계산기입니다.</summary>
        private SpawnFadeBrick fade;

        /// <summary>이번 대여의 페이드가 조절하는 본체 렌더러입니다.</summary>
        private SpriteRenderer fadeRenderer;

        /// <summary>이번 대여의 페이드가 복원할 원래 알파입니다.</summary>
        private float originalAlpha;

        /// <summary>이번 대여가 등장할 때 앞에 다른 활성 적이 있었는지 기록합니다.</summary>
        private bool spawnedBehindEnemies;

        /// <summary>이번 대여의 페이드가 시작된 뒤 흐른 게임 시간입니다.</summary>
        private float fadeElapsed;

        /// <summary>현재 전투 Scope의 피격 신호를 받는 버스입니다.</summary>
        private CombatHitBus hitBus;

        /// <summary>현재 대여에 연결된 상태입니다. 반환 후에는 null입니다.</summary>
        private EnemyState state;

        /// <summary>현재 대여의 종류이며 반환 후에는 None입니다.</summary>
        public EnemyId EnemyId { get; private set; }

        /// <summary>현재 전투와 공유할 상태입니다. 초기화 전과 반환 후에는 null입니다.</summary>
        public EnemyState State => state;

        /// <summary>풀 복원 시 사용할 명시적인 본체 참조입니다.</summary>
        public SpriteRenderer Body => body;

        /// <summary>피격 문구가 출발할 현재 대여의 머리 위치입니다.</summary>
        public Vector3 PopupHead => healthBarRoot != null
            ? healthBarRoot.transform.position
            : new Vector3(body.bounds.center.x, body.bounds.max.y, body.bounds.center.z);

        /// <summary>표시 선택 기능과 분리하여 전투에 필요한 본체만 검사합니다.</summary>
        public void ValidateRequiredReferences()
        {
            if (body == null)
            {
                throw new InvalidOperationException($"적 '{name}'의 Body SpriteRenderer 참조가 필요합니다.");
            }
        }

        /// <summary>원본 프리팹을 변경하지 않고 체력바 참조 오류를 시작 전에 안내합니다.</summary>
        public void ReportPresentationReferences()
        {
            if (healthBar == null)
            {
                Debug.LogWarning($"적 '{name}'의 체력바 참조가 없습니다. 해당 표시는 비활성화됩니다.", this);
                return;
            }

            try
            {
                healthBar.ValidateReferences();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"적 '{name}'의 체력바 연결을 확인해야 합니다. {error.Message}", this);
            }
        }

        /// <summary>풀에서 최초 인스턴스 생성 시 현재 전투의 이벤트 버스를 주입받습니다.</summary>
        /// <param name="bus">전투 Scope가 소유하는 피격 이벤트 버스입니다.</param>
        [Inject]
        private void Construct(CombatHitBus bus, SpawnFadeBrick fade)
        {
            hitBus = bus;
            this.fade = fade;
        }

        /// <summary>스폰 담당이 활성화한 직후 이번 대여를 Idle부터 표시합니다.</summary>
        public void ShowIdle()
        {
            if (animationGlue != null)
            {
                moving = false;
                animationGlue.SetMoving(false);
                animationGlue.ResetToIdle();
            }
        }

        /// <summary>실제 이동 여부가 바뀌면 Idle과 Run 사이의 전환 조건을 갱신합니다.</summary>
        public void SetMoving(bool isMoving)
        {
            if (animationGlue == null || moving == isMoving)
            {
                return;
            }

            moving = isMoving;
            animationGlue.SetMoving(isMoving);
        }

        /// <summary>활성화 전에 이번 대여의 본체와 체력바를 투명하게 준비합니다.</summary>
        /// <param name="hasEnemiesAhead">등장 지점이 기존 적의 뒤 칸이면 참입니다.</param>
        public void BeginSpawnFade(bool hasEnemiesAhead)
        {
            FinishSpawnFade();
            fadeRenderer = body;
            if (fadeRenderer == null)
            {
                return;
            }

            spawnedBehindEnemies = hasEnemiesAhead;
            originalAlpha = fadeRenderer.color.a;
            SetSpawnAlpha(0f);
        }

        /// <summary>중앙 Tick의 게임 시간으로 현재 대여의 페이드를 갱신합니다.</summary>
        /// <param name="deltaSeconds">이번 프레임에 흐른 게임 시간입니다.</param>
        public void AdvanceSpawnFade(float deltaSeconds, float approachFraction = 0f)
        {
            if (healthBar)
            {
                healthBar.Advance(deltaSeconds);
            }
            if (fadeRenderer == null || deltaSeconds <= 0f)
            {
                return;
            }

            var result = fade.Advance(spawnedBehindEnemies, fadeElapsed, deltaSeconds, approachFraction);
            fadeElapsed = result.Elapsed;
            if (result.Fraction >= 1f)
            {
                FinishSpawnFade();
                return;
            }

            SetSpawnAlpha(originalAlpha * result.Fraction);
        }

        /// <summary>현재 색의 RGB를 유지하며 페이드 알파만 반영합니다.</summary>
        private void SetSpawnAlpha(float alpha)
        {
            Color color = fadeRenderer.color;
            color.a = alpha;
            fadeRenderer.color = color;
            healthBar?.SetOpacity(alpha);
        }

        /// <summary>피버 무리는 한 번에 처치되므로 체력바를 숨기고 반환 전에 복원합니다.</summary>
        internal void SetFeverBarHidden(bool hidden)
        {
            healthBar?.SetOpacity(hidden ? 0f : 1f);
        }

        internal void ShowSwing() => animationGlue?.ShowSwing();

        /// <summary>원래 알파를 복원하고 대여의 페이드 진행을 정리합니다.</summary>
        public void FinishSpawnFade()
        {
            if (fadeRenderer != null)
            {
                SetSpawnAlpha(originalAlpha);
            }

            fadeRenderer = null;
            spawnedBehindEnemies = false;
            fadeElapsed = 0f;
        }

        /// <summary>지원하는 적에 한해 사망 연출을 시작합니다.</summary>
        public bool TryPlayDeath()
        {
            FinishSpawnFade();
            return animationGlue != null && animationGlue.TryPlayDeath();
        }

        /// <summary>현재 사망 연출을 마쳤는지 확인합니다.</summary>
        public bool IsDeathFinished()
        {
            return animationGlue == null || animationGlue.IsDeathFinished();
        }

        /// <summary>외부 전투와 공유할 적 상태를 연결합니다.</summary>
        /// <param name="enemyState">이 개체에 연결할 상태입니다.</param>
        public void BindState(EnemyId id, EnemyState enemyState)
        {
            if (enemyState == null)
            {
                throw new ArgumentNullException(nameof(enemyState));
            }

            if (id == EnemyId.None || !Enum.IsDefined(typeof(EnemyId), id))
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

            ValidateRequiredReferences();
            UnbindState();
            EnemyId = id;
            state = enemyState;
            state.ObserverError = Debug.LogException;
            if (healthBar != null)
            {
                healthBar.TryBind(enemyState);
            }
            else
            {
                ReportPresentationReferences();
                HideMissingHealthBar();
            }
            if (animationGlue != null && hitBus != null)
            {
                hitBus.Hit += OnHit;
            }
        }

        /// <summary>연결되지 않은 UI를 끄되 잘못된 루트가 본체를 포함하면 비활성화하지 않습니다.</summary>
        private void HideMissingHealthBar()
        {
            if (healthBarRoot != null && healthBarRoot != gameObject &&
                healthBarRoot.transform.IsChildOf(transform) &&
                (body == null || !body.transform.IsChildOf(healthBarRoot.transform)))
            {
                // 누락된 공급 경로를 재연결하지 않고, 남은 UI의 구독과 표시만 종료합니다.
                if (healthBarRoot.TryGetComponent<EnemyHealthBarGlue>(out var orphanedView))
                {
                    orphanedView.DisablePresentation(new InvalidOperationException(
                        $"적 '{name}'의 체력바 컴포넌트 참조가 연결되지 않았습니다."));
                    orphanedView.Unbind();
                }

                healthBarRoot.SetActive(false);
            }
        }

        /// <summary>겹친 적의 표시 순서를 Unity가 지원하는 정수 범위 안에서 지정합니다.</summary>
        /// <param name="order">현재 활성 목록에서 계산한 표시 순서입니다.</param>
        public void SetDisplayOrder(int order)
        {
            if (body == null)
            {
                throw new InvalidOperationException($"적 '{name}'의 Body SpriteRenderer가 필요합니다.");
            }

            body.sortingOrder = Mathf.Clamp(order, short.MinValue, short.MaxValue);
            healthBar?.SetDisplayOrder(body.sortingOrder);
        }

        /// <summary>이번 대여의 피격 구독과 State 참조를 해제합니다.</summary>
        public void UnbindState()
        {
            if (hitBus != null)
            {
                hitBus.Hit -= OnHit;
            }

            if (state != null)
            {
                state.ObserverError = null;
            }

            state = null;
            EnemyId = EnemyId.None;
            try
            {
                FinishSpawnFade();
            }
            finally
            {
                if (healthBar != null)
                {
                    healthBar.Unbind();
                }
                else
                {
                    HideMissingHealthBar();
                }
            }
        }

        /// <summary>현재 대여에 해당하는 생존 적만 피격 모션을 재생합니다.</summary>
        private void OnHit(EnemyState target, int appliedDamage)
        {
            if (ReferenceEquals(state, target) && target.IsAlive && animationGlue != null)
            {
                animationGlue.PlayHurt();
            }
        }

        /// <summary>씬에서 개체가 먼저 파괴되더라도 현재 대여를 정리합니다.</summary>
        private void OnDestroy()
        {
            UnbindState();
        }
    }
}
