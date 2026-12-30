using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Vaelthorn.Rules.Tests
{
    public sealed class MatchTests
    {
        const CardKind Soldier = CardKind.Soldier;
        const CardKind Hero = CardKind.Hero;
        const CardKind Spy = CardKind.Spy;
        const CardKind Sky = CardKind.Weather;
        const CardKind Decoy = CardKind.Decoy;

        [Test]
        public void BothSides_StartWithTenRandomCards()
        {
            Match first = NewMixedMatch(1);
            Match same = NewMixedMatch(1);
            Match other = NewMixedMatch(2);

            Assert.That(first[Side.Player].Hand.Count, Is.EqualTo(10));
            Assert.That(first[Side.Rival].Hand.Count, Is.EqualTo(10));
            Assert.That(first[Side.Player].Deck.Count, Is.EqualTo(28));
            Assert.That(HandIds(same), Is.EqualTo(HandIds(first)));
            Assert.That(HandIds(other), Is.Not.EqualTo(HandIds(first)));
        }

        [Test]
        public void Soldier_GoesToItsRow_AndTurnPasses()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 4) }, new[] { (Soldier, 3) });
            match.Apply(Move.Play(Card(match, Side.Player, 5)));

            Assert.That(match[Side.Player].RowScore(Row.Melee), Is.EqualTo(5));
            Assert.That(match.Active, Is.EqualTo(Side.Rival));
        }

        [Test]
        public void Spy_FightsForTheRival_AndDrawsTwoCards()
        {
            (CardKind, int)[] spies = Enumerable.Repeat((Spy, 2), 13).ToArray();
            Match match = Start(spies, new[] { (Soldier, 1) });
            match.Apply(Move.Play(match[Side.Player].Hand[0]));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(2));
            Assert.That(match[Side.Player].Total, Is.Zero);
            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(11));
            Assert.That(match[Side.Player].Deck.Count, Is.EqualTo(1));
        }

        [Test]
        public void Banner_StrengthensOneRow_ButNotHeroes()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 4), (Hero, 10), (Soldier, 1) },
                new[] { (Soldier, 1), (Soldier, 1), (Soldier, 1), (Soldier, 1) }, KingAbility.ImperialBanner);
            PlayAll(match, 5, 4, 10);
            match.Apply(Move.UseAbilityOn(Row.Melee));

            Assert.That(match[Side.Player].RowScore(Row.Melee), Is.EqualTo(19 + 2 * KingAbility.ImperialBanner.Amount()));
            Assert.That(match.CanUseAbility(Side.Player), Is.False);
        }

        [Test]
        public void Executioner_RemovesOnlyTheStrongestTroop()
        {
            Match match = Start(new[] { (Soldier, 1), (Soldier, 1), (Soldier, 1), (Soldier, 1) },
                new[] { (Soldier, 7), (Soldier, 4), (Hero, 12) }, KingAbility.ExecutionersOrder);
            for (int i = 0; i < 3; i++)
            {
                match.Apply(Move.Play(match[Side.Player].Hand[0]));
                match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            }

            Card strongest = Unit(match, Side.Rival, 7);
            Assert.That(match.IsLegal(Move.UseAbilityOn(Unit(match, Side.Rival, 4))), Is.False);
            Assert.That(match.IsLegal(Move.UseAbilityOn(Unit(match, Side.Rival, 12))), Is.False);

            match.Apply(Move.UseAbilityOn(strongest));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(16));
            Assert.That(match[Side.Rival].Discard, Does.Contain(strongest));
        }

        [Test]
        public void Retreat_ReturnsAUnitToHand_Stronger()
        {
            Match match = Start(new[] { (Soldier, 6), (Soldier, 1) }, new[] { (Soldier, 1), (Soldier, 1), (Soldier, 1) },
                KingAbility.TacticalRetreat);
            PlayAll(match, 6);
            Card unit = Unit(match, Side.Player, 6);
            match.Apply(Move.UseAbilityOn(unit));

            Assert.That(match[Side.Player].Total, Is.Zero);
            Assert.That(match[Side.Player].Hand, Does.Contain(unit));
            Assert.That(unit.Power, Is.EqualTo(6 + KingAbility.TacticalRetreat.Amount()));
        }

        [Test]
        public void Ability_NeedsATarget()
        {
            Match match = Start(new[] { (Hero, 9), (Soldier, 1) }, new[] { (Soldier, 1), (Soldier, 1) },
                KingAbility.ImperialBanner);
            PlayAll(match, 9);

            Assert.That(match.CanUseAbility(Side.Player), Is.False);
        }

        [Test]
        public void VerdantBlessing_StrengthensEveryTroopOfItsSide()
        {
            Match match = AfterFirstTurns(KingAbility.VerdantBlessing, new[] { (Soldier, 5), (Hero, 9) }, new[] { (Soldier, 4), (Soldier, 3) });
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Player].Total, Is.EqualTo(14 + KingAbility.VerdantBlessing.Amount()));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(7));
        }

        [Test]
        public void SecretPaths_DrawsFromTheDeck()
        {
            Match match = Start(Enumerable.Repeat((Soldier, 2), 14).ToArray(), new[] { (Soldier, 1) }, KingAbility.SecretPaths);
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(10 + KingAbility.SecretPaths.Amount()));
            Assert.That(match[Side.Player].AbilityUsed, Is.True);
        }

        [Test]
        public void ArrowStorm_WeakensRivalTroops_ButNeverBelowOne()
        {
            Match match = AfterFirstTurns(KingAbility.ArrowStorm, new[] { (Soldier, 5), (Soldier, 5), (Soldier, 5) }, new[] { (Soldier, 6), (Soldier, 2), (Hero, 9) });
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Rival].Total, Is.EqualTo(6 - KingAbility.ArrowStorm.Amount() + 1 + 9));
            Assert.That(match[Side.Player].Total, Is.EqualTo(15));
        }

        [Test]
        public void RuneforgedSteel_StrengthensOnlyTheChosenUnit()
        {
            Match match = AfterFirstTurns(KingAbility.RuneforgedSteel, new[] { (Soldier, 5), (Soldier, 4) }, new[] { (Soldier, 1), (Soldier, 1) });
            match.Apply(Move.UseAbilityOn(Unit(match, Side.Player, 4)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(9 + KingAbility.RuneforgedSteel.Amount()));
        }

        [Test]
        public void ShieldWall_RaisesOnlyWeakUnits()
        {
            int floor = KingAbility.ShieldWall.Amount();
            Match match = AfterFirstTurns(KingAbility.ShieldWall, new[] { (Soldier, 2), (Soldier, floor + 1) }, new[] { (Soldier, 1), (Soldier, 1) });
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Player].Total, Is.EqualTo(floor + floor + 1));
        }

        [Test]
        public void ThunderBarrage_HitsOneUnitPerRow()
        {
            Match match = AfterFirstTurns(KingAbility.ThunderBarrage, new[] { (Soldier, 1), (Soldier, 1), (Soldier, 1) }, new[] { (Soldier, 8), (Soldier, 7), (Hero, 12) });
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Rival].Total, Is.EqualTo(27 - KingAbility.ThunderBarrage.Amount()));
        }

        [Test]
        public void RaiseTheFallen_NeedsAFallenSoldier_AndReturnsTheStrongest()
        {
            Match match = Start(new[] { (Soldier, 7), (Hero, 9), (Soldier, 4), (Soldier, 1) }, new[] { (Soldier, 1), (Soldier, 1), (Soldier, 1), (Soldier, 1), (Soldier, 1) }, KingAbility.RaiseTheFallen);
            PlayAll(match, 7, 9, 4);
            Assert.That(match.CanUseAbility(Side.Player), Is.False);

            match.Apply(Move.Pass);
            match.Apply(Move.Pass);
            NextRound(match);
            match.Apply(Move.UseAbility);

            Assert.That(match[Side.Player].Total, Is.EqualTo(7 + KingAbility.RaiseTheFallen.Amount()));
            Assert.That(match[Side.Player].Discard.Count, Is.EqualTo(2));
        }

        [Test]
        public void CreepingPlague_WeakensOneRivalRow()
        {
            Match match = AfterFirstTurns(KingAbility.CreepingPlague, new[] { (Soldier, 1), (Soldier, 1) }, new[] { (Soldier, 6), (Soldier, 1) });
            match.Apply(Move.UseAbilityOn(Row.Melee));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(7 - KingAbility.CreepingPlague.Amount()));
        }

        [Test]
        public void WhisperedTreason_TakesOnlyAWeakUnit()
        {
            int limit = KingAbility.WhisperedTreason.Amount();
            Match match = AfterFirstTurns(KingAbility.WhisperedTreason, new[] { (Soldier, 1), (Soldier, 1) }, new[] { (Soldier, limit), (Soldier, limit + 1) });
            Assert.That(match.IsLegal(Move.UseAbilityOn(Unit(match, Side.Rival, limit + 1))), Is.False);
            match.Apply(Move.UseAbilityOn(Unit(match, Side.Rival, limit)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(2 + limit));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(limit + 1));
        }

        [Test]
        public void AbilityWithATarget_CannotBeUsedWithoutOne()
        {
            Match match = AfterFirstTurns(KingAbility.ImperialBanner, new[] { (Soldier, 1), (Soldier, 1) }, new[] { (Soldier, 1) });

            Assert.That(match.IsLegal(Move.UseAbility), Is.False);
            Assert.That(match.IsLegal(Move.UseAbilityOn(Row.Siege)), Is.False);
            Assert.That(match.IsLegal(Move.UseAbilityOn(Row.Melee)), Is.True);
        }

        [Test]
        public void AfterPass_TheOtherSideKeepsPlaying_AndHigherScoreWins()
        {
            Match match = Start(new[] { (Soldier, 9), (Soldier, 1) }, new[] { (Soldier, 2), (Soldier, 3), (Soldier, 1) });
            match.Apply(Move.Pass);
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match.Active, Is.EqualTo(Side.Rival));
            match.Apply(Move.Pass);

            Assert.That(match.Phase, Is.EqualTo(MatchPhase.RoundOver));
            Assert.That(match.RoundWinner, Is.EqualTo(Side.Rival));
            Assert.That(match[Side.Player].Lives, Is.EqualTo(1));

            NextRound(match);
            Assert.That(match.Active, Is.EqualTo(Side.Rival));
            Assert.That(match[Side.Rival].Total, Is.Zero);
            Assert.That(match[Side.Rival].Discard.Count, Is.EqualTo(1));
        }

        [Test]
        public void Tie_CostsBothSidesALife()
        {
            Match match = Start(new[] { (Soldier, 2) }, new[] { (Soldier, 2) });
            match.Apply(Move.Pass);
            match.Apply(Move.Pass);

            Assert.That(match.RoundWinner, Is.Null);
            Assert.That(match[Side.Player].Lives, Is.EqualTo(1));
            Assert.That(match[Side.Rival].Lives, Is.EqualTo(1));
        }

        [Test]
        public void EmptyHands_FinishTheMatchInsteadOfLockingIt()
        {
            Match match = Start(new[] { (Hero, 5) }, new[] { (Hero, 5) });
            match.Apply(Move.Play(match[Side.Player].Hand[0]));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.RoundOver));

            NextRound(match);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(match.Winner, Is.Null);
        }

        [Test]
        public void OpeningHand_HoldsAtLeastTwoWeatherCards()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                Match match = NewMixedMatch(seed);
                foreach (Side side in new[] { Side.Player, Side.Rival })
                {
                    Assert.That(match[side].Hand.Count, Is.EqualTo(Match.StartingHand));
                    Assert.That(match[side].Hand.Count(card => card.IsWeather), Is.InRange(Match.StartingWeather, 5));
                }
            }
        }

        [TestCase(Weather.Blizzard, Row.Melee, 1)]
        [TestCase(Weather.Ashfall, Row.Ranged, 4)]
        [TestCase(Weather.Quagmire, Row.Siege, 3)]
        public void LastingWeather_WeakensBothSides_ButNotHeroes(Weather weather, Row row, int weakened)
        {
            Match match = Start(new[] { (Soldier, 7), (Hero, 9), (Sky, (int)weather), (Soldier, 1) },
                new[] { (Soldier, 7), (Soldier, 7), (Soldier, 7), (Soldier, 7) }, row: row);
            PlayAll(match, 7, 9);
            match.Apply(Move.Play(SkyCard(match, weather)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(weakened + 9));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(2 * weakened));
            Assert.That(match.WeatherCard(row).Weather, Is.EqualTo(weather));

            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(3 * weakened));
        }

        [Test]
        public void Thunderstorm_DestroysTheStrongestTroopsOfBothSides()
        {
            Match match = Start(new[] { (Soldier, 6), (Hero, 9), (Sky, (int)Weather.Thunderstorm), (Soldier, 1) },
                new[] { (Soldier, 6), (Soldier, 6), (Soldier, 6) });
            PlayAll(match, 6, 9);
            match.Apply(Move.Play(SkyCard(match, Weather.Thunderstorm)));

            Assert.That(match.Struck.Count, Is.EqualTo(3));
            Assert.That(match[Side.Player].Total, Is.EqualTo(9));
            Assert.That(match[Side.Rival].Total, Is.Zero);
            Assert.That(match[Side.Rival].Discard.Count, Is.EqualTo(2));
        }

        [Test]
        public void DawnSignal_EndsTheWeather_AndRalliesOwnTroops()
        {
            Match match = Start(new[] { (Soldier, 7), (Sky, (int)Weather.Blizzard), (Sky, (int)Weather.DawnSignal), (Soldier, 1) },
                new[] { (Soldier, 6), (Soldier, 6), (Soldier, 6) });
            PlayAll(match, 7);
            match.Apply(Move.Play(SkyCard(match, Weather.Blizzard)));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.Play(SkyCard(match, Weather.DawnSignal)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(7 + Weather.DawnSignal.Amount()));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(12));
            Assert.That(match.WeatherCard(Row.Melee), Is.Null);
            Assert.That(match[Side.Player].Discard.Count(card => card.IsWeather), Is.EqualTo(2));
        }

        [Test]
        public void Weather_EndsWithTheRound()
        {
            Match match = Start(new[] { (Sky, (int)Weather.Blizzard), (Soldier, 5), (Soldier, 5) }, new[] { (Soldier, 6), (Soldier, 6) });
            match.Apply(Move.Play(SkyCard(match, Weather.Blizzard)));
            PassBoth(match);
            NextRound(match);

            Assert.That(match[Side.Player].WeatherOver(Row.Melee), Is.EqualTo(Weather.None));
            Assert.That(match.WeatherCard(Row.Melee), Is.Null);
        }

        [Test]
        public void SpoilsOfWar_TakesCardsFromTheRivalDeck()
        {
            Match match = WonFirstRound(RoundTrait.SpoilsOfWar, RoundTrait.SecondSpring, rivalCards: 15);
            int hand = match[Side.Player].Hand.Count;
            int deck = match[Side.Rival].Deck.Count;
            NextRound(match);

            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(hand + RoundTrait.SpoilsOfWar.Amount()));
            Assert.That(match[Side.Rival].Deck.Count, Is.EqualTo(deck - RoundTrait.SpoilsOfWar.Amount()));
            Assert.That(match[Side.Player].Hand.All(card => card.Owner == Side.Player), Is.True);
        }

        [Test]
        public void WarTribute_TakesACardFromTheWinnersHand()
        {
            Match match = WonFirstRound(RoundTrait.GraveHarvest, RoundTrait.WarTribute);
            int player = match[Side.Player].Hand.Count;
            int rival = match[Side.Rival].Hand.Count;
            NextRound(match);

            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(player - 1));
            Assert.That(match[Side.Rival].Hand.Count, Is.EqualTo(rival + 1));
        }

        [Test]
        public void Evergreen_KeepsTheStrongestTroopsOnTheField()
        {
            Match match = Start(new[] { (Soldier, 2), (Soldier, 3), (Soldier, 4), (Soldier, 5), (Soldier, 6), (Hero, 9), (Soldier, 1) },
                Enumerable.Repeat((Soldier, 1), 8).ToArray(), victory: RoundTrait.Evergreen);
            PlayAll(match, 2, 3, 4, 5, 6, 9);
            PassBoth(match);
            match.StartNextRound();

            Assert.That(match.ApplyNextTrait(out Side side, out RoundTrait trait), Is.True);
            Assert.That((side, trait), Is.EqualTo((Side.Player, RoundTrait.Evergreen)));
            Assert.That(match[Side.Player].Total, Is.EqualTo(3 + 4 + 5 + 6));
            Assert.That(match[Side.Player].Discard.Count, Is.EqualTo(2));
        }

        [Test]
        public void SecondSpring_ReturnsTheStrongestFallenToTheHand()
        {
            Match match = WonFirstRound(RoundTrait.SpoilsOfWar, RoundTrait.SecondSpring);
            int hand = match[Side.Rival].Hand.Count;
            NextRound(match);

            Assert.That(match[Side.Rival].Hand.Count, Is.EqualTo(hand + RoundTrait.SecondSpring.Amount()));
            Assert.That(match[Side.Rival].Discard.Count, Is.Zero);
        }

        [Test]
        public void RekindledForge_StrengthensTheHand_AndReturnsTheKingPower()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 4), (Soldier, 3) }, Enumerable.Repeat((Soldier, 1), 4).ToArray(),
                KingAbility.RuneforgedSteel, RoundTrait.RekindledForge);
            PlayAll(match, 5);
            match.Apply(Move.UseAbilityOn(Unit(match, Side.Player, 5)));
            PassBoth(match);
            NextRound(match);

            Assert.That(match[Side.Player].AbilityUsed, Is.False);
            Assert.That(match[Side.Player].Hand.Sum(card => card.Power), Is.EqualTo(7 + 2 * RoundTrait.RekindledForge.Amount()));
        }

        [Test]
        public void Avalanche_CoversTheWinnersMeleeRow_UntilDawn()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 5), (Soldier, 5), (Sky, (int)Weather.DawnSignal), (Sky, (int)Weather.DawnSignal) },
                Enumerable.Repeat((Soldier, 1), 5).ToArray(), defeat: RoundTrait.Avalanche);
            PlayAll(match, 5);
            PassBoth(match);
            int hand = match[Side.Player].Hand.Count;
            NextRound(match);

            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(hand - RoundTrait.Avalanche.Amount()));
            Assert.That(match[Side.Player].WeatherOver(Row.Melee), Is.EqualTo(Weather.Blizzard));
            Assert.That(match[Side.Rival].WeatherOver(Row.Melee), Is.EqualTo(Weather.None));

            match.Apply(Move.Play(SkyCard(match, Weather.DawnSignal)));
            Assert.That(match[Side.Player].WeatherOver(Row.Melee), Is.EqualTo(Weather.None));
        }

        [Test]
        public void GraveHarvest_RaisesTheRivalsFallenForTheWinner()
        {
            Match match = Start(new[] { (Soldier, 9), (Soldier, 9), (Soldier, 9), (Soldier, 9), (Soldier, 1) },
                new[] { (Soldier, 2), (Soldier, 3), (Soldier, 4), (Soldier, 5), (Soldier, 1) }, victory: RoundTrait.GraveHarvest, defeat: RoundTrait.WarTribute);
            PlayAll(match, 9, 9, 9, 9);
            int strongest = match[Side.Rival].Units(Row.Melee).Select(card => card.Power).OrderByDescending(power => power)
                .Take(RoundTrait.GraveHarvest.Amount()).Sum();
            PassBoth(match);
            NextRound(match);

            Assert.That(match[Side.Player].Total, Is.EqualTo(strongest));
        }

        [Test]
        public void WitheringCurse_WeakensTheWinnersHand_ButNeverBelowOne()
        {
            Match match = Start(new[] { (Soldier, 9), (Soldier, 8), (Soldier, 2), (Hero, 10) }, new[] { (Soldier, 1), (Soldier, 1) },
                defeat: RoundTrait.WitheringCurse);
            PlayAll(match, 9);
            PassBoth(match);
            NextRound(match);

            Assert.That(match[Side.Player].Hand.Sum(card => card.Power),
                Is.EqualTo(8 - RoundTrait.WitheringCurse.Amount() + 1 + 10));
        }

        [Test]
        public void Partners_DoubleEachOther_OnTheSameRow()
        {
            Match match = Start(new[] { (Soldier, 3), (Soldier, 3), (Soldier, 5), (Soldier, 1) }, Ones(4), pairedPower: 3);
            PlayAll(match, 3, 5);
            Assert.That(match[Side.Player].Total, Is.EqualTo(3 + 5));

            match.Apply(Move.Play(Card(match, Side.Player, 3)));
            Assert.That(match[Side.Player].Total, Is.EqualTo(6 + 6 + 5));
            Assert.That(match[Side.Player].Units(Row.Melee).Count(unit => unit.Paired), Is.EqualTo(2));
        }

        [Test]
        public void Partner_FightsAlone_OnceTheOtherFalls()
        {
            Match match = Start(new[] { (Soldier, 3), (Soldier, 3), (Soldier, 1) }, Ones(4),
                rivalAbility: KingAbility.ExecutionersOrder, pairedPower: 3);
            PlayAll(match, 3);
            match.Apply(Move.Play(Card(match, Side.Player, 3)));
            match.Apply(Move.UseAbilityOn(Unit(match, Side.Player, 6)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(3));
            Assert.That(match[Side.Player].Discard.Single().Power, Is.EqualTo(3));
        }

        [Test]
        public void Weather_WeakensPartners_BeforeTheyDouble()
        {
            Match match = Start(new[] { (Soldier, 3), (Soldier, 3), (Sky, (int)Weather.Blizzard), (Soldier, 1) }, Ones(4),
                pairedPower: 3);
            PlayAll(match, 3, 3);
            match.Apply(Move.Play(SkyCard(match, Weather.Blizzard)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(4 * Weather.Blizzard.Amount()));
        }

        [Test]
        public void RallyingOath_StrengthensTheRow_WhileTheHeroStands()
        {
            Match match = Start(new[] { (Soldier, 5), (Hero, 8), (Soldier, 4), (Soldier, 1) }, Ones(4), skill: HeroSkill.RallyingOath);
            PlayAll(match, 5, 8, 4);

            Assert.That(match[Side.Player].Total, Is.EqualTo(5 + 8 + 4 + 2 * HeroSkill.RallyingOath.Amount()));
        }

        [Test]
        public void SwornGuard_KeepsTheStrongestTroopSafe_UntilTheRoundEnds()
        {
            Match match = Start(new[] { (Soldier, 7), (Soldier, 4), (Hero, 9), (Sky, (int)Weather.Blizzard), (Soldier, 1) }, Ones(6),
                rivalAbility: KingAbility.ExecutionersOrder, skill: HeroSkill.SwornGuard);
            PlayAll(match, 7, 4, 9);
            Card guarded = Unit(match, Side.Player, 7);
            match.Apply(Move.Play(SkyCard(match, Weather.Blizzard)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(7 + Weather.Blizzard.Amount() + 9));
            Assert.That(match.IsLegal(Move.UseAbilityOn(guarded)), Is.False);

            PassBoth(match);
            NextRound(match);
            Assert.That(guarded.Guarded, Is.False);
        }

        [Test]
        public void BattleOrders_StrengthensTheWeakestTroop()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 3), (Hero, 10), (Soldier, 1) }, Ones(4), skill: HeroSkill.BattleOrders);
            PlayAll(match, 5, 3, 10);

            Assert.That(match[Side.Player].Total, Is.EqualTo(18 + HeroSkill.BattleOrders.Amount()));
            Assert.That(match[Side.Player].Units(Row.Melee)[1].Power, Is.EqualTo(3 + HeroSkill.BattleOrders.Amount()));
        }

        [Test]
        public void SiegeDrill_StrengthensTheStrongestTroop()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 3), (Hero, 12), (Soldier, 1) }, Ones(4), skill: HeroSkill.SiegeDrill);
            PlayAll(match, 5, 3, 12);

            Assert.That(match[Side.Player].Units(Row.Melee)[0].Power, Is.EqualTo(5 + HeroSkill.SiegeDrill.Amount()));
            Assert.That(match[Side.Player].Total, Is.EqualTo(20 + HeroSkill.SiegeDrill.Amount()));
        }

        [Test]
        public void CallOfTheGrove_BringsAWeakSoldierFromTheDeck()
        {
            int limit = HeroSkill.CallOfTheGrove.Amount();
            Match match = Start(Enumerable.Repeat((Soldier, limit), 12).Append((Hero, 8)).ToArray(), Ones(4),
                skill: HeroSkill.CallOfTheGrove, startsWith: 8);
            int deck = match[Side.Player].Deck.Count;
            match.Apply(Move.Play(Card(match, Side.Player, 8)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(8 + limit));
            Assert.That(match[Side.Player].Deck.Count, Is.EqualTo(deck - 1));
        }

        [Test]
        public void LivingWall_KeepsWeatherOffItsRow()
        {
            Match match = Start(new[] { (Soldier, 7), (Sky, (int)Weather.Blizzard), (Hero, 12), (Soldier, 1) },
                new[] { (Soldier, 7), (Soldier, 7), (Soldier, 7), (Soldier, 7) }, skill: HeroSkill.LivingWall);
            PlayAll(match, 7);
            match.Apply(Move.Play(SkyCard(match, Weather.Blizzard)));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match[Side.Player].Total, Is.EqualTo(Weather.Blizzard.Amount()));

            match.Apply(Move.Play(Card(match, Side.Player, 12)));
            Assert.That(match[Side.Player].Total, Is.EqualTo(7 + 12));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(2 * Weather.Blizzard.Amount()));
        }

        [Test]
        public void SilentArrow_WoundsTheStrongestRivalTroop()
        {
            Match match = Start(new[] { (Soldier, 2), (Hero, 9), (Soldier, 1) }, new[] { (Soldier, 7), (Soldier, 7), (Soldier, 7) },
                skill: HeroSkill.SilentArrow);
            PlayAll(match, 2);
            match.Apply(Move.Play(Card(match, Side.Player, 9)));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(7 - HeroSkill.SilentArrow.Amount()));
        }

        [Test]
        public void DeepRoots_KeepsOneTroopForTheNextRoundOnly()
        {
            Match match = Start(new[] { (Soldier, 7), (Soldier, 4), (Hero, 10), (Soldier, 1), (Soldier, 1) }, Ones(6), skill: HeroSkill.DeepRoots);
            PlayAll(match, 7, 4, 10);
            PassBoth(match);
            NextRound(match);
            Assert.That(match[Side.Player].Total, Is.EqualTo(7));

            PassBoth(match);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(match.Winner, Is.EqualTo(Side.Player));
        }

        [Test]
        public void RuneMark_RaisesTheWeakestTroop()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 2), (Hero, 9), (Soldier, 1) }, Ones(4), skill: HeroSkill.RuneMark);
            PlayAll(match, 5, 2, 9);

            Assert.That(match[Side.Player].Total, Is.EqualTo(5 + HeroSkill.RuneMark.Amount() + 9));
        }

        [Test]
        public void Frostbite_WeakensTheRowAcross()
        {
            Match match = Start(new[] { (Soldier, 2), (Soldier, 2), (Hero, 9), (Soldier, 1) }, new[] { (Soldier, 5), (Soldier, 5), (Hero, 5), (Soldier, 5) },
                skill: HeroSkill.Frostbite);
            PlayAll(match, 2, 2);
            int heroes = match[Side.Rival].Units(Row.Melee).Count(unit => unit.IsHero);
            match.Apply(Move.Play(Card(match, Side.Player, 9)));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(10 - (2 - heroes) * HeroSkill.Frostbite.Amount()));
        }

        [Test]
        public void Masterwork_StrengthensTheSoldiersInHand()
        {
            Match match = Start(new[] { (Hero, 10), (Soldier, 4), (Soldier, 3), (Spy, 2) }, Ones(4), skill: HeroSkill.Masterwork);
            match.Apply(Move.Play(Card(match, Side.Player, 10)));

            Assert.That(match[Side.Player].Hand.Sum(card => card.Power), Is.EqualTo(9 + 2 * HeroSkill.Masterwork.Amount()));
        }

        [Test]
        public void Stonefist_CrushesTheWeakestTroopAcross()
        {
            Match match = Start(new[] { (Soldier, 2), (Soldier, 2), (Hero, 12), (Soldier, 1) }, new[] { (Soldier, 5), (Soldier, 5), (Soldier, 5), (Soldier, 5) },
                skill: HeroSkill.Stonefist);
            PlayAll(match, 2, 2);
            match.Apply(Move.Play(Card(match, Side.Player, 12)));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(5));
            Assert.That(match[Side.Rival].Discard.Count, Is.EqualTo(1));
        }

        [Test]
        public void LastRites_RaisesAWeakFallenSoldier()
        {
            int limit = HeroSkill.LastRites.Amount();
            Match match = Start(new[] { (Soldier, limit), (Soldier, limit + 1), (Hero, 10), (Soldier, 1), (Soldier, 1) }, Ones(6), skill: HeroSkill.LastRites);
            PlayAll(match, limit, limit + 1);
            PassBoth(match);
            NextRound(match);
            match.Apply(Move.Play(Card(match, Side.Player, 10)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(10 + limit));
            Assert.That(match[Side.Player].Discard.Count, Is.EqualTo(1));
        }

        [Test]
        public void LifeDrain_MovesPowerFromTheStrongestRivalTroopToTheHero()
        {
            Match match = Start(new[] { (Soldier, 2), (Hero, 9), (Soldier, 1) }, new[] { (Soldier, 7), (Soldier, 7), (Soldier, 7) },
                skill: HeroSkill.LifeDrain);
            PlayAll(match, 2);
            match.Apply(Move.Play(Card(match, Side.Player, 9)));

            Assert.That(match[Side.Rival].Total, Is.EqualTo(7 - HeroSkill.LifeDrain.Amount()));
            Assert.That(match[Side.Player].Total, Is.EqualTo(2 + 9 + HeroSkill.LifeDrain.Amount()));
        }

        [Test]
        public void GraveToll_StrengthensTheHeroForEachFallenSoldier()
        {
            Match match = Start(new[] { (Soldier, 5), (Soldier, 4), (Hero, 8), (Soldier, 1), (Soldier, 1) }, Ones(6), skill: HeroSkill.GraveToll);
            PlayAll(match, 5, 4);
            PassBoth(match);
            NextRound(match);
            match.Apply(Move.Play(Card(match, Side.Player, 8)));

            Assert.That(match[Side.Player].Total, Is.EqualTo(8 + 2));
        }

        [Test]
        public void HollowCrown_TakesAwayTheRivalsBonuses()
        {
            Match match = Start(new[] { (Soldier, 2), (Soldier, 2), (Hero, 12), (Soldier, 1) }, new[] { (Soldier, 5), (Soldier, 5), (Soldier, 5) },
                rivalAbility: KingAbility.ImperialBanner, skill: HeroSkill.HollowCrown);
            PlayAll(match, 2);
            match.Apply(Move.Play(Card(match, Side.Player, 2)));
            match.Apply(Move.UseAbilityOn(Row.Melee));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(5 + KingAbility.ImperialBanner.Amount()));

            match.Apply(Move.Play(Card(match, Side.Player, 12)));
            Assert.That(match[Side.Rival].Total, Is.EqualTo(5));
        }

        [Test]
        public void ForeignCard_IsRejected()
        {
            Match match = Start(new[] { (Soldier, 2) }, new[] { (Soldier, 3) });
            Move move = Move.Play(match[Side.Rival].Hand[0]);

            Assert.Throws<InvalidOperationException>(() => match.Apply(move));
        }

        [Test]
        public void Decoy_ReturnsATroopToTheHand_AndStandsInItsPlace()
        {
            Match match = Start(new[] { (Soldier, 6), (Soldier, 4), (Decoy, 0) }, Ones(4));
            PlayAll(match, 6, 4);
            Card unit = Unit(match, Side.Player, 6);
            Card decoy = DecoyOf(match);
            match.Apply(Move.Play(decoy, unit));

            Assert.That(match[Side.Player].Hand, Is.EqualTo(new[] { unit }));
            Assert.That(match[Side.Player].Units(Row.Melee)[0], Is.EqualTo(decoy));
            Assert.That(match[Side.Player].Total, Is.EqualTo(4));

            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.Play(unit));
            Assert.That(match[Side.Player].Total, Is.EqualTo(10));
        }

        [Test]
        public void Decoy_ReturnsATroopWithItsOwnPower()
        {
            Match match = Start(new[] { (Soldier, 6), (Decoy, 0) }, Ones(4), KingAbility.RuneforgedSteel);
            PlayAll(match, 6);
            Card unit = Unit(match, Side.Player, 6);
            match.Apply(Move.UseAbilityOn(unit));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.Play(DecoyOf(match), unit));

            Assert.That(unit.Power, Is.EqualTo(6));
        }

        [Test]
        public void Decoy_TurnsARivalSpyAround()
        {
            Match match = Start(Enumerable.Repeat((Soldier, 1), 13).Append((Decoy, 0)).ToArray(), new[] { (Spy, 3), (Soldier, 1), (Soldier, 1) },
                startsWith: 0, handHolds: Decoy);
            match.Apply(Move.Play(Card(match, Side.Player, 1)));
            Card spy = Card(match, Side.Rival, 3);
            match.Apply(Move.Play(spy));
            match.Apply(Move.Play(DecoyOf(match), spy));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            int hand = match[Side.Player].Hand.Count;
            match.Apply(Move.Play(spy));

            Assert.That(spy.Owner, Is.EqualTo(Side.Player));
            Assert.That(match[Side.Rival].Units(Row.Melee), Does.Contain(spy));
            Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(hand - 1 + Match.SpyDraw));
        }

        [Test]
        public void Decoy_NeedsATroopOnItsOwnSide()
        {
            Match match = Start(new[] { (Hero, 9), (Soldier, 5), (Decoy, 0), (Decoy, 0) }, Ones(4));
            Card decoy = DecoyOf(match);
            Assert.That(match.CanUseDecoy(Side.Player), Is.False);
            Assert.That(match.IsLegal(Move.Play(decoy)), Is.False);

            PlayAll(match, 9, 5);
            Card soldier = Unit(match, Side.Player, 5);
            Assert.That(match.IsLegal(Move.Play(decoy, Unit(match, Side.Player, 9))), Is.False);
            Assert.That(match.IsLegal(Move.Play(decoy, Unit(match, Side.Rival, 1))), Is.False);
            Assert.That(match.IsLegal(Move.Play(decoy, soldier)), Is.True);

            match.Apply(Move.Play(decoy, soldier));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match.CanUseDecoy(Side.Player), Is.False);
            Assert.That(match.IsLegal(Move.Play(DecoyOf(match), decoy)), Is.False);
        }

        [Test]
        public void Decoy_HasNoPower_WhateverHappensToItsRow()
        {
            Match match = Start(new[] { (Soldier, 6), (Soldier, 5), (Decoy, 0), (Sky, (int)Weather.Ashfall), (Sky, (int)Weather.DawnSignal) },
                Ones(8), row: Row.Ranged);
            PlayAll(match, 6, 5);
            Card decoy = DecoyOf(match);
            match.Apply(Move.Play(decoy, match[Side.Player].Units(Row.Ranged)[0]));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.UseAbilityOn(Row.Ranged));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(decoy.Power, Is.Zero);

            match.Apply(Move.Play(SkyCard(match, Weather.Ashfall)));
            Assert.That(decoy.Power, Is.Zero);

            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.Play(SkyCard(match, Weather.DawnSignal)));
            Assert.That(decoy.Power, Is.Zero);
        }

        [Test]
        public void Decoy_LeavesTheFieldWithTheRound_EvenUnderEvergreen()
        {
            Match match = Start(new[] { (Soldier, 6), (Soldier, 5), (Decoy, 0) }, Ones(4), victory: RoundTrait.Evergreen);
            PlayAll(match, 6, 5);
            Card decoy = DecoyOf(match);
            match.Apply(Move.Play(decoy, Unit(match, Side.Player, 5)));
            PassBoth(match);
            match.StartNextRound();

            Assert.That(match[Side.Player].Units(Row.Melee).Count, Is.EqualTo(1));
            Assert.That(match[Side.Player].Discard, Is.EqualTo(new[] { decoy }));
        }

        [Test]
        public void Support_CallsARandomTroop_ButNeverAHeroWeatherOrDecoy()
        {
            var called = new HashSet<int>();
            for (int seed = 0; seed < 300; seed++)
            {
                Match match = Supported(seed, new[] { (Soldier, 7), (Soldier, 3), (Soldier, 4), (Hero, 9), (Decoy, 0), (Sky, (int)Weather.Blizzard) });
                if (match == null)
                    continue;

                int deck = match[Side.Player].Deck.Count;
                int troops = match[Side.Player].Deck.Count(card => card.IsTroop);
                match.Apply(Move.Play(Card(match, Side.Player, 7)));

                Assert.That(match.Called.Count, Is.EqualTo(Math.Min(1, troops)));
                Assert.That(match[Side.Player].Deck.Count, Is.EqualTo(deck - match.Called.Count));
                foreach (Card card in match.Called)
                {
                    Assert.That(card.IsTroop, Is.True);
                    Assert.That(match[Side.Player].Units(Row.Melee), Does.Contain(card));
                    called.Add(card.Power);
                }
            }
            Assert.That(called, Is.EquivalentTo(new[] { 1, 3, 4 }));
        }

        [Test]
        public void Support_CallingASpy_SendsItToTheRival_AndDraws()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                Match match = Supported(seed, new[] { (Soldier, 7), (Spy, 2) });
                if (match == null || match[Side.Player].Deck.All(card => card.Kind != Spy))
                    continue;

                int hand = match[Side.Player].Hand.Count;
                match.Apply(Move.Play(Card(match, Side.Player, 7)));
                if (match.Called[0].Kind != Spy)
                    continue;

                Assert.That(match[Side.Rival].Units(Row.Melee), Does.Contain(match.Called[0]));
                Assert.That(match[Side.Player].Hand.Count, Is.EqualTo(hand - 1 + Match.SpyDraw));
                return;
            }
            Assert.Fail("No spy was ever called.");
        }

        [Test]
        public void Support_CallsAgain_AfterADecoyTookItBack()
        {
            Match match = Start(Enumerable.Repeat((Soldier, 2), 14).Append((Soldier, 7)).Append((Decoy, 0)).ToArray(), Ones(6),
                startsWith: 7, callingPower: 7, handHolds: Decoy);
            Card caller = Card(match, Side.Player, 7);
            match.Apply(Move.Play(caller));
            Assert.That(match[Side.Player].Total, Is.EqualTo(9));

            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            Assert.That(match.Called, Is.Empty);
            match.Apply(Move.Play(DecoyOf(match), caller));
            match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            match.Apply(Move.Play(caller));
            Assert.That(match[Side.Player].Total, Is.EqualTo(11));
        }

        [Test]
        public void Support_FightsAlone_WhenTheDeckHasNoTroops()
        {
            Match match = Start(new[] { (Soldier, 7), (Soldier, 1) }, Ones(2), callingPower: 7);
            match.Apply(Move.Play(Card(match, Side.Player, 7)));

            Assert.That(match.Called, Is.Empty);
            Assert.That(match[Side.Player].Total, Is.EqualTo(7));
        }

        static Match Supported(int seed, (CardKind, int)[] cards)
        {
            var match = new Match(
                new Army(TestDecks.Of(Side.Player, Row.Melee, cards.Concat(Ones(12)).ToArray(), callingPower: 7),
                    KingAbility.ImperialBanner, RoundTrait.SpoilsOfWar, RoundTrait.SecondSpring),
                new Army(TestDecks.Of(Side.Rival, Row.Melee, Ones(4)), KingAbility.ImperialBanner,
                    RoundTrait.SpoilsOfWar, RoundTrait.SecondSpring), seed);
            return match.Active == Side.Player && match[Side.Player].Hand.Any(card => card.CallsSupport) ? match : null;
        }

        static Match NewMixedMatch(int seed) => new(TestDecks.Kingdom(Side.Player, KingAbility.ImperialBanner),
            TestDecks.Kingdom(Side.Rival, KingAbility.ImperialBanner), seed);

        static Match Start((CardKind, int)[] player, (CardKind, int)[] rival, KingAbility ability = KingAbility.ImperialBanner,
            RoundTrait victory = RoundTrait.SpoilsOfWar, RoundTrait defeat = RoundTrait.SecondSpring, Row row = Row.Melee,
            KingAbility rivalAbility = KingAbility.ImperialBanner, HeroSkill skill = HeroSkill.None, int pairedPower = 0,
            int startsWith = 0, int callingPower = 0, CardKind? handHolds = null) =>
            TestDecks.PlayerStarts(seed => new Match(
                new Army(TestDecks.Of(Side.Player, row, player, skill, pairedPower, callingPower), ability, victory,
                    RoundTrait.SecondSpring),
                new Army(TestDecks.Of(Side.Rival, row, rival), rivalAbility, RoundTrait.SpoilsOfWar, defeat), seed),
                startsWith, handHolds);

        static (CardKind, int)[] Ones(int count) => Enumerable.Repeat((Soldier, 1), count).ToArray();

        static Match WonFirstRound(RoundTrait victory, RoundTrait defeat, int rivalCards = 8)
        {
            Match match = Start(Enumerable.Repeat((Soldier, 5), 8).ToArray(), Enumerable.Repeat((Soldier, 2), rivalCards).ToArray(),
                victory: victory, defeat: defeat);
            PlayAll(match, 5, 5);
            PassBoth(match);
            return match;
        }

        static void PassBoth(Match match)
        {
            while (match.Phase == MatchPhase.Playing)
                match.Apply(Move.Pass);
        }

        static void NextRound(Match match)
        {
            match.StartNextRound();
            while (match.ApplyNextTrait(out _, out _)) { }
        }

        static Match AfterFirstTurns(KingAbility ability, (CardKind, int)[] player, (CardKind, int)[] rival)
        {
            Match match = Start(player.Append((Soldier, 1)).ToArray(), rival.Append((Soldier, 1)).ToArray(), ability);
            for (int i = 0; i < Math.Min(player.Length, rival.Length); i++)
            {
                match.Apply(Move.Play(Card(match, Side.Player, player[i].Item2)));
                match.Apply(Move.Play(Card(match, Side.Rival, rival[i].Item2)));
            }
            return match;
        }

        static void PlayAll(Match match, params int[] powers)
        {
            foreach (int power in powers)
            {
                match.Apply(Move.Play(Card(match, Side.Player, power)));
                match.Apply(Move.Play(match[Side.Rival].Hand[0]));
            }
        }

        static Card Card(Match match, Side side, int power) => match[side].Hand.First(card => card.Power == power);

        static Card Unit(Match match, Side side, int power) =>
            match[side].Units(Row.Melee).First(card => card.Power == power);

        static Card DecoyOf(Match match) => match[Side.Player].Hand.First(card => card.Kind == Decoy);

        static Card SkyCard(Match match, Weather weather) =>
            match[match.Active].Hand.First(card => card.Weather == weather);

        static List<int> HandIds(Match match) => match[Side.Player].Hand.Select(card => card.Id).ToList();
    }
}
