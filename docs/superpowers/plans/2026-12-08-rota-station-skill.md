# Rota: a station's profession by the business type Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The rota names, prices and staffs each station by the profession the game itself uses for that business (e.g. a graphic designer's desk asks for a Graphic Designer, never a Lawyer).

**Architecture:** One helper "the station's skill in this business" mirroring the game (`BusinessEmployeeGenerator` lines ~62-85 of the decompiled game: first of the item's `suitableSkills` in `BusinessType.employeePrimarySkills`, else first in `BuildingTypeData.requiredBuildingSkills`, else none) used everywhere the rota takes `suitableSkills[0]` or matches a worker to a station.

**Tech Stack:** C# Unity mod; EconomyCheck `--rota`, `--staff-survey`; ContractCheck; StandardCheck.

**Spec:** none written; owner bug report 2026-12-08 ("GM Design ist 1 Lawyer short, nur dass dort so oder so kein Anwalt arbeiten sollte; Air3: 16 Lawyer short"). The game's rule above is the authority. Decompiled game source (read-only reference, never committed): `C:\Users\michl\AppData\Local\Temp\claude\s\773934796401\scratchpad\ba-src` (`Helpers/BusinessEmployeeGenerator.cs`, `BuildingRegistration.cs:630-650` assignable items, `Buildings.Office/OfficeBusinessSimulator.cs:43,109` which only counts primary-skill employees, `Helpers/BusinessHelper.cs:662`, `EmployeeStationController.cs:478`).

## Global Constraints
- The skill of a station = first of its `suitableSkills` contained in the business type's `employeePrimarySkills`; else first contained in the building type's `requiredBuildingSkills`; else the station has no skill the business staffs (treat as not staffable, as the game's assignable list does).
- Every rota use of `suitableSkills[0]` goes through it: `RotaGame.GroupSkill` (RotaGame.cs:~373), hire wage `RotaGame.Deep.cs:~48`, and any other hit (grep `suitableSkills` under Scripts/Economy/Company and Scripts/Ui/Company).
- Worker-to-station matching (`RotaGame.Read.cs:~281` "their first skill the station takes", and wherever `skillsRequired` is filled, `RotaGame.Demands.cs:~49`) only counts skills the business staffs, matching the game's office simulator; cleaning, customer service and security keep working as today.
- Cached per sheet read (no per-frame allocations, no per-call LINQ).
- Never build with `-p:InstallToGame=true`; never write into game folders; never use `git stash` (other worktrees run in parallel); never commit decompiled game code. Files ≤ ~500 lines; short English comments. Commits "Company: <short casual English sentence>", no body, no attribution.

## Review Focus
- Office businesses (graphic designer, travel agency, law firm, web dev): the right profession and its wage; a lawyer employed there is not counted as crew for a designer desk.
- Shops (customer service + cleaning): unchanged ladder (existing `--rota` fixtures pass unchanged unless they encoded the bug; any changed fixture explained).
- A station whose skills match neither list: not planned, no exception.
- Mod-made business types (e.g. the car dealership `reallife_businesstype_cardealership`): their primary skills read the same way.

---

### Task 1: Station skill by the business type

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaGame.cs`, `RotaGame.Deep.cs`, `RotaGame.Read.cs`, `RotaGame.Demands.cs` (and other hits of the grep), the sheet type if the per-station skill is cached there.
- Test: EconomyCheck `--rota` / `--staff-survey`: a game-free rule "pick the station's skill" with an office desk listing Lawyer first and a Graphic Designer business → Graphic Designer; fallback to building skills; none → not staffable; wage of a hire uses that skill (where the check harness can reach it).
- Docs: `docs/features/economy-rota.md` (one line on how a station's profession is chosen).

- [ ] Failing checks.
- [ ] Implement until they pass; existing `--rota`, `--staff-survey` pass (explain any fixture change).
- [ ] Docs.
- [ ] Gate: build 0/0, `--rota`, `--staff-survey`, ContractCheck, StandardCheck. Commit.
