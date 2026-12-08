# In-game checklist: mod selectors as the game's dropdown (2026-12-08)


Opening, list, search
1. Open Roles, "A new ad": every choice shows both arrows and a middle with the drop arrow. A middle click opens the list of all options, with the current one marked and scrolled to.
2. With a controller plugged in, long lists (e.g. businesses) open scrolled to the chosen option.
3. Type part of a name: the list filters word by word. A pick changes the page exactly as stepping would, once. Picking the option already chosen changes nothing.
4. After a pick (also from a filtered list), the arrows step from the picked option. At the first and last option the arrow is grey and does not wrap.
5. A selector with one option: both arrows grey, the list has one row or does not open, and Player.log shows no error.
6. Long names (Open Roles' pay line): the header cuts with "…", and the list shows the options wider and readable.

Drawing, layout
7. The list is not cut off by the card's scroll body, in the phone apps and in BizMan's Interiors and Loyalty tabs (both columns each). It draws over card and table, clicks on its rows land, and near the bottom of the screen it opens upward.
8. MarketPage `_controls` row (HorizontalLayoutGroup, up to 4 selectors): each is wide enough, and the row neither overflows nor jumps when one opens. While typing in one, watch whether its width jumps and pushes its neighbours.
9. DealerReportPage: the selector widths are right; do the same width-while-typing check as in 8.
10. Open the list in a card that scrolls, then scroll (wheel or drag): the list closes and never floats over the card's head or foot. Opening alone does not close it.

Closing, keys, focus
11. Escape with the list open closes the list; a second Escape closes the app.
12. Mod hotkeys (and the game's) are blocked while typing in the search field, and work again after a pick or after leaving the field.
13. Close the list with a click elsewhere, then with a click on the middle. Open a list, then click something that writes a new page: the list goes and nothing floats.
14. Open a list, then close the phone or switch app, then reopen: no list left open (at most one frame), and nothing of the list is seen in the frame the app closes.
15. Filter, click elsewhere, then press an arrow: no list opens, the keys stay with the game, and the header shows the new choice.
16. Same as 15, then change the page or switch tabs: no list opens. Then close and reopen the app: no list, and no typed text in the header.
17. Type an exact option name, click elsewhere: the page's choice and the header agree (both on the typed option with `changed` once, or both on the old one).
18. Pages rewritten by a timer (Dealer report, Market): an open list, or a search left behind, closes cleanly on the rebuild, and no list pops open on the next tick.
19. A pick in Market or Dealer that rebuilds the controls: the new controls show the picked choice, no list pops open, and the keys are free.
20. Type in the address field in the game's MyEmployees and leave it, then open a fresh mod app: no list pops open, and the header shows the page's choice, not the typed words.

Callers, health
21. Bank app (`BankApp.Which`) and Career boards: the bank or board is picked by name from the list and stays picked after the city's banks are read again.
22. Planner note: set the repeat to Weekly, change the day, then open the repeat list: it names the new weekday.
23. Options > Tests > "Check the apps' left panes": PASS.
24. Player.log has no "Game UI: the game's selector ..., so choices have arrows only" line. If it has one, it says why ("leads out of itself (Type.field)", "has no list", "searches in another field than the one in its middle", ...).

## Concerns

- `Chosen()` waits two frames, not one as suggested: the game's panel sizing yields a frame, and the order of the two
  coroutines is not fixed. If the user scrolls the list within those two frames, it jumps back to the choice once.
- Width jumping while typing (8, 9) is still unverified offline. If seen, pin the `LayoutElement.preferredWidth` after `SetOptions`.
- NavCheck timing checks ("day warm", "slice") flake under load. They passed on rerun, and the selector code is not involved.
