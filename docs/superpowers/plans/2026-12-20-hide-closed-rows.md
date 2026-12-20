# Closed rows hidden by default: implementation plan

**Goal:** Applicants and Contracts tables hide closed rows by default; a new first drop-down entry, "All" shows them again.

**Spec:** `docs/superpowers/specs/2026-12-20-hide-closed-rows-design.md`

## Global constraints

- RLO house rules: C# 9, block namespaces, no LINQ, no Harmony, CRLF without BOM, short English comments, `/// <summary>` on types.
- No refactor or split of existing files; new code in new files with small hooks.
- Locales: only en, pt, zh-cn, new keys at the end, `reallife_` prefix, UTF-8 BOM and CRLF, no en/em dashes.

## Task 1: model and spec (Core/GameUi)

- `TableFilter`: `public const int AllOpen = -2; public string OpenKey; public bool Hides => OpenKey != null; public int Default => Hides ? AllOpen : -1;`
- `TableSpec.HidesClosed(string openKey)`: on the filter added last, sets `OpenKey` and `Chosen = AllOpen`.
- `TableRow.Closed`, cleared in `Clean()`.
- `TableModel` (made `partial`; new part `TableModel.Closed.cs`): `Close(int row)`, `Closed` (closed rows counted like kinds),
  hide in `Passes`, reset to `Default` in `Apply`, `Choose` accepting `AllOpen` where the filter hides; `Begin(spec, rows)` reads `row.Closed`.
- Checks (EconomyCheck `HideClosedChecks.cs`, subset `--hide-closed`, also in the full run): default hides; "all" shows;
  the closed kind shows; a filter without an open key never takes `AllOpen`; a chosen kind left empty goes back to the default;
  pinned rows follow only with `PinsFollowFilters`; totals add only rows shown; the second filter still works with the first hiding.

## Task 2: view

- `TableView.Shown`: offer when `KindsHeld >= 2` or (`Hides` and `Model.Closed > 0`).
- `TableView.Offer`: the open key first (kind `AllOpen`), then all, then kinds; the chosen option found for `AllOpen` and -1.
- `TableView.Picked` log names "all but closed".
- `DataTable.Panel.KindsPass`: `AllOpen` leaves a closed row out.
- ContractCheck `HideClosedChecks.cs`: source checks on TableView and KindsPass, each with a broken copy.

## Task 3: apps, locales, docs

- `RolesColumns.Applicants`: `.HidesClosed("reallife_hire_all_open")` after the stage filter; `RolesApp.Hiring`: `row.Closed = row.Kind == RolesColumns.StageGone`.
- `TechColumns.Contracts`: `.HidesClosed("reallife_tech_all_open")`; `TechApp.Pages.WriteContracts`: Closed for Lost and Declined.
- Locales en/pt/zh-cn: "Every stage but closed" / "Todas, exceto encerrados" / "除已关闭外的所有阶段";
  "All but lost and declined" / "Todos, exceto perdidos e recusados" / "除未中标和已拒绝外的全部合同".
- EconomyCheck: specs hide on filter 0 with keys present in the three locales. ContractCheck: both apps mark closed rows (broken copies).
- Docs: `docs/features/tech-hiring.md`, `docs/features/tech-firms.md`, README if it lists table features.

## Verification

Mod build 0/0, ContractCheck, StandardCheck, locales.py (26 known), EconomyCheck `--hide-closed`, then the full EconomyCheck (12 known).
