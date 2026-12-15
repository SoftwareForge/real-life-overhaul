# Rota smoothing: a threshold with a memory (design, 2026-12-15)

Approved by the owner on 2026-12-15 ("Ja, Entwurf so umsetzen").

## Why

The planner is deterministic, but it reacts to small changes in what it reads: one more customer in one hour of the forecast changes the advice for 40 of 300 generated businesses. So nearly every day it can find a better plan, sometimes with new people, and two days later name those people as the ones the business does better without. The owner wants the advice to lean towards one person too many rather than one too few, and to stop hiring today and letting go the day after tomorrow.

## Goals

- Never name somebody hired in the last 14 days as somebody to let go or to replace.
- A hire once advised stays advised for 7 days while it brings at least half of what a hire must bring.
- For 7 days after a plan was written, the overview shows a new better plan (yellow) only if it brings twice what it otherwise must.
- The memory is kept per business in the save.

## Non-goals

- No change to the rota itself, to the order of plans, or to the page's own recommendation of "Best with the people you have".
- No new texts on the page. The self-check line in the log names a held hire.

## Approaches

- **A, a threshold with a memory (picked).** Lower the bar for advice already given, raise it for undoing advice. Small, explainable, keeps the planner unchanged.
- B, smoothing the inputs (forecast averaged over days). Would steady everything but hides real changes and touches the reading of the game.
- C, a fixed "change only every N days". Simple, but stale after a real change (somebody leaves).

## Design

- `RotaHold` (new, game-free): per business the day and number of hires last advised in full, the staff count then, and the day a plan was last written. `Held(place, day, staff)`: the hires still held, which is the number advised less the people taken on since, for 7 days. `Hurdle(place, day)`: a plan was written in the last 7 days. Its own save line `reallife:economy_rota_hold`. Moved with the business (`BusinessMoves`). Entries past their days are not written.
- `RotaWorker.Fresh`: hired within 14 days (`EmployeeInstance.dayHired`). `RotaLadder.MayGo` (better without) and the Replace pick skip them.
- `RotaShop.HireHold`: set from `Held` before the ladder begins. In `Hired`, the k-th hire with k ≤ HireHold needs half of `Need`. A rung that only passed by the half is `RotaRung.Held`, and the self-check accepts it like a hire for security.
- After every finished ladder, the hires of the recommended rung that were not held renew the memory when they are at least as many as held, or the memory has run out.
- After every rota written (not a test), the day is the business's last written day. `StaffSurvey.Hurdle` doubles `BetterLeast` in `StaffSurveyStatus.Better`.

## Builder's calls

- The memory counts hires per business, not per group: group numbers change when stations are added or sold. A hire held for one group may be taken up by another.
- A manager's rota written counts as a plan written.
