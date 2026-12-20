// Closed rows hidden by default (docs/superpowers/specs/2026-12-20-hide-closed-rows-design.md): the drop-down offers
// "all but closed" first, the panel's counts follow it, and the two apps mark their closed rows. Each rule also runs on a
// broken copy, which it must reject.
internal static partial class Program
{
    private static void HideClosedChecks(string scripts)
    {
        Section("closed rows hidden by default: Open Roles › Applicants and Tech › Contracts (Core/GameUi/TableView, TableModel.Closed)");
        string view = Read(scripts, "Core/GameUi/TableView.cs"), panel = Read(scripts, "Core/GameUi/DataTable.Panel.cs");
        string hiring = Read(scripts, "Tech/People/RolesApp.Hiring.cs"), pages = Read(scripts, "Tech/Firms/TechApp.Pages.cs");
        if (view == null || panel == null || hiring == null || pages == null)
        {
            Check(false, "the sources are not where they were (TableView, DataTable.Panel, RolesApp.Hiring, TechApp.Pages)");
            return;
        }
        Check(OpenOffered(view), "the drop-down offers all but closed first, chosen while it is on, and shows where only closed rows make the kinds");
        Check(!OpenOffered(view.Replace("(Model.KindsHeld(g) >= 2 || (spec.Filters[g].Hides && Model.Closed > 0))", "Model.KindsHeld(g) >= 2")),
            "the offer rule rejects a drop-down missing where only closed rows would show the second kind (no way to show them)");
        Check(!OpenOffered(view.Replace("kinds.Add(TableFilter.AllOpen);", string.Empty)), "the offer rule rejects an entry with no choice behind it");
        Check(!OpenOffered(view.Replace("chosen = filter.Chosen == TableFilter.AllOpen ? 0 : 1;", string.Empty)), "the offer rule rejects a drop-down that shows all but closed after all was picked");

        Check(PanelFollows(panel), "the filter panel's counts leave out closed rows while all but closed is on");
        Check(!PanelFollows(panel.Replace("chosen == TableFilter.AllOpen ? row.Closed : ", string.Empty)), "the panel rule rejects counts that take closed rows in");

        Check(ClosedMarked(hiring, pages), "Applicants mark the Closed kind closed; Contracts mark lost and declined, not done or failed");
        Check(!ClosedMarked(hiring.Replace("row.Closed = row.Kind == RolesColumns.StageGone;", string.Empty), pages), "the mark rule rejects applicants never closed");
        Check(!ClosedMarked(hiring, pages.Replace("row.Closed = w.Stage == (int)WorkStage.Lost || w.Stage == (int)WorkStage.Declined;",
            "row.Closed = w.Stage >= (int)WorkStage.Done;")), "the mark rule rejects done and failed contracts hidden too");
    }

    private static bool OpenOffered(string view)
    {
        string shown = Body(view, "private void Shown()"), offer = Body(view, "private void Offer(TableSpec spec, int g)");
        return shown != null && offer != null
               && shown.Contains("(Model.KindsHeld(g) >= 2 || (spec.Filters[g].Hides && Model.Closed > 0))")
               && offer.Contains("options.Add(filter.OpenKey.GetLocalization());") && offer.Contains("kinds.Add(TableFilter.AllOpen);")
               && offer.Contains("chosen = filter.Chosen == TableFilter.AllOpen ? 0 : 1;")
               && offer.IndexOf("filter.OpenKey", System.StringComparison.Ordinal) < offer.IndexOf("filter.AllKey", System.StringComparison.Ordinal);
    }

    private static bool PanelFollows(string panel)
    {
        string pass = Body(panel, "private static bool KindsPass(TableSpec spec, TableRow row)");
        return pass != null && pass.Contains("chosen == TableFilter.AllOpen ? row.Closed : chosen >= 0");
    }

    private static bool ClosedMarked(string hiring, string pages)
    {
        string contracts = Body(pages, "private TableSpec WriteContracts(InfoBox box, FirmsFile f, int day)");
        return contracts != null && hiring.Contains("row.Closed = row.Kind == RolesColumns.StageGone;")
               && contracts.Contains("row.Closed = w.Stage == (int)WorkStage.Lost || w.Stage == (int)WorkStage.Declined;");
    }
}
