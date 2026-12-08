# Rota ohne unbesetzte Stunden Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every rung of the rota ladder except "As it is" opens only hours in which the smallest selling crew is there (`Sum.Hours == Sum.Manned`); hours that cannot be crewed are closed, even where that takes someone below their least hours.

**Architecture:** A hard rule in the ladder's candidate choice (`RotaLadder.Better` and the candidate weeks of the best and hire rungs): a gap-free week always beats one with open uncrewed hours, before "people kept" and before net. Where no candidate is gap-free, the week is cut again (uncrewed open hours closed, solved again) until it is. Uncovered paying hours (`RotaRung.Uncovered`) keep counting the advised paying hours nobody stands at, closed or open, so hire candidates and "Short" stay.

**Tech Stack:** C# (Unity mod, game DLL references), EconomyCheck/ContractCheck/StandardCheck console checkers.

**Spec:** `docs/superpowers/specs/2026-12-08-rota-ohne-luecken-design.md`. Background: `docs/features/economy-rota.md` (ladder, `Extend`, `RotaFit`, hire candidates).

## Global Constraints
- Rule applies only where the ladder advises hours (`Advised`, a business with customers); fixed-hours places, factories, warehouses, HQ unchanged.
- "As it is" (rung 0) is never changed. "Fill the rota" (`r.Fill`, hours kept) keeps today's opening hours and is not cut.
- Criterion: an open hour is crewed iff `RotaAdvisor.Crewed(shop, cell, at)`; a rung keeps the rule iff `Sum.Hours == Sum.Manned`.
- Order in `Better` for rungs above "As it is": gap-free first, then people within their range / fewer left out, then net (unchanged tail).
- Somebody pushed below their least hours is left out with 0 hours and named (existing `RotaFit` / `RotaLeft` path); never written short; a rung with anybody outside their range stays unusable as today.
- Cleaning shifts may stay outside opening hours as today.
- `RotaRung.Uncovered` and `StaffSurvey.ShortOf` keep counting advised paying hours nobody stands at, including hours the rule closed; the GM Foods IV fixture keeps 2 cashiers advised and Short 2.
- No solver change. No automatic hiring/firing/writing.
- Ladder step budget unchanged (< 2 ms per step, existing timing checks).
- Files ≤ ~500 lines (split partials by topic, e.g. `RotaLadder.Crew.cs`); short English comments. New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Never build with `-p:InstallToGame=true`; never write into game folders. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- A shop with no cashier at all (only cleaners/stockers): best rung closes every hour; page and overview show that sensibly, no throw, no division by zero.
- A shop already gap-free: ladder identical to before (rungs, Stop, Recommended).
- `Extend` (hours opened for least hours) no longer yields a rung with uncrewed open hours.
- Hire rungs: each is gap-free and still opens the paying hours the hire can crew.
- Lean and staff-first modes both obey the rule.

---

### Task 1: The no-gap rule in the ladder

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaLadder.Steps.cs` (`Better`, `Moded`/`AfterFill`/`TryAdvised`/`BestDone` candidate flow), `RotaLadder.Week.cs` (`Extend`, the cut of uncrewed hours around :430), `RotaLadder.Hires.cs` (hire candidates gap-free; `Uncover` still counts closed paying hours); new partial if a file passes ~500 lines.
- Modify: page texts only if a reason for a closed hour or a left-out person is missing (`Changes`, `RotaWhy.NoCrew` exists).
- Test: `RealLifeOverhaul.Build/EconomyCheck/` new `RotaNoGapChecks.cs` (wired into `--rota`), reuse the GM Foods IV fixture of `RotaHireGapChecks.cs`.
- Docs: `docs/features/economy-rota.md` (ladder table "Best with the people you have", `Extend` paragraph, "When the hours kept are too few"), README if it lists rota behaviour.

**Interfaces:**
- Consumes: `RotaWeekSum.Hours/Manned`, `RotaAdvisor.Crewed`, `RotaRung.Uncovered`, `RotaLadder.Writable`, `RotaRung.Usable`.
- Produces: unchanged public shapes; rungs ≥ 1 of an advised business satisfy `Sum.Hours == Sum.Manned`.

- [ ] Step 0 (research, read-only): in `G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed\BigAmbitions.dll` check whether shorter opening hours have a side effect (reputation, customer count, loyalty, an alert). Record findings in the report; if one exists, stop with NEEDS_CONTEXT before coding.
- [ ] Write failing checks: (a) GM Foods IV fixture: best rung `Hours == Manned`, cleaners who no longer reach their least hours are in `Left` with 0 hours, hire rungs gap-free, 2 cashiers still advised, `Uncovered` of the till group unchanged vs today; (b) a gap-free shop: ladder identical to before; (c) shop without any service worker: best rung 0 open hours, no throw; (d) lean and staff first both obey; (e) `Extend` candidate with uncrewed hours never chosen.
- [ ] Implement until they pass; existing `--rota`, `--staff-survey` checks still pass (adjust only expectations the spec changes, each named in the report).
- [ ] Docs.
- [ ] Gate: build 0/0, EconomyCheck `--rota` and `--staff-survey`, ContractCheck, StandardCheck, locales.py if keys added. Commit.
