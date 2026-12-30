using System.Collections.Generic;
using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    public static class DeckBuilder
    {
        public const int DeckSize = Heroes + Spies + SoldiersPerRow * MatchSide.RowCount + WeatherCards
            + Decoys;

        const int Heroes = 3;
        const int Spies = 3;
        const int SoldiersPerRow = 8;
        const int WeatherCards = 5;
        const int Decoys = 3;
        const int SupportCallers = 2;

        public static List<Card> Build(KingdomData kingdom, IReadOnlyList<WeatherData> weather, CardData decoy,
            Side owner, CardFace[] faces)
        {
            var pool = new List<CardData>(kingdom.Cards);
            Shuffle(pool);

            var deck = new List<Card>(DeckSize);
            var soldiers = new int[MatchSide.RowCount];
            int heroes = 0;
            int spies = 0;
            int callers = 0;
            int firstId = (int)owner * DeckSize;

            foreach (CardData face in pool)
                if (face.Pair != 0)
                    soldiers[(int)face.Row]++;

            foreach (CardData face in pool)
            {
                bool wanted = face.Kind switch
                {
                    CardKind.Hero => heroes++ < Heroes,
                    CardKind.Spy => spies++ < Spies,
                    _ => face.Pair != 0 || soldiers[(int)face.Row]++ < SoldiersPerRow
                };
                if (!wanted)
                    continue;

                int id = firstId + deck.Count;
                faces[id] = new CardFace(face, kingdom.PartnerOf(face));
                bool callsSupport = face.Kind == CardKind.Soldier && face.Pair == 0 && callers++ < SupportCallers;
                deck.Add(new Card(id, face.Kind, face.Row, face.Power, owner, face.Pair, face.Skill, callsSupport));
            }

            for (int i = 0; i < WeatherCards; i++)
            {
                int id = firstId + deck.Count;
                faces[id] = new CardFace(weather[i]);
                deck.Add(new Card(id, weather[i].Weather, owner));
            }

            for (int i = 0; i < Decoys; i++)
            {
                int id = firstId + deck.Count;
                faces[id] = new CardFace(decoy, null);
                deck.Add(new Card(id, decoy.Kind, decoy.Row, decoy.Power, owner));
            }
            return deck;
        }

        static void Shuffle(List<CardData> pool)
        {
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (pool[i], pool[other]) = (pool[other], pool[i]);
            }
        }
    }
}
