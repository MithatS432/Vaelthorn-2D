using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    /// <summary>What a move changes on the board this turn, seen from the side that makes it.</summary>
    static class Appraisal
    {
        const int SupportWorth = 5;

        public static Card FindInHand(MatchSide own, CardKind kind)
        {
            for (int i = 0; i < own.Hand.Count; i++)
                if (own.Hand[i].Kind == kind)
                    return own.Hand[i];
            return null;
        }

        public static int CountUnits(MatchSide own)
        {
            int count = 0;
            for (int i = 0; i < own.Hand.Count; i++)
                if (own.Hand[i].IsUnit)
                    count++;
            return count;
        }

        public static int Gain(Card card, MatchSide own, MatchSide other) =>
            own.GainFrom(card) + HeroRules.Swing(card, own, other);

        public static int PartnerBonus(Card card, MatchSide own)
        {
            for (int i = 0; i < own.Hand.Count; i++)
                if (own.Hand[i].IsPartnerOf(card))
                    return card.BasePower;
            return 0;
        }

        public static int SupportFrom(Card card, MatchSide own)
        {
            if (!card.CallsSupport)
                return 0;

            for (int i = 0; i < own.Deck.Count; i++)
                if (own.Deck[i].IsTroop)
                    return SupportWorth;
            return 0;
        }

        public static int HandPower(MatchSide own, MatchSide other)
        {
            int power = 0;
            for (int i = 0; i < own.Hand.Count; i++)
                if (IsFighter(own.Hand[i]))
                    power += Gain(own.Hand[i], own, other) + PartnerBonus(own.Hand[i], own);
            return power;
        }

        public static Card CheapestFighterOver(MatchSide own, MatchSide other, int gap)
        {
            Card cheapest = null;
            int cheapestGain = int.MaxValue;
            for (int i = 0; i < own.Hand.Count; i++)
            {
                if (!IsFighter(own.Hand[i]))
                    continue;

                int gain = Gain(own.Hand[i], own, other);
                if (gain <= gap || gain >= cheapestGain)
                    continue;

                cheapest = own.Hand[i];
                cheapestGain = gain;
            }
            return cheapest;
        }

        public static Card StrongestFighter(MatchSide own, MatchSide other)
        {
            Card strongest = null;
            int best = int.MinValue;
            for (int i = 0; i < own.Hand.Count; i++)
            {
                if (!IsFighter(own.Hand[i]))
                    continue;

                int gain = Gain(own.Hand[i], own, other);
                if (gain <= best)
                    continue;

                strongest = own.Hand[i];
                best = gain;
            }
            return strongest;
        }

        public static Move BestDecoy(MatchSide own, out int best)
        {
            Move move = Move.Pass;
            best = 0;
            if (FindInHand(own, CardKind.Decoy) is not Card decoy)
                return move;

            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                IReadOnlyList<Card> units = own.Units((Row)r);
                for (int i = 0; i < units.Count; i++)
                {
                    if (!units[i].IsTroop)
                        continue;

                    int gain = units[i].PowerWith(units[i].BasePower) - units[i].Power + SupportFrom(units[i], own);
                    if (gain <= best)
                        continue;

                    best = gain;
                    move = Move.Play(decoy, units[i]);
                }
            }
            return move;
        }

        public static Move BestWeather(MatchSide own, MatchSide other, out int best)
        {
            Move move = Move.Pass;
            best = 0;
            for (int i = 0; i < own.Hand.Count; i++)
            {
                if (!own.Hand[i].IsWeather)
                    continue;

                int gain = WeatherGain(own, other, own.Hand[i].Weather);
                if (gain <= best)
                    continue;

                best = gain;
                move = Move.Play(own.Hand[i]);
            }
            return move;
        }

        public static Move BestAbility(Match match, MatchSide own, MatchSide other, out int best)
        {
            best = 0;
            if (own.Ability == KingAbility.TacticalRetreat || !match.CanUseAbility(match.Active))
                return Move.Pass;
            if (own.Ability == KingAbility.RaiseTheFallen)
            {
                best = own.StrongestFallen().Power + own.Ability.Amount();
                return Move.UseAbility;
            }

            Move move = Move.UseAbility;
            AbilityTarget target = own.Ability.Target();
            MatchSide struck = own.Ability.AimsAtRival() ? other : own;
            int total = 0;
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                int rowGain = RowGain(own.Ability, struck, (Row)r, out Card unit, out int unitGain);
                total += rowGain;
                int gain = target == AbilityTarget.Unit ? unitGain : rowGain;
                if (target == AbilityTarget.None || gain <= best)
                    continue;

                best = gain;
                move = target == AbilityTarget.Unit ? Move.UseAbilityOn(unit) : Move.UseAbilityOn((Row)r);
            }

            if (target == AbilityTarget.None)
                best = total;
            return move;
        }

        static bool IsFighter(Card card) => card.Kind is CardKind.Soldier or CardKind.Hero;

        static int WeatherGain(MatchSide own, MatchSide other, Weather weather)
        {
            if (weather.CoveredRow() is Row row)
                return WeatherLoss(other, row, weather) - WeatherLoss(own, row, weather);

            if (weather == Weather.Thunderstorm)
            {
                int strongest = Math.Max(TopPower(own), TopPower(other));
                return StormLoss(other, strongest) - StormLoss(own, strongest);
            }

            int gain = 0;
            for (int r = 0; r < MatchSide.RowCount; r++)
                gain += DawnGain(own, (Row)r, weather.Amount()) - DawnGain(other, (Row)r, 0);
            return gain;
        }

        static int WeatherLoss(MatchSide side, Row row, Weather weather)
        {
            if (side.IsWalled(row))
                return 0;

            IReadOnlyList<Card> units = side.Units(row);
            int loss = 0;
            for (int i = 0; i < units.Count; i++)
                loss += units[i].Power - units[i].PowerUnder(weather);
            return loss;
        }

        static int DawnGain(MatchSide side, Row row, int bonus)
        {
            if (side.WeatherOver(row) == Weather.None)
                return 0;

            IReadOnlyList<Card> units = side.Units(row);
            int gain = 0;
            for (int i = 0; i < units.Count; i++)
                if (units[i].IsTroop)
                    gain += units[i].PowerUnder(Weather.None, units[i].Strength + bonus) - units[i].Power;
            return gain;
        }

        static int TopPower(MatchSide side) => side.StrongestExposed()?.Power ?? 0;

        static int StormLoss(MatchSide side, int strongest)
        {
            int loss = 0;
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                IReadOnlyList<Card> units = side.Units((Row)r);
                for (int i = 0; i < units.Count; i++)
                {
                    if (IsStruck(units[i], strongest))
                        loss += units[i].Power;
                    else if (units[i].Paired && !KeepsPartner(units, units[i], strongest))
                        loss += units[i].Power / 2;
                }
            }
            return loss;
        }

        static bool KeepsPartner(IReadOnlyList<Card> units, Card unit, int strongest)
        {
            for (int i = 0; i < units.Count; i++)
                if (units[i].IsPartnerOf(unit) && !IsStruck(units[i], strongest))
                    return true;
            return false;
        }

        static bool IsStruck(Card unit, int strongest) => unit.Exposed && unit.Power == strongest;

        static int RowGain(KingAbility ability, MatchSide struck, Row row, out Card best, out int bestGain)
        {
            best = null;
            bestGain = 0;
            int total = 0;
            IReadOnlyList<Card> units = struck.Units(row);
            for (int i = 0; i < units.Count; i++)
            {
                if (!AbilityRules.Affects(ability, struck, units[i]))
                    continue;

                int gain = AbilityRules.Swing(ability, struck, units[i]);
                total += gain;
                if (gain <= bestGain)
                    continue;

                bestGain = gain;
                best = units[i];
            }
            return total;
        }
    }
}
