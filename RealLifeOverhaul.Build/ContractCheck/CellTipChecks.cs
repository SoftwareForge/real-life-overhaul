using System;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The tables' cells show their full text as the game's tooltip, and only when it is cut (Core/GameUi/CellTip). The rules
// (CellTip.Rules.cs) on made-up texts, and the sources: each pooled cell gets the tip once and takes the pointer, the row
// hands it the title and the text, the cut is read before the tooltip gets anything, and the tip is behind a guard. Each
// source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void CellTipChecks(string scripts)
    {
        Section("the tables' cells: their full text as a tooltip when cut (Core/GameUi/CellTip.Rules)");
        CellTipRuleCases();
        Section("the tables' cells: the tooltip's sources, in " + scripts);
        CellTipSources(scripts);
    }

    private static void CellTipRuleCases()
    {
        Check(CellTip.Wants(true, "Up to $43.86 an hour"), "a cut text with words wants its tooltip");
        Check(!CellTip.Wants(false, "x") && !CellTip.Wants(false, "Up to $43.86 an hour"), "a text that fits wants none");
        Check(!CellTip.Wants(true, "") && !CellTip.Wants(true, null) && !CellTip.Wants(true, "   "), "an empty cell wants none, even cut");
        Check(!CellTip.Wants(true, "-") && !CellTip.Wants(true, " - ") && !CellTip.Wants(true, "\u2013") && !CellTip.Wants(true, "\u2014"),
            "a dash cell wants none, even cut");
        Check(!CellTip.Wants(true, "<sprite=3>") && !CellTip.Wants(true, "<color=#FF0000></color>") && !CellTip.Wants(true, "<sprite=3> -"),
            "a cell of tags only (or tags and a dash) wants none");
        Check(CellTip.Wants(true, "<sprite=3> Late") && CellTip.Wants(true, "<color=#FF0000>Overdue</color>"), "a cut text in tags still wants its tooltip");
        Check(CellTip.Wants(true, "a<b") && CellTip.Wants(true, "<"), "a lone angle bracket is text, not a tag");

        Check(CellTip.Plain("<sprite=3> Late") == "Late", "a sprite tag is taken out of the label (" + CellTip.Plain("<sprite=3> Late") + ")");
        Check(CellTip.Plain("Late <sprite name=\"warn\"> today") == "Late today", "a sprite tag in the middle leaves one space");
        Check(CellTip.Plain("<SPRITE=1>Late<sprite index=2>") == "Late", "sprite tags of any case and form go");
        Check(CellTip.Plain("<color=#FF0000>Late</color>") == "<color=#FF0000>Late</color>", "other rich text is kept as the cell has it");
        Check(CellTip.Plain("Late") == "Late" && CellTip.Plain(null) == string.Empty && CellTip.Plain(string.Empty) == string.Empty,
            "a plain text is kept, nothing is empty");
        Check(CellTip.Plain("a <spritely> b") == "a <spritely> b", "a tag that only starts like a sprite's is kept");
    }

    private static void CellTipSources(string scripts)
    {
        string tip = Read(scripts, "Core/GameUi/CellTip.cs");
        string columns = Read(scripts, "Core/GameUi/AppShell.Columns.cs");
        string cells = Read(scripts, "Core/GameUi/DataCellView.cs");
        if (tip == null || columns == null || cells == null)
        {
            Check(false, "the cell tooltip's sources are not where they were (CellTip.cs, AppShell.Columns.cs, DataCellView.cs)");
            return;
        }

        string prepare = Body(columns, "public static bool PrepareRow(GameObject row, int cells, string app)");
        string on = Body(tip, "public static void On(TMP_Text text)");
        Check(TipOncePerCell(prepare, on), "PrepareRow gives each cell one tip (CellTip.On, guarded by GetComponent) and the cell takes the pointer");
        Check(!TipOncePerCell(prepare, on?.Replace("GetComponent<CellTip>() == null", "true")), "the once-per-cell rule rejects a tip added without its guard");
        Check(!TipOncePerCell(prepare?.Replace("CellTip.On(", "Nothing("), on), "the once-per-cell rule rejects a PrepareRow without the tip");
        Check(!TipOncePerCell(prepare, on?.Replace("raycastTarget = true", "raycastTarget = false")), "the once-per-cell rule rejects a cell that does not take the pointer");

        string set = Body(cells, "public override void SetData(TableRow row)");
        string bind = Body(cells, "private void Bind()");
        Check(RowFeedsTip(set, bind), "DataCellView finds each cell's tip and hands it the column's title and the text it writes (Set)");
        Check(!RowFeedsTip(set?.Replace(".Set(", ".Sat("), bind), "the feed rule rejects a SetData that never calls Set");
        Check(!RowFeedsTip(set, bind?.Replace("GetComponent<CellTip>()", "GetComponent<Image>()")), "the feed rule rejects a row that never finds its tips");

        string show = Body(tip, "protected override void ShowTooltip()");
        string cut = Body(tip, "private bool Cut()");
        Check(CutReadFirst(show, cut), "ShowTooltip reads the cut (isTextTruncated) before it adds anything, and adds the plain text");
        Check(!CutReadFirst(show?.Replace("Wants(Cut(), _text)", "true"), cut), "the cut rule rejects a ShowTooltip that does not read the cut");
        Check(!CutReadFirst(show, cut?.Replace("isTextTruncated", "enabled")), "the cut rule rejects a cut that is not the text engine's");
        Check(!CutReadFirst(show == null ? null : "TooltipSystem.AddSplitter();\n" + show, cut), "the cut rule rejects anything added before the cut is read");

        string enter = Body(tip, "public new void OnPointerEnter(PointerEventData eventData)");
        Check(EnterGated(tip, enter), "a pointer on a cell starts the game's tooltip only when the text is cut, so a fitting cell shows no empty box");
        Check(!EnterGated(tip, enter?.Replace("Wants(Cut(), _text)", "true")), "the enter rule rejects an ungated start");
        Check(!EnterGated(tip?.Replace(", IPointerEnterHandler, IPointerExitHandler", ""), enter),
            "the enter rule rejects a tip that does not list the pointer's interfaces again (the game's own enter would run ungated)");

        string exit = Body(tip, "public new void OnPointerExit(PointerEventData eventData)");
        Check(ExitAlwaysHides(exit), "the pointer leaving a cell always reaches the game's exit (base.OnPointerExit), whatever the guard says");
        Check(!ExitAlwaysHides(exit?.Replace("base.OnPointerExit(", "Nothing(")), "the exit rule rejects an exit that never hides");
        Check(!ExitAlwaysHides(exit == null ? null : Regex.Replace(exit, @"^(public new void OnPointerExit\(PointerEventData eventData\)\s*\{)",
                "$1 if (TipGuard.Off) { return; }")),
            "the exit rule rejects an exit skipped while the guard is off");

        Check(TipGuarded(tip, show), "CellTip has a feature guard (Guard.For) and its tooltip's faults go to Guard.Fail");
        Check(!TipGuarded(tip?.Replace("Guard.For(", "Guard.Fur("), show), "the guard rule rejects a tip without Guard.For");
        Check(!TipGuarded(tip, show?.Replace("Guard.Fail(", "Guard.Fall(")), "the guard rule rejects a ShowTooltip whose faults are not the guard's");
    }

    // PrepareRow's cell loop calls CellTip.On, which adds the tip only where there is none and lets the text take the pointer.
    private static bool TipOncePerCell(string prepare, string on)
    {
        if (prepare == null || on == null)
        {
            return false;
        }
        int guard = on.IndexOf("GetComponent<CellTip>() == null", StringComparison.Ordinal);
        int add = on.IndexOf("AddComponent<CellTip>()", StringComparison.Ordinal);
        return Regex.IsMatch(prepare, @"for \(int i = 0; i < cells; i\+\+\)\s*\{[^}]*CellTip\.On\(")
               && guard >= 0 && add > guard && Regex.Matches(on, @"AddComponent<CellTip>\(\)").Count == 1
               && on.Contains("raycastTarget = true");
    }

    // The row binds each cell's tip by GetComponent and hands it the title and the words in the loop that writes them.
    private static bool RowFeedsTip(string set, string bind)
    {
        return set != null && bind != null && bind.Contains("GetComponent<CellTip>()")
               && Regex.IsMatch(set, @"for \(int i = 0; i < shown; i\+\+\)[\s\S]*_tips\[i\]\.Set\(");
    }

    // The cut is the text engine's, read before the first line of the tooltip; the label is the plain text.
    private static bool CutReadFirst(string show, string cut)
    {
        if (show == null || cut == null || !cut.Contains("isTextTruncated"))
        {
            return false;
        }
        int read = show.IndexOf("Wants(Cut(), _text)", StringComparison.Ordinal);
        int add = show.IndexOf("TooltipSystem.Add", StringComparison.Ordinal);
        return read >= 0 && add > read && show.Contains("AddLabel(Plain(_text)");
    }

    // The tip takes the pointer's enter itself and hands it to the game's TooltipTarget only when it wants to show.
    private static bool EnterGated(string tip, string enter)
    {
        if (tip == null || enter == null)
        {
            return false;
        }
        int read = enter.IndexOf("Wants(Cut(), _text)", StringComparison.Ordinal);
        int start = enter.IndexOf("base.OnPointerEnter(", StringComparison.Ordinal);
        return Regex.IsMatch(tip, @"class CellTip : TooltipTarget, IPointerEnterHandler, IPointerExitHandler") && read >= 0 && start > read;
    }

    // The exit hides the game's tooltip every time: no guard check comes before the base call, which could skip it.
    private static bool ExitAlwaysHides(string exit)
    {
        if (exit == null)
        {
            return false;
        }
        int hide = exit.IndexOf("base.OnPointerExit(", StringComparison.Ordinal);
        int off = exit.IndexOf("TipGuard.Off", StringComparison.Ordinal);
        return hide >= 0 && (off < 0 || off > hide);
    }

    private static bool TipGuarded(string tip, string show)
    {
        return tip != null && show != null && Regex.IsMatch(tip, @"static readonly FeatureGuard \w+ = Guard\.For\(")
               && Regex.IsMatch(show, @"catch \(Exception \w+\)\s*\{\s*Guard\.Fail\(");
    }
}
