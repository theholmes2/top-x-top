using System;
using System.Collections.Generic;
using UnityEngine;

namespace TopXTop.Simulation
{
    /// <summary>같은 폭의 숲 구간을 적과 같은 프레임 이동량으로 순환시킵니다.</summary>
    public sealed class BackgroundScrollGlue : MonoBehaviour
    {
        /// <summary>왼쪽부터 배치한 동일한 배경 조각입니다.</summary>
        [SerializeField]
        private Transform[] sections;

        /// <summary>조각 한 개의 월드 가로 길이입니다.</summary>
        [SerializeField, Min(0.01f)]
        private float sectionWidth;

        /// <summary>조각의 오른쪽 끝이 이 값을 지나면 오른쪽으로 순환합니다.</summary>
        [SerializeField]
        private float wrapLeftX;

        /// <summary>전체 반복 폭 안으로 제한한 이동 위상입니다.</summary>
        private float phase;

        /// <summary>씬 연결을 확인한 뒤 재사용할 순수 좌표 계산기입니다.</summary>
        private BackgroundLoopBrick calculation;

        /// <summary>필수 조각과 중복 참조를 확인하고 씬 폭으로 계산기를 만듭니다.</summary>
        public void ValidateReferences()
        {
            if (sections == null || sections.Length < 2 || float.IsNaN(wrapLeftX) || float.IsInfinity(wrapLeftX))
            {
                throw new InvalidOperationException($"배경 '{name}'의 조각·왼쪽 경계 참조를 확인해야 합니다.");
            }

            var unique = new HashSet<Transform>();
            foreach (Transform section in sections)
            {
                if (section == null || !unique.Add(section))
                {
                    throw new InvalidOperationException($"배경 '{name}'에 누락되거나 중복된 조각이 있습니다.");
                }
            }

            calculation = new BackgroundLoopBrick(sectionWidth, sections.Length);
        }

        /// <summary>원경과 구조물, 발판을 한 번에 그리는 전투 배경입니다.</summary>
        [SerializeField]
        private MeshRenderer landscape;

        /// <summary>암전 중 숲 조각과 다층 배경 중 하나만 표시합니다.</summary>
        internal void SelectLandscape(Material material)
        {
            if (landscape == null && material != null)
            {
                throw new InvalidOperationException("다층 전투 배경 렌더러가 연결되지 않았습니다.");
            }

            foreach (Transform section in sections)
            {
                section.gameObject.SetActive(material == null);
            }

            if (landscape != null)
            {
                landscape.enabled = material != null;
                landscape.sharedMaterial = material;
            }
        }

        internal void FollowCamera(float offset)
        {
            if (landscape != null && landscape.enabled)
            {
                // 화면을 덮는 면만 카메라와 함께 이동하고, 각 층의 위상은 셰이더에서 계산합니다.
                Transform panel = landscape.transform;
                Vector3 center = panel.position;
                center.x = offset;
                panel.position = center;
                return;
            }

            for (int i = 0; i < sections.Length; i++)
            {
                Vector3 position = sections[i].position;
                position.x = offset + calculation.GetX(calculation.Advance(0, offset), i, wrapLeftX);
                sections[i].position = position;
            }
        }

        /// <summary>중앙 Tick이 공급한 거리만큼 배경을 이동합니다.</summary>
        /// <param name="distance">이번 프레임에 왼쪽으로 이동할 월드 거리입니다.</param>
        public void Advance(float distance)
        {
            if (calculation == null)
            {
                ValidateReferences();
            }

            phase = calculation.Advance(phase, distance);
            if (distance == 0f)
            {
                return;
            }

            for (int i = 0; i < sections.Length; i++)
            {
                Transform section = sections[i];
                if (section == null)
                {
                    continue;
                }

                Vector3 position = section.position;
                position.x = calculation.GetX(phase, i, wrapLeftX);
                section.position = position;
            }
        }
    }
}
