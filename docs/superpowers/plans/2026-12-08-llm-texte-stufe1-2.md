# LLM-Texte Stufe 1 und 2 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replies and comments are written against the post text the player actually sees, and the "Your own AI" route (LM Studio/Ollama) stops being silently discarded and gets a prompt that asks it to answer the last history line.

**Architecture:** Flare-side fixes in `Social/Flare/FlareDirector.*` (parent words via `WordsFor`, comments wait for their post's words and are re-asked when the post text changed, card time = comment time). Service-side changes in `Texts/TextServiceRules.cs`, `TextProviders.cs`, `TextsHub*.cs`, `TextCard.cs` (service-only system prompt with field explanation and few-shots, thinking off, limits, normalise before `TextCheck`), plus a source/verdict log. The built-in pack's card and contract stay byte-identical.

**Tech Stack:** C# Unity mod; EconomyCheck (texts checks, `TextsCards*.jsonl` contract), ContractCheck, StandardCheck.

**Spec:** `docs/superpowers/specs/2026-12-08-llm-texte-stufe1-2-design.md`. Research with file:line: `.superpowers/research/2026-12-08-llm-messages.md` (read fully).

## Global Constraints
- The pack route's card, system turn, ChatML and decoding stay byte-identical (contract fixtures `TextsCards.jsonl`, `TextsCardsV6.jsonl` unchanged; existing contract checks pass unchanged).
- Account replies use `parent.Text ?? WordsFor(parent, author)` semantics (visible words).
- A comment is never asked while its post's words are pending; a kept comment whose post text differs from the post's visible words is dropped and asked again; older saves load (old keys read as before).
- Card `when` of a comment = its appearance time.
- Missing-post comment kinds (`citizen.comment.<news kind>`, `citizen.react.*`, `citizen.comment.mine_*`) get the visible post as `history` on the service route only.
- Local services (LM Studio, Ollama): thinking off; `max_tokens` ≈ 120; background timeout ≈ 20 s (foreground unchanged); cloud providers unchanged unless the same switch is harmless.
- Service answers normalised before the check: "!" → ".", dashes → ", ", over-long text cut at the last sentence end within MaxLen; numbers, filter words, repeats still refused.
- Service-only system prompt: explains the card fields, "reply to the last history line and pick up one concrete detail from it", allows opinion/feeling/everyday observation, forbids new amounts, times, appointments, events; 1–2 short few-shots per shape (post, comment/reply, DM); any language rule of today kept.
- Logging: an hourly line always on (share of own AI / pack / written, refusal reasons); a per-request line (source, verdict, reason) only with Developer diagnostics (`Meta.Dev.Verbose`).
- No per-frame allocations; guarded like the rest of Texts; files ≤ ~500 lines; short English comments.
- New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Never build with `-p:InstallToGame=true`; never write into game folders; never call a real network LLM in checks. Commits "Texts: <short casual English sentence>" or "Flare: ...", no body, no attribution.

## Review Focus
- A post whose words never arrive (service down, pack off): its comments still appear (with the written line as post text) and are not stuck forever.
- A save from before the change: kept comments/replies load; no mass re-generation storm on load (paced through the existing queue).
- A model that still emits `<think>` despite the switch: stripped as today, not shown.
- Normalising does not change a text into something the checker should have refused (e.g. numbers created by cutting).
- The pack route with LM Studio off: identical cards to before (contract check proves it).

---

### Task 1: Replies and comments see the visible post (Flare)

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Social/Flare/FlareDirector.Texts.cs` (:485 parent words; :395-398 missing-post kinds, service only), `FlareDirector.Comments.cs` (:79-82 ask timing, :213 `when`, :284 post words; keep/compare post text), `FlareTextsMap.Comments.cs` (:227-234, :280-290 history for service route) and whatever passes "service route" knowledge (`TextsHub` decides route; add the history in a way the pack card ignores, e.g. a request field only `ToService` renders).
- Test: EconomyCheck texts/Flare checks (find the existing flags, e.g. grep `--texts`/`--flare` in `RealLifeOverhaul.Build/EconomyCheck/Program.cs`).

- [ ] Failing checks: account reply card history = model words when present; comment not asked while post pending; kept comment with stale post text is re-asked; `when` = appearance time; pack card for a missing-post kind unchanged, service card has the history; old save keys load.
- [ ] Implement until they pass; contract checks unchanged.
- [ ] Docs: `docs/features/social.md` (Flare texts), `Texts/README.md` if it describes the flow.
- [ ] Gate: build 0/0, the texts/flare EconomyCheck flags, ContractCheck, StandardCheck. Commit.

### Task 2: The own-AI route gets through and writes better

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Texts/TextServiceRules.cs` (body: thinking off, max_tokens, timeouts by request kind; normaliser), `TextProviders.cs` (per provider switch), `TextCard.cs` or a new `TextServicePrompt.cs` (service system prompt + few-shots), `TextsHub.Look.cs` (normalise before `JudgeSix` on service answers; per-request log), `TextShown.cs` (hourly line always on)
- Test: EconomyCheck texts checks (pure: request JSON per provider, normaliser cases, prompt contains rules, pack card unchanged).
- Docs: `docs/standards/decisions/0006-your-own-ai.md` (addendum), `Texts/README.md`, README if it describes the own-AI option.

- [ ] Failing checks: LM Studio/Ollama request JSON has the thinking-off field and max_tokens ≈ 120; background timeout ≈ 20 s; normaliser ("Great!" → "Great.", "a — b" → "a, b", cut at sentence end, never creates digits); service messages carry the new system prompt with few-shots; pack ChatML byte-identical to a fixture.
- [ ] Implement until they pass.
- [ ] Logging as in Global Constraints.
- [ ] Docs.
- [ ] Gate: build 0/0, texts EconomyCheck flags, ContractCheck, StandardCheck, locales.py if keys added. Commit.
