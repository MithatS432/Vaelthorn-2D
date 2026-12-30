using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    /// <summary>
    /// Lifts a life stone off its frame, cracks it and breaks it into pieces.
    /// Stone, light and splinters share one mesh and one texture.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GemShatter : MaskableGraphic
    {
        const int Segments = 10;
        const int Rings = 3;
        const int PieceCount = Segments * Rings;
        const int SplinterCount = 34;
        const int CornerCount = 4;

        static readonly float[] RingEdges = { 0f, 0.13f, 0.29f, 0.5f };

        struct Piece
        {
            public Vector2 corner0;
            public Vector2 corner1;
            public Vector2 corner2;
            public Vector2 corner3;
            public Vector2 middle;
            public Vector2 velocity;
            public float spin;
        }

        struct Splinter
        {
            public Vector2 velocity;
            public float size;
            public float life;
        }

        [Header("Look")]
        [SerializeField] Texture stone;
        [Tooltip("Part of the texture that holds the stone.")]
        [SerializeField] Rect stoneArea = new(0f, 0f, 0.5f, 1f);
        [Tooltip("Part of the texture that holds the soft light.")]
        [SerializeField] Rect lightArea = new(0.5f, 0f, 0.5f, 1f);
        [SerializeField, Min(1f)] float size = 300f;
        [SerializeField] Color lightColor = new(1f, 0.72f, 0.5f);
        [SerializeField] Color splinterColor = new(1f, 0.25f, 0.2f);

        [Header("Time")]
        [SerializeField, Min(0.1f)] float riseTime = 0.55f;
        [SerializeField, Min(0.1f)] float crackTime = 0.8f;
        [SerializeField, Min(0.1f)] float burstTime = 1.15f;

        [Header("Force")]
        [SerializeField] float crackWidth = 9f;
        [SerializeField] float tremble = 7f;
        [SerializeField] float burstSpeed = 820f;
        [SerializeField] float gravity = 1500f;
        [SerializeField] ScreenShake shake;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip crackSound;
        [SerializeField] AudioClip breakSound;

        readonly Piece[] pieces = new Piece[PieceCount];
        readonly Splinter[] splinters = new Splinter[SplinterCount];
        Vector2 startPoint;
        float startScale;
        float time;
        bool playing;

        public override Texture mainTexture => stone != null ? stone : base.mainTexture;

        public IEnumerator Play(RectTransform frame)
        {
            startPoint = rectTransform.InverseTransformPoint(frame.position);
            startScale = frame.rect.width * frame.lossyScale.x / (size * rectTransform.lossyScale.x);
            BreakApart();
            playing = true;

            yield return Run(0f, riseTime);
            sound.PlayOneShot(crackSound);
            yield return Run(riseTime, crackTime);
            sound.PlayOneShot(breakSound);
            shake.Play();
            yield return Run(riseTime + crackTime, burstTime);

            playing = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!playing)
                return;

            float cracking = time - riseTime;
            if (cracking < crackTime)
                DrawStone(mesh, Mathf.Clamp01(cracking / crackTime));
            else
                DrawBurst(mesh, cracking - crackTime);
        }

        IEnumerator Run(float from, float duration)
        {
            for (float passed = 0f; passed < duration; passed += Time.deltaTime)
            {
                time = from + passed;
                SetVerticesDirty();
                yield return null;
            }
        }

        void DrawStone(VertexHelper mesh, float crack)
        {
            float rise = Mathf.Clamp01(time / riseTime);
            float scale = Mathf.LerpUnclamped(startScale, 1f, Ease.OutBack(rise)) * (1f + 0.08f * crack);
            Vector2 center = Vector2.Lerp(startPoint, Vector2.zero, Ease.InOut(rise))
                + Random.insideUnitCircle * (tremble * crack * crack);

            AddLight(mesh, center, size * scale * 2.6f, Color.black, 0.6f * rise);
            AddLight(mesh, center, size * scale * Mathf.Lerp(1.5f, 2.3f, crack), lightColor, rise * (0.35f + 0.4f * crack));
            AddLight(mesh, center, size * scale * 1.05f, Color.white, crack);

            for (int i = 0; i < PieceCount; i++)
            {
                float reach = Mathf.Clamp01(crack * 2f - pieces[i].middle.magnitude * 2f);
                Vector2 gap = pieces[i].middle.normalized * (crackWidth * reach);
                AddPiece(mesh, pieces[i], center + gap + pieces[i].middle * (size * scale), size * scale, 0f, 1f);
            }
        }

        void DrawBurst(VertexHelper mesh, float passed)
        {
            float progress = Mathf.Clamp01(passed / burstTime);
            float spread = (1f - Mathf.Exp(-3.2f * passed)) / 3.2f;
            Vector2 fall = new(0f, -0.5f * gravity * passed * passed);

            float flash = Mathf.Clamp01(1f - passed / 0.4f);
            AddLight(mesh, Vector2.zero, size * 2.7f, Color.black, 0.6f * (1f - progress));
            AddLight(mesh, Vector2.zero, size * Mathf.Lerp(5.2f, 1.2f, flash * flash), lightColor, flash);
            AddLight(mesh, Vector2.zero, size * 2.2f * flash, Color.white, flash);

            float alpha = 1f - Ease.InCubic(progress);
            for (int i = 0; i < PieceCount; i++)
            {
                Vector2 position = pieces[i].middle * (size * 1.08f) + pieces[i].velocity * spread + fall;
                AddPiece(mesh, pieces[i], position, size * 1.08f * (1f - 0.35f * progress), pieces[i].spin * passed, alpha);
            }

            if (!GameSettings.VisualEffects)
                return;

            for (int i = 0; i < SplinterCount; i++)
            {
                float left = 1f - passed / splinters[i].life;
                if (left > 0f)
                    AddLight(mesh, splinters[i].velocity * spread + fall * 0.45f, splinters[i].size * left,
                        Color.Lerp(splinterColor, Color.white, left * left), left);
            }
        }

        void BreakApart()
        {
            Vector2 impact = Random.insideUnitCircle * 0.05f;
            float turn = Random.value * Mathf.PI * 2f;
            for (int ring = 0; ring < Rings; ring++)
                for (int segment = 0; segment < Segments; segment++)
                {
                    ref Piece piece = ref pieces[ring * Segments + segment];
                    piece.corner0 = Corner(ring, segment, impact, turn);
                    piece.corner1 = Corner(ring + 1, segment, impact, turn);
                    piece.corner2 = Corner(ring + 1, segment + 1, impact, turn);
                    piece.corner3 = Corner(ring, segment + 1, impact, turn);
                    piece.middle = (piece.corner0 + piece.corner1 + piece.corner2 + piece.corner3) / CornerCount;

                    Vector2 away = (piece.middle - impact).normalized + Random.insideUnitCircle * 0.35f;
                    piece.velocity = away * (burstSpeed * Random.Range(0.55f, 1.35f)) + new Vector2(0f, burstSpeed * 0.35f);
                    piece.spin = Random.Range(-7f, 7f);
                }

            for (int i = 0; i < SplinterCount; i++)
                splinters[i] = new Splinter
                {
                    velocity = Random.insideUnitCircle.normalized * (burstSpeed * Random.Range(0.8f, 2.6f)),
                    size = Random.Range(18f, 52f),
                    life = Random.Range(0.45f, 1f) * burstTime
                };
        }

        /// <summary>Neighbouring pieces ask for the same corner, so the jitter comes from the corner itself.</summary>
        static Vector2 Corner(int ring, int segment, Vector2 impact, float turn)
        {
            segment %= Segments;
            bool inside = ring < Rings;
            float jitter = Mathf.PerlinNoise(segment * 3.7f + turn, ring * 5.3f + turn) - 0.5f;
            float angle = turn + (segment + (inside ? jitter : 0f)) * Mathf.PI * 2f / Segments;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (inside)
                return impact + direction * (RingEdges[ring] * (1f + jitter * 0.6f));

            float edge = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            return direction * (RingEdges[ring] / edge);
        }

        void AddPiece(VertexHelper mesh, in Piece piece, Vector2 position, float scale, float angle, float alpha)
        {
            float cos = Mathf.Cos(angle) * scale;
            float sin = Mathf.Sin(angle) * scale;
            Color32 tint = new Color(1f, 1f, 1f, alpha);
            int first = mesh.currentVertCount;
            AddCorner(mesh, piece.corner0, piece.middle, position, cos, sin, tint);
            AddCorner(mesh, piece.corner1, piece.middle, position, cos, sin, tint);
            AddCorner(mesh, piece.corner2, piece.middle, position, cos, sin, tint);
            AddCorner(mesh, piece.corner3, piece.middle, position, cos, sin, tint);
            AddQuad(mesh, first);
        }

        void AddCorner(VertexHelper mesh, Vector2 corner, Vector2 middle, Vector2 position, float cos, float sin, Color32 tint)
        {
            Vector2 arm = corner - middle;
            var place = new Vector2(position.x + arm.x * cos - arm.y * sin, position.y + arm.x * sin + arm.y * cos);
            mesh.AddVert(place, tint, stoneArea.min + Vector2.Scale(corner + new Vector2(0.5f, 0.5f), stoneArea.size));
        }

        void AddLight(VertexHelper mesh, Vector2 center, float width, Color tint, float alpha)
        {
            tint.a = alpha;
            Color32 shade = tint;
            float half = width * 0.5f;
            int first = mesh.currentVertCount;
            mesh.AddVert(center + new Vector2(-half, -half), shade, lightArea.min);
            mesh.AddVert(center + new Vector2(-half, half), shade, new Vector2(lightArea.xMin, lightArea.yMax));
            mesh.AddVert(center + new Vector2(half, half), shade, lightArea.max);
            mesh.AddVert(center + new Vector2(half, -half), shade, new Vector2(lightArea.xMax, lightArea.yMin));
            AddQuad(mesh, first);
        }

        static void AddQuad(VertexHelper mesh, int first)
        {
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
