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
