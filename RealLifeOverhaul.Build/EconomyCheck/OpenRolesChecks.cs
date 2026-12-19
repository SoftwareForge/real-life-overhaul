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
}
