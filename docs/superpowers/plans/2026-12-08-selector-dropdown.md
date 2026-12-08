# Mod selectors as the game's dropdown Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every `InfoBox.Selector` in the mod's apps opens the game's own list on a click on its middle (with typing to filter), the arrows keep stepping as today.

**Architecture:** One central change in `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/InfoBox.cs` (`PrepareSelector` ~:106-156 stops stripping the dropdown; `Selector` ~:402-445 feeds `UI.Elements.Dropdown.SetOptions(options, false, at)` and listens to `onOptionSelected`), split into a new partial `InfoBox.Selector.cs` (InfoBox.cs is 552 lines). Game-free rules (option building, the clamp, the no-wrap step) in a small game-free helper that EconomyCheck/ContractCheck can test. The game's Dropdown: decompiled `UI.Elements/Dropdown.cs` (read-only, scratchpad `ba-src`): `SetOptions` calls `SetUpEvents`, which `RemoveAllListeners` on `previousOptionButton`/`nextOptionButton` and adds the game's wrapping `SelectPreviousOption/SelectNextOption`; `SelectOption` calls `SetOptions` again; `ShowOptionsCoroutine`/`CheckIfShouldShowOptionsAbove` place `optionsPanelParentRect`; `currentDropdown` static; existing mod wrapper `Core/GameUi/FilterDrop.cs` shows how the mod drives a live game dropdown safely.

**Tech Stack:** C# Unity mod; ContractCheck (InfoBox source checks live there: ButtonChecks.cs, LookChecks.cs, LeftPaneChecks.cs), EconomyCheck, StandardCheck, locales.py.

**Spec:** `docs/superpowers/specs/2026-12-08-selector-dropdown-design.md`

## Global Constraints
- Callers unchanged: `Selector(int count, int index, Func<int,string> text, Action<int> changed[, Transform parent])` keeps its signature and return value; `changed` fires once per real change (arrow or list pick), never for picking the option already chosen, never during build.
- Arrows: no wrap, the arrow at either end greyed (`interactable = false`), as documented today; this must survive the Dropdown re-running `SetUpEvents` on every `SetOptions`/`SelectOption`.
- The list: all `count` options from `text(i)`, built once per selector, `localize: false`, the chosen one marked; typing filters (the game's search field kept); picking calls `changed`; it is not clipped by the info box's scroll view / masks; an open list closes when its page is rebuilt or the app closes (no orphan list, `Dropdown.currentDropdown` not left pointing at a destroyed one).
- Fallback: if the template lacks the parts the live dropdown needs, or the game's script throws, today's arrow-only selector, said once via `UiClone.Fallback`; every call into the game's class guarded (`UiClone.Safe`).
- Cost: strings once per selector build, no LINQ, nothing per frame.
- UiScene screens (`UiDraw.ChoiceList`) untouched.
- Files ≤ ~500 lines (split partials); short English comments; keep encoding/CRLF; new locale keys (if any) only appended at the END of en/pt/zh-cn via `RealLifeOverhaul.Build/Workshop/locales.py`, never edit de.json by hand.
- Never build with -p:InstallToGame=true; never write into game folders; never use `git stash`. Commits "UI: <short casual English sentence>", no body, no attribution.

## Review Focus
- A selector with 1 option: list opens with one row or not at all; arrows both grey; no exception.
- Pick from the list, then an arrow: steps from the picked one, no wrap at the ends (the Dropdown's own wrapping handlers must not come back after `SelectOption`).
- Long names (Open Roles' pay line "Up to $43,86 an hour, 100% of the goi…"): header truncates as today; the list shows them readable.
- Page rebuilt or app closed with the list open.
- Bank app (`BankApp.Which`) and Career boards still pick by name as documented (docs/features/economy-banks.md:79).

---

### Task 1: InfoBox.Selector as the game's working dropdown

**Files:** Modify `Core/GameUi/InfoBox.cs` (`PrepareSelector`, `Selector`), create `Core/GameUi/InfoBox.Selector.cs` (move the selector parts there), game-free helper (e.g. `Core/GameUi/SelectorRules.cs`: `Options(count, text, List<string> into)`, `Clamp`, `Step(at, by, count)` no-wrap); checks in ContractCheck (new `SelectorChecks.cs`, registered like the others) for the helper and source guards (the live path keeps the Dropdown component, its search field and OptionsPanel; arrows re-asserted after every `SetOptions`/pick; every game call inside `UiClone.Safe`; the fallback path still exists); docs: `RealLifeOverhaul.Build/docs/game-ui.md` (the selector section), `docs/features/economy-banks.md:79` wording if it names "previous and next selector" only, README if it lists the UI kit.

**Interfaces — Produces:** unchanged public `InfoBox.Selector` overloads; game-free `SelectorRules` (names the builder's choice).

- [ ] Survey `InfoBox.Selector` callers (`grep -rn "\.Selector(" Scripts`) for a `text` whose words depend on state beyond the index (would go stale in the prebuilt list); note them in the report and handle (e.g. rebuild) only if any exists.
- [ ] Failing checks: helper (options of count 0/1/50, clamp, no-wrap step at both ends); source guards as above, each with a breaking variant shown failing.
- [ ] Implement until green. Gate: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` 0 warnings/0 errors, ContractCheck, StandardCheck, `python RealLifeOverhaul.Build/Workshop/locales.py`. Commit.
- [ ] Docs. Commit.
- [ ] Report what can only be checked in the game (list position, mask, search typing, closing) as an in-game checklist for the owner.
