using System;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>전투 흐름의 공유 기획 값을 보관하며 실행 상태는 저장하지 않습니다.</summary>
    [CreateAssetMenu(menuName = "TopXTop/설정/전투 흐름")]
    public sealed class CombatFlowConfig : ScriptableObject
    {
        /// <summary>일반 이동의 초당 월드 거리입니다.</summary>
        [SerializeField]
        private float moveSpeed = 0.9f;

        /// <summary>일반 이동의 초당 월드 거리입니다.</summary>
        public float MoveSpeed => moveSpeed;

        /// <summary>대시 이동의 초당 월드 거리입니다.</summary>
        [SerializeField]
        private float dashSpeed = 4f;

        /// <summary>대시 이동의 초당 월드 거리입니다.</summary>
        public float DashSpeed => dashSpeed;

        /// <summary>대시를 허용할 최소·최대 월드 거리입니다.</summary>
        [SerializeField]
        private Vector2 dashDistance = new Vector2(0.24f, 0.9f);

        /// <summary>대시를 허용할 최소·최대 월드 거리입니다.</summary>
        public Vector2 DashDistance => dashDistance;

        /// <summary>대시 베기의 최소·최대 표시 초입니다.</summary>
        [SerializeField]
        private Vector2 slashSeconds = new Vector2(0.055f, 0.12f);

        /// <summary>대시 베기의 최소·최대 표시 초입니다.</summary>
        public Vector2 SlashSeconds => slashSeconds;

        /// <summary>첫 모션의 접촉 밀리초입니다.</summary>
        [SerializeField]
        private int firstContactMs = 200;

        /// <summary>첫 모션의 접촉 밀리초입니다.</summary>
        public int FirstContactMs => firstContactMs;

        /// <summary>두 번째 모션의 접촉 밀리초입니다.</summary>
        [SerializeField]
        private int secondContactMs = 300;

        /// <summary>두 번째 모션의 접촉 밀리초입니다.</summary>
        public int SecondContactMs => secondContactMs;

        /// <summary>세 번째 모션의 접촉 밀리초입니다.</summary>
        [SerializeField]
        private int thirdContactMs = 200;

        /// <summary>세 번째 모션의 접촉 밀리초입니다.</summary>
        public int ThirdContactMs => thirdContactMs;

        /// <summary>공통 후딜 밀리초입니다.</summary>
        [SerializeField]
        private int attackRecoveryMs = 400;

        /// <summary>공통 후딜 밀리초입니다.</summary>
        public int AttackRecoveryMs => attackRecoveryMs;

        /// <summary>선딜 표시를 시작할 최소 남은 밀리초입니다.</summary>
        [SerializeField]
        private int minimumWindupMs = 20;

        /// <summary>선딜 표시를 시작할 최소 남은 밀리초입니다.</summary>
        public int MinimumWindupMs => minimumWindupMs;

        /// <summary>원래 선딜에서 이 시간 이상 단축될 때 잔상을 표시합니다.</summary>
        [Min(1)] public int CompressionMs = 50;

        /// <summary>모든 난이도가 공유하는 정기 스폰 간격 밀리초입니다.</summary>
        [SerializeField]
        private int spawnIntervalMs = 1000;

        /// <summary>모든 난이도가 공유하는 정기 스폰 간격 밀리초입니다.</summary>
        public int SpawnIntervalMs => spawnIntervalMs;

        /// <summary>일반 적 한 마리 처치 시 100점 게이지에 더하는 점수입니다.</summary>
        [Header("Fever"), Range(1, 100)] public int FeverGain = 16;
        /// <summary>일반 전투에서 초당 줄어드는 점수입니다.</summary>
        [Min(1)] public int FeverDrain = 8;
        /// <summary>기존 생존 적을 포함해 한 명씩 베는 목표 수입니다.</summary>
        [Range(1, 100)] public int FeverTargets = 18;
        /// <summary>피버 진격 시 한 번의 베기로 이동할 월드 거리입니다.</summary>
        [Range(.25f, 1.5f)] public float FeverSpacing = .58f;
        /// <summary>연속 베기 사이의 밀리초입니다.</summary>
        [Range(80, 1000)] public int FeverStrikeMs = 180;
        /// <summary>헌터의 첫 타격부터 적의 첫 공격 적중까지 걸리는 밀리초입니다.</summary>
        [Header("Fatigue"), Min(500)] public int FatigueGraceMs = 2000;
        /// <summary>적의 공격에 한 번 맞을 때 누적되는 피로 점수입니다.</summary>
        [Range(.1f, 100f)] public float FatiguePerHit = 3f;
        /// <summary>피로도 100%일 때의 최대 공격 속도 감소 비율입니다.</summary>
        [Range(0, .5f)] public float FatigueSlow = .15f;


        /// <summary>순수 생성자의 입력 계약으로 설정을 검증합니다.</summary>
        public void Validate()
        {
            if (!(moveSpeed > 0f) || float.IsInfinity(moveSpeed) ||
                !(dashSpeed > moveSpeed) || float.IsInfinity(dashSpeed) ||
                !(dashDistance.x > 0f && dashDistance.y >= dashDistance.x) || float.IsInfinity(dashDistance.y) ||
                !(slashSeconds.x > 0f && slashSeconds.y >= slashSeconds.x) || float.IsInfinity(slashSeconds.y) ||
                firstContactMs <= 0 || secondContactMs <= 0 || thirdContactMs <= 0 ||
                attackRecoveryMs < 0 || minimumWindupMs <= 0)
            {
                throw new InvalidOperationException($"전투 설정 '{name}'의 이동·대시 범위·공격 시간을 확인해야 합니다.");
            }

            if (spawnIntervalMs < 1)
            {
                throw new InvalidOperationException($"설정 '{name}'의 스폰 간격은 1ms 이상이어야 합니다.");
            }
        }

    }
}
