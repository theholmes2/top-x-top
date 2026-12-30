using System;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>전투 연출의 공유 기획 값을 보관하며 실행 상태는 저장하지 않습니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/설정/전투 연출")]
    public sealed class CombatPresentationConfig : ScriptableObject
    {
        /// <summary>낙하 시간입니다.</summary>
        [Min(.01f)]
        public float LootFall = .45f;
        /// <summary>자동 흡수 대기 시간입니다.</summary>
        [Min(.01f)]
        public float LootWait = 2.5f;
        /// <summary>흡수 시간입니다.</summary>
        [Min(.01f)]
        public float LootFly = .36f;
        /// <summary>포물선 높이입니다.</summary>
        [Min(.01f)]
        public float LootHeight = 65f;
        /// <summary>드롭 크기입니다.</summary>
        [Min(.01f)]
        public float LootSize = 32f;
        /// <summary>잔상의 표시 수명 초입니다.</summary>
        [SerializeField]
        private float ghostLifetime = 0.20f;
        /// <summary>잔상의 표시 수명 초입니다.</summary>
        public float GhostLifetime => ghostLifetime;

        /// <summary>베기 잔상 생성 간격 초입니다.</summary>
        [SerializeField]
        private float slashInterval = 0.025f;
        /// <summary>베기 잔상 생성 간격 초입니다.</summary>
        public float SlashInterval => slashInterval;

        /// <summary>달리기 잔상 생성 간격 초입니다.</summary>
        [SerializeField]
        private float dashInterval = 0.055f;
        /// <summary>달리기 잔상 생성 간격 초입니다.</summary>
        public float DashInterval => dashInterval;

        /// <summary>베기 잔상의 초기 투명도 배율입니다.</summary>
        [SerializeField]
        private float slashAlpha = 0.55f;
        /// <summary>베기 잔상의 초기 투명도 배율입니다.</summary>
        public float SlashAlpha => slashAlpha;

        /// <summary>달리기 잔상의 초기 투명도 배율입니다.</summary>
        [SerializeField]
        private float dashAlpha = 0.38f;
        /// <summary>달리기 잔상의 초기 투명도 배율입니다.</summary>
        public float DashAlpha => dashAlpha;

        /// <summary>제자리 잔상의 뒤쪽 오프셋 월드 거리입니다.</summary>
        [SerializeField]
        private float stationaryOffset = 0.09f;
        /// <summary>제자리 잔상의 뒤쪽 오프셋 월드 거리입니다.</summary>
        public float StationaryOffset => stationaryOffset;

        /// <summary>빈 전투 줄에 진입하는 첫 적의 페이드 시간(초)입니다.</summary>
        [SerializeField]
        private float emptyLaneFadeSeconds = 0.12f;
        /// <summary>최초 등장과 전멸 보충에 적용할 페이드 시간(초)입니다.</summary>
        public float EmptyLaneFadeSeconds => emptyLaneFadeSeconds;

        /// <summary>기존 적 뒤에 합류하는 적의 페이드 시간(초)입니다.</summary>
        [SerializeField]
        private float spawnFadeSeconds = 0.25f;
        /// <summary>뒤 칸에 등장하는 적의 페이드 시간(초)입니다.</summary>
        public float SpawnFadeSeconds => spawnFadeSeconds;

        /// <summary>사망 연출을 기다리는 최대 게임 밀리초입니다.</summary>
        [SerializeField]
        private int deathTimeoutMs = 2000;
        /// <summary>사망 연출을 기다리는 최대 게임 밀리초입니다.</summary>
        public int DeathTimeoutMs => deathTimeoutMs;

        /// <summary>연출 계산기의 입력 계약과 사망 제한시간을 확인합니다.</summary>
        public void Validate()
        {
            if (!(ghostLifetime > 0f) || float.IsInfinity(ghostLifetime) || !(slashInterval > 0f) || float.IsInfinity(slashInterval) || !(dashInterval > 0f) || float.IsInfinity(dashInterval) || !(slashAlpha >= 0f && slashAlpha <= 1f) || !(dashAlpha >= 0f && dashAlpha <= 1f) || !(emptyLaneFadeSeconds > 0f) || float.IsInfinity(emptyLaneFadeSeconds) || !(spawnFadeSeconds > 0f) || float.IsInfinity(spawnFadeSeconds))
            {
                throw new InvalidOperationException($"연출 설정 '{name}'의 잔상 수명·간격·알파·페이드 시간을 확인해야 합니다.");
            }

            if (deathTimeoutMs < 1 || float.IsNaN(stationaryOffset) || float.IsInfinity(stationaryOffset) || stationaryOffset < 0f)
            {
                throw new InvalidOperationException($"설정 '{name}'의 사망 제한과 잔상 오프셋을 확인해야 합니다.");
            }
        }
    }
}
