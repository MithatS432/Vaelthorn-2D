using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    [CreateAssetMenu(menuName = "Vaelthorn/Round Trait")]
    public sealed class TraitData : ScriptableObject
    {
        [Header("Rule")]
        [SerializeField] RoundTrait trait;

        [Header("Texts")]
        [SerializeField] string displayName;
        [Tooltip("{0} becomes the number this trait works with, so the text always matches the rules.")]
        [SerializeField, TextArea] string description;

        [Header("Sound")]
        [SerializeField] AudioClip sound;

        public RoundTrait Trait => trait;
        public string DisplayName => displayName;
        public string Description => string.Format(description, trait.Amount());
        public AudioClip Sound => sound;
    }
}
