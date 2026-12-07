# History Back/Forward in the game UI — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A browser-like Back/Forward over the game's full menu (apps, BizMan business/tab, My Employees tab with person
and scroll, Contacts chat), on the mouse side buttons and rebindable keys.

**Architecture:** A pure, Unity-free history model (`NavHistory`) decides steps, cursor and landings and is tested in
EconomyCheck. A game-facing reader/restorer (`NavGame`) measures the full menu's state each frame and restores a step
through the game's public open methods. A per-frame tick (`NavDirector`) reads the keys, gates, the unsaved-BizMan
question and the landing timeout.

**Tech Stack:** C# (Unity mod, .NET build `RealLifeOverhaul.Build`), reflection via `Core/GameContract*.cs`; checks are
console programs (`EconomyCheck`, `StandardCheck`, `ContractCheck`) with `Check(bool, string)`.

**Spec:** `docs/superpowers/specs/2026-12-07-zurueck-verlauf-design.md` (German). Research with all game member names:
`.superpowers/sdd/2026-12-07-ui-cards-compact/back-recon.md` (copy it into the worktree's same path if missing — it is
git-ignored scratch; read it from `D:\real-life-overhaul\.superpowers\...` otherwise).

## Global Constraints
- Work in worktree `D:\rlo-back`, branch `feature/history-back` (from 4c91a96bb).
- No Harmony patches. Private game members only through `GameContract` entries marked `Optional`; ContractCheck green.
- Restore only through open methods (`FullMenu.ShowApp`, `BizMan.Open`, `MyEmployees.initialTab`/`DelayShowEmployee`,
  `ContactsApp.OpenAppWithContact`, `PhoneApp.OpenById`); never through the game apps' action buttons.
- Never `ShowApp` the app that is already active (it resets the page).
- Back/Forward act only while `FullMenu.IsOpen`, and not while: `HelpSystem.IsVisible`, a `HudConfirm`/`GameConfirm` is
  open, `DialogController.current != null`, typing (`TypingNow.Now`), `Keys.Suspended`, the city map or Options is open.
- Unsaved BizMan settings: ask first exactly as `PhoneApps.HeldByBizMan` (`Core/GameUi/PhoneApps.cs:902`) does — nameless →
  the game's notice, nothing else; otherwise `GameConfirm.TryShow(null, "change_character_clothes_unsaved_changes_warning", …)`,
  restore only on yes. Reuse (factor out) that code rather than copy it.
- History: max 50 steps; ids/addresses only (no game object refs); cleared on save load and city unload; kept across
  closing/reopening the menu.
- A step's keys: App, BizMan address (null = list), BizMan tab, My Employees tab. Payload (updated every frame, never a new
  step): person id, scroll position, contact name.
- Landing rules: cursor moves only on landing; a landing that differs from the target replaces the target's slot; an
  unreachable target is dropped and the next valid entry is tried; no landing within 2 s (no question open) → the measured
  state counts as landed; while a question is open no step is recorded and forward entries stay.
- Back with nothing behind → `fullMenu.CloseFullMenu()`.
- Keys: `KeyAction.HistoryBack` default `KeyCode.Mouse3`, `KeyAction.HistoryForward` default `KeyCode.Mouse4`, appended at the
  END of `KeyAction` and `Keys.All`. Mod option "history back/forward" on by default.
- Any game-member fault switches the feature off for the session with one log line (`Guard`/`UiClone.Fallback` style).
- RLO-STY-014: no line over 200 columns. Comments English, short. Files ≤ ~400–500 lines. Folder `Core/GameUi/History/`.
- Locale keys: only at the END of en.json, pt.json, zh-cn.json, by script; never de.json or other languages by hand (RLO-TXT-002/003).
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never commit game DLLs.

## Review Focus
1. Back from BizMan Schedule (reached via "Manage Schedule") lands on My Employees with the same person selected — the
   person must come from the payload recorded the frame before the game cleared it.
2. Back while BizMan settings are unsaved: the question appears; "No" leaves page and history untouched.
3. Back to the Candidates tab after the person was hired: list shows, no selection, no exception, no stale box.
4. Back/Forward ping-pong: a restore's own page changes must not be recorded as new steps (no forward loss).
5. Mouse side buttons while the game's help is open: only the help pages move.

---

### Task 1: The history model (pure) and its checks

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/History/NavStep.cs`
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/History/NavHistory.cs`
- Create: `RealLifeOverhaul.Build/EconomyCheck/NavHistoryChecks.cs`
- Modify: `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj` (link the two files like `PhoneLayoutRules.cs` at :1240)
- Modify: `RealLifeOverhaul.Build/EconomyCheck/Program.cs` (call the new checks where the others are called)

**Interfaces (Produces):** no `UnityEngine` usings in either file.
```csharp
namespace RealLifeOverhaul.GameUi.History
public struct NavStep {
    public string App, Address, Tab, StaffTab;     // keys
    public string Person, Contact; public float Scroll;   // payload
    public bool SameKeys(NavStep o);               // ordinal compare of the four keys
}
public sealed class NavHistory {
    public const int Max = 50;
    public int Count { get; } public int Cursor { get; } public bool Pending { get; } public NavStep Target { get; }
    public NavStep Current { get; } public NavStep At(int i);
    public void Clear();
    public void Observe(NavStep now);              // ignored while Pending; empty → first step; keys differ → new step after Cursor (forward truncated, oldest dropped past Max); same keys → payload updated
    public bool BeginBack(out NavStep target);     // false when Cursor == 0 (caller closes the menu); else Pending, Target = At(Cursor-1)
    public bool BeginForward(out NavStep target);  // false at the end
    public void Landed(NavStep landed);            // Target's slot := landed, Cursor := that slot, Pending ends
    public void Cancel();                          // Pending ends, nothing moves
    public void Drop();                            // Target's entry removed (Cursor adjusted), Pending ends
}
```

- [ ] **Step 1: Write the failing checks** in `NavHistoryChecks.cs` (method `NavHistoryChecks()` called from Program):
  - observe A, B, C → Count 3, Cursor 2; observe C with other Person → Count 3, `Current.Person` updated.
  - BeginBack → true, Target keys == B, Pending; Observe(D) while pending → Count still 3; Landed(B) → Cursor 1, not Pending.
  - then Observe(E) → Count 3 (C dropped), Cursor 2, At(2) == E (forward truncated).
  - BeginBack at Cursor 0 → false. BeginForward at end → false.
  - Landed with different keys (B' = list instead of business) → At(1) == B', Count unchanged.
  - Cancel → Cursor unchanged, Count unchanged, not Pending.
  - Drop on A,B,C at Cursor 2 targeting B → Count 2, Cursor 1 (C), next BeginBack targets A.
  - 60 observed distinct steps → Count 50, At(0) is step 11.
  - Clear → Count 0, not Pending.
- [ ] **Step 2: Run** `dotnet run --project RealLifeOverhaul.Build/EconomyCheck -c Release` (or the repo's usual way) → the new checks fail to compile/fail.
- [ ] **Step 3: Implement** `NavStep` and `NavHistory` per the interface.
- [ ] **Step 4: Run** EconomyCheck → all `nav history:` checks pass; StandardCheck green.
- [ ] **Step 5: Commit** "Core: the history of the full menu's pages, as a rule (Back and Forward)".

### Task 2: Reading and restoring the game's pages

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/History/NavGame.cs` (read + restore; split into `NavGame.Read.cs`/`NavGame.Restore.cs` if > ~400 lines)
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/PhoneApps.cs` (factor the unsaved-BizMan question out of `HeldByBizMan` into an `internal static` helper both use)
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameContract*.cs` only for private members not already there (e.g. `HelpSystem.IsVisible` is public; `BizTab`, `BizManTabs` exist)
- Create: `RealLifeOverhaul.Build/EconomyCheck/NavGameChecks.cs` (source checks, pattern of `LogisticsPageChecks.cs` with negative variants)

**Interfaces:**
- Consumes: `NavStep` (Task 1).
- Produces:
```csharp
internal static class NavGame {
    internal static bool Ready { get; }                      // false after a fault (logged once)
    internal static bool Measure(out NavStep now);           // false when the menu is closed or nothing readable; App = active child name of appsContainer
    internal static bool Blocked();                          // the gates of Global Constraints except FullMenu.IsOpen / keys
    internal static bool AskUnsaved(Action go);              // true when the question/notice took over (go runs on yes)
    internal static RestoreResult Restore(NavStep target);   // Started | Unreachable (business not the player's, app gone) | Failed
    internal static void Close();                            // fullMenu.CloseFullMenu()
    internal static bool Reached(NavStep target, NavStep now); // keys equal, or the game's fallback for a missing tab / gone person
}
internal enum RestoreResult { Started, Unreachable, Failed }
```
Restore recipes (from back-recon.md §8): game app → `ShowApp(AppName)` only if not active; mod app → `PhoneApp.OpenById`;
BizMan list → `Open(null,null)`; business+tab → `Open(address, tab)` after any app switch has happened (one frame later),
then if the tab is not in `_tabs`, let the game's default stand; My Employees → `initialTab` for Candidates, `ShowApp`,
`DelayShowEmployee(person)` only if the person is still an employee/candidate, scroll via
`table.scroller.SetScrollPositionImmediately` once the list is loaded (≤ a few frames; builder's choice); Contacts →
`ShowApp(Contacts)` + `OpenAppWithContact(contact)` if the contact still exists. Business reachability as
`CompanyGame.OpenBizMan` checks it.

- [ ] **Step 1: Write the source checks** in `NavGameChecks.cs`: `ShowApp` is guarded by an active-app test; no call of
  `OnPositiveActionButtonClick`/`OnAdditionalActionButtonClick`/`NegotiateWithCandidate`/`HireCandidate` in `History/`;
  `AskUnsaved` uses the shared helper; each with a negative variant that must be found.
- [ ] **Step 2:** run EconomyCheck → they fail.
- [ ] **Step 3: Implement** `NavGame` and the shared unsaved helper (PhoneApps behaviour unchanged).
- [ ] **Step 4:** mod build 0 warnings/0 errors; EconomyCheck nav checks pass; ContractCheck and StandardCheck green.
- [ ] **Step 5: Commit** "Core: reading and restoring the full menu's pages for Back and Forward".

### Task 3: The tick, the keys, the option, the docs

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/History/NavDirector.cs` (MonoBehaviour, added via `Guard.Add<T>(_root)` in `Core/RealLifeOverhaulMod.cs` like `WalkDirector`)
- Modify: `Core/Keys.cs` (append `HistoryBack`, `HistoryForward` + bindings `"history_back"`/`"history_forward"`, labels `reallife_keys_history_back`/`_forward`)
- Modify: `RealLifeOverhaul.Build/ContractCheck/KeyClashChecks.cs` (Mouse3/Mouse4 are the game's only for its help history: allowed for these two actions, still refused for others)
- Modify: the mod options (feature toggle, on by default) where other GameUi features have theirs (`Meta/OptionsTree` / `Meta/Features`)
- Modify: `en.json`, `pt.json`, `zh-cn.json` (append keys at the end, by script), `RealLifeOverhaul.Build/docs/game-ui.md` (new section), `README.md`, What's new if the repo keeps one for features
- Create: `RealLifeOverhaul.Build/EconomyCheck/NavDirectorChecks.cs` (source checks)

**Interfaces:** Consumes `NavHistory` (Task 1) and `NavGame` (Task 2).

Per frame, while the option is on and `NavGame.Ready`:
1. menu closed → nothing (history kept). Save load / city unload → `Clear()`.
2. `Measure(out now)`; if `Pending`: `Reached(Target, now)` → `Landed(now)`; else after 2 s with no question open → `Landed(now)`.
   Else `Observe(now)`.
3. Key down (`Keys.Down(HistoryBack/Forward)`), not `Blocked()`, not `Pending`: `AskUnsaved(go)` first if needed; `go` =
   `BeginBack/Forward(out t)` → false on Back → `NavGame.Close()`; true → `Restore(t)`: Unreachable → `Drop()` and try the
   next one once more in the same direction; Failed → `Cancel()`. Declining the question → nothing begins.

- [ ] **Step 1: Write the source checks:** the director observes only when not pending; Back with nothing behind closes the
  menu; `HelpSystem.IsVisible` gates the keys; the 2 s fallback exists; KeyClashChecks allows Mouse3/4 only for the two
  history actions (negative: a third action on Mouse3 is refused).
- [ ] **Step 2:** run → fail.
- [ ] **Step 3: Implement.**
- [ ] **Step 4:** mod build 0/0; EconomyCheck (nav parts + whatever the full run gives — list unrelated FAILs, verify them on
  the base commit), ContractCheck, StandardCheck, locales.py green.
- [ ] **Step 5: Commit** "Core: Back and Forward over the full menu, on the mouse's side buttons".
