using System.Collections.Generic;
using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class SkyEffects : MonoBehaviour
    {
        const float FlashTime = 0.7f;

        [Header("Thunderstorm")]
        [Tooltip("One bolt falls on the card, then one on every troop it strikes.")]
        [SerializeField] ParticleSystem bolts;
        [SerializeField] ParticleSystem sparks;
        [SerializeField, Min(1)] int sparksPerStrike = 26;
        [SerializeField] ScreenShake shake;

        [Header("Dawn Signal")]
        [SerializeField] ParticleSystem dawn;

        [Header("Both")]
        [SerializeField] UiMotion flash;

        [Header("Decoy")]
        [Tooltip("Black smoke that hides the swap.")]
        [SerializeField] ParticleSystem smoke;

        void Start() => flash.Snap(Vector2.zero, 1f, 0f);

        public void Strike(Vector3 point)
        {
            if (!GameSettings.VisualEffects)
                return;

            DropBolt(point);
            Flash();
            shake.Play();
        }

        public void Strike(IReadOnlyList<Card> struck, CardTable table)
        {
            if (!GameSettings.VisualEffects)
                return;

            for (int i = 0; i < struck.Count; i++)
                DropBolt(table.PositionOf(struck[i]));
            Flash();
            shake.Play();
        }

        public void BreakDawn()
        {
            if (!GameSettings.VisualEffects)
                return;

            dawn.Play(true);
            Flash();
        }

        public void Smoke(Vector3 point)
        {
            if (!GameSettings.VisualEffects)
                return;

            smoke.transform.position = point;
            smoke.Play(true);
        }

        void DropBolt(Vector3 point)
        {
            var place = new ParticleSystem.EmitParams { applyShapeToPosition = true, position = point };
            bolts.Emit(place, 1);
            sparks.Emit(place, sparksPerStrike);
        }

        void Flash()
        {
            flash.Snap(Vector2.zero, 1f, 1f);
            flash.To(Vector2.zero, 1f, 0f, FlashTime);
        }
    }
}
