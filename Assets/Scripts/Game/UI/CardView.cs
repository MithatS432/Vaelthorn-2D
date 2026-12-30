using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        const float LiftTime = 0.16f;
        const float LiftScale = 1.05f;
        const float PulseScale = 1.5f;
        const float PulseTime = 0.5f;

        static readonly Color NormalPower = new(1f, 0.93f, 0.78f);
        static readonly Color RaisedPower = new(0.55f, 1f, 0.5f);
        static readonly Color LoweredPower = new(1f, 0.45f, 0.36f);
        static readonly Color DimmedTint = new(0.36f, 0.36f, 0.42f);
        static readonly Color LonelyTint = new(0.72f, 0.72f, 0.78f);

        [Header("Parts")]
        [Tooltip("Rises and grows. Separate from the root, so the clickable area stays still.")]
        [SerializeField] UiMotion visual;
        [SerializeField] Image art;
        [SerializeField] Image frame;
        [SerializeField] UiMotion glow;
        [SerializeField] GameObject back;

        [Header("Power")]
        [SerializeField] Image powerPlate;
        [SerializeField] TMP_Text power;
        [SerializeField] UiMotion powerMotion;

        [Header("Marks")]
        [SerializeField] Image rowMark;
        [Tooltip("In the order of the rows: melee, ranged, siege.")]
        [SerializeField] Sprite[] rowSprites;
        [SerializeField] Image kindMark;
        [SerializeField] UiMotion kindMarkMotion;
        [SerializeField] Sprite heroMark;
        [SerializeField] Sprite spyMark;
        [Tooltip("Soldiers with a partner. Lights up once both stand in the same row.")]
        [SerializeField] Sprite pairMark;
        [Tooltip("Soldiers who call another card from the deck when they are played.")]
        [SerializeField] Sprite supportMark;
        [Tooltip("Shows what a hero does for this card.")]
        [SerializeField] Image careMark;
        [SerializeField] Sprite guardMark;
        [SerializeField] Sprite rootMark;

        [Header("Hero Look")]
        [SerializeField] Sprite soldierFrame;
        [SerializeField] Sprite heroFrame;
        [SerializeField] Sprite soldierPlate;
        [SerializeField] Sprite heroPlate;

        [Header("Feel")]
        [SerializeField] float liftHeight = 16f;

        bool glowing;
        bool lifted;
        bool paired;
        int shownPower;

        public event Action<CardView> Clicked;
        public event Action<CardView> RightClicked;
        public event Action<CardView, bool> HoverChanged;

        public UiMotion Motion { get; private set; }

        void Awake() => Motion = GetComponent<UiMotion>();

        public void Show(Card card, CardFace face)
        {
            bool royal = card.IsHero || card.IsWeather;
            art.sprite = face.Art;
            frame.sprite = royal ? heroFrame : soldierFrame;
            frame.color = card.IsWeather ? face.Weather.Tint : Color.white;
            powerPlate.sprite = card.IsHero ? heroPlate : soldierPlate;
            rowMark.sprite = rowSprites[(int)card.Row];
            kindMark.sprite = card.Kind switch
            {
                CardKind.Hero => heroMark,
                CardKind.Spy => spyMark,
                _ => card.CallsSupport ? supportMark : pairMark
            };
            ShowDetails(card.IsUnit, card.IsUnit || card.Weather.CoveredRow() != null,
                card.Kind is CardKind.Hero or CardKind.Spy || card.Pair != 0 || card.CallsSupport);

            shownPower = card.Power;
            power.SetText("{0}", card.Power);
            power.color = PowerColor(card.Power, card.BasePower);
            paired = card.Paired;
            kindMark.color = MarkColor(card);
            ShowCare(card);
        }

        public void Show(KingAbilityData ability)
        {
            art.sprite = ability.Art;
            frame.sprite = heroFrame;
            frame.color = Color.white;
            ShowDetails(false, false, false);
            careMark.transform.parent.gameObject.SetActive(false);
        }

        public void Refresh(Card card)
        {
            ShowCare(card);
            if (card.Paired != paired)
            {
                paired = card.Paired;
                kindMark.color = MarkColor(card);
                if (paired)
                    Pulse(kindMarkMotion);
            }

            if (card.Power == shownPower)
                return;

            shownPower = card.Power;
            power.SetText("{0}", card.Power);
            power.color = PowerColor(card.Power, card.BasePower);
            Pulse(powerMotion);
        }

        public void SetFaceUp(bool faceUp)
        {
            if (back.activeSelf == faceUp)
                back.SetActive(!faceUp);
        }

        public void SetGlow(bool shown)
        {
            if (glowing == shown)
                return;

            glowing = shown;
            glow.To(Vector2.zero, 1f, shown ? 1f : 0f, LiftTime);
        }

        public void SetLifted(bool shown)
        {
            if (lifted == shown)
                return;

            lifted = shown;
            visual.To(shown ? new Vector2(0f, liftHeight) : Vector2.zero, shown ? LiftScale : 1f, 1f, LiftTime);
        }

        public void PulseMark() => Pulse(kindMarkMotion);

        public void SetDimmed(bool dimmed) => art.color = dimmed ? DimmedTint : Color.white;

        public void OnPointerEnter(PointerEventData eventData) => HoverChanged?.Invoke(this, true);

        public void OnPointerExit(PointerEventData eventData) => HoverChanged?.Invoke(this, false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Clicked?.Invoke(this);
            else if (eventData.button == PointerEventData.InputButton.Right)
                RightClicked?.Invoke(this);
        }

        void ShowCare(Card card)
        {
            careMark.transform.parent.gameObject.SetActive(card.Guarded || card.Rooted);
            careMark.sprite = card.Guarded ? guardMark : rootMark;
        }

        static void Pulse(UiMotion part)
        {
            part.Snap(Vector2.zero, PulseScale, 1f);
            part.To(Vector2.zero, 1f, 1f, PulseTime);
        }

        static Color MarkColor(Card card) => card.Pair != 0 && !card.Paired ? LonelyTint : Color.white;

        static Color PowerColor(int value, int basePower) =>
            value > basePower ? RaisedPower : value < basePower ? LoweredPower : NormalPower;

        void ShowDetails(bool hasPower, bool hasRow, bool hasKindMark)
        {
            powerPlate.gameObject.SetActive(hasPower);
            rowMark.transform.parent.gameObject.SetActive(hasRow);
            kindMark.transform.parent.gameObject.SetActive(hasKindMark);
        }
    }
}
