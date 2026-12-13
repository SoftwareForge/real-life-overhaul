using System;
using System.Collections.Generic;
using RealLifeOverhaul.Texts;

// A request's service intent (TextRequest.ServiceIntent) and the call budget (TextCallBudget): Your own AI is asked with the request's
// own card while the pack keeps Intent; a request without one behaves as before. The hub fakes are those of TextsServiceChecks.cs.
internal static partial class Program
{
    private const string PackCard = "friend.dm.answer";
    private const string ServiceCard = "citizen.post.fire";   // a service-only card: the pack has none

    private static void TextsServiceIntentChecks()
    {
        ServiceIntentBudget();
        ServiceIntentRoute();
        ServiceIntentFallback();
        ServiceIntentWords();
        ServiceIntentMisses();
        ServiceIntentAdopt();
        ServiceIntentAsBefore();
    }

    private static void ServiceIntentBudget()
    {
        Check(TextCallBudget.Tokens(TextProvider.LmStudio, 22528) == 10764 && TextCallBudget.Tokens(TextProvider.LmStudio, 0) == 1548
              && TextCallBudget.Tokens(TextProvider.LmStudio, 32768) == 11500 && TextCallBudget.Tokens(TextProvider.LmStudio, 131072) == 11500,
            "call budget: LM Studio takes half its loaded context less 500, at most 12000 less 500; 4096 tokens assumed when it is not known");
        Check(TextCallBudget.Tokens(TextProvider.Ollama, 32768) == 0 && TextCallBudget.Tokens(TextProvider.Ollama, 0) == 0 && TextCallBudget.Tokens(TextProvider.Off, 32768) == 0,
            "call budget: Ollama and a service that is off carry no extra lines");
        bool cloud = true;
        foreach (TextProvider p in Enum.GetValues(typeof(TextProvider)))
        {
            if (p != TextProvider.Off && p != TextProvider.Ollama && p != TextProvider.LmStudio)
            {
                cloud &= TextCallBudget.Tokens(p, 0) == 4000 && TextCallBudget.Tokens(p, 22528) == 4000;
            }
        }
        Check(cloud && TextCallBudget.Unknown == TextServiceContext.Assumed && TextCallBudget.Most == 12000 && TextCallBudget.Overhead == 500 && TextCallBudget.Cloud == 4000
              && TextCallBudget.Tokens(TextProvider.LmStudio, -5) == 1548,
            "call budget: every other service 4000 tokens whatever it loaded; the unknown context is the one the service already assumes");
    }

    private sealed class IntentHub
    {
        public readonly TextQueue Pack = new TextQueue(), Service = new TextQueue();
        public readonly PretendService Runner = new PretendService();
        public readonly TextsHub Hub;

        public IntentHub()
        {
            Hub = new TextsHub(Pack, Service) { Runner = new PretendRunner(), Service = Runner, Data = TextIntents.DataV4 };
        }
    }

    private static TextRequest ServiceIntentAsk(string key, string serviceIntent, Action<string> done, bool district = true)
    {
        TextRequest r = TextsAskOf(key, PackCard, null, done);
        r.ServiceIntent = serviceIntent;
        if (district)
        {
            r.Slots.Set("district", "Midtown");
        }
        r.AddServiceLine("Dana", "ONLYSERVICELINE");
        r.AddServiceFact("onlyservicefact");
        return r;
    }

    private static string CardOf(string key, bool service, TextRequest r)
    {
        var sheet = new TextSheet();
        TextIntent card = service ? TextIntents.FindService(key, null, TextsHub.Newest) : TextIntents.Find(key, null, TextIntents.DataV4);
        TextIntents.Build(card, r.Who, r.Slots, r.History, sheet);
        return TextCard.Card(sheet);
    }

    private static void ServiceIntentRoute()
    {
        var t = new IntentHub();
        string got = "(none)";
        TextRequest r = ServiceIntentAsk("si1", ServiceCard, w => got = w);
        Check(t.Hub.Ask(r, 0) && t.Service.Count == 1 && t.Pack.Count == 0 && r.Intent == PackCard && r.ServiceIntent == ServiceCard,
            "service intent: a request with one goes to Your own AI first, through the service's queue, the pack's card left as it is");
        TextJob job = t.Service.Take(0.1, true);
        string fire = CardOf(ServiceCard, true, r), packCard = CardOf(PackCard, false, r);
        Check(job.Card.Contains("news: people in Midtown are talking about a fire") && fire.Contains("talking about a fire") && !job.Card.Contains("Dana answers your message")
              && packCard.Contains("Dana answers your message") && job.Card.Contains("write: flare post") && job.Card.Contains("ONLYSERVICELINE") && job.Card.Contains("onlyservicefact")
              && job.Key == "si1" && job.System == TextServicePrompt.For(TextIntents.FindService(ServiceCard, null, TextsHub.Newest), TextLanguages.English),
            "service intent: the service is given the service card's news line and the service's own lines and facts, with that card's system turn, never the pack's card");
        Check(t.Hub.ServiceWhy(TextUse.People, false, ServiceCard, null) == null && t.Hub.ServiceWhy(TextUse.People, false, "no.such.card", null) == "no card no.such.card",
            "service intent: the service's reasons are asked of the service's card");
        t.Hub.Clear();

        // the key is the job's name; with none it falls back to the card asked on each side
        TextRequest keyless = ServiceIntentAsk(null, ServiceCard, w => { });
        t.Hub.Ask(keyless, 1);
        TextJob keyed = t.Service.Take(1.1, true);
        Check(keyed.Key == ServiceCard, "service intent: a request with no key is the service queue's under the card the service is asked");
        t.Hub.Clear();
    }

    private static void ServiceIntentFallback()
    {
        var t = new IntentHub();
        string got = "(none)";
        TextRequest r = ServiceIntentAsk("si2", ServiceCard, w => got = w);
        t.Hub.Ask(r, 0);
        t.Service.MissAll("the service rests");
        t.Hub.Look(0.2);
        TextJob packJob = t.Pack.Take(0.3, true);
        string expected = TextCard.ChatMl(PackSheet(PackCard, r));
        Check(got == "(none)" && packJob != null && packJob.Prompt == expected && packJob.Key == "si2" && packJob.Card == null && packJob.System == null && packJob.Examples == null
              && packJob.Tokens == 0 && packJob.Grammar == null && packJob.BanName == null,
            "service intent: a service that rests sends the request to the pack with the pack's own prompt, the very one it would have had alone");
        Check(!packJob.Prompt.Contains("talking about a fire") && !packJob.Prompt.Contains("ONLYSERVICELINE") && !packJob.Prompt.Contains("onlyservicefact") && packJob.Prompt.Contains("Dana Reyes"),
            "service intent: nothing of the service's card (its news line, its lines, its facts) is on the pack's");
        Check(r.Why == null && r.ServiceMiss != null && r.ServiceMiss.Contains("rests") && t.Hub.ServiceFell == 1 && r.Lang == null,
            "service intent: the fallback says why the service missed, in the request's own log note, and the request is the pack's now");
        t.Pack.Done(packJob, "Sure, see you then.", 0.5, null);
        t.Hub.Look(0.9);
        Check(got == "Sure, see you then." && !r.ByService && r.Source == TextSource.Pack && t.Hub.Shown == 1 && t.Hub.ServiceShown == 0,
            "service intent: the pack's words are shown as the pack's");
        bool packRow = false, serviceRow = false;
        foreach (TextShown.Row row in t.Hub.Tally.Rows)
        {
            packRow |= row.Pack == t.Hub.Pack && row.Intent == PackCard;
            serviceRow |= row.Pack == TextsHub.ServiceTally;
        }
        Check(packRow && !serviceRow, "service intent: the fallback's line is counted under the pack and the pack's own card");
        string line = t.Hub.ServedLine(r, "Sure, see you then.", false);
        Check(line.StartsWith("RLO Texts line: " + PackCard + " (si2) from the pack", StringComparison.Ordinal) && line.Contains("your own AI first: the service missed: the service rests"),
            "service intent: the log line of a request the pack answered names the pack's card and the service's miss");
    }

    private static TextSheet PackSheet(string key, TextRequest r)
    {
        var sheet = new TextSheet();
        TextIntents.Build(TextIntents.Find(key, null, TextIntents.DataV4), r.Who, r.Slots, r.History, sheet);
        return sheet;
    }

    private static void ServiceIntentWords()
    {
        var t = new IntentHub();
        string got = "(none)";
        TextRequest r = ServiceIntentAsk("si3", ServiceCard, w => got = w);
        t.Hub.Ask(r, 0);
        TextJob job = t.Service.Take(0.1, true);
        t.Service.Done(job, "Sirens all over Midtown, there must be a fire.", 0.5, null);
        t.Hub.Look(0.7);
        Check(got == "Sirens all over Midtown, there must be a fire." && r.ByService && r.Source == TextSource.Service && t.Hub.ServiceShown == 1 && t.Pack.Count == 0,
            "service intent: the service's words are checked against the service's card and shown as the service's");
        bool serviceRow = false, wrong = false;
        foreach (TextShown.Row row in t.Hub.Tally.Rows)
        {
            serviceRow |= row.Pack == TextsHub.ServiceTally && row.Intent == ServiceCard;
            wrong |= row.Pack == TextsHub.ServiceTally && row.Intent == PackCard;
        }
        Check(serviceRow && !wrong, "service intent: the service's line is counted under your own AI and the card it was asked");
        string line = t.Hub.ServedLine(r, got, false);
        Check(line.StartsWith("RLO Texts line: " + ServiceCard + " (si3) from your own AI", StringComparison.Ordinal),
            "service intent: the log line of the service's words names the card it was asked");

        // words the checks refuse go to the pack, whose own card is checked afresh
        got = "(none)";
        TextRequest refused = ServiceIntentAsk("si4", ServiceCard, w => got = w);
        t.Hub.Ask(refused, 2);
        job = t.Service.Take(2.1, true);
        t.Service.Done(job, "A fire in Midtown, 12 people hurt.", 0.5, null);
        t.Hub.Look(2.7);
        TextJob packJob = t.Pack.Take(2.8, true);
        Check(got == "(none)" && packJob != null && packJob.Prompt == TextCard.ChatMl(PackSheet(PackCard, refused)) && t.Hub.Refused == 1,
            "service intent: words the checker refuses send the request to the pack with the pack's own card");
        t.Pack.Done(packJob, "Sure, see you then.", 0.5, null);
        t.Hub.Look(3.2);
        Check(got == "Sure, see you then." && refused.Source == TextSource.Pack && !refused.ByService, "service intent: the pack's words are checked against the pack's card, not the service's");
    }

    private static void ServiceIntentMisses()
    {
        var t = new IntentHub();
        string got = "(none)";
        TextRequest nope = ServiceIntentAsk("si5", "no.such.card", w => got = w);
        Check(t.Hub.Ask(nope, 0) && t.Service.Count == 0 && t.Pack.Count == 1 && nope.ServiceMiss == "no card no.such.card",
            "service intent: a service card that does not exist is the service's miss, and the pack takes the request with its own");
        t.Hub.Clear();

        TextRequest lacking = ServiceIntentAsk("si6", ServiceCard, w => got = w, false);   // the fire card needs a district slot, the pack's card does not
        bool asked = t.Hub.Ask(lacking, 5);
        Check(asked && t.Service.Count == 0 && t.Pack.Count == 1 && lacking.ServiceMiss == "a value the card " + ServiceCard + " needs is missing",
            "service intent: a value the service's card needs is missing: the note names that card, and the pack's card goes on its own");
        t.Hub.Clear();

        // a request whose Intent is the service-only card keeps its own rules: the pack never asked
        t.Runner.State = TextServerState.Failed;
        TextRequest only = TextsAskOf("si7", ServiceCard, null, w => got = w);
        only.ServiceIntent = ServiceCard;
        Check(!t.Hub.Ask(only, 10) && t.Pack.Count == 0 && only.ServiceOnly && only.Why.StartsWith("not asked: ", StringComparison.Ordinal),
            "service intent: a request whose own card the pack lacks stays service-only, never asked of the pack");
        t.Runner.State = TextServerState.Ready;

        // service down: the pack with Intent, whatever the service intent
        var down = new TextsHub(new TextQueue(), new TextQueue()) { Runner = new PretendRunner(), Data = TextIntents.DataV4 };
        TextRequest alone = ServiceIntentAsk("si8", ServiceCard, w => { });
        Check(down.Ask(alone, 0) && down.Queue.Count == 1 && down.Queue.Take(0.1, true).Prompt == TextCard.ChatMl(PackSheet(PackCard, alone)),
            "service intent: with the service down the request goes to the pack with Intent");
    }

    private static void ServiceIntentAdopt()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        packQ.Expected(0.15);
        serviceQ.Expected(1.8);
        var hub = new TextsHub(packQ, serviceQ) { Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV4 };
        TextRequest guess = SpokenAsk("sig:1", PackCard, w => { }, 12.0, true);
        guess.ServiceIntent = ServiceCard;
        guess.Slots.Set("district", "Midtown");
        hub.Ask(guess, 0);
        serviceQ.Take(0.05, true);
        TextRequest line = SpokenAsk("si:1", PackCard, w => { });
        line.ServiceIntent = ServiceCard;
        line.Slots.Set("district", "Midtown");
        Check(hub.Adopt("sig:1", line, 0.5) && hub.Pending == 1, "service intent: a guess the service is writing is taken by a line asking the service for the same card");
        hub.Clear();

        guess = SpokenAsk("sig:2", PackCard, w => { }, 12.0, true);
        guess.ServiceIntent = ServiceCard;
        guess.Slots.Set("district", "Midtown");
        hub.Ask(guess, 5);
        serviceQ.Take(5.05, true);
        line = SpokenAsk("si:2", PackCard, w => { });
        line.ServiceIntent = "citizen.post.market";
        line.Slots.Set("district", "Midtown");
        Check(hub.Writing("sig:2") && !hub.Adopt("sig:2", line, 5.5) && hub.Pending == 0, "service intent: a guess written for another service card is let go, though the pack's card is the same");
    }

    private static void ServiceIntentAsBefore()
    {
        var t = new IntentHub();
        string got = "(none)";
        TextRequest r = TextsAskOf("s1", "friend.crash", null, w => got = w);
        Check(r.ServiceIntent == null && t.Hub.Ask(r, 0) && t.Service.Count == 1 && t.Pack.Count == 0, "service intent: a request without one goes to the service first as before");
        TextJob job = t.Service.Take(0.1, true);
        Check(job.Card == CardOf("friend.crash", true, r) && job.Key == "s1", "service intent: ...with the very card of Intent");
        t.Service.Done(job, "Heard about 5th Ave, it cost them 300 quid.", 0.5, null);   // a figure not on the card
        t.Hub.Look(0.7);
        TextJob packJob = t.Pack.Take(0.8, true);
        Check(got == "(none)" && packJob != null && packJob.Prompt == TextCard.ChatMl(PackSheet("friend.crash", r)) && t.Hub.Refused == 1,
            "service intent: ...and a refusal falls back to the pack with the pack's card as before");
        t.Pack.Done(packJob, "Heard about 5th Ave. All right?", 0.6, null);
        t.Hub.Look(1.5);
        Check(got == "Heard about 5th Ave. All right?" && !r.ByService && t.Hub.ServiceFell == 1, "service intent: ...the pack's words are shown and the service's miss counted");
        TextRequest shown = TextsAskOf("s2", "friend.crash", null, w => { });
        Check(t.Hub.ServedLine(shown, "Hi", false).StartsWith("RLO Texts line: friend.crash (s2) from the written line", StringComparison.Ordinal),
            "service intent: a log line without one names Intent as before");
    }
}
