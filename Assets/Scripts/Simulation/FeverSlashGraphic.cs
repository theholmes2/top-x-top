using UnityEngine;
using UnityEngine.UI;

namespace TopXTop.Simulation
{
    /// <summary>피버 타격의 휘어진 칼날과 튀는 불꽃을 한 UI 메시로 그립니다.</summary>
    public sealed class FeverSlashGraphic : MaskableGraphic
    {
        private float progress;

        internal void Sample(float fraction)
        {
            progress = Mathf.Clamp01(fraction);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float alpha = 1 - progress;
            float length = rectTransform.rect.width;
            var ember = new Color(1, .32f, .04f, .7f * alpha);
            var core = new Color(1, .96f, .66f, alpha);
            for (int layer = 0; layer < 2; layer++)
            {
                int start = mesh.currentVertCount;
                for (int i = 0; i <= 20; i++)
                {
                    float t = i / 20f;
                    float curve = t * (1 - t) * 4;
                    var center = new Vector2((t - .5f) * length, (curve - .6f) * 18);
                    var width = Vector2.up * (curve * alpha * (layer == 0 ? 14 : 5));
                    Color tint = layer == 0 ? ember : core;
                    mesh.AddVert(center + width, tint, Vector2.zero);
                    mesh.AddVert(center - width, tint, Vector2.zero);
                    if (i > 0)
                    {
                        int p = start + 2 * i;
                        mesh.AddTriangle(p - 2, p, p - 1);
                        mesh.AddTriangle(p, p + 1, p - 1);
                    }
                }
            }

            for (int i = 0; i < 16; i++)
            {
                float angle = i * 2.4f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var side = new Vector2(-dir.y, dir.x) * (2.8f * alpha);
                var tip = dir * (20 + progress * (70 + i % 4 * 18));
                tip.x += (i % 3 - 1) * 46;
                int p = mesh.currentVertCount;
                mesh.AddVert(tip + side, core, Vector2.zero);
                mesh.AddVert(tip - side, core, Vector2.zero);
                mesh.AddVert(tip + dir * (22 * alpha), ember, Vector2.zero);
                mesh.AddTriangle(p, p + 1, p + 2);
            }
        }
    }
}
