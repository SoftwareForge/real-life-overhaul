# Call log in the game's Contacts app, and calls with more context for Your own AI (design)

## Why
Owner (2026-12-13): calls rarely make sense; LM Studio will run with a 32k context, so cards may carry much more, and once a call ends it is gone from view. The owner plays with the game's own screens (RLO interface off). Two causes were found:
- **Kept, not shown:** the mod already saves every call's lines for every contact (`Phone/Contacts/TalkLog`, save key `reallife:contactstalk`, 30 lines a contact, 40 contacts). Only the RLO interface's Contacts thread shows them (`Ui/Contacts/ContactsScreen.Read.cs`), so with the game's screens nothing of a past call can be read.
- **Too little context, the wrong card:** typed words on a call (`PersonDialog.Composer` → `Wiring.TextsCalls`) are answered from the Flare DM card `friend.dm.answer` / `partner.dm.answer` ("{first} answers your message on Flare") with only the last 3 lines (`SocialComposerRules.HistoryMost`). Earlier calls are unknown to the model. In the log, Victor Brennan answered the player with "Thanks for checking in on me, **Vic**": the model confused who is who. Mom cannot be typed to at all ("no pack has a card that answers what is said to Mom").

Success: in the game's Contacts app a contact's past calls stand in their thread between the texts, readable as conversations. With Your own AI (LM Studio), answers on a call follow the whole call and remember the last calls with that person, speak as the right person, and Mom answers typed words too.

## Goals
1. **Calls in the game's Contacts thread** (owner: way 2, layout a): when a contact's conversation is shown in the game's Contacts app, the contact's `TalkLog` lines are put into the thread in time order between the game's texts, grouped into calls. Each call is a block: a header line ("Call · day 203, 18:40", the game's timestamp look) and then the lines as the game's own bubbles (the contact's look for theirs, `playerMessageTemplate` for the player's). **Every contact** is shown (owner), as the log already holds every contact.
2. **A longer log:** `TalkLog.LinesKept` 30 → 100 (owner: more lines, LM Studio runs with a 32k context; about ten calls of a friend; the worst case 40 × 100 × 200 characters stays under a megabyte in the save, typical saves far less). Format and save key unchanged, so old saves load as they are.
3. **More context for Your own AI on a call** (friends, partner, Mom), on the service's card only:
   - the **whole current call** (up to its kept lines, `SocialComposerRules.LinesKept`, raised from 8 to 20), not only the last 3;
   - **earlier calls** with this contact, from `TalkLog`, newest first as far as the size budget allows, each marked as earlier ("an earlier call, N days ago");
   - **clear roles:** a card for a call, not a Flare message, that says who the speaker is and who the caller (the player) is, so the model never addresses the player by the speaker's name.
4. **Mom answers typed words** with Your own AI: a card only the service knows. Without Your own AI up, Mom's call stays as today (her two answers).

## Non-goals
- The pack and its cards: unchanged (data v6, contract, spec writer byte-identical). The pack keeps answering friends and partner from `friend.dm.answer` / `partner.dm.answer` with 3 lines, as today.
- The RLO interface's Contacts screen: it already shows the log; it only gains the longer log for free.
- Which lines are logged: unchanged (`TalkLogGame.Page` / `Said` already log every contact's call).
- Roommate calls and the services' desks get no typing; they appear in the thread only because the log already has them.
- No sharing in Going Public beyond what the log does today.

## Anti-goals
- A broken game Contacts app: if anything in the injection fails, the game's own thread must show exactly as without the mod (FeatureGuard, fail-safe RLO-ARC-009).
- A live call's lines doubled: while a call runs in the Contacts app, its own lines are not also shown as a block; the block appears once the call has ended.
- Truncated requests: the call card with its extra context must fit the provider's context; Ollama (2048) keeps today's small card.
- More refusals or a lower own-AI share for `*.call.answer` than `friend.dm.answer` had (hourly `TextShown` line).
- Figures made up from context: the checker allows only digit runs that are on the card, as today.

## Constraints
- House rules: no refactor or split of existing files; new code in new files (partials); files ≤ ~500 lines; English comments; tests in EconomyCheck (new check files, new mod files listed in `EconomyCheck.csproj`); StandardCheck and ContractCheck green; locale keys appended only to en/pt/zh-cn.
- Game members touched (`ContactsApp.ShowContactMessages`, its templates, `TextMessage` time) go through `GameContract` with a `GamePart`, so ContractCheck and the game-update check see them.
- Cost: nothing per frame; a thread's blocks are built when the game shows a conversation (one pass over ≤ 60 lines); the context is built once per typed message.
- Privacy: as stage 3. Up to the earlier calls' lines (the player's own choices and typed words among them) go to the chosen AI service; with LM Studio that stays on the machine. Cards are never logged.

## Approaches
Where the past calls are shown (the only real choice; storing and context each had one sensible way):
1. Own phone app "Calls", InfoBox-based like the Company app: independent of the game's Contacts app and safest against game updates.
2. **In the game's Contacts app** (chosen by the owner: the last game update is months old, the risk is acceptable), as (a) blocks in the thread (chosen) or (b) a "Calls" button opening a list.
3. Both: app plus link; most work and the risk of 2.

Storing: the existing `TalkLog` (found during design), no new store. Context: the stage 3 pattern of service-only slots (`TextRequest.ServiceHistory`, service-only intents found by `TextIntents.FindService`), so the pack stays untouched.

## Decided by the owner
- Scope of typing and context: friends, partner and Mom; Mom also answers typed words with Your own AI.
- The game's Contacts app, calls as blocks in the thread; all contacts shown.

## My calls (owner may correct)
- `TalkLog.LinesKept` 100; `SocialComposerRules.LinesKept` 20.
- Earlier calls on the card: whole calls only, added newest first until the budget is used, at most 80 lines together; shown oldest first, the current call after them.
- A call block starts where the gap to the previous line of the same contact is over 30 game minutes, or where a game text stands between (game-free rule, tested).
- Size budget (owner: LM Studio will run with 32k context, so send more): the context is not assumed but read. For LM Studio, its own model list reports the loaded model's context length (read once when the service comes up and again when the model changes; the builder verifies the endpoint and field, e.g. LM Studio's REST `/api/v0/models` `loaded_context_length`). The call card may then take half of that context minus the reply's tokens, at most 12000 tokens (characters/4 as the estimate). Unknown or unreadable: 4096 assumed, so a card of about 1500 tokens. Cloud services: a fixed 4000-token card. Ollama: only today's 3 lines and no earlier calls.
- Mom's composer is offered only while Your own AI is up and writes the game's language; if the answer misses the hold, her written neutral reaction is shown (as for friends).
- Ollama also gets the new call cards with clear roles (friends, partner, Mom), only trimmed: the last 3 lines of the call and no earlier calls.
- The current call's boundary is hard, not guessed: `PersonDialog` keeps the game minute its call started. The card's current call is the composer's own lines; the earlier calls are the contact's `TalkLog` lines before that minute. The 30-minute rule only splits the thread's blocks, and two calls within 30 minutes may show as one block (accepted).
- A running call shows no block: when the thread is built, lines from the running call's start minute on are left out. The block appears at the next time the game shows the conversation (`ShowContactMessages`); no extra hook on the call's end.
- Every Your own AI service gets the same context (LM Studio, Ollama trimmed, the cloud services), as stage 3 already sends DM history to whichever service the player chose. Nothing changes for players without Your own AI.

## Left to the builder
- How the blocks get into the game's thread: a Harmony postfix on `ShowContactMessages` (or its coroutine `ShowContactConversationIEnumerator`), cloning the game's templates (`timestampTemplate` for the header, the contact message template and `playerMessageTemplate` for lines), placed by sibling index by time against `TextMessage` times; cleaned up whenever the game resets or rebuilds the thread (`ResetMessages`, `ClearChat`, `RemoveMessage`). Find the contact-line template by reflection first (a spike in the game is fine); RLO's game contract and `ContactsKit` show how the mod already reads this app.
- The service-only intents' names (e.g. `friend.call.answer`, `partner.call.answer`, `mom.call.answer`), their situation lines and prompt wording/examples in `TextServicePrompt`, how Mom's `TextWho` is filled (`TextsPhone.MomWho` exists).
- How `WhyNot` answers for a service-only intent (null only when the service is up and writing; the pack's absence is then no reason).
- Mapping a `SocialPerson` to its `TalkLog` contact id, the earlier-call marker's wording, and the exact header key text.
- Docs: `docs/features/social.md` (calls, composer), `docs/features/phone.md` or the Contacts doc (the thread), the Texts README, top-level README.
