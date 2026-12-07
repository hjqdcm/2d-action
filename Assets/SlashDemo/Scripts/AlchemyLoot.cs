using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

namespace SlashDemo
{
    static class AlchemyLoot
    {
        public static AlchemyEntry[] RollOptions(IReadOnlyList<AlchemyEntry> catalog, CultivationRealm realm, int count = 3)
        {
            var options = new AlchemyEntry[count];
            var pool = new List<AlchemyEntry>();
            for (int i = 0; i < options.Length; i++)
            {
                var quality = RollQuality(realm);
                pool.Clear();
                foreach (var item in catalog)
                    if (item.Quality == quality && Array.IndexOf(options, item, 0, i) < 0) pool.Add(item);
                options[i] = pool[Random.Range(0, pool.Count)];
            }
            return options;
        }

        static AlchemyQuality RollQuality(CultivationRealm realm)
        {
            var (whiteCutoff, blueCutoff, purpleCutoff) = realm == CultivationRealm.QiRefining
                ? (800, 950, 995)
                : (600, 900, 990);
            int roll = Random.Range(0, 1000);
            return roll < whiteCutoff ? AlchemyQuality.White
                : roll < blueCutoff ? AlchemyQuality.Blue
                : roll < purpleCutoff ? AlchemyQuality.Purple
                : AlchemyQuality.Orange;
        }
    }
}
