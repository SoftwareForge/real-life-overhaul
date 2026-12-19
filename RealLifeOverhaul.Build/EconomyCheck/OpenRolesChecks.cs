using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Open Roles › Team rebuilt (docs/superpowers/plans/2026-12-19-open-roles-team.md): the table kit's filter panel over the model
// (pinned rows follow the filters where the table asks), run game-free on made-up rows.
internal static partial class Program
{
    private static void OpenRoles()
    {
        OpenRolesPanelModel(true);
        OpenRolesPanelModel(false);
        OpenRolesState();
        OpenRolesBulk();
    }

    // The state column: the most urgent first, in the owner's order, with a count of the rest that a cut never drops.
    private static void OpenRolesState()
    {
        Check(TeamStateRules.Underpaid(950, 1000) && !TeamStateRules.Underpaid(951, 1000) && !TeamStateRules.Underpaid(0, 0) && !TeamStateRules.Underpaid(1200, 1000),
            "roles: under the going rate counts from 5% under it");
        TeamFlag three = TeamFlag.Wish | TeamFlag.Asks | TeamFlag.Underpaid;
        Check(TeamStateRules.Top(three) == TeamFlag.Asks && TeamStateRules.Rest(three) == 2, "roles: a request for a rise comes before the wish and the pay, the other two counted");
        Check(TeamStateRules.Top(TeamFlag.Course) == TeamFlag.Course && !TeamStateRules.Attention(TeamFlag.Course) && TeamStateRules.Attention(TeamFlag.Underpaid)
              && TeamStateRules.Top(TeamFlag.None) == TeamFlag.None && TeamStateRules.Top(TeamFlag.CanRise | TeamFlag.OnSite) == TeamFlag.None
              && TeamStateRules.Rest(TeamFlag.CanCourse | TeamFlag.Hybrid) == 0,
            "roles: a course under way is no call for attention, and what may be given or where they work is no state");
        TeamFlag[] order = { TeamFlag.Offer, TeamFlag.Leaving, TeamFlag.Asks, TeamFlag.Promote, TeamFlag.Sick, TeamFlag.NoDesk, TeamFlag.NoShift, TeamFlag.Worn,
            TeamFlag.Wish, TeamFlag.Underpaid, TeamFlag.Course };
        bool ordered = true;
        for (int i = 0; i < order.Length; i++)
        {
            for (int j = i + 1; j < order.Length; j++)
            {
                ordered &= TeamStateRules.Top(order[i] | order[j]) == order[i];
            }
        }
        Check(ordered, "roles: the state's order is the owner's: deadlines, then problems, then the wish, then the pay, a course last");
        Check(TeamStateRules.Text("Wants Hybrid", 2, 40) == "Wants Hybrid +2" && TeamStateRules.Text("Settled", 0, 40) == "Settled", "roles: the state names the most urgent and how many more");
        string cut = TeamStateRules.Text(new string('a', 60), 3, 20);
        Check(cut.Length == 20 && cut.EndsWith(" +3") && cut.Contains("..."), "roles: a long state is cut in its words, never in its count (" + cut + ")");
        string wide = TeamStateRules.Text(new string('\u5DE5', 30), 4, 20);
        Check(wide.EndsWith(" +4") && wide.Contains("...") && wide.Length < 20, "roles: Chinese words count double when the state is cut (" + wide + ")");
    }

    private static void OpenRolesPanelModel(bool follow)
    {
        var panel = new FilterPanelSpec().Group("g", ("a", 1UL), ("b", 2UL));
        panel.Set(0, 0, true);
        TableSpec spec = new TableSpec("Check", follow ? "Pins follow" : "Pins stay").Column("name", 300f, TableSort.Text, flexible: true).Filter("all");
        spec.Panel = panel;
        spec.PinsFollowFilters = follow;
        var rows = new List<TableRow>
        {
            OpenRolesRow("pinned none", 0UL, true),
            OpenRolesRow("pinned a", 1UL, true),
            OpenRolesRow("a", 1UL, false),
            OpenRolesRow("none", 0UL, false),
            OpenRolesRow("b", 2UL, false)
        };
        var model = new TableModel();
        model.Begin(spec, rows);
        model.Apply();
        var shown = new List<string>();
        for (int i = 0; i < model.Count; i++)
        {
            shown.Add(rows[model.RowAt(i)].Id);
        }
        string got = string.Join(", ", shown);
        if (follow)
        {
            Check(got == "pinned a, a" && model.Pinned == 1, "roles: with a panel switch on, a waiting (pinned) row the panel leaves out is not shown, one it lets through comes first (" + got + ")");
        }
        else
        {
            Check(got == "pinned none, pinned a, a" && model.Pinned == 2, "roles: a table that keeps its pinned rows shows them whatever the panel (" + got + ")");
        }
    }

    private static TableRow OpenRolesRow(string id, ulong flags, bool pinned)
    {
        var row = new TableRow().Reset(id);
        row.Text[0] = id;
        row.Flags = flags;
        row.Pinned = pinned;
        row.Kind = 0;
        return row;
    }

    // The bulk actions on the ticked rows: each leaves out whom its one-person action refuses, grouped, and counts the hidden ones.
    private static void OpenRolesBulk()
    {
        int day = 400, year = 365, seed = 7;
        Profile Fresh()
        {
            Profile p = TalentRules.Make(seed, 1, 0, 1, 0);
            p.Id = "pro:1";
            p.RecognisedDay = -1000;
            p.NoticeEnd = 0;
            p.CourseSkill = -1;
            p.Rating = 3;
            return p;
        }
        Profile rested = Fresh();
        rested.RecognisedDay = day;
        Profile learning = Fresh();
        learning.CourseSkill = 0;
        learning.CourseEnd = day + 5;
        Profile leaving = Fresh();
        leaving.NoticeEnd = day + 10;
        Profile clause = Fresh();
        clause.NonCompete = true;
        Profile content = Fresh();
        content.Work = TeamBulkRules.Target(content, seed);
        Check(TeamBulkRules.Why(TeamBulk.Rise, rested, day, year, 50, -1, seed) == TeamBulkWhy.Rested
              && TeamBulkRules.Why(TeamBulk.CourseA, learning, day, year, 50, -1, seed) == TeamBulkWhy.OnCourse
              && TeamBulkRules.Why(TeamBulk.Promote, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.NoPromotion
              && TeamBulkRules.Why(TeamBulk.Wish, content, day, year, 50, -1, seed) == TeamBulkWhy.AlreadyWished
              && TeamBulkRules.Why(TeamBulk.Clause, clause, day, year, 50, -1, seed) == TeamBulkWhy.HasClause
              && TeamBulkRules.Why(TeamBulk.LayOff, leaving, day, year, 50, -1, seed) == TeamBulkWhy.Leaving
              && TeamBulkRules.Why(TeamBulk.Exam, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.NoExam
              && TeamBulkRules.Why(TeamBulk.LayOff, null, day, year, 50, -1, seed) == TeamBulkWhy.Gone
              && TeamBulkRules.Why(TeamBulk.CourseB, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.None,
            "roles bulk: each action leaves out whom its one-person action refuses, and says why");
        Profile wantsHome = Fresh();
        bool hybrid = true;
        for (int i = 0; i < 400; i++)
        {
            wantsHome.Id = "g" + i;   // one of the game's (not the mod's payroll)
            hybrid &= TeamBulkRules.Target(wantsHome, seed) != (int)Arrangement.Remote;
        }
        Check(hybrid, "roles bulk: one the game employs is never set to work from home; their wish comes to hybrid");
        var plan = new TeamBulkPlan();
        plan.Add(true, TeamBulkWhy.None, 100, false);
        plan.Add(true, TeamBulkWhy.None, 100, true);
        plan.Add(true, TeamBulkWhy.None, 100, false);
        plan.Add(false, TeamBulkWhy.Rested, 0, false);
        plan.Add(true, TeamBulkWhy.None, 100, false);
        plan.Refuse(100);
        Check(plan.Reached == 3 && plan.Hidden == 1 && plan.Left == 2 && plan.Cost == 300 && plan.Reason(TeamBulkWhy.Rested) == 1 && plan.Reason(TeamBulkWhy.Refused) == 1,
            "roles bulk: one refused when it ran (no money left) is counted with those left out, its cost taken off");
        Check(TeamBulkRules.Names(new[] { "A", "B", "C" }, 2, "and", "more") == "A, B and 1 more" && TeamBulkRules.Names(new[] { "A", "B" }, 10, "and", "more") == "A and B"
              && TeamBulkRules.Names(new[] { "A" }, 10, "and", "more") == "A" && TeamBulkRules.Names(null, 10, "and", "more") == string.Empty,
            "roles bulk: a confirm names the people, the first ten and how many more");
    }
}
