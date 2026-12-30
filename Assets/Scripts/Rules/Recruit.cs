using System;

namespace Vaelthorn.Rules
{
    /// <summary>
    /// Easy. Spins a wheel on which every move is as wide as the points it brings this turn.
    /// Never saves cards for the next round, and spends even more of them to win a round by far.
    /// </summary>
    sealed class Recruit : RivalBrain
    {
        const int ProudLead = 22;
        const int ShowyLead = 12;
        const int Curiosity = 2;

        readonly Random random;
        Move picked;
        int wheel;

        public Recruit(int seed) => random = new Random(seed);

        public override Move Choose(Match match)
        {
            MatchSide own = match[match.Active];
            MatchSide other = match[match.Active.Other()];
            int lead = own.Total - other.Total;
            if (other.Passed ? lead >= ShowyLead : lead >= ProudLead && own.Lives > 1)
                return Move.Pass;
            if (other.Passed && Appraisal.StrongestFighter(own, other) is Card strongest)
                return Move.Play(strongest);

            picked = Move.Pass;
            wheel = 0;
            for (int i = 0; i < own.Hand.Count; i++)
                if (own.Hand[i].IsUnit)
                    Offer(Move.Play(own.Hand[i]), Curiosity + PointsFrom(own.Hand[i], own, other));

            Offer(Appraisal.BestWeather(own, other, out int weatherGain), weatherGain);
            Offer(Appraisal.BestDecoy(own, out int decoyGain), decoyGain);
            Offer(Appraisal.BestAbility(match, own, other, out int abilityGain), abilityGain);
            return picked;
        }

        void Offer(Move move, int width)
        {
            if (width <= 0)
                return;

            wheel += width;
            if (random.Next(wheel) < width)
                picked = move;
        }

        static int PointsFrom(Card card, MatchSide own, MatchSide other) =>
            card.Kind == CardKind.Spy ? 0 : Math.Max(0, Appraisal.Gain(card, own, other));
    }
}
