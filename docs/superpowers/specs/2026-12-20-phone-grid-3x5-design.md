# HUD phone grid 5 rows by 3 columns (short design)

Approved by the owner on 20 Dec 2026 ("5x3 passt, die Icons dürfen kleiner werden"; "ja, passt so, umsetzen").

## Intent

The HUD phone shows 8 app tiles a page (2 columns, 4 rows). The owner wants the space used better: 15 tiles a page
(3 columns, 5 rows), 14 apps plus the More apps button on the last tile. Smaller icons are fine.

## Goals, non-goals

- Goal: the HUD phone's grid (`Phone/AppButtons`) pages 15 tiles, 3 wide and 5 high, within the footprint it has now.
- Non-goal: the full menu's row of app buttons (unchanged); a switch back to 2x4 (none, the owner agreed).
- Anti-goal: icons or names spilling out of their tiles; a phone that leaves the screen.

## Approaches

1. **Scale the whole grid (picked).** The grid keeps the game's 250 x 225 cells inside; it gets the scale that fits three
   columns in its width (about 0.64 to 0.69 by the game's spacing) and a box larger by the same factor, so on screen it
   covers the same 558 x 868. Icon, name, badge and the click area shrink together, other mods' buttons too.
2. Smaller cells only: the game's button has a fixed 160 x 160 icon and a 28 point name, so icons would spill out.
3. Scale each button: the grid's layout ignores scale, so the tiles and the layout would disagree.

## Decided

- `PagerRules.PhoneTiles` becomes 15 (3 x 5); pages, the More apps tile, folders and the empty tiles of a short page
  follow it.
- While another mod pages the grid (the pager stands aside) and when the pager goes, the grid is put back as the game
  built it (scale, size, column rule).
- One line in Player.log says the columns, rows and the factor when the grid is fitted.
- Ruling while building (20 Dec 2026): Hotelier and Restaurateur grows the phone to fit every button showing in two
  columns, so a page of 14 would add three rows. Once a part of the phone above the grid stands half a row (100) or
  more taller than built, the pager goes back to the game's two by four for the session, never back and forth.

## Left to the builder

The exact factor (from the grid's own width, spacing and padding), where the code lives, the checks' wording.
To be seen in the game: names still readable at about two thirds; nothing cut.
