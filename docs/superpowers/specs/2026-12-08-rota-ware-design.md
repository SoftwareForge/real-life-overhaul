# Rota: goods that run out, told right (short design)

## Why
Owner report 2026-12-08 (Boozeshack II, Logistics Manager route): the Rota page says Paper Bag runs out Friday 12:00 and "a higher target would cover it" though the route tops it up to 3000 and a busy day sells 887; Energy Drink and Wine run out Monday 12:00 though their targets cover a day. The text is cut off in the table. The owner runs the route twice a day with the mod's own departures, which the rota ignores. The warnings must be believable, or the owner stops reading them.

## Findings (research 2026-12-08)
- `RotaLift.Of` says Target for every routed product that runs out, without comparing target and sales or asking whether the warehouse ran dry.
- The stock run tops up once at 2:00. With the mod's delivery trips on, the game's 2:00 round is held for every route the mod runs; supply comes only at the route's departures (First/Runs/Gap) plus the drive.
- Warehouse stock is wrong both ways: each shop gets a shared warehouse's whole stock and restocks (too rosy), and restocks count only repeating Delivery Contracts (imports, the mod's suppliers and inbound routes from a factory or another warehouse are missing: too grim).
- The owner's supply: paper bags by import; the other goods from their own factories by route; some routes move goods between warehouses.

## Goals
- The named reason is the true one: no room, warehouse runs dry, target below what sells between two deliveries, contract too small, wholesaler limit, nothing delivers it.
- The run delivers at the route's real hours (the mod's departures plus the drive) where the mod runs the route; 2:00 otherwise.
- A warehouse's supply counts contracts and imports (Monday 8:00), the mod's supplier contracts, and is shared among the player's shops it serves by their targets.
- A product an inbound route of the player brings into the warehouse (from a factory or another warehouse) does not run the warehouse dry in the model: the player runs that chain; the rota does not plan factories. The guide says so.
- Texts short enough for the table column (about 60 characters).

## Non-goals
- No factory output model, no chain of routes followed upstream, no vehicle room cap (said in the guide).
- Ladder, valuation and solver rules unchanged apart from the goods run's delivery hours and warehouse figures.

## Approaches
1. Only fix the label (cheap; the Friday/Monday times stay wrong). 2. Label plus departures plus warehouse supply and sharing (chosen: owner confirmed the supply ways and wants the warning believable). 3. Full supply chain model with factory output (too big, unbounded).

## Left to the builder
Exact names, the arrival offset (+1 h minimum, or the remembered drive per stop), check fixtures.
