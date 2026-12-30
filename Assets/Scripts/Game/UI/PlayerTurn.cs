using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class PlayerTurn : MonoBehaviour, IPointerClickHandler
    {
        const string ChooseHint = "Click a card to choose it";
        const string EmptyHandHint = "Use your king's power or pass";
        const string DecoyHint = "Click the card you want back";
        const string NoTargetHint = "You have no soldier or spy to take back yet";
        const string PassHint = "End this round for yourself?";
        const string PlayAction = "Left click plays it, right click puts it back";
        const string SpyAction = "Left click sends it to your rival, right click puts it back";
        const string PowerAction = "Left click uses it, right click puts it back";
        const string AimAction = "Click a glowing target, right click cancels";
        const float ConfirmDelay = 0.2f;

        [Header("Board")]
        [SerializeField] CardTable table;
        [SerializeField] BoardSide player;
        [SerializeField] BoardSide rival;
        [SerializeField] CardFocus focus;

        [Header("Controls")]
        [SerializeField] Button passButton;
        [SerializeField] PassQuestion passQuestion;
        [SerializeField] TMP_Text hint;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip selectSound;

        Match match;
        Card selected;
        bool powerSelected;
        float confirmableAt;

        public bool Decided { get; private set; } = true;
        public Move Move { get; private set; }

        public bool AskingToPass => passQuestion.IsOpen;

        bool Choosing => !Decided && !passQuestion.IsOpen;

        bool Aiming => powerSelected ? Power.Target() != AbilityTarget.None : selected is { IsDecoy: true };

        bool CanLook => match is { Phase: MatchPhase.Playing } && !passQuestion.IsOpen && !focus.Revealing;

        KingAbility Power => player.Ability.Ability;

        BoardSide PowerSide => Power.AimsAtRival() ? rival : player;

        void Start()
        {
            passButton.onClick.AddListener(OnPassClicked);
            passButton.interactable = false;
            passQuestion.Answered += OnPassAnswered;
            hint.text = string.Empty;
            table.Clicked += OnCardClicked;
            table.HoverChanged += OnCardHoverChanged;
            player.AbilityClicked += OnAbilityClicked;
            rival.AbilityClicked += OnAbilityClicked;
            focus.Clicked += OnBoardClicked;
            focus.Cancelled += OnFocusCancelled;

            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                player.RowOf((Row)r).Clicked += OnRowClicked;
                rival.RowOf((Row)r).Clicked += OnRowClicked;
            }
        }

        public void Watch(Match current) => match = current;

        public void Begin()
        {
            Decided = false;
            passButton.interactable = true;
            StopChoosing();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                OnBoardClicked();
        }

        void Decide(Move move)
        {
            Move = move;
            Decided = true;
            passButton.interactable = false;
            hint.text = string.Empty;
            ClearMarks();
            focus.Close();
        }

        void OnCardClicked(Card card)
        {
            if (!Choosing)
                Look(card);
            else if (card == selected)
                Confirm();
            else if (table.InHand(card) && CanPlay(card))
                Select(card);
            else if (Aiming && !table.InHand(card))
                AimAt(card);
            else if (table.RowUnder(card) != null && table.RowUnder(card).Glowing)
                Confirm();
            else
                Look(card);
        }

        void OnCardHoverChanged(Card card, bool hovered)
        {
            if (Choosing && card != selected && table.InHand(card))
                table.SetLifted(card, hovered);
        }

        void OnAbilityClicked(BoardSide side)
        {
            if (!Choosing || side != player || !match.CanUseAbility(Side.Player))
                Look(side.Ability);
            else if (powerSelected)
                Confirm();
            else
                SelectPower();
        }

        void OnRowClicked(BoardRow row)
        {
            if (Choosing && powerSelected && Aiming)
                AimAt(row);
            else
                OnBoardClicked();
        }

        void OnBoardClicked()
        {
            if (Choosing && (powerSelected || selected != null))
                Confirm();
            else if (CanLook && focus.IsOpen)
                focus.Cancel();
        }

        void OnFocusCancelled()
        {
            if (Choosing)
                StopChoosing();
        }

        void OnPassClicked()
        {
            if (!Choosing)
                return;

            sound.PlayOneShot(selectSound);
            ClearMarks();
            focus.Close();
            passButton.interactable = false;
            hint.text = PassHint;
            passQuestion.Open();
        }

        void OnPassAnswered(bool pass)
        {
            if (Decided)
                return;

            if (pass)
            {
                Decide(Move.Pass);
                return;
            }

            passButton.interactable = true;
            sound.PlayOneShot(selectSound);
            StopChoosing();
        }

        void Look(Card card)
        {
            if (!CanLook)
                return;

            if (Choosing)
            {
                StopChoosing();
                if (table.InHand(card))
                    hint.text = NoTargetHint;
            }
            focus.Open(card, table.Face(card));
        }

        void Look(KingAbilityData power)
        {
            if (!CanLook)
                return;

            if (Choosing)
                StopChoosing();
            focus.Open(power);
        }

        void Select(Card card)
        {
            StartChoice();
            selected = card;
            if (card.IsDecoy)
            {
                hint.text = DecoyHint;
                table.MarkDecoyTargets(Side.Player);
            }
            else if (card.IsUnit)
            {
                (card.Kind == CardKind.Spy ? rival : player).RowOf(card.Row).SetGlow(true);
            }
            else if (card.Weather.CoveredRow() is Row row)
            {
                player.RowOf(row).SetGlow(true);
                rival.RowOf(row).SetGlow(true);
            }

            table.SetLifted(card, true);
            table.SetGlow(card, true);
            focus.Open(card, table.Face(card), card.Kind switch
            {
                CardKind.Spy => SpyAction,
                CardKind.Decoy => AimAction,
                _ => PlayAction
            });
        }

        void SelectPower()
        {
            StartChoice();
            powerSelected = true;
            if (Aiming)
                hint.text = player.Ability.Prompt;

            if (Power.Target() == AbilityTarget.Row)
                for (int r = 0; r < MatchSide.RowCount; r++)
                    PowerSide.RowOf((Row)r).SetGlow(match.IsAbilityTarget(Side.Player, (Row)r));
            else
                table.MarkAffected(Side.Player);

            player.AbilityCard.SetGlow(true);
            focus.Open(player.Ability, Aiming ? AimAction : PowerAction);
        }

        void Confirm()
        {
            if (Aiming || Time.time < confirmableAt)
                return;

            Decide(powerSelected ? Move.UseAbility : Move.Play(selected));
        }

        void AimAt(Card card)
        {
            if (selected != null)
            {
                if (match.IsDecoyTarget(Side.Player, card))
                    Decide(Move.Play(selected, card));
            }
            else if (match.IsAbilityTarget(Side.Player, card))
            {
                Decide(Move.UseAbilityOn(card));
            }
            else if (table.RowUnder(card) != null)
            {
                AimAt(table.RowUnder(card));
            }
        }

        void AimAt(BoardRow row)
        {
            for (int r = 0; r < MatchSide.RowCount; r++)
                if (PowerSide.RowOf((Row)r) == row && match.IsAbilityTarget(Side.Player, (Row)r))
                    Decide(Move.UseAbilityOn((Row)r));
        }

        void StartChoice()
        {
            ClearMarks();
            hint.text = string.Empty;
            confirmableAt = Time.time + ConfirmDelay;
        }

        void StopChoosing()
        {
            ClearMarks();
            hint.text = match[Side.Player].Hand.Count > 0 ? ChooseHint : EmptyHandHint;
            player.AbilityCard.SetGlow(match.CanUseAbility(Side.Player));
        }

        void ClearMarks()
        {
            selected = null;
            powerSelected = false;
            table.ClearMarks();
            player.AbilityCard.SetGlow(false);
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                player.RowOf((Row)r).SetGlow(false);
                rival.RowOf((Row)r).SetGlow(false);
            }
        }

        bool CanPlay(Card card) => !card.IsDecoy || match.CanUseDecoy(Side.Player);
    }
}
