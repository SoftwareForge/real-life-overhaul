using System;
using RealLifeOverhaul.GameUi;

// The HUD phone's grid of five rows by three (Core/GameUi/PhoneGridRules, PhoneGridPager.Grid): the rule on made-up boxes,
// then the pager's sources, each source rule also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void PhoneGridChecks(string scripts)
    {
        Section("the HUD phone's grid: three columns, five rows, scaled into the box the game built (Core/GameUi/PhoneGridRules)");
        Check(PhoneGridRules.Columns == 3 && PhoneGridRules.Rows == 5 && PagerRules.PhoneTiles == PhoneGridRules.Columns * PhoneGridRules.Rows,
            "grid: a page of the HUD phone is three columns by five rows, fifteen tiles");
        Check(GridNear(PhoneGridRules.Scale(558f, 868f, 250f, 225f, 58f, 0f, 0f, 0f), 558f / 866f),
            "grid: in the game's box (558 by 868, cells 250 by 225) the three columns' width sets the scale, the five rows fit under it");
        Check(GridNear(PhoneGridRules.Scale(558f, 300f, 100f, 100f, 0f, 0f, 0f, 0f), 300f / 500f), "grid: a box too low for five rows takes the rows' scale");
        Check(GridNear(PhoneGridRules.Scale(558f, 868f, 250f, 225f, 20f, 10f, 30f, 40f), 558f / (750f + 40f + 30f)),
            "grid: the spacing and the padding count in what the columns need");
        Check(PhoneGridRules.Scale(4000f, 4000f, 250f, 225f, 0f, 0f, 0f, 0f) == 1f, "grid: never larger than the game built it");
        Check(PhoneGridRules.Scale(0f, 868f, 250f, 225f, 0f, 0f, 0f, 0f) == 1f && PhoneGridRules.Scale(558f, 868f, 0f, 225f, 0f, 0f, 0f, 0f) == 1f
              && PhoneGridRules.Scale(float.NaN, 868f, 250f, 225f, 0f, 0f, 0f, 0f) == 1f, "grid: a box or cell of no size leaves the grid as built");
        Check(PagerRules.PhoneTilesBuilt == 8 && PhoneLayoutRules.ItemTiles(false, PagerRules.PhoneTilesBuilt, false) == 8 && PhoneLayoutRules.MoreTile(false, PagerRules.PhoneTilesBuilt) == 7,
            "grid: the game's two by four stays a layout of its own, its More apps button on the eighth tile");
        Check(Grown(PagerRules.PhoneTiles - 1) >= PhoneRow && PhoneGridRules.OtherGrew(PhoneHigh, PhoneHigh + Grown(PagerRules.PhoneTiles - 1))
              && !PhoneGridRules.OtherGrew(PhoneHigh, PhoneHigh + Grown(PagerRules.PhoneTilesBuilt - 1)) && !PhoneGridRules.OtherGrew(PhoneHigh, PhoneHigh),
            "grid: Hotelier and Restaurateur grows the phone by rows for fourteen showing, which is seen; its 2 at four rows is not");

        string pager = Read(scripts, "Core/GameUi/PhoneGridPager.cs"), aside = Read(scripts, "Core/GameUi/PhoneGridPager.Aside.cs"), grid = Read(scripts, "Core/GameUi/PhoneGridPager.Grid.cs");
        if (pager == null || aside == null || grid == null)
        {
            Check(false, "the pager's sources are not where they were (Core/GameUi/PhoneGridPager.cs, .Aside.cs, .Grid.cs)");
            return;
        }
        string shell = Read(scripts, "Ui/Shell/ShellApps.cs") ?? string.Empty;
        Check(KitRowKept(shell), "the RLO interface's app row keeps its eight of the phone's home (its status bar's room), not a page of fifteen");
        Check(!KitRowKept(shell.Replace("RowMost = PagerRules.PhoneTilesBuilt", "RowMost = PagerRules.PhoneTiles")), "the row rule rejects an app row as long as the phone's page");
        Check(GridSafe(pager, aside, grid), "the HUD pager fits the grid each pass before it counts pages, puts it back standing aside and going, and keeps the game's two by four once another mod grew the phone");
        Check(!GridSafe(pager.Replace("FitGrid();\n                        Pages = PagerRules.Pages(", "Pages = PagerRules.Pages("), aside, grid), "the grid rule rejects a pager that never fits the grid");
        Check(!GridSafe(pager, aside.Replace("RestoreGrid();", string.Empty), grid), "the grid rule rejects a pager that stands aside with the grid still scaled");
        Check(!GridSafe(pager.Replace("            RestoreGrid();\n", string.Empty), aside, grid), "the grid rule rejects a pager that goes with the grid still scaled");
        Check(!GridSafe(pager, aside, grid.Replace("_classic = true;", string.Empty)), "the grid rule rejects going back and forth with a mod that grows the phone");
        Check(!GridSafe(pager.Replace("_classic ? PagerRules.PhoneTilesBuilt : PagerRules.PhoneTiles", "PagerRules.PhoneTiles"), aside, grid),
            "the grid rule rejects fifteen tiles a page in the game's two by four");
        Check(!GridSafe(pager, aside, grid.Replace("rect.localScale = _builtScale;", string.Empty)), "the grid rule rejects a grid put back still scaled");
        Check(!GridSafe(pager, aside, grid.Replace("Size(rect, _builtSize / scale);", string.Empty)), "the grid rule rejects a scaled grid left in its built box (only part of the tiles fit)");
    }

    private static bool KitRowKept(string shell) => shell.Contains("private const int RowMost = PagerRules.PhoneTilesBuilt;");

    private static bool GridSafe(string pager, string aside, string grid)
    {
        string refresh = Body(pager, "public void Refresh()"), gone = Body(pager, "private void OnDestroy()"), step = Body(aside, "private void StepAside()");
        string fit = Body(grid, "private void FitGrid()"), restore = Body(grid, "private void RestoreGrid()");
        return refresh != null && gone != null && step != null && fit != null && restore != null
               && refresh.Contains("FitGrid();\n                        Pages = PagerRules.Pages(") && step.Contains("RestoreGrid();") && gone.Contains("            RestoreGrid();\n")
               && pager.Contains("_classic ? PagerRules.PhoneTilesBuilt : PagerRules.PhoneTiles")
               && fit.Contains("PhoneGridRules.Scale(") && fit.Contains("GridLayoutGroup.Constraint.FixedColumnCount") && fit.Contains("PhoneGridRules.Columns")
               && fit.Contains("Size(rect, _builtSize / scale);") && grid.Contains("rect.SetSizeWithCurrentAnchors(") && fit.Contains("!_classic && Grew()")
               && Body(grid, "private bool Grew()")?.Contains("PhoneGridRules.OtherGrew(") == true && fit.Contains("_classic = true;")
               && restore.Contains("rect.localScale = _builtScale;") && restore.Contains("grid.constraintCount = _builtCount;") && restore.Contains("grid.constraint = _builtConstraint;");
    }

    private static bool GridNear(float a, float b) => Math.Abs(a - b) < 0.0001f;
}
