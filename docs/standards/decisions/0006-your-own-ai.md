# 0006: Your own AI: RLO Texts' cards may go to an AI service the player chooses

**Status:** Accepted. **Date:** 20 October 2026.

## Context

RLO Texts' packs ([0005](0005-rlo-texts-local-model.md)) are small models: a player with a ChatGPT plan, an API key of a service, or a larger model in Ollama or LM Studio can have better words than a pack gives, and a player whose PC is too slow for a pack can have words at all. A service on the internet is the player's own account and the player's own data, and it can be slow, refuse, run out or go away.

## Decision

The mod can send the card RLO Texts builds for its pack, with the same system turn, to an AI service the player chooses (`Texts/TextProviders`), and reads the reply through the same checks (`Texts/TextCheck`). It is off unless the player chooses a service. Every service but ChatGPT is reached with the player's key by one client: the OpenAI-compatible chat API, or Anthropic's Messages API (`Texts/TextServiceRules`). ChatGPT is reached through OpenAI's Sign in with ChatGPT for open-source apps (`Texts/TextChatGpt`, `Texts/TextSignIn`). GitHub Copilot is not offered: GitHub documents no way for an app of its own to call it, and signing in as another app would pass the mod off as that app. A Claude subscription is never offered: Anthropic's terms forbid its sign-in in other apps.

## Consequences

- With a service chosen, each card leaves the PC: who speaks, the place, the time, what happened, the last lines of the thread and what the player typed. The options and the Guide say so; Ollama and LM Studio stay on the PC (only 127.0.0.1 is accepted for them).
- Keys and tokens are kept in one file per Windows user, sealed with Windows' protection of the user's data (`Texts/TextKeys`), never in a save, the options or a log; every log line of the runner goes through `TextServiceRules.Clean`.
- The runner (`Texts/TextService`) has its own queue and at most two requests in flight, each within the time left to its deadline and at most six seconds, on worker threads; the game's thread only hands words over. After a fault it rests and the hub falls back to the pack, then to the written line (`Texts/TextsHub`).
- In a Going Public session nothing shared (the shared feed and paper, which must agree on every machine) is ever sent to a service; only the player's own lines are, and nothing new goes over the session's network.
- The checks drive the whole path offline against pretend services and a pretend sign-in server (`EconomyCheck/TextsServiceChecks.cs`).

## Addendum, 8 December 2026: the service gets through and writes better

The owner's log showed little of a larger model in LM Studio: its words were mostly thrown away before anyone saw them (a thinking model ran out of its 300 tokens or its six seconds, a "!" or a dash was refused), and the pack's or the written line was shown instead. Now:

- **Thinking off on this PC.** Ollama and LM Studio (`TextProviderInfo.ThinkOff`) are asked not to think: `"reasoning_effort":"none"`, the chat template's `"chat_template_kwargs":{"enable_thinking":false}`, and Qwen3's ` /no_think` at the end of the system turn for a model whose name holds "qwen3"; the reply may take 120 tokens (`TextServiceLocal`). A program that refuses a field of the switch has the whole switch left out from the next request on (the reasoning field, as before), and the reply gets its 300 tokens again. A model that thinks anyway has its `<think>` taken off as before (`TextServiceRules.Unthought`). The services on the web are sent what they were.
- **More time for a line asked ahead on this PC.** A request of background priority to Ollama or LM Studio may take 20 s; every other request still at most six seconds, never past its deadline (`TextServiceLocal.Limit`).
- **Mended before the check, the service's words only.** `TextServiceNormal` makes "!" a full stop ("!?" a question mark, "！" a "。"), a dash a comma, drops the Spanish "¡" and quotes around the whole line, and cuts a line too long, or one that stopped at its most tokens (the chat API's `finish_reason` "length", now marked `TextJob.Cut`), back to its last whole sentence that fits. It only takes marks away or swaps them and keeps a space where two figures would meet, so it never makes a figure the card does not have; numbers, filter words, repeats and the rest are still the checker's. The pack's words are never mended (its grammar already keeps "!" and dashes out).
- **A prompt of its own.** The service's system turn is no longer the pack's (`TextServicePrompt`): it explains the card's lines, asks it to reply to the history's last line and pick up one concrete detail from it, welcomes an opinion, a feeling or an everyday observation, forbids new amounts, times, appointments, promises or events, keeps the language rule (the sentence naming a language other than English, as before), and gives two short examples of the kind of message asked: a post (also a review and the paper), a comment or reply, or a text, direct message or spoken line. The pack's card, system turn and prompt are byte for byte as before; the contract fixtures did not change.
- **The log says how it went.** Every game hour Player.log gets one line, whatever Developer diagnostics says, once anything a model could word was shown: how many lines your own AI, the pack and the written line showed and their share, why the written lines were shown (refusals by rule), and how your own AI's answers fared (passed the check, mended first, refused by rule, missed as slow or failed) (`TextShown.Hourly`). With Developer diagnostics on, each request also gets a line when it ends: its intent and key, where the words came from, the words or why there are none, and why your own AI did not word it (`TextsHub.ServedLine`).

The checks: `EconomyCheck/TextsOwnAiChecks.cs` and `TextsOwnAiHubChecks.cs` (`--own-ai`). Whether a given LM Studio or Ollama build reads `reasoning_effort` "none" or `chat_template_kwargs` was not tried against a real one; a refusal of either leaves the switch out, and a reply that still thinks is stripped as before.

## Rules

[RLO-PERF-001](../performance.md#rlo-perf-001-an-idle-feature-costs-one-comparison-a-frame), [RLO-MP-004](../multiplayer.md#rlo-mp-004-same-inputs-same-answer), [RLO-MP-007](../multiplayer.md#rlo-mp-007-nothing-new-that-an-older-or-absent-rlo-cannot-read), [RLO-ARC-009](../architecture.md#rlo-arc-009-fail-safe), [RLO-ARC-012](../architecture.md#rlo-arc-012-no-dependency-beyond-the-game).
