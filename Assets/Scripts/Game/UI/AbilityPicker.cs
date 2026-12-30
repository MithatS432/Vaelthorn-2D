using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Vaelthorn.Game.UI
{
    public sealed class AbilityPicker : MonoBehaviour
    {
        const string ChooseTitle = "Choose your king's power";
        const string RivalTitle = "Your rival has chosen too";
        const float OptionStagger = 0.12f;

        static readonly Vector2 BelowScreen = new(0f, -60f);
        static readonly WaitForSeconds RevealDelay = new(0.9f);
        static readonly WaitForSeconds ReadingTime = new(2.4f);
        static readonly WaitForSeconds FadeTime = new(0.35f);

        [Serializable]
        struct Option
        {
            public UiMotion motion;
            public CardView card;
            public TMP_Text title;
            public TMP_Text description;
        }

        [Serializable]
        struct TraitText
        {
            public TMP_Text title;
            public TMP_Text description;
        }

        [Header("Layout")]
        [SerializeField] UiMotion screen;
        [SerializeField] TMP_Text title;
        [SerializeField] Option[] options;
        [SerializeField] Option rival;
        [Tooltip("How far each chosen card stands from the middle.")]
        [SerializeField] float pairDistance = 230f;

        [Header("Captions")]
        [SerializeField] UiMotion captions;

        [Header("Round Traits")]
        [SerializeField] TraitText victory;
        [SerializeField] TraitText defeat;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip hoverSound;
        [SerializeField] AudioClip chooseSound;
        [SerializeField] AudioClip revealSound;

        public int Chosen { get; private set; } = -1;

        void Start()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                options[i].card.Clicked += _ => Choose(index);
                options[i].card.HoverChanged += (card, hovered) => Highlight(card, hovered);
            }
            screen.Snap(Vector2.zero, 1f, 0f);
        }

        public IEnumerator Run(KingdomData kingdom, KingAbilityData rivalChoice)
        {
            Fill(victory, "Win a round", kingdom.Victory);
            Fill(defeat, "Lose a round", kingdom.Defeat);
            Open(kingdom.Abilities);
            while (Chosen < 0)
                yield return null;

            PairUp();
            yield return RevealDelay;

            Fill(rival, rivalChoice);
            rival.card.SetFaceUp(true);
            title.text = RivalTitle;
            sound.PlayOneShot(revealSound);
            yield return ReadingTime;

            screen.To(Vector2.zero, 1f, 0f, 0.35f);
            yield return FadeTime;
        }

        void Open(IReadOnlyList<KingAbilityData> abilities)
        {
            Chosen = -1;
            title.text = ChooseTitle;
            screen.To(Vector2.zero, 1f, 1f, 0.4f);
            captions.Snap(Vector2.zero, 1f, 0f);
            rival.motion.Snap(Vector2.zero, 1f, 0f);

            for (int i = 0; i < options.Length; i++)
            {
                Fill(options[i], abilities[i]);
                options[i].motion.Snap(BelowScreen, 0.95f, 0f);
                options[i].motion.To(Vector2.zero, 1f, 1f, 0.5f, 0.2f + i * OptionStagger, Ease.OutBack);
            }
        }

        void Highlight(CardView card, bool hovered)
        {
            if (Chosen >= 0)
                return;

            card.SetGlow(hovered);
            card.SetLifted(hovered);
            if (hovered)
                sound.PlayOneShot(hoverSound);
        }

        void Choose(int index)
        {
            if (Chosen < 0 && screen.Visible)
            {
                Chosen = index;
                sound.PlayOneShot(chooseSound);
            }
        }

        void PairUp()
        {
            for (int i = 0; i < options.Length; i++)
            {
                options[i].card.SetGlow(false);
                options[i].card.SetLifted(false);
                if (i != Chosen)
                    options[i].motion.To(BelowScreen, 0.95f, 0f, 0.3f);
            }

            float home = ((RectTransform)options[Chosen].motion.transform).anchoredPosition.x;
            options[Chosen].motion.To(new Vector2(-pairDistance - home, 0f), 1f, 1f, 0.55f, 0.1f, Ease.InOut);

            rival.card.SetFaceUp(false);
            rival.title.text = string.Empty;
            rival.description.text = string.Empty;
            rival.motion.Snap(new Vector2(pairDistance + 200f, 0f), 1f, 0f);
            rival.motion.To(new Vector2(pairDistance, 0f), 1f, 1f, 0.55f, 0.1f, Ease.InOut);
            captions.To(Vector2.zero, 1f, 1f, 0.4f, 0.45f);
        }

        static void Fill(Option option, KingAbilityData ability)
        {
            option.card.Show(ability);
            option.title.text = ability.DisplayName;
            option.description.text = ability.Description;
        }

        static void Fill(TraitText text, string moment, TraitData trait)
        {
            text.title.text = $"{moment}: {trait.DisplayName}";
            text.description.text = trait.Description;
        }
    }
}
