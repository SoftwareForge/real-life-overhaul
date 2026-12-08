# Rota overview: status, summary, clickable people Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Rota list shows at a glance whether each business is optimal (colour-coded status), the business page leads with a BAScheduler-style summary (Missing / Not needed / Plan) with clickable names, people rows open full details instead of truncated text, and a person links to the game's MyEmployees app (fallback: the mod's Staff page).

**Architecture:** Game-look Rota UI in `Scripts/Economy/Company/CompanyApp.Rota*.cs` (list: `CompanyApp.RotaSurvey.cs`, `StaffSurvey*.cs`, columns in `CompanyTables.cs`; page: `CompanyApp.RotaPlans.cs` `RotaPlans(box, sheet)` with `InfoBox` sections, people rows `RotaYourPeople`, row clicks `CompanyApp.cs:125-135` `RowClicked`; staff link `CompanyApp.Hierarchy.cs:305-311` `OpenStaff`). Planner data: `RotaRung` (`Left`, `HoursOf`, `Hires`, `Unmet`), `RotaLeft` (`Worker`, `Least`, `Room`, `Why`, `Asked`, `Held`), `RotaRange`, `RotaDemandState`. Kit UI `Ui/Company/CompanyLive.Rota.cs` gets the punctuation fix.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey` (and the UI/table checks that cover CompanyApp, grep Program.cs), ContractCheck, StandardCheck.

**Spec:** `docs/superpowers/specs/2026-12-08-rota-uebersicht-design.md`. Related: `docs/superpowers/specs/2026-12-08-personal-uebersicht-design.md`.

## Global Constraints
- Status order and colours: red "Uncovered hours: N" > orange "Hire N <job>" > orange "Surplus: N" > yellow "Better plan: +$X a week" > green "Optimal"; grey "–" without staff or not computed; further issues after " · ".
- "Better plan" threshold: best rung with the people you have beats "As it is" by at least max(2 % of "As it is" weekly profit, $100).
- "Short" colours nothing.
- Ladder, valuation, solver, "Fill the rota", "Use this plan", confirm dialogues unchanged.
- Frame budget: ≤ 2 ms per frame for any list computation, no per-frame allocations; heavy work spread over frames like the existing survey.
- Link: the game's MyEmployees app on that person if reliably possible; otherwise the mod's Staff page (`OpenStaff`, "emp:<id>"); decision documented in `docs/features/economy-rota.md`.
- New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Never build with `-p:InstallToGame=true`; never write into game folders; never use `git stash` (other worktrees run in parallel). Files ≤ ~500 lines (split partials); short English comments. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- A business with surplus AND a better plan: orange first, yellow after " · "; a business with only Short: green.
- A business not yet computed or with no staff: grey "–", no exception.
- Summary for a hire rung: Missing lists the hire's job and hours; Not needed lists left-out people of that rung, not of "As it is".
- People row click then switching plan: details follow the picked plan; Back returns to the summary.
- MyEmployees link when the person is no longer employed (fired meanwhile): no crash, falls back or does nothing with a note.

---

### Task 1: List status column and punctuation fix

**Files:**
- Modify: `CompanyApp.RotaSurvey.cs`, `StaffSurvey.cs` / `StaffSurveyCells.cs` (status + gain of best-with-people vs "As it is"), `CompanyTables.cs` if the column needs a new name/width, `CompanyApp.RotaPlans.cs:44` and `Ui/Company/CompanyLive.Rota.cs:588` (". " join), locale `needs_*` texts.
- Test: `--staff-survey` (status order, threshold at exactly the boundary, Short-only → Optimal, no staff → grey), `--rota` unchanged.

- [ ] Failing checks as above, plus the joined text "…you have. Left without hours: 1.".
- [ ] Implement until they pass.
- [ ] Docs: `docs/features/economy-rota.md` (list status), README if it lists the Rota list.
- [ ] Gate: build 0/0, `--staff-survey`, `--rota`, ContractCheck, StandardCheck, locales.py. Commit.

### Task 2: Summary box, clickable people, short cells, link

**Files:**
- Modify: `CompanyApp.RotaPlans.cs` (summary section first in `RotaPlans(box, sheet)`; `RotaYourPeople` rows pickable with an id like "who:<w>"; short cells), `CompanyApp.cs` `RowClicked` (person pick → person details in the box; Back → summary), `CompanyApp.Rota.cs` (short forms next to `RotaRange`/`RotaDemandState`/`RotaNeeds`), link code (new file, e.g. `CompanyApp.RotaLink.cs`).
- Research first: how the game's MyEmployees app (`AppName.MyEmployees`) opens and whether it can select one employee (game DLL decompile under the repo's usual research path; `.superpowers/research/2026-12-08-app-order.md` names the app enum). Write findings to `.superpowers/research/2026-12-08-myemployees-link.md`.
- Test: EconomyCheck checks for the summary content per rung (Missing/Not needed/Plan), short forms, pick/back state; whatever UI check covers CompanyApp rows.
- Docs: `docs/features/economy-rota.md`, Guide page text if it describes the Rota page.

- [ ] Research note on the MyEmployees link; decide.
- [ ] Failing checks as above.
- [ ] Implement until they pass.
- [ ] Docs.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, UI checks, ContractCheck, StandardCheck, locales.py. Commit.
