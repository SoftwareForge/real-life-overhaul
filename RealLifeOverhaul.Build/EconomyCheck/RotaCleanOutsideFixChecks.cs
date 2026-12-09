using System;
using RealLifeOverhaul.Economy;

// Small fixes after cleaning outside the opening hours: a cleaner one hour short may take a lone hour on a new day (only a cleaner
// with no hours yet is kept from one, as Mend would drop it); the day table names who works in a closed hour; the Day view's ruler
// reaches every shift of the day.
internal static partial class Program
{
    private static void RotaCleanOutsideFixes()
    {
        RotaCleanLoneHour();
        RotaCleanFixSources();
    }

    // One till and one cleaning station open Monday and Tuesday 10 to 14; the cleaner may work only 10 to 14 and has Monday's four hours.
    private static RotaCase RotaCleanLoneCase(int least, int most)
    {
        RotaCase c = RotaShopCase(1, 1, 1);
        c.Problem.Can[1] = 50;
        RotaOpenHours(c, 0x03, 10, 14);
        c.Problem.Worker[0].Demands = new[]
        {
            RotaAsk(RotaDemandKind.Hours, 1, least, most), RotaAsk(RotaDemandKind.NoHours, 1, 0, 0, RotaGapHours(0, 10) | RotaGapHours(14, 24))
        };
        return c;
    }

    private static RotaFit RotaCleanLoneFit(RotaCase c, RotaPlan plan)
    {
        var fit = new RotaFit();
        fit.Begin(c.Shop, c.Problem, c.Shop.Open, plan);
        while (!fit.Step())
        {
        }
        return fit;
    }

    private static void RotaCleanLoneHour()
    {
        // Least as most: on a new day every hour is alone (the hour beside it would be one too many), and Mend keeps it.
        RotaCase same = RotaCleanLoneCase(5, 5);
        var plan = new RotaPlan();
        plan.Size(2);
        for (int h = 10; h < 14; h++)
        {
            plan.At[h * 2 + 1] = 0;
        }
        RotaFit fit = RotaCleanLoneFit(same, plan);
        int single, split;
        RotaPieces(plan, 1, out single, out split);
        Check(fit.HoursOf(0) == 5 && RotaHoursOf(plan, 0, 1) == 1 && single == 1,
            "rota clean outside: a cleaner of five hours exactly with Monday's four takes a lone hour on Tuesday and keeps it (" + fit.HoursOf(0) + " hours, " + single + " alone)");

        // Least below most, both hours beside Tuesday 10:00 barred (9:00 they will not work, 11:00 to 14:00 somebody left alone holds).
        RotaCase blocked = RotaCleanLoneCase(5, 10);
        for (int h = 11; h < 14; h++)
        {
            blocked.Shop.Taken[(24 + h) * 2 + 1] = true;
        }
        plan.Size(2);
        for (int h = 10; h < 14; h++)
        {
            plan.At[h * 2 + 1] = 0;
        }
        fit = RotaCleanLoneFit(blocked, plan);
        Check(fit.HoursOf(0) == 5 && plan.At[(24 + 10) * 2 + 1] == 0,
            "rota clean outside: a cleaner one hour short whose only hour left is alone on a new day takes it (" + fit.HoursOf(0) + " hours)");

        // No hours yet: Monday 12:00, the busiest, is alone (11:00 and 13:00 are held), so Mend would drop it; Tuesday's hour grows instead.
        RotaCase none = RotaCleanLoneCase(1, 8);
        none.Shop.Taken[11 * 2 + 1] = none.Shop.Taken[13 * 2 + 1] = true;
        plan.Size(2);
        fit = RotaCleanLoneFit(none, plan);
        RotaPieces(plan, 1, out single, out split);
        Check(fit.HoursOf(0) >= 2 && single == 0 && RotaHoursOf(plan, 0, 0) == 0,
            "rota clean outside: a cleaner with no hours is given no lone hour Mend would drop, but a shift that grows (" + fit.HoursOf(0) + " hours, " + single + " alone)");
    }

    // A rule holds for the source and fails for a variant of it, so the rule can see what it guards.
    private static void RotaCleanFixRule(string what, string code, Func<string, bool> rule, string from, string to)
    {
        string variant = code.Replace(from, to);
        Check(rule(code), "rota clean outside: " + what);
        Check(variant != code && !rule(variant), "rota clean outside: a variant breaking it is found (" + what + ")");
    }

    private static void RotaCleanFixSources()
    {
        string week = SurveySource("CompanyApp.RotaWeek.cs"), live = ModSource(@"Ui\Company\CompanyLive.Rota.cs").Replace("\r\n", "\n");
        const string closedWho = "row.D = !open ? (who.Length > 0 ? CompanyText.T(\"reallife_rota_hour_closed_who\", \"who\", who) : CompanyText.T(\"reallife_rota_closed\"))\n"
                                 + "                    : who.Length > 0 ? who : CompanyText.T(\"reallife_rota_hour_nobody_at_work\");";
        Func<string, bool> dayTable = c => MemberText(c, "private void RotaDay(").Contains(closedWho);
        RotaCleanFixRule("the day table names who works in a closed hour, says Closed where nobody does, and an open hour as before", week, dayTable,
            "who.Length > 0 ? CompanyText.T(\"reallife_rota_hour_closed_who\"", "false ? CompanyText.T(\"reallife_rota_hour_closed_who\"");
        RotaCleanFixRule("(a closed hour with nobody still says Closed)", week, dayTable, ": CompanyText.T(\"reallife_rota_closed\"))", ": string.Empty)");
        bool keys = true;
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(LocalesFolder(), code + ".json"));
            keys &= text.Contains("\"reallife_rota_hour_closed_who\": \"") && text.Contains("{who}");
        }
        Check(keys, "rota clean outside: the closed hour's text is there in English, Portuguese and Chinese");

        Func<string, bool> board = c =>
        {
            string m = MemberText(c, "private UiBoardModel BoardOf(");
            return SurveyOrder(m, "last = last == 0 ? 24 : Math.Min(24, last + 1);", "int lo = first, hi = last;",
                       "if (v >= 0 && v < sheet.Workers.Count && v < sheet.Problem.Workers)", "first = Math.Min(first, i / stations % RotaCatalogue.Hours);",
                       "last = Math.Max(last, i / stations % RotaCatalogue.Hours + 1);", "var hours = new string[last - first + 1];")
                   && m.Contains("for (int i = dd * RotaCatalogue.Hours * stations; i < (dd + 1) * RotaCatalogue.Hours * stations; i++)")
                   && m.Contains("FirstHour = first, LastHour = last, Hours = hours, OpenFrom = lo * 60, OpenTo = hi * 60,");
        };
        RotaCleanFixRule("the Day view's ruler reaches every shift of the day, its open hours stay the opening hours and one beside", live, board,
            "OpenFrom = lo * 60, OpenTo = hi * 60,", "OpenFrom = first * 60, OpenTo = last * 60,");
        RotaCleanFixRule("(and the ruler is widened before its hours are written)", live, board,
            "first = Math.Min(first, i / stations % RotaCatalogue.Hours);", "first = Math.Min(first, first);");
    }
}
