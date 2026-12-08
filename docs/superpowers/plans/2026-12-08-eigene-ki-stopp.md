# Own AI: stop after one line, examples as turns, source tag Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Your own AI's answers stop being refused for "Lines"/"Cut" because the model keeps writing the card pattern, stop copying the example's opening ("Squinting…"), and Flare shows where each text came from while Developer diagnostics is on.

**Architecture:** Service side in `Scripts/Texts/` (`TextServiceLocal.cs` stop field, `TextServiceRules.cs` request bodies with example turns, `TextServicePrompt.cs` rules/examples split, `TextServiceNormal.cs` first-line mend). Flare side: carry `TextSource` from the hub's answer to each Flare item and draw a small tag when `Meta.Dev.Verbose`.

**Tech Stack:** C# Unity mod; EconomyCheck texts flags (`--own-ai`, `--flare-seen`, and whatever texts flags exist), ContractCheck, StandardCheck.

**Spec:** `docs/superpowers/specs/2026-12-08-eigene-ki-stopp-design.md`. Evidence: the owner's Player.log lines quoted in the spec. Prior work: `docs/superpowers/specs/2026-12-08-llm-texte-stufe1-2-design.md`.

## Global Constraints
- Pack route byte-identical: `TextsCards.jsonl`, `TextsCardsV6.jsonl` contract fixtures and existing contract checks unchanged.
- Checker rules (numbers, filter words, repeats, Must) unchanged; the mend only removes text (lines after the first, a "Message:" prefix), never adds.
- Stop at newline only for local services (LM Studio, Ollama), in each API's own form; cloud providers get no stop field.
- Example turns for every service provider, in its API's own message form; the system turn keeps only the rules plus the existing language sentence.
- No example sentence starts with "Squint"; the examples' first words differ from each other; the rules forbid reusing the examples' wording or opening word.
- Source tag only while `Meta.Dev.Verbose` ("Developer diagnostics"); "AI" / "Pack" / "Written"; none when unknown; posts, comments, replies, DMs in Flare; no layout jump; no per-frame allocations.
- New locale keys only appended at the END of en/pt/zh-cn by `RealLifeOverhaul.Build/Workshop/locales.py`; never edit de.json by hand.
- Never build with `-p:InstallToGame=true`; never write into game folders; never call a real network LLM in checks; never use `git stash`. Files ≤ ~500 lines; short English comments. Commits "Texts: <short casual English sentence>" or "Flare: ...", no body, no attribution.

## Review Focus
- The owner's logged answers (spec): each first line is shown (mended), the card echo after it is dropped, verdict not Cut/Lines.
- An answer whose first line is only a card field ("history:") or empty: refused/next line, never shown as is.
- A first line cut mid-sentence and nothing after it with finish "length": still Cut unless a whole sentence fits (as today).
- A save from before: Flare items load, no tag, no crash.
- Diagnostics off: no tag anywhere, no extra cost.

---

### Task 1: Own AI stops after one line and stops copying the examples

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Texts/TextServiceLocal.cs` (stop field for LM Studio/Ollama), `TextServiceRules.cs` (bodies: example turns before the card, per provider form), `TextServicePrompt.cs` (rules without examples; examples as pairs; new openings; rule against copying), `TextServiceNormal.cs` (first non-empty line, "Message:" prefix off, card-field line refused, Cut cleared when the first line was followed by more text and is a whole sentence)
- Test: existing own-AI checks (`--own-ai`) plus new cases; fixtures with the owner's three logged answers (spec).
- Docs: `docs/standards/decisions/0006-your-own-ai.md` addendum, `Texts/README.md` if it describes the prompt.

- [ ] Failing checks: LM Studio and Ollama bodies carry the newline stop, cloud bodies don't; every provider body has example user/assistant turns before the card and the system turn has no "Card:"; no example starts with "Squint" and openings are distinct; Normal on the three logged answers gives their first line and clears Cut; "history:"-only first line refused; pack ChatML byte-identical.
- [ ] Implement until they pass; contract checks unchanged.
- [ ] Docs.
- [ ] Gate: build 0/0, `--own-ai` and other texts flags, ContractCheck, StandardCheck. Commit.

### Task 2: Source tag in Flare

**Files:**
- Modify: Flare items that hold model-worded text (`Scripts/Social/Flare/FlareDirector.*`, the Flare view/row code), where the hub's answer arrives (`TextRequest.Source`), save keys only if needed (old saves load without a source).
- Locales: three short keys appended via `locales.py`.
- Test: EconomyCheck Flare checks (`--flare-seen` or the matching flag): source kept per item; tag text by source; none when unknown or diagnostics off; old save loads.
- Docs: `docs/features/social.md` (Flare texts), Guide/troubleshooting text if it lists diagnostics features.

- [ ] Failing checks as above.
- [ ] Implement until they pass.
- [ ] Docs.
- [ ] Gate: build 0/0, Flare and texts flags, ContractCheck, StandardCheck, locales.py. Commit.
