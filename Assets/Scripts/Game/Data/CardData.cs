using System;
using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    [Serializable]
    public sealed class CardData
    {
        [SerializeField] string name;
        [SerializeField] CardKind kind;
        [SerializeField] Row row;
        [Tooltip("Zero only for the decoy.")]
        [SerializeField, Range(0, 15)] int power = 1;
        [Tooltip("Two soldiers with the same number double each other in the same row. Zero fights alone. No two pairs in the game may share a number.")]
        [SerializeField, Min(0)] int pair;
        [Tooltip("Heroes only. Works once, when the hero is played.")]
        [SerializeField] HeroSkill skill;
        [Tooltip("Heroes only. {0} becomes the number the skill works with, so the text always matches the rules.")]
        [SerializeField, TextArea] string skillText;
        [Tooltip("What the card would say. Shown under it, in quotation marks.")]
        [SerializeField, TextArea] string quote;
        [SerializeField] Sprite art;

        public string Name => name;
        public CardKind Kind => kind;
        public Row Row => row;
        public int Power => power;
        public int Pair => pair;
        public HeroSkill Skill => skill;
        public string SkillText => string.Format(skillText, skill.Amount());
        public string Quote => quote;
        public Sprite Art => art;
    }
}
