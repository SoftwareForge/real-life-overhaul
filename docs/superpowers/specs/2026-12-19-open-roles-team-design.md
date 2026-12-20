# Open Roles › Team: see who needs you, act on many at once

## Intent

The owner runs about 114 professionals through Open Roles › Team (the game-styled face, `Tech/People/RolesApp*.cs`; the RLO
interface face `Ui/Work/RolesLive*` is off for them). Today the page answers almost nothing where it counts: the list has no
role skills, "State" says "Settled" for someone whose arrangement wish is unmet, every person has to be opened and walked
through File, Career and Contract one by one, the raise buttons show neither the wage nor the going rate, the course buttons
not the skills, promotion texts state the rule ("a rating of 4") instead of what is missing, there is no bulk action but a
raise, and each press takes 1 to 2 seconds. The owner: "the base is good; the design around it frustrates".

Success: from the list alone the owner sees who needs attention and why, narrows it with the game's own filter panel, ticks
the people and acts on all of them at once; a person's sub page shows the figures the action on it depends on; no press is slow.

## Goals

1. **The list** shows Name, Role and level, Main skill, First skill, Second skill, Pay against the going rate, Morale and
   State (Business moves to a filter; 8 of the 9 columns).
2. **State says what needs attention**, most urgent first, with a count of the rest ("Wants Hybrid +2"). Today's order stays
   (rival offer, leaving, asks for a rise, promotion open, exam or course, off sick, no desk or shift, near burnout); added:
   the arrangement wish not met and pay 5% or more under the going rate. The order (owner): first what has a deadline (rival
   offer, leaving, asks for a rise, promotion open), then problems (off sick, no desk or shift, near burnout), then the wish
   not met, then pay under the going rate, last an exam or course under way. "Settled" only when nothing is open.
3. **The game's filter panel.** My Employees' `employeeFilterPanel` (`UI.Elements.TogglePanel`, its funnel button and
   `filterBadge`) copied into the mod's table frame as a reusable kit part (`GameUi.TableFilterPanel`): groups of switches
   the app names, each with the number of rows it would leave, the badge counting switches on. Within a group a row passes
   one switch on (or), across groups all (and), as the game's panel does. Open Roles › Team is its first user; Company ›
   Staff can take it later. Groups for Team: *Needs attention* (wish not met, under the going rate, promotion open, asks for
   a rise, rival offer, leaving, near burnout, no desk or shift), *Can be given* (a course, the exam, a rise: the rest is
   over), *Works* (on site, hybrid, from home). The business drop-down stays; the old state drop-down goes (the panel
   holds its kinds).
4. **Ticks and bulk actions** with the game's boxes (`DataTable.Markable`, as Company › Staff). While rows are ticked and
   no person is open, the white card says how many and offers: a rise (3 to 20%, as today's Pay page); the first or the
   second skill's course; each person's arrangement set to their wish; promotion for those it is open to; the exam, for a
   certificate picked in the card (as Company › Cover's insurer), reaching those who may sit that one; a restraint clause;
   lay off. They act on every ticked row, also those a filter hides now, and the card says how many of them are hidden;
   a lay-off and anything that costs money lists the names before it asks to confirm. Each says first how many it reaches, who is left out and why (grouped: "4 rose lately"), and
   what it costs (a month's pay, the courses' fees). They run the director's existing one-person actions, so the rules stay
   as they are; a person whose action is refused (no money left, the rule) is counted with those left out.
   With nothing ticked the card is today's overview: the switches (match rivals' offers, a manager assigns roles at each
   firm) and Change roles (it picks the best fit among those shown, so it keeps acting on those shown); the Pay page's raise
   for everyone shown moves to the ticks (the all box ticks those shown). The card no longer depends on what the filters
   show, so a filter click builds the table once.
5. **Each sub page shows what its actions depend on** (the three pages stay: one page of everything is too much to read
   when a single fact is sought):
   - *Career:* each course button with the skill's name and its value now, the points it would add and its fee; the rises
     with the wage now, the going rate and the wage after; promotion as checks, each met or what is missing: "Rating 3,
     needs 4 (next review on day 212)", "120 of 180 days at Senior", "Main skill 48%, needs 50%".
   - *Contract:* the arrangement and their wish, and what the arrangement does (only morale: +4 met, −3 not, a point a
     day towards it); for someone the game employs, why From home is not offered (they work in the building; From home is
     for people on the mod's payroll, hired from a From-home ad); the restraint clause's effect before it is added (+3% pay,
     rivals approach half as often, no rise or promotion for 14 days, it stays) and, once in, that it is in.
   - *File:* everything that needs attention, the last review and the going rate.
6. **Fast.** Measured first (a stopwatch that also runs while the menu pauses the game: around the Team refresh, split
   into writing the rows, the table and the card, and around the arrangement selector), then: one refresh per press (today
   two), one table build per filter click (today two), and the arrangement selector no slower on the tenth pick than on the
   first. Aim: a press under 100 ms with 114 people, one log line per press in verbose mode saying so.
7. **Two small faults on the way:** the wish an applicant names at the interview is the wish they have once hired (today it
   is rolled again with another seed and id); the RLO interface face's "Last review" shows the last review, not the next
   one, and its going pay is converted to city prices as the list's is.

## Non-goals

- Hybrid with real office and home days (a project of its own, after this one: seating, the rota and the game's demands).
- From home for people the game employs, and taking a restraint clause out again (explained on the page, not changed).
- A rebuild of the RLO interface face (`RolesLive`) beyond fault 7, the Applicants tab (a separate session) and the filter
  panel on Company › Staff.

## Anti-goals

- A card that becomes a wall of text: each sub page keeps to its own actions and the figures they need.
- Any change to the rules (morale, ratings, wages, promotion): the page tells them, it does not move them.
- A page slower than today, or a bulk action that bypasses the rules of the one-person action.

## Constraints

The repo's house rules: no splitting or rebuilding of existing files (new files, small hooks); no Harmony; C# 9, no LINQ;
files up to about 500 lines; CRLF and BOM kept; new locale keys only in en, pt and zh-cn, at the end, starting `reallife_`;
game-free rules checked offline (ContractCheck, EconomyCheck), each source rule also on a broken copy; docs updated
(`game-ui.md`, the feature doc). The 9-column table limit.

## Approaches

**Filters.** A: more kinds in today's state drop-down (small, but one condition at a time, not the game's filters). **B
(picked):** the game's My Employees filter panel as a kit part, combinable switches with counts, the game's look,
reusable for Company › Staff. C: switches in the white card while nobody is picked (cheap, but the card is where people
and bulk actions stand). B because conditions combine ("under the going rate" and "wish not met") and it was the agreed
step 2 of the ticks plan.

**A person's pages.** One page with everything was considered and dropped by the owner (too much to read when one fact is
sought); the three pages stay and each gains the figures its actions need.

**Hybrid.** Making it real (home days that free the desk) is a medium project (seating, home hours and pay, the rota's
free days, the game's own hour demands); kept apart.

## Decided by the owner

The game's filter panel (B); ticks and filters built into this page now; three sub pages; Hybrid later; From home and the
restraint clause explained, not changed; the old Pay raise moves to the ticks, the switches and Change roles stay on the
overview; bulk actions reach every ticked row, hidden ones said; under the going rate from 5%, in the order above; the
exam by a certificate picked in the card.

## Decided by the builder (marked for the owner's review)

- The interview wish fix applies to hires from now on; people already employed keep the wish they have.
- The filter panel's switches are kept until the game is closed, as the table's other filters are.

## Left to the builder

Column widths and short headers; the exact words of the texts; how the panel's copy is laid out inside the frame (its
heading and switch templates, the funnel button's place); the order of the bulk actions in the card; the state's "+N" form.
