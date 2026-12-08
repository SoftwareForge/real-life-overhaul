# Rota summary: "No hours" line Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** People a plan leaves with 0 hours because their own demands fit no open hour (reason `RotaClash.Hours`, e.g. Neil Bruno at Coffeehut) appear in the page summary on their own line "No hours", and the list's Surplus counts them.

**Architecture:** `RotaBrief` (Scripts/Economy/Company/RotaBrief.cs) gets a second rule next to `NotNeeded`: `NoHours(r, w, fixedOf)` = left out for their own Hours (`LeftOf(r,w) >= 0 && Why == RotaClash.Hours`) and not fixed. The summary (`CompanyApp.RotaBrief.cs`) adds a row "No hours" after "Not needed", with clickable names like Not needed (same 6-button cap and "+N more" note) and a short reason ("0 of 10-30 h, their hours don't fit the opening"). `StaffSurvey.SurplusOf` counts `NotNeeded || NoHours`; the list status "Surplus: N" follows.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey`; ContractCheck; StandardCheck; locales.py.

**Spec:** `docs/superpowers/specs/2026-12-08-rota-uebersicht-design.md` plus owner decision 2026-12-08: "Eigene Zeile" — a separate "No hours" line under "Not needed"; the list counts them as Surplus. "Not needed" keeps meaning "the plan has no use for them"; "No hours" means "wanted, but their hours don't fit".

## Global Constraints
- Summary row order: Missing, Not needed, No hours, Plan. The "No hours" row is shown only when someone qualifies (no "Nobody" row for it).
- Each name a button that opens the person's details (as Not needed); first 6 as buttons, then "+N more: pick them in the table." (existing key).
- Short reason per name: their hours in the plan and asked range, then "their hours don't fit the opening" (locale key).
- `StaffSurvey` Surplus = NotNeeded or NoHours, same per-rung rule as the page (the list uses the best week, as today).
- Person short cell for these people unchanged ("Too few hours open").
- Ladder, valuation, solver unchanged.
- New locale keys only appended at the END of en/pt/zh-cn via locales.py; never edit de.json by hand.
- Never build with -p:InstallToGame=true; never write into game folders; never use `git stash`. Files ≤ ~500 lines; short English comments. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- A fixed (left as is) worker with 0 hours: neither row.
- Someone both NotNeeded and Hours-left: only one row (Not needed wins).
- The list's Surplus count and the page rows agree for the best week.

---

### Task 1: "No hours" row and Surplus

**Files:**
- Modify: `RotaBrief.cs` (`NoHours`), `CompanyApp.RotaBrief.cs` (row), `StaffSurvey.cs` (`SurplusOf`), locales (en/pt/zh-cn via locales.py), `docs/features/economy-rota.md` (summary and Surplus bullets).
- Test: `--rota` (RotaBrief checks: Hours-left worker → NoHours true, NotNeeded false; fixed → both false; row text), `--staff-survey` (Surplus counts an Hours-left worker).

- [ ] Failing checks.
- [ ] Implement until they pass.
- [ ] Docs.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck, locales.py. Commit.
