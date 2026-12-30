using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundPortrait : MaskableGraphic
    {
        const int Segments = 64;

        [Header("Edge")]
        [Tooltip("Width of the soft edge, so the circle does not look jagged.")]
        [SerializeField] float softness = 2f;

        Sprite sprite;
        Vector2 center;
        float width;

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        public void Show(KingdomData kingdom)
        {
            sprite = kingdom.Ruler;
            center = kingdom.FaceCenter;
            width = kingdom.FaceWidth;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null)
                return;

            Rect area = GetPixelAdjustedRect();
            Vector4 outer = DataUtility.GetOuterUV(sprite);
            float radius = Mathf.Min(area.width, area.height) * 0.5f;
            var uvCenter = new Vector2(Mathf.Lerp(outer.x, outer.z, center.x), Mathf.Lerp(outer.y, outer.w, center.y));
            var uvRadius = new Vector2(
                (outer.z - outer.x) * width * 0.5f,
                (outer.w - outer.y) * width * 0.5f * sprite.rect.width / sprite.rect.height);

            Color edge = color;
            edge.a = 0f;
            float solid = 1f - softness / radius;

            vh.AddVert(area.center, color, uvCenter);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / Segments;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                vh.AddVert(area.center + direction * (radius * solid), color, uvCenter + direction * uvRadius * solid);
                vh.AddVert(area.center + direction * radius, edge, uvCenter + direction * uvRadius);
            }

            for (int i = 0; i < Segments; i++)
            {
                int inner = 1 + i * 2;
                vh.AddTriangle(0, inner, inner + 2);
                vh.AddTriangle(inner, inner + 1, inner + 3);
                vh.AddTriangle(inner, inner + 3, inner + 2);
            }
        }
    }
}
