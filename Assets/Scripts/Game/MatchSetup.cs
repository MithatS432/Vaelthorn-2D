using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    public static class MatchSetup
    {
        public static KingdomData PlayerKingdom { get; private set; }
        public static KingdomData RivalKingdom { get; private set; }
        public static Difficulty Difficulty { get; private set; }

        public static void Set(KingdomData player, KingdomData rival, Difficulty difficulty)
        {
            PlayerKingdom = player;
            RivalKingdom = rival;
            Difficulty = difficulty;
        }
    }
}
