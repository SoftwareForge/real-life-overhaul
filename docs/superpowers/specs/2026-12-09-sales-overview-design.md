# Weekly sales overview and order need (design)

## Why
Owner (2026-12-08/09): to plan imports and the raw materials of their factories, the owner needs the units sold in a week across all their businesses. Today they guess the weekly amount or dig it out of the game's menus; the Purchasing agents screen shows "sold last week" only for goods an importer offers (4 of 6 electronics items missing). They plan the factories themselves in an online tool (investment, machines, cost); that stays. What the mod must give them: **what sold, and how much to reorder (imports and raw materials), with a safety buffer, visible where they order.**

## Goals
- A new tab **"Sales"** in the Company app (`Economy/Company/CompanyApp.cs`, `TabKeys`), a sortable/filterable table like the staff overview (`TableSpec`/`DataTable`, `CompanyTables.For`).
- **Sold**: per product, units sold over the **last 7 full days** (days `Day-7 … Day-1`, today's partial day left out so the figure does not move during the day) summed over all the player's businesses, from `BuildingRegistration.orderHistory[].itemSales[].amountSold`; also revenue and in how many businesses it sold.
- **Need/wk** = sold × (1 + buffer), rounded up to whole units. Two parts:
  - **Bought** goods (import or wholesale): products no machine of the player makes.
  - **Raw materials**: products made by the player's factories (the output of a recipe set on one of their machines, `FactoryWorkstationInstance.SelectedRecipe`) are resolved through those recipes down to what the player does not make themselves; resolved through every level (an intermediate the player also makes is resolved further; one they do not make is a bought need). Per unit of output: `ingredient.amount / output amount` of the set recipe (base output; skill scaling ignored, the buffer covers it).
- **On hand**: one column with the player's total stock of the item (all their buildings: shelves, storage, pallets, boxes, factory pallet shelves, plus vehicles parked at them), in one pass, not per item per building. The owner subtracts it themselves; no "order = need − stock" column.
- **Buffer** (owner: "better too much than too little", set by them per week): a buffer for everything, default **20 %**, plus an optional override **per business type** (e.g. Electronics store 40 % when the owner knows one more electronics store opens this week). Range 0 to 200 % in 5 % steps. Saved per save game (`GameInstance.modData`, one new key, pattern `SupplierStore`), until reset.
- **Where they order**: the computed **Need/wk** is shown in the game's Purchasing agents plan rows (`BuyTable` in `Ui/BizMan/Ops/BizManScreen.Managers.cs`, figures from `BizManScreen.Market.cs` `ImportFigures`) and on the wholesale Deliveries rows (`WholesaleNote`, 5 columns, room for one more). Raw materials are imported, so they show up in the Purchasing agents rows. The Purchasing agents table already has 9 columns (Product, Target, Price, Stock, Limit, Index, Previous, Sold, Warehouse) = `TableSpec.MaxColumns`. **Owner (2026-12-09): the "Sold" column becomes "Sold / Need"**, the cell reads e.g. `412 → 495` (sold → need/wk); all other columns stay.

## Decisions (owner)
- Way 1: Company app tab plus a column in the ordering screens (not just the columns; not an own planning app).
- No factory simulation, no investment/cost calculation (the online tool does that).
- Buffer adjustable by the owner; on hand shown, not subtracted.

## My calls (owner to check)
- **Buffer per business type, applied to that type's sales**: the game has no product category (`Item` has no category field; tags are for furniture). A business type (the owner's own example: "a business of type electronics will be added") is the grouping the player sees. Need = Σ over businesses of their sold × (1 + buffer of their type, else the global one). So raising "Electronics store" scales only what electronics stores sell, not the batteries a supermarket sells.
- **Deliveries rows** (a contract supplies one business): show that business's own need (its sales × its buffer), not the total. **Purchasing agents rows** (an importer supplies the warehouse): the total across all businesses; with two importers for one good, both rows show the same total (labelled as the total).
- "Last 7 full days" is the same window as the game's `ProductsSoldLastWeek` (`dayNumber >= Day-7`; today's entry is only written at rollover as `Day-1`), so the overview, the existing "Sold" column and Need/wk agree; reuse the game's sums where they fit.
- **Factory exports count**: a factory's `orderHistory.itemSales` (goods exported to importers) is part of "sold" with business type "Factory"; its goods are made, so they turn into raw-material need. Businesses with no `itemSales` (warehouses, offices, HQ) add nothing by themselves. Only written history counts (no live, unwritten day).
- **"Makes it"** = a machine in a building the player rents now has a recipe set (`SelectedRecipe != null`), staffed or not (an unstaffed machine is still the plan). Several machines with different recipes for one output: the recipe set on the most machines, ties by recipe id.
- **Buffer once, on the sold amounts** (per business, by its type), then the recipe resolution passes the buffered amounts down unchanged; **rounded up once**, on each row's final figure.
- **Deliveries rows** (a contract supplies one business): that business's own need (its sales × its buffer) for bought goods; "-" for goods the player makes. **Purchasing agents rows** (an importer supplies the warehouse): the total across all businesses, raw materials included; with two importers for one good, both rows show the same total.
- **Buffer overrides** are offered for the business types the player has now (plus Factory); a saved override is kept when the last business of its type closes (hidden, back when one opens). 0 to 200 % for the global buffer and overrides alike.
- **On hand** = every stock of the item in the player's rented buildings (factory input pallets count for raw materials) plus vehicles parked at them; vehicles on the road are not counted.
- The Company app gets an **8th tab**; if the labels do not fit the tab bar, shorter labels (checked in game, on the not-checked list until then).
- Service products (no stock) show as sold but have no need and no on-hand.
- A product both made and imported: if a machine of the player makes it, all of it counts as made (raw-material side).

## Non-goals / anti-goals
- No "wanted but out of stock" figure (the game does not keep it; a later idea).
- No production-rate check (made per week vs need), no factory staffing advice, no order automation.
- Nothing red/orange: the page is information, not a warning (owner rule: only what they can change may be red).
- No per-frame cost: the table is built when the tab opens or the day changes; the stock pass and recipe resolution once per build; no LINQ in loops.

## Approaches
1. Company tab "Sales" + Need/wk column in Purchasing agents and Deliveries (**chosen**, owner).
2. Only the columns in the ordering screens (rejected: factory goods and raw materials no importer carries would again have no place).
3. Own app with week browsing and scenarios (rejected: rebuilds the owner's online tool).

## Left to the builder
- Table layout (≤ `TableSpec.MaxColumns` = 9), e.g. Product · Business type(s) · Source (Bought / Made) · Sold · Revenue · Businesses · Need/wk · On hand; raw materials as their own section or filter (Source = Raw material).
- The buffer controls on the page (a stepper or slider of the kit the tab uses) and where the per-type overrides sit.
- Recipe cycles (guard against loops), a set recipe whose output amount is 0, items no longer in the game.
- Locale keys (en/pt/zh-cn appended at the end), the guide entry, `docs/features/` page, What's new line (`reallife_changes_next`), README.
- Game-free core (sums, buffer, recipe resolution) in its own files with checks in EconomyCheck (new mode), game reads in a thin adapter.
