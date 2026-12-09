# Planner hint "demand over capacity" (design)

## Why
Backlog "Später", owner 2026-12-09: when a business cannot serve its busiest hours (Air3 Holiday: 124 customers want to come, 50 desks), the planner should say so: more advertising brings nothing there, a higher price probably pays. The owner wants to stop spending on the wrong lever. Owner chose variant **B**: the hint **plus a concrete price** with its weekly gain ("B passt").

## What the game does (read in the decompiled code, ba-src)
- **Customers over capacity never exist (offices).** `CustomerEntriesCalculatorOffice.GetCustomersByHour` (player's business) = ceil(initial × satisfactionMult × promotionMult × dayHour × neighbourhoodDemand − 0.2), then `Min(.., staffed desks' addedCustomersPerHour)`. Shops: `RetailBusinessSimulator.GetMaxCustomerCapacityThisHour` serves at most the manned stations; the rest are lost.
- **Promotion** only raises the forecast (`GetPromotionMultiplier` = base + 0.75 × promotion/100), so in an hour already over capacity it adds nothing; in hours under capacity it still adds.
- **Price, offices** (`OfficeBusinessSimulator.SimulateCurrentHour`): the first min(customers, staffed stations) entries are served; each entry gets `priceAccceptable = citizen.IsPriceAcceptable(item, price)` and `paid = true`. Takings count only entries that are available, acceptable and paid (`BusinessHelper.AddOrderSales` → `orderHistory.totalRevenue` → `ChangeMoneySafe`). So a customer who finds the price too high **still takes the desk hour and pays nothing**.
- **Pricing satisfaction** (`BusinessHelper.UpdateSatisfaction`): pricing = acceptable entries / all entries × 100 over the last day's completed orders; overall = (service + pricing + cleanliness + facility) / 4. Customers scale with (overall − 50)/100 + 1 (`CustomerEntriesCalculator.GetCustomerSatisfactionMultiplier`).
- **Who accepts** (`CitizenData.IsPriceAcceptable`, `ItemHelper.CalculateMaxAcceptablePrice`): price ≤ reference × rel, where
  - reference = `GetMarketReferencePrice` = min(`DefaultMarketPrice`, `GetLowestMarketPrice` in the neighbourhood). The lowest price **includes the player's own business** (any `RentedByPlayer` registration with a price > 0; others only while their shelf is not empty, not temporarily closed, with a business name).
  - rel = max(class index, `CitizenHelper.averagePriceIndicesInNeighborhoods[n]`), class index Working 1.20, Middle 1.40, Upper 1.70; +0.3 when `ProductMarketHelper.CanNeighborhoodHaveItemDemand(n, item) && ItemHelper.HasPlayerMonopoly(item, n)`.
  - Consequence: with R = min(default, lowest price of every **other** seller), every price ≤ R is accepted by all (the reference follows the own price down); above R a class accepts iff price ≤ R × rel(class).
- **Class of a customer** (`CitizenHelper.GetRandomSocialClassInNeighborhood`): the neighbourhood's three (class, percentage) pairs ordered by percentage descending (stable; ties keep Working, Middle, Upper); for each in turn `Random.Range(0, 100) <= pct` picks it; none picked → the first. So P(class k) = Π_{j<k}(1 − q_j) × q_k with q = clamp(floor(pct) + 1, 0, 100)/100, and the remainder goes to the first. (The percentages come from `NeighborhoodHelper.NeighborhoodsData`: `workingClassPercentage`, `middleClassPercentage`, `upperClassClassPercentage`.)

## Today in the mod
- The Rota page of a business (`CompanyApp.RotaPlans.cs`) already writes "Customers a week …: {count}. The busiest hour brings {peak}. Your stations serve {cap} an hour when all are staffed." (`reallife_rota_box_customers`; `cap` = `RotaServes(shop)`, the smallest service group's summed station capacity). Nothing concludes from it.
- The sheet has per hour (`RotaShop`, 168 cells): `Customers` (forecast, capped at the building), `Wanting` (uncapped: shops via the plain calculator; offices the same figure as Customers before the building cap), `Content` (overall satisfaction now). Each ladder rung has per hour `Open`, `Come`, `Served`.
- The summary (`CompanyApp.RotaBrief.cs`, `RotaSummary`) has rows Missing / Not needed / No hours / Replace / Plan; Replace is a one-call hook (`RotaReplaceRows`) shown only on the recommended plan. The new row hooks in the same way.

## Goals
1. **A summary row "Demand"** on the Rota page of a business with customers, after Replace and before Plan, only on the recommended plan (the business's page and that plan's own page, like Replace), plain tone (nothing is broken; the owner does not want colour for what is not wrong).
2. **When it shows:** counted over the recommended plan's open hours (`rung.Open`): an hour is *over* when `Wanting[h] > cap` (cap = `RotaServes(shop)`, all stations staffed). The row shows when over-hours ≥ max(1, ceil(open hours / 4)). Otherwise no row (never "Nobody").
3. **Its words** (short, cut cells have a tooltip anyway):
   - always: "Over capacity in {over} of {open} open hours (busiest {peak}, stations serve {cap}): ads add nothing then, more stations or a higher price would."
   - offices with a price result (goal 4), a second line as a note under the row: "At {price} (now {now}) {share} of customers pay: about {gain}/wk more." or, where the best price is the current one or the gain is below the floor, "Your price {now} already earns most at this demand." No price line for shops (many products) and where the inputs are missing.
4. **The price (offices only, `CustomerEntriesCalculatorOffice`, product = `reg.cachedAvailableProducts.FirstOrDefault()`):**
   - Inputs read with the sheet (`RotaGame`, new partial, one hook line in the reader): the current price (`ItemHelper.GetPrice(item, reg)`), R (min of `DefaultMarketPrice` and the lowest price of other registrations by the game's own rules in `GetLowestMarketPrice`, this registration skipped), the three rel values (class index vs neighbourhood average, monopoly +0.3), the three class probabilities (rule above), pricing satisfaction now (`reg.satisfaction.pricing`), overall now (`shop.Content`).
   - Game-free model (new file, checked offline): share(p) = Σ P(class) over classes with p ≤ R × rel (p ≤ R → 1). Candidates: R and each class threshold floor(R × rel × 100)/100 (cents), deduplicated, plus the current price. For a candidate p: overall(p) = overall now + (share(p) × 100 − pricing now)/4, k = mult(overall(p)) / mult(overall now) with mult(x) = (x − 50)/100 + 1; per open hour served(p) = min(rung.Served[h], Wanting[h] × k); week takings(p) = Σ served(p) × share(p) × p. The best candidate is the one with the most week takings (ties: the lower price). Gain = takings(best) − takings(now).
   - The price line names the best price if gain ≥ max($10, 2 % of takings(now)) a week, else "already earns most". The best may be lower than the current price (a price already too high): shown the same way (my call: the arithmetic is the same and a too-high price is the same lever).
   - All money in the planner's own format (`RotaMoney`/`CompanyText.Money`); share as whole per cent.
5. **Locales:** new keys appended at the END of en/pt/zh-cn; `locales.py --fill` LOCALES OK; `check.pl` clean. Docs: a section in `docs/features/economy-rota.md` (with the game facts above), README line, What's new sentence in `reallife_changes_next`.

## Non-goals / anti-goals
- No price is written; the player sets it (BizMan). No pricing-plan change.
- No change to the solver, ladder, rung values or the overview list (F9) columns.
- No per-product price advice for shops.
- No new warning colours; no row when not over capacity.
- Existing big files get only minimal hooks (owner: upstream merges must stay possible; no refactors or splits).
- Anti-goal: a price suggestion that would make the business lose money in reality because demand falls below capacity — the per-hour model with k must cover that.

## Constraints
- Game-free rules in their own file(s) under `Economy/Company/` with offline checks in `EconomyCheck --rota` (new check file), each rule with a variant that breaks it where source rules are read.
- Game reading guarded: any exception → no price line, one `Logger.Warn` per session; the row's capacity part still shows.
- New files ≤ ~500 lines, English short comments.
- Commits "Rota: …" one-liners, no attribution.

## Approaches
- **A) Hint only** (rejected by the owner: the price would still have to be found by hand).
- **B) Hint plus computed best price for offices** (**chosen**, owner): one product, so one price; uses the game's own acceptance rule and the class mix.
- **C) Per-product prices for shops too** (not now: many products, the Pricing Managers page exists; the shop row still gets the hint).

## Settled after the builder check (designer's calls)
- **Baseline pinned.** "Now" is the game's own state: k = 1 and the observed `reg.satisfaction.pricing`. A candidate moves overall by the *difference* of the modelled shares: overall(p) = overall now + (share(p) − share(now)) × 100 / 4, share(now) being the model's share at the current price. So model error in the class mix never shows as a gain at the current price; the current price's takings use the modelled share(now) the same way as every candidate.
- **One customer, one entry.** The office's order is one entry of the first available product (`CustomerEntriesCalculatorOffice.AddProductsToCustomersEntriesList`); its price is `ItemHelper.GetPrice(item, reg)`. So a served customer pays p or nothing; `shop.Takings` is not used for the price line.
- **Which businesses.** The row only for businesses whose calculator is the office calculator or the retail calculator (`CustomerEntriesCalculatorFactory`: offices by building type; retail by building type, gyms included, and furniture, appliance and coffee shops; cinemas, theaters, casinos and the plain calculator: no row, their figures are not shown uncapped).
- **R with no other seller** is the default market price: the own business always counts in the game's lowest price, so its fallback (`CalculateOptimalPriceByNeighborhood`) never applies to the player's own office.
- **Steady state.** The weekly gain is the week once customers react to the new price (the game's pricing satisfaction lags a day); no wording about the lag, the docs say it.
- **Over means `Wanting[h] > cap`** with all stations staffed, whatever the plan staffs that hour.

## Left to the builder
- Exact key names and wording polish (hyphens, no en/em dashes; locales' style sheet).
- Where in `RotaSheet`/`RotaShop` the price inputs live (a small struct), and how `RotaGame` reads `NeighborhoodsData` for the registration's neighbourhood.
- Whether the over-capacity hint also needs the building room (`GroupRoom`) or `RotaServes` alone suffices (keep consistent with the "stations serve {cap}" line).
- Check fixtures: Air3-like office (124 vs 50), a shop over capacity (hint, no price), a business under capacity (no row), a price already above a threshold, a monopoly, a district whose average index exceeds 1.4, demand falling under capacity at the higher price (gain must account for it), the class probability rule including the remainder.
