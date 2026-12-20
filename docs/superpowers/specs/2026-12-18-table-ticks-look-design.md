# Table ticks: the game's own box

Step 1 of three (then a filter panel like MyEmployees', then ticks on more pages, list agreed 2026-12-18).

## Why

The tick on mod tables (2026-12-09-table-marks-design.md) is a text square "■" in the row's 40 px left padding. It looks
unfinished next to the game, and on hover the row grows and pushes its left edge under the list's mask, so the square is
partly cut off.

## What changes

- **The box:** each tickable row shows the game's own `massActionToggle` from the MyEmployees employee row (kept when the row
  is prepared instead of stripped), not the "■". It reads and sets the ticks of `DataTable.Marks`; click, Ctrl-click,
  Shift-click and Ctrl+A behave as now. A row that cannot be ticked shows no box.
- **"All" in the header:** a table with ticks gets a copy of MyEmployees' `massActionAllToggle` at the left of its header
  row. On ticks every row shown (after the filter), off clears them; it shows on when every shown tickable row is ticked.
- **Left room:** the left padding of rows and header grows to what the box needs, the same in both so cells stay under their
  headers. Tables without ticks keep their 40 px.
- **No growing on hover:** the row copy's `ButtonEffects.scaleOnHover` is switched off (as BuildModeKit already does for
  build-mode cards). The row's hover colour stays.
- **Utilities** keeps its own tick column for now; it moves to the shared ticks in step 3.

## Approaches

- **A, picked:** the game's real toggle in the row, the game's "all" toggle in the header. Exactly the game's look and sound;
  depends on the employee row still having its toggle.
- **B:** draw a box from the game's sprites. Less tied to the row's build, but only close to the look and more to maintain.
- More padding alone, keeping the hover growth: rejected, the row would still jump.

## Constraints

- No Harmony; no refactor or split of existing files, new parts in new files hooked in with small edits.
- If the row has no toggle or the header toggle is not found: one fallback log line and the old "■" stays, nothing breaks.
- EconomyCheck tests for what runs without the game (which rows get a box, the "all" state from the ticks, the padding).
- docs/game-ui.md and the table-marks part of the docs updated.

## Left to the builder

- How the toggle object is found in the row (by `EmployeeCellView.massActionToggle` before the row's scripts go, or by name).
- Where the header toggle is copied from (the field on `MyEmployeesMassActionsUI` gives the object).
- The exact padding value, measured from the toggle's width.
- Confirming in game that the hover shift was the 1.05 scale; if not, find the real cause before closing the step.
