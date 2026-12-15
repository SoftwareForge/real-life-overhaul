using System;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The formats of a status (locale texts with {hours}, {who}, {count}, {role}, {amount}) and how money is written.</summary>
    public sealed class StaffSurveyWords
    {
        public string Gaps = "{hours}", Hire = "{who}", HireItem = "{count} {role}", Surplus = "{count}", Idle = "{count}", Clean = "{hours}", Better = "+{amount}", Optimal = string.Empty;
        public string Floor = "{hours}", Fill = "{amount}";
        public Func<long, string> Money = hundredths => (hundredths / 100).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A business's status in the Rota list's Rota column: its worst open issue in that issue's tone, the others after
    /// <see cref="Join"/>. Worst first: red uncovered hours (not where the ladder advises the week as it is), orange a hire
    /// worth it, orange surplus, yellow people not on the rota yet whom the best week gives hours, yellow cleaning the rota as
    /// it is leaves short of the dirt (or the open hours it leaves too dirty), yellow shifts nobody works that cost it
    /// (never called a gain), yellow a better plan with the people there are; green "Optimal" when none; a grey dash
    /// without staff or before the row is worked out. Heads short where no hire pays colour nothing. Game-free.
    /// </summary>
    public static class StaffSurveyStatus
    {
        public const string Join = " · ";
        public const long BetterFloor = 10000;   // $100 a week, in hundredths...
        public const int BetterPercent = 2;      // ...or this share of the week as it is, whichever is more

        /// <summary>What the best week with the people there are must add to the week as it is to be a better plan.</summary>
        public static long BetterLeast(long asItIs) => Math.Max(asItIs * BetterPercent / 100, BetterFloor);

        /// <summary>True when the row's best week with the people there are is a better plan than the week as it is.</summary>
        public static bool Better(StaffSurvey s) => s != null && s.Ready && s.BestGain >= BetterLeast(s.AsItIs) * (s.Hurdle ? RotaHold.HurdleTimes : 1);

        /// <summary>True when filling the shifts nobody works wins back as much as a better plan must add.</summary>
        public static bool Fills(StaffSurvey s) => s != null && s.Ready && s.GapLoss >= BetterLeast(s.AsItIs);

        /// <summary>
        /// True when uncovered hours are an issue: always before the row is worked out (or where the planner cannot plan), but not
        /// where the ladder advises the week as it is, since nothing could be changed for the better.
        /// </summary>
        public static bool GapsMatter(StaffSurvey s) => s == null || !s.Ready || !s.AsItIsAdvised;

        /// <summary>The column's sort key: the worst highest; NaN (last) for the grey dash.</summary>
        public static double Rank(CellTone tone)
        {
            switch (tone)
            {
                case CellTone.Red: return 4;
                case CellTone.Orange: return 3;
                case CellTone.Yellow: return 2;
                case CellTone.Green: return 1;
                default: return double.NaN;
            }
        }

        public const double Band = 1e12;   // a tone's band of the sort key: the severity within it stays below
        private const long IdleBand = 10000000000L;   // within yellow: people not on the rota above any gain

        /// <summary>
        /// The column's sort key with the severity within a tone: more uncovered hours, more hires (then more surplus), a larger
        /// gain first. NaN (last) for the grey dash.
        /// </summary>
        public static double Rank(CellTone tone, StaffSurvey s, int gapHours)
        {
            double level = Rank(tone);
            if (double.IsNaN(level))
            {
                return level;
            }
            bool ready = s != null && s.Ready;
            double within = tone == CellTone.Red ? Math.Max(0, gapHours)
                : tone == CellTone.Orange && ready ? s.HireSort * 1000.0 + s.Surplus.Length
                : tone == CellTone.Yellow && ready ? s.Idle.Length * IdleBand + Math.Min(Math.Max(0L, s.BestGain + s.GapLoss), IdleBand - 1)
                : 0;
            return level * Band + Math.Min(within, Band - 1);
        }

        /// <summary>
        /// The status of a business with <paramref name="staff"/> people and <paramref name="gapHours"/> uncovered hours (the places'
        /// reading, known before the row); <paramref name="s"/> may be null or not ready.
        /// </summary>
        public static string Text(StaffSurvey s, int staff, int gapHours, StaffSurveyWords w, out CellTone tone)
        {
            tone = CellTone.Grey;
            if (staff <= 0 || w == null)
            {
                return StaffSurveyCells.Dash;
            }
            var text = new StringBuilder();
            if (gapHours > 0 && GapsMatter(s))
            {
                Add(text, w.Gaps.Replace("{hours}", Count(gapHours)), CellTone.Red, ref tone);
            }
            bool ready = s != null && s.Ready;
            if (ready && s.HireBy.Length > 0)
            {
                Add(text, w.Hire.Replace("{who}", Who(s, w.HireItem)), CellTone.Orange, ref tone);
            }
            if (ready && s.Surplus.Length > 0)
            {
                Add(text, w.Surplus.Replace("{count}", Count(s.Surplus.Length)), CellTone.Orange, ref tone);
            }
            if (ready && s.Idle.Length > 0)
            {
                Add(text, w.Idle.Replace("{count}", Count(s.Idle.Length)), CellTone.Yellow, ref tone);
            }
            if (ready && s.CleanShort > 0)
            {
                Add(text, (s.FloorKnown ? w.Floor : w.Clean).Replace("{hours}", Count(s.CleanShort)), CellTone.Yellow, ref tone);
            }
            if (ready && Fills(s))
            {
                Add(text, w.Fill.Replace("{amount}", w.Money != null ? w.Money(s.GapLoss) : Count(s.GapLoss / 100)), CellTone.Yellow, ref tone);
            }
            if (ready && Better(s))
            {
                Add(text, w.Better.Replace("{amount}", w.Money != null ? w.Money(s.BestGain) : Count(s.BestGain / 100)), CellTone.Yellow, ref tone);
            }
            if (text.Length > 0)
            {
                return text.ToString();
            }
            if (!ready)
            {
                return StaffSurveyCells.Dash;
            }
            tone = CellTone.Green;
            return w.Optimal;
        }

        // The first issue gives the tone: they come worst first.
        private static void Add(StringBuilder text, string issue, CellTone of, ref CellTone tone)
        {
            text.Append(text.Length > 0 ? Join : string.Empty).Append(issue);
            tone = tone == CellTone.Grey ? of : tone;
        }

        // "2 Cashier, 1 Stocker"; one plus after it all when the ladder stopped at its limit (more may pay).
        private static string Who(StaffSurvey s, string itemFormat)
        {
            var who = new StringBuilder();
            for (int i = 0; i < s.HireBy.Length; i++)
            {
                who.Append(i > 0 ? ", " : string.Empty).Append(itemFormat.Replace("{count}", Count(s.HireBy[i].count)).Replace("{role}", s.HireBy[i].role));
            }
            return who.Append(s.HireMore ? "+" : string.Empty).ToString();
        }

        private static string Count(long n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
