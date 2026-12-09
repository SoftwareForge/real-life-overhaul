# Over-Capacity Hint Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Rota page's summary gets a "Demand" row when a business's demand is over what all its stations serve: ads add nothing then. Offices also get the price that earns most and its weekly gain.

**Architecture:** A game-free model `RotaOverCapacity` (new file, checked offline in `EconomyCheck --rota`). It covers the over-capacity count, the game's class odds and price acceptance, and the best price over the recommended plan's open hours. A new `RotaGame` partial reads the office's price inputs with the sheet. A new `CompanyApp` partial writes the row. Existing files get one-line hooks only.

**Tech Stack:** C# Unity mod (Mono), the game's `ItemHelper`/`CitizenHelper`/`NeighborhoodHelper`; offline checks in `RealLifeOverhaul.Build/EconomyCheck`.

**Spec:** `docs/superpowers/specs/2026-12-09-over-capacity-hint-design.md` (binding; it holds the game facts with file references).

## Global Constraints
- **Row placement:**
  - The row is called "Demand" and sits after the Replace rows, before Plan.
  - It shows only on the recommended plan (`index == l.Recommended`): the business's page and that plan's own page.
  - Plain tone, never a warning colour.
  - No row when the rule does not hold (never "Nobody").
- **Which businesses:** only those whose calculator (`CustomerEntriesCalculatorFactory`) is `CustomerEntriesCalculatorOffice` or `CustomerEntriesCalculatorRetail`, subclasses included. The price line is for offices only.
- **Over:** an open hour of the recommended rung (`rung.Open[h]`) with `shop.Wanting[h] > cap`, where cap = `RotaServes(shop)`. The row shows when over ≥ max(1, ceil(open / 4)). `peak` is computed exactly as the box line does (max over all cells of max(Customers, Wanting)).
- **Price model** (all money in hundredths):
  - Threshold of class k = floor(R × rel_k / 1000), with rel in per mille: max(class index 1200/1400/1700, the neighbourhood's average × 1000), plus 300 for a monopoly.
  - Accept: price ≤ 0 → all; price ≤ R → all; otherwise class k accepts iff price ≤ threshold_k.
  - Class odds: the classes ordered by percentage descending (stable; ties keep Working, Middle, Upper); q = clamp(floor(pct) + 1, 0, 100)/100; P_k = Π_{j<k}(1 − q_j) × q_k; the remainder is added to the first in that order.
  - Candidates: R, each threshold, the current price (deduplicated, > 0).
  - overall(p) = content + (share(p) − share(now)) × 100 / 4; mult(x) = (x − 50)/100 + 1; k = mult(overall(p)) / mult(content).
  - served_h(p) = min(rung.Served[h], Wanting[h] × k) over open hours; takings(p) = Σ served_h(p) × share(p) × p.
  - Best = most takings; ties go to the lower price. Gain = takings(best) − takings(now).
  - The price is named when gain ≥ max(1000, takings(now) × 2 / 100), else "already earns most". A lower best price is shown the same way.
- **R** = min(`ItemHelper.GetDefaultMarketPrice(item)`, the lowest price of every *other* registration under the rules of `ItemHelper.GetLowestMarketPrice`). Those rules: not `temporarilyClosed`, `retailPrices` not null, same neighbourhood, a business name, price > 0, and `RentedByPlayer` or `PlayerItemPurchaser.GetShelfFillState(item, b) > 0`. With no other seller, R = default.
- **Inputs:** product = `reg.cachedAvailableProducts` first; price = `ItemHelper.GetPrice(item, reg)`; content = `shop.Content`.
- **Texts** (en, exact; pt and zh-cn translated; hyphens, never en or em dashes):
  - `reallife_rota_brief_demand` = "Demand"
  - `reallife_rota_brief_demand_over` = "Over capacity in {over} of {open} open hours (busiest {peak}, stations serve {cap}): ads add nothing then, more stations or a higher price would."
  - `reallife_rota_brief_demand_price` = "At {price} (now {now}) {share}% of customers pay: about {gain}/wk more."
  - `reallife_rota_brief_demand_kept` = "Your price {now} already earns most at this demand."
  - Prices use `CompanyText.Wage(hundredths)`, the gain `RotaMoney(hundredths)`, the share in whole per cent (rounded).
- **Locales:** new keys appended at the END of en/pt/zh-cn only (never hand-edit de.json). `python RealLifeOverhaul.Build/Workshop/locales.py --fill` must print LOCALES OK. `perl RealLifeOverhaul.Build/Workshop/check.pl -v en.json`, run from the Locales folder, must be clean.
- **Failure:** any exception while reading leaves the price inputs unknown and logs one `Logger.Warn` per session. The over-capacity part still shows.
- **No refactors:** existing large files (`RotaGame.Read.cs`, `RotaGame.cs`, `CompanyApp.RotaBrief.cs`) get only minimal hooks (owner: upstream merges). New files stay at or under about 500 lines, with short English comments.
- **Never:**
  - build with `-p:InstallToGame=true`, write into game folders, or `git stash`;
  - commit game DLLs or decompiled code.
- **Commits:** "Rota: <short casual English sentence>", no body, no attribution.
- **Gate:**
  - `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` with 0 warnings and 0 errors;
  - `dotnet run --project RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release -- --rota` all pass (never without a mode: it hangs);
  - ContractCheck and StandardCheck (`dotnet run --project RealLifeOverhaul.Build/<X>/<X>.csproj -c Release`) pass. Timing checks can flake: rerun once.

## Review Focus
- A higher price that drops demand below capacity in quiet hours: the gain must shrink accordingly, never show a gain the hours cannot carry (fixture in Task 1).
- A current price already above a class threshold, so share(now) < 1: there must be no spurious gain at the current price, and the best price may be lower (fixture in Task 1).
- A neighbourhood whose average index is above 1.4 (Working and Middle then accept the same as the average), and a monopoly: the thresholds merge or shift and the candidates are deduplicated (Task 1).
- A business with no open hours in the recommended rung, cap 0 (no service group), or empty Wanting: no row, never a division by zero (Task 1).
- A shop over capacity: the row shows, with no price line. An office whose product or price is missing: the row shows, with no price line (Task 2 source rules).

---

### Task 1: Game-free demand model

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaOverCapacity.cs`
- Create: `RealLifeOverhaul.Build/EconomyCheck/RotaDemandChecks.cs`
- Modify: `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj` (one `<Compile Include … Link="Mod\RotaOverCapacity.cs" />` beside `RotaModel.cs`)
- Modify: `RealLifeOverhaul.Build/EconomyCheck/RotaChecks.cs` (call `RotaDemandChecks();` after `RotaBriefReplaceChecks();`)

**Interfaces (Produces, namespace `RealLifeOverhaul.Economy`, game-free, no UnityEngine):**
- `public sealed class RotaPriceRead { public bool Known; public int Price; public int Reference; public readonly int[] RelPerMille = new int[3]; public readonly double[] Odds = new double[3]; }` (classes indexed 0 Working, 1 Middle, 2 Upper).
- `public struct RotaPriceAdvice { public bool Known; public int Best; public int Now; public int SharePercent; public long Gain; public long TakingsNow; public bool Better; }`
- `public static class RotaOverCapacity` (the name `RotaDemand` is taken by the worker-demand struct in RotaModel.cs):
  - `public const int GainFloor = 1000, GainPercent = 2;`
  - `public static void ClassOdds(int working, int middle, int upper, double[] into)`: the rule in Global Constraints.
  - `public static int RelPerMille(int classIndexPerMille, int averagePerMille, bool monopoly)`.
  - `public static int Threshold(int reference, int relPerMille)`.
  - `public static double Share(RotaPriceRead r, int price)`.
  - `public static int Over(bool[] open, int[] wanting, int cap, out int openHours)`: the over-hours; 0 when cap ≤ 0.
  - `public static bool Shows(int over, int openHours)`.
  - `public static RotaPriceAdvice Advise(RotaPriceRead r, int content, bool[] open, int[] served, int[] wanting)`: Known false when `!r.Known`, Reference ≤ 0, Price ≤ 0 or no open hour.

- [ ] **Step 1: Write the failing checks** in `RotaDemandChecks.cs` (`private static void RotaDemandChecks()` in `partial class Program`, the `Check(bool, string)` style of `RotaBriefReplaceChecks.cs`), names prefixed "rota demand:":
  - Class odds: (50, 35, 15) → Working 0.51 + 0.49 × 0.64 × 0.84 ≈ 0.7734, Middle 0.49 × 0.36 = 0.1764, Upper 0.49 × 0.64 × 0.16 = 0.0502 (±1e-6, sum 1). (20, 30, 50) orders Upper first. A tie (40, 40, 20) keeps Working before Middle. (0, 0, 0) gives everything to the first, Working.
  - Rel: (1200, 1450, false) = 1450; (1700, 1450, false) = 1700; (1400, 1000, true) = 1700. Threshold(5000, 1450) = 7250; Threshold(3333, 1200) = 3999.
  - Share: price ≤ R → 1; above the Working threshold → 1 − Working's odds; above all thresholds → 0; price 0 → 1.
  - Over/Shows: 60 open hours with 30 over (Wanting 124 vs cap 50) → 30 and shown. 60 open with 14 over → not shown (needs 15). 0 open → not shown. Cap 0 → 0.
  - Air3-like office: R 5000, price now 5000, avg 1300, odds (0.7734, 0.1764, 0.0502), content 70, pricing 100, 60 open hours, Wanting 124, Served 50. The best is the Working threshold (6500): share 1.0 there because rel = max(1200, 1300) = 1300 for Working, and the Middle threshold (7000) loses on share. The gain equals 60 × 50 × (6500 − 5000) and Better is true.
  - Quiet hours: the same office but 40 of the 60 hours have Wanting 52, Served 50. At a price where k drops served below 50, takings must use Wanting × k; assert Gain equals the hand sum in the check (written out in the check with its arithmetic in a comment).
  - Price already high: price now = Middle threshold + 100, so share(now) = Upper odds only. No gain at the current price itself; the best is lower and Better is true. `Best < Now`.
  - Floor: a gain below max(1000, 2 % of takings) → Better false, Best still reported.
  - Ties → the lower price. Unknown inputs (`Known` false, Reference 0, Price 0, no open hour) → `Advise(...).Known == false`, never an exception.

- [ ] **Step 2: Run** `dotnet run --project RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release -- --rota`. Expected: a build error, `RotaOverCapacity` not defined.

- [ ] **Step 3: Implement `RotaOverCapacity.cs`.** It must follow Global Constraints exactly; overall(p) is clamped to 0..100 before k. Use doubles inside `Advise`, then round the takings to long hundredths once per candidate. The candidates are a small fixed array (no allocations beyond it).

- [ ] **Step 4: Run** the `--rota` command again. Expected: all checks pass, 0 failed.

- [ ] **Step 5: Commit** `git commit -m "Rota: demand over capacity model"`

### Task 2: Read the office price, write the Demand row, texts and docs

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/RotaGame.Price.cs` (a partial of `RotaGame`: `private static void ReadPrice(RotaSheet sheet, BuildingRegistration reg)`).
- Modify: `RotaGame.cs`:
  - add `public readonly RotaPriceRead Price = new RotaPriceRead();` to `RotaSheet`;
  - add `public int DemandKind;` to `RotaSheet` (0 none, 1 retail, 2 office).
- Modify: `RotaGame.Read.cs:75`: one line `ReadPrice(sheet, reg);` after `ReadWorth(sheet, reg);`.
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/CompanyApp.RotaDemand.cs` (`private void RotaDemandRow(InfoBox box, RotaSheet sheet, int index)`).
- Modify: `CompanyApp.RotaBrief.cs`: one line `RotaDemandRow(box, sheet, index);` right after `RotaReplaceRows(box, card, sheet, index, onPlan);`.
- Modify: `Assets/Mods/RealLifeOverhaul/Locales/en.json`, `pt.json`, `zh-cn.json`:
  - the four keys at the END;
  - one sentence appended to `reallife_changes_next`: "The Rota summary says when a business has more customers than its stations serve, so ads add nothing then, and for an office the price that would earn most."
- Create/modify checks: `RealLifeOverhaul.Build/EconomyCheck/RotaDemandSourceChecks.cs`, called from `RotaDemandChecks()`, using the `SurveySource`/`MemberText`/`SurveyOrder`/`BriefRule` helpers as `RotaBriefReplaceChecks.cs` does.
- Docs:
  - `docs/features/economy-rota.md`: a subsection "Demand over capacity" after the Replace bullet of the summary, carrying the spec's game facts with file references, the model, the thresholds and the steady-state note;
  - a line in its checks list;
  - a README line next to the Rota summary features.

**Interfaces:**
- Consumes (Task 1): `RotaPriceRead`, `RotaOverCapacity.Over`, `Shows`, `Advise`, `RotaPriceAdvice`.
- Existing: `RotaServes(RotaShop)` (CompanyApp.Rota.cs:143), `RotaMoney(long)`, `CompanyText.Wage`, `CompanyText.T`, `InfoBox.Row(key, text)`, `InfoBox.Note(text)`.

- [ ] **Step 1: Write the failing source checks**, each with a variant that must fail:
  - The summary calls `RotaDemandRow(box, sheet, index);` after `RotaReplaceRows(` and before the `reallife_rota_brief_plan` row.
  - `RotaDemandRow` returns unless `index == l.Recommended`, `shop.HasCustomers` and `DemandKind != 0`. It uses `RotaServes(` and `RotaOverCapacity.Shows(`, writes `reallife_rota_brief_demand` with no `CellTone`, and writes the price note only when `DemandKind == 2` and the advice is Known.
  - `ReadPrice` is called after `ReadWorth(sheet, reg);` in the reader.
  - `ReadPrice` sets `Known = false` first, catches exceptions with a once-per-session `Logger.Warn`, and skips the own registration when looking for the lowest price.
  - The four keys exist in en/pt/zh-cn without en or em dashes, and en reads exactly as in Global Constraints.

- [ ] **Step 2: Run** the `--rota` command. Expected: the new source checks FAIL.

- [ ] **Step 3: Implement `ReadPrice`:**
  - `DemandKind` from the factory's calculator type.
  - For offices: the product, price, R, rel (`CitizenHelper.averagePriceIndicesInNeighborhoods[district]` × 1000; monopoly via `ProductMarketHelper.CanNeighborhoodHaveItemDemand` and `ItemHelper.HasPlayerMonopoly`), the odds (`NeighborhoodHelper.NeighborhoodsData` entry of the district) and the pricing.
  - The district comes from `GameRegistrations.District(reg)` (as `Probe.Office`). Prices go into hundredths with `Mathf.RoundToInt(x * 100)`.
- [ ] **Step 4: Implement `RotaDemandRow`**, the keys and the What's new sentence, with the money formats from Global Constraints.

- [ ] **Step 5: Run the gate:**
  - the Release build: 0/0;
  - `--rota`: all pass;
  - ContractCheck and StandardCheck: pass;
  - `locales.py --fill`: LOCALES OK;
  - `check.pl -v en.json`: clean.

- [ ] **Step 6: Docs** as listed, then commit `git commit -m "Rota: demand row says when ads stop helping and what price pays"`.
