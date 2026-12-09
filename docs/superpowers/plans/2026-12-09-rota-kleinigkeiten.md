# Rota-Kleinigkeiten (Reinigung außerhalb) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close the four small findings parked when cleaning outside the opening hours was merged (backlog "Später", owner 2026-12-09: "Rota-Kleinigkeiten als nächstes").

**Architecture:** Four local fixes in existing files, each with a minimal hook and an offline check. No new feature, no change to the solver's goals.

**Tech Stack:** C# Unity mod; offline checks in `RealLifeOverhaul.Build/EconomyCheck` (`--rota`).

**Spec:** none separate. The findings come from the final review of "Reinigung außerhalb" (`docs/superpowers/specs/2026-12-08-reinigung-ausserhalb-design.md`, which is the binding design for cleaning outside the opening hours). The four lines of the backlog are the requirement:
1. The day table does not name the cleaner in closed hours.
2. The live Day view shows only the opening hours plus or minus one hour.
3. The `lone` guard in `RotaFit.cs` should apply only at 0 hours.
4. A timing fixture is needed with a cleaner whom the opening hours cannot hold.

## Global Constraints
- **No refactors** of existing files, only the changes named here (owner: upstream merges stay possible).
- **Locale keys:** new keys appended at the END of en/pt/zh-cn; never hand-edit de.json. `python RealLifeOverhaul.Build/Workshop/locales.py --fill` must print LOCALES OK. No en or em dashes.
- **Never:** build with `-p:InstallToGame=true`, write into game folders, `git stash`, or commit game DLLs or decompiled code.
- **Commits:** "Rota: <short casual English sentence>", no body, no attribution.
- **Gate:**
  - `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` with 0 warnings and 0 errors;
  - `dotnet run --project RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release -- --rota` all pass (never without a mode: it hangs);
  - ContractCheck and StandardCheck pass (timing checks can flake: rerun once).

## Review Focus
- **Day table:** a closed hour where nobody works must still read "Closed". An open hour must read exactly as before.
- **Day view:** a day with no cleaning outside shows exactly the hours it shows today. A shift running to 24:00 must not run past the ruler's end.
- **The `lone` change:** it must not reintroduce the single cleaning hour that Mend drops, for a cleaner who has no hours yet.
- **The timing fixture:** it must really go through the outside pass of `ReachOnce` (`far` true), not only the inside one.

---

### Task 1: The four fixes

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/CompanyApp.RotaWeek.cs`, `RotaDay`, the `row.D` line (about :285).
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/Company/CompanyLive.Rota.cs`, `BoardOf`, the hour window (about :498-507).
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaFit.cs:293`, the `lone` guard.
- Modify: `Assets/Mods/RealLifeOverhaul/Locales/en.json`, `pt.json`, `zh-cn.json`: one new key at the END.
- Test: `RealLifeOverhaul.Build/EconomyCheck/RotaCleanOutsideChecks.cs` (its fixtures and helpers), plus a timing check beside the existing ladder timing in `RotaPlanChecks.cs` (about :692-719, the "rota plans timing" check) or in `RotaCleanOutsideChecks.cs`.
- Docs: `docs/features/economy-rota.md`, where the day table and the Day view are described, plus the cleaning-outside checks paragraph.

**Interfaces:** none new beyond the key `reallife_rota_hour_closed_who`.

- [ ] **Step 1: Day table.**
  - In a closed hour (`!open`) where `who` is not empty (somebody is on a shift, for example a cleaner before opening), `row.D` is `CompanyText.T("reallife_rota_hour_closed_who", "who", who)`.
  - en: `"reallife_rota_hour_closed_who": "Closed: {who}"`; pt "Fechado: {who}"; zh-cn "关门：{who}".
  - A closed hour with nobody stays `reallife_rota_closed`. The open branch is unchanged.
  - Source rule in the checks, with a variant that must fail.

- [ ] **Step 2: Day view window.**
  - The ruler (`FirstHour`, `LastHour`, `Hours`) covers the opening hours plus or minus one hour, as today, widened to every hour any lane works that day: the first hour with a shift, and the end of the last shift, clamped to 0..24.
  - `OpenFrom`/`OpenTo` stay exactly what they are today: the opening hours plus or minus one, or the 6-24 default on a day with no opening.
  - A day the business does not open but where somebody works (should not happen after cleaning outside, but the rota as it is can have it) also shows that work.
  - Source rule with a variant that must fail. If `BoardOf` is reachable offline, also a behavioural check: a cleaner 05-08 before a 09-17 opening gives FirstHour 5, and the same day without the cleaner gives FirstHour 8.

- [ ] **Step 3: The `lone` guard.**
  - `lone` additionally requires `_hours[w] == 0`, so it reads `need == 1 && _hours[w] == 0 && !CleanInHours && <cleaning group>`.
  - Write the comment so it says why: only a cleaner with no hours yet gets a lone hour that Mend would drop.
  - First add a failing fixture in `RotaCleanOutsideChecks.cs`. A cleaner with least == most, one hour short after the shifts the opening holds, with the only remaining legal hour an isolated one on a new day. Before the fix they end one hour short (left out). After it they reach their least.
  - Keep the existing check that a cleaner with no hours gets no lone Mend-dropped hour, and make sure it still passes.

- [ ] **Step 4: Timing fixture.**
  - A business of the largest size the existing timing checks use (40 stations, 60 employees, 7 days).
  - Its cleaners ask for more hours than the opening hours hold, so that `ReachOnce` runs its outside pass for them (`far` true).
  - Measure the longest single step of the ladder as the best of five runs, as `RotaPlanChecks` does. Assert it stays under the same bound as the existing ladder timing (2.0 ms).
  - Also assert the fixture really took cleaning hours outside the opening hours, so that it measures the path it is meant to.
- [ ] **Step 5: Docs.**
  - Day table: closed hours name who works in them.
  - Day view: the ruler widens to the shifts outside.
  - The `lone` rule.
  - The new timing check in the checks list.
- [ ] **Step 6: Gate, then commit.** Run the gate from Global Constraints. Commit with `git commit -m "Rota: cleaners show in closed hours and day view, lone hour only at zero, outside timing"`, or split the commit per fix with "Rota: " one-liners.
