using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    public enum HeroSkill
    {
        None,
        RallyingOath,
        SwornGuard,
        BattleOrders,
        SiegeDrill,
        CallOfTheGrove,
        LivingWall,
        SilentArrow,
        DeepRoots,
        RuneMark,
        Frostbite,
        Masterwork,
        Stonefist,
        LastRites,
        LifeDrain,
        GraveToll,
        HollowCrown
    }

    public static class HeroRules
    {
        const int WeakestPower = 1;

        public static int Amount(this HeroSkill skill) => skill switch
        {
            HeroSkill.RallyingOath => 1,
            HeroSkill.BattleOrders => 2,
            HeroSkill.SiegeDrill => 3,
            HeroSkill.CallOfTheGrove => 5,
            HeroSkill.SilentArrow => 5,
            HeroSkill.RuneMark => 8,
            HeroSkill.Frostbite => 2,
            HeroSkill.Masterwork => 1,
            HeroSkill.LastRites => 5,
            HeroSkill.LifeDrain => 3,
            HeroSkill.GraveToll => 5,
            _ => 0
        };

        internal static void Arrive(Card hero, MatchSide own, MatchSide other)
        {
            Card target = Target(hero, own, other);
            switch (hero.Skill)
            {
                case HeroSkill.SwornGuard:
                    if (target != null)
                        target.Guarded = true;
                    break;
                case HeroSkill.DeepRoots:
                    if (target != null)
                        target.Rooted = true;
                    break;
                case HeroSkill.BattleOrders:
                    for (int r = 0; r < MatchSide.RowCount; r++)
                        Change(hero.Skill, own.WeakestTroopIn((Row)r));
                    break;
                case HeroSkill.Frostbite:
                    ChangeRow(hero.Skill, other, hero.Row);
                    break;
                case HeroSkill.HollowCrown:
                    for (int r = 0; r < MatchSide.RowCount; r++)
                        ChangeRow(hero.Skill, other, (Row)r);
                    break;
                case HeroSkill.Masterwork:
                    foreach (Card card in own.hand)
                        if (card.Kind == CardKind.Soldier)
                            card.Strength += hero.Skill.Amount();
                    break;
                case HeroSkill.CallOfTheGrove:
                    Summon(own, own.deck, target);
                    break;
                case HeroSkill.LastRites:
                    Summon(own, own.discard, target);
                    break;
                case HeroSkill.Stonefist:
                    if (target == null)
                        break;
                    other.Remove(target);
                    (target.Owner == own.Side ? own : other).Bury(target);
                    break;
                case HeroSkill.LifeDrain:
                    hero.Strength -= Change(hero.Skill, target);
                    break;
                case HeroSkill.GraveToll:
                    hero.Strength += Toll(own);
                    break;
                default:
                    Change(hero.Skill, target);
                    break;
            }
        }

        internal static int Swing(Card hero, MatchSide own, MatchSide other)
        {
            Card target = Target(hero, own, other);
            switch (hero.Skill)
            {
                case HeroSkill.BattleOrders:
                    int raised = 0;
                    for (int r = 0; r < MatchSide.RowCount; r++)
                        raised += VisibleChange(hero.Skill, own.WeakestTroopIn((Row)r));
                    return raised;
                case HeroSkill.Frostbite:
                    return -VisibleChange(hero.Skill, other, hero.Row);
                case HeroSkill.HollowCrown:
                    int stripped = 0;
                    for (int r = 0; r < MatchSide.RowCount; r++)
                        stripped -= VisibleChange(hero.Skill, other, (Row)r);
                    return stripped;
                case HeroSkill.CallOfTheGrove:
                    return target == null ? 0 : hero.Skill.Amount() - 1;
                case HeroSkill.LastRites:
                    return target?.BasePower ?? 0;
                case HeroSkill.Stonefist:
                    return target == null ? 0 : other.LossOf(target);
                case HeroSkill.LifeDrain:
                    return -VisibleChange(hero.Skill, target) - StrengthChange(hero.Skill, target);
                case HeroSkill.GraveToll:
                    return Toll(own);
                default:
                    return Math.Abs(VisibleChange(hero.Skill, target));
            }
        }

        internal static int Promise(Card hero, MatchSide own, MatchSide other, bool lastRound)
        {
            Card target = Target(hero, own, other);
            return hero.Skill switch
            {
                HeroSkill.SwornGuard => (target?.Power ?? 0) / 2,
                HeroSkill.DeepRoots => lastRound ? 0 : (target?.BasePower ?? 0) / 2,
                HeroSkill.Masterwork => CountSoldiers(own.hand) * hero.Skill.Amount(),
                _ => 0
            };
        }

        static Card Target(Card hero, MatchSide own, MatchSide other) => hero.Skill switch
        {
            HeroSkill.SwornGuard => own.StrongestTroopIn(hero.Row),
            HeroSkill.SiegeDrill => own.StrongestTroopIn(hero.Row),
            HeroSkill.DeepRoots => own.StrongestTroopIn(hero.Row),
            HeroSkill.RuneMark => own.WeakestTroop(),
            HeroSkill.SilentArrow => other.StrongestExposed(),
            HeroSkill.LifeDrain => other.StrongestExposed(),
            HeroSkill.Stonefist => other.WeakestExposedIn(hero.Row),
            HeroSkill.CallOfTheGrove => LastSoldier(own.deck, hero.Skill.Amount()),
            HeroSkill.LastRites => own.StrongestFallen(hero.Skill.Amount()),
            _ => null
        };

        static int StrengthChange(HeroSkill skill, Card unit)
        {
            if (unit == null)
                return 0;

            return skill switch
            {
                HeroSkill.BattleOrders => skill.Amount(),
                HeroSkill.SiegeDrill => skill.Amount(),
                HeroSkill.RuneMark => Math.Max(0, unit.StrengthFor(skill.Amount()) - unit.Strength),
                HeroSkill.SilentArrow => -Loss(skill, unit),
                HeroSkill.LifeDrain => -Loss(skill, unit),
                HeroSkill.Frostbite => -Loss(skill, unit),
                HeroSkill.HollowCrown => Math.Min(0, unit.BasePower - unit.Strength),
                _ => 0
            };
        }

        static int Loss(HeroSkill skill, Card unit) => Math.Min(skill.Amount(), unit.Strength - WeakestPower);

        static int Change(HeroSkill skill, Card unit)
        {
            int change = StrengthChange(skill, unit);
            if (change != 0)
                unit.Strength += change;
            return change;
        }

        static void ChangeRow(HeroSkill skill, MatchSide side, Row row)
        {
            foreach (Card unit in side.RowList(row))
                if (unit.Exposed)
                    Change(skill, unit);
        }

        static int VisibleChange(HeroSkill skill, Card unit) =>
            unit?.VisibleChange(StrengthChange(skill, unit)) ?? 0;

        static int VisibleChange(HeroSkill skill, MatchSide side, Row row)
        {
            int change = 0;
            foreach (Card unit in side.RowList(row))
                if (unit.Exposed)
                    change += VisibleChange(skill, unit);
            return change;
        }

        static void Summon(MatchSide own, List<Card> source, Card soldier)
        {
            if (soldier == null)
                return;

            source.Remove(soldier);
            own.Place(soldier);
        }

        static Card LastSoldier(List<Card> deck, int powerLimit)
        {
            for (int i = deck.Count - 1; i >= 0; i--)
                if (deck[i].Kind == CardKind.Soldier && deck[i].BasePower <= powerLimit)
                    return deck[i];
            return null;
        }

        static int Toll(MatchSide own) => Math.Min(HeroSkill.GraveToll.Amount(), CountSoldiers(own.discard));

        static int CountSoldiers(List<Card> cards)
        {
            int count = 0;
            for (int i = 0; i < cards.Count; i++)
                if (cards[i].Kind == CardKind.Soldier)
                    count++;
            return count;
        }
    }
}
