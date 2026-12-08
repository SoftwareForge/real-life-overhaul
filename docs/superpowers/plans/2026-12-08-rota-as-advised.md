# Rota: no red when "As it is" is the advised plan Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** When no plan beats the week as it is ("As it is (advised)"), uncovered hours that no plan can cover are no warning: neither on the page summary nor in the list.

**Architecture:** Page: `Scripts/Economy/Company/RotaBrief.cs` (`FirstRow`, `FirstMissing/FirstHire/FirstNobody` ~:25/67, the game-free rule) and `CompanyApp.RotaBrief.cs` `RotaSummary` (the first row's tone, ~:30-60). Which rung is advised: the ladder's own advised index (the page titles it "As it is (advised)"; find the field the plans table uses). List: `StaffSurveyStatus.Text` (~:71-110, red "Uncovered hours: N" from `gapHours`, `CompanyApp.RotaSurvey.cs:64` `place.GapHours`) and the survey summary (`StaffSurvey.Summarize`, which knows the ladder).

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey`; ContractCheck; StandardCheck; locales.py.

**Spec:** Owner decision 2026-12-08 (GM Foods II: "As it is (advised)", Best "No gain / Nothing better", Missing "2 station hours nobody covers" in red): "Die 2 Stunden sollten auch nicht rot sein, denn es gibt keine echte Möglichkeit es zu verbessern, sonst hätte es die Berechnung vorgeschlagen. Wenn ich es nicht wirklich ändern kann, sollte es auch nicht rot sein." Earlier rule (same day): "Wenn alles nach Plan läuft, sollte kein Orange/Rot irgendwo sein."

## Global Constraints
- Page, rung "As it is": when the ladder's advised rung IS "As it is", the Missing row keeps its words and figure but in plain tone (no warning colour), followed by a short note-like suffix "no plan does better" (new key); when another rung is advised, unchanged warning.
- List: the red "Uncovered hours: N" issue is shown only when the survey is ready and its ladder advises a rung other than "As it is"; when ready and "As it is" is advised, the hours are no issue (the row falls through to the other issues or green "Optimal"). Not ready: unchanged (red as today).
- Ladder, valuation, solver, the other rungs' rows (Best "Nobody", Hire "To hire") unchanged.
- New locale keys appended at the END of en/pt/zh-cn via `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand. Guide `reallife_guide_economy_rota` (en/pt/zh-cn) and `docs/features/economy-rota.md` updated (summary and list status bullets).
- Never build with -p:InstallToGame=true; never write into game folders; never use `git stash`. Files ≤ ~500 lines; keep encoding/CRLF; short English comments. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- GM Foods II case: As it is advised with 2 uncovered station hours → page plain row with the suffix; list not red (Optimal if nothing else).
- As it is NOT advised (a Best rung gains): page and list warn as today.
- Survey not ready: list unchanged.
- Sort key (`StaffSurveyStatus.Rank`) consistent with the shown tone.

---

### Task 1: As it is advised → no warning

**Files:** `RotaBrief.cs` (game-free: is As it is the advised rung; the first row's tone), `CompanyApp.RotaBrief.cs`, `StaffSurvey.cs`/`StaffSurveyStatus.cs` (ready survey knows whether As it is is advised), locales, guide, docs. Test: `--rota` (rule cases), `--staff-survey` (status: advised As it is with gap hours → no red; not advised → red; not ready → red; Rank follows).
- [ ] Failing checks.
- [ ] Implement until they pass.
- [ ] Docs and guide.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck, locales.py. Commit.
