# Personal-Übersicht (F9) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Company › Rota (game look) becomes an overview of all businesses with "Hire (worth it)", "Short", "Surplus" and "As of", kept fresh by a background daily cache, and opened with F9.

**Architecture:** A pure, Unity-free summary (`StaffSurvey`) turns a finished rota sheet (ladder + advisor roles + leftovers) into a small per-business record. A new rota job kind "Survey" runs the existing advisor + ladder pipeline in 2 ms slices and stores that record in a per-day cache (`StaffSurveyCache`), queued after day change, on staff changes and on opening the overview. The Rota list table reads the cache. A new key binding opens the tab.

**Tech Stack:** C# (Unity mod, game DLL references), EconomyCheck/ContractCheck/StandardCheck console checkers.

**Spec:** `docs/superpowers/specs/2026-12-08-personal-uebersicht-design.md`. Research: `.superpowers/sdd/2026-12-07-ui-cards-compact/staff-overview-recon.md`. Read both.

## Global Constraints
- Game-look only (`Economy/Company/CompanyApp*.cs`, `CompanyTables.cs`); the RLO kit gets no new columns.
- No change to the solver; the ladder changes only by Task 1b (hire candidates); no automatic hiring or firing.
- No save data: the cache lives in memory and is rebuilt after load.
- Background work: existing rota job flow, 2 ms per frame (`RotaSliceMs`); no per-frame work outside a running job beyond a cheap check; nothing allocated per frame.
- A player's click on a business (`JobShow`) is served before queued survey jobs.
- Surplus = workers left out with `RotaClash.Shared` or `RotaClash.Service`, plus workers with 0 hours in the best rung that are not `sheet.Fixed`. `RotaClash.Hours` is NOT surplus.
- Hire (worth it) = hire rungs of the ladder: count and groups' role names; "4+" when the ladder ended with `RotaEnd.Most`; "–" when none.
- Short = per group: ceil(uncovered value>0 station-hours of the best rung / 40) (Task 1b), role name + count; "–" when none.
- New locale keys only appended at the END of en/pt/zh-cn by script; never edit de.json by hand.
- Guarded: a fault in the survey switches the survey off for the session with one log line; the Rota tab still works as before.
- Files ≤ ~500 lines (split into partials by topic); short English comments.
- Never build with `-p:InstallToGame=true`; never write into game folders. Commits: "Company: <short casual English sentence>" (keys task may use "Core: "), no body, no attribution.

## Review Focus
- A business with no staff, or a business with no stations (HQ desk, `sheet.Fixed`): row must show "–", never throw.
- Many businesses (~45): the queue must not stall the player's own Rota clicks; frame time per slice stays ≤ 2 ms.
- Day change while a survey runs: the stale result is dropped or marked, not shown as the new day.
- Staff change (hire/fire/transfer) in one business: only that row recomputes.
- F9 while typing in a text field or with another panel holding keys: nothing happens (`Keys.Down` rules).

---

### Task 1: StaffSurvey summary and cache (pure + director job)

**Files:**
- Create: `Economy/Company/StaffSurvey.cs` (pure record + `Summarize`), `Economy/Company/CompanyDirector.Survey.cs` (job kind, cache, triggers)
- Modify: `Economy/Company/CompanyDirector.RotaJobs.cs` (new kind, priority for `JobShow`), `Economy/Company/CompanyDirector.Rota.cs` if the kind constants live there
- Test: `RealLifeOverhaul.Build/EconomyCheck/StaffSurveyChecks.cs` (+ quick flag `--staff-survey`, linked like other pure files)

**Interfaces:**
- Produces: `StaffSurvey` (fields: `Place`, `Day`, `HireCount`, `HireMore` (bool, "4+"), `HireGroups` (string[] role names), `Short` ((string role, int count)[]), `Surplus` (string[] names), `Ready` (bool)); `StaffSurvey.Summarize(...)` taking the plain arrays/values it needs (no Unity, no game types) so EconomyCheck can test it.
- Produces: `CompanyDirector.SurveyOf(string place) -> StaffSurvey` (null when not computed yet), `CompanyDirector.SurveyAll()` (queues every stale business), event or `_view.Changed()` call when a survey finishes.

- [ ] Write failing checks for `Summarize`: hire rungs 0/2/4+Most; short per role incl. zero filtered; surplus from Shared/Service/0-hour, excluding Hours and Fixed; empty business; day stamp.
- [ ] Implement `StaffSurvey.Summarize` until they pass.
- [ ] Add job kind Survey: runs the same read → advisor → ladder steps as a full job, then stores the summary in a per-place cache keyed by `Save.Day`; never overwrites what a running `JobShow` needs; `JobShow` jumps ahead of queued surveys.
- [ ] Triggers: after day change spread in idle (one business started per N real seconds or when the queue is empty); on staff change for that business (find the existing staff-change hook the director already listens to); `SurveyAll()` on opening the Rota tab for stale rows.
- [ ] Guard: a fault → one log line, survey off for the session.
- [ ] Gate: mod build 0/0, `--staff-survey`, `--rota` (unchanged rota checks still pass), ContractCheck, StandardCheck. Commit.

### Task 1b: Planer-Fix (hire candidates and Short from uncovered paying hours)

**Files:**
- Modify: `Economy/Company/RotaLadder.Steps.cs` (`NextHire`: candidate groups also from uncovered paying hours of the best rung), the place that yields per-group uncovered station-hours (from the plan's `_at`/`Value` grid or `Plan.Gaps`), `CompanyDirector.Survey.cs` (`SurveyShort` reads the new per-group figure)
- Test: `RealLifeOverhaul.Build/EconomyCheck/RotaPlanChecks.cs` or a new `RotaHireGapChecks.cs` (+ `--rota` still passes)

**Interfaces:**
- Produces: per group uncovered paying station-hours of a rung (e.g. `RotaRung.Uncovered[group]` or a helper `RotaLadder.UncoveredByGroup(sheet, rung, int[] into)`); `SurveyShort` uses ceil(hours / 40).

- [ ] Failing check reproducing GM Foods IV: one till group, 4 workers 10–30 h whose day/time wishes allow only ~50 of 105 paying till hours, customers lost; today the ladder ends `RotaEnd.Covered` with no hire rung. Expected after fix: a hire rung for that group when it pays (≥ 5 % and ≥ 50.00/week), else `TooLittle`/`Stock` naming that group; never `Covered` while paying hours stay uncovered.
- [ ] Check that shops already fully covered keep their ladder unchanged (no new rungs, same `Stop`).
- [ ] Implement: in `NextHire`, after the `RotaRole.Hire > 0` groups, add groups with uncovered paying station-hours in the current best week (most hours first), up to `GroupsTried`.
- [ ] Per-group uncovered paying hours available to the survey; `SurveyShort` = ceil(hours / 40) per group > 0.
- [ ] Timing: ladder step budget checks still pass (< 2 ms per step).
- [ ] Docs: economy-rota.md (hire candidates), the advice text stays truthful ("No further hire is advised" only when nothing paying is uncovered or no hire pays).
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck. Commit "Company: ...".

### Task 2: Rota list becomes the overview

**Files:**
- Modify: `Economy/Company/CompanyTables.cs` (`Rota` spec: add Hire (worth it), Short, Surplus, As of), `Economy/Company/CompanyApp.Rota.cs` (`RotaList` rows from `SurveyOf`, call `SurveyAll` on open, redraw on finished survey)
- Locales: en/pt/zh-cn appended keys for the four column heads and the "4+"/"…" texts if not existing
- Test: source checks in `StaffSurveyChecks.cs`; `locales.py`

**Interfaces:**
- Consumes: `CompanyDirector.SurveyOf`, `SurveyAll` from Task 1.

- [ ] Columns as in the spec table (Business, Type, Staff, Open hours, Hire (worth it), Short, Surplus, As of); sortable by count for Hire/Short/Surplus; "…" while not ready.
- [ ] Row click unchanged (opens that business's pages).
- [ ] Docs: game-ui.md and docs/features/economy-rota.md short section.
- [ ] Gate: build 0/0, `--staff-survey`, `--table-widths`, ContractCheck, StandardCheck, locales.py. Commit.

### Task 3: F9 opens the overview

**Files:**
- Modify: `Core/Keys.cs` (new `KeyAction.StaffOverview` and binding "staff_overview" F9 in KeyAction order; `character_report` → F9 + Shift), a small poller (pattern: `Diagnostics/CharacterLab.cs:60-80`) that calls `CompanyDirector.Instance.Open(TabRota, null)`; `Meta/OptionsTree.cs` (list the key), `RealLifeOverhaul.Build/ContractCheck/KeyClashChecks.cs` (F9 checked free for staff_overview like phone/walk); docs `docs/features/family.md` key table, `docs/features/meta.md:227`
- Locales: label key appended to en/pt/zh-cn

- [ ] With RLO kit on, F9 opens the kit's Company › Rota page (same `Open` path).
- [ ] Gate: build 0/0, ContractCheck (KeyClashChecks), StandardCheck, locales.py. Commit.
