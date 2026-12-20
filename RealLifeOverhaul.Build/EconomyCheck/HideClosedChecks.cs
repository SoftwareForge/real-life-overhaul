using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Closed rows hidden by default (docs/superpowers/specs/2026-12-20-hide-closed-rows-design.md): a filter with an open key
// starts on "all but closed", "all" and the kinds show them again, and Open Roles › Applicants and Tech › Contracts use it.
internal static partial class Program
{
    private static readonly string[] HideKinds = { "new", "offer", "closed" };

    private static TableSpec HideSpec(bool hides, bool follow = false)
    {
        var spec = new TableSpec("Check", hides ? "Hides" : "Plain")
            .Column("name", 300f, TableSort.Text, flexible: true)
            .Column("value", 200f, TableSort.Money, sums: true)
            .Filter("all", HideKinds);
        if (hides)
        {
            spec.HidesClosed("all open");
        }
        spec.Filter("all jobs", new[] { "a", "b" });
        spec.PinsFollowFilters = follow;
        return spec;
    }

    // Five rows: 0 new, 1 offer, 2 and 3 closed, 4 a pinned closed row. Value 10 a row; jobs a, b, a, b, a.
    private static TableModel HideTable(TableSpec spec)
    {
        var rows = new System.Collections.Generic.List<TableRow>();
        int[] kinds = { 0, 1, 2, 2, 2 };
        for (int r = 0; r < kinds.Length; r++)
        {
            var row = new TableRow().Reset("r" + r);
            row.Set(0, "row " + r);
            row.Set(1, "10", 10);
            row.Kind = kinds[r];
            row.Kind2 = r % 2;
            row.Closed = kinds[r] == 2;
            row.Pinned = r == 4;
            rows.Add(row);
        }
        var model = new TableModel();
        model.Begin(spec, rows);
        model.Apply();
        return model;
    }

    private static string HideOrder(TableModel m)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < m.Count; i++)
        {
            text.Append(m.RowAt(i));
        }
        return text.ToString();
    }

    private static void HideClosed()
    {
        // ---- the spec
        TableSpec spec = HideSpec(true);
        Check(spec.Filters[0].Hides && spec.Filters[0].OpenKey == "all open" && !spec.Filters[1].Hides, "HidesClosed gives the filter added last its open key, no other");
        Check(spec.Filters[0].Chosen == TableFilter.AllOpen && spec.Filters[0].Default == TableFilter.AllOpen, "a hiding filter starts on all but closed");
        Check(spec.Filters[1].Chosen == -1 && spec.Filters[1].Default == -1, "a filter without an open key starts on all, as before");
        var row = new TableRow().Reset("x");
        row.Closed = true;
        row.Reset("y");
        Check(!row.Closed, "a reused row is no longer closed");

        // ---- the model
        TableModel m = HideTable(spec);
        Check(HideOrder(m) == "401" && m.Closed == 2, "on opening the closed rows are left out (the pinned row stays, as pins do without following), two counted closed");
        Check(System.Math.Abs(m.Total(1) - 20) < 1e-9, "the totals add only the rows shown");
        m.Choose(0, -1);
        Check(HideOrder(m) == "40123", "all shows the closed rows again");
        m.Choose(0, 2);
        Check(HideOrder(m) == "423", "the closed kind shows only them");
        m.Choose(0, TableFilter.AllOpen);
        Check(spec.Filters[0].Chosen == TableFilter.AllOpen && HideOrder(m) == "401", "all but closed can be chosen again");
        m.Choose(1, 1);
        Check(HideOrder(m) == "41", "the second filter works with the first hiding");
        m.Choose(1, -1);

        TableSpec follow = HideSpec(true, follow: true);
        Check(HideOrder(HideTable(follow)) == "01", "a pinned closed row is hidden too where pins follow the filters");

        TableSpec plain = HideSpec(false);
        TableModel p = HideTable(plain);
        Check(HideOrder(p) == "40123", "without an open key closed rows are shown as before");
        p.Choose(0, TableFilter.AllOpen);
        Check(plain.Filters[0].Chosen == -1, "a filter without an open key never takes all but closed");

        // a chosen kind left without rows goes back to the default
        TableSpec back = HideSpec(true);
        TableModel b = HideTable(back);
        b.Choose(0, 1);
        var rows = new System.Collections.Generic.List<TableRow>();
        for (int r = 0; r < 3; r++)
        {
            var only = new TableRow().Reset("n" + r);
            only.Set(0, "n");
            only.Kind = r == 0 ? 0 : 2;
            only.Closed = r != 0;
            rows.Add(only);
        }
        b.Begin(back, rows);
        b.Apply();
        Check(back.Filters[0].Chosen == TableFilter.AllOpen && HideOrder(b) == "0", "a kind left without rows goes back to all but closed, not to all");

        // a table of closed rows only keeps hiding them (the drop-down still offers all, TableView)
        var gone = new System.Collections.Generic.List<TableRow>();
        for (int r = 0; r < 2; r++)
        {
            var g = new TableRow().Reset("g" + r);
            g.Set(0, "g");
            g.Kind = 2;
            g.Closed = true;
            gone.Add(g);
        }
        TableSpec onlyGone = HideSpec(true);
        var o = new TableModel();
        o.Begin(onlyGone, gone);
        o.Apply();
        Check(o.Count == 0 && o.Closed == 2 && onlyGone.Filters[0].Chosen == TableFilter.AllOpen, "a table of closed rows only shows none and counts them, so the drop-down can offer them");

        // ---- the two tables
        Check(RolesColumns.Applicants.Filters[0].OpenKey == "reallife_hire_all_open" && !RolesColumns.Applicants.Filters[1].Hides,
            "Open Roles › Applicants hides closed applications on its stage filter");
        Check(TechColumns.Contracts.Filters[0].OpenKey == "reallife_tech_all_open", "Tech › Contracts hides lost and declined contracts on its filter");
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            var words = LocaleFile(code);
            Check(words.TryGetValue("reallife_hire_all_open", out string a) && a.Length > 0 && words.TryGetValue("reallife_tech_all_open", out string t) && t.Length > 0,
                "the two open entries have their words in " + code);
        }
    }
}
