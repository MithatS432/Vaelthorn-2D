using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpotlightGraphic : MaskableGraphic
    {
        const int Lines = 6;
        const float MoveTime = 0.4f;

        [Header("Hole")]
        [Tooltip("Width of the soft edge around the lit area.")]
        [SerializeField] float softness = 14f;
        [Tooltip("Frame that follows the lit area.")]
        [SerializeField] RectTransform rim;

        readonly float[] columns = new float[Lines];
        readonly float[] lines = new float[Lines];
        Vector4 from;
        Vector4 to;
        Vector4 hole;
        float time = MoveTime;

        public void Focus(RectTransform target)
        {
            Rect rect = target.rect;
            Vector2 min = rectTransform.InverseTransformPoint(target.TransformPoint(rect.min));
            Vector2 max = rectTransform.InverseTransformPoint(target.TransformPoint(rect.max));
            from = hole;
            to = new Vector4(min.x, min.y, max.x, max.y);
            time = 0f;
        }

        void Update()
        {
            if (time >= MoveTime)
                return;

            time = Mathf.Min(time + Time.deltaTime, MoveTime);
            hole = Vector4.Lerp(from, to, Ease.InOut(time / MoveTime));
            rim.anchoredPosition = new Vector2(hole.x + hole.z, hole.y + hole.w) * 0.5f;
            rim.sizeDelta = new Vector2(hole.z - hole.x, hole.w - hole.y);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = GetPixelAdjustedRect();
            FillLines(columns, area.xMin, hole.x, hole.z, area.xMax);
            FillLines(lines, area.yMin, hole.y, hole.w, area.yMax);

            for (int y = 0; y < Lines; y++)
            for (int x = 0; x < Lines; x++)
            {
                Color shade = color;
                if (IsInside(x) && IsInside(y))
                    shade.a = 0f;
                vh.AddVert(new Vector3(columns[x], lines[y]), shade, Vector2.zero);
            }

            for (int y = 0; y < Lines - 1; y++)
            for (int x = 0; x < Lines - 1; x++)
            {
                int i = y * Lines + x;
                vh.AddTriangle(i, i + Lines, i + Lines + 1);
                vh.AddTriangle(i, i + Lines + 1, i + 1);
            }
        }

        static bool IsInside(int line) => line == 2 || line == 3;

        void FillLines(float[] target, float start, float holeStart, float holeEnd, float end)
        {
            target[0] = start;
            target[1] = Mathf.Max(start, holeStart);
            target[2] = Mathf.Max(start, holeStart + softness);
            target[3] = Mathf.Min(end, holeEnd - softness);
            target[4] = Mathf.Min(end, holeEnd);
            target[5] = end;
        }
    }
}
