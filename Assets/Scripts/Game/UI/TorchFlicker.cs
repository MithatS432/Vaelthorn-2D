using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(Graphic))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        const float SteadyGlow = 0.5f;

        [Header("Flame")]
        [SerializeField] float speed = 2.4f;
        [Tooltip("The dimmest the glow gets while it flickers.")]
        [SerializeField, Range(0f, 1f)] float minAlpha = 0.45f;

        CanvasRenderer target;
        float seed;

        void Awake()
        {
            target = GetComponent<CanvasRenderer>();
            seed = transform.position.x * 7.3f;
        }

        void Update()
        {
            float glow = GameSettings.VisualEffects ? Flicker(Time.time * speed) : SteadyGlow;
            target.SetAlpha(Mathf.Lerp(minAlpha, 1f, glow));
        }

        float Flicker(float time) =>
            0.7f * Mathf.PerlinNoise(seed, time) + 0.3f * Mathf.PerlinNoise(time * 3.1f, seed);
    }
}
