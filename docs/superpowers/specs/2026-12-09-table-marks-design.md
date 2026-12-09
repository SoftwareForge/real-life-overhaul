# Ticking several rows in the apps' tables, with bulk actions on Staff and Cover (design)

**Owner (2026-12-09):** "A button on Company › Staff to bring all wages to the going rate. The same for the insurances on Cover: pick a provider, then take out a policy for all businesses (now 50 businesses × 3 policies = 150 times). Multiselect on all mod pages where picking several and changing them at once makes sense; this can replace an 'apply to all' button." Decided by the owner:
- both a tick column and Ctrl/Shift-click (and Ctrl+A);
- wages are only raised: anyone paid at or above the going rate is left alone;
- cover skips anything already insured, with a result line "x taken out, y skipped";
- the count of ticked rows is shown.

## Goal
In the phone apps' game-look tables (`GameUi.DataTable`), an app may let rows be ticked. Ticked rows show a filled square in the row's left margin. The app's white box then shows a page for the ticked rows: how many are ticked, what a bulk action would do, its button, and the result line after it ran. This is wired on Company › Staff (raise to the going rate) and Company › Cover (pick an insurer, take out cover).

Non-goals:
- the kit view (`Ui/Company`), which the owner does not use for this;
- the game's own MyEmployees (it has its own mass actions; its count is the next feature);
- bulk cancel of cover, and bulk answers to raise requests (these already have "for all" buttons).

## Approaches
1. **Marks held by the table, page drawn by the app (chosen).** `DataTable` keeps the set of ticked ids, draws the square, and handles the clicks and keys. The app only says which rows can be ticked and draws the page. It is reusable by any app with one line.
2. Marks held per app, with the app drawing the square in a text cell. This needs a new first column in each table, which shifts every column index of the existing pages. Rejected as a refactor of existing files.
3. Copy the game's MyEmployees tick box into the row. Its place in the prefab (outside the row, in the 127 px MyEmployees leaves) cannot be seen from code, and the mod's list has no such margin. Rejected as unverifiable tonight.

## How (my calls)
- **The square.** It is a copy of the row's first text cell, made once per row (`RloMark`), outside the layout, in the row's 40 px left padding (`TableWidths.PadLeft`), so no column moves. Its text is "■" (the glyph the Dealer table already shows): green when ticked, faint grey when not. It shows only on rows the app allows to tick. It carries its own `Button`, so a click on it ticks and does not open the row.
- **Clicks on the row.** `DataTable` re-implements the scroller delegate's `GetCellView`, calls the game's, then rewires the row's button:
  - Ctrl-click ticks or unticks that row;
  - Shift-click ticks every allowed row from the last clicked or ticked row to this one;
  - a plain click opens the row as before.
  - A click on the square behaves like a Ctrl-click; with Shift, it ticks the range.
- **Ctrl+A** (in `TableKeys`, under the same quiet rules as the arrows): ticks all allowed rows shown, or unticks all if they are all ticked already.
- **What stays ticked.** Rows the app wrote that may be ticked: a filter hides a ticked row without unticking it (the page counts it, Ctrl+A flips only the rows shown); another tab drops the ticks (ruled while building: ticks kept across filters let one bulk action reach several businesses). After a bulk action the rows stay ticked, so a second action can follow (for example a second insurer for the rest).
- **Box.** While anything is ticked and no row is open, the box shows the ticked page. Ticking closes an open row. Opening a row shows it as before; "Back" returns to the ticked page. The page offers "Tick all shown" and "Clear selection".
- **Staff page:**
  - "{count} selected";
  - "{n} can be raised to the going rate: +{amount} an hour in all";
  - "{m} left out", meaning at or above the going rate, raised lately, or something waits on their own page (the rule `StaffRules.CanGive`, the same as the single page's Give button);
  - the button "Raise to the going rate".
  - **Bulk raise:** done in the director as the single raise does it (asked for the going rate, then agreed), with one log line and one notification for all, not one per person.
- **Cover page:**
  - "{count} selected";
  - the insurer selector (the same `_insurer` the single page uses);
  - "{n} can be insured with {insurer}: {amount} a day in all";
  - "{m} skipped (insured already, or {insurer} will not write them)" (`CoverRules.WillWrite`);
  - the button "Take out cover".
  - **Bulk buy:** done in the director as `BuyCover` does it, with one log line and one notification for all.
- **Result line:** "{done} raised, {skipped} skipped" or "{done} taken out, {skipped} skipped". It stays on the page until the ticks change.
- **Hooks into existing files (minimal):**
  - `DataTable` gets the marks, the delegate re-implementation, and pruning in `Fill`;
  - `DataCellView` gets the square;
  - `TableKeys` gets Ctrl+A;
  - `CompanyApp.Build` gets one line;
  - `WriteStaff` and `WriteCover` each get one `else if` before their overview.
  - The rest lives in new files: `GameUi/TableMarksRules.cs` (game-free), `CompanyApp.Marks.cs`, `CompanyDirector.Marks.cs`.
- **Guard:** clicks go through `UiClone.Safe`; the re-implemented `GetCellView` hands on inside try / `Guard.Failed`, as the table's other game calls do.

## Checks
- ContractCheck rules (`TableMarksRules`): toggle, range in both directions, all and none, pruning to the shown allowed rows, an anchor that is no longer shown.
- Sources, each also run on a broken copy it must reject:
  - the click rewiring after the game's `GetCellView`;
  - the square outside the layout and on allowed rows only;
  - Ctrl+A under the quiet rules;
  - pruning in `Fill`;
  - the Staff bulk uses `CanGive`;
  - the Cover bulk skips active policies and uses `WillWrite`;
  - one notification per bulk.
- Inferred, to be seen in the game:
  - the square's place and size in the padding;
  - clicks with Ctrl and Shift;
  - Ctrl+A;
  - the page and its buttons;
  - the result line;
  - no clash with the game's own Ctrl or Shift use while the phone is open.
