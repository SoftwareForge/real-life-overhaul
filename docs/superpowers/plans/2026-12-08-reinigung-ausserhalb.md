# Reinigung außerhalb der Öffnungszeiten Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The rota ladder may plan cleaning shifts in any hour of a day the business opens (before opening and after closing), so cleaners keep their hours when the no-gap rule closes uncrewed hours.

**Architecture:** A cleaning-only availability mask "day open" next to the existing "hour open" mask, used wherever the ladder offers cleaning hours (`RotaLadder.Week`, `RotaShiftRules.Lanes`, `RotaFit`). Valuation (`CleanSales`) already counts every hour of an open day. Shifts written as today; the confirm dialogue warns that the HR manager's auto fill would remove shifts outside opening hours.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey`; ContractCheck; StandardCheck.

**Spec:** `docs/superpowers/specs/2026-12-08-reinigung-ausserhalb-design.md`. Research: `.superpowers/research/2026-12-08-cleaning-closed-hours.md`. Builds on the no-gap rule (`docs/superpowers/specs/2026-12-08-rota-ohne-luecken-design.md`, merged before this starts).

## Global Constraints
- Cleaning stations: any hour 0–24 of a day with `isOpen` and at least one opening hour; never on a closed day; never a shift over midnight; at most 12 h a shift, one shift a person a day, below 14 h of work a person a day.
- Worker demands (no shift between hours, fixed times, hours a week) are kept exactly as today.
- Non-cleaning stations unchanged; whether an hour may stay open unchanged (a cleaner never crews an hour).
- Wages counted for every shift hour; cleaning hours count toward hours-a-week demands.
- "As it is" and the solver unchanged; businesses cleaned by the mod's cleaning service unchanged.
- Confirm dialogue mentions that the HR manager's auto fill removes shifts outside opening hours when the plan has any.
- `RotaLedger.GapRuns` ("Fill the gaps") verified to accept such shifts; not changed unless broken.
- Ladder step budget unchanged (< 2 ms per step). Files ≤ ~500 lines (split partials). Short English comments.
- New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Never build with `-p:InstallToGame=true`; never write into game folders. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- A cleaner whose least hours fit only with hours outside opening: now keeps them; no shift over midnight or over 12 h.
- A cleaner with "no shift 22–6": never placed there.
- A day the no-gap rule closes entirely: no cleaning shift on it.
- Shops where cleaning already fits inside opening hours: ladder unchanged.
- The souvenir-shop fixture from the no-gap task: best rung no longer loses the cleaner.

---

### Task 1: Cleaning mask "day open"

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaLadder.Week.cs` (`_cleanFree`, `CleanMove`, least-hours top-up, `CleanBlocks`), `RotaShiftRules.cs` (`Lanes` for cleaning), `RotaFit.cs` (reach), the write path only if a shift outside opening hours is dropped today (`RotaGame.Write.cs`), confirm dialogue text (`CompanyDirector.RotaFill.cs`)
- Test: new `RealLifeOverhaul.Build/EconomyCheck/RotaCleanOutsideChecks.cs` wired into `--rota`
- Docs: `docs/features/economy-rota.md` (cleaning sections ~:167-168, :219, :274), README if it lists rota behaviour

- [ ] Failing checks: as in Review Focus (keeps least hours via outside hours; never over midnight / > 12 h / closed day; demand window kept; unchanged where it already fits; souvenir fixture cleaner kept); GapRuns accepts an outside cleaning shift; dialogue mentions the HR auto fill when any shift is outside.
- [ ] Implement until they pass; existing `--rota`, `--staff-survey` pass.
- [ ] Docs.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck, locales.py. Commit.
