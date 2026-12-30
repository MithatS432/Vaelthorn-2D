using System;

namespace Vaelthorn.Rules
{
    public enum Weather { None, Blizzard, Ashfall, Quagmire, Thunderstorm, DawnSignal }

    public static class WeatherRules
    {
        const int WeakestPower = 1;

        public static int Amount(this Weather weather) => weather switch
        {
            Weather.Blizzard => 1,
            Weather.Ashfall => 3,
            Weather.Quagmire => 3,
            Weather.DawnSignal => 2,
            _ => 0
        };

        public static Row? CoveredRow(this Weather weather) => weather switch
        {
            Weather.Blizzard => Row.Melee,
            Weather.Ashfall => Row.Ranged,
            Weather.Quagmire => Row.Siege,
            _ => null
        };

        internal static int Weaken(this Weather weather, int power) => weather switch
        {
            Weather.Blizzard => Math.Min(power, weather.Amount()),
            Weather.Quagmire => Math.Min(power, weather.Amount()),
            Weather.Ashfall => Math.Max(WeakestPower, power - weather.Amount()),
            _ => power
        };
    }
}
