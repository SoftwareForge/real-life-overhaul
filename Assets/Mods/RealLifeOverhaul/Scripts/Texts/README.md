# `Scripts/Texts`

RLO Texts: optional packs that word the city's messages on the player's own PC, or, with Your own AI, an AI service the player chooses. The game decides everything as before (who, when, what happens); a pack is asked only for the words, every word is checked before it is shown, and whenever no pack answers in time the written lines are shown as before.

## Read first

- `TextsDirector.cs`: keeps it going, and the reasons for how it runs.
- `TextIntents.cs`: the cards built from the game's state.
- `TextCheck.cs`: every word checked before it is shown.
- `TextPacks.cs`: where a pack is found.
- `TextsDirector.Service.cs` and `TextService.cs`: Your own AI, the same cards sent to an AI service the player chooses (off unless chosen), with the pack and the written lines behind it.
- `TextProviders.cs`, `TextServiceRules.cs`: the services, each request and answer, the faults and rests.
- `TextServiceLocal.cs`, `TextServiceNormal.cs`, `TextServicePrompt.cs`: Your own AI on this PC asked not to think, in 120 tokens, to stop at the first line break, and up to 20 s for a line asked ahead, one such line at a time (`TextServiceLocal.Gate`, which also gives a model that thinks anyway its full tokens again, without the stop); its words mended before the check (only the first line kept, a "Message:" in front taken off, a card field as the first line refused, a first line ending on , ; or : with more text below refused, "!" and dashes, a line cut back to a whole sentence, never a new figure); and its own system turn of rules only, the card explained (the persona colours a message and is never listed, the facts are named as they are, the earlier lines of a chat are context and only the last is answered, harmless everyday detail may be made up but never a figure, price, time, date, name, business, place or event, not even in words), with two examples of the kind asked (a post with a persona and the weather, a reply with the reaction, a message with three earlier lines) sent as user and assistant turns before the card in every service's form, never to be copied. The pack keeps its trained turn. `TextsHub.Service.cs` holds the hub's route to the service.
- `TextShown.Hour.cs`, `TextsHub.Served.cs`: the hour's line in Player.log, always (the share of your own AI, the pack and the written line, and why), and with Developer diagnostics a line for each request.
- `TextRequest.cs`: what a feature asks. `ServiceHistory` (null until `AddServiceLine`) holds lines that only Your own AI's card carries, at the head of its history: a Flare comment's post where the pack's trained card names only its kind. The pack never sees them. `ServiceFacts` (null until `AddServiceFact`) and `TextWho.Persona` do the same for the card's facts and traits lines; `TextServiceExtras.cs` caps them (three items each, 80 characters an item) and `TextsHub.ToService` alone appends them. These richer cards (persona, facts, the reaction, a chat's earlier lines and the five service-only post kinds) go to whichever service the player chose, on this PC or on the web. Persona and facts carry no digits (an item with one is dropped). `TextWho.ServiceAge` is the speaker's true age for the service's card alone, where `Age` is the pack's guess; `ToService` swaps it in around `Build`. Flare fills the persona (`Social/Flare/FlareTextsPersona*.cs`, `FlareDirector.Persona.cs`): a city person's real resident when Living population runs, a friend's job and tastes, an influencer's niche. A city post's facts (`FlareTextsMap.Facts.cs`: the weather as it is, the street event and its day, the candidate) and a reply's reaction the game chose go on the facts line; a post's `when` is its own time. A Flare message's answer carries up to three earlier messages of its thread as `ServiceHistory` (`FlareTextsMap.History.cs`: same account, before the message asked, oldest first, 80 characters a line), ahead of the typed one; never in a kept key. A city post about an accident, the market, a policy, a fire or a visit has no card in the pack: `TextIntents.Service.cs` holds five service-only intents (`citizen.post.accident` and the like), kept out of `TextIntents.All` and the pack's `Find` (so the spec writer, the fixtures and the contract never see them), found only by `FindService`; the hub marks them service-only and never asks the pack, and Flare asks them only while Your own AI is up (`FlareTextsMap.Service.cs`, facts of the mover, policy or business and its kind, no digits). A refusal, a failure or no service leaves the written line. `ServiceIntent` (null: `Intent`) lets a request ask Your own AI with another card than the pack's (`TextsHub.ServiceCardOf`): the service side (reasons, card, job, tally and log line of its words, the guess `Adopt` takes) uses it, the pack side and the fallback to the pack keep `Intent` and a fresh card with nothing of the service's on it. `TextCallBudget.cs` says how many tokens of call history a service's card may carry (LM Studio by its loaded context, Ollama none, any other 4000).
- `TextsStore.cs`: the words kept in the save. `TextKept.About` marks the post text a Flare comment was written to, so a comment written to another text of its post is asked again. `TextKept.From` keeps where the words came from (the pack or Your own AI) for Flare's source tag with Developer diagnostics on (`Social/Flare/FlareWording.cs`).
- `TextChatGpt.cs`, `TextSignIn.cs`, `TextKeys.cs`: Sign in with ChatGPT, and the keys and tokens sealed for the Windows user.
- `TextPlayer2.cs`: Player2, signed in through the Player2 App on this PC (the key held in memory only), its health call, the status look and the Test in Options > Tests.

## Data v6

A pack of data 6 (its pack.txt says `data=6`) gets every card again with what the contract adds; a pack of data 5 or older keeps its exact cards and ways.

- `TextIntents.Six.cs`: the cards of data v6, the old ones carried on and the city's new talk (the staff, life events, gossip, a review of the player's business).
- `TextLanguages.cs`, `TextSlotKinds.cs`, `TextCheck.Six.cs`: the game's language on the card when the pack writes it (`languages=` in pack.txt), each slot's kind, and the checks in the card's language.
- `TextDecoding.cs`: the request's grammar, its tokens and the player's name kept out (logit bias from the server's own `/tokenize`).
- `TextMemoryRules.cs`, `TextMemoryStore.cs`, `TextMemoryTopics.cs`, `TextsDirector.Memory.cs`: what people remember of the player, recorded by the game and kept in the save (`reallife:texts_memory`).
- `TextsCityRules.cs`, `TextsCityStore.cs`, `TextCityViews.cs`, `TextsBridges.cs`, `TextsDirector.City.cs`, `TextsGame.City.cs`: the city's new talk, once a game hour (`reallife:texts_city`).
- `TextShown.cs`: what was shown, the model's words against the written lines and why, counted by pack and intent.

The contract with the training data is written from these tables: `dotnet EconomyCheck.dll --texts-spec <folder>` writes `SPEC_v6.json` and `fixtures_v6.jsonl` into the folder (the data side's `data/gen/v6/spec`) and the fixtures into `RealLifeOverhaul.Build/EconomyCheck/TextsCardsV6.jsonl`. EconomyCheck fails when a card changes until it is written again (`TextsSixChecks.cs`).

## Documentation

How it works, its rules and its tests: [Wiring (TextsLinks.cs, TextsPhone.cs)](../../../../../docs/reference/wiring.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.
