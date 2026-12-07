using System;
using System.Globalization;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// A fund's return on what was put in (interest over the initial deposit and the additions), as the kit's EconoView and the
    /// game's own Investments page (FundReturnPage) show it, and where the game's page has room for it. Game-free.
    /// </summary>
    public static class FundReturn
    {
        /// <summary>Percent: a return within this reads as neither a gain nor a loss.</summary>
        public const float Even = 0.05f;

        /// <summary>The value row's forms: nothing, the percent alone, the money and the percent.</summary>
        public const int None = 0, Short = 1, Full = 2;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static float Percent(float invested, float interest) => invested > 0f ? interest / invested * 100f : 0f;

        /// <summary>The return with its sign to one place ("+4.2%", "-2.5%", "0.0%").</summary>
        public static string Words(float invested, float interest)
        {
            float r = Percent(invested, interest);
            string figure = Math.Abs(r).ToString("0.0", Inv) + "%";
            return r > Even ? "+" + figure : r < -Even ? "-" + figure : figure;
        }

        /// <summary>The return as a grade, 0 to 100: nothing gained 60, two in a hundred gained 100, four lost 20.</summary>
        public static int Grade(float invested, float interest) => Math.Max(0, Math.Min(100, (int)Math.Round(60f + Percent(invested, interest) * 10f)));

        /// <summary>1 a gain, -1 a loss, 0 neither, as <see cref="Words"/> signs it.</summary>
        public static int Tone(float invested, float interest)
        {
            float r = Percent(invested, interest);
            return r > Even ? 1 : r < -Even ? -1 : 0;
        }

        /// <summary>The money gained or lost with its sign, in the given money words of its size ("+$12,865", "-$310", "$0").</summary>
        public static string Change(float interest, Func<float, string> money)
        {
            float whole = (float)Math.Truncate(interest);   // the game's money words cut the cents
            string words = money(Math.Abs(whole));
            return whole >= 1f ? "+" + words : whole <= -1f ? "-" + words : words;
        }

        /// <summary>The value row's line: "+$12,865 (+7.1%)".</summary>
        public static string Line(float invested, float interest, Func<float, string> money) => Change(interest, money) + " (" + Words(invested, interest) + ")";

        /// <summary>
        /// Which form fits the value row: the label's words end at <paramref name="labelEnd"/>, the value's right edge stands at
        /// <paramref name="valueRight"/> and the return takes that edge, moving the value left by its width and a gap.
        /// </summary>
        public static int RowForm(float labelEnd, float valueRight, float valueWidth, float fullWidth, float shortWidth, float gap)
        {
            float room = valueRight - labelEnd - gap - valueWidth - gap;
            return fullWidth <= room ? Full : shortWidth <= room ? Short : None;
        }

        /// <summary>True when the fund buttons' row still fits its room with each percent beside its name; else the percents go under the names.</summary>
        public static bool TabsInline(float room, float row, float added) => room > 0f && row + added <= room;
    }
}
