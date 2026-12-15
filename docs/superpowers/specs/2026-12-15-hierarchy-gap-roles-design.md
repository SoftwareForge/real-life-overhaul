# Staff gaps: count real need, fill matching roles

## Why

In play, 24H Fitness UT kept "Staff to keep" at 12 while it runs fully with 8 (two stations, every hour covered). Every day:

1. Its manager escalated the gap "8 of 12".
2. The COO, Joyce Brown, moved the highest-skilled people from stores with staff to spare. These were security guards from the electronics, clothing and jewellery shops.
3. The owner moved them back.

Switching the manager's "Replacing staff" off did not stop it, because the gap watch ignores that switch.

Two gaps in the rules let this loop run. A person fit a place when any of their skills matched any of its business type's staff skills; nobody checked whether the place has a station for their main role. And the gap was a pure head count against the keep number.

## Decisions (owner, 2026-12-15)

1. **Roles.** Gap filling takes only people whose main skill is wanted at the place. This applies to the place's own board, the region's boards, moves and the owner's "Fill" presses.
2. **Switch.** With "Replacing staff" (ManagerTask.Hiring) off, the place raises no gap escalation. An open one is cleared.
3. **Keep above need.** Both parts are wanted:
   - a) The gap counts only what the staff planner says the place can use.
   - b) The manager page says so when the keep number is above that.

## Approaches

- **Read the need from the staff planner's survey (chosen).** Each business already gets a background `StaffSurvey` with the hires the rota ladder recommends, by role. This is exact, but it is only known while the planner runs and its survey matches today's staff.
- **Estimate from stations and opening hours.** Open hours × stations / 40 per head. This needs no planner, but it reads 10 for the gym that runs with 8, so it would still move two people.
- **Only the role check.** This is the smallest change, but a keep number above need would then be escalated to the owner every day, because the gap can never close.

## Rules

- **Need known:** the survey is ready and its roster equals the place's staff now. The target is min(keep, staff + recommended hires), and the wanted roles are the survey's hires by role, each with its count.
- **Need not known yet,** for example when the staff just changed:
  - The last known target and roles of the place are kept and used. They live in memory only.
  - With none known, there is no gap. The watch leaves the gap escalation as it stands; nobody is hired or moved.
- **Staff planner off:** the target is the keep number, as before. The wanted roles are the skills the place's stations take, matched against the person's main skill.
- **Each person taken** uses up one count of their role. A place with no station for someone's main skill never takes them.
- **Needed now,** for the hint: staff minus those the best week gives no hours, plus recommended hires. The hint shows when keep is above it.

## Left to the builder

File names, the hint's wording, and the check layout. New logic goes into new files: a game-free `GapNeedRules`, and a director partial for the glue. Existing files get small call-site edits only.
