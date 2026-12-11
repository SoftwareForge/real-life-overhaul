# Economy: the sales overview

## In a sentence

The **Sales** tab of the Company app: every good the player's businesses sold in the last 7 full days, what the same week needs again with a safety buffer on top, what is on hand, and the same need shown where the player orders (the purchasing plan's **Sold / Need** cell and a shop's line under Deliveries).

## Where the code is

- Game-free core: [`Scripts/Economy/Sales`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Sales/) (`SalesSheet`, `SalesBuffers`, `SalesRecipe`, `SalesStore`, `SalesText`); what is read from the game: `SalesGame.cs` in the same folder.
- The director's sheet: `Scripts/Economy/Company/CompanyDirector.Sales.cs`; the tab: `CompanyApp.Sales.cs` and `CompanyTables.cs` in the same folder.
- Where the player orders: `Scripts/Ui/BizMan/BizManScreen.Market.cs` (the cell's figure and the note) and `Ops/BizManScreen.Managers.cs` (the column's title and width).
- Read first: `SalesSheet.cs`.

## How it talks to other features

- It belongs to [running a business](economy-company.md) (the same switch, the same Guide page) and reads the game's own order history, machines and stock. It writes nothing to the game.
- It keeps one line in the save, `reallife:sales`: the buffers (see below). Nothing else is remembered; the sheet is worked out again from the game.

## What the tab shows

A table of goods, ordered by need with the most first, with a filter for **Bought** or **Made** goods. The columns are product, type, source, sold, revenue, businesses, need a week and on hand. Services show their sales and dashes for need and stock. Pick a row to see the good's page: its week, its need and stock, what it is made from and what uses it. With no row picked the page has the buffer sliders. No tone (red, orange, yellow, green) is used anywhere on the page: the rows are plain.

## The window

The last 7 full days: the entries of a building's `orderHistory` with `Day - 7 <= dayNumber <= Day - 1`, as the game's own `ProductsSoldLastWeek` counts. Only buildings the player rents count, and not their factories: a factory has no customers, the game writes only its exports into its `orderHistory` (`ProcessDailyFactoryOrders`), and exports are not sales (owner 2026-12-11; they stand in for production the planning does not take yet). So a made good's inputs are counted from what the shops sold of it, and the factory gets no buffer slider. The sheet is built on the first use and again on every new day, never per frame.

## The buffer

Need is what sold plus a buffer. The buffer is set per business type, with a default for everything:

- The default is 20 %. Each business type may have its own; one that has none uses the default.
- Both run from 0 to 200 % in steps of 5 %.
- A business's sales are multiplied by 1 plus its type's buffer **once**, per business, and the figures are rounded up **once, at the end** of a row (`ceil(x - 1e-6)`), so a row never loses a unit to rounding in between.
- Overrides are kept for types the player no longer has, and are back when a business of that type is opened again.
- The sliders are on the tab's page when no good is picked. Moving one writes the rows again at once from the new sheet, so the purchasing plan and Deliveries show the new need the next time they draw, with no game re-read.

The line `reallife:sales` holds the default and the overrides. A save without it starts at 20 % with no overrides; a line that cannot be read is kept as it is (`SaveLines`) and the defaults are used.

## Made and bought

A good is **made** when a machine with a recipe set (`SelectedRecipe != null`) that passes `IsWorkstationValid` stands in a building the player rents now, staffed or not. When several recipes make one good, the one set on most machines wins, ties by the recipe's id. A made good is counted down through its recipe to what has to be bought: per unit of output an ingredient needs `ingredient.amount / output amount`, the base amount of the recipe. A made item met again further down its own chain counts as bought at that point, so a cycle ends; a recipe with an output amount of 0 is ignored, and its good counts as bought. A made product counts as made entirely: what is sold of it is counted through its inputs, which are the goods to order, and the purchasing plan shows its sales alone.

## On hand

All the stock of a good in the player's rented buildings (shelves, tills, storage, pallets, boxes, factory pallet shelves) plus the vehicles parked at them, in one pass over the buildings and one over the vehicles. Cargo that holds other cargo (and what is packed in it) is not counted, as the game does not count it. A vehicle on the road is not counted, and the one the player drives is left out as the game leaves it out.

## Where the player orders

- **Purchasing plan, goods table.** The column that was **Sold** is now **Sold / Need** (`reallife_ui_bizops_col_soldneed`, 120 wide). The cell reads `412 → 495`: last week's sales as the game counts them, then the sheet's total need of the good (`NeedOf`). A made good, a service or a game with no sheet shows the sold figure alone. The table still has nine columns.
- **Deliveries.** A shop's goods row gets one part more in its second line: **Need/wk: 60**, that shop's own buffered need (`NeedIn` with the business's key, `SalesGame.KeyOf`), and a dash when the player's factories make the good, or when that place sold none of it in the last 7 full days. The game's own four parts (limit, index, previous, sold) are unchanged.

- **The game's own Purchasing agents page** (BizMan › HQ, the game's interface, not the kit; owner 2026-12-09). The panel that opens under the chosen good gets a fifth chip **Need/wk: 2.188** beside the game's **Sold**: the sheet's total need of the good (`NeedOf`), a dash for a made good or one the sheet does not know, no chip while the company does not run. `Economy/Sales/SalesNeedChip` stands in as the goods table's scroller delegate (as `WageShown` does for the employee tables), hands every call on, and writes the chip into the cell the game's `GetCellView` returned (opening a row always reloads the table). The chip is a copy of the Sold chip without the game's scripts, made once per cell. If the chips stand in no layout, the need goes after the Sold figure instead (`1.823 → 2.188`, one log line). Its own guard (`SalesNeedChip`); switched off, the game's table is the delegate again. Checks: ContractCheck `SalesNeedChipChecks.cs`.

The words are in `SalesText` (game-free): `SoldNeed` and `NeedNote`.

## Limits the owner accepted

- Demand that went unmet because a good was out of stock is not counted: a good that sold out is counted at what it sold, not at what customers wanted.
- Skill scales a batch's output in the game (`GetScaledOutputAmount`); the sheet uses the base output.
- A vehicle on the road is not counted as stock.

## Checks

`EconomyCheck -- --sales` (`SalesChecks.cs`, `SalesSourceChecks.cs`, `SalesTabChecks.cs`, `SalesOrderChecks.cs`) holds the sums, the buffers' arithmetic and rounding, the recipe chains and their edges, the save's line, the tab's table and page as source, and the cell's words and the two places that use them, each source rule shown to fail for a variant that breaks it.

## Not checked in the game (the game could not be run)

- That the eight tab labels of the Company app fit the tab bar.
- That the slider page lays out well: the default's slider and one for each business type, with the note under them.
- That the cell `412 → 495` fits the 120 wide column at the largest figures, and that the arrow is in the game's font.
- That the type sliders' labels (the type's name in the game's words, and "As everything" as the first step) read well.
- That the Need/wk chip sits beside Sold on the game's Purchasing agents page with the same look, and that switching rows, scrolling and the target field work as before.
