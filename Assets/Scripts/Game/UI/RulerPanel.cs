using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class RulerPanel : MonoBehaviour
    {
        const float CrossFade = 0.35f;
        static readonly Color PreviewTint = new(0.46f, 0.46f, 0.54f);

        [Header("Portraits")]
        [SerializeField] PortraitGraphic portrait;
        [Tooltip("Second layer for the cross fade between two rulers.")]
        [SerializeField] PortraitGraphic previousPortrait;

        [Header("Texts")]
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text playstyle;

        [Header("Behaviour")]
        [SerializeField] UiMotion changeButton;
        [Tooltip("Where the panel waits off screen, relative to its place.")]
        [SerializeField] Vector2 hiddenOffset;

        UiMotion motion;
        KingdomData shown;
        bool visible;

        void Awake() => motion = GetComponent<UiMotion>();

        public void HideNow()
        {
            motion.Snap(hiddenOffset, 1f, 0f);
            changeButton.Snap(Vector2.zero, 1f, 0f);
        }

        public void Hide()
        {
            visible = false;
            motion.To(hiddenOffset, 1f, 0f, 0.4f, 0f, Ease.InCubic);
            changeButton.To(Vector2.zero, 1f, 0f, 0.2f);
        }

        public void Show(KingdomData kingdom, bool confirmed)
        {
            if (kingdom != shown)
                Swap(kingdom);

            portrait.CrossFadeColor(confirmed ? Color.white : PreviewTint, CrossFade, false, true);
            changeButton.To(Vector2.zero, 1f, confirmed ? 1f : 0f, 0.3f, confirmed ? 0.4f : 0f);

            if (!visible)
                motion.To(Vector2.zero, 1f, 1f, 0.75f);
            visible = true;
        }

        void Swap(KingdomData kingdom)
        {
            shown = kingdom;

            (portrait, previousPortrait) = (previousPortrait, portrait);
            previousPortrait.CrossFadeAlpha(0f, CrossFade, false);
            previousPortrait.transform.SetAsFirstSibling();
            portrait.Sprite = kingdom.Ruler;
            portrait.canvasRenderer.SetColor(new Color(PreviewTint.r, PreviewTint.g, PreviewTint.b, 0f));

            title.text = kingdom.DisplayName;
            title.color = kingdom.Accent;
            playstyle.text = kingdom.Playstyle;
            FadeIn(title);
            FadeIn(playstyle);
        }

        static void FadeIn(Graphic text)
        {
            text.canvasRenderer.SetAlpha(0f);
            text.CrossFadeAlpha(1f, CrossFade, false);
        }
    }
}
