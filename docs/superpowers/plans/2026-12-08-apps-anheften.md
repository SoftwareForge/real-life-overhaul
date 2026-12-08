# Apps anheften Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Any app (game, RLO, other mods) can be pinned in an ordered list that leads the HUD phone and the full menu's top bar; game apps can be moved into folders; "Back" from a folder returns to home page 1.

**Architecture:** Extend `PhoneLayout` (PlayerPrefs `reallife.phone.layout`) to version 2 with an ordered pin list; `PhoneLayoutRules.View` puts pins first on both grids; `PhoneMove`'s right-click list (HUD phone) gets Pin / Move left / Move right / Unpin and is offered on game buttons too; `PhoneGridPager.Turn` closes a folder to page 1.

**Tech Stack:** C# Unity mod (no Harmony, ADR-0001), ContractCheck (`PhoneLayoutChecks.cs`, `PagerChecks.cs`), StandardCheck.

**Spec:** `docs/superpowers/specs/2026-12-08-apps-anheften-design.md`. Research: `.superpowers/research/2026-12-08-app-order.md` (read §2–§4).

## Global Constraints
- Pins: ordered list of button names (game `AppName` names, RLO app ids, other mods' button names); unknown names kept in storage and skipped in view; no maximum; overflow flows to the next page.
- Order on both grids: pins (in list order), then unpinned game apps at home, then folder tiles, then loose mod apps, then other mods (as today after pins).
- Version 1 lines are read; `dock` entries become pins in their old order; unknown parts kept on write.
- Game apps: movable to home or any of the 5 folders; folder badges count game items too.
- Right-click list on the HUD phone for every app button (game and mod). No right-click on the top bar.
- "Back" from a folder (tile and Esc) goes to home page 1 on HUD and top bar.
- Reset button "Put every app back in its folder" clears pins and game-app places too.
- Kit (`UiAppDeck`, `reallife.apps.deck`) unchanged, separate storage.
- With a foreign pager (AlunaPhonePages, BizSuite: `PagerAsideRules`) nothing changes.
- New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Files ≤ ~500 lines (partials by topic); short English comments; no per-frame allocations.
- Never build with `-p:InstallToGame=true`; never write into game folders. Commits "Core: <short casual English sentence>", no body, no attribution.

## Review Focus
- A pinned app that is also in a folder by default: shown once (as a pin), not twice; its folder badge not counted twice.
- Pinning the 8th/13th item: page 1 still ends with "More" and nothing vanishes.
- A pinned app whose button does not exist (mod removed): skipped, kept in storage, no gap tile.
- Moving a game app into a folder and opening the full menu with that app selected: the bar jumps into that folder (`ShowSelected`) without errors.
- Old v1 line with two dock entries: same two apps lead after upgrade.

---

### Task 1: Layout v2 and view rules (game-free)

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/PhoneLayout.cs` (v2 parse/write, pins, game-app places), `PhoneLayoutRules.cs` (`View` pins first on HUD and strip, game apps movable, `CanMove`, badges `FolderBadges` count game items), `PagerRules.cs` if `Arrange` needs pins
- Test: `RealLifeOverhaul.Build/ContractCheck/PhoneLayoutChecks.cs`, `PagerChecks.cs`

**Interfaces:**
- Produces: `PhoneLayout.Pins` (ordered names), `PhoneLayout.Pin(name)`, `Unpin(name)`, `MovePin(name, int delta)`, `IsPinned(name)`; place API accepts game app names; v2 line format documented in the file header.

- [ ] Failing checks: v1→v2 upgrade (dock → pins, order kept); round trip with unknown parts; pin order on HUD and strip; pinned app not duplicated in its folder; unknown pin skipped; game app in folder appears in that folder and not at home; badges count game items; reset clears all; MovePin at the ends is a no-op.
- [ ] Implement until they pass; existing phone/pager checks still pass.
- [ ] Gate: build 0/0, ContractCheck, StandardCheck. Commit.

### Task 2: Right-click entries, Back to page 1, docs

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/PhoneMove.cs` (entries Pin / Move left / Move right / Unpin; offered for game buttons), `PhoneGridPager.View.cs` (:105/:165 – right-click hook on game buttons, HUD only), `PhoneFolderKeys.cs` (`PhoneAppPress` on game buttons), `PhoneGridPager.Turn.cs` (:57-61 Back → page 1), `Core/RealLifeOverhaulMod.cs:251` reset wording if needed
- Locales: appended keys for the new entries
- Docs: `docs/features/phone.md` ("Moving an app" section), `RealLifeOverhaul.Build/docs/game-ui.md` pager section, README if it lists phone features
- Test: `PagerChecks.cs` (Back → page 1 rule, if a rule function exists or is extracted)

- [ ] Failing check for Back → page 1 (pure rule in `PagerRules` if needed).
- [ ] Implement entries and hooks; a right-click on a game app never opens/launches the app; a left click still does.
- [ ] Docs and locales (`locales.py`).
- [ ] Gate: build 0/0, ContractCheck, StandardCheck, locales.py. Commit.
