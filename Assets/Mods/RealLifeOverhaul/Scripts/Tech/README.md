# `Scripts/Tech`

The tech sector and the professions: tech firms of the player's own, hiring, the infrastructure (data centres and the cloud), the player's professional staff, the city's tech sites and ventures. Each part has its own option and its own line in the save.

## Read first

- `TechDirector.cs`: keeps every part going; each part in partial files of its own (the apps' actions in `.Roles`, `.FirmsApp` and `.Deals`).
- `TechBridges.cs`: what it asks of the others.
- `TechDirector.Seating.cs`, `Firms/SeatRound.cs`, `Firms/SeatPlan.cs`, `Firms/SeatShifts.cs`: a professional at a tech firm without a shift given a free desk and a week of shifts, on the game's hour, newest first; the rounds and the week are game-free, the one file that touches the game's schedule is `SeatShifts` ([New hires](../../../../../docs/features/staffing.md#new-hires-a-role-and-a-seat)).
- `Firms`: the firms, one folder a part (Hiring, Infra, People, Sites, Venture).
- `Hiring`: the labour market, the player's ads, applicants and offers, a search firm's search and its rush, a hire's notice bought out ([Hiring professionals](../../../../../docs/features/tech-hiring.md)).
- `Studio`: the game studio under Living population, from the concept at the desk to its life after launch ([The game studio](../../../../../docs/features/game-studio.md)).
- `Titles`: the names of products and games: the rules a typed name is cleaned by and the made-up names of each kind and genre, the player's and the rivals', with the director's part in `TechDirector.Titles.cs` ([The game studio](../../../../../docs/features/game-studio.md), Names).
- `Sector`: the other tech firms under Living population: shared markets from the city, rivals by the same rules, the city's IT work, data centres' demand and fourteen desk sessions ([The tech firms' markets](../../../../../docs/features/tech-firms.md)).
- `Partners`: a product of the player's tech firm with a partner, a listed company or a startup, signed at the firm's desk: its work points, money and sales, its share of the takings by the work each side puts in, and who carries the costs; the rules, file, store and the screens' data (`PartnerViews`) are game-free, `PartnerGame.cs` is the only file that touches the game, the director's part is `TechDirector.Partners.cs`, `.PartnerDesk.cs` and `.PartnerPage.cs`, the two interfaces draw it in `TechApp.Partners.cs` and `Ui/Tech/TechLive.Partners.cs`, and the city's own backings and alliances are `Rivals/RivalryRules.Allies.cs` ([Partnerships](../../../../../docs/features/tech-partnerships.md)).
- `Deploy`: the products of the player's tech firms put to work for city companies and departments: four marks, offers, the client meeting at the desk, three ways to be paid, support and result, what a deal does to its client (an own business's customers, a listed company's share price, a department's trust), the rival side, and what goes wrong (attacks, the incident call at the desk, suits through the courts and the liability cover) ([Products at work for clients](../../../../../docs/features/tech-deployments.md)).
- `Research`: a tech firm's lab: points earned from its engineers' time and its scientists, spent with money on technologies for its products, and the rivals' labs by the same rules; the rules, tables and save are game-free, the day is `TechDirector.Research.cs`, the one file that touches the game is `ResearchGame.cs`, and the save line is `reallife:tech_research` ([Tech research](../../../../../docs/features/tech-research.md)).
- `Venture`: the startups and the player's firms raising; `FirmAccount.cs` is the money the investors put in, the floor the wallet must keep, the board and the wind down ([Startup money](../../../../../docs/features/startup-money.md)).
- `Sites/TowerFloors.cs`: the tech companies' towers on the floors core ([Floors](../../../../../docs/features/floors.md)): a building held a tower, a company a floor, the game's own panel at its door and its lift; the lobby and the rest of a company's floor are `TechSites`' own, laid again by the core's lift.
- `Todo`: what needs the player over all tech firms, and the first pages that read it: the Tech app's To do tab, the forecast, the shortages, the contract, product and firm pages, Open Roles' overview and the Planner's tasks ([The tech firms' markets](../../../../../docs/features/tech-firms.md), What needs you). Folder `Todo/`, grouped by what a file does:
  - rules: `TodoList` (a task, its urgency and button), `TodoRules` (grouping, order, days, tab numbers, which notice opens which task), `TodoLines`, `TodoWorld` (the firms as the collectors read them), `TodoSources` (runs the collectors, each guarded, the meetings last);
  - collectors, one for each area: `TodoWork`, `TodoProducts`, `TodoPeople`, `TodoHiring`, `TodoMoney`, `TodoExits`, `TodoStartups`, `TodoInfra`, `TodoMeetings`;
  - forecast and gaps: `FirmWeek` (the usual week), `FirmForecast`, `TechShort` (missing roles), `TeamGaps`, `FirmToday`, `SessionWait`;
  - views as data: `OverPage`, `WorkPage`, `ProductPage`, `FirmOverview`, `RolesOverview`, `TodoColumns`, `TodoPlan`;
  - drawing: `TechApp.Todo`, `TechApp.Work`, `TechApp.Firm`, with Open Roles' `People/RolesApp.Overview.cs`;
  - the director's parts: `TechDirector.Todo` (the kept list, the badge), `.TodoRead` (fills the world from the game), `.TodoDo` (the presses). The Planner's source is `Wiring/Wiring.TechPlanLinks.cs`.

  All of it but the drawing is game-free and compiled by EconomyCheck. Saved additions: `Firm.Week` is the last field of a firm's `f` record, `GameDev.BonusAsked` the last of a game's `g` record; a save without them loads as before, there is no new save line and no version change.

## Checks

- `dotnet run --project RealLifeOverhaul.Build/EconomyCheck -c Release -- --tech-todo` runs the to do list's checks: `RealLifeOverhaul.Build/EconomyCheck/TechTodoChecks.cs` calls the rest, one file for each part (`TechTodoForecastChecks`, `TechTodoShortChecks`, `TechTodoSessionChecks`, `TechTodoListChecks`, `TechTodoWorkChecks`, `TechTodoProductChecks`, `TechTodoMeetingChecks`, `TechTodoTabChecks`, `TechTodoNoticeChecks`, `TechTodoPageChecks`, `TechTodoProductPageChecks`, `TechTodoFirmPageChecks`, `TechTodoRolesChecks`, `TechTodoPlannerChecks`, `TechTodoTextChecks` and their neighbours). Drawing is held by source-text checks only; the list can be seen only in the game.
- Timing checks fail on some machines, and on `main` too: "sessions timing" (`--tech-staff`), "tech staff, the day" and the 0.5 ms check of `--living`. They measure how fast the machine is, not the code; compare with `main` before reading one as a regression.

## Documentation

How it works, its rules and its tests: [Wiring (TechLinks.cs)](../../../../../docs/reference/wiring.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.
