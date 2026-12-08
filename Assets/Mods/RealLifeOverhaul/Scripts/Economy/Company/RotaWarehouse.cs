using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A warehouse as one shop's rounds count it (RotaGame.ReadRounds, RotaStockRun): its stock and what comes in a week are shared
    /// among the stops it serves by their targets, contracts and imports add on a Monday and a target import tops it up, and a
    /// product a route of the player's brings into it is never short there: the rota plans no factories or routes between warehouses.
    /// Game-free.
    /// </summary>
    public static class RotaWarehouse
    {
        /// <summary>A stop's share of <paramref name="units"/>: its target <paramref name="mine"/> of all the targets served; the whole for one stop.</summary>
        public static int Share(int units, long mine, long all)
        {
            if (units <= 0)
            {
                return 0;
            }
            if (all <= 0 || mine >= all)
            {
                return units;
            }
            return (int)((long)units * Math.Max(0L, mine) / all);
        }

        /// <summary>What a round that needs <paramref name="need"/> takes from a warehouse holding <paramref name="store"/>; all of it where a route fills the warehouse.</summary>
        public static int Give(int store, int need, bool fed)
        {
            return fed ? Math.Max(0, need) : Math.Max(0, Math.Min(store, need));
        }

        /// <summary>
        /// A warehouse after 8:00 on a Monday: the contracts' and imports' <paramref name="adds"/> come first (the game's wholesale
        /// deliveries, then its imports), then a target import tops it up to <paramref name="upTo"/>.
        /// </summary>
        public static int Restocked(int store, int adds, int upTo)
        {
            return (int)Math.Min(int.MaxValue, Math.Max((long)store + Math.Max(0, adds), upTo));
        }

        /// <summary>
        /// Units an import brings a week (ImportPartnership.DoDeliveries): only while it is on, repeats and has its purchasing agent,
        /// at most the importer's weekly limit (<paramref name="limit"/>, 0: none).
        /// </summary>
        public static int Import(bool active, bool repeating, bool agent, int amount, int limit)
        {
            if (!active || !repeating || !agent || amount <= 0)
            {
                return 0;
            }
            return limit > 0 ? Math.Min(amount, limit) : amount;
        }
    }
}
