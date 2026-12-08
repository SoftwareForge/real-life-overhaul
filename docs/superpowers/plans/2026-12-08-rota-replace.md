# Rota: whom to replace and why Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The ladder tries, for a few people whose own wishes cost the business, the week without them plus one wish-free stand-in of their group; a worthwhile swap shows as a "Replace" column in the staff overview (F9) and as one line per person with gain and reason on the business's planner page.

**Architecture:** A new ladder phase `SeqReplace` in a new partial `Economy/Company/RotaLadder.Replace.cs`, entered where the ladder ends today (`_seq = SeqDone` sites: RotaLadder.Hires.cs:25,43,78; RotaLadder.Steps.cs:344). It reuses the hire machinery: `Run(_outlook.Best, CutBlocks, _mode, extra: group)` (Hires.cs:52-54) with the synthetic worker built in `Build` (Steps.cs:351-402: `Going(_shop, group)` wage, `HireDemands` 40 h, `HireSkill`), plus a new `_without` worker (-1 none) whose `Can` is zeroed in `Build` next to `_benched` (Steps.cs:385) and who is skipped where least hours are counted (Week.cs:53, Week.cs:101, Left.cs:18-90 `Leftover`, Left.cs:~35 `Held`). Results go into `RotaLadderResult` (RotaLadder.cs:127-155) as a small fixed array, outside `Rungs` (so `RotaLadderHash`, RotaPlanChecks.cs:207, is unchanged). Both the page job and the survey job run the ladder through `_rotaLadder.Step()`, so both get it. The survey copies it in `StaffSurvey.Summarize` (StaffSurvey.cs:139) via `SurveyKeep` (CompanyDirector.Survey.cs:245); the overview column is written in CompanyApp.RotaSurvey.cs; page lines in `RotaSummary` (CompanyApp.RotaBrief.cs:22-73) and the person box (`RotaPerson`, CompanyApp.RotaPlans.cs:164-229). Paths relative to `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/` unless stated.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey`; ContractCheck; StandardCheck; `RealLifeOverhaul.Build/Workshop/locales.py`; `perl RealLifeOverhaul.Build/Workshop/check.pl -v en.json`.

**Spec:** `docs/superpowers/specs/2026-12-08-personal-uebersicht-design.md` lines 18-27 (owner decision 2026-12-08, "Bonus, neu gefasst").

## Global Constraints
- Calculation (owner): take person X out of the week, add a wish-free worker of the same group exactly as the ladder computes a hire (40 h, market wage `Going`, `HireSkill`), recompute the best week, compare with the week with X.
- Threshold as for hires: reuse `Need(before)` (RotaLadder.Hires.cs:111: max(`GainLeast` 50.00 a week at today's prices, 5 % of the baseline net)). Below it: no Replace entry.
- Candidates (owner): only people with restricting wishes (Hours least > 0 or most < none, Days, FreeDays, NoHours, NoShiftKind, OnStation) in businesses with open hours (baseline `Sum.Hours > Sum.Manned` or any `Uncovered`) or who get too little work (in the baseline's `Left` with `Why == RotaClash.Hours`, or baseline `HoursOf[w]` below their least). Never fixed people (`Home(problem, w) == -1`). At most `ReplaceMost = 3` candidates per ladder, ordered by the baseline's `DemandCost[w]` (highest first), ties by fewer `HoursOf[w]`, then worker index.
- Baseline: the recommended rung when it is a Hire rung (X plus its hires, `_hires`/`_hired` as at that rung); otherwise the Best rung (`Rungs[1]`) with no hires. The stand-in run uses the same candidate definition as a hire (`_outlook.Best`, `CutBlocks`, `_mode`). Gain = stand-in week `Sum.Net` − baseline `Sum.Net`.
- Owner-accepted limits (state in docs): no hiring cost, no learning time, no check that the job market has such a person.
- Ladder rungs, `Recommended`, the solver and every existing ladder output unchanged: existing ladder hash checks stay green without edits; the Replace phase is deterministic (stepped == one go).
- Cost: at most `ReplaceMost` extra `Run`s per ladder; each `Step` stays within the existing per-step budget (`RotaLadderTiming`, RotaPlanChecks.cs:~680-720, longest step < 2.0 ms); no allocation once grown (reuse arrays as `Run`/`CopyRung` do); nothing per frame outside the rota job.
- Display (owner): overview column "Replace", e.g. "Margaret Louis +$420/wk", sorted by gain (best candidate's gain as sort key, a dash sorts as 0); planner: one line per person with gain and reason (the costly wishes, in the short wish words of `RotaAsksShort`, CompanyApp.RotaShort.cs:21). Names clickable as elsewhere (`RotaBrief.Person/PersonIn`, `RotaNames`).
- The status chip/colour of the overview rows is unchanged (no new status issue).
- Files ≤ ~500 lines: RotaLadder.Steps.cs (518) and RotaLadder.cs (515) get only the minimal hooks; new code in new partials/files. StaffSurveySourceChecks pins CompanyDirector.RotaJobs.cs, Survey.cs, SurveyJob.cs, StaffSurvey.cs under 400 lines. New checks in new files.
- Locale: new keys appended at the END of en.json, pt.json, zh-cn.json in the same commit (pt/zh-cn may be English via `locales.py --fill`), never edit de.json by hand; `LOCALES OK`; British English, no dashes in texts; `check.pl` clean. Guide `reallife_guide_economy_rota` (en/pt/zh-cn) and `docs/features/economy-rota.md` updated; a What's-new row `reallife_changes_100_NN` (next number after the last).
- Never build with -p:InstallToGame=true; never write into game folders; never `git stash`. Short English comments; keep encoding/CRLF. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- A business where nobody has wishes, or with only fixed people: no Replace entries, no extra runs, ladder output identical.
- AsItIs advised (`RotaBrief.AsItIsAdvised`): baseline is the Best rung; an entry still appears only above the threshold; nothing turns red/orange.
- A person who can work two groups: stand-in is for their home group (`Home`), stated in the reason.
- Survey row computed, then the person leaves (roster changes): row goes stale as today; no stale names clickable into a missing person (the page falls back as for other names).
- The page and the survey show the same figure for the same day (same ladder).

---

### Task 1: The ladder's Replace phase

**Files:** Create `RotaLadder.Replace.cs` (phase, candidate pick, result copy); minimal hooks in `RotaLadder.Steps.cs` (`SeqReplace` constant, `_without` in `Build`) and the `SeqDone` sites; `_without` skips in `RotaLadder.Week.cs`/`RotaLadder.Left.cs`; `RotaLadderResult` gains `RotaSwap[] Swaps` (fixed `ReplaceMost`), `int SwapCount` with `RotaSwap { int Worker; int Group; long Gain; long Need; long BaseNet; }` (names your call, keep them). Test: new `RealLifeOverhaul.Build/EconomyCheck/RotaReplaceChecks.cs`, registered in `Rota()` (RotaChecks.cs:~41).

**Interfaces — Produces:** `RotaLadderResult.Swaps/SwapCount`, sorted by gain descending, only entries ≥ `Need`.

- [ ] Failing checks: GM Foods IV fixture (`RotaGapSupermarketCase`, RotaHireGapChecks.cs:~42-87) yields a Replace for a wish-bound till worker with gain ≥ need; a shop with no wishes yields none and the same ladder hash as before; fixed people never; ≤ 3 candidates tried (count runs); threshold edge (gain just below need → none); baseline = recommended Hire rung when one is advised; stepped == one go for Swaps; `RotaLadderTiming` still < 2.0 ms per step; existing `--rota` checks unchanged.
- [ ] Implement until green. Gate: Release build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck. Commit.

### Task 2: Overview column "Replace"

**Files:** `StaffSurvey.cs` (store up to `ReplaceMost` swaps: name, worker id, gain; `ReplaceSort` = best gain), `StaffSurveyCells.cs` (`Replace(StaffSurvey s, string format)` → "{name} +{amount}/wk", more than one: first plus "+N", dash when none, "…" while waiting), `CompanyDirector.Survey.cs` `SurveyKeep` (names via `RotaGame.WorkerName`, ids via the sheet's workers), `CompanyTables.cs` `Rota` spec (9th column `reallife_rota_col_replace`, `TableSort.Number`; `TableSpec.MaxColumns` = 9) and the column constants in `CompanyApp.RotaSurvey.cs:12`, cell write in `RotaSurveyCells`; locale keys `reallife_rota_col_replace`, `reallife_rota_sv_replace`. Tests: `StaffSurveyChecks.cs` family (new file `StaffSurveyReplaceChecks.cs` with `SurveyLadder` extended or a sibling helper), `StaffSurveyCellSourceChecks.cs` pinned column string updated.

**Interfaces — Consumes:** Task 1 `Swaps/SwapCount`. **Produces:** `StaffSurvey.Replace*` fields used by Task 3 if the page reads the survey.

- [ ] Failing checks: summary copies swaps in gain order with names and ids; cell words for none / one / several / waiting; sort key; column spec pinned; money format as elsewhere in the table.
- [ ] Implement until green. Gate as Task 1 plus `locales.py`, `check.pl`. Commit.

### Task 3: Planner lines, person box, docs

**Files:** `CompanyApp.RotaBrief.cs` (`RotaSummary`: after the No hours block, a "Replace" row per swap: clickable name, "+$420/wk", reason = their wish words from `RotaAsksShort` and the group's stand-in, e.g. "asks 10-20 h, 2 days off; a full-time Cashier in their place"; follow `RotaBriefNames` rule for many), `CompanyApp.RotaPlans.cs` `RotaPerson` (one line in the person's box when they are a swap), `RotaBrief.cs` game-free helpers if needed; locale keys (`reallife_rota_brief_replace` + line format); guide `reallife_guide_economy_rota` bullet in "# The plans" (en/pt/zh-cn), `docs/features/economy-rota.md` (ladder section, cost, staff overview table, page section, not-checked list), What's-new row, `README.md` if it lists rota features. Test: `RotaBriefChecks.cs` family (new file `RotaBriefReplaceChecks.cs`): words, order, no line when none, AsItIs advised still plain.

**Interfaces — Consumes:** Task 1 `Swaps` (the page's own `sheet.Ladder`).

- [ ] Failing checks as listed.
- [ ] Implement until green. Gate as Task 2. Commit.
