using UnityEngine;

namespace Vaelthorn.Game
{
    public readonly struct CardFace
    {
        public string Name { get; }
        public Sprite Art { get; }
        public WeatherData Weather { get; }
        public string Skill { get; }
        public string Partner { get; }
        public string Quote { get; }

        public CardFace(CardData unit, string partner)
        {
            Name = unit.Name;
            Art = unit.Art;
            Weather = null;
            Skill = unit.SkillText;
            Partner = partner;
            Quote = unit.Quote;
        }

        public CardFace(WeatherData weather)
        {
            Name = weather.DisplayName;
            Art = weather.Art;
            Weather = weather;
            Skill = null;
            Partner = null;
            Quote = null;
        }
    }
}
