using System;
using System.Globalization;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A stop's own figures for one product on the game's Logistics Managers page: what the stop holds of it and what it sold of it a day
    /// over the last week, and where the two columns stand right of "Runs out in" (StopSalesPage). Game-free: the page hands it the
    /// order history's days and sales and the widths it measured, so the kit can use the same maths.
    /// </summary>
    internal static class StopSales
    {
        public const int Days = 7;            // the week the average is over; today is left out, its record still fills
        public const string Nothing = "–";    // a stop with no figure of its own: not the player's shop, a factory, an exporter

        public const int Hidden = 0, Combined = 1, Columns = 2;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Whether the stop's sales are read: the player's own business with takings, not a factory and not an exporter.</summary>
        public static bool Sells(bool exporter, bool business, bool factory) => !exporter && business && !factory;

        /// <summary>Whether the stop's stock is read: a place of the player's that the goods are delivered into, not sold off at.</summary>
        public static bool Holds(bool found, bool mine, bool exporter) => found && mine && !exporter;

        /// <summary>A day of the order history inside the week before today.</summary>
        public static bool InWeek(int day, int today) => day < today && day >= today - Days;

        /// <summary>The week's days with a record, one bit a day.</summary>
        public static int Seen(int seen, int day, int today) => InWeek(day, today) ? seen | (1 << (today - 1 - day)) : seen;

        public static int DaysSeen(int seen)
        {
            int n = 0;
            for (int bits = seen & ((1 << Days) - 1); bits != 0; bits &= bits - 1)
            {
                n++;
            }
            return n;
        }

        /// <summary>Sold a day over the days of the week the stop has a record for (a shop opened three days ago: those three).</summary>
        public static float PerDay(int sold, int seen)
        {
            int days = DaysSeen(seen);
            return days > 0 ? Math.Max(0, sold) / (float)days : 0f;
        }

        /// <summary>A day's sales in tenths, what the page compares to write only on a change.</summary>
        public static int Tenths(float perDay) => (int)Math.Round(Math.Max(0f, perDay) * 10f, MidpointRounding.AwayFromZero);

        /// <summary>Under ten with a fraction to one place ("3.4"), else whole ("41"); none read: <see cref="Nothing"/>.</summary>
        public static string Figure(int tenths)
        {
            if (tenths < 0)
            {
                return Nothing;
            }
            return tenths < 100 && tenths % 10 != 0 ? (tenths / 10f).ToString("0.0", Inv) : ((tenths + 5) / 10).ToString(Inv);
        }

        public static string Stock(int count) => count < 0 ? Nothing : count.ToString(Inv);

        // ------------------------------------------------------------------------------------------------- the columns

        /// <summary>Where a text's words stand in its rect: align -1 left, 0 centre, 1 right.</summary>
        public static void Span(int align, float xMin, float xMax, float width, out float start, out float end)
        {
            width = Math.Max(0f, Math.Min(width, xMax - xMin));
            start = align > 0 ? xMax - width : align == 0 ? (xMin + xMax - width) / 2f : xMin;
            end = start + width;
        }

        /// <summary>Two columns where the room right of "Runs out in" holds both, else one combined label, else none.</summary>
        public static int Form(float room, float column, float both, float gap)
        {
            if (room >= column * 2f + gap * 3f)
            {
                return Columns;
            }
            return room >= both + gap * 2f ? Combined : Hidden;
        }

        /// <summary>
        /// The columns' centres and width, close right of <paramref name="left"/> (the end of "Runs out in"'s words): a gap first, each at
        /// most a little wider than its words, so a wide card does not spread them apart.
        /// </summary>
        public static void Place(float left, float right, int form, float column, float both, float gap, out float first, out float second, out float width)
        {
            float room = right - left;
            width = form == Columns ? Math.Min((room - gap * 3f) / 2f, column + gap * 3f) : form == Combined ? Math.Min(room - gap * 2f, both + gap * 3f) : 0f;
            first = left + gap + width / 2f;
            second = form == Columns ? first + width + gap : first;
        }
    }
}
