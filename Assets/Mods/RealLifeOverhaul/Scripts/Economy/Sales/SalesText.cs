using System;
using System.Globalization;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The figures of the sales overview as they stand where the player orders (the purchasing agents' cell, the deliveries note). Game-free.</summary>
    internal static class SalesText
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>"412 → 495" (sold, then need); just the sold figure when the need is not known (a made good, no sheet).</summary>
        internal static string SoldNeed(int sold, int need, Func<int, string> format = null)
        {
            string soldText = Number(sold, format);
            return need < 0 ? soldText : soldText + " \u2192 " + Number(need, format);
        }

        /// <summary>A need as a note says it: a dash when it is not known.</summary>
        internal static string NeedNote(int need, Func<int, string> format = null)
        {
            return need < 0 ? "-" : Number(need, format);
        }

        private static string Number(int value, Func<int, string> format)
        {
            return format != null ? format(value) : value.ToString(Inv);
        }
    }
}
