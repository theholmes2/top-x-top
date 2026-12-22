using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Simulation
{
    /// <summary>전투 화면 왼쪽에서 투명해지는 어둠을 한 개의 UI 사각형으로 표시합니다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DarkEdgeGraphic : MaskableGraphic
    {
        /// <summary>화면 왼쪽부터 그라데이션이 차지하는 가로 비율입니다. 0이면 숨기고 1이면 전체 너비를 사용합니다.</summary>
        [SerializeField, Range(0f, 1f)]
        [Tooltip("화면 너비에 대한 비율입니다. 0.18은 18%이며 귀환 판정 위치에는 영향을 주지 않습니다.")]
        private float gradientWidth = 0.18f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (gradientWidth <= 0f)
            {
                return;
            }

            Rect area = rectTransform.rect;
            area.width *= Mathf.Clamp01(gradientWidth);
            var clear = new Color(color.r, color.g, color.b, 0);
            mesh.AddVert(new Vector3(area.xMin, area.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMin, area.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMax, area.yMax), clear, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMax, area.yMin), clear, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
