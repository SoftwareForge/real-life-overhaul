# Open Roles › Team Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Open Roles › Team shows who needs attention and why, filters with the game's own filter panel, acts on ticked people in bulk, shows on each sub page the figures its actions depend on, and answers every press fast.

**Architecture:** Game-free rules (state flags, panel passing, bulk plans, promotion steps, a press clock) in new files checked offline; the table kit gains a row flag mask and a panel copied from My Employees (`GameUi.TableFilterPanel`); the Open Roles app gets new partial files (`RolesApp.Marks.cs`, `RolesApp.Pages.cs`, `RolesApp.TeamRows.cs`) hooked into the existing ones with small edits.

**Tech Stack:** C# 9 Unity mod (no Harmony, no LINQ), TextMeshPro, the game's UI (BigAmbitions.dll), ContractCheck / EconomyCheck / StandardCheck console checks.

**Spec:** `docs/superpowers/specs/2026-12-19-open-roles-team-design.md`

## Global Constraints

- Answer the owner in German; code comments in English, short.
- No splitting or rebuilding of existing files: new partial files, small hooks. `RolesApp.Team.cs` is 512 lines: only hook lines go there.
- No Harmony, no LINQ, C# 9 with block namespaces; files up to about 500 lines, no line over about 200 columns.
- Keep each file's EOL and BOM (CRLF here). Python edits open with `newline=''` and write `\r\n`; never `sed -i`; files made with the Write tool are converted to CRLF.
- Locale keys: only en, pt, zh-cn (UTF-8 BOM, CRLF), new keys at the END, starting `reallife_`, no en/em dashes, existing keys never moved (values may be updated in those three).
- Game-free rules are linked into the check project that tests them (`ContractCheck.csproj` for `Core/GameUi`, `EconomyCheck.csproj` for `Tech/People`) and each source rule is also run on a broken copy that it must reject.
- Never write repo files while a full EconomyCheck runs. EconomyCheck has 12 known failures before this work (2.5D map, sweep, ui icons, net worth card x2, dealer fix, later languages x4, every hold, nav director); "bare ground spread" is a timing check that may flake.
- Commits: `Tech: <short English one-liner>` (`Tables: ` for kit-only commits), no body, no attribution. `git add` exact files only. No push, merge or install.
- Rules from the spec, verbatim: under the going rate counts from 5%; state order "first what has a deadline (rival offer, leaving, asks for a rise, promotion open), then problems (off sick, no desk or shift, near burnout), then the wish not met, then pay under the going rate, last an exam or course under way"; bulk actions "act on every ticked row, also those a filter hides now, and the card says how many of them are hidden; a lay-off and anything that costs money lists the names before it asks to confirm"; "a person whose action is refused (no money left, the rule) is counted with those left out"; panel: "Within a group a row passes one switch on (or), across groups all (and)"; aim "a press under 100 ms with 114 people".

Commands used below:
- Mod build: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release` → `0 Warnung(en)`, `0 Fehler`.
- ContractCheck: `dotnet build RealLifeOverhaul.Build/ContractCheck/ContractCheck.csproj -c Release` then `dotnet RealLifeOverhaul.Build/ContractCheck/bin/Release/net10.0/ContractCheck.dll "G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed"` → `ALL CHECKS PASSED`.
- EconomyCheck (background, output to the scratchpad): build `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj -c Release`, run `dotnet RealLifeOverhaul.Build/EconomyCheck/bin/Release/net10.0/EconomyCheck.dll` → only the known failures.
- StandardCheck: build and run `RealLifeOverhaul.Build/StandardCheck` → `ALL CHECKS PASSED`.

## Review Focus

1. A waiting (pinned) person whom the panel or the business filter leaves out must not show: pinned rows follow the filters on the Team table (test in Task 3).
2. The game's filter panel missing or built differently: one log line, the old state drop-down stays and the page works (test in Task 3).
3. Money runs out in the middle of a bulk course or exam: the people refused are counted as left out and the card's result says so (test in Task 5).
4. A ticked person who leaves the team (laid off, poached) before the bulk action runs: skipped, never an error (test in Task 5).
5. A long state in pt or zh-cn with its "+N": the count stays visible; `TeamStateRules.Text` cuts the words, never the " +N" (test in Task 4).

---

### Task 1: The press clock and one refresh per press

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/PressClock.cs`
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/RolesApp.cs` (Refresh, Changed), `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/RolesApp.Team.cs:506-510` (Do)
- Create: `RealLifeOverhaul.Build/ContractCheck/RolesTeamChecks.cs`; Modify: `ContractCheck.csproj` (link PressClock.cs), `ContractCheck/Program.cs` (call `RolesTeamChecks(scripts)` after `TeamLinesChecks`)

**Interfaces:**
- Produces: `public sealed class PressClock` with `public const double GoodMs = 100;`, `public void Start()`, `public void Lap(int part)` (parts `PressClock.Write = 0, Card = 1, Table = 2`), `public double Total { get; }`, `public string Line(string app, int rows)` returning `"<app> check: a press took <t> ms (writing <w>, card <c>, table <b>) for <rows> rows, wanted under 100 ms: PASS|FAIL."` with one decimal, invariant culture. Uses `System.Diagnostics.Stopwatch` (runs while the game is paused).

- [ ] **Step 1: Write the failing checks** in `RolesTeamChecks.cs` (partial `Program`, `Section(...)`, `Check(...)`, `Read(scripts, ...)`, `Body(...)` as in `TeamLinesChecks.cs`):
  - `PressClock.Line` on a clock fed fake laps: add `internal void Feed(double write, double card, double table)` for checks; `Line("Open Roles", 114)` with 30/10/40 contains `"took 80.0 ms"`, `"for 114 rows"`, ends `"PASS."`; with 60/10/40 ends `"FAIL."`.
  - Source: `RolesApp.Refresh` body contains `_clock.Start();`, `_clock.Lap(PressClock.Write);`, `_clock.Lap(PressClock.Card);`, `_clock.Lap(PressClock.Table);` in that order and `Meta.Dev.Verbose`; broken copy without `_clock.Lap(PressClock.Table);` rejected.
  - Source: `Do` body contains `_acting = true;` before `UiClone.Safe(act);` and `_acting = false;` in a `finally`, and `Changed()` body contains `!_acting`; broken copy without `!_acting` rejected ("a press refreshes twice").
- [ ] **Step 2: Run ContractCheck.** Expected: build error (PressClock missing).
- [ ] **Step 3: Implement** `PressClock`; in `RolesApp.Refresh` start the clock, lap after the `switch` (Write), after `box.Done()` (Card), after `_table.Show` (Table), and when `Meta.Dev.Verbose` log `_clock.Line("Open Roles", _rows.Count)` through the director's logger the app already uses (`TechDirector.Logger?.Info`). Add `private bool _acting;` and make `Do` set it around `act` (try/finally), `Changed()` return while `_acting`, then `Do` refreshes once.
- [ ] **Step 4: Run ContractCheck and the mod build.** Expected: `ALL CHECKS PASSED`, `0 Fehler`.
- [ ] **Step 5: Commit** `Tech: press clock on Open Roles, one refresh per press`.

### Task 2: The arrangement selector no slower with each pick

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/SelectorDrop.cs` (Picked, Set), maybe `InfoBox.Selector.cs`
- Test: `RealLifeOverhaul.Build/ContractCheck/RolesTeamChecks.cs`

**Interfaces:**
- Consumes: `PressClock` (Task 1).
- Produces: nothing new for later tasks.

Known from the logs: the page written after a pick took 69, 190, 575, 675 ms on successive picks while the same page without a pick stays at 4-5 ms; the page is rebuilt from inside the game Dropdown's `onOptionSelected` (`SelectorDrop.Picked`), and the game's `SelectOption` calls `SetOptions` again after it (`docs/superpowers/plans/2026-12-08-selector-dropdown.md:7`). Use superpowers:systematic-debugging.

- [ ] **Step 1: Instrument.** In verbose mode `SelectorDrop.Set` logs one line with the time it took and the child count of the drop-down's option list content and the listener count of `onOptionSelected` (both read, not changed).
- [ ] **Step 2: Find the cause** by reading `SelectorDrop` against the re-entry (a page rebuilt inside the game's callback, then the game's own `SetOptions`). The leading hypothesis: the rebuild inside the callback adds to what the game's later `SetOptions` walks. The fix that removes re-entry whatever piles up: `Picked` stores the pick and `SelectorDrop` raises `_changed` from its own `LateUpdate` once (one pending pick, the latest wins), so the game's `SelectOption` has returned before the page is written. If reading shows a different cause, fix that and ledger the ruling.
- [ ] **Step 3: Write the check** (source): `Picked` body has no `_changed?.Invoke(` and sets the pending pick; `LateUpdate` body raises it once and clears it; broken copy with `_changed?.Invoke(i);` back in `Picked` rejected.
- [ ] **Step 4: Run ContractCheck and the mod build.** Expected: PASS, `0 Fehler`. In-game proof is the owner's log after install (ten picks, each line within about 20% of the first).
- [ ] **Step 5: Commit** `Tables: selector picks written after the game's own pick, no pile-up`.

### Task 3: The game's filter panel in the table kit

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/FilterPanelRules.cs` (game-free), `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/TableFilterPanel.cs`, `Assets/Mods/RealLifeOverhaul/Scripts/Core/GameUi/AppShell.Panel.cs`
- Modify: `TableRow.cs` (field `Flags`, reset), `TableModel.cs` (row flags, panel pass, pinned rows follow filters when asked), `TableSpec.cs` (`Panel`, `PinsFollowFilters`), `AppShell.cs` (take the panel before the copy is trimmed; keep it through `KeepOnly`), `DataTable.cs` (show the panel for a spec that has one)
- Test: `RealLifeOverhaul.Build/ContractCheck/FilterPanelChecks.cs` (rules and sources), `ContractCheck.csproj` (link FilterPanelRules.cs), Program call; `EconomyCheck` has `TableModel.cs` linked: `RealLifeOverhaul.Build/EconomyCheck/RolesTeamChecks.cs` (new, partial Program, called after `TeamLines();`) for the model pass.

**Interfaces:**
- Produces (game-free, namespace `RealLifeOverhaul.GameUi`):
  - `public sealed class FilterPanelSpec` with `public FilterPanelSpec Group(string headingKey, params (string key, ulong flag)[] switches)`, `public int Groups`, `public int SwitchesIn(int group)`, `public string HeadingKey(int group)`, `public string SwitchKey(int group, int i)`, `public ulong SwitchFlag(int group, int i)`, `public bool IsOn(int group, int i)`, `public void Set(int group, int i, bool on)`, `public int OnCount`, `public bool Passes(ulong flags)` (or within a group, and across groups; a group with nothing on passes all), `public void Clear()`. Kept until the game is closed (static on the table's spec, like filters).
  - `public static class FilterPanelRules` with `public static int Count(FilterPanelSpec spec, IList<ulong> rows, int group, int i)` (rows carrying that switch's flag) - used for the switch labels "Wish not met (12)".
  - `TableRow.Flags` (`ulong`, 0 after `Reset`); `TableSpec.Panel` (`FilterPanelSpec`, null for none) and `TableSpec.PinsFollowFilters` (bool); `TableModel.Flags(int row, ulong flags)`.
  - `GameUi.TableFilterPanel` (Unity side): `internal static TableFilterPanel Take(GameObject myEmployees, GameObject rootCopy)` (from `MyEmployees.employeeFilterPanel` (`UI.Elements.TogglePanel`), its `panel` GameObject, one `EmployeeFilterToggle` as the switch template with that script removed (keep its `Toggle` and its label), one heading text, the funnel button that opens it and `MyEmployees.filterBadge`; null with `UiClone.Fallback(...)` if any is missing), `public void Show(FilterPanelSpec spec, IList<ulong> rowFlags, Action changed)` (one switch per spec switch under its heading, label "<words> (<count>)", the badge showing `spec.OnCount` or hidden at 0, switches set with `SetIsOnWithoutNotify`), `public void Hide()`. `AppShell.FilterPanel` holds it.
- Consumes: nothing from earlier tasks.

- [ ] **Step 1: Write the failing rule checks** (`FilterPanelChecks.cs`): a spec with groups G1 {a=1, b=2} and G2 {c=4}: nothing on passes 0 and 7; a on passes 1 and 3, not 2; a and b on passes 1 and 2, not 4; a and c on passes 5, not 1, not 4; `OnCount` counts; `Clear` turns all off; `Count` over rows {1, 3, 4} for a is 2, for c is 1.
- [ ] **Step 2: Write the failing model check** (EconomyCheck `RolesTeamChecks.cs`, Review Focus 1): a `TableModel` with a spec that has a panel (switch a on) and `PinsFollowFilters = true`: a pinned row with flags 0 is not shown, a pinned row with flag a is shown first; with `PinsFollowFilters = false` the pinned row with flags 0 still shows (today's behaviour kept for other tables).
- [ ] **Step 3: Write the failing source checks** (`FilterPanelChecks.cs`, Review Focus 2): `AppShell.Make` calls `TableFilterPanel.Take(source, root)` before `UiClone.StripGameScripts`; `TableFilterPanel.Take` removes the game's toggle script (`DestroyImmediate` on the `EmployeeFilterToggle` component) and calls `UiClone.Fallback` when the panel, a switch or the badge is missing; `DataTable` shows the panel only for a spec with `Panel != null` and otherwise keeps the drop-down filters; broken copies (no Fallback; panel shown for every spec) rejected.
- [ ] **Step 4: Run ContractCheck and EconomyCheck.** Expected: build errors (types missing).
- [ ] **Step 5: Implement** the rules, the model pass (`passes &= spec.Panel == null || spec.Panel.Passes(_flags[r])`, and the same filters for pinned rows when `PinsFollowFilters`), `TableFilterPanel` and `AppShell.Panel.cs`. In verbose mode log the panel's hierarchy once (names and component types, two levels) so the owner's log shows what was found. The funnel button stands at the top right beside the business drop-down; a press opens and closes the panel (`TogglePanel.Toggle`); a switch press sets the spec and calls `changed`, which re-filters the table through a new `public void Refilter() => Reshow(true);` on `DataTable` (Reshow is private today), no app refresh.
- [ ] **Step 6: Run ContractCheck, EconomyCheck, mod build.** Expected: PASS (known failures only), `0 Fehler`.
- [ ] **Step 7: Commit** `Tables: the game's filter panel in the table kit`.

### Task 4: The Team list and its state

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/TeamStateRules.cs` (game-free), `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/RolesApp.TeamRows.cs`
- Modify: `RolesColumns.cs` (Team columns, panel, `PinsFollowFilters`), `RolesApp.Team.cs:53-71` (the row writing becomes one call), `EconomyCheck.csproj` (link TeamStateRules.cs)
- Test: `RealLifeOverhaul.Build/EconomyCheck/RolesTeamChecks.cs`

**Interfaces:**
- Produces (namespace `RealLifeOverhaul.Tech`):
  - `[Flags] public enum TeamFlag : ulong { None = 0, Offer = 1, Leaving = 2, Asks = 4, Promote = 8, Sick = 16, NoDesk = 32, NoShift = 64, Worn = 128, Wish = 256, Underpaid = 512, Course = 1024, CanCourse = 2048, CanExam = 4096, CanRise = 8192, OnSite = 16384, Hybrid = 32768, Remote = 65536 }` - the order of the first eleven is the spec's urgency order.
  - `public static class TeamStateRules`: `public const int UnderpaidBp = 500;` `public static bool Underpaid(int paidCents, int goingCents)` (`(going - paid) * 10000 >= going * 500`, false for going <= 0); `public static TeamFlag Top(TeamFlag flags)` (the first set of the eleven in order, None if none); `public static int Rest(TeamFlag flags)` (how many of the eleven are set besides the top); `public static bool Attention(TeamFlag flags)` (any of the eleven but Course); `public static string Text(string top, int rest, int mostChars)` (`top` when rest is 0, else `top + " +" + rest`, the words cut with "..." so that the whole fits `mostChars` and the " +N" stays).
  - `RolesColumns.Team`: 0 name (300, Text, flexible), 1 role and level (`"<role>, <level>"`, 360, sort by level), 2 main skill (120, Number), 3 first skill (120, Number), 4 second skill (120, Number), 5 pay against the going rate (signed per cent of going, `"-8%"`, 130, Number), 6 morale (120, Number), 7 state (380, Text, right). Filter 0: businesses. `Panel` with groups `reallife_roles_panel_attention` {wish not met: Wish, under the going rate: Underpaid, promotion open: Promote, asks for a rise: Asks, rival offer: Offer, leaving: Leaving, near burnout: Worn, no desk or shift: NoDesk|NoShift}, `reallife_roles_panel_can` {a course: CanCourse, the exam: CanExam, a rise: CanRise}, `reallife_roles_panel_works` {on site: OnSite, hybrid: Hybrid, from home: Remote}. `PinsFollowFilters = true`. The old state filter (filter 1) stays only when `AppShell.FilterPanel` is null (Review Focus 2): `RolesColumns.TeamWithoutPanel`.
  - `RolesApp.TeamRow(Person person, int day, int year) : TableRow` in `RolesApp.TeamRows.cs` writes the cells, `row.Flags`, `row.Kind`, the state text and tone (yellow when `Attention`).
- Consumes: `TableRow.Flags`, `FilterPanelSpec` (Task 3).

- [ ] **Step 1: Write the failing checks:** `Underpaid(950, 1000)` true, `Underpaid(951, 1000)` false, `Underpaid(0, 0)` false; `Top(Wish | Asks | Underpaid) == Asks`, `Rest(...) == 2`; `Top(Course) == Course`, `Attention(Course)` false, `Attention(Underpaid)` true; `Text("Wants Hybrid", 2, 40) == "Wants Hybrid +2"`; `Text(<60 chars>, 3, 20)` ends with `" +3"`, has length 20 and contains `"..."` (Review Focus 5); the spec order: for each pair i < j of the eleven, `Top(flag[i] | flag[j]) == flag[i]`.
- [ ] **Step 2: Run EconomyCheck.** Expected: build error.
- [ ] **Step 3: Implement** the rules; `TeamRow` uses `TalentRules.OfferOpen`, `p.NoticeEnd`, `p.RaiseAsk`, `TalentRules.CanPromote`, `p.Sick`, `SeatOf`, `FirmManagerRules.WearingThin`, `!TalentRules.Content(p, _director.TalentSeed)`, `TeamStateRules.Underpaid(paid, going)` with paid and going as `WriteFile` converts them (lines 304-305), `p.OnCourse(day)`, the `Can*` flags as the Career page decides them (`!p.OnCourse(day)` for a course, an exam cert with `ExamChance > 0`, `TalentRules.CanRise`), and the arrangement. The state's words are today's keys for the old kinds plus new `reallife_roles_state_wish` ("Wants {work}") and `reallife_roles_state_underpaid` ("{percent} under the going rate"). The row stays pinned when the to do list has them waiting (as today); `KeepOrdered` keeps working.
- [ ] **Step 4: Run EconomyCheck and the mod build.** Expected: known failures only, `0 Fehler`.
- [ ] **Step 5: Commit** `Tech: team list with both skills, pay against going, state says what needs you`.

### Task 5: Ticks and bulk actions on the Team tab

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/TeamBulkRules.cs` (game-free), `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/RolesApp.Marks.cs`
- Modify: `RolesApp.cs` (`Build`: `MarksOn()`; `_table.Filtered` refreshes only on the Change roles page), `RolesApp.Team.cs` (`WriteTeam`: the marks card before the overview, one hook), `RolesApp.Overview.cs` (the Pay page keeps only the switches and the match note; its button key becomes `reallife_roles_button_switches`), `DataTable.Marks.cs` (`public bool Shows(string id)`), `EconomyCheck.csproj` (link TeamBulkRules.cs)
- Test: `RealLifeOverhaul.Build/EconomyCheck/RolesTeamChecks.cs`, `RealLifeOverhaul.Build/ContractCheck/RolesTeamChecks.cs`

**Interfaces:**
- Produces:
  - `public enum TeamBulk { Rise, CourseA, CourseB, Wish, Promote, Exam, Clause, LayOff }`.
  - `public struct TeamBulkPlan { public int Reached, Hidden, Left; public long Cost; public int Reason(TeamBulkWhy why); public void Add(bool reached, TeamBulkWhy why, long cost, bool hidden); }` with `public enum TeamBulkWhy { None, Rested, Leaving, OnCourse, NoPromotion, NoExam, HasClause, AlreadyWished, Gone, Refused }`.
  - `public static class TeamBulkRules`: `public static TeamBulkWhy Why(TeamBulk act, Profile p, int day, int year, int mainPoints, int cert, int seed)` (None when the one-person action would run; `Wish` uses `TalentRules.Content` and, for someone the game employs, never sets From home: their wish counts as met at Hybrid), `public static string Names(IList<string> names, int most)` (the first `most` names joined with ", ", then " and N more").
  - `RolesApp`: `MarksOn()`, `Markable(string id)` (Team tab, `TeamRow` ids), `MarksChanged()` (closes the picked person, refreshes), the card written while `_table.Marked > 0` and nothing is picked: title "N ticked", "M of them hidden by the filters" when any, one section per action with what it reaches, who is left out grouped by reason, the cost, and its button; the rise keeps the 3 to 20% selector (`BulkRaiseRules`), the exam has a certificate selector; money and lay-off ask first with `TeamBulkRules.Names(..., 10)` in the body (`GameConfirm.Show`); each runs the director's one-person action per id (`GiveRaises(ids, bp)`, `Course(id, slot)`, `SetWork(id, (int)Wants)`, `Promote(id)`, `Exam(id, cert)`, `AddClause(id)`, `LetGo(id, false)`) inside one `Do`, counts a false result as `Refused`, and leaves a result line (green) until the ticks change.
- Consumes: `TeamFlag` (Task 4), `DataTable.Markable/MarksChanged/Marked/IsMarked/MarkShown/ClearMarks`, `Do` with `_acting` (Task 1).

- [ ] **Step 1: Write the failing rule checks** (EconomyCheck): `Why(Rise, p rested)` = Rested; `Why(CourseA, p on course)` = OnCourse; `Why(Promote, p rating 3)` = NoPromotion; `Why(Wish, p content)` = AlreadyWished; `Why(Clause, p with clause)` = HasClause; `Why(LayOff, p on notice)` = Leaving; a plan with 3 reached (cost 100 each, one hidden), 1 rested, 1 refused: `Reached 3, Hidden 1, Left 2, Cost 300, Reason(Rested) 1, Reason(Refused) 1` (Review Focus 3); `Names({"A","B","C"}, 2) == "A, B and 1 more"`.
- [ ] **Step 2: Write the failing source checks** (ContractCheck): the marks card counts ids not in the team as `Gone` and never throws (`PersonOf(id) == null` path, Review Focus 4); every bulk button that costs money or lays off goes through `GameConfirm.Show` with `TeamBulkRules.Names(`; the bulk loop sits inside one `Do(`; `_table.Filtered` refreshes only when `_page == PageMoves`; broken copies (a direct `_director.LetGo` without confirm; `Filtered` refreshing always) rejected.
- [ ] **Step 3: Run both checks.** Expected: build errors.
- [ ] **Step 4: Implement.** The pay page keeps the switches (match rivals, assign per firm) and the match note; the overview's Pay button opens it under the new key. With nothing ticked the overview is as today, except that no count of those shown is printed: Change roles reads the rows shown when it is pressed (`_table` shown ids), so the card does not change with a filter click. The all box ticks those shown (the kit's `MarksHead`, as Company › Staff).
- [ ] **Step 5: Run ContractCheck, EconomyCheck, mod build.** Expected: PASS, known failures only, `0 Fehler`.
- [ ] **Step 6: Commit** `Tech: ticks and bulk actions on the team tab`.

### Task 6: Each sub page shows what its actions need

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/PromotionSteps.cs` (game-free), `Assets/Mods/RealLifeOverhaul/Scripts/Tech/People/RolesApp.Pages.cs`
- Modify: `RolesApp.Team.cs` hooks only: in `WriteCareer` the promote line (356-360) becomes `WritePromotion(box, person, day, year)`, the rises (361-374) `WriteRises(box, person, day)`, the courses line (382-385) `WriteCourses(box, person)`; in `WriteContract` the wants line (471-472) `WriteArrangement(box, person)` and the clause line (478) `WriteClause(box, person)`; in `WriteFile` after the title `WriteAttention(box, person, day, year)`; `EconomyCheck.csproj` (link PromotionSteps.cs)
- Test: `RealLifeOverhaul.Build/EconomyCheck/RolesTeamChecks.cs`, `RealLifeOverhaul.Build/ContractCheck/RolesTeamChecks.cs`

**Interfaces:**
- Produces: `public struct PromotionSteps { public bool RatingMet, DaysMet, SkillMet, LevelLeft, NotLeaving, WindowOpen; public int Rating, RatingNeeds, NextReview, Days, DaysNeed, Skill, SkillNeeds; public bool All => ...; }` and `public static PromotionSteps PromotionSteps.Of(Profile p, int day, int year, int mainPoints)` with the same numbers as `TalentRules.CanPromote` (`Rating >= PromoteRating`, `day - LevelDay >= Scaled(PromoteDaysInLevel, year)`, `mainPoints >= LevelSkillLeast[Level + 1] - 5`, `Level < Def.MostLevel`, `NoticeEnd == 0`, `PromoteEnd >= 0`).
- Consumes: `TeamFlag`/`TeamStateRules` (Task 4) for the File page's attention list.

- [ ] **Step 1: Write the failing checks** (EconomyCheck): for 200 generated profiles over days and levels, `PromotionSteps.Of(...).All == TalentRules.CanPromote(...)`; a profile at Level 1 (the next band `LevelSkillLeast[2]` is 55) with rating 3, 120 days at the level in a 365-day year, main 48: `RatingMet false, Rating 3, RatingNeeds 4, Days 120, DaysNeed 180, Skill 48, SkillNeeds 50, SkillMet false`.
- [ ] **Step 2: Write the failing source checks** (ContractCheck): `WritePromotion` writes three `box.Check(` lines from `PromotionSteps.Of(`; `WriteRises` names the wage now, the going rate and the wage after (`reallife_roles_rise_line` with `now`, `going`, `after`); `WriteCourses` names each skill's value (`TechText.Score(p.A)`, `TechText.Score(p.B)`); `WriteArrangement` explains the morale effect and, when `person.Game != null`, why From home is not offered; `WriteClause` explains the effect before it is added; broken copies (no going rate on the rises; From home reason missing) rejected.
- [ ] **Step 3: Run both checks.** Expected: build errors.
- [ ] **Step 4: Implement** with new keys (en, pt, zh-cn): `reallife_roles_promo_rating` ("Rating {have}, needs {need} (next review on day {day})" / met "Rating {have} of {need}"), `reallife_roles_promo_days` ("{have} of {need} days at {level}"), `reallife_roles_promo_skill` ("Main skill {have}, needs {need}"), `reallife_roles_rise_line` ("Paid {now} an hour, the going rate is {going}. A rise of {percent} makes it {after}."), `reallife_roles_course_line` ("{skill} {score}: a course adds {gain} points for {fee}"), `reallife_roles_work_effect` ("Where they work only moves morale: {met} when it is what they want, {unmet} when not, a little each day."), `reallife_roles_work_why_no_home` ("People the game employs work in the building, so From home is not offered. It is for people on the mod's payroll: post a From-home ad to hire them."), `reallife_roles_clause_effect` ("A restraint clause adds {percent} to the pay, rivals approach half as often, no rise or promotion for {days} days, and it stays in the contract."), `reallife_roles_attention_title`. The File page lists every attention flag of `TeamRow`'s set with its words.
- [ ] **Step 5: Run ContractCheck, EconomyCheck, mod build.** Expected: PASS.
- [ ] **Step 6: Commit** `Tech: career, contract and file pages show what their actions need`.

### Task 7: The interview wish kept, two faults of the RLO interface face

**Files:**
- Modify: `Tech/People/TalentModel.cs` (`public int Wish = -1;` with a comment), `TalentStore.cs` (append `.Add(p.Wish)` and `Wish = x.Int(-1)` last), `TalentRules.cs` (`Wants` returns `(Arrangement)p.Wish` when `p.Wish >= 0`), `TechDirector.Hiring.cs:336-342` (the hired profile takes `p.Wish = s.Want`), `Ui/Work/RolesLive.People.cs` ("Last review" shows the last review's rating without the next review day as its date; the File tab's going pay converted with `PaidWage.Cents(p.Going, Prices.Level, 0)` for game employees as the list does)
- Test: `RealLifeOverhaul.Build/EconomyCheck/RolesTeamChecks.cs`

**Interfaces:** none for later tasks.

- [ ] **Step 1: Write the failing checks:** a profile with `Wish = 2` gives `Wants == Remote` whatever the seed; `Wish = -1` gives today's roll; a talent file written and read back keeps `Wish`; a line written without the field (drop the last value) reads `Wish == -1`; source: the hire copies `s.Want` into `Wish`; the kit's "Last review" no longer uses `p.ReviewDay` as its date; broken copies rejected.
- [ ] **Step 2: Run EconomyCheck.** Expected: FAIL / build error.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run EconomyCheck and the mod build.** Expected: known failures only.
- [ ] **Step 5: Commit** `Tech: hired people keep the wish they named, kit review and going pay fixed`.

### Task 8: Docs and the Guide

**Files:**
- Modify: `RealLifeOverhaul.Build/docs/game-ui.md` (new section 50: the filter panel in the kit, `PinsFollowFilters`, the selector's late pick, the press clock), the feature doc that covers Open Roles (`docs/features/` file naming Open Roles; find it with a search for "Open Roles"), `README.md` (one line for the Team page), locale values of `reallife_guide_tech_people` in en, pt, zh-cn (the raise for everyone shown is now ticks plus the rise; the filter panel; the arrangement only moves morale; From home only for the mod's payroll)

- [ ] **Step 1: Write the docs.**
- [ ] **Step 2: Run the locale check and StandardCheck.** Expected: no new locale faults (26 known before), `ALL CHECKS PASSED`.
- [ ] **Step 3: Commit** `Tech: docs and guide for the new team page`.
