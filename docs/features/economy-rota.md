# Economy: the staff rota planner

## In a sentence

The **Rota** tab of the Company app: for every place the player runs it shows the game's own customer forecast by the hour, the opening hours that pay for their staff, and writes a week's rota at the press of a button.

## Where the code is

- Folder: [`Scripts/Economy/Company`](../../Assets/Mods/RealLifeOverhaul/Scripts/Economy/Company/) (`Rota*.cs`, `CompanyDirector.Rota.cs`, `CompanyApp.Rota.cs`). The files are listed in the code block below.
- Read first: `RotaSolver.cs` and `RotaLadder.cs`.

## How it talks to other features

- It reads the game's own staff, opening hours and order history, and nothing of the mod's is counted twice; see [What is read](#what-is-read-and-why-nothing-of-the-mods-is-counted-twice).
- It keeps nothing in a save.

A tab of the Company app, "Rota" (`Scripts/Economy/Company/Rota*.cs`, `CompanyDirector.Rota.cs`, `CompanyApp.Rota.cs`; option "Staff rota planner", id `economy_rota`, under "Real Life Overhaul: Running a business", on by default).
For every place the player runs it shows the game's own customer forecast for each hour of the week, the opening hours that pay for their staff, the people those hours take against the people there are, and it writes a week's rota when the player presses a button.

It keeps nothing in a save and has no Harmony patch.

```
Economy/Company/        the first eight are game-free and compiled by EconomyCheck
  RotaModel               the planner's numbers (the game's limits among them) and its plain data: problem, plan, demand
  RotaSolver              the rota itself: limits and goals, the start, placing an hour, a demand met or not
  RotaSolver.Shifts       whole-week stations, shifts for those with a least number of hours or days, shifts by value
  RotaSolver.Improve      the improving pass under a fixed budget of moves, and the rating of a rota
  RotaSolver.Table        a plan's shift lengths: back to back shifts from the first open hour, each to one person who can take it whole
  RotaShiftRules          the shortest and longest shift and no gaps of a plan: the rule put right, a run of hours cut into shifts
  RotaPickRules           who stands where by skill (a second skill only for what nobody covers by a main one) and the kinds of station a plan fills
  RotaShop                one business as the arithmetic sees it: stations, customers by the hour, worth, wages
  RotaOutlook             what the planner advises for a business and what each choice comes to in a week
  RotaAdvisor             an hour's crew, the hours worth opening, what each hour at each station is worth, a week in
                          money, the people a week takes; .Steps runs it a few steps a frame
  RotaLedger              what a fill may touch in a week that is there, what putting the week back restores, the stamp
  RotaGame                the places, what a business was worked out from, names; everything from the game is here
  RotaGame.Read           one business into plain numbers: stations, skills, the week it keeps, customers, worth, fees
  RotaGame.Skills         a station's profession in its business (RotaSkillRules): a group's name, a hire's wage, who stands there
  RotaGame.Demands        the game's rota demands, each asked of the demand itself
  RotaGame.Write          the rota and hours written, the week as it was kept and put back, as RotaLedger decides
  CompanyDirector.Rota    the list of places, the sheet kept, the player's choices; .RotaJobs the jobs that work a
                          business out a few steps a frame; .RotaFill the buttons and writes; .RotaTests the tests
  CompanyApp.Rota         the tab: the places; .RotaPlans one business's plans; .RotaWeek one plan's week and a day
  RotaGuide               the Guide page's figures, from RotaModel
```

## What the game already had, and what was therefore built

The game has a schedule screen and, with an HR manager at a headquarters, an auto fill (`ScheduleAutoFiller`, Google OR-Tools on a worker thread) that puts the employees of a business on its stations for the hours it is open and keeps their demands.
It is left as it is.
It does not say which hours are worth opening, how many customers will come, how many people that takes or which stations are worth staffing.

Those are what was built, with a rota of the mod's own making (no OR-Tools: the mod references nothing new).

## How each kind of place is planned

| Place | Forecast | Hours | Rota |
| --- | --- | --- | --- |
| A shop of any type on a retail building, a gym, a hairdresser, a nightclub, a casino, a cinema, a theatre | the game's calculator for it (`CustomerEntriesCalculatorFactory`): `GetCustomersByHour` for each of 168 hours | advised | service stations by the customers each adds, support stations while open, cleaning by the dirt |
| An office that takes customers (a law firm, an agency) | the game's office calculator without its cap at the desks staffed now | advised | one customer a staffed desk an hour, as `OfficeBusinessSimulator` serves them |
| A factory, or any type the game sends no customers | none | the hours it keeps | every work station every open hour, cleaning by the stations at work |
| A tech firm: the sector's own types, and the game's web development agency and graphic designer while the tech sector runs | none (the game's two still get their walk-in customers) | the hours it keeps | as a factory: its people work the sector's contracts and products in their shifts' hours, so none of them is surplus; the game's two keep a shop's manager tasks, and the page says why (`RotaGame.TechWork.cs`, `Wiring.RotaTechLinks.cs`; before 2026-12-15 the game's two were planned for their walk-ins alone, and a design studio's designers came out surplus). The desks take the skills the sector seats there (`SeatRules.DeskOf`): at the web agency customer service besides programmers, so its IT support and customer success people are rostered (before 2026-12-20 the game's list of programmers alone left them at 0 hours, surplus; seen in the game on 20 Dec 2026) |
| A headquarters | none | the game's office hours (its screen refuses to change them) | one person a desk for the whole week, the game's own rule there |
| A warehouse | none | none | none: the page says the game gives its drivers their vehicles |

A place with no assignable station, or with nobody assigned, says so in a sentence.
A business the game's figures cannot be read for is left out for the session with one line in Player.log, and its page says so.

## What is read, and why nothing of the mod's is counted twice

- **Customers**: `GetInitialCustomers` and `GetCustomersByHour`, which hold capacity, the promotion figure and the type's day and hour factors.
  The city's economy, a campaign, overtime and a strike of the mod's change customers by writing that promotion figure (`BusinessGame.Footfall`, through `Wiring/CompanyLinks`), so the game's figure already has them for today and they are not added again.

  A weekday on which a campaign, overtime, a strike or one of business pressure's issues will have ended or begun is asked of the game's calculator with the promotion figure the mod will have written by then.

  That figure comes from `BusinessCatalogue.Written`, the one function `BusinessGame.Footfall` writes with (the issue's change and the ambient one each inside their own bounds, the result a promotion of 0 to 100), so a business already at 100 is forecast no gain from a campaign.
  The figure stands in the business's record only for the length of the asking (`RotaGame.ReadCustomers`); `CompanyDirector.RotaDays` works it out.

- **What a customer brings**: the business's `orderHistory` of the last 7 days (revenue, wholesale cost, customers); with fewer than 20 customers on it, the products on sale at their prices by the arithmetic of `CustomerEntriesCalculatorRetail`.
  The page says which.
- **Stations**: `BuildingRegistration.GetAssignableItems`; what one serves an hour by `ItemHelper.GetItemsSortedByCapacity` (the rule of `RetailBusinessSimulator.GetMaxCustomerCapacityThisHour`).
  A station that lacks one of its furniture requirements is passed over, as the game's simulation passes over it.
  A station the owner keeps by its name (`RotaSeatRules`: the last word is Seat, or a word begins with "reserv"; the game's own name of a workstation, `ItemInstance.alias`, given on the Schedule page) is no station either. A shift there counts as one at a station gone, so a fill takes it out and places the person elsewhere, and the page names the desk. The game's own auto fill does not know of it.
- **Skills**: a station's profession is the game's own (`BusinessEmployeeGenerator.CalculateNeededSkillForce`, `RotaSkillRules`): the first of the item's `suitableSkills` the business type hires for (`employeePrimarySkills`), else the first its building type needs (`requiredBuildingSkills`), else none and the station is not planned; an office desk is a Graphic Designer's at a graphic designer's and a Travel Agent's at a travel agency, never a Lawyer's. A hire is named and priced by it everywhere. Who may stand there (`RotaSkillRules.Counts`): at a business the game's office simulator runs (`BusinessType.simulator` is `OfficeBusinessSimulator`), only the item's skills of the same stage, the business type's where the item lists one, else the building type's (a lawyer or a customer service hand at a designer's takes no desk, as the office counts primary skills only). Anywhere else (shops, services, the mod's own types without a simulator) any of the item's skills the business staffs, primary or building, as the game's retail simulator, service rating and schedule take any of the item's skills (a shop station listing customer service and cleaning takes either; a lawyer still takes none); how well by skill and satisfaction.
- **Demands**: `HoursWorkingPerWeek` and `WorksOnItem` by their public members; `DaysWorkingPerWeek`, `FreeOnDays`, `HasNoShiftBetweenHours` and `NoSpecificShift` by asking the demand's own `Fulfilled` or `AcceptsWorkStation` about an employee who is nobody with a made-up week.
  No private member of the game is read.
- **Fees**: the cinema's and the theatre's licensing fee for a day it opens.
  **Cleaning**: the game's dirt figures, spot by spot ("The floor spot by spot" below).

## The rota (`RotaSolver`)

Never broken: a skill for the station, one place at a time, a shift of at most 12 hours, a day of at most 14, one person for the week at a headquarters desk.
Wanted, in this order: the most value covered, the most demands met (weighed 2, 3 and 5 as `JobDemand.Impact`), the lowest wages, few and long shifts.

Demands that set an upper end are limits; a least number of hours, a number of days and a station asked for are goals.
If hours stay uncovered, demands that are not of high priority stop being limits (the game's own `skipOptional` step) and give way only where that covers an hour; those of high priority never do.

Two starts are made and the better kept; the improving pass counts its moves against a fixed budget, so the same business always gets the same rota.

## What is written, and how it is undone

Only on the player's button, after the game's own confirm dialogue where a rota is written over or hours change: `ScheduleDay.workShifts`, and with "Use these hours and fill the rota" `isOpen` and `openingHourSlots`.
BizMan's **Fill the gaps** (the kit) writes, of the planner's rota for the day shown, the hours nobody works yet and leaves every shift placed as it is. It fills from `RotaSheet.Shown`: the week just written, else the rota for the hours kept (`Ladder.Fill`, what Fill the rota writes). Until 2026-12-17 it was handed the week as it stood or nothing, so it never found an hour to fill.
`RotaLedger` decides, and is checked offline:

- **Left alone**: every shift of somebody the planner did not read (a delivery driver), and everybody who is "fixed": whoever holds a headquarters desk, and whoever has a shift at a station that was not read (one that lacks a furniture requirement).
  A fill only ever fills desks that are empty.
- **Taken out**: every other shift of the people it read.
  **Written**: the plan's shifts, none for a station that is not in the building at that moment, none for somebody not assigned there at that moment, none on a closed day.
- **Afterwards** what the game does after its own auto fill (`ScheduleAutoFiller.ApplyResult`, `ScheduleAutoFillerHelper.OnCompleted`) and when its schedule screen closes (`BizManSchedule.OnDisable`), with two things left out on purpose: the game's `UpdateHQPlans` is never called, and `UnAssignWork` with the "idle" task is taken only for somebody who had a shift and has none now and who holds no headquarters plan.

  The game has no call that gives a headhunter's, a logistics manager's or a purchasing agent's plan back, so the planner never takes one.

- **Put back**: each write keeps the week just before it (each day's switch, its opening hours, every shift) and whom it took shifts from or gave shifts (`RotaUndo.Touched`), up to eight a business; put back steps back one write.
  Only the shifts of those the write touched are taken and restored, where the person still works there and the station still stands; everybody else (left as they were, hired since, drivers) keeps today's shifts and is never sent idle by it.
  Until 2026-12-17 put back took every shift of everybody there, and a fill over a manager's week kept no week of its own.
  As a fill changes no plan, that is everything a fill changed; the "idle" task of somebody who has a shift again is closed by the game.
  A fault in the middle of a write switches the planner off for the session and puts the week kept back at once, with the same notice, so nothing half written stays.
- **Never from a stale reading**: what was worked out carries a stamp of everything it was worked out from (every assignable item by id and whether it lacks a requirement, prices, hours, shifts, everybody assigned with wage, skills and demands (not satisfaction, which moves every game hour: with it in the stamp a large business never finished and a confirmed fill was refused; the day in the stamp reads it afresh, since 2026-12-17), and the raises agreed in the Company app).
  The stamp is compared again in the frame that writes; a business that changed is read again, and after three such readings nothing is written and the player is told.
  What the player confirmed is written only while the business is as it was when they were asked; one that changed since (the day turned, its customers moved) is not written, and the notice asks for the button again.
  A fill that ends with nothing written says so, in the log and in that notice.
- **Never in part**: a business with more than 64 stations (one bit each in the solver) or 120 employees is refused with a sentence; nothing of it is read in part and nothing of its rota is touched. A tech firm that large still has its new hires seated, a desk at a time, by the Tech part's seat rule ([New hires](staffing.md#new-hires-a-role-and-a-seat)).
  The game's building size data is asset data and is not in the decompiled code, so the largest business the game allows is not known here.
- **The late opening permit**: while licences are on and the business holds no permit, hours from 22:00 and before 05:00 are barred from the advice, so "Use these hours" can never put it in breach.
  The page says what the permit would add (hours and money), and says so when the business opens late without one as it stands.

## Shift lengths of a plan (`RotaShiftRules.cs`, `RotaSolver.Table.cs`)

A plan (the kit's Edit page) can set the shortest shift, the longest shift (0 for none; the game's twelve hour cap stands over both) and **No gaps**. Set both to one length for exact shifts: 8 hours is three shifts a day at a station, 12 hours two. With none of the three set the planner works as before. The rule is saved with the plan in a part of its own, `^s:place|id,least,most,gaps`, after the plans' parts; an older version of the mod skips a part it does not know and reads the plans as they were.

With any of the three set, the week is laid out as a table (`RotaSolver.Table.cs`): each day at each station is cut once into shifts, then the shifts are given out whole.
- **The hours cut.** `RotaShiftRules.Lanes` (called at the end of `RotaAdvisor.Grid` and of the ladder's `Lay`) writes the hours each station may be worked (`RotaProblem.Open`: open, nobody left alone at it; none for a headquarters desk, nor for cleaning where a cleaning service cleans; a cleaning station also in the hours the ladder wants cleaned outside the opening hours of a day the business opens, never lifted by no gaps). **With no gaps** all of those hours are cut and all are wanted (each lifted to at least the worth of a support hour), so every station, cleaning ones too, is staffed from the first open hour to the last, whatever the customers ask for at that hour. **Without no gaps** the planner's own wanted hours are cut, each run widened into the open hours beside it (the later side first) until the rule can cut it (`RotaShiftRules.Cover`), so a wanted hour never becomes a shift shorter than the shortest where the open hours allow a longer one.
- **The cut** (`RotaShiftRules.Split`): a run the rule can cut is cut into as few shifts as the longest allows, as equal as the hours go (exact lengths: that length each time). A run it cannot (open hours that do not divide by an exact length, or fewer than the shortest) is cut into shifts of the longest with the rest as the day's last, shorter shift. That remainder is kept on purpose: an open hour with nobody at a station turns customers away and raises the game's missing employee alert. The page says it and its length ("the shortest is 4 h"); a range such as 6 to 8 hours gives equal shifts instead.
- **The giving out**: day by day in the order of the week, each shift to one person who can take all of it by every limit (goals first, then somebody not yet at work that day, then the least worked in the week so that the load shares out, then whoever stood there the day before, then the lower wage). Nobody is given part of a shift. A pass relaxed as the game's own second step lets demands of low and medium priority give way. Where shifts are left, a second start puts, at each set of stations the same people can stand at, as many of the shifts worth least as the first start left to the end of each pass (the last station first where they are worth the same), so the hours left fall at night or at the least needed station rather than on Sunday; it is kept unless it covers less. The ladder's fit does not slide or join the shifts afterwards.
- **What is said**: the plan page (the kit) and the old interface's rota box give the hours left uncovered, name the first three runs of them (day, hours, station) and the shorter last shift where there is one; the notice after a fill says how many.
- Five stations open all week need 840 hours: 21 people at 40 hours fill them with 105 shifts of 8 hours and no gap. Twelve hour shifts hold three a person at 40 hours, so 63 of 70 are covered and 84 hours are told as uncovered.
- **Hours a week.** Whole shifts have no fit to keep each person inside the hours a week they ask for, so every week counts those outside them (`RotaRung.Out`, in `Evaluate` since 2026-12-17; before, only the week as it is did). A week with any is not one to write: three cashiers who ask for 20 to 30 hours on one till open 9 to 5 with 8 hour shifts get 16, 24 and 16, and the plan says so instead of "Use this plan" writing it.
- Until 1.0.41 the cut was made of the hours the customers wanted only: a 24 hour gym's third trainer station and its cleaning stations started at 05:00, ran 12 hours and left a 4 or 7 hour piece, and a station the customers did not need had no shift at all.
- Rivals do not plan a rota through this planner; there is nothing for them to use it on.

## Main skill, and the kinds of station a plan fills (`RotaPickRules.cs`)

The game hires a shop assistant with cleaning as a second skill (the skills bundle: `ba:skill_customerservice` has `secondarySkill` `ba:skill_cleaning`, 5 to 20; `RecruitmentHelper.GenerateCandidate`), and a hairstylist with customer service. Its own auto fill places people by their main skill only (`SchedulePartitioner`: `skillsRequired.Contains(employee.GetPrimarySkill())`), while its schedule lets the player put anybody at a station of any skill they have (`BusinessHelper`: `Array.Exists(suitableSkills, employee.HasSkill)`).
- Up to 1.0.42 the planner counted any skill a station takes (`RotaGame.HowWell`) as equal, and gave out shifts by goals, then the least worked first. So with cleaners free, a shop assistant with fewer hours took the cleaning shift, at a cleaning skill of 5 to 20, and the cleaning hours were worked out from that low skill too.
- Now the read marks a station somebody can stand at only by a second skill (`RotaProblem.Side`). The solver places everybody by their main skill first, in every pass, and only then, where hours are still wanted, lets a second skill cover them (the side stage: the table's shifts or the lanes again, at both levels). The fit never gives hours by a second skill, the advice counts each person under their main skill's group, and the cleaning rates and a station's wage are read from those of the trade. With nobody of the trade there, a second skill covers as before.
- Cleaning outside the opening hours (see below) follows the same rule: the fit, a cleaner's room (`RotaFit.Room`, `Held` in `RotaLadder.Left.cs`) and the ladder's cleaners count only those who clean by their main skill, so a shop with no cleaner by trade plans no hours outside the opening hours and the ladder advises hiring one. The solver's side stage may still put somebody who cleans by a second skill on such an hour the ladder chose, where no cleaner by trade can take it: an hour nobody else covers, which is what the side stage is for. A kept cleaning station is left out of the ladder's cleaning hours (`RotaLadder.Kept`).
- A plan's Edit page (the kit) has **Main skill only**: nobody stands anywhere by a second skill (`RotaPickRules.Put` clears those pairs), so the ladder advises hiring a cleaner instead.
- The same page has **Stations to fill**, a switch for each kind of station (the rota's groups by their key, `RotaSheet.GroupKeys`: a cleaning station's is `ba:skill_cleaning`, a service station's its capacity name, a desk's `desk`). The kinds the business had at its last read are kept for the page (`CompanyDirector.RotaKindsOf`); the last kind filled cannot be switched off, and once every kind is on again the plan names none, so a kind added later is filled. A plan that names no kind the business has fills them all.
- A kept station (`RotaProblem.Keep`): its shifts are not taken out by the write (`RotaLedger.Removes` with the plan's kinds, `RotaGame.Write` and `HasRota`), nobody is placed there (`Can` cleared), and it is wanted at no hour (`RotaShiftRules.Lanes`, the last step of the worth). Somebody with a shift there who also works at a filled kind keeps the kept shift; those hours are taken at the station, and busy and counted in their day, days and week (`RotaProblem.Held`, from `RotaLedger.Lay`; the solver's `Hold` and the fit's count), so nobody is double booked or put over their hours. Their shifts at filled kinds are planned again. The undo puts the whole week back as before.
- Saved with the plan in a part of its own, `^k:place|id,main,kind/kind;...`, for the plans that set either; an older version skips the part and reads the plans as they were. The old interface's rota box says both for the plan in use.
- Rivals do not plan a rota through this planner; there is nothing for them to use it on.

## The ladder of plans (`RotaLadder.cs`, `RotaLadder.Steps.cs`, `RotaLadder.Week.cs`, `RotaLadder.Clean.cs`, `RotaLadder.Left.cs`, `RotaLadder.Hires.cs`, `RotaLadder.Crew.cs`, `RotaLadder.CleanNeed.cs`, `RotaLadder.Dirt.cs`, `RotaLadder.DirtJudge.cs`)

The Rota page of a business no longer shows two extremes ("with the staff", "with all it takes").
It shows a ladder, every rung a set of opening hours with a rota, all valued the same way (`RotaLadder.Evaluate`):

| Rung | What it is |
| --- | --- |
| As it is | the hours and the rota the business has |
| Best with the people you have | the better of: the week as it is; the hours kept with a new rota; those hours less the ones nobody can keep the smallest crew for; the hours worth opening, cut to what the people can keep. It never keeps an hour open in which nobody can sell (see "No hour without a crew" below). Within that, never worse than the week as it is, unless it keeps more people within the hours they ask for, or the week as it is keeps hours with nobody at a till, which come first: the advice and the confirm dialogue then say how much a week less it is worth, and which of the two is why |
| Hire 1, Hire 2, ... | one more person as the player hires (`RotaHireModel`, since 2026-12-17): the middle skill and the middle hours a week of those taken on in the group in the last 90 days, else of the group's staff, at the going wage for that skill (`StaffRules.Going` of the game's wage formula for the station's skill); a group with nobody keeps the old guess (skill 50, any hours up to 40). Where the gap the rung before leaves in the group (the cleaning the dirt needs left undone, guard hours nobody mans, paying hours uncovered) is smaller than the least hours the player's hires ask, the person is part time, up to the gap (`RotaLadder.PartTime`, `RotaRung.HirePart`; the page says "1 Cleaner part time for 4 h", the overview "Cleaner, part time"). For the group of stations where that adds most (up to three groups are tried). Kept only if it adds at least 5 per cent of the week before and at least 50.00 a week. The ladder ends at the first hire that does not, and at four hires |

**No hour without a crew** (`RotaLadder.Crew.cs`, since 2026-12-08). Where the ladder advises hours (a business with customers), every rung above "As it is" opens only hours in which the smallest selling crew is there: at least one till, counter or bar staffed, the condition under which the game sells at all (`RotaAdvisor.Crewed`, `RetailBusinessSimulator.ProcessCustomer`), so `Sum.Hours == Sum.Manned`.
- A candidate week that keeps such an hour always loses to one that does not (`Better`: the rule first, then the people within their range, then what the week comes to). The mode (staff first or lean) is still chosen on the hours kept now, without the rule (`Ahead`).
- A cut week (the hours kept less the unmanned ones, the hours worth opening, each hire) is cut again after each rota until no such hour is left: each round closes at least one hour, and hours closed stay closed when the advised blocks are laid again (so an hour one round left without a crew does not come back when a later round frees somebody for it). The blocks are laid again for three rounds at most; after that a round only closes the hours still without a crew, and where nobody at all stands in them they are closed in the week as it was made, without another round. Over the generated ladders that takes at most four times the steps of the ladder without the rule, and about 1.3 times in all.
- Closing wins over the least hours people ask for: whoever the closed hours leave short is left out with no hours, as always, and named with the reason "Closed" (`RotaClash.Closed`: the hours the week began with held their least, those left do not). "Closed" is only for somebody who cannot stand at a selling station (a cleaner, a guard), so could not have kept those hours open; anybody else the closing leaves short is given the reason measured on the hours the week began with ("Hours", with the room of those hours, or "Shared"). The staff overview counts them as surplus.
- Cleaners keep their least hours where the day still opens: the ladder may plan cleaning in any hour of a day the business opens, before opening and after closing (see "Cleaning outside the opening hours" below), so a cleaner is left out with "Closed" only where the hours left on the open days cannot hold their least. A day the plan closes entirely has no cleaning (the game cleans only on a day that opens).
- A plan worth less than the week as it is says why: where the week as it is keeps uncrewed hours, the plan opens fewer hours and keeps no more people within their range, a least or a most (`RotaLadder.ClosesWork`; so a place whose hours are not advised never gets this text), it is worth less because it closes those hours and the work done in them (`reallife_rota_advice_best_closed`, `reallife_rota_confirm_plan_closed`); otherwise because more people get their hours, as before. An advised hire's week worth less than the week as it is says "less", never a negative "more" (`reallife_rota_advice_hire_less`).
- The paying hours closed stay uncovered (`RotaRung.Uncovered`), so hires are still tried for them and the overview's Short counts them; a hire that pays opens them again in its rung.
- "As it is" and "Fill the rota" (the hours kept) are unchanged by the rule (Fill may clean outside the opening hours, below); only "Use this plan" changes opening hours, after its dialogue. Fixed-hours places, factories, warehouses and the headquarters are not advised hours and are untouched.
- Shorter opening hours have no other effect in the game: the customers of an hour depend on the hour and the day only (`CustomerEntriesCalculator.GetCustomersByHour`), customer satisfaction has no opening-hours part, and the game's empty-station alert comes only from open hours (`BusinessHelper`), so closing uncrewed hours removes alerts rather than adding any.
- A ladder that kept the rule already is the very ladder it was. A best week can now come to less than the week as it is: GM Foods IV's cleaners who ask for 45 hours were given them by keeping 57 hours open with nobody at the till; now those hours close, and the two cleaners keep their 45 hours with cleaning before opening and after closing (until cleaning outside the opening hours they were left out and named, and the first cashier hired gave them their hours back).

**The best week settles** (`RotaLadder.Settle.cs`, since 2026-12-15, owner). Where "Use this plan" on "Best with the people you have" was applied, the page worked out again could find yet another better plan, twice more in the owner's game with the game paused (34 of 400 generated businesses). Two reasons: the mode (staff first or lean) is chosen on the hours kept now, which are the plan's own once it is applied; and the steps that cut unmanned hours and extend hours for somebody left out start from the hours kept, so the plan's hours gave them another start. So once the best week is found, the ladder makes it again from its own hours, in rounds of three at most, a round only while the one before found a better week:
- the best week's hours with a new rota, in its mode and, where the mode is Auto and matters, in the other one;
- where those hours are advised and some have nobody manning them, those hours less the unmanned ones, in both modes;
- where somebody is left out for a reason other than service, those hours extended for them (`Extend` from the best week's hours), in both modes.

Each is kept only where it is better by the usual order (`Better`); a week kept in the other mode makes that mode the one advised. The advised hours are also tried in the other mode right after the advised week (`SeqAdvisedOther`). Applying the best week now finds no better one: 0 of 800 generated businesses, 0 of 199 with a cleaning floor known (`RotaSettleChecks.cs`). It costs some 16 to 18 per cent more steps.

**The best week made settles also where the week as it is stays ahead** (`RotaLadder.Runner.cs`, since 2026-12-18, owner's report from Apex Electronics IC). Somebody gone leaves their shifts empty in the rota as it is, and everybody else keeps theirs and their hours. That beat every week made afresh, whose first tries leave somebody short of their least hours, and settling only ever started from a week made. So the empty guard hours stood, a guard was advised for them, the one hired made an old guard surplus (better without), and letting them go brought the advice back. Now, where the week as it is is the best and leaves guard hours empty or cleaning undone (`GuardGap`, `CleanLeft`), the best of the weeks made settles in its place by the same rounds, and the week as it is comes back unless the settled week is better by the usual order. Elsewhere nothing changes: where the rota is the best week written, no step more.

The planner has no chance in it: the same sheet gives the same ladder on fresh objects or on the director's shared ones, two or three times in a row and after a job cut off half way (120 generated businesses). What moves a plan from one day to the next is what it reads: one more customer in one hour of the forecast changes the advice for 40 of 300 generated businesses.

**Advice that holds** (`RotaHold.cs`, `CompanyDirector.RotaHold.cs`, since 2026-12-15, owner; design `docs/superpowers/specs/2026-12-15-rota-smoothing-design.md`). Small changes in what the planner reads move its advice, so a person advised today could be named as one the business does better without two days later. The planner now remembers, per business, what it advised and wrote, and leans towards one person too many:
- **Nobody hired lately is named to go.** Whoever the game says was hired in the last 14 days (`EmployeeInstance.dayHired`, `RotaWorker.Fresh`, `RotaHold.FreshDays`) is never named by "Better without" (`MayGo`) nor tried for a stand-in (Replace).
- **A hire advised stays advised.** The hires of the recommended rung that paid in full are noted with the day and the staff then. For 7 days (`RotaHold.HoldDays`) each of the first so many hires needs only half of what a hire must add (`RotaShop.HireHold`, `Hired`); one taken on since takes one off. A rung that passes only by the half is `RotaRung.Held`, and the self-check line names it "held". Holding never lengthens itself: only advice that pays in full renews the note.
- **A rota just written is not undone at once.** For 7 days after a rota was written (by the player or a manager), the overview shows a better plan only where it adds twice what it must (`StaffSurvey.Hurdle`, `RotaHold.HurdleTimes`). The page itself still shows every plan as before.
- The memory is its own save line, `reallife:economy_rota_hold` ("v=1^hireDay,hires,staff,wrote:place"), goes with a business that moves, and leaves out what is past its days; a line of another version is kept as it is and nothing is held.

**Which groups a hire is tried for.** First those the advisor's head count says are short (`RotaRole.Hire`: station hours over each person's most hours).
That count takes everybody at their most hours and misses the days and times they will not work: four till people of 30 hours "cover" 105 hours even when their wishes keep only 50 of them.
So the groups whose paying hours the current best week leaves with nobody are tried as well, the most hours first (a tie to the lower group), up to three groups in all (`RotaLadder.Hires.cs`, `AddGaps`).
A paying hour is a station hour worth having in the hours worth opening (`RotaAdvisor.Grid` over `RotaOutlook.Best`).
Cleaning, where the ladder picks its hours by what they bring, is counted day by day from the hours the week itself picked for what they bring, less the cleaning hours staffed that day: a cleaner who never comes at weekends leaves those hours uncovered, while hours laid on only for the cleaners' least hours, or that the cleaning would not pay for, are not.
Each best and hire rung keeps those hours by group (`RotaRung.Uncovered`).
Where gap groups are in the round and the candidate that keeps most people in their hours adds too little, the best candidate of the round that adds enough is taken instead, whichever group either is: no group's paying hire is lost to another's that does not pay.
"No further hire is advised" (`RotaEnd.Covered`) therefore means that no group is short by the head count and no paying hour is left uncovered; where one more person would not pay for the hours left, the page says so with what one more would add (`RotaEnd.TooLittle` or `RotaEnd.Stock`), and where one more would bring nothing or less it says what they would cost a week over what they bring (`reallife_rota_stop_loses`).
The Company app's Rota overview counts the heads short of full cover from the same hours: each group's uncovered hours in the best week with the people there are, 40 a head, rounded up, and never fewer than the hires the ladder advises for the group (`StaffSurvey.ShortOf`).

**Security every open hour** (owner 2026-12-12). A support station whose profession in the business is the security guard's (`ba:skill_securityguard`, the security locker) is a guard's station (`RotaShop.GroupGuard`, set in `RotaGame.Read.cs`).
- **Its worth.** In every open hour it is worth one less than the cheapest first station of a selling group (`RotaAdvisor.Grid`; at least `ValueSupport + 1`, and all the hour's customers where no station limits them; `ValueWork + 1` where nobody walks in). So the solver mans it before cleaning, other support stations and the extra tills that bring less, and a guard short of hours takes the busiest hours; somebody who can work a till and the locker stays at the till, so the smallest selling crew is never taken off for it. The hours worth opening, the no-gap rule (`Crewed` counts only the selling crew) and the theft and break-in figures are unchanged: an hour with no guard stays open.
- **Its hires.** A guard's group with hours nobody mans in the last rung is tried first in a hire round (`NextHire`), within the three groups. Where no candidate adds what a rung must, one whose person to hire works and that leaves fewer guard station hours empty than the rung before, both counted in the advised hours whatever a rung keeps open (`GuardGap`: the fewest, then the better week), is advised anyway (`Guarding`, `Hired`; `RotaRung.ForGuard`), at most `HiresMost` in all. The self-check line lets such a hire add too little and names it "for security". The plans table's gain cell reads "For security" for it, the plan's page says why, and a best or hire rung whose guard stations still stand empty says for how many hours a week (`reallife_rota_sum_guard_gap`, yellow). The overview's heads short already count those hours.
- A support station that is not a guard's is as before: least worth, hired for only where it pays.

**Cleaning as much as the dirt needs** (owner 2026-12-12, as for security; `RotaLadder.CleanNeed.cs`). The need is each open day's cleaning hours the advisor already counted from the dirt: what that day's customers dirty (the crew where none come), times the thousandths of a cleaner's hour one dirtying takes, rounded up (`DirtNeed`, the same count as `RotaAdvisor.Grid`). None where the business has no cleaning station, its building needs no cleaning, or a cleaning service cleans it.
- **The week.** A week that picks its cleaning hours by what they bring (above) cleans at least that much each day: after the moves that pay, the day's hours beside its cleaning, then the busier, inside the opening hours (`CleanToNeed`), before the cleaners' own least hours. Those hours count as wanted, so the uncovered hours and the overview's Short see them where nobody can clean.
- **Which week is best.** After the hours rule for people (nobody outside their range, fewer left without hours) and before what a week comes to, the week leaving less of the need undone wins (`Ahead`, `CleanLeft`). The need is counted once, over the advised hours, so a week closing hours is not cleaner for it. So a cleaner the rota as it is gives no hours is put to it although it costs more than it brings, and nobody is hired for that.
- **Its hires.** Where the last rung leaves some of the need undone, a cleaner's group is tried next in a hire round, after the guards' (`CleanFirst`). Where no candidate adds what a rung must, nor one for security, one whose person to hire works and that leaves less undone than the rung before (the least, then the better week) is advised all the same (`RotaRung.ForClean`): the plans table says "For cleaning" in its gain column, and the self-check line lets it add too little and says "for cleaning".
- **What it says.** Each rung counts the hours of its own week the need leaves undone (`RotaRung.CleanShort` of `CleanNeed`). The summary of the business's page and of each plan has a Cleaning row before Plan: green "Keeps up with the dirt: 14 h a week", or yellow "7 of the 14 h a week the dirt needs left undone", and a note for a hire advised for it alone (`RotaCleanRow`). The staff overview says yellow "Cleaning short: 7 h" where the rota as it is leaves some undone (below).

The count above works with the mean dirt of a customer and cleaners all alike; it stays only for a business whose floor could not be read spot by spot, and where nobody walks in.

**The floor spot by spot** (owner 2026-12-13; `RotaDirt.cs`, `RotaGame.Dirt.cs`, `RotaLadder.Dirt.cs`, `RotaLadder.DirtJudge.cs`). By the mean dirt two of the owner's shops were filthy, and one failed its fire inspection, while their rota read as fine. The mean hides three things: the spots by the tills and the shelves that sell take most of the dirt, and what shows counts twice; a poor or unhappy cleaner takes off far less an hour; and one shift a day leaves a long evening dirty.
- **The reading.** `ReadDirt` gives each customer the items they use: the shelves of what the business sold in the last seven days (`itemSales`; until it has sold, what customers ask for at its prices), a till, a share of a toilet and a sink, a basket, or a seat and a bin. What each adds to its spots is the game's own arithmetic. `RotaDirt` keeps the spots as at most twelve kinds that dirty about as fast and runs a week of 168 hours with them, customers first and then cleaning, until the week repeats. Over 60 random floors that is never more than 5 points from running every spot. A fault in the reading falls back on the mean dirt and is logged once.
- **The target.** No open hour under 90 (`RotaDirt.Least`; the owner's figure, 75 at first, what a health inspection passes at); the week is laid for 94 (`Aim`), as customers come by chance. Of 92 to 95, 94 left no open hour under 75 in the last plan of the owner's 52 businesses, as a simulation judged them, and asked for the fewest hires of those that did.
- **The week.** The dirtiest open hour is looked for, and the run of one to four hours in the day before it that helps most an hour is added, until every hour is clean or the cleaners have no hours left. A day has at most three cleaning shifts at a station, each two hours or more, and one person may work all three. An hour outside the opening hours counts half, as the game's own auto fill would delete it. What a later run made needless is taken out again, and hours that pay for themselves are added as before.
- **Who cleans.** At a cleaning station the solver weighs how well somebody cleans (skill by satisfaction) before their wage (`RotaSolver.Price`). A finished week is judged by the people it really went to (`Judge`) and, where it stays too dirty, laid again by what they clean, at most twice. If it is still too dirty it is laid once more with those who clean by a second skill, for three quarters of the hours their own stations leave them, and last by the mean dirt, whose longer shifts sometimes find the cleaners more hours. The best of these weeks stays.
- **Best week and hires** follow the rules above, with how far the advised hours fall short of 90 in place of the hours undone. A hire for cleaning alone must lift the floor by at least `CleanWorth`.
- **What it says.** The Cleaning row reads green "Stays at 92 % or cleaner while open", or yellow "Under 90 % in 12 open hours a week, down to 61 %", red where the lowest is under 55, at which a fire inspection fails too. The staff overview says "Too dirty: 12 h a week", and the log line gives both figures.
- **Not foreseen**: customers who buy quite other things than last week, a cleaner who stays away, and a floor dirtier than the week leaves it when the rota starts. Over the 151 generated shops with cleaning the best weeks leave 11497 open hours too dirty against 12853 by the mean dirt, and none is more than five hours worse.

**Replace** (`RotaLadder.Replace.cs`, since 2026-12-09). After the last rung the ladder tries to answer "whom to replace": for a few people whose own wishes cost the business, the week without them and with one person of their group in their place, against the week they are in.
- **The calculation.** Person X is taken out of the week (no wage, no wishes, no stations) and one wish-free worker of X's home group (`Home`: the group of the first station they can stand at, so the first of two for somebody who can work two) is added exactly as the ladder computes a hire: 40 hours, the going wage, the hire's skill, the hours cut by blocks. The best week is worked out again and compared with the baseline: the recommended rung when it is a hire rung (X and its hires), else "Best with the people you have", with no hires. `Gain` is the stand-in week's net less the baseline's, in hundredths a week.
- **Threshold, as for a hire.** The gain must reach `Need` of the baseline (at least 50.00 a week at today's prices, and 5 per cent of the baseline's net), and the stand-in week must be no worse by the ladder's own rule (`NoWorse`: it keeps the no-gap rule if the baseline does, and leaves out nobody else the baseline gives hours). Below it there is no entry.
- **Candidates.** Only people with wishes that narrow where or when they work (hours least or most, days, free days, barred hours, a shift kind, a station), never somebody the planner leaves alone, such as a fixed rota (`Home` is -1), and only where the wishes cost: in a business with open hours (hours not manned, or uncovered in a group) the person's wishes cost something (`DemandCost`), or the person gets too little work (their hours are below their least, or they are left out for their hours). At most `RotaLadder.ReplaceMost` (3) are tried, the costliest first, ties by fewer hours, then by place in the list. The result is `RotaLadderResult.Swaps`, best gain first, with `SwapCount` and `SwapTried`.
- **When there are no swaps.** A business where nobody has such wishes, or where everyone is fixed, makes no extra run and its ladder is unchanged; so is a business that already has as many people as the game allows (the stand-in would be one too many, so the phase is skipped). Where the week as it is is the advised plan the baseline is the best week with the people you have, and an entry still shows only above the threshold; nothing turns red or orange for it.
- **Owner-accepted limits.** No hiring cost, no time to learn the job, and no check that the job market has such a person: the figure is what the week would be worth with that person there, not an offer.
- **Rungs, `Recommended` and the solver are untouched**; the ladder checks that pin their output stay as they were. The phase is deterministic (made in steps it is the same as made in one go).

**Better without** (`RotaLadder.LetGo.cs`, since 2026-12-13). Last the ladder looks for people the business does better without, with nobody in their place, so that the figure is there before anybody is fired and not only afterwards. It names; it never fires.
- **The calculation.** The baseline is Replace's. In every round each person's hours are emptied in the week kept and the week is valued as it then stands; for the `LetTries` (4) who cost most by that the best week is made again without them. The best of those that passes is named, counts as gone, and the next round starts, up to `LetMost` (5) people. Each gain therefore counts on those named before having left.
- **What must hold.** The week adds at least `LetLeast` (twice the least a hire must add, so 100.00 a week at today's prices) and nothing else suffers (`Unharmed`): as many open hours with somebody at work, as many hours manned, no more cleaning undone, the floor at its lowest no dirtier than before or still at 90, and where the floor is known no more lacking in all (`CleanLeft`, the measure a cleaning hire is judged by, since 2026-12-17), the guards' hours kept, nobody else left out.
- **Never named** (`MayGo`): somebody the planner leaves alone, somebody who keeps hours at a station it does not fill, and anybody of a group the plan hires somebody full for (a part-time hire fills a gap and leaves the others to be judged as they are: two cleaners of 30 hours for 14 hours of cleaning are one too many with or without the hire). People without hours in the baseline are Not needed already.
- **Result.** `RotaLadderResult.Lets` with `LetCount`, `LetTried` and `LetNeed`. Rungs, `Recommended` and `Swaps` are as without it. Over 42 shops of a save it took the ladders from 11.4 s to 19.3 s in sum, in the usual 2 ms slices.

**Filling gaps is no gain** (`RotaPast.cs`, since 2026-12-13). A rota somebody was just fired out of has shifts nobody works, and every plan looked like a gain of tens of thousands against it. `RotaPlus.Of` splits what a plan adds to the week as it is:
- `Gap` only fills shifts nobody works: up to what the full week was worth, which is the week before they left (`RotaPast.AsItIs`) or, where the rota keeps hours it does not man, the best rota for those hours (`FillSum`), whichever is more. `Gain` is the rest; the two add up to the whole.
- **The week before they left.** `RotaMemory` keeps the last finished ladder's figures of each business. When somebody is missing from the next one it notes who left and what the week as it is and the best week were worth with them. People who leave on one day share a note. It is dropped after `DaysMost` (7) days, when somebody joins and when the planner changes between staff first and lean. Nothing is saved: after a load there is nothing to compare with until the survey has seen the business once.

A week is: what the customers served leave (at the cleanliness they find, and for goods only while there are some: see "Goods" below), less wages, licensing fees, the game's hourly theft, the risk of a break-in on a night shut, and what unmet demands cost.
So a week open round the clock is shown only if every step to it pays.
An hour is worth opening when its customers pay the smallest crew that serves them and every support station (a guard) wanted beside it.

**Staff first or lean.** Staff first: every demand is a limit (the solver is given them all at the game's high priority, which never gives way), and the least hours people ask for are wanted at stations that would otherwise stand empty, as the game's own auto fill gives everybody their least hours.

Lean: only hours that pay are wanted, the solver lets demands below high priority give way to an hour, and what that costs is counted.
Left alone the planner makes the hours kept in both and takes whichever comes to more; the player's choice for a business is kept in the save under `reallife:economy_rota` (`RotaStore`, version 1; a line of another version is not read and is left untouched until a choice is made).
There is a choice only where the two differ: somebody asks for a least number of hours, or for anything below the game's high priority.

For a small shop the default comes out as staff first: losing its only cashier costs more than the hours asked for.

**Cleaning hours** beyond those the floor needs (above) are chosen one move at a time by what each adds to what the week's customers leave, less the cleaner's wage: one hour more, or a run of one to three hours more on every day (a single hour changes nothing where the floor is dirtier than one hour cleans, and on long days one hour a day may not be enough either). These moves stay inside the opening hours.
Staff first, the hours a cleaner asks for beyond those are added from closing time backwards, spread evenly over the days; where the opening hours cannot hold them, the hours outside them are added next (`RotaLadder.Clean.cs`, `CleanLeast`).

**Cleaning outside the opening hours** (since 2026-12-08). The game cleans in every hour of a day whose schedule is open (`BuildingCleanliness.SimulateCleaning` checks `ScheduleDay.isOpen` only) and pays every shift hour, so a cleaning station may be planned in any hour 0 to 24 of a day with at least one opening hour; never on a closed day and never over midnight.
- Only for the least hours: the hours by what they bring stay inside the opening hours, and the top-up takes the opening hours first, then the hours nearest the opening hours, after closing before the same distance before opening (`RotaLadder.Rank`). By the mean dirt a day's cleaning stays one shift of at most twelve hours, beside the opening hours (`CleanBlocks`); where the floor is known it is one to three, and the week may clean outside the opening hours for the floor too. Every demand (no shift between hours, days off, hours a week) is kept as before.
- After the solver, `RotaFit.Reach` looks at those hours last, only where nobody short can be given an hour inside the opening hours. A cleaner it still leaves short is tried once more from the rota before, the hours outside before the ones a colleague spares in the busy hours (`RotaFit.Clean.cs`: hours taken at midday can block the early ones), and the better try is kept. A cleaner's only hour that cannot be lengthened inside the opening hours is lengthened outside them rather than dropped (`Mend`). A cleaner with no hours yet and one hour short is never given an hour alone that nothing can lengthen (Mend would drop it); one who already has hours may take such an hour on a new day to reach their least, and Mend keeps it. Outside the opening hours a day stays below 14 hours of work.
- `RotaFit.Room` counts every hour of an open day for a cleaning station, so a cleaner is left out with "Hours" or "Closed" only where those cannot hold their least. "Shared" (which the staff overview counts as surplus) is said of a cleaner only where the people at their stations ask for more than the station hours the cleaner could really be given (those of the open days in the hours they work, `Held`); otherwise the fit fell short, and they are told their own room ("Hours"), not let go.
- No other station is planned outside the opening hours, and a cleaner never crews an hour: whether an hour may stay open is decided as before.
- Where cleaning already fitted inside the opening hours the ladder is the same, or its best week better (over the 1365 generated ladders of `RotaCleanOutsideChecks`: none worse, 70 of 223 best weeks that left a cleaner out keep everybody now).
- The HR manager's auto fill (`ScheduleAutoFiller`) deletes shifts outside `openingHourSlots`, so the confirm dialogues of "Use this plan" and "Fill the rota" say how many such hours a week the rota has (`reallife_rota_confirm_outside`, `RotaLadder.CleanOutside`). A manager's weekly rota (`JobManager`, [Managers](economy-managers.md)) writes the same Fill and may also clean outside the opening hours; it has no dialogue, so nothing says so there. "Fill the gaps" (`RotaLedger.GapRuns`) already offered cleaning shifts outside the opening hours of an open day and is unchanged.
- On the pages: a plan's day table lists a closed hour that still pays somebody on a shift and names who works in it ("Closed: Cleaning: Robin", `reallife_rota_hour_closed_who`); a closed hour with nobody still reads "Closed". The live Day view's hour ruler runs from the opening hours less one hour to the opening hours plus one, as before, widened to every shift a lane has that day (at most 0 to 24), so cleaning before opening or after closing is drawn whole; its open band stays the opening hours plus or minus one.
- Checks only: `RotaLadder.CleanInHours` makes the ladder as before (cleaning inside the opening hours only).

Where the mod's cleaning service cleans a business (`CompanyBridges.Cleaned`, set in `Wiring/ServicesLinks.cs` from `CleaningService.Covers`) no cleaning hour is wanted and the floor is taken to stay as it is.

**Goods** (`RotaStock.cs` and `RotaStockRun.cs`, read by `RotaGame.Stock.cs` and `RotaGame.Rounds.cs`).

In a shop of the game's retail simulators, every product sold off a shelf (and, where the business type needs paper bags, the bags at the tills) is counted one by one:

- what its shelves hold (`CargoInstance.GetMaxStockCapacity`);
- what is on site: the shelves, the stock containers and any vehicle parked there, as `ReStockingHelper.CountAvailableStock` counts them;
- the box places of the business's storage less those other goods take;
- what a customer takes of it and what a unit leaves, by the same source as what a customer is worth (the books of the last days, else the game's own arithmetic for a customer's order), at today's prices as a customer's worth is (the city's takings line), so that what a customer leaves splits into its goods without a price rise landing on what needs none;
- what the delivery contracts that repeat bring on a Monday (`DeliveryContractItem.amount`, with the weekly limit `Item.maxWholesaleOrderAmount`, which each contract line has of its own);
- what the logistics managers' delivery plans top it up to each morning (`ItemAmountTarget.targetAmount`, read as `LogisticsManagerPlan.GetPlannedDeliveries` would run it, without its side effects), and the warehouse of the plan (`RotaGame.Ware`, below); a warehouse two plans come from is counted once.
  A route counts while its manager is not being replaced; a manager off sick still counts, as a guard does: sickness lasts the day, the forecast is for the week (since 2026-12-17).

Each week of a plan is run hour by hour (`RotaStockRun`): the delivery plan at its delivery hours (below; 2 where the game runs the round), with no more than its warehouse holds (`LogisticsManagerPlanDestination.ProcessStockTarget` takes only what is there; what finds no room goes back to the warehouse), the contract at 8 on a Monday (onto the shelves, then into storage a box at a time; what finds no room goes back, as `ItemHelper.DeliverCargoToBuilding` refunds it) and the warehouse's own at the same hour, then the hour's customers buy what is there.
A delivery plan's delivery hours (`RotaStock.Round`, a bit for each hour of the day, per product; none set: 2).
Where the mod runs the route as trips (`LogisticsDirector.TripsOn` and `LogisticsGame.From(plan)`; the game's own 2:00 round is held for such a route), the goods reach the stop at the route's departures (`TripRules.Hours` of its first run, runs and gap, or the defaults) plus the drive to that stop, at least one hour and wrapped to the day.
The drive is the minutes the stop's last trip took from leaving (`LogisticsDirector.ArriveHours`, remembered per route and stop, not saved; one hour until a trip has run).
`LogisticsDirector.Departures` reads the departures without making an entry for the route.
Where the mod does not run the route (another player's stop, trips off) the round is the game's, at 2.
A product two plans bring keeps the hours of both.
The hours are in the shop's stamp, so a change of departures plans again at once.
Each arrival is a round: it tops the product up to its target from the warehouse, ends the gap before it and counts what the warehouse lacked (`Dry`), so two runs a day give a Monday afternoon run that carries the Monday 8:00 restock.
The model takes the warehouse's stock at the arrival hour while a real trip loads at departure, slightly generous for long drives; the stamp holds the departures alone, so a drive measured anew never makes a sheet stale.
Not counted: a vehicle too small for the load, a manager or driver away at a departure (the guide says so).

A plan's warehouse (`RotaGame.Ware`, the arithmetic in the game-free `RotaWarehouse`, checked by EconomyCheck's `RotaWareChecks`; the routes are gone over once for a business's read, each plan's served stops asked of the game once):
- what it holds now and what comes into it a week: its repeating Delivery Contracts, its active repeating imports (`ImportPartnership.products[].assignedWarehouse`, only with the purchasing agent there; where the game limits the item, at most the importer's weekly limit `Item.maxOrderAmountPerImporter`, nothing at a limit of 0, as `ImportPartnership.DoDeliveries`), and the mod's supply contracts' next seven days (`CompanyBridges.SupplyComing`); all of it at 8 on a Monday. Target imports (`isTarget`) then top the warehouse up to their highest amount (`RotaStock.RestockTo`), no more than their limits allow in all (`RestockCap`, the sum of each line's amount or limit): `ImportProduct.GetAmountToBuy` buys line after line the amount less the stock, so two lines of 1000 fill an empty warehouse to 1000, and a line of 5000 limited to 2000 fills 3000 to 5000 (`RotaWarehouse.Restocked`).
- shared among the stops its managed plans serve (a manager at work, within `MaxDestinations`) in proportion to their targets for the product, each stop once at its highest target: with targets of 3000 and 1000, 1200 in stock and 3000 a week come to 900 and 2250 for the one, 300 and 750 for the other. A warehouse serving one business gives it the whole. Other warehouses among the stops are counted with their targets.
- a product a route of the player's brings into the warehouse (a plan from a factory or another warehouse of the player's, its manager at work, with a served stop at this warehouse and a target for the product) is never short there (`RotaStock.Fed`): the player runs that chain, and the rota plans no factories or routes between warehouses (the guide says so).
  `Fed` is per product: a business supplied with the same product from a fed and an unfed warehouse counts their merged store as never short.
The Dry text names this business's share: what the warehouse holds and what comes into it in a week (with a target import, what an empty warehouse gets).
The share and the inflows are read again with the stock each day; they are not in the stamp.
The shelves are filled again from storage the moment they run empty (`ItemHelper.SubtractFromStock`, `RefillSingleItemWithLimit`), so what sells out is everything on site.

Without a bag nobody buys goods (`GetIdealPointOfSale`); a customer who buys takes one bag, however much the floor's dirt lowers what they buy (`ProcessPaperBag`).
The goods run two weeks, the first from what is there now, and the second is counted, so a plan comes to what it comes to week after week with the deliveries there are.

An Urgent Order is a delivery once (the contract goes back to Mondays after it, and the game lowers its amount to what is left of the week's limit), so it is not counted; neither is a contract that does not repeat, a backorder or a shortage at the wholesaler (the page says those).

A product nothing brings is not capped: it is taken to be restocked by hand, and the page says how long what is there lasts.
A shelf whose item takes nothing on a sale (`producerSettings.ResourcesRequired` off) is no limit.
With no product capped the week is valued exactly as before.

The page lists each product that runs out in the advised plan with the hour, what its customers would have spent and what would lift it (`RotaLift`), in this order, each in one short line that fits the table: room for the deliveries (`Room`); a warehouse that ran dry, meaning a round in the counted week wanted more than its warehouse held, with what it holds and what comes in a week (`Dry`); a target below the most its customers buy between two rounds, with that figure (`Target`; with the one round at 2:00 it is the busiest day counted from 2:00); a larger contract (`Order`); or, with every contract line at its wholesaler's weekly limit, another supplier (`Second`). The run records the units a round lacked (`RotaStockWeek.Dry`) and the most wanted between two rounds (`GapMost`), so a target of 3000 against a busy day of 887 never reads "a higher target" when it is the warehouse that is empty.

Where the next hire adds too little because the goods run out first, the ladder ends with that reason (`RotaEnd.Stock`).

**What is written.** "Fill the rota" writes the rota for the hours kept (the ladder's `Fill`).
"Use this plan" is on the page of the best week with the people when it differs from the week as it is; the confirm dialogue says the hours open now and after and what the plan is worth.

A rung that takes a hire is never written (`RotaLadder.Writable`, checked again by the director before the job and before the write); its page shows a button that cannot be pressed, who to hire, at what wage, and where.
Every hour a plan opens or closes is listed with its reason and what it comes to now and in the plan.

## Hours a week are compulsory, and shifts follow the customers (`RotaFit.cs`, `RotaFit.Clean.cs`)

**The range.** The game's hours demand is `Entities.Employee.JobDemands.Requirements/HoursWorkingPerWeek.cs`: `MinHours` (:20) and `MaxHours` (:22) are the two ends of a slider from 0 to 50 (:17) kept in each demand's own asset (`jobdemand_parttime`, `jobdemand_fulltime`), and `Fulfilled` (:24) asks for the assigned hours to be inside both.

The figures themselves are in the game's data, not its code, so they could not be read offline; the planner reads them from the game for every employee (`RotaGame.Demands.cs`, `Demand`) and uses whatever they are.
The game's own auto fill gives exactly the least (:98).

**The rule.** In every rota the planner makes (the one "Fill the rota" writes and every rung above the week as it is), whoever asks for hours a week works no fewer than the least and no more than the most, or is given no hours at all and is named with the reason.
It holds in staff first and in lean, for every skill.
How:

- the most: every hours demand is given to the solver at the game's high priority, which never gives way (`RotaLadder.Steps.cs`, `Build`);
- the least: the hours people ask for are wanted at their stations, the busiest hours first, also where the station would otherwise stand empty (`Lay`).
  Cleaning hours are chosen by what they bring, lengthened to the cleaners' least (outside the opening hours of an open day where those cannot hold it) and, by the mean dirt, made one shift a day around the busy hours (`CleanOne`, `CleanLeast`, `CleanBlocks`).

  After the solver, `RotaFit.Reach` gives whoever is still short an empty hour beside a shift they have (a wanted one first, then the busiest), or an hour a colleague with more than their own least can spare at an end of a shift; a cleaner last an empty cleaning hour outside the opening hours of an open day;

- whoever still has some hours but fewer than their least is left out of that week, one person at a time, and the week is made again without them (`Fitted`); nobody is ever written short.

  A rung says who it leaves without hours and why (`RotaLeft`): their own limits against the opening hours (for a cleaner every hour of a day that opens; with the hours open to them, a day's at most one shift of twelve, as only one shift is begun for them on a day), the others at the same stations (what they ask for between them against what the stations hold), the cleaning service, or the hours the plan closed because nobody can sell in them (`Closed`).
  A rung may be used (`RotaRung.Usable`, `RotaLadder.Writable`) only if nobody in it works outside their range.

**When the hours kept are too few.** The plan with the people then has one more candidate: the hours kept and more, the best paying hour beside an open one added one at a time (never an hour barred for want of a permit) until the opening hours hold the least hours of everybody who was left out (`Extend`).
Like every rung it keeps no hour without a crew: the hours it opens or keeps that nobody can sell in are closed again and the week made once more, so it helps only where the people left out can stand at a till themselves (a cashier, not a cleaner for whom no cashier is there).

Its page lists those hours as "opened so that ... gets the hours they ask for" with what they earn or cost.
Candidates are ranked first by how many people keep the rule, then by what the week comes to, so that plan may come to less than the week as it is: the page shows the difference.

"Fill the rota" on hours that cannot hold somebody says so in its dialogue with the figures and offers that plan in its place.

**Shifts follow the customers.** What an hour at a till is worth is its customers, so the busiest hours are covered first; hours given beyond need are valued by the customers of the hour.

After the solver, `RotaFit` mends shifts of a single hour (lengthened, or given up where the holder stays in range) and then moves shifts towards the customers until no move is left: a shift an hour later or earlier, an end hour of a long shift to a busier hour beside another shift of the same person, and a break that a 12 hour shift forces moved to the quietest hour.

So within a day a busier hour never has fewer people at the tills than a quieter one unless a rule forbids the move: skill, one place at a time, the 12 hour shift, the 14 hour day, the person's own demands, or whole shifts (no further piece of work on a day, none of a single hour).

## What the game does, as read from its code (decompiled `BigAmbitions`)

- **An unmanned till sells nothing (away).** `Buildings.Retail.Simulation/RetailBusinessSimulator.cs:106` (`LoadPointsOfSaleWithCustomerSatisfactionThisHour`) keeps only tills whose employee gives a customer satisfaction above nothing; `ProcessCustomer` (:229) with no till leaves every retail entry unpaid (`ProcessItemInOrder`, :296) and completes the order.
  `Helpers/BusinessHelper.cs:234` (`CreateDailyOrderHistory`) counts only orders with a paid entry as customers and revenue.

  **With the player inside** customers queue at an employee station (`CustomerJoinQueue.cs:38`) and complain where none is available; an order is only added to the day's books when it completes (`Customer.cs:383`).
  The planner therefore values an open hour without the smallest crew at no sales.
  Not verified in the running game.

- **A till's customers an hour are a hard limit, and skill does not change it.** `RetailBusinessSimulator.cs:214` (`GetMaxCustomerCapacityThisHour`) sums `Item.addedCustomersPerHour` of the manned stations of each group and takes the smallest group; customers beyond it are marked completed and lost (:176).
  Skill enters only as the order's service quality: `Entities/EmployeeInstance.cs:1037` (skill x satisfaction x 0.01).

  The forecast itself stops at what all stations serve (`registration.customerCapacity`), so the page shows the uncapped figure beside it, against what the stations manned in that hour serve ("36 come, the stations serve 20"), and what one more station would serve.

- **Satisfaction and sales.** `Helpers/BusinessHelper.cs:822` (`UpdateSatisfaction`): overall = (service + pricing + cleanliness + facility) / 4, the last three over orders with a paid entry.
  `AI.Customers.CustomerEntries/CustomerEntriesCalculator.cs:43`: what customers buy goes with (overall - 50) / 100 + 1.
  One point of cleanliness is therefore a quarter of a point of satisfaction, 1 / (4 x (50 + satisfaction)) of sales.
- **Nights.** The game's forecast gives every hour its own figure; the self-check line prints the week's customers by the hour of the day.
  Nothing in `BusinessHelper.RunHourly` (:454) charges an open hour beyond wages and, for a cinema or theatre, the day's licensing fee.

  Theft (`Helpers/BusinessSecurityHelper.cs:133`, `SimulateTheft`) follows the customers of the last hour, not the time of day: thieves a shelf = customers x 0.04 x (1 - security); under one it is the chance that one unit goes from a stocked shelf, and from one on the code takes nothing (`num2` is only set in the branch under one).
  The customers it counts are the hour's orders (`GetAmountOfCustomersThisHour`), one for each customer the game sent and took in, served or not, so the planner counts it on the forecast, which stops at what the stations serve, and not on those who would come past them.
  The security level counts guards only while they are on a shift (:82, `IsWorking`), so read as it stands it would depend on the hour the page is opened.
  The planner takes it apart by the game's own weights (guards 0.55 of it, against the protection the business's size and prices call for): theft is counted with every guard of the business at work while it is open, a break-in with none. A guard off sick counts as well: sickness lasts the day (`EmployeeHelper.RunDaily` clears `isAbsent` every morning), so the week is planned with them (since 2026-12-15; before, a guard off sick today lowered the week's security as if gone all week).
  A security sign spares an unsecured shelf 6 times in 100 (`Random.Range(0, 100) <= 5f`).

  The mod's break-ins (`Scripts/Crime/OffscreenCrimes.cs:77`, `BreakIn` :120) are rolled once a night in the small hours and only hit a shop that is shut then, so an hour open at 01:00 removes that risk.
  The planner counts the expected loss of each night shut (chance 4 per cent x the frequency option x exposure, shared among the player's shops, times a quarter of the shelves up to 2,500 and the repair, both at today's prices as the break-in takes them).

  The late opening permit bars the hours from 22:00 and before 05:00 as before.
  `HasNoShiftBetweenHours` demands are read as limits as before.

- **Cleaning.** `Buildings.BuildingTypes.Shared.Dirtiness/BuildingCleanliness.cs:35` (`ApplyDirt`): each dirtying adds 1.2 to two thirds of the spots an item touches.
  :112 (`SimulateCleaning`, hourly from `BuildingCleanlinessHelper.cs:22` on a day the business opens): every spot loses the cleaners' skill x satisfaction / 100, divided by the cleaners the floor needs.
  :64 (`GetCleanliness`) = 100 - mean dirt - mean visible dirt (five points and more), which an order carries into the satisfaction above.
  `CleaningStationController.cs` only places the cleaner in the room.
  A spot is never over 100 or under 0, and within an hour the customers come before the cleaning; `RotaDirt` follows both.

  The planner runs the week hour by hour with the mean dirt (twice, so that it starts as dirty as it ends).

- **An unmet demand.** `Entities/EmployeeInstance.cs:744` (`UpdateSatisfaction`, hourly): plus the weight of each demand met and minus that of each unmet (`JobDemand.Impact`, `Entities.Employee.JobDemands/JobDemand.cs:43`: 0.2, 0.3, 0.5), no more than 0.6 an hour; with a third or fewer met it cannot rise above 60, with two thirds or fewer above 80.
  `AI.Employees/LowSatisfactionComplaint.cs:13` and `EmployeeInstance.cs:1305`: at nothing the employee resigns at once.

  `AI.Employees/UnfulfilledDemandsComplaint.cs:19`: a complaint about an unmet demand gives 72 hours to meet it or pay a bonus (not counted: it comes at a random time).
  `Helpers/EmployeeHelper.cs:154`: more than 14 hours worked in a day gives a chance of a sick day (the solver never rosters more than 14).

  The planner counts: hours to the resignation = satisfaction x 10 / (weights unmet - weights met); the sales the person's customers leave less their wages (or their wages, if more) for the 7 days the post is taken to stand empty, spread over the weeks to the resignation; and the worse work on the way (service is skill x satisfaction).
  **The 7 days are the planner's own figure**, not the game's.
  Every unmet demand is counted, from a bit a demand that the rota's rating keeps for each person (`RotaPlan.UnmetMask`); the list of them the page tells from stops at 24, and until 2026-12-17 the cost was read from that list, so in a large business the people past it cost nothing and read "every demand met".

- **Hiring.** Candidates come from the MyEmployees app and job boards (`UI.Smartphone.Apps.MyEmployees/JobBoardCandidateGenerator.cs:22`); a signing bonus is optional (`AI.Employees.SalaryNegotiation/CandidateSalaryNegotiation.cs:70` starts it at nothing).
  The planner counts no one-off cost for a hire.
- **Stock.** `RetailBusinessSimulator.cs:296`: an entry is sold only from a shelf that holds it, and shelves are refilled from storage at the hour the last work shift of the day ends (:424).
  **Not counted**: the plans take the shelves to be full.
  A plan that sells more needs deliveries to match; the Guide says so.

## A worked example (printed by `EconomyCheck --rota-example`)

A gift shop: one till (20 customers an hour), one cleaning station.
786 customers a week (112 a day, 12 in the busiest hour, a few through the night).
A customer leaves 20.86 after the goods.
A cashier at 12.00 who asks for 20 to 30 hours, a cleaner at 9.00 who asks for 35 to 45.
Open 68 hours with the cashier rostered for 30 and the cleaner for 4.

Going wages 12.50 and 9.50; satisfaction 70, cleanliness 80; theft 0.23 a customer; a night shut 3.24.

| Rung | Open | With the cashier | Staff hours | Served of those who come | Sales | Wages | Theft | Night | Demands | Week | Gain |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| As it is | 68 | 30 | 34 | 307 of 572 | 6,209.79 | 396.00 | 131.56 | 22.68 | 36.16 | 5,623.39 | |
| Best with the people | 68 | 30 | 65 | 314 of 572 | 6,818.42 | 675.00 | 131.56 | 22.68 | 0 | 5,989.18 | 365.79 |
| Hire 1 cashier | 70 | 69 | 104 | 587 of 592 | 12,598.60 | 1,162.50 | 136.16 | 22.68 | 0 | 11,277.26 | 5,288.08 |
| Hire 2 cashiers | 109 | 108 | 143 | 725 of 726 | 15,380.07 | 1,650.00 | 166.98 | 16.20 | 0 | 13,546.89 | 2,269.63 |
| Hire 3 cashiers | 145 | 143 | 178 | 782 of 784 | 16,512.57 | 2,088.00 | 180.32 | 3.24 | 0 | 14,241.01 | 694.12 |

The best week with the people, as written: the cashier (asks 20 to 30, gets 30) stands at the till 11:00 to 14:00 on Monday and Tuesday, 10:00 to 14:00 on Wednesday and 10:00 to 15:00 from Thursday to Sunday, the 30 busiest hours of the 68.
The cleaner (asks 35 to 45, gets 35) works 10:00 to 15:00 every day, one shift around the busy hours.

In every plan everybody is inside their range.
As it is, 265 customers a week find nobody at the till in the 38 open hours without the cashier; nothing more can be sold without somebody at the till, so each further rung is a cashier of 40 hours.

The third still adds 694.12, over the 5 per cent (677.34) a rung must add, because in this example a customer or two an hour through the night leave more than a cashier's wage.
With no customers at night no plan opens those hours (checked).

**Where this contradicts the earlier figures.** The earlier page said for this shop: now 6,008.02; "with the staff" 13,021.36 at 90 hours; "with all it takes" 14,631.96 at 147 hours.
The first left out theft, the night risk, the dirty floor and the cleaner's unmet demand.

The second had the one cashier work 90 hours a week against a demand for at most 30, and counted nothing for it; the game would take 0.3 of satisfaction an hour and the cashier would resign within two weeks.

The earlier advice also gave the cleaner the fewest hours that kept up with the dirt at closing time (four to six a week), which the hour by hour run shows to be the wrong place and too few.
The third assumed four people appeared at once; the ladder shows what each one adds.

## Cost

Nothing runs per frame, per second or per hour while nothing is asked.
The list of places is read on the day event, when the app opens and after a rota is written: one walk over the save's buildings and one over its employees.
It holds up to 256 places (`CompanyCatalogue.ShopsMost`); until 2026-12-17 it held 64, and the Uptown places, which the district save puts back at the end of the game's list, were left out without a word.

A business is worked out when it is picked on the tab or a button is pressed, as a job: the game is read in one frame, then the arithmetic and the rota are made a few steps a frame, by a coroutine that exists only while a job runs: for 8 ms of each frame at most where the player waits for it (a business picked, Fill, Fill the hours), 2 ms for the overview's jobs in the background (`RotaQueue.SliceMs`, since 2026-12-15, owner). At 2 ms for all, the owner's log showed ladders of 3 to 6 s of work spread over 1,400 to 3,100 frames (GM Megaplex, Freshmart MH, Atlas Mart LH) with the processor nearly idle.

`RotaSolver.Start`/`Step` and `RotaAdvisor.Begin`/`Step` do the same steps in the same order as their one-go forms, so the result is the same (checked on 100 generated businesses).

Measured by `EconomyCheck` on the largest business it is asked to bear (40 stations, 60 employees, 7 days, 4,480 wanted hours): a rota is about 1,800 steps and 1.5 to 2 ms in all, its longest single step under 0.1 ms, the longest step of the advice under 0.1 ms; nothing is allocated once the arrays have grown.
Those are figures of the .NET runtime the checker runs on.

On a runtime eight times slower that is some seven frames of 2 ms for a rota, where one go would have held a frame for 15 ms or more.
With "Developer diagnostics" on, "Company check (rota, ...)" and "Company: rota written for ..." say the real milliseconds, the frames and the longest share of a frame.

The ladder of plans is made by the same job, after the advice: `RotaLadder.Begin`/`Step`, the same steps as its one-go `Make` (checked on the example and on the largest business).
A step is one piece of a candidate week (the worth of its hours, a day's worth of cleaning moves, one step of its rota, its valuation).

For the largest business (40 stations, 60 employees) that is about 16,000 steps and 13 ms in all on the checker's runtime, the longest step about 0.2 to 0.5 ms (the check takes the best of five runs, since one run alone can be held up by the machine); for the example shop about 2,300 steps.

Nine tenths of a ladder's time go to the cleaning moves of the floor spot by spot (`RotaLadder.Dirt.cs`, `AddStep`). Since 2026-12-15 the floor walks only the kinds of dirt that come in (`RotaDirt`, its live kinds), and a move works the week out again only from the hour it changes, stopping at the first hour after it where the floor is as in the week kept (`RotaDirt.WeekFrom`, `RotaLadder.DirtFrom.cs`): the same moves and the same ladder, a shop like Freshmart's from 199 to 84 ms on the checker's runtime.

The Replace phase adds at most three more weeks to a ladder (one per person tried, `RotaLadder.ReplaceMost`), each made in the same steps; it allocates nothing once the ladder's arrays have grown, and a business with nobody to try makes none.

A small shop's ladder makes up to some fifteen candidate rotas, so on a runtime eight times slower its page may take a second or so of frames at 8 ms each to appear; the page says the week is being worked out meanwhile.
With "Developer diagnostics" on, "Company check (rota plans, ...)" gives the ladder in short form, the customers by the hour of the day and every rate it was valued with.

## Part-timers with set hours

The option "Part-timers keep set hours" (`staff_availability`, off by default; under the company, it needs the Company feature) gives a person whose hours a week the game limits to a part-time week (its own Part-time demand, 30 hours at most) a window of days and hours (`AvailabilityRules`): a student has three weekdays from 16:00 to 22:00, a parent weekdays from 09:00 to 15:00, an early riser weekdays from 06:00 to 14:00 and a weekender Saturday and Sunday from 08:00 to 20:00. The kind and the days come from the person's id alone, so nothing is saved and every machine agrees. Professionals a tech firm seats by weeks of its own keep to the game's demands alone.
The window is shown on the hover card (and warned when the week has a shift outside it), in the schedule's picker (a chip "Off their hours" when the hour being filled is outside it, and the window under the name), on a person's page and a candidate's list of asks, and on the Company app's staff page in both interfaces. On the game's own screens (RLO interface off) the hours are written by `Core/HoursShown` through the `note` hook of `Core/WageShown`: a candidate's Schedule cell gets "Student, 3 days, 4:00 PM to 10:00 PM" after the game's words (`reallife_avail_short`), and a row of the schedule's picker for an hour outside their hours gets the game's own red demand-not-met text "Outside their set hours" (`reallife_avail_picker_off`), taken off again for an hour inside. Only the screen's copy of the row is written; the hover card is left alone. The planner is given two demands for it beside the game's, no work on the days outside and none in the hours outside, both of high priority, so the rota never plans a shift outside it, names them in its reasons and works a sheet out again when the option changes. A shift set outside it by hand is judged on the day's pass (`AvailabilityGame.Judge`): each hour outside costs the mood the rota gives a medium demand (three tenths of a point), at most ten points a day, never below business pressure's floor, nothing for the absent or those in training, and the company tells of the day's breaches once, and of a new hire's hours when they arrive. Their going rate is six per cent lower (they take less for hours that suit them), so they are not asked to be paid more for it; the game's own wage is never written. "Check part-timers' set hours" under Options > Tests tells how many of the staff keep set hours and the first one's.

## The staff overview (Company app, Rota tab)

The Rota tab's list of businesses (game look only; the RLO kit has no such columns) is an overview with the old Business, Opening hours and Staff columns, the Rota column as a status, and five more, one row a business:

| Column | Shows | Sorts by |
| --- | --- | --- |
| Rota | the status: the worst open issue in its colour, the others after " · " (below) | the colour, worst first, and within a colour the worse first (below); the grey dash last |
| Hire (worth it) | "2 · Cashier, Stocker": the ladder's hire rungs and their roles; "3+ · ..." when the ladder ended at its limit with hires (the count and a plus, not a fixed 4+); a dash when none pays. A role whose hires all come for cleaning, for security or as advised lately (not worth it in money) says so: "Cleaner (for cleaning)" (`StaffSurvey.HireFor`, since 2026-12-17) | the count, "n+" above n |
| Short | "3 Cashier, 1 Stocker": heads short of full cover by role (`StaffSurvey.ShortOf`); a dash when none | the heads summed |
| Surplus | "2: Anna, Ben": who the best week gives no hours (the page's Not needed and No hours: left out as shared, service or closed, left out for their own hours, or 0 hours without a fixed rota), then those it does better without (`Lets`); three names, then "+N"; a dash when nobody | the count |
| Replace | "Margaret Louis +$420/wk": the ladder's best swap (who, and what a full-time person of their group in their place adds a week); with more than one "Margaret Louis +$420/wk, +2" (the best, then a count of the rest); a dash when none | the best swap's gain, a dash as 0 |
| As of | the game day of the figures | the day |

The status (`StaffSurveyStatus`, game-free), worst first; the cell takes the colour of the first issue it names:

- **Red** "Uncovered hours: N": the rota as it is leaves hours unmanned (from the places' reading, so shown before the business's row is worked out too; not for a warehouse or a business the game has temporarily closed). Not shown where the business's worked-out ladder advises the week as it is (`StaffSurvey.AsItIsAdvised`, `StaffSurveyStatus.GapsMatter`): nothing could be changed for the better, so the hours are no issue and the row falls through to the others, or to green "Optimal". A row not worked out yet (or one the planner could not make) keeps the red. The same gate holds the weekly Planner alert "Open hours this week with nobody at work" back for such a business (`CompanyDirector.RotaAlerts`).
- **Orange** "Hire 2 Cashier, 1 Stocker": a hire is worth it (as "Hire (worth it)"), counted by role (its own words, `reallife_rota_st_hire_item`, not the Short column's); one "+" after the whole entry ("Hire 2 Cashier, 1 Stocker+") when the ladder ended at its limit.
- **Orange** "Surplus: N": people the best week gives no hours (as "Surplus": Not needed and No hours) and those the business does better without. Where a hire is worth it the page's summary speaks of the advised hire plan instead, so its Not needed and No hours can name people this list does not (the hire plan idles somebody the best week with your people still uses: the "replace" case).
- **Yellow** "Not on the rota: N" (since 2026-12-12): people not left as they are with no hours in the rota as it is whom the best week gives hours, such as somebody just hired (`StaffSurvey.Idle`). It comes before a better plan and sorts above any gain within yellow, so a hire whose week adds less than the better-plan threshold (a guard hired for security) no longer reads "Optimal" until the rota is filled. The business's summary lists them in a yellow row "Not on the rota yet" with their hours in the plan shown and a button each (`RotaIdleWords`).
- **Yellow** "Cleaning short: N h" (since 2026-12-12): the rota as it is leaves N of the cleaning hours the dirt needs a week undone (`StaffSurvey.CleanShort`, the as-it-is rung's `CleanShort`). It comes after people not on the rota and before a better plan; the business's summary shows the same for the advised plan.
- **Yellow** "Too dirty: N h a week" (since 2026-12-13) stands in its place where the floor is known: N open hours of the rota as it is are under 90 (`StaffSurvey.FloorKnown`).
- **Yellow** "Fill gaps: $X a week" (since 2026-12-13): the part of the best week's plus that only fills shifts nobody works (`StaffSurvey.GapLoss`), from the same threshold as a better plan. Better plan then shows only what is left over.
- **Yellow** "Better plan: +$X a week": the ladder's "Best with the people you have" adds at least max(2 % of the week as it is, $100) to the week as it is (`StaffSurveyStatus.BetterLeast`: 2 % of a loss is below $100, so a business at a loss needs $100), twice that for 7 days after a rota was written (see "Advice that holds"). The figure is the same climb that gives Hire, Short and Surplus (`RotaRung.Sum.Net` of the best and the as-it-is rung), so it costs nothing more.
- **Green** "Optimal": none of these. A best week that adds less than that threshold still reads "Optimal" here, while the business's page advises it (the ladder advises any better week) and says Fill the rota writes it: the list flags only a gain worth the trouble.
- **Grey** "–": no staff, a warehouse, a business the planner cannot plan, or no row yet (and no uncovered hours to say).

"Short" (hours where no hire pays) colours nothing and stays in its own column.
The column sorts by one key (`StaffSurveyStatus.Rank(tone, survey, gapHours)`): the colour's band (`Band`, 10^12) plus the severity within it, which never reaches the next band: red by the uncovered hours, orange by the hires (as Hire's sort, "n+" above n) times 1000 plus the surplus, yellow by the gain and the gap in hundredths, green 0. A row of an older day or staff gives its old status until the new row is made, like the other columns.
Orange and grey are new cell tones (`CellTone.Orange`, `CellTone.Grey`), painted by the game-look table (`DataCellView`: the game's orange, light grey and dark grey on a selected row); elsewhere they read as plain.

The figures come from a per-day cache (`StaffSurvey`, `CompanyDirector.Survey*.cs`), never from working a business out when the list is written.
A background rota job kind, "Survey", runs the advisor and the ladder on its own sheet in the usual 2 ms slices, one business at a time, paced by what the last read of the game cost (`StaffSurvey.Gap`), and keeps the small summary only.
It is queued after a day change, for a business whose staff changed (counted when the app opens and when the tab is shown, at every business of the employee's address) and, paced, for what is missing or stale when the list is written; a click on a business and the fills go before it and stop one under way, which starts again after them (`RotaQueue`).
While the RLO kit draws the Company app the day's pass is not started; opening the game-look Rota list still wakes it.
**Recalculate all** (since 2026-12-12), a button under the list's introduction while the overview runs and there is a business: every business is worked out again whatever was worked out today (`CompanyDirector.SurveyRecalculate`). The staff are counted anew, the sheet a business's page shows is dropped (opened again it is worked out afresh), a business the planner failed on is tried again, and every row is marked (`_surveyForced`) until its new summary or row of dashes is made. The rows keep their figures with three dots as of meanwhile; the pass still goes one business at a time with its gap, so many businesses take a while.
A warehouse (no rota) and a business with no stations have a row of dashes: they cost no read, and none of their people is listed as surplus.
A business with no row yet shows three dots in all four cells.
A row of an older day or other staff, or one being worked out, keeps its old figures and shows three dots as of, until its new row is made.
A business that keeps changing while it is worked out (three restarts) gets a row of dashes, tried again at the next opening of the app or the next day.
Within the same day other changes than the staff (a till added, other hours or wages) keep the row until the next day or until the business's own page is opened.
A row can show Hire and Surplus at once, even of one role (a cashier left out while a cashier hire pays, because the people there do not fit the hours that need cover): the pair means "replace", not "hire and fire".
With the survey off for the session (the planner off, or a fault in the survey: one `Logger.Warn` line) the four columns show a dash and As of is empty; the status shows only uncovered hours, else the grey dash.
The Replace column is read from the same ladder as the business's page (`StaffSurvey.Swaps`, `StaffSurvey.Replace.cs`; the money is the page's `RotaMoney`), so both show the same figure for the same day. The status chip and colour of a row take no issue from it.
The words are in `StaffSurveyCells` and `StaffSurveyStatus` (game-free, checked in `StaffSurveyChecks` and `StaffSurveyStatusChecks`), the cells and the status are written in `CompanyApp.RotaSurvey.cs` and the columns declared in `CompanyTables.Rota`.
Nothing is saved: the cache is rebuilt after a load.
F9 opens the overview (`KeyAction.StaffOverview`, `StaffOverviewKey`; it works without Developer diagnostics; the character report moved to Shift+F9). A fault of the key switches off only the key, never the Company app.

## The business's page: summary, people, a person (Company app, Rota tab)

The page of one business (game look; `CompanyApp.RotaPlans.cs`, `CompanyApp.RotaBrief.cs`, `CompanyApp.RotaShort.cs`, `CompanyApp.RotaLink.cs`; the game-free part in `RotaBrief`) leads its white box with a summary in the manner of BAScheduler, before Customers. It is for the advised plan; a plan's own page (a rung clicked) has the same summary for that plan, after the plan's note.

- **Missing** (the first row; what it says depends on the rung, `RotaBrief.FirstRow`): the week as it is says its uncovered hours in sum, "6 station hours nobody covers" (these are station hours: an hour with two empty tills counts two; not the list's red "Uncovered hours", which counts open hours with nobody at work at all, so the two figures can differ), in warning colour, unless the week as it is is itself the advised plan (the ladder's `Recommended` is 0 with more than one rung: the table titles it "As it is (advised)", `RotaBrief.AsItIsAdvised`, `RotaBrief.MissingWarns`): nothing does better, so the row keeps its words and figure in plain tone and a plain note under it says "No plan does better". The same rule keeps every other warning built from those hours plain on that page (the owner: what cannot really be changed is not coloured): the header chip "Uncovered hours: N" (figure kept), the plans table's Hours cell of the As it is row, the "open hours with nobody at work" line and the Rota section's covered-hours meter (`nowAdvised` in `CompanyApp.RotaPlans.cs`); the other rungs' cells keep their colour. The best week with the people you have always says "Nobody" in green: paying station hours nobody covers (`RotaRung.Uncovered`) are never listed there, because where hiring for them pays the ladder has a hire rung of its own and where it does not they are not missing. If the ladder holds a hire rung worth more a week than the best week (`RotaBrief.HirePaysMore`), a plain note under the row says "Hiring pays more: see 'Hire 1 Cashier'", by the title the rung has in the table. A hire rung reads **To hire** instead of Missing, in plain tone: the people it takes on, by job with their hours in it ("1 Cashier for 32 h"); it lists no station hours nobody covers. A profession that two station groups share is one entry, counts and hours summed (`RotaBrief.MergeByName`), as the list's Hire counts by role. `RotaRung.Uncovered` itself stays for the list's Short column.
- **Not needed**: the people the plan has no use for (`RotaBrief.NotNeeded`, the list's Surplus calls it together with `NoHours`), with their hours in the plan and their ask: "Neil Bruno: 0 h, asks 10-30 h". The first six names are buttons that open the person (below); past six a note says how many more there are, to pick from the table's rows. Otherwise "Nobody".
- **No hours**: the people the plan leaves with no hours although it wants them, because what they ask fits no open hour (left out for their own hours, `RotaBrief.NoHours`; never a fixed rota, never somebody already Not needed), with their hours in the plan against their ask and why: "Neil Bruno: 0 of 10-30 h, their hours don't fit the opening". Their short cell still reads "Too few hours open". Names are buttons as for Not needed (six, then the note). The row is there only when somebody qualifies, never as "Nobody". The list's Surplus counts them too.
- **Replace** (`CompanyApp.RotaReplace.cs`, `RotaBrief.ReplaceCount`): after No hours, only on the recommended plan (the business's own page and that plan's page; the figures are measured against it, so other plans show none). A row for each swap of the ladder, best gain first: "Margaret Louis +$420/wk: asks 10-20 h, 2 days off; a full-time Cashier in their place", the first row with the label. The gain is worded and formatted as in the overview (`reallife_rota_sv_replace`), the wishes are the people rows' own words (`RotaAsksShort`; certain shifts or stations where the wishes have no short words), and the role is the group of the person the stand-in is for (`Home`), so for somebody who can work two groups it is their home group. Where the stand-in would work no hours at all the reason reads "their hours are not needed, better left empty". The people are buttons as in the other rows, with the same cap. Plain tone: nothing is wrong with the plan. No swaps, no rows.
- **Better without** (`CompanyApp.RotaPlus.cs`, `RotaBrief.LetCount`): after Replace, on the recommended plan only. A row for each of the ladder's `Lets` with the gain and the person's hours, and a note that the business stays open as long and as clean and that the planner never lets anybody go itself. The person's box says the same, with who must have left first where the figure counts on it (`RotaLetPerson`). The RLO kit's page shows the notes too.
- **Demand** (`CompanyApp.RotaDemand.cs`, the model in the game-free `RotaOverCapacity`): after Replace and before Plan, only on the recommended plan (the business's page and that plan's page), plain tone. It says when more customers want in than the stations serve in enough of the plan's open hours, so ads add nothing then, and for an office the price that would earn most (Demand over capacity, below). No row otherwise, never "Nobody".
- **Plan**: covered of wanted station hours and what a button does with it (`RotaBrief.Does`): the week as it is is the rota you have; nothing better; Fill the rota writes it (the best week of the same hours: it is the rota Fill writes, `RotaLadder.Moded`, also when it puts somebody outside their hours, which Fill asks about first); Use this plan writes it, or writes it and changes the opening hours; no button writes it until you have hired; no button writes it. Under it the plan's whole sentence of what it needs (`RotaNeedsLine`).

Where a plan fills shifts nobody works, its plus in the table of plans reads "Fills gaps: $X a week" instead of a gain, the advice says that this is no gain over a full week and what comes on top, and for a week after somebody left a line compares the best week with the one before they left (`RotaGainWords`, `RotaGapAdvice`, `RotaPastLine`).

The business's name in the box's title is a link, underlined (`InfoBox.TitleLink`): a click opens the business's own page in the game's BizMan (`CompanyApp.OpenBizMan`, the same as the business button on the Company page; where the game refuses, the notice that it cannot). Also on the page of a warehouse or a place with no stations, and where no rota sheet could be read. A header the box uses again for another page drops the link (`InfoBox.Header`).

A person who is one of the page's swaps has the same line in their box, after the line on their hours and before their days: "Worth replacing for +$420/wk: asks 10-20 h; a full-time Cashier in their place" (`RotaReplacePerson`, found by `RotaBrief.SwapOf` for the plan the box is on; no line on other plans).

### Demand over capacity (since 2026-12-09)

The owner's ask: when a business cannot serve its busiest hours (an office where 124 customers want in and 50 desks serve), the planner says so, so that no money goes on ads that bring nothing there, and for an office it names the price that pays.

What the game does (decompiled `BigAmbitions`):

- Customers past the stations are lost. An office's forecast (`CustomerEntriesCalculatorOffice.GetCustomersByHour`) is ceil(initial x satisfaction x promotion x day and hour x district demand - 0.2), then at most the staffed desks' `addedCustomersPerHour`; a shop serves at most what its manned stations serve (`RetailBusinessSimulator.GetMaxCustomerCapacityThisHour`).
- Promotion only raises the forecast (`GetPromotionMultiplier` = base + 0.75 x promotion / 100): in an hour already over capacity it adds nothing, in an hour under it it still adds.
- An office's price (`OfficeBusinessSimulator.SimulateCurrentHour`): the first min(customers, staffed stations) entries are served, each with `priceAccceptable = citizen.IsPriceAcceptable(item, price)` and paid; takings count only entries available, acceptable and paid (`BusinessHelper.AddOrderSales`, `orderHistory.totalRevenue`). A customer who finds the price too high still takes the desk hour and pays nothing.
- Pricing satisfaction (`BusinessHelper.UpdateSatisfaction`) is acceptable entries / all entries x 100 over the completed orders of yesterday and today (`timestamp.Day >= Day - 1`); overall is the mean of service, pricing, cleanliness and facility, and customers scale with (overall - 50) / 100 + 1 (`CustomerEntriesCalculator.GetCustomerSatisfactionMultiplier`).
- Who accepts (`CitizenData.IsPriceAcceptable`, `ItemHelper.CalculateMaxAcceptablePrice`): price at most reference x rel. The reference is `GetMarketReferencePrice`, min(`DefaultMarketPrice`, `GetLowestMarketPrice` in the district), and the lowest price includes the player's own business once it has a price set (a `retailPrices` entry above 0). rel is max(class index, `CitizenHelper.averagePriceIndicesInNeighborhoods[district]`) (`CitizenHelper.MaxAcceptableRelativePrice`), the class index Working 1.20, Middle 1.40, Upper 1.70 as floats (index x 0.01f, so Working is 1.19999993), plus 0.29999998f when `ProductMarketHelper.CanNeighborhoodHaveItemDemand` and `ItemHelper.HasPlayerMonopoly` hold. So with R = min(default, the lowest price of every other seller) every price at or below R is accepted by all (the reference follows the own price down), and above R a class accepts when the price is at most R x rel of the class, compared in floats: the product often lands a hair under the round figure, and the game then refuses that cent (R $50.00 at the Working index: $59.99 is accepted, $60.00 is not). The game's own pricing manager floors to cents the same way (`PricingManagerHelper.GetHighestAcceptableCents`, `FloorToCents`).
- A customer's class (`CitizenHelper.GetRandomSocialClassInNeighborhood`): the district's three percentages (`NeighborhoodHelper.NeighborhoodsData`: `workingClassPercentage`, `middleClassPercentage`, `upperClassClassPercentage`) ordered by percentage, biggest first (ties keep Working, Middle, Upper); each in turn is picked when `Random.Range(0, 100) <= pct`, none picked gives the first. So class k comes with the product over the classes before it of (1 - q) times q of k, q = clamp(floor(pct) + 1, 0, 100) / 100, and the remainder goes to the first.

When the row shows: an open hour of the recommended plan (`rung.Open`) is over when `Wanting` is above what the stations serve with all of them staffed (`RotaServes`, the box's "stations serve" figure); the row shows from max(1, ceil(open hours / 4)) such hours: "Over capacity in 30 of 60 open hours (busiest 124, stations serve 50): ads add nothing then, more stations or a higher price would." The busiest hour is the box line's own (customers or wanting, whichever is more, over the week). The row is for businesses whose calculator (`CustomerEntriesCalculatorFactory`) is the office or the retail one (`RotaSheet.DemandKind`, 2 office, 1 retail). Cinemas and theatres are left out by name although their calculator (`CustomerEntriesCalculatorCinemaTheater`) derives from the retail one; casinos and the plain calculator have no row either. Their figures are not read uncapped.

The price (offices only, `RotaGame.Price.cs`, read with the sheet after its worth). The inputs: the product is the first of `cachedAvailableProducts` (an office's customer takes one entry of it), the price `ItemHelper.GetPrice`, R the lower of `ItemHelper.GetDefaultMarketPrice` and the lowest price of every other registration by `GetLowestMarketPrice`'s own rules (not temporarily closed, prices set, the same district, a business name, a price above 0, and rented by the player or a shelf not empty by `PlayerItemPurchaser.GetShelfFillState`; a registration whose building the city lacks is skipped). With no other seller R is the default. The game's lowest price then is the own price, once it is set, or its fallback (`CalculateOptimalPriceByNeighborhood`), the default x the district's average index (with 0.29999998f more for a monopoly), and the average is never under the Working index (about 1.2); either way the reference at a price above the default is the default. Each class's limit is made as `ItemHelper.CalculateMaxAcceptablePrice` makes it, R x (`CitizenHelper.MaxAcceptableRelativePrice` + 0.29999998f for a monopoly) in floats, then taken to the last cent whose float is still at or under it (`RotaOverCapacity.LimitCents`). The class odds of the district by the rules above. Whether the game's pricing manager covers the district is read too (`ManagerGame.PricingManagerCovers`). Money is in hundredths (`Mathf.RoundToInt(x * 100)`). Any fault leaves the inputs unknown with one `Logger.Warn` a session; the over-capacity part still shows.

The model (`RotaOverCapacity.Advise`, game-free):

- share(p) is 1 at or below R, else the odds of the classes whose limit (`RotaPriceRead.Limit`, cents) holds p.
- The candidates are R, each limit and the current price, without repeats, above 0 and at most BizMan's highest price, $10,000 (`InventoryProductCellView` clamps a typed price there; `RotaOverCapacity.PriceMost`).
- The baseline is the game's own state: at the current price k = 1 and the share is the model's share(now), so a model error in the class mix never shows as a gain at the current price. For a candidate overall(p) = content + (share(p) - share(now)) x 100 / 4 (content and overall held to 0..100), k = mult(overall(p)) / mult(content), mult(x) = (x - 50) / 100 + 1.
- Per open hour the candidate serves min(the plan's `Served`, `Wanting` x k): a price that drops demand under capacity in quiet hours loses those customers, so the gain shrinks with them. A week's takings are the sum of served x share x price.
- The best candidate takes the most a week, ties to the lower price; the gain is its takings less the current price's.
- The note names the best price when the gain is at least max($10, 2 % of the current takings) a week: "At $65.00 (now $50.00) 100% of customers pay: about $45,000/wk more." (the Air3-like office: 60 open hours all over capacity, 50 served each, R $50.00 and an average index of 1.3, so the limits are $65.00, $70.00 and $85.00, where the floats land on the whole cent; where the Working index itself decides, as in a district of the working class only, R $50.00 gives $59.99, not $60.00); else "Your price $50.00 already earns most at this demand." A best price below the current one (a price already too high) is named the same way. Where a price is named and the game's pricing manager covers the district a second note says "A pricing manager prices here and sets it back unless you set this price by hand." With a price note under it the row itself leaves the price out: "Over capacity in 30 of 60 open hours (busiest 124, stations serve 50): ads add nothing then, more stations would."

Steady state: the gain is the week once customers have reacted to the new price. The game's pricing satisfaction counts yesterday's and today's orders, so the first day after a change still runs partly on the old figure; the row does not say so. The advice follows rivals' prices only when the sheet is read again (at the latest the next day, the stamp holds the day), not the moment a rival changes its price. No price line for a shop (many products, many prices) or where the inputs are missing. Nothing is written: the player sets the price in BizMan.

The cells are short (`CompanyApp.RotaShort.cs`): the plans' What it needs ("New rota · 1 without hours"), and in the people rows the ask ("10-30 h, 2 days off"), the hours against it ("6 of 10-30 h", green inside, red outside; "Not needed"; "Too few hours open" for somebody left out for their own hours) and the demands ("Every demand met", "Not enough work", "No such station", "Gave way for cover"). The whole sentences stand in the box. Hyphens, not dashes: the locales' style sheet bars en and em dashes.

A people row (on the business's page and on a plan's page; not the hires) is picked by the employee's id, not their place in the list: `rwho:<place>~<id>` or `rpwho:<place>:<rung>~<id>` (`RotaBrief.Person`, `PersonIn`, `Parse`; the game's ids are base64, so no `~`, `:` or `#`). The page resolves the id to the worker now (`RotaBrief.WorkerOf`): somebody before them leaving keeps the pick on them, never on whoever moved into their place. The box then shows that person alone in the plan of the page: skills, wage, everything they ask for, their hours now and in the plan, the whole range and demand sentences, their hours by day (`RotaBrief.DayMask`), and a button to them. Back (`RotaBrief.BackOf`) returns to the summary of the page they were picked on. The table keeps its rows and the person's row stays selected. A pick whose person is gone (fired, resigned) shows the page's own box with its summary, and no row is selected. With a person shown on the business's page, a plan clicked in the table opens that plan's page with the same person in it (the plan rows' picks carry the person), so the details follow the plan; Back then leads to that plan's summary.

**The link to the person: the game's MyEmployees app.** Decided from the decompiled game (research note `.superpowers/research/2026-12-08-myemployees-link.md`, not in the repo): the game's own click on a "resigned" or "training finished" notification (`EmployeeHelper.OnClickShowEmployee`) does `fullMenu.ShowApp(AppName.MyEmployees)` and then `myEmployees.DelayShowEmployee(person)`, a frame later because the app's `OnEnable` clears its selection; the mod's back history (`NavGame.Restore`) already does the same. `CompanyApp.RotaShowEmployee` follows it: only for somebody still among `SaveGameManager.Current.EmployeeInstances` and not a candidate, not during a time skip (the game's own guard, the time machine's canvas up, and a skip running), not where `ShowApp` would refuse outright (unsaved BizMan settings of a business with no name, `BizManUnsaved.Nameless`), and the person only once the app's panel is active (with other unsaved BizMan settings the game asks first; the app then opens on its list once answered). The list is not scrolled to the person; the details box on the right is the game's, with its own actions. Where it cannot be (fired or resigned since, a time skip, the nameless business's refusal, a fault: one `Logger.Error`) the button opens the mod's Staff page on them (`OpenStaff("emp:" + id)`, which shows its overview for somebody no longer there). The details show the button only while the person is employed, otherwise a note says they no longer work for you.

The RLO kit's Rota page (`CompanyLive.Rota.cs`) keeps its own layout; it has no summary.

## Test tools

Four buttons: open the rota of the busiest business, show that business's plans in the log (the ladder in one line, then every rung with what its week is made of), fill every business's rota (without the dialogue; the weeks as they were are kept), and put every rota back.

## Checks

- `EconomyCheck --rota` runs `RotaBriefChecks` (`RotaBriefChecks.cs`, `RotaBriefSourceChecks.cs`): what each rung's buttons do, the first row by rung kind (Missing of the week as it is in sum and in warning colour, plain with the note "No plan does better" where the week as it is is the advised plan, Nobody for the best week even with uncovered paying hours, the neutral note naming a hire rung worth more, To hire with the hires merged by job and no uncovered hours), Not needed per rung (a hire's plan's own, not the week as it is), No hours (left out for their own hours only, never a fixed rota, never with Not needed), the short range kinds and unmet reasons, a person's hours by day, the person picks and Back, over 40 generated businesses that Missing counts every hire and their hours, that the best plan's Not needed and No hours are the list's Surplus, and that a row's "Too few hours open" is the summary's No hours; the app's wiring read as source, each rule with a variant that breaks it (the business's name as a link to BizMan on its pages, a header used again dropping the link); the texts in en, pt and zh-cn and the spec's examples ("6 of 10-30 h", "Neil Bruno: 0 h, asks 10-30 h", "Neil Bruno: 0 of 10-30 h, their hours don't fit the opening").

The review of 2026-12-17 has `RotaReviewChecks.cs` (the stamp, every unmet demand, whole shifts outside the hours asked, Fill the gaps, put back, the small faults) and `RotaHireModelChecks.cs`: the hire learned from the lately hired, else the staff; and the round trip of the owner's report: 96 shops with cleaners free on some days, a cleaner advised and taken on as advised (64 part time, 8 full time), and none of the old cleaners named surplus who was not before.

The holes of somebody gone have `RotaHolesChecks.cs` (2026-12-18): a guard gone from a shop whose guards all man every hour, the shifts left empty; no guard is advised where the guards there are, planned afresh, need none (31 shops, 2 advised before); the same for a cleaner gone (36 shops); the guard round trip, a guard taken on as advised making no old guard surplus whose going brings the advice back (52 shops); and the cost, none where the guards can never man every hour and the best week is written.

`EconomyCheck` compiles the game-free rota files (and `Business/BusinessCatalogue.cs`, for the promotion figure) and runs 1011 checks of them (`--rota`): `RotaChecks.cs`, `RotaLedgerChecks.cs`, 96 in `RotaPlanChecks.cs` for the ladder and 91 in `RotaRangeChecks.cs` for the hours rule.
The hours rule is checked over 330 generated shops of one to four stations with part-time, full-time and no demand, short and long hours:

- everybody in every rota made is inside their range or without hours, and no rota breaks a limit to get there;
- where the open hours hold every cashier's least hours none is left out (existence by counting, exact for one till and days of at most twelve open hours), and whoever is left out has the true reason and no hours;
- no busier hour of a day has fewer people at the tills than a quieter one where a legal move could change it;
- no shift of a single hour; lengthened hours are the best paying ones; stepped is one-shot.

The ladder's checks: an unmanned hour sells nothing and still costs its theft.
A till's limit and a second till; that skill changes no count; theft, night risk, fees; cleanliness and the hour cleaned; the cleaning service's rule.
What an unmet demand costs, figure by figure, and against the wages that meet it in both modes.
The best week never worse than the week as it is, unless the week as it is keeps hours with nobody at a till (then the page says the plan closes them) or keeps fewer people within their hours; over generated shops too, from the best week written.

Each gain as shown and each hire rung paying; a hire rung never writable.
A supermarket whose till people's wishes keep 48 of its 105 hours is advised two cashiers, then told one more would add too little; a shop already covered keeps its two rungs (`RotaHireGapChecks`).
A guard's locker is worth just under the smallest selling crew and nothing while shut; one guard for 84 open hours gets a second advised though it adds too little, and a plain support station gets none; over the hire checks' generated shops with a guard's station every hire for security works and leaves fewer guard hours empty (`RotaGuardChecks`).
The cleaning the dirt needs (`RotaCleanNeedChecks`): each day's need is the advisor's own cleaning hours; with nobody to clean a cleaner is advised though the hire adds too little, works, comes first and leaves less undone; a week whose cleaning by what it brings would take fewer hours still cleans the need; a cleaner the rota as it is gives no hours is put to it before what the week comes to, and nobody is hired for it; where a service cleans nothing is needed; over the hire checks' generated shops with cleaning every hire for cleaning works, is for the cleaning group and leaves less undone; the overview's yellow "Cleaning short" after Not on the rota and before a better plan (`StaffSurveyStatusChecks`).
The floor spot by spot (`RotaDirtChecks`): the game's arithmetic by hand; the kinds of spots against every spot over 60 random floors; a long day kept clean in two or three shifts by one person where one shift by the mean dirt is not; a poor or an unhappy cleaner told as such, and the better one put to it first though dearer; till people who can clean help only where the cleaner has too few hours; a cleaner advised where nobody or only a poor one is there, and none where the floor stays clean; nothing where a service cleans or a day stays shut; the same ladder in steps as in one go; over generated shops everybody inside their hours and fewer open hours too dirty in all; the reader and the texts by their source.
Recalculate all (`SurveyRecalcChecks`, run by `--staff-survey`, read as source with a variant that must fail for each rule): every business marked and the pass woken, the staff counted, the page's sheet dropped and what was tried or failed forgotten, a marked business due and its row kept as being worked out, the mark gone with its new row, the marks dropped with the overview, and the button on the list.
No hour without a crew (`RotaNoGapChecks`; GM Foods IV and the souvenir shop with the cleaning kept inside the opening hours, `CleanInHours`): GM Foods IV with cleaners who ask for 45 hours closes its 57 uncrewed hours, names the two cleaners as left out and surplus, is still advised two cashiers and Short 2; a shop with nobody for its till closes every hour without a fault; over 1365 generated ladders in the three modes, as the game plans and with cleaning in the opening hours only, no rung above the week as it is keeps such an hour, nobody works outside their range, the best week brings no less than a week as it is with a crew in every hour, "Fill the rota" is the rota it was, and the cut rounds take no ladder past four times its steps without the rule; with cleaning in the opening hours only, the 330 that kept the rule already are also the very ladders they were (or one of equal figures).
Cleaning outside the opening hours (`RotaCleanOutsideChecks`): the souvenir shop's cleaner, left out as "Closed" with cleaning inside the opening hours only, keeps 35 hours with five a week beside them in all three modes; a cleaner who works no shift between 22 and 6 is never placed there; a day the plan closes has no cleaning; a weekend cleaner whose days the plan closes is still "Closed"; GM Foods IV's cleaners keep 45 hours; the rank of the hours outside, `RotaFit.Room`, `Lanes`, "Fill the gaps", the hours counted for the dialogue and its text; over 1365 generated ladders against the ladder that cleans inside only: no rule broken (outside hours only at cleaning stations, on open days, within every demand, one shift of at most twelve hours a day, below 14 hours on a day that cleans outside), no hour without a crew, the same ladder or a better best week wherever the cleaning fitted, a cleaner left out only where every hour of the open days cannot hold their least or ("Shared") the people at their stations ask for more than the hours the cleaner could be given there, and no ladder past twice its steps. The generated ladders are climbed once for both (`RotaCleanGenerated` feeds `RotaNoGapAdd`). `RotaCleanOutsideFixChecks`: a cleaner one hour short whose only hour left is alone on a new day (least as most, or both hours beside it barred) takes it and keeps it, while a cleaner with no hours is given a shift that grows rather than a lone hour Mend would drop; the day table's closed hours and the Day view's ruler as source rules, each shown to fail for a variant.
A shop with no cleaner is short of one, a cleaner free at weekends never leaves the ladder covered, the order groups are tried in, the fallback past a gap group that adds too little, and over 400 generated shops: covered only with nothing paying uncovered, and a shop with nothing uncovered keeps the ladder of the head count alone, rung for rung (`RotaHireRulesChecks`).
Every changed hour with its reason.
No hour opened that nobody comes in; barred hours in no plan.
The same ladder every time and a step at a time.
The choices' line in the save.
The time of the longest step): every kind of demand.

The limits on a shift and a day as behaviour at each limit; one place at a time; skills; the headquarters rule.
What gives way and what never does, with the reason told.
No employees, no stations, closed all week, no customers; an hour's crew.

The hours advised (never an hour that loses money, at most two blocks of two hours or more, a day's fee, no late block without the permit); cleaning; the people a week takes; a missing station; a week in money.
Who is left alone and what a fill takes out and writes (never a station or a person that is not there).

That a week filled and put back is the week before, also when filled twice, and what is not restored when somebody left or a station was sold.
That a headquarters desk holder whom no rota would give a desk keeps theirs.
The stamp (a station swapped for another changes it).
The promotion figure of a day ahead against the function that writes it, with its bounds and its stop at 100.

That a rota and an advice made in steps are the ones made in one go.
The time of the largest business and of its longest step.
And 240 generated businesses against a plain rota filled hour by hour in the order of the week.
Against that plain rota it never covers less value.

With every demand of high priority it never leaves more demands unmet, and covers at least as many hours in 116 of 120 businesses (in the other four it covers fewer hours that are worth more).

With demands of every priority it covers more hours in 51 of 120 and leaves more demands unmet in 13 of them, each time for more value covered: optional demands give way to cover an hour, as they are meant to.

The Replace rows and the person's line have their own file, `RotaBriefReplaceChecks.cs` (run by `--rota`): which swaps a page shows (the recommended plan's only, also where the week as it is is advised, none for no swaps or no ladder), the counts held to the array, the app's side read as source with a variant that must fail for each rule (rows after No hours and before Plan, one row per swap, people skipped when gone or fixed, the overview's words and money, the reason's words, plain tone, the person's line), and the texts in en, pt and zh-cn with the brief's example read as written.

The settled best week has its own file, `RotaSettleChecks.cs` (run by `--rota`): the same ladder on shared and fresh objects, twice and three times and after a cut-off job (120 seeds); the best week applied and worked out again finds no better one (800 generated businesses, 400 hire businesses with a cleaning floor); the floor run on from an hour equals the whole week (300 random floors); 8 ms slices for the jobs the player waits for, 2 ms for the rest. A guard off sick is read as source (`RotaFixChecks.cs`: `Security` does not look at `isAbsent`).

The memory has its own file, `RotaHoldChecks.cs` (run by `--rota`): the fresh days to the day, a hire held for 7 days and less one for each person taken on, holding that never renews itself, the hurdle's days, a move, the save line with escapes, another version and damaged lines; over 400 generated businesses each one that stops at a hire adding too little but half of it gets that hire, held and recommended; the cashier named to go is not once hired lately, and over 800 generated businesses nobody hired lately is named or tried for a stand-in; the overview's bar doubled; the director's hooks read as source.

The Demand row has its own files, `RotaDemandChecks.cs` and `RotaDemandSourceChecks.cs` (run by `--rota`): the class odds with the remainder and ties, the class limits as the game's floats give them (R $50.00 and $120.00 at the Working index a cent under the round figure, an exact product, a sweep over 30,000 references and seven rels that each limit is the last cent the float accepts), the share, the over hours and the quarter rule, the best price with its gain (the Air3-like office, a price above the thresholds getting a lower best, the current price best, merged thresholds, the 2 % and $10 floors, ties to the lower price also when it is read last, a limit a cent under the round figure named, no candidate above BizMan's $10,000, quiet hours where the price loses customers, content held to 0..100, missing inputs), the app's side read as source with a variant that must fail for each rule (the row after Replace and before Plan, the recommended plan, customers and the calculator's kind, the over hours and the box's busiest hour, plain tone, the price note for an office with its inputs read, the over words without the price where a price note stands, the pricing manager's note, the reader's hook after the worth, the inputs unknown first and one warning a session, the class limits from the game's own relative price and monopoly figure, whether the game's pricing manager covers the district, the own registration left out of the lowest price and the game's rules for it), and the texts in en, pt and zh-cn with the English read as written, the guide's bullet included.

The staff overview has its own run, `EconomyCheck --staff-survey` (231 checks, also in the full run):
the pure row (`StaffSurvey`: hires, short, surplus, stamp, the pacing gap, the queue order of `RotaQueue`), the words of its cells (`StaffSurveyCells`), and the director's and the app's side, which runs only in the game and is read as source (`StaffSurveySourceChecks.cs`, `StaffSurveyCellSourceChecks.cs`); each source rule is also run on a variant of the source that breaks it, which must fail.
A warehouse, a business too large for the planner and one with no stations get a row of dashes and never list their people as surplus (`StaffSurvey.Plans`).
The status (`StaffSurveyStatusChecks.cs`): every issue in order in the worst one's colour; uncovered hours red unless the ladder advises the week as it is (then no issue: Optimal, and the sort key follows the shown tone); surplus with a better plan orange first, yellow after the dot; Short alone green "Optimal"; the better-plan threshold exactly at 2 % and at $100 (a cent less is not), also for a business at a loss; no staff, no row or one the planner could not make a grey dash; the sort by colour; the game-look table's new tones.
A plan's line on its page (both interfaces) is two sentences, "Nothing: it is the week you have. Left without hours: 1.": the join is a locale text (`reallife_rota_needs_more`, "{needs}。{more}" in Chinese), checked against en, pt and zh-cn.

## Not checked in the game (the game could not be run)

That six tabs fit the Company app's bar.
That the Rota list's status column (380 wide) holds a status of two or more issues, and how the game's orange and greys read on its rows.
That the week's box, with its lines and up to three rows of buttons, fits the white box, and that "Use these hours and fill the rota" fits a button.
That the game's confirm dialogue shows over the phone.
That the Rota page summary's name buttons, a row of buttons inside a section (no other page has one), sit and wrap well there.
How the Rota page's person box reads: its rows, the hours by day and its two buttons in the foot.
That the cleaning the dirt needs, as read from a real building, is about what keeps its cleanliness up in the game (the businesses at 50 % with no cleaner should be told "Cleaning short"), and that the Cleaning row fits the summary.
That a shop's cleanliness over a played week, its rota filled anew, stays about where the Cleaning row says (the log line has the lowest figure and the hours too dirty), and that no inspection fails on dirt where the row is green.
That the two or three cleaning shifts a day by one person show and work as written.
That Recalculate all fits under the Rota list's introduction and that the rows fill again one by one.
That the Rota page's underlined business name takes the click (the title text as the button's target) and opens the business in BizMan, and that the next page's title is plain again.
That "Open in MyEmployees" switches from the Company app to the game's app with the person shown, and what the back history and the Company app look like on the way back.
That the nine columns of the overview, with the 340 wide Replace column, fit the game's table width.
How the Rota page's Replace rows read in the white box (a row without a label under the first, a row of name buttons under them) and the person's line in its box.
That a Replace figure is what a real replacement would bring: it counts no hiring cost and no time to learn the job, and does not look at whether the job market has such a person.
How the Demand row and its price note read in the white box, and that the price named brings about its gain in a played week (the game draws each customer's class at random and its pricing satisfaction lags a day).
That each of the game's demands answers the made-up week as its decompiled code says.

That the game's schedule screen shows a written rota as it shows its own.
What the forecast is against a day really played.
The milliseconds on the game's Mono, and above all those of the one frame that reads a large business from the game (its stations' capacities, its staff's demands and 168 hours of the calculator), which is not cut into steps.

That the coroutine runs while the phone is open (it waits a frame, not game time).

Of the ladder of plans: that six columns and the people's rows read well in the plans table, that the titles of columns that do not sort are readable (the kit shows them as the game shows a button that cannot be pressed) and that a page opens at its first row (a different table is shown from the top: `DataTable.Show`).

That the game's selector row shows the three choices in the white box, and that a button set not to be pressed looks so.
That an unmanned till sells nothing with the player inside as it does away.
That a security locker's station is read as a guard's (its profession in the business is the security guard's), and that "For security" fits the plans table's gain cell.
That the dirt and cleaning rates read from a real building give a believable week (the self-check line prints them).
That theft in a played week is near the figure counted.

The seven days a post is taken to stand empty are the planner's own figure.

Of the goods: that what a real shop's shelves, storage, contracts and delivery plans are read as matches what the game shows in BizMan.
That a product is seen to run out when the forecast says (the books undercount what a customer would take of a product that ran out in the days they cover, so the cap may come late rather than early).

That the box places counted for storage match what a delivery really fits.
And how the goods rows read in the plans table.
