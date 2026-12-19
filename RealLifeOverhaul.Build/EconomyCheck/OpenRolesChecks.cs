using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

// Open Roles › Team rebuilt (docs/superpowers/plans/2026-12-19-open-roles-team.md): the table kit's filter panel over the model
// (pinned rows follow the filters where the table asks), run game-free on made-up rows.
internal static partial class Program
{
    private static void OpenRoles()
    {
        OpenRolesPanelModel(true);
        OpenRolesPanelModel(false);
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
