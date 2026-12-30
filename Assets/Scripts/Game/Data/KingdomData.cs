using System.Collections.Generic;
using UnityEngine;

namespace Vaelthorn.Game
{
    [CreateAssetMenu(menuName = "Vaelthorn/Kingdom")]
    public sealed class KingdomData : ScriptableObject
    {
        [Header("Texts")]
        [Tooltip("Shown on the banner.")]
        [SerializeField] string shortName;
        [SerializeField] string displayName;
        [Tooltip("One sentence about how the kingdom plays.")]
        [SerializeField, TextArea] string playstyle;

        [Header("Colors")]
        [Tooltip("Banner cloth.")]
        [SerializeField] Color primary = Color.white;
        [Tooltip("Metal trim. Has to be readable on top of the primary color.")]
        [SerializeField] Color accent = Color.white;

        [Header("Art")]
        [SerializeField] Sprite banner;
        [SerializeField] Sprite ruler;
        [SerializeField] Sprite emblem;

        [Header("Round Portrait")]
        [Tooltip("Middle of the ruler's face, from the bottom left corner of the art. One is the full size.")]
        [SerializeField] Vector2 faceCenter = new(0.5f, 0.75f);
        [Tooltip("Width of the round cut, compared to the width of the art.")]
        [SerializeField, Range(0.1f, 1f)] float faceWidth = 0.45f;

        [Header("Cards")]
        [Tooltip("Everything a deck can draw from. The ruler is the king and has no card.")]
        [SerializeField] CardData[] cards;

        [Header("King's Powers")]
        [Tooltip("The player picks one before the battle and the rival gets a random one.")]
        [SerializeField] KingAbilityData[] abilities;

        [Header("Round Traits")]
        [Tooltip("Takes effect after this kingdom wins a round.")]
        [SerializeField] TraitData victory;
        [Tooltip("Takes effect after this kingdom loses a round.")]
        [SerializeField] TraitData defeat;

        [Header("Hero Arrival")]
        [Tooltip("Plays where a hero of this kingdom lands.")]
        [SerializeField] ParticleSystem heroEffect;
        [SerializeField] AudioClip heroSound;

        public string ShortName => shortName;
        public string DisplayName => displayName;
        public string Playstyle => playstyle;
        public Color Primary => primary;
        public Color Accent => accent;
        public Sprite Banner => banner;
        public Sprite Ruler => ruler;
        public Sprite Emblem => emblem;
        public Vector2 FaceCenter => faceCenter;
        public float FaceWidth => faceWidth;
        public IReadOnlyList<CardData> Cards => cards;
        public IReadOnlyList<KingAbilityData> Abilities => abilities;
        public TraitData Victory => victory;
        public TraitData Defeat => defeat;
        public ParticleSystem HeroEffect => heroEffect;
        public AudioClip HeroSound => heroSound;

        public string PartnerOf(CardData soldier)
        {
            if (soldier.Pair == 0)
                return null;

            foreach (CardData other in cards)
                if (other != soldier && other.Pair == soldier.Pair)
                    return other.Name;
            return null;
        }
    }
}
