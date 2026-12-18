# Table ticks in the game's own box: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tickable rows on mod tables show MyEmployees' own tick box, the header gets MyEmployees' "all" box, the left room
fits the box, and rows no longer grow on hover.

**Architecture:** `AppShell.Make` takes the game's two toggles out of its copies (the row's `massActionToggle`, the
mass-actions `massActionAllToggle`) under fixed names before the copies are trimmed, and switches the row's hover growth
off. `DataTable` decides per shown table whether it has ticks and sets the left padding of header and rows from a
game-free rule; `DataCellView` drives the row toggle from the table's ticks. Where a toggle is missing the old "■" stays.

**Tech Stack:** C# 9 (block namespaces, no LINQ), Unity uGUI, the game's `Toggle`/`ButtonEffects`; ContractCheck (.NET 10).

**Spec:** `docs/superpowers/specs/2026-12-18-table-ticks-look-design.md`

## Global Constraints

- No Harmony. No refactor or split of existing files: new parts in new files, hooked in with small edits.
- Keep each file's EOL and BOM; new files CRLF. Comments English and short. No line over ~200 columns.
- If the row has no toggle or the header toggle is not found: one `UiClone.Fallback` line, the old "■" stays, nothing breaks.
- Tables without ticks keep `TableWidths.PadLeft` (40). Header and rows always get the same left padding.
- Planner, GuideView and Calendar (own `PrepareRow`/grid) are untouched: their rows simply drop the toggle as before.
- No game files committed. No `git stash`. `git add` exact files only. Commits: `Tables: <short line>`, no body.
- Install only with the owner's approval, after `tasklist //FI "IMAGENAME eq Big Ambitions.exe"` shows the game closed.

## Review Focus

1. Shift-click on a box: `Toggle` flips itself before the table answers; after `MarkTo` every shown box must show the
   table's ticks, not the toggle's own flip (Task 3, `ShowMark` sets every box from `IsMarked`, guarded by `_showingBox`).
2. Company's other tabs (Overview, Rota...) share the table with `Markable` set but no tickable rows: they must keep 40 px
   and show no "all" box (Task 1 `HasTicks` test with all-null rows; Task 3 uses it).
3. A filter that hides every tickable row: "all" box hidden, padding back to 40 (Task 1 `HasTicks` on empty shown list).
4. "All" on with some rows hidden by the filter ticks only the shown ones; off clears every tick (spec), and the box shows
   on only when every shown tickable row is ticked (Task 1 `AllOn` tests).
5. A tick box's click must not open the row (the toggle is above `RaycastTarget`, last sibling) (Task 2 source check).

---

### Task 1: The rules (game-free)

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/TableTickRules.cs`
- Create: `RealLifeOverhaul.Build/ContractCheck/TableTickChecks.cs`
- Modify: `RealLifeOverhaul.Build/ContractCheck/ContractCheck.csproj` (Compile Link after the `TableMarksRules.cs` line)
- Modify: `RealLifeOverhaul.Build/ContractCheck/Program.cs:82` (call after `TableMarksChecks(scripts);`)

**Interfaces:**
- Produces, in namespace `RealLifeOverhaul.GameUi`, `public static class TableTickRules`:
  - `public const float BoxPadLeft = 96f;` (left padding of a table with ticks; the box is centred in it)
  - `public const float BoxSize = 56f;` (the box's square, width and height)
  - `public static float PadLeft(bool ticks)` → `ticks ? BoxPadLeft : TableWidths.PadLeft`
  - `public static bool HasTicks(IList<string> rows)` → true when any entry is non-null (rows as in `TableMarksRules`)
  - `public static bool AllOn(HashSet<string> marks, IList<string> rows)` → true when there is at least one non-null row
    and every non-null row is in `marks`

- [ ] **Step 1: Write the failing checks** in `TableTickChecks.cs` as `private static void TableTickChecks(string scripts)`
  in `internal static partial class Program`, same style as `TableMarksChecks.cs` (`Check(bool, string)`):

```csharp
Check(TableTickRules.PadLeft(false) == TableWidths.PadLeft && TableTickRules.PadLeft(true) == TableTickRules.BoxPadLeft
      && TableTickRules.BoxPadLeft >= TableTickRules.BoxSize + 2 * 20f, "ticks: 40 without, room for the box with");
Check(!TableTickRules.HasTicks(new List<string>()) && !TableTickRules.HasTicks(new List<string> { null, null })
      && TableTickRules.HasTicks(new List<string> { null, "a" }), "ticks: only a tickable row shown counts");
var marks = new HashSet<string> { "a", "c" };
Check(TableTickRules.AllOn(marks, new List<string> { "a", null, "c" }) && !TableTickRules.AllOn(marks, new List<string> { "a", "b" })
      && !TableTickRules.AllOn(marks, new List<string> { null }) && !TableTickRules.AllOn(new HashSet<string>(), new List<string>()),
      "ticks: all on only when every shown tickable row is ticked");
```

- [ ] **Step 2: Wire it** (csproj link, `Program.cs` call `TableTickChecks(scripts);  // the game's tick boxes (TableTickChecks.cs)`)
  and build: `dotnet build RealLifeOverhaul.Build/ContractCheck -c Release -v q` → FAIL (`TableTickRules` not found).
- [ ] **Step 3: Implement `TableTickRules`** (summary comment: game-free, checked by ContractCheck TableTickChecks).
- [ ] **Step 4: Run** `dotnet RealLifeOverhaul.Build/ContractCheck/bin/Release/net10.0/ContractCheck.dll "C:\Program Files (x86)\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed"`
  (build the mod first, see Task 4 Step 1) → the three `ticks:` checks pass; whole run `ALL CHECKS PASSED`.
- [ ] **Step 5: Commit** `Tables: rules for the tick box room and the all box`

### Task 2: The game's boxes taken into the frame, rows no longer grow

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/TableTickBox.cs`
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/AppShell.Ticks.cs`
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/AppShell.cs` (`Make`: two hook lines)
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/AppShell.Columns.cs:112` (`PrepareRow`'s `KeepOnly`)
- Test: `RealLifeOverhaul.Build/ContractCheck/TableTickChecks.cs` (source checks)

**Interfaces:**
- Produces `internal static class TableTickBox`:
  - `public const string RowName = "RloTick", AllName = "RloTickAll";`
  - `public static void TakeRowBox(GameObject rowSource, GameObject rowCopy)`: the toggle `EmployeeCellView.massActionToggle`
    of `rowSource` found in `rowCopy` by its path below the row, moved to be a direct child of the row named `RowName`,
    `LayoutElement.ignoreLayout = true`, anchored left-middle, size `BoxSize` x `BoxSize`, centred in `BoxPadLeft`,
    last sibling, inactive; its persistent listeners off (`onValueChanged.RemoveAllListeners()` and a fresh
    `Toggle.ToggleEvent`). Missing: `UiClone.Fallback(...)` once, nothing moved.
  - `public static Toggle TakeAllBox(GameObject myEmployees, GameObject rootCopy, Transform headers)`: the same for
    `MyEmployees.massActionsUI.massActionAllToggle`, found in `rootCopy` by its path below `myEmployees`, moved under
    `headers` as `AllName`, ignoreLayout, same size and place, inactive, listeners off; null (and one fallback line) if missing.
  - `public static void KeepRowSize(GameObject rowPrefab)`: every `ButtonEffects` in the row that is not on or under
    `RowName` gets `scaleOnHover` false as `BuildModeKit.KeepSize` does it (`JsonUtility.FromJsonOverwrite`, `enabled = false`
    if it stays true). Hover colour (`HoverEffect`) untouched.
- Produces on `AppShell` (partial, `AppShell.Ticks.cs`): `public Toggle TickAll { get; private set; }` and
  `public void SetTickRoom(float padLeft)`: header layout's `padding.left` set when different, header layout rebuilt.

- [ ] **Step 1: Write the failing source checks** in `TableTickChecks` (read files as `TableMarksChecks` does): `AppShell.cs`
  contains `TableTickBox.TakeAllBox(source, root, headers)` before `shell.ReadHeaders();`, and `TableTickBox.TakeRowBox(rowSource, shell.RowPrefab)`
  before `UiClone.StripGameScripts(shell.RowPrefab` and `TableTickBox.KeepRowSize(shell.RowPrefab)` after it; `AppShell.Columns.cs`
  `PrepareRow` keeps `TableTickBox.RowName`; `TableTickBox.cs` contains `ignoreLayout = true`, `SetAsLastSibling()`,
  `"{\"scaleOnHover\":false}"` and `UiClone.Fallback(` — each also run on a broken copy (the text with that part removed) that
  must fail, as `TableMarksChecks` does.
- [ ] **Step 2: Run ContractCheck** → the new checks FAIL.
- [ ] **Step 3: Implement** `TableTickBox`, `AppShell.Ticks.cs`, the hooks: in `Make` set `shell.TickAll = TableTickBox.TakeAllBox(source, root, headers);`
  right after the `headers` null check; `TakeRowBox` right after `shell.RowPrefab = UiClone.Asleep(...)`; `KeepRowSize` right after
  the row's `StripGameScripts`. `PrepareRow`: `UiClone.KeepOnly(t, "Background", "RaycastTarget", "EmployeeName", TableTickBox.RowName);`
  The header box must be taken before `KeepOnly(right, ...)` and the root-children loop destroy its original parent.
- [ ] **Step 4: Build the mod** (Task 4 Step 1 command) → 0 warnings; ContractCheck → `ALL CHECKS PASSED`.
- [ ] **Step 5: Commit** `Tables: the game's tick boxes kept in the table frame, rows stop growing on hover`

### Task 3: Ticks shown in the boxes, room by table

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/DataTable.Ticks.cs`
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/DataCellView.Box.cs`
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/DataCellView.cs` (`sealed partial class`; one line in `ShowMark`)
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/DataTable.cs` (one line at the end of `Fill`)
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/DataTable.Marks.cs` (one line at the end of `MarksMoved`)
- Test: `RealLifeOverhaul.Build/ContractCheck/TableTickChecks.cs`

**Interfaces:**
- Consumes: `TableTickRules.PadLeft/HasTicks/AllOn`, `AppShell.TickAll`, `AppShell.SetTickRoom`, `TableTickBox.RowName`.
- Produces on `DataTable`: `public bool Ticks { get; private set; }` (the shown rows have a tickable one: `MarkRows()` then
  `HasTicks(_markRows)`), `private void ShowTickBoxes()` (sets `Ticks`, `_shell.SetTickRoom(TableTickRules.PadLeft(Ticks))`,
  shows `TickAll` only when `Ticks`, its state `AllOn(_marks, _markRows)` set under a guard flag), and the all box's listener
  (added once, when the table is made or first shown): on → `MarkShown()`, off → `ClearMarks()`, ignored while the flag is set.
- Produces on `DataCellView`: `private bool ShowBox(bool on)` — false when the row has no `RowName` toggle (the square is
  used then); otherwise activates it as `on`, sets the row layout's `padding.left` to `PadLeft(_table.Ticks)` (on every
  row of the table, tickable or not), sets `isOn = _table.IsMarked(_row.Id)` with `_showingBox` true, and returns true.
  The toggle's listener (added once in `Bind`): ignored while `_showingBox`; else `_table.MarkClicked(_row.Id)`.

- [ ] **Step 1: Write the failing source checks**: `Fill` ends with `ShowTickBoxes();`; `MarksMoved` calls `ShowTickBoxes();`
  before `MarksChanged?.Invoke();`; `ShowMark` calls `ShowBox(on)` right after `on` is computed (before its early return, so rows that cannot be ticked get the padding too) and returns when it is true;
  `DataCellView.Box.cs` contains `_showingBox` around the `isOn` write and `_table.MarkClicked(_row.Id)`; `DataTable.Ticks.cs`
  contains `TableTickRules.AllOn(_marks, _markRows)` and both `MarkShown()` and `ClearMarks()`. Broken copies fail.
- [ ] **Step 2: Run ContractCheck** → FAIL.
- [ ] **Step 3: Implement** as in Interfaces. Set `isOn` (not `SetIsOnWithoutNotify`) so the toggle's `ButtonEffects` colour
  listener follows; the guard flags stop the mod's own listeners from answering it.
- [ ] **Step 4: Build mod + ContractCheck** → 0 warnings, `ALL CHECKS PASSED`; also `EconomyCheck` (`TableWidthChecks`) still passes.
- [ ] **Step 5: Commit** `Tables: ticks in the game's box, all box in the header, room only where rows tick`

### Task 4: Docs, full gate, in-game check

**Files:**
- Modify: `RealLifeOverhaul.Build/docs/game-ui.md` §47 ("The square" bullet → the game's box with the square as fallback; new
  bullets for the all box, the room, and no hover growth; the checks line names TableTickChecks)
- Modify: `RealLifeOverhaul.Build/docs/game-ui.md` §2 row paragraph (`massActionToggle` kept as `RloTick`; ButtonEffects'
  scaleOnHover off on mod rows)

- [ ] **Step 1: Gate.** `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release "-p:GameManaged=C:\Program Files (x86)\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed"`
  → 0 warnings, 0 errors; ContractCheck, EconomyCheck, NavCheck, PlannerCheck, CatalogueCheck, StandardCheck each
  `ALL CHECKS PASSED`; `python RealLifeOverhaul.Build/Workshop/locales.py` → `LOCALES OK`.
- [ ] **Step 2: Docs** as listed; commit `Tables: game-ui notes on the tick box`.
- [ ] **Step 3: In game (owner installs after approval):** Company › Staff and Cover show the game's box in each tickable
  row and "all" in the header; click, Ctrl-click, Shift-click, Ctrl+A and the all box agree with each other; Company ›
  Overview keeps the narrow left room and no box; hovering a row no longer moves it. If rows still move on hover, the
  1.05 scale was not the cause: find the real one before closing the step.
