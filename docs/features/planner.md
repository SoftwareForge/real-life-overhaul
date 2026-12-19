# The Planner

## In a sentence

An app on the game's phone with what the player has to do today and in the next seven days, gathered from the mod's features and the game, with reminders and the player's own notes.

## Where the code is

- Folder: [`Scripts/Planner`](../../Assets/Mods/RealLifeOverhaul/Scripts/Planner/), one class per source in [`Sources`](../../Assets/Mods/RealLifeOverhaul/Scripts/Planner/Sources/). The files are listed in the code block below.
- Read first: `PlannerDirector.cs`, `PlannerModel.cs` (game-free) and one source in `Sources/`.
- The interface it is built from is `Scripts/Core/GameUi`; see [The game's own interface](../reference/game-interface.md).

## How it talks to other features

- A source reads its feature's state and changes nothing (`IPlannerSource`). A feature the Planner is not to know of gives it a source from Wiring with `PlannerDirector.AddSource` (the Finance rows: `Wiring/EconomyLinks.cs`).

The Planner is an app on the game's phone: what the player has to do today and in the next seven days, from the mod's features and from the game, with reminders and the player's own notes.
Every object it shows is a copy of one of the game's, made while the game runs.

How the game's phone, tables, dialogs and click actions are built, which objects are copied, and what is proven and what inferred is in [`RealLifeOverhaul.Build/docs/game-ui.md`](../../RealLifeOverhaul.Build/docs/game-ui.md): read it before adding anything to the interface.
**New interface is built this way, not on a canvas of the mod's own.**

```

Planner/
  PlannerModel    game-free: the clock as the game counts it, entries, order, clashes (overlaps, and with a pace ways
                  too long between two places), states, "next", the badge
  PlannerRules    game-free: the filter's four groups, the way between two places and when to leave, the player's
                  entries that repeat, the day's free time and money due, the Week tab's seven columns (WeekGrid)
  PlannerStore    game-free: the player's entries (once, every day, every week), reminders and settings; the save's
                  three lines ("reallife:planner", "reallife:planner_notes", "reallife:planner_reminders")
  PlannerText     IPlannerSource; words, days and times as the game writes them; icons, tags and tones by kind
  PlannerTable    the table (the game's BaTable) and its row
  PlannerWeek     the Week tab: seven columns of copies of the table's row, made once, written when shown
  PlannerGame     the only reads of the game for the way: where the player is, an address's door, a car of their own
  PlannerApp      the three tabs and the filter (PlannerApp.cs), the white box's day at a glance and entry
                  (PlannerApp.Box.cs, one method a section), the player's own entries and settings (PlannerApp.Notes.cs)
  PlannerDirector installs the app, loads and saves, asks the sources, finds the entries' places, sends reminders
  Sources/        one class per source: notes, samples (test), the game's tax bill, careers, justice, custody,
                  licences, family, social plans, hotel checkout, city events, elections, business deadlines, sick note

```

- **Cost.** The director's `Update` is a timer comparison.
  Once a second it holds its two event handlers, compares the clock with the soonest reminder (`PlannerStore.NextFire`) and, until the app is on the phone, tries to put it there.
  Everything else happens on `GlobalEvents.onNewHour` (the badge: integers only, no text), on the save event, when a reminder's minute comes, and when the app is opened or clicked.

  The app's panel is inactive while closed, and the game is paused while it is open.
  The Week tab's rows are made once with the app and only written when it is shown.

- **Sources.** `IPlannerSource`: an id (kept in the save with a reminder, never changed), `Available`, and `Collect(fromDay, toDay, list)`.
  A source reads its feature's state and changes nothing.
  A feature that is off or not loaded is not asked.
  A source that throws is logged once and left out for the session.

  To add one: a class in `Sources/` and one entry in `PlannerDirector._sources`; or, for a feature the Planner is not to know of, a class in the pairing's file in `Scripts/Wiring` given to `PlannerDirector.AddSource` (the Finance rows: `Wiring/EconomyLinks`).

- **The tech firms' tasks.** `techfirms` (`Wiring/Wiring.TechPlanLinks.cs`, `Tech/Todo/TodoPlan.cs`): each task of the Tech app's To do list that has a day is an all-day entry under work on that day, its title the task's words and the firm's name where the Planner shows a place; a group is one entry. It runs only while the tech firms run.
  The hourly look (no texts) reads the director's kept list (`TechDirector.TodoKept()`) and makes no build of its own; the Tech badge builds that list a second after each change of the firms and each morning, never per frame. The Planner page, its morning line and a due reminder want texts and take the fresh list (`TechDirector.Todo()`), built there only if something changed since; so the tasks also show with the RLO interface on, where no badge builds it.
  It makes no reminder itself, and the player can set one on an entry as on any other. The entries have no press: a Planner entry has no action field and no Planner source can open an app from an entry, so nothing opens from them. The calendar has a tech source of its own, so the id is not in the calendar's list of the Planner's sources.
  A late task shows on its own, past day (when the Planner looks that far back), not on today; a task with no day (ongoing, "when you like") is not shown. With the RLO interface (`Scripts/Ui`) on the tasks still show, though Tech has no To do tab there: they are real deadlines.

- **Entries.** Who an entry is (`EntryId`: source, two numbers) must be the same every time it is collected, or its reminder is dropped as "gone".
  Texts are filled only when the list asks (`WantText`).
- **Reminders.** One per entry: 15, 30 or 60 minutes before, at the time, 18:00 the day before, or when to leave (its hour less the way, kept with it).
  It goes out at its minute (the clock is compared once a second).

  It is taken out of the list before it is shown, checked against its source (gone, done, missed or over: not sent; moved later: moved with it), and one that went out more than half an hour after its moment (a time skip, a load) is marked late.
  One of the player's entries that repeats keeps its reminder on the entry, and the next time's is set when one goes.

- **The way.** There is no route for every entry (a route is a search spread over frames): the way is the straight line in metres (world units) from the player (indoors, the door they went in by) to the entry's door, and 5 minutes to set off.
  On foot it is made 30% longer by the streets, at 3.5 m a game minute.
  By car or taxi it is the game's own rule for a taxi ride and for a car sent over the bridge (`TaxiSystem` and `SkipBridgeHelper`, `MinutePerMeter`): 0.04 game minutes a metre of straight line, written as 32.5 m of street a game minute.
  With a private driver's contract (`GameInstance.activePrivateDriverContract`) it is 85% of that, as `PrivateDriverVehicle.GetTimeMultiplier` makes a ride.
  Both paces are for the game-speed option at 100%, where a game minute is a second of play; at another setting `PlannerGame` scales them as the game scales a taxi's minutes (`PlannerRules.Pace`).
  So 686 m of straight line, Garment District to Hudson City University, is 28 minutes by car and 5 to set off: 33.

  The leave by time uses the player's own way (by car if they have a car of their own); a clash by the way uses car or taxi.

- **Missed.** An entry the player has to attend is missed once it can no longer be begun (`PlannerEntry.JoinBy`): a class an hour after it starts, a rota shift three hours after, a working day two hours after, an interview an hour after, each from its feature's own rule.
- **The badge** counts what begins within two hours and is still to do, and the player's own all-day notes on their day (a source's all-day entries, such as a market day, never count). What the player has seen is kept as a stamp made of a hash that is the same in every run.
  It goes when the app is opened and comes back only when what is due has changed (`PlannerLogic.DueStamp`).
- **If the game changes.** Every object the app is made of is looked up by name; if one is missing, one line says which, the app is left off the phone (or the part is left out: a switch, a selector, an icon), and reminders already set still go out.
  Nothing is thrown into the game's interface.
- **Checks.** `RealLifeOverhaul.Build/PlannerCheck` compiles `PlannerModel.cs`, `PlannerStore.cs` and `PlannerRules.cs` as they are and checks the calendar, order, clashes by overlap and by the way, states and the missed, the badge, reminders across a save and a time skip, when to leave, repeats over the week's end, deleting, the filter's groups, the Week tab's order, free time and money, round trips, old and damaged saves, and the new texts in every language: `dotnet build RealLifeOverhaul.Build/PlannerCheck -c Release`, then `dotnet RealLifeOverhaul.Build/PlannerCheck/bin/Release/net10.0/PlannerCheck.dll` ends with `ALL CHECKS PASSED`.
  EconomyCheck (`PlannerTravelChecks.cs`) checks the way by car against the game's rule, the private driver and the game's clock, the entry's page through its host's paces, and that no screen passes the paces without the clock.
  ContractCheck (`PlannerPaceChecks.cs`) reads `MinutePerMeter`, the private driver's multiplier and the call to the game-speed option from the game's code on disk and compares them with `PlannerRules`.
- **Not run in the game.** The build machine cannot start the game: the first play session should follow the list in the pull request, with "Developer diagnostics" on.
