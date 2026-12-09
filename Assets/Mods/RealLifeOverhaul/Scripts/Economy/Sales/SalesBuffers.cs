using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The safety margin on a week's sales, in percent: one for everything, and an override per business type. Overrides are kept
    /// for types the player no longer has, so they are back when a business of that type is opened again. Game-free.
    /// </summary>
    public sealed class SalesBuffers
    {
        public const int Default = 20;
        public const int Most = 200;
        public const int Step = 5;

        public int All = Default;
        public readonly Dictionary<string, int> ByType = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>The buffer of a business type: its override, else the global one.</summary>
        public int For(string type)
        {
            return type != null && ByType.TryGetValue(type, out int percent) ? percent : All;
        }

        /// <summary>0 to <see cref="Most"/>, snapped to the nearest <see cref="Step"/>.</summary>
        public static int Clamp(int percent)
        {
            int p = Math.Max(0, Math.Min(Most, percent));
            return (int)Math.Round(p / (double)Step, MidpointRounding.AwayFromZero) * Step;
        }
    }
}
