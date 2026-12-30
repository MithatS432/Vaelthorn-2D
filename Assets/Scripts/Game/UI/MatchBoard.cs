using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class MatchBoard : MonoBehaviour
    {
        const float EntryDelay = 0.35f;
        const float RivalThinkingTime = 1.1f;
        const double ThinkingPerFrame = 0.004;
        const int LessonMoves = 6;

        static readonly WaitForSeconds EntryTime = new(1.3f);
        static readonly WaitForSeconds PlayTime = new(CardTable.PlayTime);
        static readonly WaitForSeconds SettleTime = new(0.9f);
        static readonly WaitForSeconds HeroArrivalTime = new(0.6f);
        static readonly WaitForSeconds HeroTime = new(0.8f);
        static readonly WaitForSeconds PairTime = new(0.7f);
        static readonly WaitForSeconds SupportTime = new(0.65f);
        static readonly WaitForSeconds SmokeTime = new(0.5f);
        static readonly WaitForSeconds AnnouncementTime = new(1.5f);
        static readonly WaitForSeconds AnnouncementFade = new(0.25f);
        static readonly WaitForSeconds RoundEndTime = new(0.8f);
        static readonly WaitForSeconds StageTime = new(CardTable.StageTime);
        static readonly WaitForSeconds StormTime = new(1f);
        static readonly WaitForSeconds StormLeaveTime = new(0.45f);
        static readonly WaitForSeconds StruckTime = new(0.75f);
        static readonly WaitForSeconds DawnTime = new(1.3f);
        static readonly WaitForSeconds TraitTime = new(1.1f);

        [Header("Sides")]
        [SerializeField] BoardSide player;
        [SerializeField] BoardSide rival;

        [Header("Cards")]
        [SerializeField] CardTable table;
        [SerializeField] CardFocus focus;
        [SerializeField] DiscardView discardView;
        [SerializeField] HeroArrivals heroArrivals;
        [SerializeField] SkyEffects skyEffects;
        [Tooltip("Every deck gets one of each.")]
        [SerializeField] WeatherData[] weather;
        [Tooltip("Every deck gets three.")]
        [SerializeField] CardData decoy;

        [Header("Before The Match")]
        [SerializeField] Tutorial tutorial;
        [SerializeField] AbilityPicker picker;

        [Header("Match")]
        [SerializeField] PlayerTurn playerTurn;
        [SerializeField] TMP_Text roundText;
        [SerializeField] TMP_Text turnText;
        [SerializeField] UiMotion announcement;
        [SerializeField] TMP_Text announcementText;
        [Tooltip("Second line, for traits.")]
        [SerializeField] TMP_Text announcementDetail;
        [SerializeField] ResultPanel result;
        [SerializeField] SceneFader fader;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip dealSound;
        [SerializeField] AudioClip placeSound;
        [SerializeField] AudioClip pairSound;
        [SerializeField] AudioClip supportSound;
        [SerializeField] AudioClip decoySound;
        [SerializeField] AudioClip passSound;
        [SerializeField] AudioClip roundSound;
        [SerializeField] AudioClip winSound;
        [SerializeField] AudioClip loseSound;
        [SerializeField] AudioClip drawSound;

        [Header("Played Directly")]
        [Tooltip("Used when this scene is played without going through the start scene.")]
        [SerializeField] KingdomData defaultPlayer;
        [SerializeField] KingdomData defaultRival;

        readonly CardFace[] faces = new CardFace[DeckBuilder.DeckSize * 2];
        KingdomData playerKingdom;
        KingdomData rivalKingdom;
        KingAbilityData playerAbility;
        KingAbilityData rivalAbility;
        Match match;
        RivalBrain brain;

        void Start()
        {
            bool chosen = MatchSetup.PlayerKingdom != null && MatchSetup.RivalKingdom != null;
            playerKingdom = chosen ? MatchSetup.PlayerKingdom : defaultPlayer;
            rivalKingdom = chosen ? MatchSetup.RivalKingdom : defaultRival;
            brain = RivalBrain.Create(MatchSetup.Difficulty, Random.Range(0, int.MaxValue));

            table.DiscardOpened += OnDiscardOpened;

            player.Show(playerKingdom, "You");
            rival.Show(rivalKingdom, $"{MatchSetup.Difficulty} rival");
            heroArrivals.Prepare(playerKingdom, rivalKingdom);
            player.Enter(EntryDelay);
            rival.Enter(EntryDelay);
            announcement.Snap(Vector2.zero, 1f, 0f);
            roundText.text = string.Empty;
            turnText.text = string.Empty;

            fader.FadeIn(0.8f);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return EntryTime;
            if (!Tutorial.Seen)
                yield return Teach();
            yield return ChooseAbilities();
            yield return Deal();

            while (match.Phase != MatchPhase.Finished)
            {
                yield return TakeTurn();
                if (match.Phase != MatchPhase.Playing)
                    yield return EndRound();
            }

            yield return AnnouncementFade;
            ShowResult();
        }

        IEnumerator Teach()
        {
            playerAbility = playerKingdom.Abilities[0];
            rivalAbility = rivalKingdom.Abilities[1];
            NewMatch();

            for (int i = 0; i < LessonMoves; i++)
                if (FirstUnit(match[match.Active].Hand) is Card unit)
                    match.Apply(Move.Play(unit));

            table.Refresh();
            RefreshSides();
            yield return CardsSettled();
            yield return tutorial.Run();

            table.Clear();
            player.HideAbility();
            rival.HideAbility();
            player.ResetScores();
            rival.ResetScores();
        }

        IEnumerator ChooseAbilities()
        {
            rivalAbility = rivalKingdom.Abilities[Random.Range(0, rivalKingdom.Abilities.Count)];
            yield return picker.Run(playerKingdom, rivalAbility);
            playerAbility = playerKingdom.Abilities[picker.Chosen];
        }

        IEnumerator Deal()
        {
            NewMatch();
            table.Refresh();
            RefreshSides();
            sound.PlayOneShot(dealSound);
            yield return CardsSettled();
            yield return AnnounceRound();
        }

        void NewMatch()
        {
            match = new Match(ArmyOf(playerKingdom, playerAbility, Side.Player),
                ArmyOf(rivalKingdom, rivalAbility, Side.Rival), Random.Range(0, int.MaxValue));
            table.Show(match, faces);
            player.ShowAbility(playerAbility);
            rival.ShowAbility(rivalAbility);
            playerTurn.Watch(match);
        }

        Army ArmyOf(KingdomData kingdom, KingAbilityData ability, Side side) =>
            new(DeckBuilder.Build(kingdom, weather, decoy, side, faces), ability.Ability,
                kingdom.Victory.Trait, kingdom.Defeat.Trait);

        static Card FirstUnit(IReadOnlyList<Card> hand)
        {
            for (int i = 0; i < hand.Count; i++)
                if (hand[i].IsUnit)
                    return hand[i];
            return null;
        }

        IEnumerator TakeTurn()
        {
            Side side = match.Active;
            player.SetTurn(side == Side.Player);
            rival.SetTurn(side == Side.Rival);

            Move move;
            if (side == Side.Player)
            {
                turnText.text = "Your turn";
                playerTurn.Begin();
                while (!playerTurn.Decided)
                    yield return null;
                move = playerTurn.Move;
            }
            else
            {
                turnText.text = "Rival's turn";
                yield return Ponder();
                move = brain.Choose(match);
            }

            match.Apply(move);
            yield return Show(side, move);
        }

        /// <summary>Spreads the rival's thinking over many frames, so the game never stutters.</summary>
        IEnumerator Ponder()
        {
            float readyAt = Time.time + RivalThinkingTime;
            bool thinking = true;
            while (thinking || Time.time < readyAt || discardView.IsOpen)
            {
                double pauseAt = Time.realtimeSinceStartupAsDouble + ThinkingPerFrame;
                while (thinking && Time.realtimeSinceStartupAsDouble < pauseAt)
                    thinking = brain.Think(match);
                yield return null;
            }
        }

        IEnumerator Show(Side side, Move move)
        {
            switch (move.Kind)
            {
                case MoveKind.Pass:
                    yield return ShowPass(side);
                    yield break;
                case MoveKind.UseAbility:
                    yield return ShowAbility(side);
                    break;
                default:
                    yield return ShowPlayedCard(side, move.Card);
                    break;
            }

            RefreshSides();
            if (!table.Settled)
                sound.PlayOneShot(dealSound);
            yield return CardsSettled();
            yield return SettleTime;
        }

        IEnumerator ShowPass(Side side)
        {
            sound.PlayOneShot(passSound);
            RefreshSides();
            if (match.Phase == MatchPhase.Playing)
                yield return Announce(side == Side.Player ? "You passed" : "Your rival passed");
        }

        IEnumerator ShowAbility(Side side)
        {
            BoardSide board = SideOf(side);
            sound.PlayOneShot(board.Ability.Sound);
            if (side == Side.Rival)
                yield return focus.Reveal(board.Ability);
            else
                yield return Announce(board.Ability.DisplayName);

            table.Refresh();
            if (table.Settled)
                yield break;

            yield return PlayTime;
            sound.PlayOneShot(placeSound);
        }

        IEnumerator ShowPlayedCard(Side side, Card card)
        {
            if (side == Side.Rival && !card.IsTroop)
                yield return focus.Reveal(card, table.Face(card));

            if (card.IsWeather)
            {
                yield return ShowSky(card);
                table.Refresh();
                yield return PlayTime;
                sound.PlayOneShot(placeSound);
                yield break;
            }

            Card last = card;
            yield return Land(last);
            for (int i = 0; i < match.Called.Count; i++)
            {
                yield return CallSupport(last);
                last = match.Called[i];
                yield return Land(last);
            }

            if (last.IsHero)
                yield return ShowHero(side, last);
            else if (last.Paired)
                yield return ShowPair(last);
            else if (last.IsDecoy)
                yield return ShowDecoy(last);
            else
                table.Refresh();
        }

        IEnumerator Land(Card card)
        {
            table.Place(card);
            yield return PlayTime;
            sound.PlayOneShot(placeSound);
        }

        IEnumerator CallSupport(Card caller)
        {
            sound.PlayOneShot(supportSound);
            table.SetGlow(caller, true);
            table.ViewOf(caller).PulseMark();
            yield return SupportTime;
            table.SetGlow(caller, false);
        }

        IEnumerator ShowDecoy(Card straw)
        {
            sound.PlayOneShot(decoySound);
            skyEffects.Smoke(table.PositionOf(straw));
            yield return SmokeTime;
            table.Refresh();
        }

        IEnumerator ShowHero(Side side, Card hero)
        {
            sound.PlayOneShot(KingdomOf(side).HeroSound);
            heroArrivals.Play(side, table.PositionOf(hero));
            yield return HeroArrivalTime;
            table.Refresh();
            RefreshSides();
            yield return HeroTime;
        }

        IEnumerator ShowPair(Card soldier)
        {
            sound.PlayOneShot(pairSound);
            table.Refresh();
            RefreshSides();
            table.MarkPair(soldier, true);
            yield return PairTime;
            table.MarkPair(soldier, false);
        }

        IEnumerator ShowSky(Card card)
        {
            AudioClip skySound = table.Face(card).Weather.Sound;
            if (card.Weather.CoveredRow() != null)
            {
                sound.PlayOneShot(skySound);
                yield break;
            }

            table.Stage(card);
            yield return StageTime;
            sound.PlayOneShot(skySound);
            if (card.Weather == Weather.DawnSignal)
            {
                skyEffects.BreakDawn();
                yield return DawnTime;
                yield break;
            }

            skyEffects.Strike(table.ViewOf(card).transform.position);
            yield return StormTime;
            if (match.Struck.Count == 0)
                yield break;

            table.Discard(card);
            yield return StormLeaveTime;
            sound.PlayOneShot(skySound);
            skyEffects.Strike(match.Struck, table);
            yield return StruckTime;
        }

        IEnumerator CardsSettled()
        {
            while (!table.Settled)
                yield return null;
        }

        IEnumerator EndRound()
        {
            player.SetTurn(false);
            rival.SetTurn(false);
            turnText.text = string.Empty;
            focus.Close();
            do
                yield return RoundEndTime;
            while (discardView.IsOpen);

            yield return ShatterLostLives();
            sound.PlayOneShot(roundSound);
            yield return Announce(match.RoundWinner switch
            {
                Side.Player => "You won the round",
                Side.Rival => "Your rival won the round",
                _ => "The round is a tie"
            });
            if (match.Phase == MatchPhase.Finished)
                yield break;

            match.StartNextRound();
            table.Refresh();
            player.ClearScores();
            rival.ClearScores();
            RefreshSides();
            yield return CardsSettled();
            while (match.ApplyNextTrait(out Side side, out _))
                yield return ShowTrait(side);
            if (match.Phase == MatchPhase.Playing)
                yield return AnnounceRound();
        }

        IEnumerator ShatterLostLives()
        {
            Coroutine other = null;
            if (match.RoundWinner == null)
                other = StartCoroutine(rival.LoseLife());
            yield return (match.RoundWinner == Side.Player ? rival : player).LoseLife();
            if (other != null)
                yield return other;
        }

        IEnumerator ShowTrait(Side side)
        {
            KingdomData kingdom = KingdomOf(side);
            TraitData trait = match.RoundWinner == side ? kingdom.Victory : kingdom.Defeat;
            sound.PlayOneShot(trait.Sound);
            heroArrivals.Play(side, SideOf(side).Center);
            Appear(trait.DisplayName, trait.Description);
            yield return TraitTime;

            table.Refresh();
            RefreshSides();
            yield return CardsSettled();
            yield return AnnouncementTime;
            yield return Disappear();
        }

        IEnumerator AnnounceRound()
        {
            roundText.SetText("Round {0}", match.Round);
            yield return Announce(match.Active == Side.Player ? "You start" : "Your rival starts");
        }

        IEnumerator Announce(string message)
        {
            Appear(message, string.Empty);
            yield return AnnouncementTime;
            yield return Disappear();
        }

        void Appear(string message, string detail)
        {
            announcementText.text = message;
            announcementDetail.text = detail;
            announcement.Snap(Vector2.zero, 0.9f, 0f);
            announcement.To(Vector2.zero, 1f, 1f, 0.3f, 0f, Ease.OutBack);
        }

        IEnumerator Disappear()
        {
            announcement.To(Vector2.zero, 1f, 0f, 0.25f);
            yield return AnnouncementFade;
        }

        void ShowResult()
        {
            string rivalName = rivalKingdom.DisplayName;
            switch (match.Winner)
            {
                case Side.Player:
                    sound.PlayOneShot(winSound);
                    result.Show("Victory", $"{rivalName} has fallen.");
                    break;
                case Side.Rival:
                    sound.PlayOneShot(loseSound);
                    result.Show("Defeat", $"{rivalName} takes the field.");
                    break;
                default:
                    sound.PlayOneShot(drawSound);
                    result.Show("Draw", "Both kingdoms lost their last life.");
                    break;
            }
        }

        void RefreshSides()
        {
            player.Refresh(match[Side.Player]);
            rival.Refresh(match[Side.Rival]);
            focus.Refresh();
        }

        void OnDiscardOpened(Side side)
        {
            if (match.Phase != MatchPhase.Playing || discardView.IsOpen || focus.Revealing || playerTurn.AskingToPass)
                return;

            discardView.Open(side == Side.Player ? "Your discard pile" : "Your rival's discard pile",
                match[side].Discard, table);
        }

        BoardSide SideOf(Side side) => side == Side.Player ? player : rival;

        KingdomData KingdomOf(Side side) => side == Side.Player ? playerKingdom : rivalKingdom;
    }
}
