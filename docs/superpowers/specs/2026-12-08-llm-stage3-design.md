# LLM texts stage 3: richer cards for Your own AI (design)

## Why
Owner (2026-12-08): Flare posts read empty and replies miss the point, even with a good local model (LM Studio, Llama 8B). Stages 1-2 made the own AI's words reach the screen (thinking off, mending, own prompt, visible post on comments, capitals). The remaining cause is content: a city post's card says little more than "people in X are talking about weather", the speaker has no persona beyond a style word, DMs carry only the last message, and some city posts are never worded by a model at all. Success: posts and replies that sound like a particular person reacting to a particular thing, without made-up figures, and the hourly log shows the own AI's share does not drop.

## Goals
- Your own AI's card carries, on top of today's card:
  - **Persona** of the speaker (traits line): with Living population and Flare in the city, the real resident's status, line of work / employer name, household (partner, children), interests, favourite business; without them, what exists (persona kind, age, district). Coloring only: the prompt says never to list it.
  - **Post facts** (facts line): weather as the city's real weather (`p.Topic` rain/sunshine, not the rolled written variant), an event's name and whether today or tomorrow, an election's candidate.
  - **DM history**: up to 3 earlier messages of the same thread before the one being answered, with the words shown.
  - **Reaction** on `citizen.reply.words`: the game's chosen reply kind as a fact.
  - **New post kinds** (owner: include them): accident, market, policy, fire, visit city posts get service-only intents, so Your own AI words them; the written lines stay the fallback; the pack is never asked for them.
- Prompt (`TextServicePrompt`): explanations for traits and facts, "answer only the last line" for histories, and the rule: harmless everyday detail may be invented; no figures, times, names of people, businesses, places or events that are not on the card, also not spelled out. Examples gain traits, a fact, a reaction and a three-line history.

## Non-goals
- The pack: its cards (data v6, `TextsCardsV6.jsonl`, `--texts-spec`) stay byte-identical; no contract v7, no training (owner: own pack training is a separate later project).
- Comments' visible post: already done in stage 2.
- No change to which posts appear, when, or their counts.

## Anti-goals
- Made-up figures getting through: persona and facts carry no digits (no wage, savings, hours); the checker allows every digit run on the card.
- More refusals or a lower own-AI share (watch Number/Long/Repeat in the hourly line).
- Re-asking kept lines: persona/facts never go into `TextKept.About`.
- Silent truncation of the system turn: every new line has a length cap; whole request stays ≤ ~1000 tokens (LM Studio 4096, Ollama 2048 context).

## Constraints
- Service-only slots modelled on `TextRequest.ServiceHistory`/`AddServiceLine`: e.g. `TextRequest.ServiceFacts`, `TextWho.Persona`, appended only in `TextsHub.ToService`; the pack card, the fallback and the spec writer never see them. Existing guard (`FlareSeenPostChecks.cs:252-259`) extended to the new fields.
- Costs: O(1) per request plus a few short strings; DM history at most one pass over the DMs when the player writes; nothing per frame.
- Privacy: only game data; DM history sends up to 3 more of the player's typed messages to the chosen service (local for LM Studio; a cloud service if the player chose one). Cards are never logged.
- New service-only intents: written lines exist and stay the fallback; the checker's rules apply as for other posts; `TextShown` hourly line counts them like others.
- Files ≤ ~500 lines; short English comments; tests in EconomyCheck; locale rule (new keys appended at the end of en/pt/zh-cn via locales.py, de.json never by hand).

## Approaches
1. **Service-only content, pack untouched** (chosen by the owner): immediate gain for Your own AI, no risk to existing packs.
2. Service-only plus a v7 contract proposal for upstream: extra work without gain until upstream retrains (not chosen).
3. Own pack training: separate, larger project (parked; owner wants to learn the process some day).

## Decided by the owner
- Approach 1; include accident, market, policy, fire, visit posts; the content list above as written.

## Left to the builder
- Exact field names, caps per line, the wording of the prompt rules and examples, which persona items fit the cap and in which order, the new intents' names and must-lists, the `when` of a post set to its appear time if cheap (research side note).

## Research
`C:\Users\michl\AppData\Local\Temp\claude\s\773934796401\scratchpad\llm-stage3-research.md` (file:line references for every item; copied into the plan's workspace) and `.superpowers/research/2026-12-08-llm-messages.md`.
