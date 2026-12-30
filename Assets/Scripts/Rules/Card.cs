namespace Vaelthorn.Rules
{
    public enum Row { Melee, Ranged, Siege }

    public enum CardKind { Soldier, Hero, Spy, Weather, Decoy }

    public sealed class Card
    {
        const int PairFactor = 2;

        public int Id { get; }
        public CardKind Kind { get; }
        public Weather Weather { get; }
        public HeroSkill Skill { get; }
        public Row Row { get; internal set; }
        public int BasePower { get; }
        public int Pair { get; }
        public bool CallsSupport { get; }
        public Side Owner { get; internal set; }
        public bool Paired { get; internal set; }
        public bool Guarded { get; internal set; }
        public bool Rooted { get; internal set; }

        internal int Strength { get; set; }
        internal int Support { get; set; }
        internal Weather Sky { get; set; }

        public int Power => PowerWith(Strength);
        public bool IsHero => Kind == CardKind.Hero;
        public bool IsWeather => Kind == CardKind.Weather;
        public bool IsDecoy => Kind == CardKind.Decoy;
        public bool IsTroop => Kind is CardKind.Soldier or CardKind.Spy;
        public bool IsUnit => IsTroop || IsHero;

        internal bool Exposed => IsTroop && !Guarded;

        int Factor => Paired ? PairFactor : 1;

        public Card(int id, CardKind kind, Row row, int power, Side owner, int pair = 0,
            HeroSkill skill = HeroSkill.None, bool callsSupport = false)
        {
            Id = id;
            Kind = kind;
            Row = row;
            BasePower = power;
            Strength = power;
            Owner = owner;
            Pair = pair;
            Skill = skill;
            CallsSupport = callsSupport;
        }

        public Card(int id, Weather weather, Side owner)
        {
            Id = id;
            Kind = CardKind.Weather;
            Weather = weather;
            Row = weather.CoveredRow() ?? default;
            Owner = owner;
        }

        internal Card(Card source)
        {
            Id = source.Id;
            Kind = source.Kind;
            Weather = source.Weather;
            Skill = source.Skill;
            BasePower = source.BasePower;
            Pair = source.Pair;
            CallsSupport = source.CallsSupport;
        }

        public bool IsPartnerOf(Card other) => Pair != 0 && Pair == other.Pair && this != other;

        internal int PowerWith(int strength) => PowerUnder(Sky, strength);

        internal int PowerUnder(Weather sky) => PowerUnder(sky, Strength);

        internal int PowerUnder(Weather sky, int strength)
        {
            if (!IsTroop)
                return strength;

            int weathered = Guarded ? strength : sky.Weaken(strength);
            return (weathered + Support) * Factor;
        }

        internal int VisibleChange(int change) => PowerWith(Strength + change) - Power;

        internal int StrengthFor(int power) => (power + Factor - 1) / Factor - Support;

        internal void CopyState(Card source)
        {
            Row = source.Row;
            Owner = source.Owner;
            Paired = source.Paired;
            Guarded = source.Guarded;
            Rooted = source.Rooted;
            Strength = source.Strength;
            Support = source.Support;
            Sky = source.Sky;
        }

        internal void LeaveField()
        {
            Sky = Weather.None;
            Support = 0;
            Paired = false;
            Guarded = false;
            Rooted = false;
        }
    }
}
