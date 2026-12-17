using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The words of a <see cref="StaffSurvey"/> in the Rota list's cells. Game-free: each text is given its format
    /// (a locale text with {count}, {roles}, {role}, {names}) by the caller.
    /// </summary>
    public static class StaffSurveyCells
    {
        public const string Dash = "–";    // nothing to show
        public const string Wait = "…";    // not worked out yet
        public const int NamesMost = 3;         // names listed in Surplus before "+N"
        public const int PartTag = 4;           // in Hire's tags, the one for a role hired part time

        /// <summary>"2 · Cashier, Stocker"; "4+ · ..." when the ladder ran to its limit; a dash when no hire pays.</summary>
        public static string Hire(StaffSurvey s, string format) => Hire(s, format, null);

        /// <summary>
        /// The same with a role's reason where its hires do not pay in money (<see cref="StaffSurvey.HireFor"/>): <paramref name="tags"/>
        /// by reason, each with {role} ("Cleaner (for cleaning)"); after them, at <see cref="PartTag"/>, a role whose hires are all
        /// part time ("Cleaner, part time"), put in before the reason. Null or a null tag: the role alone.
        /// </summary>
        public static string Hire(StaffSurvey s, string format, string[] tags)
        {
            if (s == null || s.HireCount <= 0)
            {
                return Dash;
            }
            string count = s.HireCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + (s.HireMore ? "+" : string.Empty);
            var roles = new StringBuilder();
            for (int i = 0; i < s.HireGroups.Length; i++)
            {
                int why = i < s.HireFor.Length ? s.HireFor[i] : StaffSurvey.HirePays;
                string tag = tags != null && why > 0 && why < PartTag && why < tags.Length ? tags[why] : null;
                string part = tags != null && i < s.HirePart.Length && s.HirePart[i] && PartTag < tags.Length ? tags[PartTag] : null;
                string role = part != null ? part.Replace("{role}", s.HireGroups[i]) : s.HireGroups[i];
                roles.Append(i > 0 ? ", " : string.Empty).Append(tag != null ? tag.Replace("{role}", role) : role);
            }
            return format.Replace("{count}", count).Replace("{roles}", roles.ToString());
        }

        /// <summary>"3 Cashier, 1 Stocker"; a dash when no head is short.</summary>
        public static string Short(StaffSurvey s, string itemFormat)
        {
            if (s == null || s.Short.Length == 0)
            {
                return Dash;
            }
            var text = new StringBuilder();
            for (int i = 0; i < s.Short.Length; i++)
            {
                text.Append(i > 0 ? ", " : string.Empty)
                    .Append(itemFormat.Replace("{count}", s.Short[i].count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace("{role}", s.Short[i].role));
            }
            return text.ToString();
        }

        /// <summary>"Anna +$420/wk"; with more swaps the best and a count of the rest ("Anna +$420/wk, +2"); a dash when none.</summary>
        public static string Replace(StaffSurvey s, string format, System.Func<long, string> money)
        {
            if (s == null || s.Swaps.Length == 0)
            {
                return Dash;
            }
            SurveySwap best = s.Swaps[0];
            string text = format.Replace("{name}", best.Name).Replace("{amount}", money(best.Gain));
            return s.Swaps.Length > 1 ? text + ", +" + (s.Swaps.Length - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : text;
        }

        /// <summary>"2: Anna, Ben"; past <see cref="NamesMost"/> names the rest is a count ("5: A, B, C, +2"); a dash when nobody is.</summary>
        public static string Surplus(StaffSurvey s, string format)
        {
            if (s == null || s.Surplus.Length == 0)
            {
                return Dash;
            }
            int shown = System.Math.Min(NamesMost, s.Surplus.Length);
            string names = string.Join(", ", s.Surplus, 0, shown);
            if (s.Surplus.Length > shown)
            {
                names += ", +" + (s.Surplus.Length - shown).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            return format.Replace("{count}", s.Surplus.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace("{names}", names);
        }
    }
}
