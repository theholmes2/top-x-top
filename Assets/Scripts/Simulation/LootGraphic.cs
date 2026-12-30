using UnityEngine;
using UnityEngine.UI;
using TopXTop.Player;
using System.Collections.Generic;

namespace TopXTop.Simulation
{
    /// <summary>하나의 공용 시트로 금화와 검을 일괄 그립니다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LootGraphic : MaskableGraphic
    {
        internal readonly List<(Vector2 center, float size, SwordId? sword)> Icons = new List<(Vector2, float, SwordId? )>();
        internal WeaponCatalogConfig Catalog { get; set; }

        /// <summary>금화와 검이 공유하는 시트를 한 메시에서 사용합니다.</summary>
        public override Texture mainTexture => Catalog ? Catalog.Coin.texture : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!Catalog)
            {
                return;
            }

            foreach (var icon in Icons)
            {
                var sprite = icon.sword.HasValue ? Catalog.Icon(icon.sword.Value) : Catalog.Coin;
                Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                var c = icon.center;
                float half = icon.size * .5f;
                int n = vh.currentVertCount;
                vh.AddVert(c + new Vector2(-half, -half), color, new Vector2(uv.x, uv.y));
                vh.AddVert(c + new Vector2(-half, half), color, new Vector2(uv.x, uv.w));
                vh.AddVert(c + new Vector2(half, half), color, new Vector2(uv.z, uv.w));
                vh.AddVert(c + new Vector2(half, -half), color, new Vector2(uv.z, uv.y));
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
