# Tech: what to do, when, how and with whom (design)

Mockup the owner approved (open in a browser, click through its five pages): `2026-12-14-tech-overview-mockup.html`, beside this file. Names and figures in it are invented. Where this text and the mockup differ, this text holds.

## Why
Owner (2026-12-14): likes the concept of the tech firms, but the use is badly solved. "Was mir hier vor allem fehlt ist transparenz was, wann, wie, mit wem zu tun ist." A desk meeting being due, or the roles a project needs, stands somewhere small in a text; all of it feels unfinished and clunky. Wanted: like an end-user product, "klare Linien, klare Anweisungen, die Infos die man BRAUCHT auf einen Blick, den Rest verfügbar wenn man es braucht".

What the code does today:
- `SectorViews.Next` computes one next step a firm (the first that applies), shown only on that firm's page. Nothing shows all firms together.
- About fifty states can wait for the player, spread over ten pages of two apps and the office desk. Some are silent: a data register entry that has run out, a project that will be late, an ad that ended with nobody.
- The figures there are (`FirmsRules.Need/Give`, `TeamNeedRules` for support and testers, `FirmsRules.Wait`) are written as sentences, one under the other. Builders have no need of their own in the rules: a product takes what is left.

Success: with three firms and fifteen contracts the owner opens Tech and sees in one list what needs them, by when, how and by whom, and gets to each by one button. On a contract, product or firm the first screen answers: where does it stand, when is it done, what is short.

## Goals, in the order they are built
1. **To do**, a new first tab of Tech: every open task over all tech firms, startups and data centres.
2. **Detail pages**: contract, product and firm get one shared form; everything else one press further.
3. **Open Roles** opens on what is missing and what waits; pay, changing roles and managers get pages of their own.
4. **Planner**: tasks with a day appear there (extra, last).

Each stage is usable by itself and leaves the game working.

## Non-goals
- No assigning people to a project and no priorities: work stays shared out as today (contracts first in list order, then products by share). No rule, price, date or chance of the simulation changes. This is display plus three small conveniences: handing over a session from Tech, a job ad filled in beforehand, and a notice's click leading to its task.
- The RLO interface (`Scripts/Ui/Tech/*`, off by default): unchanged. With it on, Tech behaves as today.
- The pages of Startups, Funding, Infra, competitors, a new product and a studio game, and the "whole page" (`StudioPageApp`): unchanged. Their tasks are in the list and lead there.
- No new notices and no change to when the old ones come.

## Anti-goals
- A list so long that it is another wall of text (see "Keeping it short").
- A task that cannot be acted on, that stays after it is done, or whose button does nothing.
- Anything on today's pages that can no longer be reached.
- Promising what is not known: an expected day is always "at today's pace".

## Constraints
- No refactor or split of existing files (an upstream merge must stay possible): new code in new files and partials, existing files get small hooks. New files up to about 500 lines, no line over 200 columns, comments English and short, C# 9, block namespaces, no LINQ.
- Rules are game-free and checked in EconomyCheck; drawing is thin.
- Locale: new keys at the end of `en.json`, `pt.json`, `zh-cn.json` only (UTF-8 BOM, CRLF kept), beginning `reallife_`; no en or em dashes. Short words: a table cell up to about 30 characters, a sentence in the box up to about 25 words.
- Nothing per frame. The list is built when Tech is shown or its data changes while shown, and once each game morning for the badge. Building it on a save of 3 firms, 15 contracts and 100 people stays under 10 ms; with diagnostics on, the time is logged with PASS or SLOW, as the info box does.
- Multiplayer as today: reading only, the actions are the existing director methods.
- A fault in one source of tasks drops that source's rows, is logged once, and never takes the app down.

## Approaches
1. **Tasks first, in stages** (the owner's choice): one list over everything, then the detail pages, then Open Roles. The biggest gain comes first and every stage stands alone. Cost: for a while new and old pages stand side by side.
2. Detail pages first: cleaner pages, but the owner must still go looking for what is due.
3. A cockpit app of its own instead of a tab: free in its form, but a third app beside Tech and Open Roles when there are too many places already.

Inside 1, the tasks are a game-free list built from the state that exists, not stored and not derived from notices: a stored list could disagree with the state after a load.

---

## Stage 1: the To do tab

### The tab
- First in the row: `To do`, then Firms, Products, Contracts, Startups, Funding, Infra. The number of tasks of the first two urgencies stands in the label, "To do (5)"; none at 0.
- Opening Tech from the phone always shows To do with nothing picked. Opened for something specific (a notice, the calendar, another app's button) it shows that.
- The existing tab numbers (0 to 5) keep their meaning, as notices, calendar and the RLO interface use them. To do gets a new number, 6, and only its place in the row is first.
- The phone badge of Tech counts the same: harm and decisions.

### The table
Columns: **What | Firm | When | What to do | Who**. One filter: All / Now / To decide / When you can. Sorted by urgency, then day, then firm. The player can sort by any column as in the other tables.
- *When*: "2 days late" (red), "Today" and "Tomorrow" (orange), "In 5 days", "Ongoing" (no day, costs something; orange), "When you like" (grey).
- *Firm*: the firm, startup or data centre.
- *Who*: "You, here" (a button does it), "You, at the desk", "You or {manager}", "You, at the office", "You, in Contacts".

### The box with a task picked
Title and a chip (Now red, Decide orange, Ready green, When you can grey), firm as subtitle, then three short cards: **What it is** (one or two sentences with the figures), **If you leave it** (what happens and when), **Who** (who can do it, what is missing). Below them one green button that does it or leads there, one grey button that opens the thing itself, and a red one only where the task is a yes or no. The text of the green button says what it does ("Find 1 engineer", "Take it on", "Go to the desk").

### The box with nothing picked
**Now**: how many are late or costing, wait for a decision, and can wait. **Your firms**: each with its state (Needs you red or orange, Fine green) and half a line why; pressing one opens its page. Where managers take something over: "Handled by your managers: 3". With no task: "Nothing needs you today." With no firm: the way to the first one, as the Firms tab shows it today.

### What is a task
Three urgencies: **Now** (late or costing), **Decide** (runs out on a day), **When you can**. A fourth state, **Under way**, is for a shortage the player has already acted on (see there); it stands last, in grey, and is not counted in the tab or the badge.

| Area | Now | Decide | When you can |
|---|---|---|---|
| Contracts | late; will fail or has an unhappy client (managed service under 450 of 1000; fails at 300); nobody can work (one row a firm) | offer, tender | will be late at today's pace |
| Products | support short with customers leaving; a studio's game nobody builds or its tickets unanswered | studio milestone; hit bonus | ready to launch; a firm that makes products has none; concept waits; playtest worthwhile; register entry ended or ends within 7 days |
| People | no desk or shift; somebody leaving within 7 days | rival offer (the sector's and the game's own); raise asked; the game's own complaint | promotion open; near burnout |
| Hiring | accepted hire cannot start | counter-offer; a rival bids for an applicant; applicants to see | ad ended with nobody |
| Roles | | | a role the firm lacks (what `SectorViews.Gap` names, all that apply and not only the first) |
| Meetings | outage, incident and power spike sessions | scope and revision sessions | every other session that is due and can be held, the founding steps included |
| Money | repay demand; target missed at today's revenue with 14 days or less to go; agreed sale not done; listing blocked by debt; a strike as employed boss; hand-over stuck | term sheet; investor round still open; board question; director's loan with 14 days or less; offer to buy the firm; bake-off open with room | roadshow |
| Startups | | founders ask for money; follow-on right | |
| Infra | centre without power or internet; costs unpaid; cloud licence ended | licence ends within 7 days | too few technicians; centre was down and the review is due; growth blocked |

Not tasks, because they are only news or only a chance: price war, a bid or payment still awaited, salary that could be drawn, cloud or stock listing possible, no manager named, "more designers would help". These stay on their pages.

The test, deadline, consequence and action of each state, with the code it stands in, are in the appendix. Where a state has no reachable test or action at build time, the row is left out and the gap is written in the docs page, rather than shown without a button.

### Keeping it short
- What a manager takes over is not a row, only part of the count "Handled by your managers". If that manager is off sick, on notice, gone or not at work, it is a row again, and **Who** says why ("Anna Reyes is off sick").
- More than three tasks of one kind at one firm become one row ("5 ask for a raise"), with the earliest day; its box lists up to six of them and its button opens the place where they are dealt with. Rival offers and late contracts always keep their own row.
- Promotions, burnout and applicants are always one row a firm.
- One thing, one row. Where a desk session and another state are about the same thing, only the state's row is shown, with its own urgency; the session is its second, grey button or, where the thing can only be dealt with at the desk, its green one. The pairs: offer and tender with the pitch sessions; milestone, concept and playtest with theirs; board question, bake-off, offer to buy and roadshow with theirs; centre down with its review. For an offer the green button is "Take it on" and the grey one "Pitch at the desk", with a line that a pitch can better the terms and can also lose the offer. If a manager who is at work takes that session and it falls due before the offer's last day, the offer counts as handled.
- One cause, one row: if nobody can work at a firm, its late or threatened contracts name that cause in their box and the row for the cause stands above them. A late contract does not also appear as "will be late".

### Meetings
- The row names the meeting, the minutes it takes with the sound choices, and who can hold it. A meeting the office lacks desks for is a row too: "2 workstations missing for the planning session", as today that is only seen at the desk.
- Buttons: **Go to the desk** (marks the way, as today) and, if a manager is at work and the kind can be handed over, **Hand it to {name}**. This is the same standing hand-over as at the desk; the box says so ("{name} holds it from now on, every week. You can take it back at the desk.").
- Two kinds of manager exist and stay apart. Sessions are taken by the manager of the Company app (`SessionBridges.ManagerAt`); raises and hiring by the manager named in Tech (`ManagerOf`). The Tech manager's absence has a reason (sick, on notice); for a session it is only known that nobody is at work: "Your manager is not at work."
- Sessions at businesses that are not tech firms are not listed.
- Pressing the daily reminder notice opens To do when the first meeting waiting is at a tech firm.

### Notices
A press on a Tech notice opens the task that belongs to it (same thing, same firm) in To do if there is one, otherwise the page it opens today. Open Roles' notices keep opening the person, where the buttons are.

---

## Stage 2: contract, product and firm

All three have the same form. First page: title, chip, subtitle; **Where it stands**; **What it needs**; who or what is behind it; buttons. The second page, **Details** (a product: **Settings**), is today's page whole, with a Back button, so nothing is lost.

### The forecast
A game-free rule walks the coming days at a firm in the order the real day uses: active contracts first in list order (`Need`, `Give`), the rest to products by share. It gives each contract its finish day, and each product the day of its next feature or launch. It calls the existing rules on copies and never copies their sums. It looks 180 days ahead; beyond that, or with no progress, it says "Not at this pace". It leaves out chance (scope changes, sickness, outages).

**What a day brings.** The crew of today is what the people did yesterday, so it is nothing after a day off. The forecast needs a usual week: each firm remembers, for each of the seven weekdays, the engineering, design, web and testing points of the last such day and how many builders and designers the firm had then (new fields at the end of the firm's record in the save; a save without them loads as before). A coming weekday brings its remembered points, scaled by the people there now over those there then. A weekday not yet seen brings the average of those seen, a weekend day not yet seen nothing. With no day seen yet, the pages say "Known after the first working day" and nothing is called late ahead of time or short.

**When somebody is short.** Not by the day's `Need`, which asks for everything at once from a late contract and carries a fifth of margin. The day's `Need` itself can make a project a day or two late over a weekend, whatever the staff, so people are only asked for where people help: a project's target is its due day, or the day it would be done with any number of people if that is later. A contract is *threatened* (and a task) when its forecast finish is after that target; its page shows the expected day in any case. A firm is short of N engineers (or designers) when N is the fewest more people, each bringing what one there brings on average (`TeamNeedRules.BuilderEach`), with whom every active project is done by its target; for a project already late, the due day is taken as a week from now. At most 20 are tried; beyond that it says "20 or more". The client named as the reason is the first one whose day is missed. A contract that is on time is "Covered", however much others lack.

**Products.** Builders have no need, so none is invented: the page shows the points a day a product gets, and only nobody at all building it is a shortage. Support and testers have a real need and are shown against it. "Covered" means support and testers suffice and somebody builds.

**After the player has acted.** Accepted hires who have not started take their number off the shortage. With an open ad or a search for that kind of role at that firm, the row becomes Under way: "Ad runs until day 219, 4 applicants", and its button opens the applicants or the ad in place of a second ad. The late contract itself stays in the list; while help is under way it is Under way too and says when the help starts. When the ad ends with the shortage still there, the row is back as before.

Which people a contract needs: branding designers; a website engineers, web designers helping; everything else engineers. The pages say this in those words and do not invent a split the rules do not have (the mockup's "web developers" become "engineers or web designers").

### Contract
- *Where it stands*: bar with percent and points; Due (red when past); Expected at today's pace (orange when later than due); for a managed service the client's satisfaction (a project's does not move while it runs, so it is not shown). Offer, tender and bid: value, work, last day to answer, and whether the firm could take it ("Done by about day 226" or "Short of 2 engineers"). Managed service: satisfaction as the bar, what it bills a month, until when.
- *What it needs*: the points a working day it gets and the points a working day that would be in time, as a bar; in words who is short at the firm, or "Covered" in green; if nobody can work, the reason instead.
- *Who worked on it yesterday*: up to four names with hours, as today.
- Buttons: find the people (only when short) or Take it on / Put in the bid (with its choices above, as today); Details. Decline stays red on the first page for an offer or tender, giving up a contract is on Details.

### Product
- *Where it stands*: bar to the next feature with the expected day (building: to the launch, "Feature 3 of 6"); customers; money a month; quality and bugs. A model waiting for training says so.
- *What it needs*: builders with the points a day they give it, support and testers as bars of have and need, green when covered; what the shortage does in one sentence.
- *Against the market*: features against the rivals' average, one line.
- Buttons: Launch or find people; Settings (price, marketing, share, training, segment, rename, withdraw, market in full).
- Studio games keep their own page.

### Firm
- *To do here*: up to five of its tasks; a press opens the task.
- *Team*: engineers and designers with the points of a usual working day, and "Short of 2" where contracts will not be in time; support and testers as bars of have and need. Only what the firm uses.
- *Where today's work goes*: points to contracts, points to products, points left over.
- One sentence, small: "Your people here work as one team. Contracts come first, products share the rest."
- Buttons: the most urgent step (as today's `Next`), Details, schedule.

### The tables
- **Contracts**: Client, Work, Firm, Progress (percent, or Offered, Tender, Bid in, Done), Due, Expected, Needs, Value. Satisfaction moves to the page.
- **Products**: Product, Firm, Stage, Next step, Expected, Needs, Customers, A month. Kind, features, quality and bugs move to the page.
- **Firms**: Firm, Kind, State, To do (count), Short of, People, Contracts, Products, 30 days. Points, recurring and reputation move to the page.
- Filters stay. *Needs* says "Covered" (green) or the worst gap ("2 engineers", orange or red).

---

## Stage 3: Open Roles
- **Team**, nothing picked: **Missing now** (each role short, how many, at which firm, for what; a press opens a new job ad with role, firm and a middle level filled in), **Waiting for you** (rival offers, raises, without desk or shift, applicants, each with its count; a press shows them), **The team** (people, average mood, leaving). Below: Pay, Change roles, Managers, each its own page with Back; their contents are today's.
- A press on "Waiting for you" opens the first of them, or Applicants.
- **Team table**: Name, Role, Level, Skill, Business, Mood, State. Who waits for an answer comes first, earliest day on top, and State names the day. Specialisms and burnout move to the person's page; their state "near burnout" shows in State. The filters stay.
- A person's page: what waits for an answer, with its buttons, stands at the top in its own card, then the rest as today in cards with headings in place of one run of lines.
- A job ad opened from a shortage says why at the top: "For Northside Web: 2 engineers short for Harlow & Sons."
- Jobs, Applicants, Market and Search stay as they are.

"Missing now" uses the same figures as Stage 2 and the tasks: one rule, so the three never disagree. Roles a manager with the hiring duty already looks for are shown as "{name} is looking".

---

## Stage 4: Planner
Tasks of Tech with a day appear in the Planner on that day, under work, while the tech sector runs; a press on one opens it where the Planner can open things. They are not passed on to the calendar, which has a tech source of its own. Nothing is reminded twice: the Planner's own reminders are as set by the player there.

---

## Decided by the owner
- Tasks first, in stages; showing only, no assigning and no priorities now; one pool of professionals stays, with a short text that says so.
- The mockup's five pages, and these calls: what a manager handles is not in the list; order late or costing, then decisions with a day, then the rest; recommendations only when something is really missing; notices stay and lead to the task.

## My calls (owner may correct)
- A manager who is away puts the task back in the list.
- Handing a meeting to a manager works from Tech; holding one oneself still needs the desk.
- Silent things (register entry, threatened contracts, ads that ended empty) are tasks.
- A bonus for a hit game counts as decided once a level above none is set or "No bonus" is pressed on the task (a new field at the end of the game's record in the save).
- Save: only those added fields (a firm's usual week, the bonus answer); no new save line, no version change.
- Numbers: a week for late contracts to catch up, groups from four up, 7 days for leaving and register, 14 days for target and loan, satisfaction under 450, forecast 180 days.
- Tech always opens on To do; the studio game's page stays as it is; only tech firms' meetings are listed.
- A product's old page is called Settings, a contract's and firm's Details.

## Left to the builder
Names of types and files, the exact wording, how presses on an entry in the box are drawn (the box has no pressable entry yet; a title as a link exists), how the list is kept between builds, and the order of work inside a stage.

## Checks
- EconomyCheck, new switch `--tech-todo`: every kind of task on and off at its border day; grouping; order; managers present, sick and absent; forecast against the real day's rules run forward without chance, for several contracts in one pool; over a weekend; a late contract asks for a sensible number and not everything at once; a hire taking the number down; an open ad making the row Under way; a save without the new fields; a firm with nobody; texts of every key with its values in the three languages.
- Existing: mod build without warnings, StandardCheck, ContractCheck, CatalogueCheck, `--sector --segment --tech-points --tech-staff --techstaff29 --techplan29 --ai-training`.
- In the game, by the owner: the list can only be seen there. The build is ready for that with the diagnostics line above.
- Docs: `docs/features/tech-firms.md`, `tech-hiring.md`, `desk-sessions.md`, `planner.md`, the README.

## Appendix: states, tests, actions
Paths under `Assets/Mods/RealLifeOverhaul/Scripts/`; `TD.X` is `Tech/TechDirector.X.cs`. Read from the code, not run. Line numbers as of `eccc3e453`.

**Contracts**
| State | Test | Day, then | Action |
|---|---|---|---|
| Offer | `Contract.Stage==WorkStage.Offered` | `End`; declined | `TakeContract(int)`, `DeclineContract(int)` TD.FirmsApp:273, :293; `TechClientRules.Short(w,crew)` says what it lacks |
| Tender | `Stage==Tender` | `End`; lapses | `BidTender(int,string,int)` :305 on its page |
| Nobody can work | `FirmsRules.Why(FactsOf(firm,w.Kind),false)!=Idle.None` | contracts' `Due` | `OpenInternet` :350, `OpenSchedule` :352, `OpenRota` :355 |
| Late | Active, not `Monthly`, `day>Due` | plain projects fail at `Due+(Due-Start)`, others by `TechClientRules.Project` | people, or `DropContract(int)` :321 |
| Managed service unhappy | `Monthly`, low `Satisfaction` | under 300 fails, reputation -60 (`FirmsRules.Work`) | people |

**Products**
| State | Test | Day, then | Action |
|---|---|---|---|
| Ready | `FirmsRules.CanLaunch(p)`; games `StudioRules.CanLaunch(g,day)`, not with `ReleaseDay>day` | | `Launch(int)` TD.FirmsApp:183 |
| Register entry | `day>=Firm.RegisteredUntil` | a breach goes to court, TD.Firms:704 | `Register(string)` :254 |
| Support short | `SectorPlace.SupportNeeded > Team.Support`, customers above 0 | | Open Roles |
| Milestone | `g.Milestone>=0` StudioFile:49 | `MilestoneDay`+10, held by itself TD.Studio:537 | at the desk |
| Concept, playtest | `_studio.DraftAt(place)`; `StudioRules.PlaytestWorth(g)` | | at the desk |
| Nobody builds the game; tickets | `StudioPointsAt(place)<=0` TD.Studio:726; `StudioTicketsAt` :716 over `StudioRules.Answers(crew.Support)` | reputation, TD.Studio:464 | the game's page; Open Roles |
| Hit bonus | `!BonusDone && StudioRules.Hit(g)`, no level set and not answered (new field); the action alone only sets `g.Bonus` TD.StudioDesk:307 | launch + 90 days, morale falls TD.Studio:615 | `StudioAct.Bonus` |

**People and hiring**
| State | Test | Day, then | Action |
|---|---|---|---|
| Raise | `Profile.RaiseAsk>0`; a manager answers: `ManagerHandles` TD.Manager:260 (private) | `AskEnd`; as refused TD.People:630 | `GiveRise(string,int)` TD.People:833, `RefuseRise(string)` TD.Roles:146 |
| Rival offer | `TalentRules.OfferOpen(p,day)`; a manager, or the setting that matches by itself | `PoachDay`; hands in notice TD.People:669 | `AnswerRival(string,bool)` TD.Roles:283 |
| The game's own offer or complaint | `Profile.GameOffer`, `Gripe>0` TalentModel:55 | the game's | the game's message in Contacts |
| Promotion, leaving, burnout | `TalentRules.CanPromote`; `NoticeEnd>0`; `FirmManagerRules.WearingThin` :248 | | `Promote(string)` TD.Roles:157; the person's page |
| No desk or shift | `RolesApp.SeatOf`, `SeatWaiting` TD.Seating:356 (both private) | | `OpenRota`, `OpenSchedule`, or the office |
| Applicants | `Stage<=Interviewed && Live` HiringModel:71; ads in `ManagerPost.Ads` with `DutyHire` are the manager's | `Day`+21 | their page |
| Rival bids; counter-offer | `HireOffers.Competing(a,day)` :53; `Stage==Countered` | `RivalLapse`; `OfferDay`+3 | `MakeOffer(int,int)` TD.Hiring:669, `TakeCounter(int)` :685 |
| Hire cannot start | Accepted and `day>=Start` | 3 tries, TD.Hiring:300 | a free place on the payroll |
| Ad ended empty | `!ad.Open(day)`, `Came==0`, `HireOffers.ToFill>0` | | a new ad |

**Meetings**
Due: `SessionRules.Due(last,day,EveryDays)` and `def.Blocked(ask)==null` as in `SessionDirector.HourTurn`; desks missing: `SessionRules.Missing`; manager: `rec.Delegated && def.Delegable` with `SessionBridges.ManagerAt`. `SectorPlaceOf` (TD.SectorDesk:542) knows the 14 sector kinds of a firm; there is no list over all kinds and no hand-over by place (`Hand` works on the office one stands in): both are new. Days: outage 3, spike `SpikeUntil`. Founding steps: `GtmBlocked(f.Stage,place)==null` TD.FoundDesk:16 with `FoundedFirm.Counts`, not delegable. The way to the desk: `SectorDo(SectorAct.Desk,...)` TD.SectorDesk:657.

**Money, startups**
| State | Test | Day, then | Action |
|---|---|---|---|
| Term sheet | `Cap.Sheets.Count>0` | `Lapse` | `TakeSheet(string,int)` TD.Deals:263 |
| Round open | `RaiseUntil>0 && NextVc(c,day)>=0` TD.Venture:348, meetings left | `RaiseUntil` | `MeetVc(string)` TD.Deals:200 |
| Board question | `Acc.Step==StepAsked` | `AskDay`+7; a demand | `AnswerBoard(string,int)` TD.Money:627 |
| Repay demand | `Step==StepDemand` | `StepDay`+14; removed from the firm | `Repay(string)` :654 |
| Director's loan | `Acc.Loan>0` | `LoanDay`+`LoanDays` | `RepayLoan(string)` :711 |
| Target | `FirmMrr(place)<TargetMrr` | `TargetDay`; TD.Venture:377 | the firm's page |
| Bake-off | `BakeFor(place)!=null` TD.BakeOff:112, `Entries.Count` under 4 and not entered | `Closes` | `EnterBake(string,int)` :173 |
| Offer to buy | `_exits.Exit(place,false).Offers.Count>0` | `Lapse` | TD.Exits:322, :497, :511 on its page |
| Agreed sale | `FirmExit.Agreed!=null` | `Agreed.Lapse` | leave the building; TD.ExitAgreed:228 |
| Roadshow; listing blocked | `Stage==ListStage.Bankers`; `ExitStockRules.ListBlocked(c)!=0` | ; `PriceDay` | `ExitRoadshow(string,int)` :620; `Repay` |
| Strike; hand-over stuck | `ContractOf(place).Strikes>0` TD.SaleTerms:102; `!Open && !Handed`, `ExitBridges.WhyNotHand(place)` | second strike dismisses; tried daily | Funding tab |
| Founders ask; follow-on | `Startup.Ask!=null`; `VentureRules.FollowOnOpen(s,day)` :559 | `Ask.Lapse`; `RoundDay`+`ProRataDays` | the startup's page |

**Infra**
| State | Test | Then | Action |
|---|---|---|---|
| No power or internet | `!d.Power || !d.Net` | down every day, InfraRules:188 | `OpenInternet`, Utilities |
| Costs unpaid | `_infra.Owed>0` | crews leave, TD.Infra:329 | Infra tab |
| Cloud licence | `Cloud.Open`, `LicenceUntil` | sells nothing, TD.Infra:514 | `RenewLicence()` :817 |
| Technicians | under `InfraRules.TechniciansNeeded(d)` :182 | more outages | `BriefCrew(string)` TD.Roles:69 |
| Growth blocked | `InfraLimits.Fit(d,gpu,mbps,out binding)==0` :45 | | the centre's page |

`ProRataDays` is 5. Not verified when this was written: the game's own complaint deadline (the row says no day).
