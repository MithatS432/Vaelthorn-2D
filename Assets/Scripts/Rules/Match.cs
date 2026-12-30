using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    public enum MatchPhase { Playing, RoundOver, Aftermath, Finished }

    public sealed class Match
    {
        public const int StartingLives = 2;
        public const int StartingHand = 10;
        public const int StartingWeather = 2;
        public const int SpyDraw = 2;

        readonly MatchSide[] sides;
        readonly Random random;
        readonly Card[] weatherCards = new Card[MatchSide.RowCount];
        readonly List<Card> struckTroops = new(MatchSide.Capacity);
        readonly List<Card> calledTroops = new(MatchSide.Capacity);
        readonly List<Card> staying = new(MatchSide.Capacity);
        int traitsLeft;

        public Side Active { get; private set; }
        public Side Starter { get; private set; }
        public int Round { get; private set; } = 1;
        public MatchPhase Phase { get; private set; }
        public Side? RoundWinner { get; private set; }

        /// <summary>Troops the last move destroyed with lightning. They are already in the discard piles.</summary>
        public IReadOnlyList<Card> Struck => struckTroops;

        /// <summary>Troops the last move called from the deck, in the order they joined the field.</summary>
        public IReadOnlyList<Card> Called => calledTroops;

        public MatchSide this[Side side] => sides[(int)side];

        public Side? Winner
        {
            get
            {
                if (Phase != MatchPhase.Finished || this[Side.Player].Lives == this[Side.Rival].Lives)
                    return null;
                return this[Side.Player].Lives > this[Side.Rival].Lives ? Side.Player : Side.Rival;
            }
        }

        public Match(Army player, Army rival, int seed)
        {
            random = new Random(seed);
            sides = new[]
            {
                new MatchSide(Side.Player, player, StartingLives),
                new MatchSide(Side.Rival, rival, StartingLives)
            };

            Deal(this[Side.Player], player.Deck);
            Deal(this[Side.Rival], rival.Deck);

            Starter = random.Next(2) == 0 ? Side.Player : Side.Rival;
            Active = Starter;
        }

        internal Match(Match source, int seed)
        {
            random = new Random(seed);
            sides = new[] { new MatchSide(source[Side.Player]), new MatchSide(source[Side.Rival]) };
        }

        public Card WeatherCard(Row row) => weatherCards[(int)row];

        public bool CanUseAbility(Side side)
        {
            MatchSide own = this[side];
            return Phase == MatchPhase.Playing && !own.Passed && !own.AbilityUsed
                && AbilityRules.CanUse(own, this[side.Other()]);
        }

        public bool IsAbilityTarget(Side side, Row row) =>
            this[side].Ability.Target() == AbilityTarget.Row && CanUseAbility(side)
            && AbilityRules.Reaches(this[side], this[side.Other()], row);

        public bool IsAbilityTarget(Side side, Card unit) =>
            this[side].Ability.Target() == AbilityTarget.Unit && IsAffected(side, unit);

        public bool IsAffected(Side side, Card unit)
        {
            if (unit == null || !CanUseAbility(side))
                return false;

            MatchSide own = this[side];
            MatchSide struck = own.Ability.AimsAtRival() ? this[side.Other()] : own;
            return struck.RowList(unit.Row).Contains(unit) && AbilityRules.Affects(own.Ability, struck, unit);
        }

        public bool CanUseDecoy(Side side) => this[side].StrongestTroop() != null;

        public bool IsDecoyTarget(Side side, Card unit) =>
            unit is { IsTroop: true } && this[side].RowList(unit.Row).Contains(unit);

        public bool IsLegal(Move move)
        {
            if (Phase != MatchPhase.Playing)
                return false;

            switch (move.Kind)
            {
                case MoveKind.Pass:
                    return true;
                case MoveKind.PlayCard:
                    return this[Active].hand.Contains(move.Card)
                        && (move.Card.IsDecoy ? IsDecoyTarget(Active, move.Target) : move.Target == null);
                default:
                    return IsLegalAbility(move);
            }
        }

        bool IsLegalAbility(Move move) => this[Active].Ability.Target() switch
        {
            AbilityTarget.Unit => IsAbilityTarget(Active, move.Card),
            AbilityTarget.Row => move.Row is Row row && move.Card == null && IsAbilityTarget(Active, row),
            _ => move.Card == null && move.Row == null && CanUseAbility(Active)
        };

        public void Apply(Move move)
        {
            if (!IsLegal(move))
                throw new InvalidOperationException($"{move.Kind} is not allowed now.");

            struckTroops.Clear();
            calledTroops.Clear();
            switch (move.Kind)
            {
                case MoveKind.Pass:
                    this[Active].Passed = true;
                    break;
                case MoveKind.PlayCard:
                    Play(move);
                    break;
                default:
                    UseAbility(move);
                    break;
            }

            GiveTurnTo(Active.Other());
        }

        public void StartNextRound()
        {
            if (Phase != MatchPhase.RoundOver)
                throw new InvalidOperationException("The round is not over.");

            ClearBoard();
            this[Side.Player].Passed = false;
            this[Side.Rival].Passed = false;

            Round++;
            Starter = RoundWinner ?? Starter.Other();
            traitsLeft = sides.Length;
            Phase = MatchPhase.Aftermath;
        }

        /// <summary>Applies one kingdom trait after another. Play goes on once this returns false.</summary>
        public bool ApplyNextTrait(out Side side, out RoundTrait trait)
        {
            if (Phase != MatchPhase.Aftermath)
                throw new InvalidOperationException("No round has just ended.");

            while (traitsLeft > 0)
            {
                side = traitsLeft == sides.Length ? Starter : Starter.Other();
                trait = TraitOf(side);
                traitsLeft--;
                if (TraitRules.Apply(trait, this[side], this[side.Other()], random))
                    return true;
            }

            side = Starter;
            trait = default;
            Phase = MatchPhase.Playing;
            GiveTurnTo(Starter);
            return false;
        }

        internal void CopyFrom(Match source, MatchCopy copy)
        {
            Active = source.Active;
            Starter = source.Starter;
            Round = source.Round;
            Phase = source.Phase;
            RoundWinner = source.RoundWinner;
            traitsLeft = source.traitsLeft;
            for (int i = 0; i < sides.Length; i++)
                sides[i].CopyFrom(source.sides[i], copy);
            for (int i = 0; i < weatherCards.Length; i++)
                weatherCards[i] = copy.TwinOf(source.weatherCards[i]);
        }

        /// <summary>
        /// Deals every card the viewer cannot see anew: the other hand and the order of both decks.
        /// Sorting comes first, so not even the shuffle depends on where a hidden card really is.
        /// </summary>
        internal void ShuffleHidden(Side viewer)
        {
            MatchSide other = this[viewer.Other()];
            int held = other.hand.Count;
            other.deck.AddRange(other.hand);
            other.hand.Clear();
            Reshuffle(other.deck);
            Draw(other, held);
            Reshuffle(this[viewer].deck);
        }

        void Reshuffle(List<Card> cards)
        {
            Sort(cards, card => card.Id);
            Shuffle(cards);
        }

        RoundTrait TraitOf(Side side) => RoundWinner == side ? this[side].Victory : this[side].Defeat;

        void Deal(MatchSide side, IReadOnlyList<Card> cards)
        {
            for (int i = 0; i < cards.Count; i++)
                side.deck.Add(cards[i]);

            Shuffle(side.deck);
            for (int i = 0; i < StartingWeather; i++)
                DrawWeather(side);

            Shuffle(side.deck);
            Draw(side, StartingHand - side.hand.Count);
        }

        void Shuffle(List<Card> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (cards[i], cards[other]) = (cards[other], cards[i]);
            }
        }

        static void DrawWeather(MatchSide side)
        {
            int index = side.deck.FindLastIndex(card => card.IsWeather);
            if (index < 0)
                return;

            side.hand.Add(side.deck[index]);
            side.deck.RemoveAt(index);
        }

        static void Draw(MatchSide side, int count)
        {
            for (; count > 0 && side.deck.Count > 0; count--)
            {
                int top = side.deck.Count - 1;
                side.hand.Add(side.deck[top]);
                side.deck.RemoveAt(top);
            }
        }

        void Play(Move move)
        {
            MatchSide own = this[Active];
            own.hand.Remove(move.Card);

            switch (move.Card.Kind)
            {
                case CardKind.Weather:
                    ChangeWeather(move.Card);
                    break;
                case CardKind.Decoy:
                    own.Swap(move.Target, move.Card);
                    TakeBack(move.Target, bonus: 0);
                    break;
                default:
                    Enter(move.Card);
                    break;
            }
        }

        void Enter(Card unit)
        {
            MatchSide own = this[Active];
            MatchSide other = this[Active.Other()];
            if (unit.Kind == CardKind.Spy)
            {
                other.Place(unit);
                Draw(own, SpyDraw);
                return;
            }

            own.Place(unit);
            if (unit.IsHero)
                HeroRules.Arrive(unit, own, other);
            if (unit.CallsSupport)
                CallSupport(own);
        }

        void CallSupport(MatchSide own)
        {
            Card called = TakeRandomTroop(own.deck);
            if (called == null)
                return;

            calledTroops.Add(called);
            Enter(called);
        }

        Card TakeRandomTroop(List<Card> deck)
        {
            Card chosen = null;
            int troops = 0;
            for (int i = 0; i < deck.Count; i++)
                if (deck[i].IsTroop && random.Next(++troops) == 0)
                    chosen = deck[i];

            deck.Remove(chosen);
            return chosen;
        }

        void TakeBack(Card unit, int bonus)
        {
            unit.Owner = Active;
            unit.Strength = unit.BasePower + bonus;
            this[Active].hand.Add(unit);
        }

        void ChangeWeather(Card card)
        {
            switch (card.Weather)
            {
                case Weather.Thunderstorm:
                    StrikeStrongest();
                    SendToDiscard(card);
                    break;
                case Weather.DawnSignal:
                    Rally(this[Active], card.Weather.Amount());
                    ClearWeather(endlessToo: true);
                    SendToDiscard(card);
                    break;
                default:
                    if (weatherCards[(int)card.Row] is Card replaced)
                        SendToDiscard(replaced);
                    weatherCards[(int)card.Row] = card;
                    this[Side.Player].SetWeather(card.Row, card.Weather);
                    this[Side.Rival].SetWeather(card.Row, card.Weather);
                    break;
            }
        }

        void StrikeStrongest()
        {
            int strongest = Math.Max(TopPower(Side.Player), TopPower(Side.Rival));
            foreach (MatchSide side in sides)
                for (int r = 0; r < MatchSide.RowCount; r++)
                {
                    List<Card> units = side.RowList((Row)r);
                    for (int i = units.Count - 1; i >= 0; i--)
                    {
                        Card unit = units[i];
                        if (!unit.Exposed || unit.Power != strongest)
                            continue;

                        units.RemoveAt(i);
                        struckTroops.Add(unit);
                        SendToDiscard(unit);
                    }
                    side.Settle((Row)r);
                }
        }

        int TopPower(Side side) => this[side].StrongestExposed()?.Power ?? 0;

        static void Rally(MatchSide side, int amount)
        {
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                if (side.WeatherOver((Row)r) == Weather.None)
                    continue;

                List<Card> units = side.RowList((Row)r);
                for (int i = 0; i < units.Count; i++)
                    if (units[i].IsTroop)
                        units[i].Strength += amount;
            }
        }

        void ClearWeather(bool endlessToo)
        {
            this[Side.Player].ClearWeather(endlessToo);
            this[Side.Rival].ClearWeather(endlessToo);
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                if (weatherCards[r] == null)
                    continue;

                SendToDiscard(weatherCards[r]);
                weatherCards[r] = null;
            }
        }

        void UseAbility(Move move)
        {
            MatchSide own = this[Active];
            MatchSide other = this[Active.Other()];
            own.AbilityUsed = true;

            switch (own.Ability)
            {
                case KingAbility.ExecutionersOrder:
                    other.Remove(move.Card);
                    SendToDiscard(move.Card);
                    break;
                case KingAbility.TacticalRetreat:
                    own.Remove(move.Card);
                    TakeBack(move.Card, own.Ability.Amount());
                    break;
                case KingAbility.WhisperedTreason:
                    other.Remove(move.Card);
                    own.Place(move.Card);
                    break;
                case KingAbility.RaiseTheFallen:
                    Card fallen = own.StrongestFallen();
                    own.discard.Remove(fallen);
                    fallen.Strength = fallen.BasePower + own.Ability.Amount();
                    own.Place(fallen);
                    break;
                case KingAbility.SecretPaths:
                    Draw(own, own.Ability.Amount());
                    break;
                case KingAbility.ThunderBarrage:
                    for (int r = 0; r < MatchSide.RowCount; r++)
                        ChangePower(own.Ability, other, other.StrongestExposedIn((Row)r));
                    break;
                case KingAbility.RuneforgedSteel:
                    ChangePower(own.Ability, own, move.Card);
                    break;
                default:
                    ChangeRows(own.Ability, own.Ability.AimsAtRival() ? other : own, move.Row);
                    break;
            }
        }

        static void ChangeRows(KingAbility ability, MatchSide side, Row? chosen)
        {
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                if (chosen != null && (Row)r != chosen)
                    continue;

                List<Card> units = side.RowList((Row)r);
                for (int i = 0; i < units.Count; i++)
                    ChangePower(ability, side, units[i]);
            }
        }

        static void ChangePower(KingAbility ability, MatchSide side, Card unit)
        {
            if (unit != null && AbilityRules.Affects(ability, side, unit))
                unit.Strength += AbilityRules.PowerChange(ability, unit);
        }

        void GiveTurnTo(Side next)
        {
            Active = this[next].Passed ? next.Other() : next;

            while (!CanAct(Active))
            {
                this[Active].Passed = true;
                if (this[Active.Other()].Passed)
                {
                    EndRound();
                    return;
                }
                Active = Active.Other();
            }
        }

        bool CanAct(Side side) => !this[side].Passed && (this[side].hand.Count > 0 || CanUseAbility(side));

        void EndRound()
        {
            int playerTotal = this[Side.Player].Total;
            int rivalTotal = this[Side.Rival].Total;

            RoundWinner = playerTotal == rivalTotal ? null : playerTotal > rivalTotal ? Side.Player : Side.Rival;
            if (RoundWinner != Side.Player)
                this[Side.Player].Lives--;
            if (RoundWinner != Side.Rival)
                this[Side.Rival].Lives--;

            bool finished = this[Side.Player].Lives == 0 || this[Side.Rival].Lives == 0;
            Phase = finished ? MatchPhase.Finished : MatchPhase.RoundOver;
        }

        void ClearBoard()
        {
            ClearWeather(endlessToo: false);
            foreach (MatchSide side in sides)
            {
                ChooseStaying(side);
                for (int r = 0; r < MatchSide.RowCount; r++)
                {
                    List<Card> row = side.RowList((Row)r);
                    for (int i = 0; i < row.Count; i++)
                        if (!staying.Contains(row[i]))
                            SendToDiscard(row[i]);
                    KeepStaying(row);
                    for (int i = 0; i < row.Count; i++)
                        row[i].LeaveField();
                    side.Settle((Row)r);
                }
            }
        }

        void KeepStaying(List<Card> row)
        {
            int kept = 0;
            for (int i = 0; i < row.Count; i++)
                if (staying.Contains(row[i]))
                    row[kept++] = row[i];
            row.RemoveRange(kept, row.Count - kept);
        }

        void ChooseStaying(MatchSide side)
        {
            staying.Clear();
            bool evergreen = TraitOf(side.Side) == RoundTrait.Evergreen;
            for (int r = 0; r < MatchSide.RowCount; r++)
                foreach (Card unit in side.RowList((Row)r))
                    if (unit.Rooted || evergreen && unit.IsTroop)
                        staying.Add(unit);

            if (!evergreen)
                return;

            Sort(staying, card => -card.Power);
            for (int i = staying.Count - 1; i >= RoundTrait.Evergreen.Amount(); i--)
                if (!staying[i].Rooted)
                    staying.RemoveAt(i);
        }

        static void Sort(List<Card> cards, Func<Card, int> key)
        {
            for (int i = 1; i < cards.Count; i++)
            {
                Card card = cards[i];
                int at = i;
                for (; at > 0 && key(cards[at - 1]) > key(card); at--)
                    cards[at] = cards[at - 1];
                cards[at] = card;
            }
        }

        void SendToDiscard(Card card) => this[card.Owner].Bury(card);
    }

    public static class SideExtensions
    {
        public static Side Other(this Side side) => side == Side.Player ? Side.Rival : Side.Player;
    }
}
