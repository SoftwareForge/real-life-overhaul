# Tech to do list and clearer pages: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tech opens on one list of everything that needs the player; contract, product, firm and Open Roles show at a glance where things stand, when they are done and who is missing.

**Architecture:** Game-free rules in a new folder `Tech/Todo/` (usual week, forecast, shortage, tasks) read the existing save objects and existing rules; the director fills a `TodoWorld` with what only the game knows; the Tech and Open Roles apps draw the result in new partials. Today's pages stay as the second page. Nothing in the simulation changes.

**Tech Stack:** C# 9 mod (no LINQ, block namespaces), the game look (`AppShell`, `DataTable`, `InfoBox`), EconomyCheck console checks.

**Spec:** `docs/superpowers/specs/2026-12-14-tech-overview-design.md` (its appendix holds every state's test and action); mockup beside it.

## Global Constraints

- Base path of mod code: `Assets/Mods/RealLifeOverhaul/Scripts/` (written `S/` below). Build and checks under `RealLifeOverhaul.Build/`.
- No refactor, split or reformatting of existing files; existing files get small hooks only. New files up to about 500 lines, no line over 200 columns, comments in English and short, C# 9, block namespaces, no LINQ in the mod.
- `S/Ui/**` (the RLO interface) is not changed.
- No rule, price, date or chance of the simulation changes. The only saved additions: `Firm.Week` and `GameDev.BonusAsked`, each appended as the last field of its record; no new save line, no version change.
- New game-free files are listed in `EconomyCheck/EconomyCheck.csproj` as the neighbouring entries are. New check files register in `Program.cs`; switch `--tech-todo`.
- Locale: keys only appended at the end of `en.json`, `pt.json`, `zh-cn.json` (UTF-8 BOM and CRLF kept), beginning `reallife_todo_` or `reallife_tech_`/`reallife_roles_` where they belong to those pages; never another locale. No en or em dashes. Table cell about 30 characters, box sentence about 25 words.
- `InfoBox.Button` allows one button of each kind (Positive, Additional, Negative) in a row.
- Numbers from the spec: groups from 4 up; leaving and register 7 days; target and loan 14 days; managed satisfaction under 450; late project's target a week from now; at most 20 people tried; forecast 180 days; list under 10 ms.
- A button does directly only what the thing's own page does without a question. Where that page asks first (`GameConfirm`) or needs a choice, the button opens that page.
- Commit after each task: `Tech: <short casual English line>`, no body, no attribution. `git add` exact files only. No `git stash`, no push, no install, no merge. Never commit `.superpowers/`.
- Mod build: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` (0 warnings). Checks: `dotnet run --project RealLifeOverhaul.Build/EconomyCheck -c Release -- --tech-todo`; `dotnet run -c Release` in `RealLifeOverhaul.Build/StandardCheck`, `ContractCheck`, `CatalogueCheck`.

## Review Focus

1. A weekend: yesterday's crew is nothing on Sunday and Monday; the forecast and shortages must not jump. → Task 2, `TodoWeekend`.
2. A save from before this build, opened at once: no usual week yet, `Gave` and `Put` empty; no false alarm, no fault. → Task 2 `TodoNoWeek`, Task 1 `TodoWeekOldSave`.
3. The player does a task and the list is drawn again: the row is gone (or Under way), the selection does not land on another row. → Task 5 `TodoDoneGoes`, Task 8 source check on the selection by id.
4. A hundred professionals: forty asks and promotions must not be forty rows. → Task 5 `TodoGroups`.
5. A manager named but away: the task must come back. → Task 7 `TodoManagerAway`.

---

### Task 1: The usual week

**Files:**
- Create: `S/Tech/Todo/FirmWeek.cs`
- Modify: `S/Tech/Firms/FirmsModel.cs` (`Firm.Week`), `S/Tech/Firms/FirmsStore.cs` (last field of the `f` record), `S/Tech/TechDirector.Firms.cs` (`FirmsDay`: after `Crews()`)
- Test: `EconomyCheck/TechTodoChecks.cs` (partial `Program`, method `TechTodo()`), `Program.cs` (`--tech-todo`, and in the full run), `EconomyCheck.csproj`

**Interfaces, produces:**
```csharp
public struct WeekDay { public bool Seen; public int Engineering, Design, Web, Testing, Builders, Designers; }
public sealed class FirmWeek {
    public readonly WeekDay[] Days = new WeekDay[7];           // index = ((day % 7) + 7) % 7; day 1 is a Monday, 6 and 0 the weekend
    public bool Known { get; }                                 // any day seen
    public void Saw(int workedDay, in Crew c, int builders, int designers);
    public Crew On(int day, int buildersNow, int designersNow, int moreBuilders, int moreDesigners);   // what a day of that weekday brings
    public string Write(); public static void Read(string text, FirmWeek into);
}
```
`On`: a seen day's engineering × (now + more) / then, design and web likewise by designers, testing as seen. With nobody then but somebody now or more, and the weekday Monday to Friday: `TeamNeedRules.DefaultPoints` each. Unseen Monday to Friday: the average of the seen days that brought anything; unseen weekend: nothing.
`FirmsDay(day)` calls `Saw(day - 1, ...)`, because `Crews()` counts the hours of the day before. Builders and designers are counted as `TechDirector.TeamAt` counts them.

- [ ] **Step 1: Failing checks** `TodoWeekKeeps` (Saw a Tuesday with 90 points, 3 builders; `On` a later Tuesday with 4 builders gives 120, an unseen Wednesday 90 with 3, an unseen Saturday 0), `TodoWeekNobodyThen` (0 builders then, 1 now gives `DefaultPoints` on a Monday, 0 on a Sunday), `TodoWeekSaved` (store round trip equal), `TodoWeekOldSave` (a record without the field loads, `Known` false, all other fields as before).
- [ ] **Step 2: Run** `--tech-todo`; expected: does not compile or FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `--tech-todo`, `--sector`; mod build. Expected: ALL CHECKS PASSED, 0 warnings.
- [ ] **Step 5: Commit** `Tech: firms remember what a usual week brings`.

### Task 2: Forecast and shortage

**Files:**
- Create: `S/Tech/Todo/FirmForecast.cs`
- Test: `EconomyCheck/TechTodoForecastChecks.cs`

**Interfaces, consumes** `FirmWeek.On`; `FirmsRules.Need/Give/Build/CanLaunch`, `TeamNeedRules.BuilderEach`, `SectorRules.ProductBoost`, `InfraRules.TrainLevels`. **Produces:**
```csharp
public sealed class ForecastAsk { public Firm File; public FirmsFile Firms; public Crew Crew; public int Day, Builders, Designers; public bool Sector; }
public struct WorkAhead { public int Id; public int Finish; public int PerDay, InTimePerDay; public bool Late, Threatened; }   // Finish: -1 not within 180 days
public struct ProductAhead { public int Id; public int Next, Launch; public int PerDay; }                                      // -1 as above
public struct Shortage { public int Builders, Designers; public int Because; public int BecauseDesign; }                       // contract ids named, 0 none; 21 = "20 or more"
public sealed class Forecast { public bool Known; public readonly List<WorkAhead> Work; public readonly List<ProductAhead> Products; public Shortage Short; public WorkAhead Of(int contract); }
public static class FirmForecast { public const int Horizon = 180, CatchUp = 7, MostPeople = 20; public static Forecast Run(ForecastAsk ask); }
```
The walk: pass `d` from `Day + 1`, bringing `Week.On(d - 1, ...)`; active contracts in list order on copies (`Done` only; `Contract` and `Product` objects of the save are never written), then products by share with `FirmsRules.Build` on copies. Monthly contracts take their need each pass. `PerDay` is the average over the working days of the next 14.
Target of a project: `Due`, or `Day + CatchUp` when late, or the finish with 1000 more people if that is later. `Threatened`: not late, and `Finish` after the target or -1. Shortage: the least N from 1 to 20 for which every project meets its target, builders and designers searched apart (branding by designers, all else by builders).

- [ ] **Step 1: Failing checks:**
  - `TodoForecastLate`: day 212 (a Tuesday), one website of 240 points with 149 done, due 210, a week of 9 points Monday to Friday by 1 builder: `Finish == 227`, `Late`, `Short.Builders == 2`, `Because` its id.
  - `TodoForecastPool`: three contracts in one pool, run against the real loop (`Need`, `Give`, `Work` on copies, with the same week) day by day: equal finish days.
  - `TodoWeekend`: the same firm asked on Friday, Sunday and Monday, with `Crew` zero on the last two: same finish day and shortage.
  - `TodoWeekendRule`: a project whose due day is a Monday and with plenty of people finishes Tuesday by the rules: not `Threatened`, `Short.Builders == 0`.
  - `TodoHealthyBesideLate`: a late contract first in the list and a later one with much time: the second is not `Threatened` if its own finish is in time.
  - `TodoNoWeek`: `Known == false`, nothing threatened, shortage 0, no fault; `TodoNobody`: no people: `Finish == -1`, shortage at least 1; `TodoTwenty`: a hopeless project gives 21.
  - `TodoProductAhead`: a product at 60 % share with work to spare gets its feature on the day `FirmsRules.Build` itself gets there; a model with training off says -1; the given objects are unchanged (field by field).
- [ ] **Step 2: Run**; expected FAIL.
- [ ] **Step 3: Implement.** Stop the walk when all is finished.
- [ ] **Step 4: Run** `--tech-todo --` green; 15 contracts and 3 products under 3 ms in the check's timing line.
- [ ] **Step 5: Commit** `Tech: forecast says when work is done and how many people are short`.

### Task 3: Roles short, with the hiring under way

**Files:** Create `S/Tech/Todo/TechShort.cs`. Test: `EconomyCheck/TechTodoForecastChecks.cs`.

**Interfaces, consumes** `Forecast`, `SectorPlace`, `TeamNeedRules.Support`, `HiringFile`, `HireOffers.ToFill`, `ManagerPost`. **Produces:**
```csharp
public enum ShortRole { Builders, Designers, Support, Reliability, Security, Testers, Sellers }
public sealed class RoleShort {
    public ShortRole Role; public int Count; public string Place, Firm; public int Contract, Product;   // why: a contract's or product's id, 0 none
    public bool Harm;                      // work late or customers leaving
    public int AdUntil, Applicants, Starting, StartDay;   // the player's own hiring for it
    public string LooksName;               // the Tech manager already looking, or null
    public bool UnderWay => AdUntil > 0 || Starting >= Count && Count > 0 || LooksName != null;
    public int RoleFor(int firmKind);      // the TalentCatalogue role a new ad starts with
}
public static class TechShort { public static void Of(SectorPlace s, Forecast f, HiringFile hiring, ManagerPost post, bool managerThere, int day, List<RoleShort> into); }
```
Builders and designers from the forecast; support exact; the other four as `SectorViews.Gap` tests them, every one that applies. Accepted applicants who have not started are taken off `Count`; at 0 the entry is left out. An ad or search counts when it is open on the day, at that place, for a role of that kind. `RoleFor` uses `FirmsRules.Wanted` for builders, the existing role constants for the rest.
Without the sector (`s == null`) only the forecast's two roles and support are known.

- [ ] **Step 1: Failing checks** `TodoShortGaps` (all gaps of one firm at once, same as `SectorViews.Next` for the first), `TodoShortAccepted` (short 2, one accepted: 1; two accepted: gone), `TodoShortAd` (open ad: under way with day and applicants; ad ended: not), `TodoShortManager` (duty and at work: name; away: null), `TodoShortRoleFits` (each `RoleFor` is a role that `FirmsRules.CanDo`/`WorksFor` the firm's work).
- [ ] **Step 2: Run**, FAIL. **Step 3: Implement. Step 4: Run**, green.
- [ ] **Step 5: Commit** `Tech: which roles a firm lacks, and what is already being done`.

### Task 4: Sessions that wait, and handing one over from anywhere

**Files:** Create `S/Sessions/SessionDirector.Waiting.cs`. Modify `S/Sessions/SessionDirector.Day.cs` and `SessionGame.cs` only as needed to give the daily reminder a click; `S/Tech/TechBridges.cs` (the bridges); `S/Wiring/Wiring.SessionLinks.cs` (connect and disconnect). Test: source checks in `TechTodoChecks.cs`.

**Interfaces, produces** (in `TechBridges.cs`, game-free):
```csharp
public sealed class SessionWait { public string Place, Session, Title; public int Minutes; public bool Delegable, Delegated; public string Manager; public int DesksMissing; public bool OwnDeskMissing; }
public static Func<List<SessionWait>, bool> SessionsWaiting;        // all that are due and not blocked, at any place; false when sessions are off
public static Func<string, string, bool> HandSession;               // place, session id: hands it to the manager there for good; false with nobody there
```
The list uses `HourTurn`'s own tests (`SessionRules.Due`, `Blocked`, `SatAt`, `ManagerAt`), in the same order; a session the manager there will hold is in the list with `Delegated` and `Manager` set. `Minutes` are those of the sound choices (`SessionRules.SoundChoices`). `HandSession` writes the record as `Hand` does and gives the same notice. The reminder's click calls `TechDirector.OpenTodo()` when its first firm is a tech firm; until Task 8 it is wired to `OpenTech(TabFirms, null)`.

- [ ] **Step 1: Failing source checks** that `SessionDirector.Waiting` uses the four tests and that the bridges are cleared on disconnect.
- [ ] **Step 2: Implement; build; StandardCheck; ContractCheck.**
- [ ] **Step 3: Commit** `Tech: desk sessions can say what waits and be handed over from afar`.

### Task 5: The task list's own rules

**Files:** Create `S/Tech/Todo/TodoModel.cs`, `S/Tech/Todo/TodoRules.cs`. Test: `EconomyCheck/TechTodoListChecks.cs`.

**Interfaces, produces:**
```csharp
public enum TodoUrgency { Now = 0, Decide = 1, Later = 2, UnderWay = 3 }
public enum TodoAct { Open, Person, NewAd, Applicants, Take, Decline, Launch, GiveRise, RefuseRise, MatchRival, LetGo, TakeCounter, Desk, HandSession, Register, Internet, Rota, Schedule, BriefCrew, Bonus, Licence }
public sealed class TodoPress { public string Key; public string[] Pairs; public TodoAct Act; public int Tab, Arg; public string Place, Pick; }
public sealed class TechTask {
    public string Id;                       // stable: kind, place and subject; the table's row id
    public TodoKind Kind; public TodoUrgency Urgency; public string Place, Firm;
    public int Day = -1; public bool Ongoing;             // the last day to act, or the day it was due when Late
    public bool Late; public int Count = 1; public readonly List<string> Names;
    public ViewLine What, How, Who, About, Leave; public readonly List<ViewLine> WhoLines;
    public TodoPress Main, Other, Refuse; public int Tab; public string Pick;   // the page that belongs to it, for a notice's click
}
public sealed class TodoList { public readonly List<TechTask> Tasks; public int Handled; public readonly List<TodoFirm> Firms; public int Badge { get; } public TechTask Find(string id); public TechTask At(int tab, string pick); }
public struct TodoFirm { public string Place, Name; public int Now, Decide, Other; public ViewLine Why; }
public static class TodoRules { public const int GroupFrom = 4; public static void Finish(TodoList list, int day); public static ViewLine When(TechTask t, int day); }
```
`TodoKind` has one value for each state in the spec's table. `Finish` groups (from 4 of a kind at one place; promotion, burnout and applicants always; rival offer and late contract never), sorts (urgency, late first, then day with none last, then firm, then id), fills `Firms`. A group keeps the earliest day, up to six names, `Id` of kind and place, and a button that opens the place they are dealt with.

- [ ] **Step 1: Failing checks** `TodoOrder`, `TodoGroups` (3 raises stay 3 rows, 4 become 1 with count 4 and the earliest day; 7 rival offers stay 7; 1 promotion is a group row), `TodoBadge` (Now and Decide only), `TodoWhen` (late 2, today, tomorrow, in 5, ongoing, when you like), `TodoDoneGoes` (ids stay the same between two builds; the one done is gone and `Find` gives null).
- [ ] **Step 2: Run**, FAIL. **Step 3: Implement. Step 4: Run**, green. **Step 5: Commit** `Tech: rules of the to do list`.

### Task 6: Tasks of contracts, products, roles and meetings

**Files:** Create `S/Tech/Todo/TodoWorld.cs`, `TodoWork.cs` (contracts, products, studio), `TodoMeetings.cs` (sessions, roles). Modify `S/Tech/Studio/StudioFile.cs`, `StudioStore.cs` (`GameDev.BonusAsked`, last field of `g`). Locale keys. Test: `TechTodoListChecks.cs`.

**Interfaces, produces:**
```csharp
public sealed class TodoWorld {            // filled by the director; game-free
    public int Day; public FirmsFile Firms; public StudioFile Studio; public HiringFile Hiring;
    public readonly List<TodoPlace> Places;                 // a firm: SectorPlace, Crew, Forecast, List<RoleShort>, Idle and its words, ManagerPost, ManagerName, ManagerAway (a key) or null
    public readonly List<SessionWait> Sessions; public readonly List<TodoPerson> People; public VentureFile Venture; public InfraFile Infra; /* and what Task 7 needs */
    public IStudioFormat Format;
}
public static class TodoWork { public static void Add(TodoWorld w, TodoList into); }
public static class TodoMeetings { public static void Add(TodoWorld w, TodoList into); }
```
States, tests and actions: the spec's table "What is a task" and its appendix. Pairs of state and session (one row): offer and tender with `SectorRules.DeskPitch` and `DeskClientPitch`; milestone, concept, playtest with the studio's; the rest in Task 7. Urgency of the sector's sessions: outage, incident, power spike Now; scope, revision Decide; others Later. `StudioAct.Bonus` sets `BonusAsked` too.

- [ ] **Step 1: Failing checks**, one for each state of these areas, each on the border day on and off; plus `TodoOneCause` (nobody can work: one row for it, the late contract names it), `TodoOfferAndPitch` (one row, both buttons; handled when the manager there takes the pitch before the last day), `TodoUnderWay` (open ad: role row and late contract grey, not in the badge), `TodoDesksMissing`, `TodoBonusAnswered`, `TodoWorkTexts` (every key used exists in the three locales and its names are all given).
- [ ] **Step 2: Run**, FAIL. **Step 3: Implement with the texts. Step 4: Run** `--tech-todo`, `--sector`, StandardCheck. **Step 5: Commit** `Tech: contracts, products, roles and meetings on the to do list`.

### Task 7: Tasks of people, hiring, money, startups and data centres

**Files:** Create `S/Tech/Todo/TodoPeople.cs`, `TodoMoney.cs` (money, sale, startups), `TodoInfra.cs`. Locale keys. Test: `EconomyCheck/TechTodoMoreChecks.cs`.

**Interfaces, produces** `TodoPeople.Add`, `TodoMoney.Add`, `TodoInfra.Add` (same shape), and the game-free inputs `TodoPerson { Profile File; string Name; int Main; bool NoDesk, NoShift; }` and fields on `TodoWorld` for what these files need.
Pairs: board question, bake-off, offer to buy, roadshow with their sessions; centre down with its review. The person's raise is handled under the same test as `ManagerHandles` (give it the facts, keep the rule in one place by a game-free helper both call).

- [ ] **Step 1: Failing checks**, one for each state, border day on and off; `TodoManagerAway` (duty given and at work: counted in `Handled`; sick, on notice, gone: a row whose Who line says why); `TodoAgreeLimit` (a raise over the manager's limit is a row); `TodoMoreTexts`.
- [ ] **Step 2: Run**, FAIL. **Step 3: Implement. Step 4: Run** green. **Step 5: Commit** `Tech: people, money and data centres on the to do list`.

### Task 8: The To do tab

**Files:** Create `S/Tech/TechDirector.Todo.cs` (fills `TodoWorld`, keeps the list, does the presses), `S/Tech/Todo/TechApp.Todo.cs` (table and box), `S/Tech/Todo/TodoColumns.cs`, `S/Core/GameUi/InfoBox.Links.cs`. Modify `S/Tech/Firms/TechApp.cs` (row of tabs, opening), `S/Tech/TechDirector.FirmsApp.cs` (`TechBadge`, `TellTech`), `TechDirector.FirmPage.cs` untouched. Locale keys.

**Interfaces, produces:**
```csharp
public const int TabTodo = 6;                               // TechDirector: after TabInfra; first in the row
internal TodoList Todo(); internal void OpenTodo(string task = null); internal bool DoTodo(TodoPress p);
internal Forecast ForecastOf(FirmPlace firm); internal IReadOnlyList<RoleShort> ShortAt(string place);   // the same build, for Tasks 9 to 12
public TMP_Text EntryLink(string title, string figure, string detail, CellTone tone, Action click);      // InfoBox: an Entry that can be pressed
```
- `TechApp`: a fixed order `{6,0,1,2,3,4,5}` turns a place in the row into a tab and back for `TabLabels`, `Tabs` and `_shell.ShowTab`; `_tab` keeps the tab's number. `Want` accepts 0 to 6 and clears `_page`. `Opened()` without a wish: `TabTodo`, nothing picked.
- With the RLO interface on, `OpenTech` hands it `TabFirms` for `TabTodo`; `S/Ui` stays as it is.
- The list is built when the tab is drawn and something changed (`Revision`, the people's and hiring's changes, day, hour), and once each morning for the badge. With `Verbose`: one line with the time and PASS or SLOW at 10 ms.
- Each source (`TodoWork.Add` and so on) runs guarded: a fault is logged once a session and gives no rows.
- `TellTech`'s click: `Todo().At(tab, pick)` found: `OpenTodo(id)`, else as today. The session reminder of Task 4 is rewired to `OpenTodo()`.
- The picked row is kept by `Id`; if it is gone, the box shows the overview.
- Pressable entries are cleaned when a part is used again, as `Header` does with its link.
- The tab's label: "To do (5)".

- [ ] **Step 1: Failing source checks** (as `TechUiRuleChecks` does): no tab number changed; `TabTodo` first in the row and nowhere else special; every `TodoAct` handled in `DoTodo`; each `TodoKind` reachable; game-read members go through the existing readers.
- [ ] **Step 2: Implement. Step 3:** mod build 0 warnings, `--tech-todo`, StandardCheck, ContractCheck, CatalogueCheck. **Step 4: Commit** `Tech: opens on a to do list over all firms`.

### Task 9: Contract page and table

**Files:** Create `S/Tech/Todo/WorkPage.cs` (game-free: the page as data, checked offline), `S/Tech/Todo/TechApp.Work.cs`. Modify `TechApp.Pages.cs` (`WriteContracts`: rows; `WriteContract` is called for the second page only), `TechColumns.cs` (`Contracts`). Locale keys. Test: `EconomyCheck/TechTodoPageChecks.cs`.

**Interfaces, produces** `public sealed class OverPage { Title, Subtitle, Chip, List<OverCard> Cards, TodoPress Main, Other, Refuse }`, `OverCard { TitleKey, List<OverPart> Parts }`, `OverPart` (a row, a bar with share 0 to 1000, a line, a pressable entry), and `internal void DrawOver(InfoBox box, OverPage page)` in `TechApp.Work.cs`, used by Tasks 10 and 11 as well; `public static OverPage WorkPage.Of(...)`.

- [ ] **Step 1: Failing checks**: late, on time, threatened, managed, offer, tender, bid, done, nobody can work, week not known: chip, tones, Due and Expected, needs line and main button as the spec's "Contract" says; texts in three locales.
- [ ] **Step 2: Run**, FAIL. **Step 3: Implement**; columns Client, Work, Firm, Progress, Due, Expected, Needs, Value; filter and pinned offers stay; second page is today's with a Back button. A tender's bid choices stand on the first page.
- [ ] **Step 4: Run** all of Task 8's checks. **Step 5: Commit** `Tech: contract page says when it is done and who is short`.

### Task 10: Product page and table

**Files:** Create `S/Tech/Todo/ProductPage.cs`, extend `TechApp.Work.cs`. Modify `TechApp.Pages.cs` (`WriteProducts` rows; `WriteProduct` as second page "Settings"), `TechColumns.cs`. Locale, tests in `TechTodoPageChecks.cs`.

**Interfaces, produces** `public static OverPage ProductPage.Of(...)`.

- [ ] **Step 1: Failing checks**: building, ready, on sale, moving segment, withdrawn, model waiting for training, training off, nobody building, support and testers short or covered, sector off.
- [ ] **Step 2: FAIL. Step 3: Implement**; columns Product, Firm, Stage, Next step, Expected, Needs, Customers, A month; a studio game opens its own page as today. **Step 4: checks. Step 5: Commit** `Tech: product page shows next step, needs and market at a glance`.

### Task 11: Firm page and table

**Files:** Create `S/Tech/Todo/FirmOverview.cs`, `S/Tech/Todo/TechApp.Firm.cs`. Modify `TechApp.Pages.cs` (`WriteFirms` rows; `WriteFirm` as second page "Details"), `TechColumns.cs`. Locale, tests.

**Interfaces, produces** `public static OverPage FirmOverview.Of(...)`; consumes `TodoList`, `Forecast`, `RoleShort`.

- [ ] **Step 1: Failing checks**: tasks of the firm, at most five, pressing one leads to it; team lines only for roles the kind uses; contracts, products and points left over add up to the usual day; the sentence about one team; new firm without people; fine firm.
- [ ] **Step 2: FAIL. Step 3: Implement**; columns Firm, Kind, State, To do, Short of, People, Contracts, Products, 30 days. The page of the RLO path to the first firm stays when nothing is picked. **Step 4: checks** plus `--sector --segment --tech-points`. **Step 5: Commit** `Tech: firm page with its tasks, team and where the work goes`.

### Task 12: Open Roles

**Files:** Create `S/Tech/People/RolesApp.Overview.cs`. Modify `RolesApp.Team.cs` (`WriteTeam`: rows and what stands with nothing picked; `WriteFile`: the waiting card on top, headings), `RolesApp.cs` (`WantAd`), `RolesApp.Hiring.cs` (`WriteNewAd`: the reason line), `RolesColumns.cs`, `TechDirector.Todo.cs`. Locale, tests in `TechTodoPageChecks.cs`.

**Interfaces, produces** `internal void OpenAdFor(RoleShort s)` on the director: Open Roles, Jobs tab, a new ad with role, place and level `TalentCatalogue.Mid` (clamped to the role's levels) and the reason line; `TodoAct.NewAd` uses it.
Overview: Missing now, Waiting for you, The team; buttons Pay, Change roles, Managers, each opening today's `WriteRaiseAll`, `WriteMoveRoles`, `WriteManagers` as a page with Back. The raise and the move still reach whom the table shows. Table: Name, Role, Level, Skill, Business, Mood, State; waiting people pinned, earliest day first; the two filters keep their indices, as the raise reads them.

- [ ] **Step 1: Failing checks**: the missing list equals the tasks' shortages; order of waiting people; ad filled in and clamped; every page that existed is still reachable (source check for the three methods and the file's two further pages).
- [ ] **Step 2: FAIL. Step 3: Implement. Step 4: checks** plus `--tech-staff --techstaff29`. **Step 5: Commit** `Tech: Open Roles starts with who is missing and who waits`.

### Task 13: Planner

**Files:** Create `S/Wiring/TechPlanLinks.cs`. Modify the Wiring start list as the other `*Links.cs` are connected. Locale. Test: source check.

An `IPlannerSource` with `Id` "techfirms": the open tasks with a `Day` in the asked span, category work, text of `What` and firm; `Available` only while the tech sector runs; a press opens `OpenTodo(id)` if an entry can carry one (as the neighbours do). Its id is not added to `PlannerDays.Ids`, so the calendar does not show things twice.

- [ ] **Step 1: Failing check** (source registered, removed on disconnect, id not in the calendar's list). **Step 2: Implement. Step 3: checks. Step 4: Commit** `Tech: deadlines show in the Planner`.

### Task 14: Docs and the whole check

- [ ] **Step 1:** `docs/features/tech-firms.md` (To do, forecast, shortage, pages, known gaps), `tech-hiring.md`, `desk-sessions.md` (handing over from Tech), `planner.md`, `S/Tech/README.md`, top-level README; the in-game Guide pages where they name moved places.
- [ ] **Step 2:** mod build 0 warnings; StandardCheck, ContractCheck, CatalogueCheck; `--tech-todo --sector --segment --tech-points --tech-staff --techstaff29 --techplan29 --ai-training` each; the full EconomyCheck once, compared with the 13 failures known from before.
- [ ] **Step 3: Commit** `Tech: wrote up the to do list and the new pages`.

After it: whole-branch review on the most capable model, fixes, then the owner's word for install, merge and push.
