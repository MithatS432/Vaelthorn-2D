using System;

namespace Vaelthorn.Rules
{
    public enum KingAbility
    {
        ImperialBanner,
        ExecutionersOrder,
        TacticalRetreat,
        VerdantBlessing,
        SecretPaths,
        ArrowStorm,
        RuneforgedSteel,
        ShieldWall,
        ThunderBarrage,
        RaiseTheFallen,
        CreepingPlague,
        WhisperedTreason
    }

    public enum AbilityTarget { None, Row, Unit }

    public static class AbilityRules
    {
        const int WeakestPower = 1;

        public static int Amount(this KingAbility ability) => ability switch
        {
            KingAbility.ImperialBanner => 3,
            KingAbility.TacticalRetreat => 2,
            KingAbility.VerdantBlessing => 2,
            KingAbility.SecretPaths => 1,
            KingAbility.ArrowStorm => 3,
            KingAbility.RuneforgedSteel => 8,
            KingAbility.ShieldWall => 8,
            KingAbility.ThunderBarrage => 5,
            KingAbility.RaiseTheFallen => 0,
            KingAbility.CreepingPlague => 3,
            KingAbility.WhisperedTreason => 4,
            _ => 0
        };

        public static AbilityTarget Target(this KingAbility ability) => ability switch
        {
            KingAbility.ImperialBanner => AbilityTarget.Row,
            KingAbility.CreepingPlague => AbilityTarget.Row,
            KingAbility.ExecutionersOrder => AbilityTarget.Unit,
            KingAbility.TacticalRetreat => AbilityTarget.Unit,
            KingAbility.RuneforgedSteel => AbilityTarget.Unit,
            KingAbility.WhisperedTreason => AbilityTarget.Unit,
            _ => AbilityTarget.None
        };

        public static bool AimsAtRival(this KingAbility ability) => ability switch
        {
            KingAbility.ExecutionersOrder => true,
            KingAbility.ArrowStorm => true,
            KingAbility.ThunderBarrage => true,
            KingAbility.CreepingPlague => true,
            KingAbility.WhisperedTreason => true,
            _ => false
        };

        internal static bool CanUse(MatchSide own, MatchSide other) => own.Ability switch
        {
            KingAbility.SecretPaths => own.deck.Count > 0,
            KingAbility.RaiseTheFallen => own.StrongestFallen() != null,
            _ => Reaches(own, other, Row.Melee) || Reaches(own, other, Row.Ranged) || Reaches(own, other, Row.Siege)
        };

        internal static bool Reaches(MatchSide own, MatchSide other, Row row)
        {
            MatchSide side = own.Ability.AimsAtRival() ? other : own;
            for (int i = 0; i < side.RowList(row).Count; i++)
                if (Affects(own.Ability, side, side.RowList(row)[i]))
                    return true;
            return false;
        }

        internal static bool Affects(KingAbility ability, MatchSide side, Card unit)
        {
            if (!unit.IsTroop || ability.AimsAtRival() && !unit.Exposed)
                return false;

            return ability switch
            {
                KingAbility.SecretPaths => false,
                KingAbility.RaiseTheFallen => false,
                KingAbility.TacticalRetreat => true,
                KingAbility.ExecutionersOrder => unit.Power == side.StrongestExposed().Power,
                KingAbility.WhisperedTreason => unit.Power <= ability.Amount(),
                KingAbility.ThunderBarrage => unit == side.StrongestExposedIn(unit.Row) && VisibleChange(ability, unit) != 0,
                _ => VisibleChange(ability, unit) != 0
            };
        }

        internal static int PowerChange(KingAbility ability, Card unit) => ability switch
        {
            KingAbility.ImperialBanner => ability.Amount(),
            KingAbility.VerdantBlessing => ability.Amount(),
            KingAbility.RuneforgedSteel => ability.Amount(),
            KingAbility.ShieldWall => Math.Max(0, unit.StrengthFor(ability.Amount()) - unit.Strength),
            KingAbility.ArrowStorm => -Loss(ability, unit),
            KingAbility.ThunderBarrage => -Loss(ability, unit),
            KingAbility.CreepingPlague => -Loss(ability, unit),
            _ => 0
        };

        internal static int Swing(KingAbility ability, MatchSide side, Card unit) => ability switch
        {
            KingAbility.ExecutionersOrder => side.LossOf(unit),
            KingAbility.WhisperedTreason => side.LossOf(unit) + unit.Power,
            KingAbility.TacticalRetreat => -side.LossOf(unit),
            _ => Math.Abs(VisibleChange(ability, unit))
        };

        static int VisibleChange(KingAbility ability, Card unit) =>
            unit.VisibleChange(PowerChange(ability, unit));

        static int Loss(KingAbility ability, Card unit) => Math.Min(ability.Amount(), unit.Strength - WeakestPower);
    }
}
