# Closed rows hidden by default (Applicants, Contracts)

Short design, approved by the owner on 20 Dec 2026 ("Weg 1, Vorschläge passen").

## Why

On Open Roles › Applicants and Tech › Contracts, finished entries such as "Declined" and "Lost" carry no information and stay for a month
(applicants: 30 days after applying; contracts: a month after the end, unpaid ones until paid). They clutter the tables.

## Goal

- Closed rows are hidden by default, are still saved, and can be shown again.
- Applicants: closed = Declined, Turned down, Took another job, Lapsed (the "Closed" kind, `RolesColumns.StageGone`).
- Contracts: closed = Lost and Declined only. Done and Failed stay visible (money may still be owed).
- Only these two tables for now. Others (Brands › Applicants, Services and Suppliers › Contracts, Career › Applications, ended ads,
  closed startups) can follow later with one line on their spec.

## Non-goals

- Nothing is deleted from the save; the game's own clean-up times stay as they are.
- The choice is not saved: each new session starts with closed rows hidden (that is the "permanent" part).
- The RLO interface's own Open Roles pages (`Scripts/Ui/Work/RolesLive*`) are not changed.
- No new control in the table head, and no filter panel on these tables.

## Approaches

1. **A new first entry in the existing state drop-down (picked).** "Every stage but closed" / "All but lost and declined" comes first
   and is chosen on opening; "Every stage" / "All contracts" and the kinds follow as before. No new control; other tables get it with one line.
2. A tick box "Show closed" in the table head: more visible, but a new element beside the drop-downs, the funnel and the bulk tick box.
3. A switch in the game's filter panel: only where the frame has one; the owner keeps the panel to Team for now.

## Design

- `TableRow.Closed` (bool, cleared with the row): the app marks a closed row.
- `TableFilter.OpenKey` and `TableFilter.AllOpen = -2`: a filter with an open key offers "all but closed" first; `Chosen` starts at
  `AllOpen`. Builder `TableSpec.HidesClosed(openKey)` applies to the filter added last.
- `TableModel`: keeps each row's closed mark; a row is left out when a filter's choice is `AllOpen` and the row is closed. A chosen kind
  that is left with no rows goes back to the filter's default (`AllOpen` where it hides, else "all"). `Choose` accepts `AllOpen` only
  where the filter hides.
- `TableView`: the drop-down is offered when the rows hold two kinds, or when the filter hides and some row is closed (so a table of
  only closed rows can still show them). Options: open key (AllOpen), all (-1), then the kinds with rows.
- `DataTable.Panel.KindsPass` treats `AllOpen` the same way, for a table with both a panel and a hiding filter.
- Apps: `RolesApp.Hiring` marks applicants of the Closed kind; `TechApp.Pages.WriteContracts` marks Lost and Declined contracts.
- Locales: `reallife_hire_all_open`, `reallife_tech_all_open` at the end of en, pt, zh-cn.

## Left to the builder

The exact words of the checks, the log line wording, where the new model code sits (a partial file is fine).
