using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    [CreateAssetMenu(menuName = "Vaelthorn/King Ability")]
    public sealed class KingAbilityData : ScriptableObject
    {
        [Header("Rule")]
        [SerializeField] KingAbility ability;

        [Header("Texts")]
        [SerializeField] string displayName;
        [Tooltip("{0} becomes the number this ability works with, so the text always matches the rules.")]
        [SerializeField, TextArea] string description;
        [Tooltip("Shown while the player looks for a target.")]
        [SerializeField] string prompt;

        [Header("Look And Sound")]
        [SerializeField] Sprite art;
        [SerializeField] AudioClip sound;

        public KingAbility Ability => ability;
        public string DisplayName => displayName;
        public string Description => string.Format(description, ability.Amount());
        public string Prompt => prompt;
        public Sprite Art => art;
        public AudioClip Sound => sound;
    }
}
