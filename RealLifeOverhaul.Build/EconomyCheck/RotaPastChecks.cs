using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.GameUi;

// The honest plus (Scripts/Economy/Company/RotaPast.cs): what a plan adds only by filling shifts nobody works is a gap, not a
// gain; after somebody left the best week is set against the one before. Then the overview's row (the gap apart from a
// better plan, those the week does better without as surplus), the pages read as source, and the texts.
internal static partial class Program
{
    private static void RotaPastChecks()
    {
        RotaPlusParts();
        RotaMemoryNotes();
        RotaMemoryForgets();
        RotaPastSurvey();
        RotaPastSources();
        RotaPastLocales();
    }

    // The week as it is (open and manned hours, net), a rota for the hours kept and the best week, in whole money.
    private static RotaLadderResult PlusLadder(int hours, int manned, long now, long fill, long best, int mode = RotaMode.StaffFirst)
    {
        var l = new RotaLadderResult { Count = 2, Recommended = 1, Mode = mode };
        l.Rungs[0].Kind = RotaRungKind.AsItIs;
        l.Rungs[1].Kind = RotaRungKind.Best;
        l.Rungs[0].Sum.Hours = hours;
        l.Rungs[0].Sum.Manned = manned;
        l.Rungs[0].Sum.Net = now * 100;
        l.FillSum.Net = fill * 100;
        l.Rungs[1].Sum.Net = best * 100;
        l.Rungs[1].Gain = (best - now) * 100;
        return l;
    }

    private static string PlusText(RotaLadderResult l, RotaPast past = null)
    {
        RotaPlus p = RotaPlus.Of(l, l.Rungs[1], past);
        return p.Gap / 100 + " gap, " + p.Gain / 100 + " gain";
    }

    private static void RotaPlusParts()
    {
        Check(PlusText(PlusLadder(100, 100, 1000, 5000, 9000)) == "0 gap, 8000 gain", "rota plus: with every open hour manned and nobody gone, all of it is a gain");
        Check(PlusText(PlusLadder(100, 80, 1000, 5000, 9000)) == "4000 gap, 4000 gain", "rota plus: with open hours nobody works, what a rota for those hours brings is the gap, the rest a gain");
        Check(PlusText(PlusLadder(100, 80, 1000, 12000, 9000)) == "8000 gap, 0 gain", "rota plus: the gap is never more than the plan adds");
        Check(PlusText(PlusLadder(100, 80, 1000, 500, 9000)) == "0 gap, 8000 gain", "rota plus: a rota worth no more than the week as it is fills nothing");
        Check(PlusText(PlusLadder(100, 80, 9000, 9500, 8000)) == "0 gap, -1000 gain", "rota plus: a plan worth less has no gap");
        // Keystone Gifts LH as the owner had it: 173,210 after the first firing, 200,057 the best week, 173,210 + 26,847.
        var past = new RotaPast { Day = 210, Names = new[] { "Neil" }, AsItIs = 19800000, Best = 20160700 };
        Check(PlusText(PlusLadder(115, 115, 173210, 0, 200057), past) == "24790 gap, 2057 gain",
            "rota plus: after somebody left, what the week before had is the gap, even with somebody at work in every hour (" + PlusText(PlusLadder(115, 115, 173210, 0, 200057), past) + ")");
        past.AsItIs = 100;
        Check(PlusText(PlusLadder(100, 80, 1000, 5000, 9000), past) == "4000 gap, 4000 gain", "rota plus: the fuller of the two weeks counts");
        Check(!new RotaPlus { Gap = RotaLadder.GainLeast - 1 }.Fills && new RotaPlus { Gap = RotaLadder.GainLeast }.Fills && !new RotaPlus { Gain = RotaLadder.GainLeast - 1 }.Gains
              && new RotaPlus { Gain = RotaLadder.GainLeast }.Gains, "rota plus: either part is worth a word from what a hire must add");
    }

    private static string PastText(RotaPast p) => p == null ? "none" : p.Day + ": " + string.Join(", ", p.Names) + " " + p.AsItIs / 100 + "/" + p.Best / 100;

    private static void KeepWeek(RotaMemory m, int day, string who, long now, long best, int mode = RotaMode.StaffFirst, string place = "p")
    {
        var ids = new string[who.Length];
        var names = new string[who.Length];
        for (int i = 0; i < who.Length; i++)
        {
            ids[i] = "id-" + who[i];
            names[i] = who[i].ToString();
        }
        m.Keep(place, day, ids, names, PlusLadder(100, 100, now, now, best, mode));
    }

    private static void RotaMemoryNotes()
    {
        var m = new RotaMemory();
        KeepWeek(m, 5, "ABCD", 190, 200);
        Check(m.Of("p", 5) == null && m.Of("q", 5) == null && m.Of(null, 5) == null, "rota past: the first plans of a business are set against nothing");
        KeepWeek(m, 5, "DCBA", 191, 201);
        Check(m.Of("p", 5) == null, "rota past: the same people in another order are nobody gone");
        KeepWeek(m, 6, "ABD", 170, 205);
        Check(PastText(m.Of("p", 6)) == "6: C 191/201", "rota past: somebody gone is set against the last plans with them (" + PastText(m.Of("p", 6)) + ")");
        KeepWeek(m, 6, "ABD", 204, 205);
        Check(PastText(m.Of("p", 6)) == "6: C 191/201", "rota past: and stays so once the rota is filled");
        KeepWeek(m, 6, "AB", 140, 198);
        Check(PastText(m.Of("p", 6)) == "6: C, D 191/201", "rota past: a second one the same day joins the note, against the week before both (" + PastText(m.Of("p", 6)) + ")");
        KeepWeek(m, 8, "A", 90, 150);
        Check(PastText(m.Of("p", 8)) == "8: B 140/198", "rota past: one on a later day starts a note of its own (" + PastText(m.Of("p", 8)) + ")");
        KeepWeek(m, 8, "AX", 90, 150, RotaMode.StaffFirst, "q");
        Check(PastText(m.Of("p", 8)) == "8: B 140/198" && m.Of("q", 8) == null, "rota past: each business has its own");
    }

    private static void RotaMemoryForgets()
    {
        Func<RotaMemory> left = () =>
        {
            var k = new RotaMemory();
            KeepWeek(k, 5, "ABC", 190, 200);
            KeepWeek(k, 5, "AB", 170, 195);
            return k;
        };
        RotaMemory m = left();
        Check(m.Of("p", 5 + RotaMemory.DaysMost) != null && m.Of("p", 6 + RotaMemory.DaysMost) == null && m.Of("p", 4) == null, "rota past: a note is told for a week, never before its day");
        KeepWeek(m, 6, "ABX", 170, 195);
        Check(m.Of("p", 6) == null, "rota past: somebody new is another business, so the note goes");
        m = left();
        KeepWeek(m, 6, "AX", 170, 195);
        Check(m.Of("p", 6) == null, "rota past: one out and one in is a swap, not a dismissal to judge");
        m = left();
        KeepWeek(m, 6, "AB", 170, 195, RotaMode.Lean);
        Check(m.Of("p", 6) == null, "rota past: plans made in the other mode are not set against each other");
        m = left();
        m.Clear();
        Check(m.Of("p", 5) == null, "rota past: a load forgets it");
        KeepWeek(m, 5, "A", 1, 2);
        Check(m.Of("p", 5) == null, "rota past: and the first plans after it are set against nothing");
        m.Keep("p", 5, null, null, null);
        m.Keep("p", 5, new string[] { null, "" }, new string[] { null, null }, PlusLadder(1, 1, 1, 1, 1));
        m.Keep("p", 5, new string[0], new string[0], new RotaLadderResult());
        Check(PastText(m.Of("p", 5)) == "5: A 1/2", "rota past: people without an id and an empty ladder never fault it (" + PastText(m.Of("p", 5)) + ")");
    }

    private static void RotaPastSurvey()
    {
        string[] names = { "Anna", "Ben", "Cleo" };
        RotaLadderResult l = PlusLadder(100, 80, 10000, 40000, 42000);
        for (int i = 0; i < 2; i++)
        {
            l.Rungs[i].Size(3);
            l.Rungs[i].Sum = new RotaWeekSum { Hours = 100, Manned = i == 0 ? 80 : 100, Net = i == 0 ? 1000000 : 4200000 };
            l.Rungs[i].HoursOf[0] = l.Rungs[i].HoursOf[1] = l.Rungs[i].HoursOf[2] = 35;
        }
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null);
        string text = SvStatus(s, 3, 20, out CellTone tone);
        Check(s.GapLoss == 3000000 && s.BestGain == 200000 && text == "Uncovered hours: 20 · Fill gaps: $30000 a week · Better plan: +$2000 a week" && tone == CellTone.Red,
            "rota past: the overview says the gap apart from the better plan (" + text + ")");
        l.Rungs[1].Sum.Net = 4000000;
        s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null);
        text = SvStatus(s, 3, 0, out tone);
        Check(text == "Fill gaps: $30000 a week" && tone == CellTone.Yellow && !StaffSurveyStatus.Better(s), "rota past: a plan that only fills gaps is no better plan (" + text + ")");
        l.Rungs[0].Sum.Manned = 100;
        var past = new RotaPast { Day = 5, Names = new[] { "Dan" }, AsItIs = 3900000, Best = 4100000 };
        s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null, null, past);
        Check(s.GapLoss == 2900000 && s.BestGain == 100000, "rota past: after a dismissal the overview's gap is what the week before had");
        l.Lets[0] = new RotaLet { Worker = 1, Gain = 50000, Hours = 35 };
        l.LetCount = 1;
        s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null, null, past);
        Check(s.Surplus.Length == 1 && s.Surplus[0] == "Ben" && SvStatus(s, 3, 0, out tone).StartsWith("Surplus: 1", StringComparison.Ordinal) && tone == CellTone.Orange,
            "rota let go: the overview counts who the week does better without as surplus (" + SvStatus(s, 3, 0, out _) + ")");
        l.Rungs[1].HoursOf[1] = 0;
        s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null);
        Check(s.Surplus.Length == 1, "rota let go: somebody in both lists is counted once");
    }

    private static void RotaPastSources()
    {
        string page = SurveySource("CompanyApp.RotaPlus.cs"), plans = SurveySource("CompanyApp.RotaPlans.cs"), week = SurveySource("CompanyApp.RotaWeek.cs"),
            survey = SurveySource("CompanyDirector.Survey.cs"), live = ModSource(@"Ui\Company\CompanyLive.Rota.cs").Replace("\r\n", "\n");
        BriefRule("the advice says a gap instead of the usual line, then what a departure did", plans,
            c => SurveyOrder(MemberText(c, "private void RotaAdvice("), "if (!RotaGapAdvice(box, sheet))", "reallife_rota_advice_none", "RotaPastLine(box, sheet);", "RotaLadder.Loses(l)"),
            "if (!RotaGapAdvice(box, sheet))", "if (true)");
        BriefRule("the plans' table and a plan's page split the plus too", plans + week,
            c => c.Contains("RotaGainCell(row, sheet, i);") && c.Contains("RotaGainLines(box, sheet, index);") && !c.Contains("\"reallife_rota_plan_gain\""),
            "RotaGainCell(row, sheet, i);", "row.Set(4, CompanyText.T(\"reallife_rota_plan_gain\"));");
        BriefRule("a gap is a warning and a gain green", page,
            c => SurveyOrder(MemberText(c, "private bool RotaGapAdvice("), "box.Line(gap, CellTone.Yellow);", "box.Line(gain, CellTone.Green);"), "box.Line(gap, CellTone.Yellow);", "box.Line(gap, CellTone.Green);");
        BriefRule("every finished ladder is kept before its row is summed up, with the note it makes, and a load forgets all", survey,
            c => SurveyOrder(MemberText(c, "private void SurveyKeep("), "if (sheet.Shop.HasCustomers)", "_rotaMemory.Keep(place.Place, Save.Day, ids, names, sheet.Ladder);", "StaffSurvey.Summarize(", "RotaPastOf(sheet)")
                 && MemberText(c, "private void SurveyStop()").Contains("_rotaMemory.Clear();"), "_rotaMemory.Clear();", string.Empty);
        BriefRule("the kit's face has the same words", live,
            c => c.Contains("CompanyApp.RotaAdviceNote(sheet, d.RotaPastOf(sheet), p.AdviceNote)") && c.Contains("Gain = CompanyApp.RotaGainWords(sheet, i, d.RotaPastOf(sheet))") && c.Contains("CompanyApp.RotaLetLine(sheet, l.Lets[i])"),
            "CompanyApp.RotaAdviceNote(", "string.Concat(");
        Check(SurveyLines(page) <= 250 && SurveyLines(SurveySource("RotaPast.cs")) <= 200 && SurveyLines(SurveySource("RotaLadder.LetGo.cs")) <= 250, "rota past: the new files stay in size");
    }

    private static void RotaPastLocales()
    {
        var places = new (string key, string[] words)[]
        {
            ("reallife_rota_plan_fills", new[] { "{amount}" }), ("reallife_rota_gap_advice", new[] { "{plan}", "{amount}" }), ("reallife_rota_gap_more", new[] { "{amount}" }),
            ("reallife_rota_gap_fills", new[] { "{amount}" }), ("reallife_rota_past_less", new[] { "{names}", "{amount}" }), ("reallife_rota_past_more", new[] { "{names}", "{amount}" }),
            ("reallife_rota_past_same", new[] { "{names}" }), ("reallife_rota_brief_let", new string[0]), ("reallife_rota_brief_let_line", new[] { "{who}", "{hours}" }),
            ("reallife_rota_brief_let_note", new string[0]), ("reallife_rota_brief_let_notes", new string[0]), ("reallife_rota_brief_let_person", new[] { "{amount}" }),
            ("reallife_rota_brief_let_person_after", new[] { "{names}", "{amount}" }), ("reallife_rota_st_fill", new[] { "{amount}" })
        };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            var t = LocaleFile(code);
            string bad = null;
            foreach ((string key, string[] words) in places)
            {
                bool ok = t.TryGetValue(key, out string v) && v.Length > 0 && !v.Contains("–") && !v.Contains("—");
                for (int i = 0; ok && i < words.Length; i++)
                {
                    ok &= v.Contains(words[i]);
                }
                bad = ok ? bad : bad ?? key;
            }
            Check(bad == null && !GuideDoubled(t["reallife_guide_economy_rota"]), "rota past (" + code + "): the texts are there with their places for words (" + bad + ")");
        }
        var en = LocaleFile("en");
        string row = en["reallife_rota_brief_let_line"].Replace("{who}", en["reallife_rota_sv_replace"].Replace("{name}", "Neil Bruno").Replace("{amount}", "$420")).Replace("{hours}", "35");
        Check(row == "Neil Bruno +$420/wk: works 35 h, but the others cover what pays; nobody needed in their place", "rota let go: a row reads (" + row + ")");
    }
}
