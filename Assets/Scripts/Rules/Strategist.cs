using System;

namespace Vaelthorn.Rules
{
    /// <summary>
    /// Hard. Plays each of its options to the end of the match on a copy, again and again, and keeps the one that
    /// wins most often. Before every try the cards it cannot see are dealt anew, so it plans without peeking.
    /// All options meet the same deals, so luck does not decide between them.
    /// </summary>
    sealed class Strategist : RivalBrain
    {
        const int Playouts = 400;
        const int Capacity = 128;

        readonly Random random;
        readonly int playouts;
        readonly Move[] options = new Move[Capacity];
        readonly float[] wins = new float[Capacity];
        Match known;
        MatchCopy world;
        MatchCopy trial;
        int count;
        int current;
        int stages;
        int worldsLeft;

        public Strategist(int seed, int playouts = Playouts)
        {
            random = new Random(seed);
            this.playouts = playouts;
        }

        public override bool Think(Match match)
        {
            if (count == 0)
                Prepare(match);
            if (count > 1)
                PlayOut(match);
            return count > 1;
        }

        public override Move Choose(Match match)
        {
            while (Think(match)) { }
            count = 0;
            return options[0];
        }

        void Prepare(Match match)
        {
            if (known != match)
            {
                known = match;
                world = new MatchCopy(match, random.Next());
                trial = new MatchCopy(match, random.Next());
            }

            ListOptions(match);
            Array.Clear(wins, 0, count);
            current = 0;
            stages = 0;
            for (int left = count; left > 1; left = (left + 1) / 2)
                stages++;
            if (stages > 0)
                worldsLeft = WorldsPerStage();
        }

        void PlayOut(Match match)
        {
            if (current == 0)
            {
                world.Reset(match);
                world.Match.ShuffleHidden(match.Active);
            }

            trial.Reset(world.Match);
            trial.Match.Apply(trial.Translate(options[current]));
            wins[current] += Finish(trial.Match, match.Active);
            if (++current < count)
                return;

            current = 0;
            if (--worldsLeft > 0)
                return;

            SortByWins();
            count = (count + 1) / 2;
            worldsLeft = WorldsPerStage();
        }

        int WorldsPerStage() => Math.Max(1, playouts / (stages * count));

        static float Finish(Match match, Side own)
        {
            while (match.Phase != MatchPhase.Finished)
            {
                if (match.Phase == MatchPhase.RoundOver)
                    match.StartNextRound();
                else if (match.Phase == MatchPhase.Aftermath)
                    match.ApplyNextTrait(out _, out _);
                else
                    match.Apply(Tactician.Decide(match));
            }
            return match.Winner == null ? 0.5f : match.Winner == own ? 1f : 0f;
        }

        void SortByWins()
        {
            for (int i = 1; i < count; i++)
            {
                Move option = options[i];
                float won = wins[i];
                int at = i;
                for (; at > 0 && wins[at - 1] < won; at--)
                {
                    options[at] = options[at - 1];
                    wins[at] = wins[at - 1];
                }
                options[at] = option;
                wins[at] = won;
            }
        }

        void ListOptions(Match match)
        {
            MatchSide own = match[match.Active];
            count = 0;
            Add(Tactician.Decide(match));
            Add(Move.Pass);
            for (int i = 0; i < own.Hand.Count; i++)
                if (!own.Hand[i].IsDecoy)
                    Add(Move.Play(own.Hand[i]));

            Card decoy = Appraisal.FindInHand(own, CardKind.Decoy);
            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                AddTargets(match, own, (Row)r, decoy);
                AddTargets(match, match[match.Active.Other()], (Row)r, null);
                if (match.IsAbilityTarget(match.Active, (Row)r))
                    Add(Move.UseAbilityOn((Row)r));
            }
            if (match.IsLegal(Move.UseAbility))
                Add(Move.UseAbility);
        }

        void AddTargets(Match match, MatchSide side, Row row, Card decoy)
        {
            for (int i = 0; i < side.Units(row).Count; i++)
            {
                Card unit = side.Units(row)[i];
                if (decoy != null && unit.IsTroop)
                    Add(Move.Play(decoy, unit));
                if (match.IsAbilityTarget(match.Active, unit))
                    Add(Move.UseAbilityOn(unit));
            }
        }

        void Add(Move option)
        {
            if (count == Capacity || count > 0 && option.Equals(options[0]))
                return;

            options[count++] = option;
        }
    }
}
