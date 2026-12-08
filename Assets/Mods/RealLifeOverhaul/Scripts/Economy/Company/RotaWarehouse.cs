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
        /// deliveries, then its imports), then its target imports top it up to <paramref name="upTo"/>, no more than their
        /// weekly limits allow in all (<paramref name="cap"/>; ImportProduct.GetAmountToBuy, line after line).
        /// </summary>
        public static int Restocked(int store, int adds, int upTo, int cap)
        {
            long s = (long)store + Math.Max(0, adds);
            s += Math.Min(Math.Max(0L, upTo - s), Math.Max(0, cap));
            return (int)Math.Min(int.MaxValue, s);
        }

        /// <summary>
        /// Units an import line brings a week at most (ImportPartnership.DoDeliveries): only while it is on, repeats and has its
        /// purchasing agent; where the game limits the item (<paramref name="limited"/>) no more than the importer's weekly
        /// <paramref name="limit"/>, nothing for a limit of 0.
        /// </summary>
        public static int Import(bool active, bool repeating, bool agent, int amount, bool limited, int limit)
        {
            if (!active || !repeating || !agent || amount <= 0)
            {
                return 0;
            }
            return limited ? Math.Max(0, Math.Min(amount, limit)) : amount;
        }

        /// <summary>
        /// A target import line of <paramref name="amount"/> that may bring <paramref name="units"/> a week (<see cref="Import"/>):
        /// the warehouse's level is the highest such amount, and the lines' units add up to what they may bring in all.
        /// </summary>
        public static void TargetLine(int amount, int units, ref int upTo, ref long cap)
        {
            if (units > 0)
            {
                upTo = Math.Max(upTo, amount);
                cap += units;
            }
        }
    }
}
