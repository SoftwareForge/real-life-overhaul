# Weekly Sales Overview Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Company app tab "Sales" with units sold per product over the last 7 full days across all the player's businesses, the weekly need with an adjustable buffer (bought goods and, through the recipes set on the player's machines, raw materials), stock on hand, and the need shown where the player orders (Purchasing agents "Sold / Need", Deliveries note).

**Architecture:** A game-free core (`Economy/Sales/`: sums, buffers, recipe resolution, store) checked in EconomyCheck; a thin game adapter reading `orderHistory`, machines and stock; the sheet lives in `CompanyDirector` (built on day change, rebuilt from cached lines when a buffer changes) and is read by the Company tab and the BizMan ordering screens.

**Tech Stack:** C# (Unity mod, .NET Framework target), game-free checks via `dotnet run` (EconomyCheck), InfoBox/TableSpec UI kit.

**Spec:** `docs/superpowers/specs/2026-12-09-sales-overview-design.md`

## Global Constraints
- Window: last 7 full days = `orderHistory` entries with `Day-7 <= dayNumber <= Day-1` (same as the game's `ProductsSoldLastWeek`); player-rented registrations only; factories' `itemSales` (exports) count, business type `ba:businesstype_factory`.
- Need = Σ per business of sold × (1 + buffer of its business type, else the global buffer), resolved down through made goods' recipes with the buffered amounts unchanged; **rounded up once** per row's final figure (`ceil(x - 1e-6)`).
- Buffer: global default **20 %**; optional override per business type; **0 to 200 % in 5 % steps** for both; overrides kept for types the player no longer has; saved per save in `GameInstance.modData["reallife:sales"]`.
- "Made" = output of a recipe set (`SelectedRecipe != null`) on a machine in a building the player rents now, staffed or not; several recipes for one output → the one set on most machines, ties by recipe id; per unit of output an ingredient needs `ingredient.amount / output amount` (base amount, skill scaling ignored). A made product counts as made entirely.
- On hand = all stock of the item in the player's rented buildings (shelves, storage, pallets, boxes, factory pallet shelves) plus vehicles parked at them, one pass for all items.
- Service products: sold shown, no need, no on hand.
- Purchasing agents: the "Sold" column becomes **"Sold / Need"**, cell `412 → 495` (game's sold last week → total need); just `412` when the good is made or there is no sheet. Deliveries note: that business's own need, `-` for made goods.
- Nothing red/orange anywhere on the page or in the cells (owner rule). No per-frame cost; build on day change / tab open; no LINQ in loops.
- Files ≤ ~500 lines; new code in new files under `Economy/Sales/` and new partials; `BizManScreen.Managers.cs` (1707 lines) gets only the minimal cell/title change.
- Locale: new keys appended at the END of en.json, pt.json, zh-cn.json (pt/zh-cn may be English via `python RealLifeOverhaul.Build/Workshop/locales.py --fill`), never edit de.json by hand; `LOCALES OK`; British English, no dashes in texts; `perl RealLifeOverhaul.Build/Workshop/check.pl -v en.json` clean. What's new line goes into `reallife_changes_next` (RLO-TXT-011), not a numbered row.
- Never build with `-p:InstallToGame=true`; never write into game folders; never `git stash`. Short English comments; keep encoding/CRLF, valid UTF-8. Commits "Sales: <short casual English sentence>", no body, no attribution.
- Gate per task: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` 0 warnings/0 errors; `dotnet run --project RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release -- --sales` (and `--rota` when Company files change); ContractCheck and StandardCheck (`dotnet run --project RealLifeOverhaul.Build/<X>/<X>.csproj -c Release`). NEVER run EconomyCheck without a mode (it hangs).

## Review Focus
- A save with no history yet (new game, first week) or a business opened mid-week: rows from what exists, no crash, no division by zero; empty tab shows the kit's empty text.
- A recipe chain with a cycle or an output amount of 0, or a recipe item missing from the game: resolution terminates, the item is treated as bought.
- Buffer changed on the page: Purchasing agents and Deliveries show the new need the next time they draw, without a game re-read; the figure equals the tab's.
- A business type override saved, the last business of that type sold, then a new one opened: the override is back.
- An old save without the `reallife:sales` key, or an unreadable line: defaults (20 %, no overrides), the unreadable line kept unchanged (`SaveLines` pattern).

---

### Task 1: Game-free core (sheet, buffers, recipes, store)

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Sales/SalesSheet.cs` (build + lookups), `SalesTypes.cs` (`SaleLine`, `SalesRecipe`, `SalesRow`, `SalesSource`), `SalesBuffers.cs`, `SalesStore.cs`
- Modify: `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj` (include the game-free files as other game-free sources are), `RealLifeOverhaul.Build/EconomyCheck/Program.cs` (new mode `--sales`, also in the full run)
- Test: `RealLifeOverhaul.Build/EconomyCheck/SalesChecks.cs`

**Interfaces — Produces** (namespace as the neighbouring Economy code):
```csharp
public struct SaleLine { public string Business; public string Type; public string Item; public int Units; public float Revenue; }
public sealed class SalesRecipe { public string Output; public float OutputAmount; public string[] Inputs; public float[] InputAmounts; public int Machines; public string Id; }
public enum SalesSource { Bought = 0, Made = 1 }
public sealed class SalesRow { public string Item; public SalesSource Source; public int Sold; public float Revenue; public int Businesses; public string[] Types; public int Used; public int Need; public int OnHand; public bool Service; }
public sealed class SalesBuffers {
    public const int Default = 20, Most = 200, Step = 5;
    public int All = Default;
    public readonly Dictionary<string, int> ByType;          // kept even when the type is gone
    public int For(string type);                              // override or All
    public static int Clamp(int percent);                     // 0..200, snapped to 5
}
public sealed class SalesSheet {
    public static SalesSheet Build(IReadOnlyList<SaleLine> lines, IReadOnlyList<SalesRecipe> recipes, IReadOnlyDictionary<string, int> onHand, ICollection<string> service, SalesBuffers buffers);
    public IReadOnlyList<SalesRow> Rows { get; }             // one per item: sold items and every resolved input
    public bool Makes(string item);
    public int NeedOf(string item);                          // total need, -1 when unknown
    public int NeedIn(string item, string business);         // that business's own buffered sales (ceil), -1 when made or unknown
}
public static class SalesStore { public const string Key = "reallife:sales"; public static SalesBuffers Load(Dictionary<string, string> data, out int version); public static string Write(SalesBuffers b); }
```
`recipes` may hold several recipes per output; `Build` picks the one with most `Machines`, ties by `Id` (ordinal). `Used` = units/wk needed as an ingredient (buffered, before rounding); `Need` = ceil(buffered own sales + used) for every row (made rows too: what the factories must make).

- [ ] **Step 1: Write the failing checks** in `SalesChecks.cs` (all game-free, values exact):
  - `SoldSumsAcrossBusinesses`: lines (shopA, Phone, 100) + (shopB, Phone, 50) → row Phone `Sold == 150`, `Businesses == 2`, `Need == 180` (20 %).
  - `TypeBufferAppliesToItsBusinesses`: Electronics override 40; (elecShop "Electronics", Battery, 100) + (superShop "Supermarket", Battery, 100) → `Need == 260`; `NeedIn(Battery, elecShop) == 140`, `NeedIn(Battery, superShop) == 120`.
  - `RoundsOnceAtTheEnd`: three lines of 1 unit each, 20 % → `Need == 4` (not 6).
  - `ResolvesMadeChain`: recipes Phone ← 2 Copper + 1 Chip (output 1), Chip ← 3 Plastic (output 1); sold Phone 100 → Phone Made `Need == 120`, Chip Made `Used == 120`, `Need == 120`, Copper Bought `Need == 240`, Plastic Bought `Need == 360`; `NeedIn(Phone, shop) == -1`.
  - `UnmadeIntermediateIsBought`: only the Phone recipe → Chip Bought `Need == 120`, no Plastic row.
  - `OutputAmountScales`: Gadget ← 3 Copper, output 2; sold 10, buffer 0 → Copper `Need == 15`.
  - `MostMachinesRecipeWins`: two recipes for Phone (2 machines with 2 Copper, 1 machine with 5 Copper) → Copper from the first; tie → lower `Id`.
  - `CycleTerminates`: A ← 1 B, B ← 1 A, sold A 10 → returns, deterministic (two builds equal), the item met again on the path is treated as bought.
  - `ZeroOutputIsNotMade`: recipe with `OutputAmount == 0` → output Bought.
  - `ServiceHasNoNeed`: item in `service` → `Sold` shown, `Need == 0`, `OnHand == 0`, `NeedOf == -1`.
  - `OnHandCopied` and `NoLinesNoRows` (empty input → 0 rows, lookups -1).
  - `BuffersClamp`: `Clamp(-5) == 0`, `Clamp(203) == 200`, `Clamp(22) == 20`, `Clamp(23) == 25`.
  - `StoreRoundTrip`: All 35, Electronics 40, Factory 0 → Write → Load equal; missing key → defaults (20, none); unreadable/unknown version → defaults and `version` says so (`SaveLines` pattern as `SupplierStore`).
- [ ] **Step 2: Run** `dotnet run --project RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release -- --sales` → fails (types missing / checks fail).
- [ ] **Step 3: Implement** the four files. Resolution: depth-first from each made item with buffered demand, a path set against cycles, no LINQ; doubles internally.
- [ ] **Step 4: Run** `--sales` → `ALL CHECKS PASSED (N)`; build 0/0.
- [ ] **Step 5: Commit** "Sales: game-free sheet sums sales, buffers and resolves recipes".

### Task 2: Game adapter and the director's sheet

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Sales/SalesGame.cs` (game reads), `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/CompanyDirector.Sales.cs` (partial: state, save/load, rebuild)
- Modify: the director's existing load and save hooks (next to `HierarchyStore`, `CompanyDirector.Hierarchy.cs:86` and its load), its day-change hook (one call)
- Test: `RealLifeOverhaul.Build/EconomyCheck/SalesSourceChecks.cs` (source-text rules, each with a variant that must fail, as `RotaBriefSourceChecks.cs` does), registered in `--sales`

**Interfaces:**
- Consumes: Task 1 types.
- Produces:
```csharp
// SalesGame (static, game side)
public static void ReadLines(List<SaleLine> into, int day);               // rented registrations, Day-7..Day-1
public static void ReadRecipes(List<SalesRecipe> into);                  // machines with SelectedRecipe in rented buildings, grouped by recipe id with Machines count
public static void ReadStock(Dictionary<string, int> into);              // one pass: rented buildings' item instances' cargo + parked vehicles
public static void ReadService(HashSet<string> into);                    // items with the ServiceProduct flag among the sold ones
public static string TypeName(string type);                              // the game's localized business type name
// CompanyDirector.Sales.cs
public const int TabSales = 7;
public SalesSheet Sales { get; }                                         // built on first use and on day change
public SalesBuffers SalesBuffers { get; }
public void SetSalesBuffer(string type, int percent);                    // type null = everything; percent -1 removes an override; rebuild from cached lines/recipes/stock, no game re-read
public IReadOnlyList<string> SalesTypes { get; }                         // business types the player has now (+ ba:businesstype_factory when they have a factory), in the game's order
```
- [ ] **Step 1: Failing source checks**: the window reads `dayNumber >= day - 7` and `dayNumber <= day - 1` (or `< day`); `ReadLines` loops only player-rented registrations (the same test the mod uses elsewhere, e.g. `GameRegistrations`); `ReadStock` walks vehicles once, outside the building loop; `SetSalesBuffer` calls `SalesSheet.Build` without any `SalesGame.Read*`; the save writes `SalesStore.Key`.
- [ ] **Step 2: Run** `--sales` → fails.
- [ ] **Step 3: Implement.** Reuse `MaterialGame`'s machine walk (`Markets/Derivatives/MaterialGame.cs:185-216`) as the pattern; output amount from the recipe's base output; skip recipes whose items are unknown. Load: missing key → defaults; unreadable → `SaveLines.Unreadable` as `CompanyDirector.Leases.cs:41`.
- [ ] **Step 4: Run** `--sales`, `--rota`, build 0/0, ContractCheck, StandardCheck → green.
- [ ] **Step 5: Commit** "Sales: director reads a week of sales, machines and stock".

### Task 3: Company tab "Sales"

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/CompanyApp.Sales.cs` (rows, page, buffer sliders)
- Modify: `CompanyApp.cs` (`TabKeys` + `"reallife_sales_tab"`; `ShowTab`/page switch: `case CompanyDirector.TabSales: WriteSales(box, ref selected);`; the rows fill as the Rota tab's), `CompanyTables.cs` (`For`: `case CompanyDirector.TabSales: return Sales;`), locales en/pt/zh-cn
- Test: `RealLifeOverhaul.Build/EconomyCheck/SalesTabChecks.cs` in `--sales` (table spec and source rules)

**Interfaces:** Consumes Task 2 (`Sales`, `SalesBuffers`, `SetSalesBuffer`, `SalesTypes`, `SalesGame.TypeName`).

- [ ] **Step 1: Failing checks**: `CompanyTables.For(TabSales)` has 8 columns in this order — Product (Text, flexible), Business type (Text), Source (Text), Sold (Number, sums), Revenue (Money, sums), Businesses (Number), Need/wk (Number, sums), On hand (Number) — ≤ `TableSpec.MaxColumns`; a Source filter (All / Bought / Made); default sort Need/wk high first; no `CellTone` warning/bad tone in `CompanyApp.Sales.cs` (source rule with a failing variant).
- [ ] **Step 2: Run** `--sales` → fails.
- [ ] **Step 3: Implement.** Page with no row picked: one line on the window ("last 7 full days") and the buffer controls: `InfoBox.Slider` "Buffer for everything" (41 steps, 0..200 %), one slider per `SalesTypes` entry with an extra first step "as everything" (= remove override), changes call `SetSalesBuffer` and refresh. Page with a product picked: sold, revenue, need, on hand, made by (recipe inputs per unit) and used by (made goods needing it). Service rows show need/on hand as "-". Locale keys prefixed `reallife_sales_`. If the 8 tab labels do not fit, shorten labels only (note it for the in-game check).
- [ ] **Step 4: Run** `--sales`, `--rota`, build, ContractCheck, StandardCheck, `locales.py`, `check.pl` → green.
- [ ] **Step 5: Commit** "Sales: company tab lists sold goods, need and stock with buffer sliders".

### Task 4: Need where the player orders, guide and docs

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/BizMan/Ops/BizManScreen.Managers.cs:1087` (title key → `reallife_ui_bizops_col_soldneed` "Sold / Need", width as needed) and `:1103` (cell), `Assets/Mods/RealLifeOverhaul/Scripts/Ui/BizMan/BizManScreen.Market.cs` (`ImportFigures` 4th figure → `SoldNeed(item)`; `WholesaleNote` adds the business's need), locales, the guide entry (as the company guides do, `CompanyGuide.cs`), `docs/features/economy-sales.md` (new), `docs/features/economy-company.md` (tab list), `reallife_changes_next`, `README.md`
- Test: `RealLifeOverhaul.Build/EconomyCheck/SalesOrderChecks.cs` in `--sales`

**Interfaces:** Consumes `CompanyDirector.Instance?.Sales` (`NeedOf`, `NeedIn`, `Makes`).
```csharp
internal static string SoldNeed(int sold, int need);   // game-free helper in Economy/Sales (e.g. SalesText.cs): need < 0 → "412"; else "412 → 495"
internal static string NeedNote(int need);              // "-" when need < 0, else the whole number
```
- [ ] **Step 1: Failing checks**: `SoldNeed(412, 495) == "412 → 495"`, `SoldNeed(412, -1) == "412"`, `SoldNeed(0, 0) == "0 → 0"`; `NeedNote(-1) == "-"`; source rules: the buy table's 4th figure goes through `SoldNeed`, the wholesale note through `NeedIn(item, <business address key>)`; no new column in the buy table (still 9).
- [ ] **Step 2: Run** `--sales` → fails.
- [ ] **Step 3: Implement**; the business key for `NeedIn` is the same string `SalesGame.ReadLines` uses for `SaleLine.Business`. Docs: what the tab shows, the window, the buffer rule (per business type, once, rounded up at the end), made vs bought, on hand, the "Sold / Need" cell and the Deliveries note, the owner-accepted limits (no out-of-stock demand, skill scaling ignored, vehicles on the road not counted), a not-checked-in-game list (tab bar fit, slider page layout, cell width of "412 → 495").
- [ ] **Step 4: Run** the full gate (build, `--sales`, `--rota`, ContractCheck, StandardCheck, `locales.py`, `check.pl`) → green.
- [ ] **Step 5: Commit** "Sales: purchasing agents show sold and need, deliveries the shop's need, docs".
