using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Open Roles' drawing (Tech/People/RolesApp.*): every page there was is still reached, the raise and the move still reach whom the table shows, a shortage's
// button opens a filled-in ad, and the words of the new parts in three languages. Run with --tech-todo.
internal static partial class Program
{
    private static readonly string[] RolesNewKeys =
    {
        "reallife_roles_missing_find", "reallife_roles_missing_client", "reallife_roles_missing_product", "reallife_roles_missing_support", "reallife_roles_missing_customers",
        "reallife_roles_missing_testers", "reallife_roles_missing_sellers", "reallife_roles_missing_work", "reallife_roles_missing_none", "reallife_roles_ad_reason_client",
        "reallife_roles_ad_reason_product", "reallife_roles_ad_reason", "reallife_roles_ad_reason_firm", "reallife_roles_wait_offers", "reallife_roles_wait_raises", "reallife_roles_wait_seats",
        "reallife_roles_wait_applicants", "reallife_roles_waiting_none", "reallife_roles_sec_missing", "reallife_roles_sec_waiting", "reallife_roles_sec_team", "reallife_roles_button_switches",
        "reallife_roles_button_roles", "reallife_roles_button_managers", "reallife_roles_state_offer_day", "reallife_roles_state_asks_day", "reallife_roles_state_burnout",
        "reallife_roles_file_sec_waits", "reallife_roles_file_sec_work", "reallife_roles_file_sec_skills", "reallife_roles_file_sec_pay"
    };

    private static bool RolesLine(ViewLine l, string key, params string[] values) =>
        l != null && l.Key == key && Array.TrueForAll(values, v => l.Pairs != null && Array.IndexOf(l.Pairs, v) >= 0);

    private static void RolesSources()
    {
        string app = ModSource(@"Tech\People\RolesApp.cs"), team = ModSource(@"Tech\People\RolesApp.Team.cs"), over = ModSource(@"Tech\People\RolesApp.Overview.cs");
        string moves = ModSource(@"Tech\People\RolesApp.Moves.cs"), hiring = ModSource(@"Tech\People\RolesApp.Hiring.cs");
        string todo = ModSource(@"Tech\TechDirector.Todo.cs"), todoDo = ModSource(@"Tech\TechDirector.TodoDo.cs");
        string write = MethodText(team, "private TableSpec WriteTeam("), file = MethodText(team, "private void WriteFile("), pages = MethodText(over, "private bool WriteTeamPage(");
        string overview = MethodText(over, "private void WriteOverview(");
        Check(team.Contains("private void WriteSwitches(InfoBox box)") && moves.Contains("private void WriteMoveRoles(InfoBox box)") && moves.Contains("private void WriteManagers(InfoBox box)")
              && InOrder(pages, "case PagePay:", "WriteSwitches(box);", "case PageMoves:", "WriteMoveRoles(box);", "case PageManagers:", "WriteManagers(box);")
              && pages.Contains("\"reallife_roles_button_back\", () => Page(0))") && Occurrences(team + moves + over, "WriteSwitches(box);") == 1
              && Occurrences(team + moves + over, "WriteMoveRoles(box);") == 1 && Occurrences(team + moves + over, "WriteManagers(box);") == 1,
            "roles sources: pay, change roles and managers are pages of their own, today's code, with a way back");
        Check(InOrder(overview, "\"reallife_roles_button_switches\", () => Page(PagePay)", "\"reallife_roles_button_roles\", () => Page(PageMoves)",
                  "\"reallife_roles_button_managers\", () => Page(PageManagers)")
              && overview.Contains("_director.ManagersOn"),
            "roles sources: the three buttons below the team, managers only where they run");
        Check(write.Contains("case PageCareer: WriteCareer(box, picked, day, year); break;") && write.Contains("case PageContract: WriteContract(box, picked, day, year); break;")
              && file.Contains("() => Page(PageCareer)") && file.Contains("() => Page(PageContract)") && file.Contains("\"common_close\", ClosePick"),
            "roles sources: a person's file still leads to their career and their contract");
        string rows = ModSource(@"Tech\People\RolesApp.TeamRows.cs");
        Check(write.Contains("TableSpec team = TeamSpec;") && write.Contains("TableFilter businesses = team.Filters[0];")
              && write.Contains("TableFilter byState = team.FilterCount > 1 ? team.Filters[1] : null;")
              && write.Contains("(team.Panel == null || team.Panel.Passes(row.Flags))") && InOrder(write, "if (shown)", "_raiseIds.Add(p.Id);")
              && rows.Contains("row.Pinned = waits;") && write.Contains("KeepOrdered();"),
            "roles sources: the move reaches whom the business filter and the filter panel show; who waits is pinned and filtered like the rest (TableSpec.PinsFollowFilters)");
        Check(InOrder(write, "TeamOrder(people);", "for (int n = 0; n < people.Count; n++)", "Person person = people[_teamOrder[n]];")
              && InOrder(write, "_picked = null;", "if (WriteTeamPage(box))", "WriteOverview(box, people.Count, leaving, morale);"),
            "roles sources: rows in the order of who waits, the overview with nothing picked");
        Check(InOrder(file, "box.Title(person.Name);", "WriteWaits(box, person, day, offer);", "box.Section(\"reallife_roles_file_sec_work\");", "box.Section(\"reallife_roles_file_sec_skills\");",
                  "box.Section(\"reallife_roles_file_sec_pay\");") && MethodText(over, "private void WriteWaits(").Contains("box.ButtonRow(card)")
              && MethodText(over, "private void WriteWaits(").Contains("RolesOverview.WaitDay(p, day, false)")
              && Occurrences(team + over, "_director.AnswerRival(key, true)") == 1 && Occurrences(team + over, "_director.GiveRise(key, ask)") == 1,
            "roles sources: what waits for an answer stands on top in its own card with its buttons, the rest in cards");
        string acts = MethodText(todoDo, "private bool TodoActs(");
        Check(acts.Contains("case TodoAct.NewAd:") && acts.Contains("OpenAdFor(p.Short)") && acts.Contains("OpenAdFor(p.Place, p.Arg)") && !acts.Contains("the role is chosen there"),
            "roles sources: every new ad of the list and the pages goes through OpenAdFor");
        string open = MethodText(todo, "internal void OpenAdFor(RoleShort s)"), want = MethodText(todo, "private bool WantAd(");
        Check(open.Contains("WantAdFor(s)") && open.Contains("OpenRoles(TabJobs, RolesApp.NewAdRow)") && want.Contains("RolesOverview.AdLevel(role)") && want.Contains("RolesOverview.Reason(")
              && want.Contains("_rolesView.WantAd(place, role,") && MethodText(todo, "internal bool WantAdFor(RoleShort s)").Contains("s.RoleFor("),
            "roles sources: the ad opens on Jobs with the role, the place, the middle level and the reason");
        string newAd = MethodText(hiring, "private void WriteNewAd(");
        Check(app.Contains("internal void WantAd(string place, int role, int level, string reason)") && InOrder(newAd, "_adWanted", "_adPlace = i;", "box.Title(", "_adReason")
              && newAd.Contains("_adReason = null;") && MethodText(app, "private void RowClicked(").Contains("_adReason = null;"),
            "roles sources: the new ad takes the place and says why at the top, until it is posted or another row is picked");
        string press = MethodText(over, "private void OverviewPress(");
        Check(press.Contains("_director.WantAdFor(p.Short)") && press.Contains("Go(TechDirector.TabJobs, NewAdRow)") && press.Contains("TechDirector.TabApplicants")
              && press.Contains("Go(TechDirector.TabTeam, p.Pick)") && MethodText(over, "private void WriteOverview(").Contains("RolesOverview.Missing(")
              && MethodText(over, "private void WriteOverview(").Contains("RolesOverview.Waiting("),
            "roles sources: Missing now and Waiting for you are the list's, and a press stays in the app");
        Check(MethodText(ModSource(@"Tech\Todo\TodoRules.cs"), "public static void Finish(").Contains("RolesOverview.Gather(list);")
              && ModSource(@"Tech\Todo\TodoLines.cs").Contains("press.Short = r != null && r.Count == count ? r :"),
            "roles sources: the shortages are kept before the rows are grouped, and a new ad's button carries its own");
    }

    private static void RolesColumnsKept()
    {
        var t = RealLifeOverhaul.Tech.RolesColumns.Team;
        var old = RealLifeOverhaul.Tech.RolesColumns.TeamWithoutPanel;
        string keys = string.Empty;
        for (int i = 0; i < t.Count; i++)
        {
            keys += t.Columns[i].TitleKey.Replace("reallife_roles_col_", string.Empty) + ",";
        }
        Check(keys == "name,role_level,main,skill_a,skill_b,pay_going,morale,state," && t.Columns[7].Right && t.FilterCount == 1 && t.Filters[0].AllKey == "reallife_tab_all_businesses"
              && t.Panel != null && t.Panel.Groups == 3 && t.Panel.SwitchesIn(0) == 8 && t.Panel.SwitchesIn(1) == 3 && t.Panel.SwitchesIn(2) == 3 && t.PinsFollowFilters
              && old.FilterCount == 2 && old.Filters[1].KindKeys.Length == 4 && old.Panel == null && old.PinsFollowFilters && old.Count == t.Count
              && RealLifeOverhaul.Tech.RolesColumns.Waiting == 0 && t.FirstColumn < 0,
            "roles columns: name, role and level, main, both skills, pay against going, morale, state; the business filter and the panel (or the states' drop-down without it); rows in the order written (" + keys + ")");
    }

    private static void RolesTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("roles texts", words, codes))
        {
            return;
        }
        string sources = ModSource(@"Tech\People\RolesApp.Overview.cs") + ModSource(@"Tech\People\RolesApp.Team.cs") + ModSource(@"Tech\People\RolesApp.TeamRows.cs")
                         + ModSource(@"Tech\Todo\RolesOverview.cs");
        foreach (string key in RolesNewKeys)
        {
            Check(sources.Contains("\"" + key + "\""), "roles texts: " + key + " is used");
            for (int l = 0; l < ModLanguages.Required && l < codes.Length; l++)
            {
                bool there = words[l].TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
                Check(there && string.Join(",", TodoNamesIn(text)) == string.Join(",", TodoNamesIn(words[0][key])), "roles texts: " + key + " is written in " + codes[l] + " with the same names");
                if (!there)
                {
                    continue;
                }
                string bare = System.Text.RegularExpressions.Regex.Replace(text, @"\{\w+\}", "00");
                bool sentence = key.EndsWith("_none", StringComparison.Ordinal) || key.Contains("_ad_reason");
                Check(text.IndexOf('–') < 0 && text.IndexOf('—') < 0 && !text.Contains(" - ") && bare.Length <= (sentence ? 120 : 32),
                    "roles texts: " + key + " in " + codes[l] + " is short and has no dash (" + text + ")");
                Check(l == 0 || text != words[0][key], "roles texts: " + key + " in " + codes[l] + " is no English copy (" + text + ")");
            }
        }
    }
}
