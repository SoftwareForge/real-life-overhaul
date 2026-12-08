# Rota summary: no warning when the plan is followed Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A business run on its advised plan shows no orange/red in the Rota summary: paying station hours nobody covers are no "Missing" on the plans with your people; a hire plan's hires read as what the plan takes, not a lack.

**Architecture:** Summary rows in `Scripts/Economy/Company/CompanyApp.RotaBrief.cs` `RotaSummary` (~:25-50) and `RotaMissingWords` (~:80-100); game-free rule in `RotaBrief.cs` `Missing` (~:62-90, `RotaShortage` Hires/HireHours/Open). Rung kinds `RotaRungKind.AsItIs/Best/Hire` (RotaLadder.cs:17). The ladder (RotaLadder*.cs) and the list status (StaffSurveyStatus.cs: red only for the week's own open hours with nobody, orange Hire only from an advised hire rung) are unchanged.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota` (RotaBrief checks), `--staff-survey`; ContractCheck; StandardCheck; locales.py.

**Spec:** Owner decision 2026-12-08 (no spec file): "Wenn alles nach Plan läuft, sollte kein Orange/Rot irgendwo sein. Missing 'another till would pay, nobody free' müsste ein weiterer Plan sein, dass ich die Leute anstelle, da es sich auszahlen würde. Würde es sich nicht auszahlen, wären sie nicht missing." Approved table:
- As it is: Missing as today (the hours the week leaves without staff), warning tone.
- Best with the people you have: Missing = "Nobody" green. If the ladder holds a hire rung worth more than this rung, a neutral note "Hiring pays more: see '<that rung's title>'" (plain tone, no warning colour).
- A hire rung: the row reads "To hire" (new label key) with "1 Cashier for 32 h" (existing `reallife_rota_brief_hire` words), plain tone; its paying hours nobody covers are not listed.

## Global Constraints
- Paying station hours nobody covers (`RotaShortage.Open`, `RotaRung.Uncovered`) are never shown as missing on Best or Hire rungs; `Uncovered` itself stays (the list's "Short" column uses it via `StaffSurvey.ShortOf`).
- As it is keeps today's text and tone.
- New locale keys only appended at the END of en/pt/zh-cn via `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand. Keys no longer used removed the locales.py way.
- Guide (`reallife_guide_economy_rota`) and `docs/features/economy-rota.md` summary bullets updated (en/pt/zh-cn for the guide).
- Never build with -p:InstallToGame=true; never write into game folders; never use `git stash`. Files ≤ ~500 lines; short English comments. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- Best rung advised, no hire rung, 100 uncovered paying hours (owner's Boozeshack II): Missing "Nobody" green, no note.
- Best rung with a hire rung worth more: green Nobody plus the neutral note naming that rung.
- Hire rung: "To hire" row with the hires merged by profession, plain tone; no "station hours nobody covers".
- As it is with open hours nobody staffs: unchanged warning.

---

### Task 1: Summary rows by rung kind

**Files:** `RotaBrief.cs` (rule: what a rung's first row says and its tone, game-free so checks reach it), `CompanyApp.RotaBrief.cs`, locales, guide, docs. Test: `--rota` RotaBrief checks for the four review-focus cases; the source check that pins the summary row order (RotaBriefSourceChecks) follows the new label.
- [ ] Failing checks.
- [ ] Implement until they pass.
- [ ] Docs and guide.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck, locales.py. Commit.
