using System;
using System.Collections.Generic;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;
using Talk = RealLifeOverhaul.Flare.FlareTalk;

// The city posts only Your own AI words (TextIntents.Service, FlareTextsMap.Service): an accident, the market, a policy, a fire, a
// visit. The pack's table, the spec writer and the contract never list them, the pack is never asked, and the written line stays the
// fallback (service off, refusing or failing).
internal static partial class Program
{
    private static readonly string[] ServiceOnlyKeys =
    {
        "citizen.post.accident", "citizen.post.market", "citizen.post.policy", "citizen.post.fire", "citizen.post.visit"
    };

    private static void FlareServiceOnly()
    {
        ServiceOnlyIntents();
        ServiceOnlyFacts();
        ServiceOnlyHub();
        ServiceOnlySources();
    }

    private static void ServiceOnlyIntents()
    {
        bool packNever = true, serviceFinds = true, listed = false;
        foreach (string key in ServiceOnlyKeys)
        {
            packNever &= TextIntents.Find(key) == null && TextIntents.Find(key, null) == null && TextIntents.Find(key, "on") == null;
            for (int d = TextIntents.DataV2; d <= TextsHub.Newest; d++)
            {
                packNever &= TextIntents.Find(key, null, d) == null;
            }
            TextIntent card = TextIntents.FindService(key, null, TextsHub.Newest);
            serviceFinds &= card != null && card.Key == key && card.Data == TextIntents.DataV6 && card.Use == TextUse.Posts && card.Shape == "post" && card.MemoryKinds == TextMemoryKinds.None
                            && TextIntents.FindService(key, null, TextIntents.DataV3) == null && TextIntents.FindService(key, "mine", TextsHub.Newest) == null;
            foreach (TextIntent t in TextIntents.All)
            {
                listed |= t.Key == key;
            }
        }
        Check(packNever, "service-only intents: the pack's Find never returns one, in any data version");
        Check(serviceFinds, "service-only intents: Your own AI's Find has each, a card of data v6 for a post, no memory, none of an older data version");
        Check(!listed, "service-only intents: the table the spec writer, the fixtures and the contract read does not list them");
        Check(TextIntents.IsServiceOnly("citizen.post.fire") && !TextIntents.IsServiceOnly("citizen.post.weather") && !TextIntents.IsServiceOnly(null) && !TextIntents.IsServiceOnly("citizen.thread.fire"),
            "service-only intents: only the five are service-only");
        // service-only is derived: a card of the service and none of the pack's with its key; a pack card of the same key later takes it back
        TextIntent fire = TextIntents.FindService("citizen.post.fire", null, TextsHub.Newest), weather = TextIntents.Find("citizen.post.weather", null, TextsHub.Newest);
        var serviceCards = new List<TextIntent> { fire };
        Check(TextIntents.IsServiceOnly("citizen.post.fire", serviceCards, new List<TextIntent> { weather })
              && !TextIntents.IsServiceOnly("citizen.post.fire", serviceCards, new List<TextIntent> { weather, fire })
              && !TextIntents.IsServiceOnly("citizen.post.weather", serviceCards, new List<TextIntent> { weather }) && !TextIntents.IsServiceOnly("citizen.post.fire", new List<TextIntent>(), new List<TextIntent>())
              && !TextIntents.IsServiceOnly(null, serviceCards, new List<TextIntent>()) && fire != null && weather != null,
            "service-only intents: derived from the cards, not a list: in the service's cards and not in the pack's, so a pack card added later with the same key is asked of the pack");
        bool each = true;
        foreach (string key in ServiceOnlyKeys)
        {
            each &= TextIntents.IsServiceOnly(key);
        }
        Check(each, "service-only intents: each of the five is service-only by the real tables");
        Check(TextIntents.FindService("citizen.post.weather", null, TextsHub.Newest) == TextIntents.Find("citizen.post.weather", null, TextsHub.Newest)
              && TextIntents.FindService("friend.crash", null, TextsHub.Newest) == TextIntents.Find("friend.crash", null, TextsHub.Newest) && TextIntents.FindService("nope", null, TextsHub.Newest) == null,
            "service-only intents: every other card is the same one for the service as for the pack");
        bool maps = true;
        foreach (Talk t in Enum.GetValues(typeof(Talk)))
        {
            string service = FlareTextsMap.ServiceTalk((int)t);
            string pack = FlareTextsMap.Talk((int)t);
            bool own = t == Talk.Accident || t == Talk.Market || t == Talk.Policy || t == Talk.Fire || t == Talk.Visit;
            maps &= own ? service == "citizen.post." + t.ToString().ToLowerInvariant() && pack == null : service == null;
        }
        Check(maps && FlareTextsMap.ServiceTalk(99) == null, "service-only intents: the five topics map only for the service, the pack's map stays null for them, no other topic has a service-only one");
    }

    private static FlarePost ServicePost(Talk topic, int variant, string tag) => TalkPost(topic, variant, tag, null);

    private static string ServiceFactsOf(FlarePost p, string name)
    {
        var r = new TextRequest();
        FlareTextsMap.ServiceFacts(p, r, name);
        return r.ServiceFacts == null ? null : string.Join("|", r.ServiceFacts);
    }

    private static void ServiceOnlyFacts()
    {
        Check(ServiceFactsOf(ServicePost(Talk.Market, 0, "stocks"), "Acme Foods") == "stock in the news: Acme Foods|it rose today"
              && ServiceFactsOf(ServicePost(Talk.Market, 1, "stocks"), "Acme Foods") == "stock in the news: Acme Foods|it fell today",
            "service-only facts: the market names the stock and which way the game says it went");
        Check(ServiceFactsOf(ServicePost(Talk.Market, 0, "stocks"), "Fund 7") == null && ServiceFactsOf(ServicePost(Talk.Market, 1, "stocks"), "Route 66 Holdings") == null
              && ServiceFactsOf(ServicePost(Talk.Policy, 0, "council"), "Rule 9") == null && ServiceFactsOf(ServicePost(Talk.Visit, 3, "food"), "Studio 54") == "kind of business: food and drink",
            "service-only facts: a name with a digit adds no fact about it (no 'it rose today' left without its stock), a visit keeps its kind");
        Check(ServiceFactsOf(ServicePost(Talk.Market, 1, "stocks"), null) == null && ServiceFactsOf(ServicePost(Talk.Market, 0, "stocks"), "  ") == null,
            "service-only facts: a market post with no mover adds no fact");
        Check(ServiceFactsOf(ServicePost(Talk.Policy, 0, "council"), "Litter Fines") == "the new rule: Litter Fines" && ServiceFactsOf(ServicePost(Talk.Policy, 0, "council"), null) == null,
            "service-only facts: a policy names the rule, and none when it has none");
        Check(ServiceFactsOf(ServicePost(Talk.Visit, 3, "food"), "Joe's Diner") == "business: Joe's Diner|kind of business: food and drink"
              && ServiceFactsOf(ServicePost(Talk.Visit, 5, "fitness"), null) == "kind of business: fitness" && ServiceFactsOf(ServicePost(Talk.Visit, 5, "other"), null) == null,
            "service-only facts: a visit names the business and its kind, either alone when it has only one");
        bool kinds = FlareTextsMap.VisitKind("style") == "fashion" && FlareTextsMap.VisitKind("nightlife") == "night life" && FlareTextsMap.VisitKind("tech") == "tech"
                     && FlareTextsMap.VisitKind("shoplocal") == "a local shop" && FlareTextsMap.VisitKind(null) == null;
        Check(kinds, "service-only facts: the kinds of business a visit tags are told in words");
        Check(ServiceFactsOf(ServicePost(Talk.Accident, 0, "traffic"), "Main St") == null && ServiceFactsOf(ServicePost(Talk.Fire, 0, "fire"), "Main St") == null
              && ServiceFactsOf(ServicePost(Talk.Weather, 0, "rain"), "x") == null && ServiceFactsOf(ServicePost(Talk.Election, 0, "election"), "x") == null,
            "service-only facts: an accident, a fire and the pack's own topics add none (the card's district tells where)");
        bool digits = true;
        string[] tags = { "food", "style", "fitness", "nightlife", "tech", "shoplocal" };
        foreach (string tag in tags)
        {
            foreach (Talk t in new[] { Talk.Market, Talk.Policy, Talk.Visit })
            {
                string all = ServiceFactsOf(ServicePost(t, 1, tag), "Name") ?? string.Empty;
                digits &= !TextServiceExtras.HasDigit(all);
            }
        }
        Check(digits, "service-only facts: the words themselves have no digit");
        var sheet = new TextSheet();
        var numbered = new TextRequest();
        FlareTextsMap.ServiceFacts(ServicePost(Talk.Visit, 0, "food"), numbered, "Route 66 Diner");
        TextServiceExtras.Add(numbered, sheet);
        Check(sheet.Facts.Count == 1 && sheet.Facts[0] == "kind of business: food and drink", "service-only facts: a business whose name has a digit never reaches the card (no figure of ours), its kind does");
    }

    // The card goes to the service alone, as a card of its own; the pack is never asked; the written line follows a refusal or a failure.
    private static void ServiceOnlyHub()
    {
        foreach (string key in ServiceOnlyKeys)
        {
            var packQ = new TextQueue();
            var serviceQ = new TextQueue();
            var hub = new TextsHub(packQ, serviceQ)
            {
                Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
            };
            string got = "(none)";
            TextRequest r = ServiceOnlyAsk("so:" + key, key, w => got = w);
            FlareTextsMap.ServiceFacts(TalkPost(Talk.Visit, 1, "food", null), r, "Joe's Diner");
            bool asked = hub.Ask(r, 0);
            TextJob job = serviceQ.Take(0.1, true);
            Check(asked && job != null && packQ.Count == 0 && r.ServiceOnly && job.Card.Contains("district: Midtown") && job.Card.Contains("business: Joe's Diner") && job.Prompt == null,
                "service-only hub: " + key + " goes to the service with its card and facts, never to the pack");
            serviceQ.Done(job, "Stuck in Midtown again, what a mess.", 0.6, null);
            hub.Look(1.0);
            Check(got == "Stuck in Midtown again, what a mess." && r.ByService && hub.ServiceShown == 1 && packQ.Count == 0, "service-only hub: " + key + " shows the service's words, checked, counted as the service's");
        }
        // service off: no card for the pack, the written line, and nothing counted as a pack's miss
        var offQ = new TextQueue();
        var off = new TextsHub(offQ) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        string offGot = "(none)";
        TextRequest none = ServiceOnlyAsk("so:off", "citizen.post.accident", w => offGot = w);
        Check(!off.Ask(none, 0) && offQ.Count == 0 && offGot == "(none)" && !off.WantsService(TextUse.Posts, false) && none.Why != null && none.Why.StartsWith("not asked", StringComparison.Ordinal),
            "service-only hub: with no service the pack is never asked (it has no card), the request says why and the written line is shown");
        // up, refusing and failing: the written line, the pack still not asked
        var pq = new TextQueue();
        var sq = new TextQueue();
        var up = new TextsHub(pq, sq) { Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        string refused = "(none)", failed = "(none)";
        TextRequest a = ServiceOnlyAsk("so:refused", "citizen.post.market", w => refused = w);
        up.Ask(a, 10);
        sq.Done(sq.Take(10.1, true), "Acme Foods shares are up 300 percent!", 0.5, null);
        up.Look(10.7);
        TextRequest b = ServiceOnlyAsk("so:failed", "citizen.post.policy", w => failed = w);
        up.Ask(b, 20);
        sq.Done(sq.Take(20.1, true), null, 1.0, "the service said 500");
        up.Look(21.2);
        Check(refused == null && failed == null && pq.Count == 0 && up.Refused == 1 && up.Fallbacks == 2 && up.ServiceShown == 0,
            "service-only hub: a refused or failed answer gives the written line, counted like another post's, and the pack is never asked in its place");
        Check(up.WantsService(TextUse.Posts, false) && !up.WantsService(TextUse.Posts, true) && !up.WantsService(TextUse.Posts, true) && up.Ask(ServiceOnlyAsk("so:again", "citizen.post.fire", w => { }), 30),
            "service-only hub: the service is wanted for a post of the player's own feed, never a shared one");
        var restQ = new TextQueue();
        var resting = new PretendService { Resting = true };
        var rest = new TextsHub(new TextQueue(), restQ) { Runner = new PretendRunner(), Service = resting, Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        Check(!rest.WantsService(TextUse.Posts, false) && !rest.Ask(ServiceOnlyAsk("so:rest", "citizen.post.visit", w => { }), 40) && restQ.Count == 0,
            "service-only hub: a resting service is not asked, the written line is shown");
        var pack = new TextQueue();
        var plain = new TextsHub(pack) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        TextRequest weather = ServiceOnlyAsk("so:weather", "citizen.post.weather", w => { });
        plain.Ask(weather, 50);
        TextJob job2 = pack.Take(50.1, true);
        TextIntent weatherCard = TextIntents.Find("citizen.post.weather", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        TextIntents.Build(weatherCard, weather.Who, weather.Slots, weather.History, sheet);
        TextsHub.Finish(weatherCard, sheet, TextLanguages.English, weather.Memory, weather.Day, false);
        Check(job2 != null && !weather.ServiceOnly && job2.Prompt == TextCard.ChatMl(sheet, TextCard.SystemSix), "service-only hub: a request of the pack's own intent is still the contract's byte for byte, and not service-only");
    }

    private static TextRequest ServiceOnlyAsk(string key, string intent, Action<string> done)
    {
        TextRequest r = TextsAskOf(key, intent, null, done);
        r.Use = TextUse.Posts;
        r.Slots.Set("district", "Midtown");
        return r;
    }

    // Guards on the real sources, each shown to fail on a breaking variant of the real text.
    private static void ServiceOnlySources()
    {
        string texts = TextsFlareSource(), hub = TextsHubSource(), links = TextsSource("Wiring/TextsLinks.cs");
        string look = TextsSource("Texts/TextsHub.Look.cs"), map = TextsSource("Social/Flare/FlareTextsMap.Service.cs"), cards = TextsSource("Texts/TextIntents.Service.cs");
        Check(ServiceTalkWired(texts), "service-only sources: a city post with no intent of the pack's asks the service-only one, in the CityTalk case");
        Check(!ServiceTalkWired(texts.Replace("return r.Intent != null ? Use(r, shared) : ServiceTalkRequest(p, r, shared);", "return r.Intent != null ? Use(r, shared) : null;")),
            "service-only sources: the guard fails when the city post never asks the service-only intent");
        Check(!ServiceTalkWired(texts.Replace("shared || FlareBridges.TextWantsService", "FlareBridges.TextWantsService")),
            "service-only sources: the guard fails when a shared feed's post may ask it");
        Check(!ServiceTalkWired(texts.Replace("!FlareBridges.TextWantsService(r.Use)", "false")), "service-only sources: the guard fails when the post is asked while the service is not up");
        Check(!ServiceTalkWired(texts.Replace("FlareTextsMap.ServiceFacts(p, r,", "FlareTextsMap.PostFacts(p, r,")), "service-only sources: the guard fails when the post's facts are not the service-only ones");
        Check(ServiceRouted(hub) && !ServiceRouted(hub.Replace("TextIntents.FindService(card, r.Branch, Newest)", "TextIntents.Find(card, r.Branch, Newest)"))
              && !ServiceRouted(hub.Replace("string card = ServiceCardOf(r);", "string card = r.ServiceIntent;")) && !ServiceRouted(hub.Replace("r.ServiceIntent ?? r.Intent;", "r.ServiceIntent;"))
              && !ServiceRouted(hub.Replace("ServiceWhy(r.Use, r.Shared, ServiceCardOf(r), r.Branch)", "ServiceWhy(r.Use, r.Shared, r.ServiceIntent, r.Branch)"))
              && !ServiceRouted(hub.Replace("r.ServiceOnly = true;", "r.ServiceOnly = false;")) && !ServiceRouted(hub.Replace("TextIntents.FindService(intent, branch, Newest)", "TextIntents.Find(intent, branch, Newest)")),
            "service-only sources: the hub finds the card for the service, marks the request service-only before it goes, and the guard fails on each breaking variant");
        string fallback = FlareMethod(look, "private bool Fallback(");
        string pack = FlareMethod(hub, "private string PackWhy(");
        Check(fallback.Contains("TextIntents.Find(r.Intent, r.Branch, _packData)") && !fallback.Contains("FindService") && pack.Contains("TextIntents.Find(intent, branch, _packData)") && !pack.Contains("FindService")
              && !FlareMethod(hub, "public bool Ask(").Contains("FindService"),
            "service-only sources: the pack's own ways (its ask, why not, its fallback) read the pack's table, not the service's");
        string connect = FlareMethod(links, "internal static void Connect()"), disconnect = FlareMethod(links, "internal static void Disconnect()");
        Check(connect.Contains("FlareBridges.TextWantsService = use => TextsDirector.Words.WantsService(use, false);") && disconnect.Contains("FlareBridges.TextWantsService = null;")
              && !disconnect.Contains("TextWantsService = use"),
            "service-only sources: the service's wish is wired when RLO Texts connects and let go when it disconnects");
        Check(!map.Contains("UnityEngine") && !map.Contains("Localizor") && !map.Contains("FlareText.") && !map.Contains("FlareBridges") && !map.Contains("using System.Linq") && !cards.Contains("using System.Linq")
              && map.Contains("namespace RealLifeOverhaul.Flare"), "service-only sources: the topics' map and cards are game-free, no LINQ");
        Check((map + " FlareText.Named(x)").Contains("FlareText."), "service-only sources: the game-free guard sees a game call added to the map");
    }

    private static bool ServiceTalkWired(string texts)
    {
        string post = FlareMethod(texts, "private TextRequest PostRequest(");
        int talk = post.IndexOf("case FlareSource.CityTalk:", StringComparison.Ordinal);
        int review = talk >= 0 ? post.IndexOf("case FlareSource.Review:", talk, StringComparison.Ordinal) : -1;
        int call = talk >= 0 ? post.IndexOf("return r.Intent != null ? Use(r, shared) : ServiceTalkRequest(p, r, shared);", talk, StringComparison.Ordinal) : -1;
        string own = FlareMethod(texts, "private TextRequest ServiceTalkRequest(");
        int intent = own.IndexOf("r.Intent = FlareTextsMap.ServiceTalk(p.Arg / 10);", StringComparison.Ordinal);
        int guard = own.IndexOf("shared || FlareBridges.TextWantsService == null || !FlareBridges.TextWantsService(r.Use)", StringComparison.Ordinal);
        int facts = own.IndexOf("FlareTextsMap.ServiceFacts(p, r, string.IsNullOrEmpty(p.Name) ? null : FlareText.Named(p.Name));", StringComparison.Ordinal);
        return talk > 0 && review > talk && call > talk && call < review && intent >= 0 && guard > intent && facts > guard && !own.Contains("Use(r, shared)") && !own.Contains("TextWants(");
    }

    private static bool ServiceRouted(string hub)
    {
        string ask = FlareMethod(hub, "public bool Ask(");
        string toService = FlareMethod(hub, "private bool ToService(");
        string why = FlareMethod(hub, "public string ServiceWhy(");
        int mark = ask.IndexOf("if (TextIntents.IsServiceOnly(r.Intent))", StringComparison.Ordinal);
        int markSet = mark >= 0 ? ask.IndexOf("r.ServiceOnly = true;", mark, StringComparison.Ordinal) : -1;
        int send = ask.IndexOf("ToService(r, now)", StringComparison.Ordinal);
        int named = toService.IndexOf("string card = ServiceCardOf(r);", StringComparison.Ordinal);   // the request's service card, else its own intent
        int found = toService.IndexOf("TextIntents.FindService(card, r.Branch, Newest)", StringComparison.Ordinal);
        return mark > 0 && markSet > mark && send > markSet && named >= 0 && found > named && hub.Contains("string ServiceCardOf(TextRequest r) => r.ServiceIntent ?? r.Intent;")
               && ask.Contains("ServiceWhy(r.Use, r.Shared, ServiceCardOf(r), r.Branch)") && why.Contains("TextIntents.FindService(intent, branch, Newest)");
    }
}
