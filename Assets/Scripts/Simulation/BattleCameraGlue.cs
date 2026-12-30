using System;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>헌터의 실제 월드 이동과 독립 카메라 전진, 귀환 위치 복원을 담당합니다.</summary>
    public sealed class BattleCameraGlue : MonoBehaviour
    {
        /// <summary>전투를 표시하는 직교 카메라입니다.</summary>
        public Camera WorldCamera;
        /// <summary>평상시 걷기 속도에 대한 카메라 전진 속도 비율입니다.</summary>
        [Range(.01f,.99f)] public float DriftRatio = .14f;
        /// <summary>일반 전투와 피버에서 헌터가 전진할 수 있는 화면 가로 비율입니다. 0.5는 중앙입니다.</summary>
        [Range(.5f, .7f)] public float ForwardLimit = .58f;
        /// <summary>화면 왼쪽을 0으로 보는 귀환 경계입니다.</summary>
        [Range(0f,.45f)] public float DarkBoundary = .06f;
        private Transform hunter;
        private Vector3 origin;
        private Vector3 cameraOrigin;
        internal float Reach { get; private set; }
        internal float HunterX => hunter.position.x;
        internal float Offset => WorldCamera.transform.position.x - cameraOrigin.x;

        /// <summary>현재 화면 폭에서 헌터가 전진 상한을 넘지 않도록 하는 카메라 중심의 최소 월드 X입니다.</summary>
        internal float MinimumCameraX
        {
            get
            {
                float width = 2f * WorldCamera.orthographicSize * WorldCamera.aspect;
                return HunterX - (ForwardLimit - .5f) * width;
            }
        }

        internal void Initialize(Transform player, float frontX)
        {
            if (!WorldCamera || !WorldCamera.orthographic || !player || frontX <= player.position.x ||
                !(ForwardLimit >= .5f && ForwardLimit <= .7f) ||
                !(DriftRatio > 0 && DriftRatio < 1) || !(DarkBoundary >= 0 && DarkBoundary < .5f))
            {
                throw new InvalidOperationException("횡스크롤 카메라·헌터·전투 거리 설정을 확인하세요.");
            }
            hunter = player;
            origin = hunter.position;
            cameraOrigin = WorldCamera.transform.position;
            Reach = frontX - origin.x;
        }

        internal float Walk(float distance)
        {
            hunter.position += Vector3.right * distance;
            return distance;
        }

        internal bool Advance(float seconds, float speed, BackgroundScrollGlue background)
        {
            Transform camera = WorldCamera.transform;
            Vector3 position = camera.position;
            position.x = Mathf.Max(position.x + speed * DriftRatio * seconds, MinimumCameraX);
            camera.position = position;
            background.FollowCamera(Offset);
            return WorldCamera.WorldToViewportPoint(hunter.position).x < DarkBoundary;
        }

        internal void ResetRun(BackgroundScrollGlue background)
        {
            hunter.position = origin;
            WorldCamera.transform.position = cameraOrigin;
            background.FollowCamera(0);
        }
    }
}
