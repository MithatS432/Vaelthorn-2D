using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class BoardSide : MonoBehaviour
    {
        const float RowStagger = 0.09f;

        static readonly Vector2 PanelEntry = new(-440f, 0f);
        static readonly Vector2 PilesEntry = new(300f, 0f);
        static readonly Vector2 RowEntry = new(120f, 0f);

        [Header("Ruler")]
        [SerializeField] RoundPortrait portrait;
        [SerializeField] Image emblem;
        [SerializeField] TMP_Text kingdomName;
        [Tooltip("Who this side is, such as You or Hard rival.")]
        [SerializeField] TMP_Text role;
        [Tooltip("Lit while this side has the turn.")]
        [SerializeField] UiMotion turnGlow;
        [SerializeField] UiMotion passedMark;

        [Header("Score")]
        [SerializeField] ScoreCounter total;

        [Header("Lives")]
        [SerializeField] Image[] lives;
        [SerializeField] Sprite lifeSprite;
        [SerializeField] Sprite lostLifeSprite;
        [SerializeField] GemShatter gemShatter;

        [Header("King's Power")]
        [SerializeField] UiMotion abilityMotion;
        [SerializeField] CardView abilityCard;
        [SerializeField] TMP_Text abilityName;
        [SerializeField] TMP_Text abilityState;

        [Header("Cards")]
        [SerializeField] TMP_Text handCount;
        [Tooltip("Cards in the hand line up here. The rival's cards stay hidden.")]
        [SerializeField] RectTransform handSpot;
        [SerializeField] UiMotion piles;
        [SerializeField] TMP_Text deckCount;
        [SerializeField] RectTransform deckSpot;
        [SerializeField] TMP_Text discardCount;
        [SerializeField] RectTransform discardSpot;

        [Header("Rows")]
        [Tooltip("In the order of the rows: melee, ranged, siege.")]
        [SerializeField] BoardRow[] rows;

        UiMotion motion;
        int livesLeft;

        public event Action<BoardSide> AbilityClicked;

        public RectTransform HandSpot => handSpot;
        public RectTransform DeckSpot => deckSpot;
        public RectTransform DiscardSpot => discardSpot;
        public CardView AbilityCard => abilityCard;
        public KingAbilityData Ability { get; private set; }
        public Vector3 Center => rows[(int)Row.Ranged].transform.position;

        void Awake() => motion = GetComponent<UiMotion>();

        void Start() => abilityCard.Clicked += _ => AbilityClicked?.Invoke(this);

        public BoardRow RowOf(Row row) => rows[(int)row];

        public void Show(KingdomData kingdom, string roleText)
        {
            portrait.Show(kingdom);
            emblem.sprite = kingdom.Emblem;
            kingdomName.text = kingdom.ShortName;
            kingdomName.color = kingdom.Accent;
            role.text = roleText;

            foreach (BoardRow row in rows)
                row.Show(kingdom);
        }

        public void ShowAbility(KingAbilityData ability)
        {
            Ability = ability;
            abilityCard.Show(ability);
            abilityName.text = ability.DisplayName;
            abilityMotion.To(Vector2.zero, 1f, 1f, 0.5f);
        }

        public void HideAbility() => abilityMotion.To(PanelEntry, 1f, 0f, 0.3f);

        public void Refresh(MatchSide state)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Score.CountTo(state.RowScore((Row)i));
                rows[i].SetWeather(state.WeatherOver((Row)i) != Weather.None);
            }
            total.CountTo(state.Total);

            handCount.SetText("{0}", state.Hand.Count);
            deckCount.SetText("Deck {0}", state.Deck.Count);
            discardCount.SetText("Discard {0}", state.Discard.Count);
            abilityState.text = state.AbilityUsed ? "Power used" : "Power ready";
            abilityCard.SetDimmed(state.AbilityUsed);
            if (passedMark.Visible != state.Passed)
                passedMark.To(Vector2.zero, 1f, state.Passed ? 1f : 0f, 0.3f);
        }

        public IEnumerator LoseLife()
        {
            livesLeft--;
            lives[livesLeft].sprite = lostLifeSprite;
            yield return gemShatter.Play(lives[livesLeft].rectTransform);
        }

        public void ClearScores()
        {
            foreach (BoardRow row in rows)
                row.Score.Snap(0);
            total.Snap(0);
        }

        public void ResetScores()
        {
            ClearScores();
            livesLeft = lives.Length;
            foreach (Image life in lives)
                life.sprite = lifeSprite;

            handCount.SetText("{0}", 0);
            deckCount.SetText("Deck {0}", DeckBuilder.DeckSize);
            discardCount.SetText("Discard {0}", 0);
            passedMark.Snap(Vector2.zero, 1f, 0f);
        }

        public void SetTurn(bool active)
        {
            if (turnGlow.Visible != active)
                turnGlow.To(Vector2.zero, 1f, active ? 1f : 0f, 0.3f);
        }

        public void Enter(float delay)
        {
            ResetScores();
            turnGlow.Snap(Vector2.zero, 1f, 0f);
            abilityMotion.Snap(PanelEntry, 1f, 0f);
            Slide(motion, PanelEntry, 0.7f, delay);
            Slide(piles, PilesEntry, 0.7f, delay);
            for (int i = 0; i < rows.Length; i++)
                Slide(rows[i].Motion, RowEntry, 0.6f, delay + RowStagger * (i + 1));
        }

        static void Slide(UiMotion part, Vector2 from, float duration, float delay)
        {
            part.Snap(from, 1f, 0f);
            part.To(Vector2.zero, 1f, 1f, duration, delay);
        }
    }
}
