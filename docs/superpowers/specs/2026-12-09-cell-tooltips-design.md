# Full text of cut table cells as a tooltip (short design)

## Why
Owner (2026-12-07/09): many texts in the mod's tables end in "…" and cannot be read. Rota got short cells plus the full text in the box; for all other tables the owner wants a tooltip: "Tooltip für alle, das reicht mir".

## Today
`Core/GameUi` tables (`DataTable`, `TableSpec`, about 140 tables in every RLO app) clone the game's MyEmployees row; `AppShell.PrepareRow` makes `Cell0..Cell8` from `EmployeeName` and `AppShell.OneLine` (AppShell.Columns.cs:170-179) sets NoWrap + Ellipsis. Widths are measured (`TableMeasure`) and squeezed evenly (`TableWidths.Fit`); rows are fixed at 100 high; no horizontal scroll. The game's tooltip base `TooltipTarget` (0.1 s delay, `ShowTooltip()` with `Tooltip.TooltipSystem.AddHeader/AddLabel`) is already used by the mod in `Construction/BuildModeTip.cs`; the kit's `TooltipHost` restyles the game tooltip.

## Goals
- Every cell of every `Core/GameUi` table gets a tooltip component (a `TooltipTarget` subclass, pattern `BuildModeTip`), added once per pooled cell in `PrepareRow`.
- It shows **only when the cell's text is actually cut** (TMP `isTextTruncated` at hover time, after the layout settled); a cell whose text fits shows nothing.
- Content: header = the column's title (as the table header shows it), label = the cell's full text (rich text tags as the cell has them).
- Row clicks, selection, hover tint and scrolling behave exactly as today (the tooltip must not swallow the click; raycast setup unchanged or made equivalent).
- Fallback: if the game's tooltip types are not found or throw, no tooltip and one log line (as other `UiClone` fallbacks).

## Non-goals / anti-goals
- No change to column widths, texts, row height, or the Rota short cells.
- Kit tables (`Ui/UiDataTable`, BizMan Ops screens) keep their own hover cards; out of scope.
- No tooltip pop-ups on cells that are fully visible; no per-frame cost (work only on pointer enter).
- Existing large files get only minimal hooks (owner: keep upstream merges possible).

## Approaches
1. One tooltip component on every table cell, shown only when cut (**chosen**, owner).
2. Short texts per table like Rota (rejected: ~140 tables by hand; owner: tooltip is enough).
3. Wrapping into taller rows (rejected: row height fixed at 100 by the game's scroller).

## Left to the builder
Where the column title and the full text reach the cell (`DataCellView.SetData` / the table's header), the exact truncation test (TMP `isTextTruncated` vs comparing `preferredWidth` with the rect), how `TooltipHost` styles it, game-free checks (decision helper + source rules), the `game-ui.md` section, a What's new line in `reallife_changes_next`, README if it lists UI features.
