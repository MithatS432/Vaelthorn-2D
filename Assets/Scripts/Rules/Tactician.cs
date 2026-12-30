using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    /// <summary>
    /// Medium. Weighs every move by what it changes on the board right now
    /// and saves cards for the next round by fixed rules.
    /// </summary>
    sealed class Tactician : RivalBrain
    {
        const int SafeLead = 7;
        const int HopelessGap = 16;
        const int CardsToSave = 2;
        const int StrongestHandCard = 8;
        const int WorthyWeather = 2;
        const int WorthyAbility = 7;
        const int WorthyAbilityInLastRound = 5;
        const int WorthyDecoy = 4;
        const int ExpensiveAnswer = 6;
        const int HeroPatience = 8;

        public override Move Choose(Match match) => Decide(match);

        public static Move Decide(Match match)
        {
            MatchSide own = match[match.Active];
            MatchSide other = match[match.Active.Other()];
            int lead = own.Total - other.Total;

            if (other.Passed)
                return AnswerPass(match, own, other, lead);
            if (UseSpies(own, out Move spying))
                return spying;

            int units = Appraisal.CountUnits(own);
            if (units == 0)
                return UseLeftovers(match, own, other);
            if (WantsToStop(own, other, lead, units))
                return Leave(match, own, other, lead, foePassed: false);

            Move weather = Appraisal.BestWeather(own, other, out int weatherGain);
            if (weatherGain >= WorthyWeather)
                return weather;

            bool lastRound = own.Lives == 1 && other.Lives == 1;
            int worthy = lastRound ? WorthyAbilityInLastRound : WorthyAbility;
            if (TryAbility(match, own, other, worthy, out Move ability))
                return ability;

            Move decoy = Appraisal.BestDecoy(own, out int decoyGain);
            return decoyGain >= WorthyDecoy ? decoy : Move.Play(PickCard(own, other, lastRound));
        }

        static Move AnswerPass(Match match, MatchSide own, MatchSide other, int lead)
        {
            if (lead > 0)
                return Leave(match, own, other, lead, foePassed: true);

            Move weather = Appraisal.BestWeather(own, other, out int weatherGain);
            if (weatherGain > -lead)
                return weather;

            Card answer = Appraisal.CheapestFighterOver(own, other, -lead);
            Move ability = Appraisal.BestAbility(match, own, other, out int abilityGain);
            bool wantsAbility = answer == null || answer.IsHero || Appraisal.Gain(answer, own, other) > ExpensiveAnswer;
            if (wantsAbility && abilityGain > -lead)
                return ability;
            if (answer != null)
                return Move.Play(answer);

            Card strongest = Appraisal.StrongestFighter(own, other);
            if (strongest == null || own.Lives > 1 && !WorthChasing(own, other, -lead - abilityGain - weatherGain))
                return Leave(match, own, other, lead, foePassed: true);
            return Move.Play(strongest);
        }

        static bool WorthChasing(MatchSide own, MatchSide other, int gap)
        {
            int power = Appraisal.HandPower(own, other);
            return power > gap && (other.Lives == 1 || gap * Appraisal.CountUnits(own) <= power);
        }

        static bool WantsToStop(MatchSide own, MatchSide other, int lead, int units)
        {
            if (own.Lives == 1)
            {
                int unusedPower = other.AbilityUsed ? 0 : StrongestHandCard;
                return other.Lives > 1 && lead > other.Hand.Count * StrongestHandCard + unusedPower;
            }

            bool tookUnitBack = own.Ability == KingAbility.TacticalRetreat && own.AbilityUsed;
            return lead >= SafeLead || lead <= -HopelessGap || units <= CardsToSave + (tookUnitBack ? 1 : 0);
        }

        static Move Leave(Match match, MatchSide own, MatchSide other, int lead, bool foePassed)
        {
            if (!foePassed && lead >= SafeLead)
                return Move.Pass;

            bool alreadyWon = foePassed && lead > 0;
            Card unit = alreadyWon ? StrongestSpare(own, lead) : own.StrongestTroop();
            if (own.Ability == KingAbility.TacticalRetreat && match.IsAbilityTarget(match.Active, unit))
                return Move.UseAbilityOn(unit);

            bool savesACard = alreadyWon ? other.Lives > 1 : lead <= 0 && own.Lives > 1;
            return savesACard && unit != null && Appraisal.FindInHand(own, CardKind.Decoy) is Card decoy
                ? Move.Play(decoy, unit)
                : Move.Pass;
        }

        static bool UseSpies(MatchSide own, out Move move)
        {
            if (Appraisal.FindInHand(own, CardKind.Spy) is Card spy)
            {
                move = Move.Play(spy);
                return true;
            }

            bool canTurnSpy = own.Deck.Count > 0 && Appraisal.FindInHand(own, CardKind.Decoy) != null
                && own.FindSpy() != null;
            move = canTurnSpy ? Move.Play(Appraisal.FindInHand(own, CardKind.Decoy), own.FindSpy()) : Move.Pass;
            return canTurnSpy;
        }

        static Card StrongestSpare(MatchSide own, int lead)
        {
            Card strongest = null;
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                IReadOnlyList<Card> units = own.Units((Row)r);
                for (int i = 0; i < units.Count; i++)
                    if (units[i].IsTroop && own.LossOf(units[i]) < lead
                        && (strongest == null || units[i].Power > strongest.Power))
                        strongest = units[i];
            }
            return strongest;
        }

        static Move UseLeftovers(Match match, MatchSide own, MatchSide other)
        {
            if (TryAbility(match, own, other, 1, out Move ability))
                return ability;

            Move decoy = Appraisal.BestDecoy(own, out int decoyGain);
            return decoyGain >= WorthyDecoy ? decoy : Appraisal.BestWeather(own, other, out _);
        }

        static bool TryAbility(Match match, MatchSide own, MatchSide other, int worthy, out Move move)
        {
            switch (own.Ability)
            {
                case KingAbility.SecretPaths:
                    move = Move.UseAbility;
                    return match.CanUseAbility(match.Active);
                case KingAbility.TacticalRetreat:
                    bool lastRound = own.Lives == 1 && other.Lives == 1;
                    Card unit = own.FindSpy() ?? own.StrongestTroop();
                    move = lastRound && match.IsAbilityTarget(match.Active, unit) ? Move.UseAbilityOn(unit) : Move.Pass;
                    return move.Kind == MoveKind.UseAbility;
                default:
                    move = Appraisal.BestAbility(match, own, other, out int gain);
                    return gain >= worthy;
            }
        }

        static Card PickCard(MatchSide own, MatchSide other, bool lastRound)
        {
            Card best = null;
            int bestWeight = 0;
            for (int i = 0; i < own.Hand.Count; i++)
            {
                Card card = own.Hand[i];
                if (!card.IsUnit)
                    continue;

                int weight = Weight(card, own, other, lastRound);
                if (best != null && weight <= bestWeight)
                    continue;

                best = card;
                bestWeight = weight;
            }
            return best;
        }

        static int Weight(Card card, MatchSide own, MatchSide other, bool lastRound)
        {
            if (card.IsHero && own.Lives == Match.StartingLives)
                return 0;

            int weight = own.GainFrom(card) + Appraisal.SupportFrom(card, own) + Appraisal.PartnerBonus(card, own);
            if (!card.IsHero)
                return weight;
            return weight + HeroRules.Swing(card, own, other) + HeroRules.Promise(card, own, other, lastRound)
                - HeroPatience;
        }
    }
}
