using System;
using System.Collections.Generic;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;

// The posts only Your own AI words are never lost to the hold's bound (they used to show their written line every time), and a
// service-only request the hub does not take is counted as its written line with the reason that fits.
internal static partial class Program
{
    private static void FlareServiceOnlyHold()
    {
        ServiceOnlyHoldBound();
        ServiceOnlyHoldSources();
        ServiceOnlyUnasked();
    }

    private static void ServiceOnlyHoldBound()
    {
        var hold = new FlareWordsHold();
        var dropped = new List<FlareHeld>();
        for (int i = 0; i < FlareWordsHold.Most; i++)
        {
            hold.Hold("fp:" + i, FlareHoldKind.Post, "citizen.post.everyday", 1000 + i, 0.0, true, null, dropped);
        }
        FlareHeld spared = hold.Hold("fp:fire", FlareHoldKind.Post, "citizen.post.fire", 5000, 0.0, false, null, dropped, true);
        Check(spared == null && dropped.Count == 0 && hold.Dropped == 0 && hold.Count == FlareWordsHold.Most && hold.Holds("fp:0"),
            "service-only hold: with the hold full a post of Your own AI's is not held and nothing is dropped for it or instead of it");
        FlareHeld talk = hold.Hold("fp:talk", FlareHoldKind.Post, "citizen.post.everyday", 5000, 0.0, true, null, dropped);
        Check(talk != null && dropped.Count == 1 && dropped[0].Key == "fp:0" && hold.Dropped == 1, "service-only hold: the pack's everyday posts are dropped by the bound as before");
        // one held while there is room is never the one let go, even when it is the oldest
        var roomy = new FlareWordsHold();
        dropped.Clear();
        FlareHeld first = roomy.Hold("fp:first", FlareHoldKind.Post, "citizen.post.accident", 1, 0.0, false, null, dropped, true);
        for (int i = 0; i < FlareWordsHold.Most - 1; i++)
        {
            roomy.Hold("fp:" + i, FlareHoldKind.Post, "citizen.post.everyday", 1000 + i, 0.0, true, null, dropped);
        }
        roomy.Hold("fp:new", FlareHoldKind.Post, "citizen.post.everyday", 9000, 0.0, true, null, dropped);
        Check(first != null && !first.Chatter && roomy.Holds("fp:first") && dropped.Count == 1 && dropped[0].Key == "fp:0",
            "service-only hold: a service-only post held while there was room is not the one let go, the oldest everyday post is");
    }

    private static bool HoldSpares(string hold)
    {
        string method = FlareMethod(hold, "private void HoldNew(");
        int chatter = method.IndexOf("bool chatter = p.Author == FlareAuthor.Citizen && p.Source == FlareSource.CityTalk;", StringComparison.Ordinal);
        int spared = chatter >= 0 ? method.IndexOf("bool spared = chatter && FlareTextsMap.ServiceTalk(p.Arg / 10) != null;", chatter, StringComparison.Ordinal) : -1;
        int call = spared >= 0 ? method.IndexOf("_wordsHold.Hold(key, kind, r.Intent, p.At, real, chatter && !spared, p, _holdDropped, spared);", spared, StringComparison.Ordinal) : -1;
        int drop = call >= 0 ? method.IndexOf("else if (!spared)", call, StringComparison.Ordinal) : -1;
        int dropCall = drop >= 0 ? method.IndexOf("Drop(p);", drop, StringComparison.Ordinal) : -1;
        return chatter > 0 && spared > chatter && call > spared && drop > call && dropCall > drop && dropCall - drop < 80;
    }

    private static void ServiceOnlyHoldSources()
    {
        string hold = TextsSource("Social/Flare/FlareDirector.Hold.cs"), words = TextsSource("Social/Flare/FlareWordsHold.cs");
        Check(HoldSpares(hold), "service-only hold sources: the hold's look spares the five kinds (held while there is room, never dropped)");
        Check(!HoldSpares(hold.Replace("else if (!spared)", "else")) && !HoldSpares(hold.Replace("chatter && !spared, p, _holdDropped, spared)", "chatter, p, _holdDropped)"))
              && !HoldSpares(hold.Replace("FlareTextsMap.ServiceTalk(p.Arg / 10) != null", "true")),
            "service-only hold sources: the guard fails when such a post is dropped by the bound, or the five kinds are not told apart");
        string method = FlareMethod(words, "public FlareHeld Hold(");
        int full = method.IndexOf("if (spared && _held.Count >= Most)", StringComparison.Ordinal);
        int normal = method.IndexOf("if (_held.Count >= Most)", StringComparison.Ordinal);
        Check(full > 0 && normal > full && method.IndexOf("return null;", full, StringComparison.Ordinal) < normal, "service-only hold sources: the bound hands a spared post back before any other is let go");
    }

    private static TextsHub HubOf(TextQueue pack, TextQueue service, PretendService runner) =>
        new TextsHub(pack, service)
        {
            Runner = new PretendRunner(), Service = runner, Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };

    private static int WrittenCounted(TextsHub hub, TextShownWhy why)
    {
        int n = 0;
        foreach (TextShown.Row row in hub.Tally.Rows)
        {
            n += row.Why[(int)why];
        }
        return n;
    }

    private static void ServiceOnlyUnasked()
    {
        // no service: no pack to ask either; counted as the written line for no pack, the reason shown
        var none = new TextsHub(new TextQueue()) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        TextRequest a = ServiceOnlyAsk("un:a", "citizen.post.fire", w => { });
        Check(!none.Ask(a, 0) && a.Shown == TextShownWhy.NoPack && WrittenCounted(none, TextShownWhy.NoPack) == 1 && a.Why.StartsWith("not asked", StringComparison.Ordinal),
            "service-only unasked: with no service the request says no pack and is counted as its written line");
        TextRequest held = ServiceOnlyAsk("un:held", "citizen.post.fire", w => { });
        held.HoldsLine = true;
        none.Ask(held, 1);
        Check(held.Shown == TextShownWhy.NoPack && WrittenCounted(none, TextShownWhy.NoPack) == 1, "service-only unasked: a post whose asker holds its line is not counted twice (the hold counts it)");
        // the options' test sample is a service-only request of a pack intent: never counted
        TextRequest sample = TextsAskOf("un:sample", "friend.news.good", null, w => { });
        sample.ServiceOnly = true;
        none.Ask(sample, 2);
        Check(sample.Shown == TextShownWhy.Model && WrittenCounted(none, TextShownWhy.NoPack) == 1, "service-only unasked: the options' test sample is not counted");
        // a value the card needs is missing
        var up = HubOf(new TextQueue(), new TextQueue(), new PretendService());
        TextRequest lack = TextsAskOf("un:lack", "citizen.post.market", null, w => { });
        lack.Use = TextUse.Posts;
        Check(!up.Ask(lack, 10) && lack.Shown == TextShownWhy.NoCard && WrittenCounted(up, TextShownWhy.NoCard) == 1, "service-only unasked: a value the card needs missing is counted as no card (the hold does not retry)");
        // the service's queue is full
        var packQ = new TextQueue();
        var busy = HubOf(packQ, new TextQueue(), new PretendService());
        TextRequest last = null;
        bool refused = false;
        for (int i = 0; i < 80 && !refused; i++)
        {
            last = ServiceOnlyAsk("un:q" + i, "citizen.post.visit", w => { });
            refused = !busy.Ask(last, 20);
        }
        Check(refused && last.Shown == TextShownWhy.Busy && WrittenCounted(busy, TextShownWhy.Busy) == 1 && packQ.Count == 0,
            "service-only unasked: a full service queue is counted as busy, the pack still never asked");
        // shared, resting
        TextRequest shared = ServiceOnlyAsk("un:shared", "citizen.post.policy", w => { });
        shared.Shared = true;
        var resting = HubOf(new TextQueue(), new TextQueue(), new PretendService { Resting = true });
        TextRequest rest = ServiceOnlyAsk("un:rest", "citizen.post.policy", w => { });
        Check(!up.Ask(shared, 30) && shared.Shown == TextShownWhy.Off && !resting.Ask(rest, 31) && rest.Shown == TextShownWhy.Failed,
            "service-only unasked: a shared feed is counted as off, a resting service as failed");
        string hub = TextsSource("Texts/TextsHub.cs");
        Check(UnaskedWired(hub) && !UnaskedWired(hub.Replace("Unasked(r, ServiceUnasked(r));", string.Empty)) && !UnaskedWired(hub.Replace("TextIntents.IsServiceOnly(r.Intent))\r\n                {\r\n                    Unasked", "true)\r\n                {\r\n                    Unasked")),
            "service-only unasked sources: the not-asked branch counts a service-only post, not the test sample, and the guard fails on a breaking variant");
    }

    private static bool UnaskedWired(string hub)
    {
        string ask = FlareMethod(hub, "public bool Ask(");
        int branch = ask.IndexOf("if (r.ServiceOnly)", StringComparison.Ordinal);
        int own = branch >= 0 ? ask.IndexOf("if (TextIntents.IsServiceOnly(r.Intent))", branch, StringComparison.Ordinal) : -1;
        int call = own >= 0 ? ask.IndexOf("Unasked(r, ServiceUnasked(r));", own, StringComparison.Ordinal) : -1;
        int ret = call >= 0 ? ask.IndexOf("return false;", call, StringComparison.Ordinal) : -1;
        int pack = ret >= 0 ? ask.IndexOf("string toService", ret, StringComparison.Ordinal) : -1;
        return branch > 0 && own > branch && call > own && ret > call && pack > ret && ret - call < 250;
    }
}
