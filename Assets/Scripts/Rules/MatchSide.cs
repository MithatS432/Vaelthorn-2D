using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    public enum Side { Player, Rival }

    public sealed class MatchSide
    {
        public const int RowCount = 3;

        internal const int Capacity = 80;

        readonly List<Card>[] rows = new List<Card>[RowCount];
        readonly Weather[] skies = new Weather[RowCount];
        Weather endlessWeather;

        internal readonly List<Card> deck = new(Capacity);
        internal readonly List<Card> hand = new(Capacity);
        internal readonly List<Card> discard = new(Capacity);

        public Side Side { get; }
        public KingAbility Ability { get; }
        public RoundTrait Victory { get; }
        public RoundTrait Defeat { get; }
        public bool AbilityUsed { get; internal set; }
        public int Lives { get; internal set; }
        public bool Passed { get; internal set; }

        public IReadOnlyList<Card> Deck => deck;
        public IReadOnlyList<Card> Hand => hand;
        public IReadOnlyList<Card> Discard => discard;

        public int Total => RowScore(Row.Melee) + RowScore(Row.Ranged) + RowScore(Row.Siege);

        internal MatchSide(Side side, Army army, int lives)
        {
            Side = side;
            Ability = army.Ability;
            Victory = army.Victory;
            Defeat = army.Defeat;
            Lives = lives;
            for (int i = 0; i < RowCount; i++)
                rows[i] = new List<Card>(Capacity);
        }

        internal MatchSide(MatchSide source)
            : this(source.Side, new Army(null, source.Ability, source.Victory, source.Defeat), source.Lives) { }

        public IReadOnlyList<Card> Units(Row row) => rows[(int)row];

        public Weather WeatherOver(Row row) => skies[(int)row];

        public int RowScore(Row row)
        {
            List<Card> units = rows[(int)row];
            int score = 0;
            for (int i = 0; i < units.Count; i++)
                score += units[i].Power;
            return score;
        }

        internal void CopyFrom(MatchSide source, MatchCopy copy)
        {
            AbilityUsed = source.AbilityUsed;
            Lives = source.Lives;
            Passed = source.Passed;
            endlessWeather = source.endlessWeather;
            copy.Copy(source.deck, deck);
            copy.Copy(source.hand, hand);
            copy.Copy(source.discard, discard);
            for (int i = 0; i < RowCount; i++)
            {
                skies[i] = source.skies[i];
                copy.Copy(source.rows[i], rows[i]);
            }
        }

        internal int GainFrom(Card card)
        {
            List<Card> units = rows[(int)card.Row];
            int before = RowScore(card.Row);
            units.Add(card);
            Settle(card.Row);
            int gain = RowScore(card.Row) - before;
            units.RemoveAt(units.Count - 1);
            card.LeaveField();
            Settle(card.Row);
            return gain;
        }

        internal int LossOf(Card unit)
        {
            int loss = unit.Power;
            if (!unit.Paired)
                return loss;

            List<Card> units = rows[(int)unit.Row];
            Card partner = null;
            int partners = 0;
            for (int i = 0; i < units.Count; i++)
            {
                if (!units[i].IsPartnerOf(unit))
                    continue;

                partner = units[i];
                partners++;
            }
            return partners == 1 ? loss + partner.Power / 2 : loss;
        }

        public Card FindSpy()
        {
            for (int r = 0; r < RowCount; r++)
                for (int i = 0; i < rows[r].Count; i++)
                    if (rows[r][i].Kind == CardKind.Spy)
                        return rows[r][i];
            return null;
        }

        public Card StrongestTroop() => Pick(strongest: true, exposedOnly: false);

        internal Card StrongestTroopIn(Row row) => PickIn(row, strongest: true, exposedOnly: false);

        internal Card StrongestExposed() => Pick(strongest: true, exposedOnly: true);

        internal Card StrongestExposedIn(Row row) => PickIn(row, strongest: true, exposedOnly: true);

        internal Card WeakestTroop() => Pick(strongest: false, exposedOnly: false);

        internal Card WeakestTroopIn(Row row) => PickIn(row, strongest: false, exposedOnly: false);

        internal Card WeakestExposedIn(Row row) => PickIn(row, strongest: false, exposedOnly: true);

        internal Card StrongestFallen(int powerLimit = int.MaxValue)
        {
            Card strongest = null;
            for (int i = 0; i < discard.Count; i++)
                if (discard[i].Kind == CardKind.Soldier && discard[i].BasePower <= powerLimit)
                    strongest = Better(strongest, discard[i], strongest: true);
            return strongest;
        }

        internal List<Card> RowList(Row row) => rows[(int)row];

        internal void Place(Card unit)
        {
            rows[(int)unit.Row].Add(unit);
            Settle(unit.Row);
        }

        internal void Remove(Card unit)
        {
            rows[(int)unit.Row].Remove(unit);
            unit.LeaveField();
            Settle(unit.Row);
        }

        internal void Swap(Card unit, Card decoy)
        {
            List<Card> units = rows[(int)unit.Row];
            decoy.Row = unit.Row;
            units[units.IndexOf(unit)] = decoy;
            unit.LeaveField();
            Settle(unit.Row);
        }

        internal void Bury(Card card)
        {
            card.LeaveField();
            card.Strength = card.BasePower;
            discard.Add(card);
        }

        internal void Settle(Row row)
        {
            List<Card> units = rows[(int)row];
            Weather sky = IsWalled(row) ? Weather.None : skies[(int)row];
            int support = 0;
            for (int i = 0; i < units.Count; i++)
                if (units[i].Skill == HeroSkill.RallyingOath)
                    support += units[i].Skill.Amount();

            for (int i = 0; i < units.Count; i++)
            {
                units[i].Sky = sky;
                units[i].Support = support;
                units[i].Paired = HasPartner(units, units[i]);
            }
        }

        internal bool IsWalled(Row row)
        {
            List<Card> units = rows[(int)row];
            for (int i = 0; i < units.Count; i++)
                if (units[i].Skill == HeroSkill.LivingWall)
                    return true;
            return false;
        }

        internal void SetEndlessWeather(Weather weather)
        {
            endlessWeather = weather;
            if (weather.CoveredRow() is Row row)
                SetWeather(row, weather);
        }

        internal void ClearWeather(bool endlessToo)
        {
            for (int r = 0; r < RowCount; r++)
                SetWeather((Row)r, Weather.None);
            SetEndlessWeather(endlessToo ? Weather.None : endlessWeather);
        }

        internal void SetWeather(Row row, Weather weather)
        {
            skies[(int)row] = weather;
            Settle(row);
        }

        Card Pick(bool strongest, bool exposedOnly)
        {
            Card best = null;
            for (int r = 0; r < RowCount; r++)
                best = Better(best, PickIn((Row)r, strongest, exposedOnly), strongest);
            return best;
        }

        Card PickIn(Row row, bool strongest, bool exposedOnly)
        {
            Card best = null;
            List<Card> units = rows[(int)row];
            for (int i = 0; i < units.Count; i++)
                if (exposedOnly ? units[i].Exposed : units[i].IsTroop)
                    best = Better(best, units[i], strongest);
            return best;
        }

        static Card Better(Card first, Card second, bool strongest)
        {
            if (first == null || second == null)
                return first ?? second;
            return (strongest ? second.Power > first.Power : second.Power < first.Power) ? second : first;
        }

        static bool HasPartner(List<Card> units, Card unit)
        {
            for (int i = 0; i < units.Count; i++)
                if (units[i].IsPartnerOf(unit))
                    return true;
            return false;
        }
    }
}
