# Cell Tooltips Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every cell of the mod's `Core/GameUi` tables shows its full text in the game's tooltip when, and only when, the text is cut with "…".

**Architecture:** A `TooltipTarget` subclass `CellTip` (pattern `Construction/BuildModeTip.cs`) is added once to each pooled cell in `AppShell.PrepareRow`; the cell view hands it the column title and the cell's text when it writes the cell; on hover it checks the TMP truncation and only then adds header + label to the game's `TooltipSystem`.

**Tech Stack:** C# Unity mod, TextMeshPro, the game's `Tooltip.TooltipSystem`; source-rule checks in ContractCheck.

**Spec:** `docs/superpowers/specs/2026-12-09-cell-tooltips-design.md`

## Global Constraints
- Only when cut: TMP `isTextTruncated` (or equivalent rect test) at hover time; a fitting text shows nothing.
- Header = the column's title as the table header shows it; label = the cell's full text.
- Row click, selection, hover tint and scrolling unchanged; the tooltip must not take the click.
- No per-frame cost (work on pointer enter only); no new allocation per row write beyond storing two strings.
- Fallback: game tooltip types missing or throwing → no tooltip, one log line, feature guard as `BuildModeTip` (`Guard.For`, `Guard.Fail`).
- Existing large files (`AppShell*.cs`, `DataCellView.cs`, `DataTable.cs`) get only minimal hooks; new code in a new file `Core/GameUi/CellTip.cs`. Owner: no refactors (upstream merges).
- Kit tables (`Ui/UiDataTable`, BizMan Ops) unchanged.
- Never build with `-p:InstallToGame=true`; never write into game folders; never `git stash`. Short English comments; CRLF, valid UTF-8. Commits "UI: <short casual English sentence>", no body, no attribution.
- Gate: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` 0/0; ContractCheck, StandardCheck, NavCheck (`dotnet run --project RealLifeOverhaul.Build/<X>/<X>.csproj -c Release`); `python RealLifeOverhaul.Build/Workshop/locales.py` if locales change.

## Review Focus
- A table whose rows are reused while the pointer rests on a cell (pooled rows, a refresh): the tooltip shows the cell's current text, never a stale one.
- A cell with rich text or an icon sprite tag: the label shows readable text (tags kept as the cell has them, no raw `<sprite>` garbage if the tooltip cannot show it — strip sprite tags).
- Empty cells and the dash cells: never a tooltip.
- Tables using `TableView`/`ITableSource` (not measured): tooltips work there too (same pooled cell).
- A window resize (16:9 ↔ 21:9) that makes a cut text fit: no tooltip after the resize.

---

### Task 1: CellTip on every table cell

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/CellTip.cs`
- Modify: `Core/GameUi/AppShell.Columns.cs` (`PrepareRow`/`OneLine`: add the component to each `Cell0..Cell8` once, raycast so hover reaches it without taking the row's click), `Core/GameUi/DataCellView.cs` (`SetData`: hand title + text to the cell's tip), wherever the column titles are known (`DataTable`/`TableSpec` header), `RealLifeOverhaul.Build/docs/game-ui.md` (section on table cells), `reallife_changes_next` (en/pt/zh-cn), README if it lists UI features
- Test: `RealLifeOverhaul.Build/ContractCheck/CellTipChecks.cs` (registered as `SelectorChecks` is)

**Interfaces — Produces:**
```csharp
internal sealed class CellTip : TooltipTarget {
    public void Set(string title, string text);          // called when the cell is written
    internal static bool Wants(bool truncated, string text);   // game-free: truncated && text has visible content (not empty, not "-", not only tags)
    internal static string Plain(string text);           // strips <sprite…> tags; keeps other rich text
}
```
- [ ] **Step 1: Failing checks**: `Wants(true, "Up to $43.86 an hour")` true; `Wants(false, "x")` false; `Wants(true, "")`/`Wants(true, "-")`/`Wants(true, "<sprite=3>")` false; `Plain("<sprite=3> Late")` == "Late"; source rules (each with a variant that must fail): `PrepareRow` adds `CellTip` once per cell (guarded by `GetComponent`), `DataCellView.SetData` calls `Set(`, `ShowTooltip` reads `isTextTruncated` before adding anything, `CellTip` uses a `Guard.For` feature guard.
- [ ] **Step 2: Run** ContractCheck → fails.
- [ ] **Step 3: Implement.** Truncation read on hover only (`ForceMeshUpdate` once if needed). Hover must keep the row's click: the cell's raycast target stays as the game row's `RaycastTarget` handles clicks; if the TMP is not a raycast target, enable it and make sure the click still reaches the row (pointer-click events bubble to the parent handler) — state which in the report.
- [ ] **Step 4: Run** build 0/0, ContractCheck, StandardCheck, NavCheck → green.
- [ ] **Step 5: Commit** "UI: table cells show their full text as a tooltip when cut".
