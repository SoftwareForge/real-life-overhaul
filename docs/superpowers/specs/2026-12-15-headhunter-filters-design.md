# Headhunter standard filters: design

## Why

When a player switches a headhunter plan to another job type, the game clears every deal breaker. A player who always recruits with the same deal breakers has to tick them all again for every switch.

The game means to clear them only when the new job type has other deal breakers. It decides that with `HeadhuntersRecruitingTab.SelectSkillToRecruit`, which compares two `string[][]` by reference. `HeadhunterHelper.GetDealBreakersForSkill` builds a new array on every call, so the comparison is always "different" and the list is always cleared.

## Decided (by the owner)

- **Standard filters:** one list of the deal breakers the player wants, kept for all headhunter plans. Ticking a box adds it to the list and unticking removes it.
- **What the player sees:** on every job type, every listed deal breaker that the type has is ticked. New plans start with the list too.
- **Saved:** the list is kept in the save.

## Approaches

1. **Harmony prefix on `SelectSkillToRecruit`:** not allowed. RLO-ARC-011 (ADR-0001) forbids Harmony patches.
2. **A listener on the job-type drop-down:** the game removes all of the drop-down's listeners whenever the page is set up (`SetUpEmployeeTypeSelectorPanel`), so it would be lost again and again.
3. **Watching the open page (chosen):** a small timer, like `Ui/Employees/PickedCount`, holds the plan shown to the list. The list learns from the page's own toggle event (`HeadhuntersDealBreakers.onDealBreakerToggled`, which fires only on the player's click) and the Clear all button. A first version learnt from changes between two looks; review showed that a game clear (the same job type picked again, a quick switch there and back, a change of headhunter) would then pass for the player unticking, so that version was dropped.

## Rules

- A plan that is recruiting is not touched; the game shows it read-only.
- A plan with no headhunter assigned is not touched.
- **Learning.** Only from the player's clicks: a tick adds, an untick removes, Clear all removes every deal breaker of that job type. The hooks are set once BizMan shows a business, so a click on the page is never missed.
- **Holding.** The plan shown gets the listed ones its job type has while they fit its recruitment points: those already ticked on it first (so a fresh tick is never pushed out), then the others, each in the game's order. The pick is made again for another plan, job type, points or list. A listed one that does not fit stays on the list.
- **First look.** Before the player has any list (a save from before, or a new game), the first plan seen (or clicked on) gives the list. Other plans then follow it.
- **Writing it back.** The result goes to the plan (`dealBreakerTypes`) and the page (`toggledDealBreakersTypes`, `SetDealBreakersForSkill`), and the points bubble is updated (`SetPointsUsed`, a private method in the contract, optional).
- **Save line.** The key is `reallife:headhunter_filters`, as `v=1^type^type...`. If the line is missing, there is no list yet.

## Left to the builder

- Names and files: rules and store go in a game-free file under `Scripts/Ui/Headhunters/`, the watcher next to it.
- Caps: at most 64 deal breakers on the list.
- Checks: EconomyCheck, the rules plus source checks.
