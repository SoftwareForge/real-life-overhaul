using System;
using System.Collections.Generic;

// The app's side of the Rota page's summary, its people rows, a person picked and the link, read as source; each rule is
// shown to fail for a variant that breaks it. Then the texts in the three required languages.
internal static partial class Program
{
    private static void RotaBriefSources()
    {
        string plans = SurveySource("CompanyApp.RotaPlans.cs"), week = SurveySource("CompanyApp.RotaWeek.cs"), rota = SurveySource("CompanyApp.Rota.cs");
        string brief = SurveySource("CompanyApp.RotaBrief.cs"), shorts = SurveySource("CompanyApp.RotaShort.cs"), link = SurveySource("CompanyApp.RotaLink.cs");
        string page = MemberText(plans, "private void RotaPlans(");
        BriefRule("the business's page leads its box with the summary of the advised plan, before Customers", plans,
            c => SurveyOrder(MemberText(c, "private void RotaPlans("), "box.TitleLink(at.Name, () => OpenBizMan(at.Reg));", "RotaSummary(box, sheet, l.Recommended, false);",
                "box.Section(\"reallife_ibox_sec_customers\");"),
            "RotaSummary(box, sheet, l.Recommended, false);", "RotaSummary(box, sheet, 0, false);");
        BriefRule("a person picked on the business's page has the box to themselves, in the advised plan", plans,
            c => SurveyOrder(MemberText(c, "private void RotaPlans("), "RotaYourPeople(sheet, l.Recommended, ref selected);",
                "if (who >= 0 && RotaPerson(box, sheet, l.Recommended, who))", "return;", "box.TitleLink(at.Name, () => OpenBizMan(at.Reg));"),
            "if (who >= 0 && RotaPerson(box, sheet, l.Recommended, who))", "if (who >= 0 && RotaPerson(box, sheet, 0, who))");
        BriefRule("with a person picked a plan clicked opens with that person in it: the details follow the plan", plans,
            c => MemberText(c, "private void RotaPlans(").Contains("TableRow row = Row(person ? RotaBrief.PersonIn(place, i, RotaIdOf(sheet, who)) : \"rung:\" + place + \":\" + i);"),
            "person ? RotaBrief.PersonIn(place, i, RotaIdOf(sheet, who)) : ", string.Empty);
        BriefRule("the plans' What it needs is the short form; the sentence is the summary's note", plans,
            c => MemberText(c, "private void RotaPlans(").Contains("row.Set(5, RotaNeedsShort(sheet, r),") && !MemberText(c, "private void RotaPlans(").Contains("RotaNeedsLine("),
            "row.Set(5, RotaNeedsShort(sheet, r),", "row.Set(5, RotaNeedsLine(sheet, r),");
        Check(MemberText(brief, "private void RotaSummary(").Contains("box.Note(RotaNeedsLine(sheet, r));"), "rota brief: the plan's whole sentence stands in its summary");
        BriefRule("a plan's page has its own summary and its own person", week,
            c => SurveyOrder(MemberText(c, "private void RotaPlan("), "if (who >= 0 && RotaPerson(box, sheet, index, who))", "box.Title(RotaPlanName(sheet, r));",
                "RotaSummary(box, sheet, index, true);", "box.Section(\"reallife_ibox_sec_week\");"),
            "RotaSummary(box, sheet, index, true);", "RotaSummary(box, sheet, sheet.Ladder.Recommended, true);");
        BriefRule("a plan page's people open in the box, hires do not", week,
            c => MemberText(c, "private void RotaPlan(").Contains("string id = hired ? \"who\" + w : RotaBrief.PersonIn(place, index, RotaIdOf(sheet, w));")
                 && MemberText(c, "private void RotaPlan(").Contains("row.Pick = !hired;"),
            "row.Pick = !hired;", "row.Pick = true;");
        BriefRule("the people rows are picked by person, in the plan they are shown for, and stay selected", brief,
            c => SurveyOrder(MemberText(c, "private void RotaYourPeople("), "string id = RotaBrief.Person(place, RotaIdOf(sheet, w));", "row.Pick = true;", "selected = id == _pick ? id : selected;"),
            "row.Pick = true;", "row.Pick = false;");
        BriefRule("the people rows are short: asks, hours against the ask, demands", brief,
            c => SurveyOrder(MemberText(c, "private void RotaYourPeople("), "RotaAsksShort(sheet.Problem.Worker[w])", "RotaRangeShort(sheet, plan, w, out CellTone tone)",
                "RotaDemandShort(sheet, plan, w)"),
            "RotaDemandShort(sheet, plan, w)", "RotaDemandState(sheet, plan, w)");
        BriefRule("a person pick is read before the plan and day picks, and goes to its page with the person", rota,
            c => SurveyOrder(MemberText(c, "partial void WriteRota("), "bool onWho = RotaBrief.Parse(_pick,", "bool onDay = !onWho &&",
                "RotaPlan(box, sheet, rung, who, ref selected);", "RotaPlans(box, sheet, who, ref selected);"),
            "bool onDay = !onWho &&", "bool onDay = ");
        BriefRule("Back from a person returns to the summary of the page they were picked on", brief,
            c => MemberText(c, "private bool RotaPerson(").Contains("back = RotaBrief.BackOf(_pick) ?? \"rota:\" + sheet.Place.Place")
                 && MemberText(c, "private bool RotaPerson(").Contains("InfoBox.Button(buttons, InfoBox.Additional, \"reallife_co_back\", () => RotaGo(back));"),
            "() => RotaGo(back)", "() => RotaGo(null)");
        BriefRule("a person's details give every text whole, their hours by day and the link while employed", brief,
            c => SurveyOrder(MemberText(c, "private bool RotaPerson("), "RotaAsks(worker)", "RotaRange(sheet, r, w, out CellTone tone)", "RotaDemandState(sheet, r, w)",
                     "RotaBrief.DayMask(r.Plan, w, d)", "bool employed = RotaEmployed(id) != null;", "if (employed)", "() => RotaOpenPerson(id)"),
            "if (employed)", "if (true)");
        BriefRule("the summary's names open the person, on the page it is written on", brief,
            c => MemberText(c, "private void RotaNames(").Contains("string pick = onPlan ? RotaBrief.PersonIn(place, index, RotaIdOf(sheet, w)) : RotaBrief.Person(place, RotaIdOf(sheet, w));")
                 && MemberText(c, "private void RotaNames(").Contains("() => RotaGo(pick)"),
            "() => RotaGo(pick)", "() => RotaGo(null)");
        BriefRule("the summary's rows are Missing, Not needed, No hours, Plan, Not needed's and No hours' people a button each", brief,
            c => SurveyOrder(MemberText(c, "private void RotaSummary("), "\"reallife_rota_brief_missing\"", "\"reallife_rota_brief_unneeded\"",
                "RotaNames(box, card, sheet, _rotaUnneeded, index, onPlan);", "string noHours = RotaNoHoursWords(sheet, r);", "\"reallife_rota_brief_nohours\"",
                "RotaNames(box, card, sheet, _rotaNoHours, index, onPlan);", "\"reallife_rota_brief_plan\""),
            "RotaNames(box, card, sheet, _rotaNoHours, index, onPlan);", string.Empty);
        BriefRule("a hire rung's first row is To hire in plain tone, any other rung's is Missing; the note for a hire worth more follows it", brief,
            c => SurveyOrder(MemberText(c, "private void RotaSummary("), "RotaBrief.FirstRow(r) == RotaBrief.FirstHire", "box.Row(\"reallife_rota_brief_tohire\", missing ?? nobody);",
                "bool warns = RotaBrief.MissingWarns(l, index);",
                "box.Row(\"reallife_rota_brief_missing\", missing ?? nobody, missing == null ? CellTone.Green : warns ? CellTone.Yellow : CellTone.Plain);",
                "if (missing != null && !warns)", "box.Note(CompanyText.T(\"reallife_rota_brief_no_better\"));",
                "int pays = RotaBrief.HirePaysMore(l, index);", "box.Note(CompanyText.T(\"reallife_rota_brief_pays_more\", \"plan\", RotaPlanName(sheet, l.Rungs[pays])));",
                "string unneeded = RotaUnneededWords(sheet, r);"),
            "RotaBrief.FirstRow(r) == RotaBrief.FirstHire", "false");
        // The owner's rule: what the advised week as it is leaves open is no warning anywhere on the page, nor in the weekly alert.
        BriefRule("the page's header chip with the uncovered hours is plain where the week as it is is advised", plans,
            c => MemberText(c, "private void RotaPlans(").Contains("bool nowAdvised = RotaBrief.AsItIsAdvised(l);")
                 && MemberText(c, "private void RotaPlans(").Contains("at.Staff == 0 ? CellTone.Red : gaps ? (nowAdvised ? CellTone.Plain : CellTone.Yellow) : CellTone.Green);"),
            "gaps ? (nowAdvised ? CellTone.Plain : CellTone.Yellow)", "gaps ? CellTone.Yellow");
        BriefRule("the page's covered-hours meter is plain, not yellow, where the week as it is is advised", plans,
            c => MemberText(c, "private void RotaPlans(").Contains("sheet.Now.CoveredHours >= sheet.Now.WantedHours ? CellTone.Green : nowAdvised ? CellTone.Plain : CellTone.Yellow);"),
            "? CellTone.Green : nowAdvised ? CellTone.Plain : CellTone.Yellow);", "? CellTone.Green : CellTone.Yellow);");
        BriefRule("the plans table's unmanned hours of the advised week as it is are plain, the other rungs' stay yellow", plans,
            c => SurveyOrder(MemberText(c, "private void RotaPlans("), "bool unmannedWarns = unmanned && !(nowAdvised && i == 0);", "unmannedWarns ? TableRow.Yellow : TableRow.Plain);"),
            "unmanned && !(nowAdvised && i == 0)", "unmanned");
        BriefRule("the page's line of unmanned open hours is plain where the week as it is is advised", plans,
            c => MemberText(c, "private void RotaPlans(").Contains("now.LostUnmanned.ToString()),\n                        nowAdvised ? CellTone.Plain : CellTone.Yellow);"),
            "now.LostUnmanned.ToString()),\n                        nowAdvised ? CellTone.Plain : CellTone.Yellow);", "now.LostUnmanned.ToString()),\n                        CellTone.Yellow);");
        BriefRule("the weekly alert of open hours with nobody at work skips a business whose survey advises the week as it is", SurveySource("CompanyDirector.Rota.cs"),
            c => SurveyOrder(MemberText(c, "partial void RotaAlerts("), "place.GapHours > 0", "StaffSurveyStatus.GapsMatter(SurveyOf(place.Place))", "Alert(RotaAlertKind,"),
            "&& StaffSurveyStatus.GapsMatter(SurveyOf(place.Place))", string.Empty);
        BriefRule("Missing never lists the paying station hours nobody covers; only the week as it is says its hours, in sum", brief,
            c => !MemberText(c, "private string RotaMissingWords(").Contains("\"reallife_rota_brief_open\"") && MemberText(c, "private string RotaMissingWords(").Contains("\"reallife_rota_brief_open_all\""),
            "\"reallife_rota_brief_open_all\"", "\"reallife_rota_brief_open\"");
        BriefRule("No hours is a row only when somebody has none, never a Nobody", brief,
            c => MemberText(c, "private void RotaSummary(").Contains("if (noHours != null)") && !MemberText(c, "private void RotaSummary(").Contains("noHours ?? nobody"),
            "if (noHours != null)", "if (true)");
        BriefRule("No hours names those left out for their own hours (RotaBrief.NoHours), with the reason", brief,
            c => SurveyOrder(MemberText(c, "private string RotaNoHoursWords("), "_rotaNoHours.Clear();", "if (!RotaBrief.NoHours(r, w, sheet.Fixed))",
                "_rotaNoHours.Add(w);", "\"reallife_rota_brief_nohours_person\"", "\"reallife_rota_brief_nohours_any\""),
            "RotaBrief.NoHours(r, w, sheet.Fixed)", "RotaBrief.NotNeeded(r, w, sheet.Fixed)");
        BriefRule("the link opens MyEmployees as the game's own notification does, only for somebody still employed and not in a time skip", link,
            c => SurveyOrder(MemberText(c, "internal static bool RotaShowEmployee("), "EmployeeInstance person = RotaEmployed(id);",
                     "person == null ||", "RotaTimeSkip(uis)", "BizManUnsaved.Nameless(menu)", "return false;", "menu.ShowApp(AppName.MyEmployees);", "if (menu.myEmployees.isActiveAndEnabled)",
                     "menu.myEmployees.DelayShowEmployee(person);")
                 && MemberText(c, "internal static EmployeeInstance RotaEmployed(").Contains("!p.IsCandidate")
                 && MemberText(c, "private static bool RotaTimeSkip(").Contains("machine.canvas != null && machine.canvas.isActiveAndEnabled"),
            "person == null ||", string.Empty);
        BriefRule("the link checks the game's own refusal first: unsaved BizMan settings of a business with no name go to the Staff page", link,
            c => MemberText(c, "internal static bool RotaShowEmployee(").Contains("|| BizManUnsaved.Nameless(menu))")
                 && ModSource(@"Core\GameUi\BizManUnsaved.cs").Contains("internal static bool Nameless(FullMenu menu)"),
            "|| BizManUnsaved.Nameless(menu))", ")");
        BriefRule("a person pick names the employee and is resolved by id, gone is the page's own box", rota,
            c => SurveyOrder(MemberText(c, "partial void WriteRota("), "out string whoId);", "int who = onWho ? RotaWorkerOf(sheet, whoId) : -1;",
                "RotaPlan(box, sheet, rung, who, ref selected);", "RotaPlans(box, sheet, who, ref selected);"),
            "RotaWorkerOf(sheet, whoId)", "0");
        BriefRule("Missing merges the groups of one profession before it is written", brief,
            c => SurveyOrder(MemberText(c, "private string RotaMissingWords("), "RotaBrief.Missing(r, sheet.Workers.Count, sheet.Shop.Groups, _rotaShort);",
                "RotaBrief.MergeByName(_rotaShort, g => RotaGame.GroupSkill(sheet, g));", "for (int i = 0; i < _rotaShort.Count; i++)"),
            "RotaBrief.MergeByName(_rotaShort, g => RotaGame.GroupSkill(sheet, g));", string.Empty);
        BriefRule("past the summary's buttons the rest are said, not dropped", brief,
            c => SurveyOrder(MemberText(c, "private void RotaNames("), "i < who.Count && i < RotaBriefNames", "if (who.Count > RotaBriefNames)",
                "\"reallife_rota_brief_more\""),
            "if (who.Count > RotaBriefNames)", "if (false)");
        BriefRule("the link falls back to the mod's Staff page", link,
            c => MemberText(c, "private void RotaOpenPerson(").Contains("if (!RotaShowEmployee(id))") && MemberText(c, "private void RotaOpenPerson(").Contains("OpenStaff(\"emp:\" + id);"),
            "OpenStaff(\"emp:\" + id);", string.Empty);
        Check(!plans.Contains("private void RotaYourPeople(") && page.Length > 0 && SurveyLines(plans) <= 450 && SurveyLines(brief) <= 400 && SurveyLines(shorts) <= 400 && SurveyLines(link) <= 400
              && SurveyLines(week) <= 400 && SurveyLines(rota) <= 400, "rota brief: the files stay in size");
        RotaTitleLinks(plans, rota);
    }

    // The business's name in the box's title opens its own page in the game's BizMan; a header used again is plain again.
    private static void RotaTitleLinks(string plans, string rota)
    {
        const string Link = "box.TitleLink(at.Name, () => OpenBizMan(at.Reg));";
        BriefRule("the business's page has its name as a link to its BizMan page", plans,
            c => MemberText(c, "private void RotaPlans(").Split(Link).Length == 3 && !c.Contains("box.Title(at.Name);"), Link, "box.Title(at.Name);");
        BriefRule("the business with no rota sheet has its name as a link too", rota, c => c.Contains(Link), Link, "box.Title(at.Name);");
        string parts = ModSource(@"Core\GameUi\InfoBox.Parts.cs").Replace("\r\n", "\n");
        BriefRule("a header used again drops the link it had", parts,
            c => SurveyOrder(MemberText(c, "public TMP_Text Header("), "link.onClick.RemoveAllListeners();", "link.enabled = false;", "title.raycastTarget = false;"),
            "link.onClick.RemoveAllListeners();", string.Empty);
        BriefRule("the title link listens only when it was given a click", parts,
            c => SurveyOrder(MemberText(c, "public TMP_Text TitleLink("), "if (click == null)", "return title;", "link.onClick.AddListener("),
            "if (click == null)", "if (false)");
    }

    // A rule holds for the source and fails for a variant of it, so the rule can see what it guards.
    private static void BriefRule(string what, string code, Func<string, bool> rule, string from, string to)
    {
        string variant = code.Replace(from, to);
        Check(rule(code), "rota brief: " + what);
        Check(variant != code && !rule(variant), "rota brief: a variant breaking it is found (" + what + ")");
    }

    private static readonly string[] BriefKeys =
    {
        "reallife_rota_st_hire_item", "reallife_rota_brief_sec", "reallife_rota_brief_missing", "reallife_rota_brief_unneeded", "reallife_rota_brief_plan",
        "reallife_rota_brief_nobody", "reallife_rota_brief_hire", "reallife_rota_brief_tohire", "reallife_rota_brief_pays_more", "reallife_rota_brief_no_better", "reallife_rota_brief_open_all", "reallife_rota_brief_person",
        "reallife_rota_brief_person_any", "reallife_rota_brief_covered", "reallife_rota_brief_do_now", "reallife_rota_brief_do_same", "reallife_rota_brief_do_fill",
        "reallife_rota_brief_do_use", "reallife_rota_brief_do_hours", "reallife_rota_brief_do_hire", "reallife_rota_brief_do_none", "reallife_rota_brief_sec_person",
        "reallife_rota_brief_skills", "reallife_rota_brief_wage", "reallife_rota_brief_asks", "reallife_rota_brief_hours", "reallife_rota_brief_sec_why",
        "reallife_rota_brief_unneeded_line", "reallife_rota_brief_sec_days", "reallife_rota_brief_day_off", "reallife_rota_brief_day", "reallife_rota_brief_gone",
        "reallife_rota_brief_open_person", "reallife_rota_brief_more", "reallife_rota_brief_nohours", "reallife_rota_brief_nohours_person",
        "reallife_rota_brief_nohours_any"
    };

    private static readonly string[] ShortKeys =
    {
        "reallife_rota_short_ask_range", "reallife_rota_short_ask_least", "reallife_rota_short_ask_most", "reallife_rota_short_ask_days", "reallife_rota_short_ask_free",
        "reallife_rota_short_ask_not", "reallife_rota_short_range", "reallife_rota_short_not_needed", "reallife_rota_short_no_room", "reallife_rota_short_unmet_short",
        "reallife_rota_short_unmet_station", "reallife_rota_short_unmet_needed", "reallife_rota_short_needs_now", "reallife_rota_short_needs_same",
        "reallife_rota_short_needs_rota", "reallife_rota_short_needs_hours", "reallife_rota_short_needs_hire", "reallife_rota_short_left", "reallife_rota_short_outside"
    };

    // A bullet glued to the end of the line before it (".- ") is a bullet written twice by a faulty edit.
    private static bool GuideDoubled(string guide) => guide.Contains(".- ") || guide.Contains("。- ");

    private static void RotaBriefLocales()
    {
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> t = LocaleFile(code);
            int missing = 0, longShort = 0, stops = 0;
            foreach (string k in BriefKeys)
            {
                missing += t.TryGetValue(k, out string v) && v.Length > 0 ? 0 : 1;
            }
            foreach (string k in ShortKeys)
            {
                if (!t.TryGetValue(k, out string v) || v.Length == 0)
                {
                    missing++;
                    continue;
                }
                longShort += v.Length > 32 ? 1 : 0;
                stops += ".。".IndexOf(v[v.Length - 1]) >= 0 ? 1 : 0;
            }
            string guide = t["reallife_guide_economy_rota"];
            Check(!GuideDoubled(guide) && GuideDoubled(guide.Replace("\n- ", ".- ")), "rota brief (" + code + "): the guide holds no bullet run into the line before it, and a variant that does is found");
            Check(missing == 0 && longShort == 0 && stops == 0, "rota brief (" + code + "): the summary's and the short cells' texts are there, the short ones short and bare ("
                  + missing + " missing, " + longShort + " long, " + stops + " with a stop)");
        }
        var en = LocaleFile("en");
        string cell = en["reallife_rota_short_range"].Replace("{hours}", "6").Replace("{asks}", en["reallife_rota_short_ask_range"].Replace("{least}", "10").Replace("{most}", "30"));
        string person = en["reallife_rota_brief_person"].Replace("{name}", "Neil Bruno").Replace("{hours}", "0").Replace("{asks}", "10-30 h");
        string noHours = en["reallife_rota_brief_nohours_person"].Replace("{name}", "Neil Bruno").Replace("{hours}", "0").Replace("{asks}", "10-30 h");
        Check(en["reallife_rota_brief_nohours"] == "No hours" && noHours == "Neil Bruno: 0 of 10-30 h, their hours don't fit the opening",
            "rota brief: No hours says the hours against the ask and why (" + noHours + ")");
        Check(cell == "6 of 10-30 h" && person == "Neil Bruno: 0 h, asks 10-30 h" && en["reallife_rota_short_not_needed"] == "Not needed"
              && en["reallife_rota_short_unmet_short"] == "Not enough work" && en["reallife_rota_brief_do_fill"] == "Fill the rota writes it.",
            "rota brief: the spec's own examples read as written (" + cell + "; " + person + ")");
    }
}
