using RealLifeOverhaul.Ui;

// The count of people picked in the game's My Employees (Ui/Employees/PickedCount, PickedCountRules): the rules on made-up
// labels, and the sources. Each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void PickedCountChecks(string scripts)
    {
        Section("the count of people picked in My Employees: the rules (Ui/Employees/PickedCountRules)");
        Check(PickedCountRules.Wanted("Mass actions", 17, "17 picked") == "17 picked" + PickedCountRules.Between + "Mass actions", "the count goes first, the game's words after");
        Check(PickedCountRules.Wanted("Mass actions", 0, "0 picked") == "Mass actions" && PickedCountRules.Wanted("Mass actions", 3, null) == "Mass actions",
            "with nobody picked, or no words, the game's words alone");
        Check(PickedCountRules.Wanted("", 2, "2 picked") == "2 picked" && PickedCountRules.Wanted(null, 2, "2 picked") == "2 picked", "a drop-down without words of its own shows the count alone");
        Check(PickedCountRules.Basis("17 picked · Mass actions", "17 picked · Mass actions", "Mass actions") == "Mass actions", "our own text read back keeps the game's words");
        Check(PickedCountRules.Basis("Massenaktionen", "17 picked · Mass actions", "Mass actions") == "Massenaktionen" && PickedCountRules.Basis("Mass actions", null, null) == "Mass actions",
            "what the game wrote since (another language, a reset) becomes the words");
        string text = "Mass actions";
        string written = null;
        bool steady = true;
        for (int tick = 0; tick < 40; tick++)
        {
            string basis = PickedCountRules.Basis(text, written, "Mass actions");
            string wanted = PickedCountRules.Wanted(basis, tick % 7, tick % 7 + " picked");
            steady &= basis == "Mass actions";
            text = wanted;
            written = wanted;
        }
        Check(steady && PickedCountRules.Wanted(PickedCountRules.Basis(text, written, "Mass actions"), 0, null) == "Mass actions",
            "forty ticks of a changing count never grow the game's words, and none picked gives them back whole");

        Section("the count of people picked in My Employees: the sources, in " + scripts);
        string count = Read(scripts, "Ui/Employees/PickedCount.cs");
        string mod = Read(scripts, "Core/RealLifeOverhaulMod.cs");
        if (count == null || mod == null)
        {
            Check(false, "the count's sources are not where they were (Ui/Employees/PickedCount.cs, Core/RealLifeOverhaulMod.cs)");
            return;
        }
        string step = Body(count, "private void Step()");
        Check(PickedReads(step), "the count is the game's list of the picked, shown only while nothing is chosen in the drop-down, and the game's words taken up again");
        Check(!PickedReads(step?.Replace("drop.SelectedOptionIndex == -1 && ", "")), "the count rule rejects a count written over an action chosen");
        Check(!PickedReads(step?.Replace("_basis = PickedCountRules.Basis(shown, _written, _basis);", "")), "the count rule rejects words the game wrote again being lost");
        Check(!step.Contains(".Add(") && !step.Contains(".Remove(") && !step.Contains(".Clear()"), "the game's list of the picked is only read");
        Check(count.Contains("Guard.For(null, \"PickedCount\", typeof(PickedCount))") && count.Contains("Guard.Fail(Shown, e, this);") && count.Contains("Restore();"),
            "the count has its own guard and gives the game's words back when switched off");
        Check(mod.Contains("Guard.Add<Ui.PickedCount>(_root)"), "the count is made with the mod");
    }

    private static bool PickedReads(string step)
    {
        return step != null && step.Contains("drop.SelectedOptionIndex == -1 && MyEmployeesMassActionsUI.massActionSelectedEmployees != null")
               && step.Contains("_basis = PickedCountRules.Basis(shown, _written, _basis);") && step.Contains("PickedCountRules.Wanted(_basis, count,")
               && step.Contains("if (ui == null || !ui.isActiveAndEnabled)");
    }
}
