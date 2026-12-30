using System;

namespace Vaelthorn.Rules
{
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>Plays the rival's side. It never looks at the player's hand or at the order of a deck.</summary>
    public abstract class RivalBrain
    {
        public static RivalBrain Create(Difficulty difficulty, int seed) => difficulty switch
        {
            Difficulty.Easy => new Recruit(seed),
            Difficulty.Medium => new Tactician(),
            Difficulty.Hard => new Strategist(seed),
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null)
        };

        /// <summary>Does one short step of thinking. Returns false once the move is settled.</summary>
        public virtual bool Think(Match match) => false;

        public abstract Move Choose(Match match);
    }
}
