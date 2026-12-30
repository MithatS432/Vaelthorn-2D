using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PortraitGraphic : MaskableGraphic
    {
        const int Cells = 24;

        [Header("Art")]
        [SerializeField] Sprite sprite;
        [Tooltip("Mirrors the art and the fade, for a ruler who faces the other way.")]
        [SerializeField] bool mirrored;

        [Header("Fade")]
        [Tooltip("Where the inner side starts to fade. One keeps it solid.")]
        [SerializeField, Range(0f, 1f)] float sideFadeStart = 0.5f;
        [Tooltip("How much of the height fades out at the bottom, behind the texts.")]
        [SerializeField, Range(0f, 1f)] float bottomFade = 0.45f;
        [Tooltip("Softens the top and the outer side, so the art does not cut the frame of the wall.")]
        [SerializeField, Range(0f, 0.5f)] float outerFade = 0.1f;

        public Sprite Sprite
        {
            get => sprite;
            set
            {
                if (sprite == value)
                    return;
                sprite = value;
                SetAllDirty();
            }
        }

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null)
                return;

            Rect area = GetPixelAdjustedRect();
            Vector4 outer = DataUtility.GetOuterUV(sprite);
            float areaAspect = area.width / area.height;
            float spriteAspect = sprite.rect.width / sprite.rect.height;
            float shownWidth = Mathf.Min(1f, areaAspect / spriteAspect);
            float shownHeight = Mathf.Min(1f, spriteAspect / areaAspect);

            for (int y = 0; y <= Cells; y++)
            {
                float v = y / (float)Cells;
                float rowAlpha = Rise(v, bottomFade) * Rise(1f - v, outerFade);

                for (int x = 0; x <= Cells; x++)
                {
                    float u = x / (float)Cells;
                    float columnAlpha = Rise(u, outerFade) * Rise(1f - u, 1f - sideFadeStart);
                    float across = mirrored ? 1f - u : u;

                    var position = new Vector3(area.x + area.width * across, area.y + area.height * v);
                    var uv = new Vector2(
                        Mathf.Lerp(outer.x, outer.z, 0.5f + (u - 0.5f) * shownWidth),
                        Mathf.Lerp(outer.y, outer.w, 1f - (1f - v) * shownHeight));

                    Color vertexColor = color;
                    vertexColor.a *= columnAlpha * rowAlpha;
                    vh.AddVert(position, vertexColor, uv);
                }
            }

            const int stride = Cells + 1;
            for (int y = 0; y < Cells; y++)
            for (int x = 0; x < Cells; x++)
            {
                int i = y * stride + x;
                vh.AddTriangle(i, i + stride, i + stride + 1);
                vh.AddTriangle(i, i + stride + 1, i + 1);
            }
        }

        static float Rise(float distance, float length) =>
            length > 0f ? Mathf.SmoothStep(0f, 1f, distance / length) : 1f;
    }
}
