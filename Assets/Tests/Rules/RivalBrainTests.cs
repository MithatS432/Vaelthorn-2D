using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vaelthorn.Rules.Tests
{
    public sealed class RivalBrainTests
    {
        const int Matches = 1500;
        const int LookAheadMatches = 24;
        const int MoveLimit = 200;

        static readonly KingAbility[] Abilities = (KingAbility[])Enum.GetValues(typeof(KingAbility));

        [Test]
        public void Medium_BeatsEasy()
        {
            Assert.That(WinRate(Difficulty.Medium, null, Difficulty.Easy, null, Matches), Is.GreaterThan(0.6f));
        }

        [Test]
        public void Hard_BeatsMedium()
        {
            Assert.That(WinRate(Difficulty.Hard, null, Difficulty.Medium, null, LookAheadMatches), Is.GreaterThan(0.6f));
        }

        [Test]
        public void NoAbility_BeatsTheOthers([Values] KingAbility ability)
        {
            float easy = WinRate(Difficulty.Easy, ability, Difficulty.Easy, null, Matches);
            float medium = WinRate(Difficulty.Medium, ability, Difficulty.Medium, null, Matches);
            TestContext.WriteLine($"{ability}: Easy {easy:P0}, Medium {medium:P0}");

            Assert.That((easy + medium) / 2f, Is.InRange(0.42f, 0.58f));
        }

        [Test]
        public void Easy_NeverHurtsItselfWithWeather()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                Match match = NewMatch(seed, Abilities[seed % Abilities.Length], KingAbility.ArrowStorm);
                RivalBrain brain = RivalBrain.Create(Difficulty.Easy, seed);
                RunToTheEnd(match, () =>
                {
                    Move move = brain.Choose(match);
                    Side side = match.Active;
                    int before = Lead(match, side);
                    match.Apply(move);
                    if (move.Kind == MoveKind.PlayCard && move.Card.IsWeather)
                        Assert.That(Lead(match, side), Is.GreaterThan(before));
                });
            }
        }

        [Test]
        public void Hard_ThinksWithoutTouchingTheMatch()
        {
            Match match = NewMatch(5, KingAbility.SecretPaths, KingAbility.RaiseTheFallen);
            var brain = RivalBrain.Create(Difficulty.Hard, 5);
            for (int turn = 0; turn < 8 && match.Phase == MatchPhase.Playing; turn++)
            {
                string before = Describe(match);
                while (brain.Think(match)) { }
                Move move = brain.Choose(match);

                Assert.That(Describe(match), Is.EqualTo(before));
                Assert.That(match.IsLegal(move));
                match.Apply(move);
            }
        }

        [Test]
        public void Choice_DoesNotDependOnHiddenCards([Values] Difficulty difficulty)
        {
            for (int seed = 0; seed < 6; seed++)
            {
                Match first = NewMatch(seed, KingAbility.ImperialBanner, KingAbility.ArrowStorm);
                Match second = NewMatch(seed, KingAbility.ImperialBanner, KingAbility.ArrowStorm);
                HideOtherwise(second);

                Assert.That(Describe(second), Is.Not.EqualTo(Describe(first)));
                Move open = RivalBrain.Create(difficulty, seed).Choose(first);
                Move hidden = RivalBrain.Create(difficulty, seed).Choose(second);
                Assert.That(Name(hidden), Is.EqualTo(Name(open)));
            }
        }

        [Test]
        public void Turns_DoNotAllocate([Values] Difficulty difficulty)
        {
            Match match = NewMatch(3, KingAbility.ImperialBanner, KingAbility.ExecutionersOrder);
            var brain = RivalBrain.Create(difficulty, 3);
            match.Apply(brain.Choose(match));

            Assert.That(() =>
            {
                for (int i = 0; i < 6 && match.Phase == MatchPhase.Playing; i++)
                    match.Apply(brain.Choose(match));
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void DecoyAndSupport_DoNotAllocate()
        {
            for (int seed = 0; seed < 400; seed++)
            {
                Match match = NewMatch(seed, KingAbility.ImperialBanner, KingAbility.ExecutionersOrder);
                Card caller = Find(match, card => card.CallsSupport);
                Card decoy = Find(match, card => card.Kind == CardKind.Decoy);
                if (caller == null || decoy == null)
                    continue;

                match.Apply(Move.Pass);
                Assert.That(() =>
                {
                    match.Apply(Move.Play(caller));
                    match.Apply(Move.Play(decoy, caller));
                    match.Apply(Move.Play(caller));
                }, Is.Not.AllocatingGCMemory());
                return;
            }
            Assert.Fail("No opening hand held both cards.");
        }

        static Card Find(Match match, Predicate<Card> wanted)
        {
            foreach (Card card in match[match.Active.Other()].Hand)
                if (wanted(card))
                    return card;
            return null;
        }

        static int Lead(Match match, Side side) => match[side].Total - match[side.Other()].Total;

        static string Name(Move move) => $"{move.Kind} {move.Card?.Id} {move.Target?.Id} {move.Row}";

        static string Describe(Match match) => $"{match.Active} {match.Round} {match.Phase} " +
            $"{Describe(match[Side.Player])} {Describe(match[Side.Rival])}";

        static string Describe(MatchSide side)
        {
            string rows = string.Empty;
            for (int r = 0; r < MatchSide.RowCount; r++)
                rows += $"|{side.WeatherOver((Row)r)}: {Describe(side.Units((Row)r))}";
            return $"{side.Lives} {side.Passed} {side.AbilityUsed} {Describe(side.Hand)}|{Describe(side.Deck)}" +
                $"|{Describe(side.Discard)}{rows}";
        }

        static string Describe(IReadOnlyList<Card> cards)
        {
            string text = string.Empty;
            foreach (Card card in cards)
                text += $"{card.Id}={card.Power} ";
            return text;
        }

        static void HideOtherwise(Match match)
        {
            var hand = (List<Card>)match[match.Active.Other()].Hand;
            var deck = (List<Card>)match[match.Active.Other()].Deck;
            for (int i = 0; i < hand.Count; i++)
                (hand[i], deck[i]) = (deck[i], hand[i]);
            ((List<Card>)match[match.Active].Deck).Reverse();
        }

        static float WinRate(Difficulty first, KingAbility? firstAbility, Difficulty second, KingAbility? secondAbility,
            int matches)
        {
            int won = 0;
            int decided = 0;
            for (int seed = 0; seed < matches; seed++)
            {
                KingAbility rotated = Abilities[seed % Abilities.Length];
                Side? winner = Play(seed, first, firstAbility ?? rotated, second, secondAbility ?? rotated);
                if (winner == null)
                    continue;

                decided++;
                if (winner == Side.Player)
                    won++;
            }
            return (float)won / decided;
        }

        static Side? Play(int seed, Difficulty player, KingAbility playerAbility, Difficulty rival,
            KingAbility rivalAbility)
        {
            Match match = NewMatch(seed, playerAbility, rivalAbility);
            RivalBrain playerBrain = RivalBrain.Create(player, seed);
            RivalBrain rivalBrain = RivalBrain.Create(rival, seed + 1);
            RunToTheEnd(match, () =>
                match.Apply((match.Active == Side.Player ? playerBrain : rivalBrain).Choose(match)));
            return match.Winner;
        }

        static void RunToTheEnd(Match match, Action takeTurn)
        {
            for (int moves = 0; match.Phase != MatchPhase.Finished; moves++)
            {
                Assert.That(moves, Is.LessThan(MoveLimit));
                if (match.Phase == MatchPhase.RoundOver)
                    match.StartNextRound();
                else if (match.Phase == MatchPhase.Aftermath)
                    match.ApplyNextTrait(out _, out _);
                else
                    takeTurn();
            }
        }

        static Match NewMatch(int seed, KingAbility player, KingAbility rival) =>
            new(TestDecks.Kingdom(Side.Player, player), TestDecks.Kingdom(Side.Rival, rival), seed);
    }
}
