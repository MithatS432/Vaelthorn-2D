using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    public enum RoundTrait
    {
        SpoilsOfWar,
        WarTribute,
        Evergreen,
        SecondSpring,
        RekindledForge,
        Avalanche,
        GraveHarvest,
        WitheringCurse
    }

    public static class TraitRules
    {
        const int WeakestPower = 1;
        const int ForgeDraw = 1;

        public static int Amount(this RoundTrait trait) => trait switch
        {
            RoundTrait.SpoilsOfWar => 3,
            RoundTrait.WarTribute => 1,
            RoundTrait.Evergreen => 4,
            RoundTrait.SecondSpring => 2,
            RoundTrait.RekindledForge => 3,
            RoundTrait.GraveHarvest => 3,
            RoundTrait.Avalanche => 1,
            RoundTrait.WitheringCurse => 4,
            _ => 0
        };

        internal static bool Apply(RoundTrait trait, MatchSide own, MatchSide other, Random random)
        {
            int amount = trait.Amount();
            switch (trait)
            {
                case RoundTrait.SpoilsOfWar:
                    return TakeCards(own, other.deck, amount, null);
                case RoundTrait.WarTribute:
                    return TakeCards(own, other.hand, amount, random);
                case RoundTrait.Evergreen:
                    return own.StrongestTroop() != null;
                case RoundTrait.SecondSpring:
                    return RaiseFallen(own, own, amount, toHand: true);
                case RoundTrait.GraveHarvest:
                    return RaiseFallen(own, other, amount, toHand: false);
                case RoundTrait.RekindledForge:
                    bool rekindled = own.AbilityUsed;
                    own.AbilityUsed = false;
                    bool drew = TakeCards(own, own.deck, ForgeDraw, null);
                    return ChangeSoldiers(own.hand, amount) || drew || rekindled;
                case RoundTrait.WitheringCurse:
                    return ChangeSoldiers(other.hand, -amount);
                case RoundTrait.Avalanche:
                    other.SetEndlessWeather(Weather.Blizzard);
                    BuryCards(other, amount, random);
                    return true;
                default:
                    throw new ArgumentOutOfRangeException(nameof(trait), trait, null);
            }
        }

        static bool TakeCards(MatchSide own, List<Card> source, int count, Random random)
        {
            int taken = Math.Min(count, source.Count);
            for (int i = 0; i < taken; i++)
            {
                int index = random?.Next(source.Count) ?? source.Count - 1;
                Card card = source[index];
                source.RemoveAt(index);
                card.Owner = own.Side;
                own.hand.Add(card);
            }
            return taken > 0;
        }

        static void BuryCards(MatchSide side, int count, Random random)
        {
            for (; count > 0 && side.hand.Count > 0; count--)
            {
                int index = random.Next(side.hand.Count);
                Card buried = side.hand[index];
                side.hand.RemoveAt(index);
                side.Bury(buried);
            }
        }

        static bool RaiseFallen(MatchSide own, MatchSide grave, int count, bool toHand)
        {
            bool raised = false;
            for (; count > 0 && grave.StrongestFallen() is Card fallen; count--)
            {
                raised = true;
                grave.discard.Remove(fallen);
                fallen.Owner = own.Side;
                if (toHand)
                    own.hand.Add(fallen);
                else
                    own.Place(fallen);
            }
            return raised;
        }

        static bool ChangeSoldiers(List<Card> hand, int change)
        {
            bool changed = false;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Kind != CardKind.Soldier)
                    continue;

                int strength = Math.Max(WeakestPower, hand[i].Strength + change);
                changed |= strength != hand[i].Strength;
                hand[i].Strength = strength;
            }
            return changed;
        }
    }
}
