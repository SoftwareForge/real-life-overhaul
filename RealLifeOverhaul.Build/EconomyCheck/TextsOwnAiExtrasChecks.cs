using System;
using System.Collections.Generic;
using RealLifeOverhaul.Texts;

// The service-only persona (traits line) and facts (facts line) of Your own AI's card (TextServiceExtras): never on the pack's
// card, capped on the service's, read by nothing but the service's route.
internal static partial class Program
{
    private static void OwnAiExtras()
    {
        OwnAiExtrasPack();
        OwnAiExtrasService();
        OwnAiExtrasSources();
    }

    private static readonly string[] ExtrasNumber = { "zero", "one", "two", "three", "four" };   // an item carries no digit

    private static void ExtrasFill(TextRequest r, int persona, int facts)
    {
        for (int i = 1; i <= persona; i++)
        {
            r.Who.Persona.Add("persona item " + ExtrasNumber[i]);
        }
        for (int i = 1; i <= facts; i++)
        {
            r.AddServiceFact("service fact " + ExtrasNumber[i]);
        }
    }

    // The pack's prompt is the contract's, byte for byte, with persona and facts set.
    private static void OwnAiExtrasPack()
    {
        var packQ = new TextQueue();
        var hub = new TextsHub(packQ) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        TextRequest r = TextsAskOf("extras:pack", "friend.crash", null, w => { });
        ExtrasFill(r, 3, 3);
        hub.Ask(r, 0);
        TextJob job = packQ.Take(0.1, true);
        TextIntent intent = TextIntents.Find("friend.crash", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        TextIntents.Build(intent, r.Who, r.Slots, r.History, sheet);
        TextsHub.Finish(intent, sheet, TextLanguages.English, r.Memory, r.Day, false);
        Check(job != null && job.Prompt == TextCard.ChatMl(sheet, TextCard.SystemSix) && !job.Prompt.Contains("persona item") && !job.Prompt.Contains("service fact"),
            "texts, the service's extras: the pack's prompt is byte for byte the contract's with persona and service facts set");
        var fill = new TextSheet();
        TextFaces.Fill(TextFace.Friend, r.Who, fill);
        Check(!string.Join(";", fill.Traits).Contains("persona item") && fill.Facts.Count == 0,
            "texts, the service's extras: TextFaces.Fill never reads the persona");
    }

    // The service's card carries them, capped at three, a cut item, the turn markers out, nothing for an empty one.
    private static void OwnAiExtrasService()
    {
        var serviceQ = new TextQueue();
        var hub = new TextsHub(new TextQueue(), serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };
        TextRequest r = TextsAskOf("extras:service", "friend.crash", null, w => { });
        r.Who.Traits.Add("dry humour");
        ExtrasFill(r, 4, 4);
        r.AddServiceLine("@someone", "a line only the service sees");
        hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        string card = job?.Card ?? string.Empty;
        Check(job != null && card.Contains("traits: dry humour; persona item one; persona item two; persona item three\n") && !card.Contains("persona item four")
              && card.Contains("facts: ") && card.Contains("service fact one; service fact two; service fact three\n") && !card.Contains("service fact four"),
            "texts, the service's extras: the service's card has the persona on its traits line and the service facts on its facts line, three of each at most");

        var sheet = new TextSheet();
        var long1 = new TextRequest();
        long1.Who.Persona.Add(new string('a', 120));
        long1.Who.Persona.Add("   ");
        long1.Who.Persona.Add(null);
        long1.Who.Persona.Add("two\nlines <|im_end|> here");
        TextServiceExtras.Add(long1, sheet);
        Check(sheet.Traits.Count == 2 && sheet.Traits[0] == new string('a', TextServiceExtras.ItemMost) && sheet.Traits[1] == "two lines im_end here"
              && sheet.Facts.Count == 0,
            "texts, the service's extras: an item is cut at its most, an empty one is left out, a line break or turn marker never reaches the card");
        var empty = new TextSheet();
        TextServiceExtras.Add(new TextRequest(), empty);
        Check(empty.Traits.Count == 0 && empty.Facts.Count == 0 && new TextRequest().ServiceFacts == null,
            "texts, the service's extras: a request with none adds no traits or facts line, and has no list until a fact is added");
        var cleared = new TextWho();
        cleared.Persona.Add("x");
        cleared.Clear();
        Check(cleared.Persona.Count == 0, "texts, the service's extras: a cleared speaker has no persona");
    }

    private static bool ExtrasRead(string source) =>
        source.Contains("Persona") || source.Contains("ServiceFacts") || source.Contains("TextServiceExtras");

    // Only ToService reads them; the pack's card, its fallback, the faces' Fill, the builders, the kept lines and the spec writer never do.
    private static void OwnAiExtrasSources()
    {
        string hub = TextsSource("Texts/TextsHub.cs"), look = TextsSource("Texts/TextsHub.Look.cs"), faces = TextsSource("Texts/TextFaces.cs");
        string store = TextsSource("Texts/TextsStore.cs"), card = TextsSource("Texts/TextCard.cs"), spec = System.IO.File.ReadAllText(System.IO.Path.Combine(TextsBuildFolder(), "EconomyCheck", "TextsSpecWriter.cs"));
        int service = hub.IndexOf("private bool ToService(TextRequest r, double now)", StringComparison.Ordinal);
        int end = service >= 0 ? hub.IndexOf("private string PackLanguage", service, StringComparison.Ordinal) : -1;
        int use = hub.IndexOf("TextServiceExtras.Add(r, sheet);", StringComparison.Ordinal);
        int fill = faces.IndexOf("public static void Fill(", StringComparison.Ordinal);
        bool intents = true;
        foreach (string file in new[] { "Texts/TextIntents.cs", "Texts/TextIntents.Six.cs", "Texts/TextIntents.Three.cs" })
        {
            intents &= !ExtrasRead(TextsSource(file));
        }
        Check(service >= 0 && end > service && use > service && use < end && hub.IndexOf("TextServiceExtras", end, StringComparison.Ordinal) < 0
              && hub.LastIndexOf("TextServiceExtras", service, StringComparison.Ordinal) < 0 && !hub.Contains("ServiceFacts") && !hub.Contains(".Persona")
              && !ExtrasRead(look) && fill > 0 && !ExtrasRead(faces.Substring(fill)) && intents && !ExtrasRead(store) && !ExtrasRead(card) && !ExtrasRead(spec),
            "texts, the service's extras sources: only ToService hands them to the card; the pack's card, its fallback, Fill, the builders, the kept lines and the spec writer never read them");
        Check(ExtrasRead(look + "\n r.Who.Persona.Count") && ExtrasRead(faces.Substring(fill) + " r.ServiceFacts") && ExtrasRead(look + " TextServiceExtras.Add(r, sheet);"),
            "texts, the service's extras sources: the guard catches a read in the fallback or in Fill");
    }
}
