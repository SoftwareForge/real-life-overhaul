using System;
using RealLifeOverhaul.Economy;

// The Rota page's Replace rows and a person's Replace line (Rota Replace phase of the ladder): which swaps a page shows (only the
// recommended plan's, the figures are measured against it), the words, their order, no row when there is none, the app's side read
// as source with a variant that must fail for each rule, and the texts in the three required languages.
internal static partial class Program
{
    private static void RotaBriefReplaceChecks()
    {
        BriefReplaceShown();
        BriefReplaceSources();
        BriefReplaceLocales();
    }

    private static RotaLadderResult BriefSwapLadder(int recommended, int rungs, params (int worker, int group, long gain, int stand)[] swaps)
    {
        var l = new RotaLadderResult();
        l.Rungs[0].Kind = RotaRungKind.AsItIs;
        l.Rungs[1].Kind = RotaRungKind.Best;
        for (int i = 2; i < rungs; i++)
        {
            l.Rungs[i].Kind = RotaRungKind.Hire;
            l.Rungs[i].Hires = i - 1;
        }
        l.Count = rungs;
        l.Recommended = recommended;
        for (int i = 0; i < swaps.Length; i++)
        {
            l.Swaps[i] = new RotaSwap { Worker = swaps[i].worker, Group = swaps[i].group, Gain = swaps[i].gain, StandInHours = swaps[i].stand };
        }
        l.SwapCount = swaps.Length;
        return l;
    }

    private static void BriefReplaceShown()
    {
        RotaLadderResult l = BriefSwapLadder(3, 4, (2, 1, 42000, 40), (0, 0, 30050, 0), (3, 2, 9000, 25));
        Check(RotaBrief.ReplaceCount(l, 3) == 3 && RotaBrief.ReplaceCount(l, 0) == 0 && RotaBrief.ReplaceCount(l, 1) == 0 && RotaBrief.ReplaceCount(l, 2) == 0,
            "rota brief replace: the swaps stand on the recommended plan only, the figures are measured against it");
        Check(RotaBrief.SwapOf(l, 3, 2) == 0 && RotaBrief.SwapOf(l, 3, 0) == 1 && RotaBrief.SwapOf(l, 3, 3) == 2 && RotaBrief.SwapOf(l, 3, 1) == -1,
            "rota brief replace: a person's swap is found in the ladder's order, best gain first");
        Check(RotaBrief.SwapOf(l, 2, 2) == -1 && RotaBrief.SwapOf(l, 0, 2) == -1 && RotaBrief.SwapOf(l, 9, 2) == -1 && RotaBrief.SwapOf(l, -1, 2) == -1,
            "rota brief replace: no person line on any plan but the recommended one");
        RotaLadderResult none = BriefSwapLadder(1, 3);
        Check(RotaBrief.ReplaceCount(none, 1) == 0 && RotaBrief.SwapOf(none, 1, 0) == -1, "rota brief replace: no swaps, no rows and no person line");
        RotaLadderResult asIs = BriefSwapLadder(0, 3, (1, 0, 8000, 40));
        Check(RotaBrief.AsItIsAdvised(asIs) && RotaBrief.ReplaceCount(asIs, 0) == 1 && RotaBrief.SwapOf(asIs, 0, 1) == 0 && RotaBrief.ReplaceCount(asIs, 1) == 0,
            "rota brief replace: where the week as it is is advised the swaps still stand on that plan, and on no other");
        Check(RotaBrief.ReplaceCount(null, 0) == 0 && RotaBrief.SwapOf(null, 0, 0) == -1, "rota brief replace: no ladder, no swaps, never a fault");
        RotaLadderResult over = BriefSwapLadder(1, 3, (0, 0, 5000, 40));
        over.SwapCount = 99;
        Check(RotaBrief.ReplaceCount(over, 1) == over.Swaps.Length, "rota brief replace: a count past the array is held to it");
    }

    private static void BriefReplaceSources()
    {
        string brief = SurveySource("CompanyApp.RotaBrief.cs"), plans = SurveySource("CompanyApp.RotaPlans.cs"), rep = SurveySource("CompanyApp.RotaReplace.cs");
        BriefRule("the summary writes the Replace rows after the No hours rows and before the Plan row", brief,
            c => SurveyOrder(MemberText(c, "private void RotaSummary("), "RotaNames(box, card, sheet, _rotaNoHours, index, onPlan);", "RotaReplaceRows(box, card, sheet, index, onPlan);",
                "\"reallife_rota_brief_plan\""),
            "RotaReplaceRows(box, card, sheet, index, onPlan);", string.Empty);
        BriefRule("the rows come from the page's own ladder, on the recommended plan only, a row per swap and its people a button each", rep,
            c => SurveyOrder(MemberText(c, "private void RotaReplaceRows("), "RotaBrief.ReplaceCount(l, index)", "_rotaReplace.Clear();", "RotaReplaceLine(sheet, l.Swaps[i])",
                "box.Row(\"reallife_rota_brief_replace\", line);", "box.RowWords(string.Empty, line);", "RotaNames(box, card, sheet, _rotaReplace, index, onPlan);"),
            "RotaBrief.ReplaceCount(l, index)", "l.SwapCount");
        BriefRule("a swap of somebody no longer on the sheet or fixed is skipped, never named", rep,
            c => SurveyOrder(MemberText(c, "private static bool RotaReplaceWho("), "w < 0", "w >= sheet.Workers.Count", "w >= sheet.Problem.Workers", "sheet.Fixed[w]"),
            "w >= sheet.Workers.Count", "w >= 99");
        BriefRule("a row says the gain as the overview does, in the same words and the same money", rep,
            c => SurveyOrder(MemberText(c, "private string RotaReplaceLine("), "CompanyText.T(\"reallife_rota_sv_replace\"", "\"name\", RotaGame.WorkerName(sheet.Workers[swap.Worker])",
                "\"amount\", RotaMoney(swap.Gain)"),
            "RotaMoney(swap.Gain)", "swap.Gain.ToString()");
        BriefRule("the reason is the wish words and the stand-in's role; a stand-in with no hours reads as hours not needed", rep,
            c => SurveyOrder(MemberText(c, "private string RotaReplaceLine("), "swap.StandInHours > 0 ? \"reallife_rota_brief_replace_line\" : \"reallife_rota_brief_replace_empty\"",
                "\"asks\", RotaReplaceAsks(sheet.Problem.Worker[swap.Worker])", "\"role\", RotaGame.GroupSkill(sheet, swap.Group)"),
            "swap.StandInHours > 0 ?", "swap.StandInHours < 0 ?");
        BriefRule("the wish words are the people rows' own, with words of their own where nothing is said", rep,
            c => SurveyOrder(MemberText(c, "private static string RotaReplaceAsks("), "RotaAsksShort(worker)", "reallife_rota_asks_any", "\"reallife_rota_brief_replace_wishes\""),
            "RotaAsksShort(worker)", "string.Empty");
        BriefRule("the rows and the person line are plain, never yellow or red: nothing is wrong with the plan", rep,
            c => !c.Contains("CellTone.") && !c.Contains("TableRow.Yellow") && !c.Contains("TableRow.Red"),
            "box.Line(", "box.Line(CellTone.Yellow, ");
        BriefRule("a person's box has a Replace line after the hours they ask and before the days", brief,
            c => SurveyOrder(MemberText(c, "private bool RotaPerson("), "RotaBrief.NotNeeded(r, w, sheet.Fixed)", "RotaReplacePerson(box, sheet, index, w);", "if (fixedHere)"),
            "RotaReplacePerson(box, sheet, index, w);", string.Empty);
        BriefRule("the person line is found by the same rule as the rows, for the plan the box is on", rep,
            c => SurveyOrder(MemberText(c, "private void RotaReplacePerson("), "RotaBrief.SwapOf(sheet.Ladder, index, w)", "swap.StandInHours > 0 ? \"reallife_rota_brief_replace_person\" : \"reallife_rota_brief_replace_person_empty\"",
                "\"amount\", RotaMoney(swap.Gain)", "box.Line("),
            "RotaBrief.SwapOf(sheet.Ladder, index, w)", "RotaBrief.SwapOf(sheet.Ladder, 0, w)");
        Check(SurveyLines(rep) <= 150 && SurveyLines(brief) <= 400 && SurveyLines(plans) <= 450 && SurveyLines(SurveySource("RotaBrief.cs")) <= 400,
            "rota brief replace: the files stay in size");
    }

    private static readonly string[] BriefReplaceKeys =
    {
        "reallife_rota_brief_replace", "reallife_rota_brief_replace_line", "reallife_rota_brief_replace_empty", "reallife_rota_brief_replace_person",
        "reallife_rota_brief_replace_person_empty", "reallife_rota_brief_replace_wishes"
    };

    private static void BriefReplaceLocales()
    {
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            var t = LocaleFile(code);
            int missing = 0, dashes = 0;
            foreach (string k in BriefReplaceKeys)
            {
                if (!t.TryGetValue(k, out string v) || v.Length == 0)
                {
                    missing++;
                    continue;
                }
                dashes += v.Contains(" - ") || v.Contains("\u2013") || v.Contains("\u2014") ? 1 : 0;
            }
            bool placeholders = t.TryGetValue("reallife_rota_brief_replace_line", out string line) && line.Contains("{who}") && line.Contains("{asks}") && line.Contains("{role}")
                && t.TryGetValue("reallife_rota_brief_replace_empty", out string empty) && empty.Contains("{who}") && empty.Contains("{asks}")
                && t.TryGetValue("reallife_rota_brief_replace_person", out string person) && person.Contains("{amount}") && person.Contains("{asks}") && person.Contains("{role}")
                && t.TryGetValue("reallife_rota_brief_replace_person_empty", out string personEmpty) && personEmpty.Contains("{amount}") && personEmpty.Contains("{asks}");
            Check(missing == 0 && dashes == 0 && placeholders, "rota brief replace (" + code + "): the texts are there with their places for words, none with a dash (" + missing + " missing, " + dashes + " dashes)");
            Check(t["reallife_guide_economy_rota"].Contains("reallife_rota_brief_replace") == false && !GuideDoubled(t["reallife_guide_economy_rota"]),
                "rota brief replace (" + code + "): the guide holds no key name and no bullet run into the line before it");
        }
        var en = LocaleFile("en");
        string who = en["reallife_rota_sv_replace"].Replace("{name}", "Margaret Louis").Replace("{amount}", "$420");
        string row = en["reallife_rota_brief_replace_line"].Replace("{who}", who).Replace("{asks}", "10-20 h, 2 days off").Replace("{role}", "Cashier");
        string empty0 = en["reallife_rota_brief_replace_empty"].Replace("{who}", who).Replace("{asks}", "10-20 h, 2 days off");
        string own = en["reallife_rota_brief_replace_person"].Replace("{amount}", "$420").Replace("{asks}", "10-20 h").Replace("{role}", "Cashier");
        Check(en["reallife_rota_brief_replace"] == "Replace" && row == "Margaret Louis +$420/wk: asks 10-20 h, 2 days off; a full-time Cashier in their place",
            "rota brief replace: the row reads as the brief gives it (" + row + ")");
        Check(empty0 == "Margaret Louis +$420/wk: asks 10-20 h, 2 days off; their hours are not needed, better left empty", "rota brief replace: a stand-in with no hours reads as hours not needed (" + empty0 + ")");
        Check(own == "Worth replacing for +$420/wk: asks 10-20 h; a full-time Cashier in their place", "rota brief replace: a person's own line (" + own + ")");
        Check(Array.IndexOf(BriefReplaceKeys, "reallife_rota_brief_replace") == 0 && !en["reallife_changes_next"].StartsWith("Nothing yet", StringComparison.Ordinal)
              && en["reallife_changes_next"].Contains("replace", StringComparison.OrdinalIgnoreCase),
            "rota brief replace: the What's new row for the next version tells of it");
    }
}
