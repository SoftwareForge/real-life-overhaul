# Need/wk on the game's Purchasing agents page (design, short)

**Owner (2026-12-09):** "On the purchasing page, show the computed values from Sales (how much I have to buy) somewhere, otherwise I have to remember everything. Back/forward is not good enough: it takes several steps to reach the HQ page and the selection is lost." Picked: a chip in the detail bar of the opened row, next to the game's "Sold: 1.823".

## Goal
On the game's own BizMan › HQ › Purchasing Agents page, the blue detail bar under the opened product row gets a fifth chip **"Need/wk: 2.188"**: the week's need of that good from the Company › Sales sheet (`SalesSheet.NeedOf`, total over all businesses, buffer included, raw materials via recipes). The same figure the kit's "Sold / Need" column shows.

Non-goals: no change to the game's figures, targets or orders; no auto-fill of the target; nothing in the collapsed rows (owner picked the chip only).

## Approaches
1. **Chip in the detail bar (picked by the owner).** Little intrusion; shows only on the opened row.
2. A second line under "Warehouse stock" in every row: everything at a glance, but tighter. Not chosen.
3. Both. Not chosen.

How (my calls):
- **Hook:** like `WageShown`'s tables. A component with a one-second real-time timer finds `fullMenu.bizMan.business.purchasingAgentsPlanList.purchasingAgentPlanUISettings.productsScrollerController` and stands in as its scroller's delegate, handing every call on to the game's table. Opening a row always goes through `ReloadData`, then `GetCellView`, then `SetData`, then `OpenBottomPart`. So after the game's `GetCellView`, the returned cell's open bottom panel gets the chip. The delegate is given back when the guard switches the feature off.
- **Chip:** a copy of the "Sold" chip (the child of the bottom panel's chip row that holds `soldLastWeekLabel`), made once per cell and placed after it. The game's scripts on the copy are stripped (its `TextLocalizationComponent` would write the game's text again), and the mod writes the text itself with the existing key `reallife_sales_note_need` ("Need/wk: {need}"), the number in the game's format (`ToFormattedNumber`).
- **Need unknown:**
  - The good is not on the sheet, or the good is made: "Need/wk: -".
  - No sheet (the company does not run): the chip is hidden.
- **Layout fallback:** if the chips' row has no layout group, a fifth chip would overlap. The chip is then not made, and the need is put after the game's sold figure in the Sold chip's own text ("1.823 → 2.188", as `SalesText.SoldNeed`). One log line per session.
- **Guard:** its own `FeatureGuard` ("SalesNeedChip"). Faults are counted; five in a row switch it off and the delegate is given back.

## Checks
- ContractCheck source checks, each also run on a broken copy that it must reject:
  - the delegate hands on every call;
  - the chip is written after the game's `GetCellView`;
  - the chip is made at most once per cell, and its game scripts are stripped;
  - the text uses the sheet's `NeedOf`;
  - the guard is in place;
  - the delegate is given back.
- No GameContract lines: the members are public and used directly, as `WageShown` and `BizManScreen` use them. ContractCheck's ModScan names any that an update takes away.

## In-game check
- Open a product row: the fifth chip "Need/wk: …" sits beside "Sold". Its number equals Sales' Need/wk for that product.
- Switching rows, scrolling, the importer list and changing the target all keep working as before.
