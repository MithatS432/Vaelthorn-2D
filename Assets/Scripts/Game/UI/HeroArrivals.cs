using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class HeroArrivals : MonoBehaviour
    {
        const int Sides = 2;

        [SerializeField] ScreenShake shake;

        readonly ParticleSystem[] effects = new ParticleSystem[Sides];

        public void Prepare(KingdomData player, KingdomData rival)
        {
            effects[(int)Side.Player] = Instantiate(player.HeroEffect, transform);
            effects[(int)Side.Rival] = Instantiate(rival.HeroEffect, transform);
        }

        public void Play(Side side, Vector3 position)
        {
            if (!GameSettings.VisualEffects)
                return;

            ParticleSystem effect = effects[(int)side];
            effect.transform.position = position;
            effect.Play(true);
            shake.Play();
        }
    }
}
