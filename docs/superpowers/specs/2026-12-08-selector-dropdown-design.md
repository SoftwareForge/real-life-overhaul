# Mod selectors as the game's dropdown (short design)

## Why
Owner (2026-12-08, Open Roles "A new ad"): the mod's choice fields only step with arrows; picking one of up to 50 businesses means clicking through all of them. The game's own fields (e.g. RecruitmentSettings) are dropdowns: arrows, plus a click on the middle opens the whole list, typing filters it. Owner: replace them with the game standard, in every mod surface.

## Today
`InfoBox.Selector` (Core/GameUi/InfoBox.cs, ~290 calls in ~90 files) clones the game's `UI.Elements.Dropdown` from MyEmployees' white box ("AssignedAddress") and `PrepareSelector` strips it: destroys the search field, the OptionsPanel, the arrow, the middle box's button and hover; the mod hooks the two arrow buttons itself (no wrap, grey at either end). The UiScene screens (`UiDraw.ChoiceList`) already open a list and are out of scope.

## Goals
- Every `InfoBox.Selector` is the game's working dropdown: the arrows step as today (no wrap, greyed at the ends, the mod's documented contract), a click on the middle opens the list of all options with the chosen one marked, typing filters it, picking one calls `changed` exactly like an arrow step.
- Callers unchanged (same signatures and behaviour); options built once per selector from `text(i)`, i < count (localize off).
- Fallback: when the game's dropdown is not built as expected (or the script throws), today's arrow-only selector, said once through `UiClone.Fallback`.

## Non-goals / anti-goals
- No change to UiScene screens, to which choices a page offers, or to their order.
- The open list must not be cut off by the white box / scroll view mask, and must not stay open over another page after a page change or app close.
- No per-frame cost; building a page with 50-option selectors stays cheap (strings once, no LINQ).

## Approaches
1. Keep the game's Dropdown script alive in the cloned template and feed it options (chosen: owner approved, one central change).
2. Draw a mod-made list on press (rejected: not the game standard, more code).

## Left to the builder
How to keep the arrows non-wrapping against the Dropdown's own `SetUpEvents` (it rewires the prev/next buttons on every `SetOptions`/`SelectOption`), how the list escapes the mask (e.g. a nested Canvas with override sorting on the options panel), selectors whose `text(i)` changes later (survey the callers), closing an open list on page rebuild.
