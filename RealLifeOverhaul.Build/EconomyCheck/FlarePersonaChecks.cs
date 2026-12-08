using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Population;
using RealLifeOverhaul.Texts;
using PopField = RealLifeOverhaul.Population.Field;

// The citizens' persona only your own AI's card carries (FlareTextsPersona): words from the persona kind, and with Living population
// the real resident's work, household, tastes and favourite shop; a friend from their own job, tastes and age; an influencer by their niche.
// Digit-free, three items at most, nothing without data but the kind, the age band and the district.
internal static partial class Program
{
    private static void FlarePersonaChecks()
    {
        FlarePersonaKinds();
        FlarePersonaResident();
        FlarePersonaHome();
        FlarePersonaOthers();
        FlarePersonaCity();
        FlarePersonaAge();
        FlarePersonaSources();
    }

    private static List<string> PersonaOf(FlarePersonaFacts f, int seed = 3)
    {
        var into = new List<string>();
        FlareTextsPersona.Words(f, seed, into);
        return into;
    }

    private static bool PersonaDigitFree(List<string> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            for (int k = 0; k < items[i].Length; k++)
            {
                if (char.IsDigit(items[i][k]))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // Each persona kind in words; with nothing else known: the kind, the age band and the district.
    private static void FlarePersonaKinds()
    {
        string[] kinds = { "commutes to work", "loves eating out", "a parent", "a student", "retired", "into fitness", "grumpy", "likes a night out" };
        bool words = true, shape = true;
        for (int k = 0; k < kinds.Length; k++)
        {
            List<string> items = PersonaOf(new FlarePersonaFacts { Kind = (FlarePersona)k, Age = 34, District = "Midtown" });
            words &= items.Count > 0 && items[0] == kinds[k];
            shape &= items.Count == 3 && items[1] == "in their thirties" && items[2] == "lives in Midtown" && PersonaDigitFree(items);
        }
        Check(words, "flare persona: each of the eight persona kinds has its own words (a student, retired, a parent, loves eating out, likes a night out, into fitness, commutes to work, grumpy)");
        Check(shape, "flare persona: with no resident behind them the words are the kind, the age band and the district, and no digit");
        var bands = new[] { 15, 19, 20, 29, 30, 49, 50, 69, 70, 85, 120 };
        string[] expect = { "in their teens", "in their teens", "in their twenties", "in their twenties", "in their thirties", "in their forties", "in their fifties", "in their sixties", "in their seventies", "in their eighties or older", "in their eighties or older" };
        bool band = true;
        for (int i = 0; i < bands.Length; i++)
        {
            band &= FlareTextsPersona.Band(bands[i]) == expect[i];
        }
        Check(band && FlareTextsPersona.Band(0) == null && FlareTextsPersona.Band(-4) == null, "flare persona: an age is told as its decade in words, never a figure, and none for an age not told");
        List<string> bare = PersonaOf(new FlarePersonaFacts { Kind = FlarePersona.Student });
        List<string> odd = PersonaOf(new FlarePersonaFacts { Kind = (FlarePersona)99, District = "  " });
        Check(bare.Count == 1 && bare[0] == "a student" && odd.Count == 0, "flare persona: a kind with no age and no district is one item; a kind of nobody's and a blank district make none, never an empty item");
    }

    // The resident's work or status first, then the household, then what they like and the shop they are a regular at.
    private static void FlarePersonaResident()
    {
        var tech = new FlarePersonaFacts { Kind = FlarePersona.Commuter, Resident = true, Age = 41, Status = Status.Worker, Field = PopField.Tech, Employer = "Brightlane Labs", Home = FlareHome.Partner, Children = 2, Tastes = 1u << 6, Regular = "Fresh Corner" };
        List<string> a = PersonaOf(tech);
        Check(a.Count == 3 && a[0] == "works in tech at Brightlane Labs" && a[1] == "lives with a partner and two children" && a[2] == "likes the cinema, a regular at Fresh Corner" && PersonaDigitFree(a),
            "flare persona: a resident's words are their work and employer, their household and children as words, and what they like with the shop they are a regular at");
        string[] fields = { "works in a job", "works in service", "works in the trades", "works in an office", "works in a professional job", "works in tech", "works in a creative job", "works in the public sector", "works in management" };
        bool field = true;
        for (int i = 0; i < fields.Length; i++)
        {
            field &= PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Worker, Field = (PopField)i })[0] == fields[i];
        }
        Check(field, "flare persona: each field of work has its words, and a worker with none a plain job");
        Check(PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Worker, Field = PopField.Trades, Employer = "Studio 54" })[0] == "works in the trades",
            "flare persona: an employer whose name has a digit is left out, the work stays");
        string longName = "The Very Long Named Company of Greater Metropolitan Industrial Holdings Limited";
        List<string> longWork = PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Worker, Field = PopField.Tech, Employer = longName });
        List<string> longNone = PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Worker, Employer = longName });
        Check(longWork.Count == 1 && longWork[0] == "works in tech" && longNone.Count == 1 && longNone[0] == "works in a job",
            "flare persona: an employer's name too long for the item is left out whole, the work words stay, never cut mid-word");
        var each = new Dictionary<Status, string>
        {
            { Status.Pupil, "at school" }, { Status.Student, "a student" }, { Status.Unemployed, "out of work and looking" }, { Status.Retired, "retired" }, { Status.Home, "stays at home" }
        };
        bool status = true;
        foreach (KeyValuePair<Status, string> e in each)
        {
            status &= PersonaOf(new FlarePersonaFacts { Resident = true, Status = e.Key, Field = PopField.Tech, Employer = "Brightlane Labs" })[0] == e.Value;
        }
        List<string> child = PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Child, Kind = FlarePersona.Grumpy });
        Check(status && child.Count == 1 && child[0] == "grumpy", "flare persona: a status of work-less people has its words and takes no employer; a status with none falls to the persona kind");
        // tastes: two at most, and only those the household has
        var all = new FlarePersonaFacts { Resident = true, Status = Status.Retired, Tastes = (1u << GenerateRules.TasteBits) - 1 };
        bool two = true;
        for (int seed = 0; seed < 40 && two; seed++)
        {
            List<string> items = PersonaOf(all, seed);
            string like = items.Count > 1 ? items[1] : string.Empty;
            two &= items.Count == 2 && like.StartsWith("likes ", StringComparison.Ordinal) && like.Split(new[] { " and " }, StringSplitOptions.None).Length == 2 && like.IndexOf(',') < 0 && PersonaDigitFree(items);
        }
        Check(two, "flare persona: a household with every taste gives two at most, joined by 'and', whatever the seed");
        var one = new FlarePersonaFacts { Resident = true, Status = Status.Retired, Tastes = 1u << 15 };
        var none = new FlarePersonaFacts { Resident = true, Status = Status.Retired, Tastes = 1u << 12, Regular = "Fresh Corner" };
        Check(PersonaOf(one)[1] == "likes coffee" && PersonaOf(none)[1] == "a regular at Fresh Corner" && PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Retired, Regular = "Pier 9" }).Count == 1,
            "flare persona: one taste is 'likes coffee'; a taste with no words is no taste; a shop alone is 'a regular at it', a shop with a digit in its name none");
        var grumpy = new FlarePersonaFacts { Kind = FlarePersona.Grumpy, Resident = true, Status = Status.Retired, Home = FlareHome.Alone, Tastes = 1u << 3 };
        var grumpy3 = new FlarePersonaFacts { Kind = FlarePersona.Grumpy, Resident = true, Status = Status.Retired, Home = FlareHome.Alone };
        List<string> g = PersonaOf(grumpy), g3 = PersonaOf(grumpy3);
        Check(g.Count == 3 && g[2] == "likes nights out" && g3.Count == 3 && g3[2] == "grumpy", "flare persona: three items at most, the kind's grumpy last of all and dropped when the rest fill the line");
    }

    private static void FlarePersonaHome()
    {
        string[] kids = { "lives with a partner", "lives with a partner and a child", "lives with a partner and two children", "lives with a partner and three children", "lives with a partner and many children", "lives with a partner and many children" };
        bool partner = true, single = true;
        for (int n = 0; n < kids.Length; n++)
        {
            partner &= PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Partner, Children = n })[0] == kids[n];
            single &= PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Shared, Children = n }).Count > 0;
        }
        Check(partner && single, "flare persona: the children of a household are a, two, three or many, in words and never a count");
        Check(PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Shared, Children = 2 })[0] == "a parent of two children"
              && PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Shared, Children = 1 })[0] == "a parent of a child"
              && PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Alone, Children = 1 })[0] == "a parent of a child",
            "flare persona: a parent with no partner at home is a parent of a child or of two");
        Check(PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Alone })[0] == "lives alone"
              && PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Parents })[0] == "lives with their parents"
              && PersonaOf(new FlarePersonaFacts { Resident = true, Home = FlareHome.Shared })[0] == "shares a home"
              && PersonaOf(new FlarePersonaFacts { Resident = true, Status = Status.Retired, Home = FlareHome.Unknown }).Count == 1,
            "flare persona: alone, with their parents, sharing a home; a household not known adds nothing");
    }

    // A friend by their own job, tastes and age; an influencer by their niche.
    private static void FlarePersonaOthers()
    {
        var into = new List<string>();
        FlareTextsPersona.FriendWords("nurse", FlareTaste.Sport | FlareTaste.Food | FlareTaste.Night | FlareTaste.Cheers, into);
        Check(into.Count == 3 && into[0] == "works as a nurse" && into[1] == "into fitness" && into[2] == "loves eating out" && PersonaDigitFree(into),
            "flare persona: a friend's words are their own job, then their tastes, two at most, three items in all");
        into.Clear();
        FlareTextsPersona.FriendWords("Engineer", FlareTaste.Night, into);
        FlareTextsPersona.FriendWords(null, FlareTaste.Flaky | FlareTaste.Shops | FlareTaste.None, into);
        FlareTextsPersona.FriendWords("room 101", FlareTaste.Cheers, into);
        Check(into.Count == 3 && into[0] == "works as an engineer" && into[1] == "likes a night out" && into[2] == "kind-hearted",
            "flare persona: a friend with no job and no taste Flare words adds nothing; a job with a digit is left out, its taste stays, an article agrees");
        string[] niches = { "posts about food", "posts about fashion", "posts about fitness", "posts about nightlife", "posts about tech", "posts about local news", "posts about business" };
        bool niche = true;
        for (int i = 0; i < niches.Length; i++)
        {
            into.Clear();
            FlareTextsPersona.InfluencerWords((FlareNiche)i, into);
            niche &= into.Count == 1 && into[0] == niches[i];
        }
        into.Clear();
        FlareTextsPersona.InfluencerWords((FlareNiche)40, into);
        Check(niche && into.Count == 0, "flare persona: an influencer posts about their niche; a niche nobody knows adds nothing");
    }

    // A real city of the population: the voices' residents read, their words as the director gives them.
    private static void FlarePersonaCity()
    {
        FlareResidentRig rig = FlareResidentCity(42, 2000, (int)FlareTier.Local);
        PopulationState s = rig.S;
        int worded = 0, tastes = 0, work = 0, home = 0, regular = 0, employer = 0;
        bool digits = true, most = true, none = true;
        for (int v = 0; v < rig.C.Voices.Length; v++)
        {
            int slot = FlareCityRules.Slot(rig.Pass.PersonSlot, s, rig.C.Voices[v]);
            if (slot < 0)
            {
                continue;
            }
            var f = new FlarePersonaFacts { Kind = FlareCityRules.PersonaOf(s, slot, s.Day), Age = FlareCityRules.Age(s, slot, s.Day) };
            FlareTextsPersona.Read(s, rig.C, slot, s.Day, ref f);
            f.Employer = f.EmployerKey != null ? "Brightlane Labs" : null;
            f.Regular = f.RegularKey != null ? "Fresh Corner" : null;
            List<string> items = PersonaOf(f, v);
            digits &= PersonaDigitFree(items);
            most &= items.Count <= 3;
            none &= items.Count > 0;
            for (int i = 0; i < items.Count; i++)
            {
                none &= items[i].Trim().Length > 0 && items[i].Length <= TextServiceExtras.ItemMost;
            }
            worded += items.Count > 0 ? 1 : 0;
            tastes += items.Exists(x => x.StartsWith("likes ", StringComparison.Ordinal)) ? 1 : 0;
            work += f.Status == Status.Worker && items[0].StartsWith("works ", StringComparison.Ordinal) ? 1 : 0;
            home += f.Home != FlareHome.Unknown ? 1 : 0;
            regular += f.RegularKey != null ? 1 : 0;
            employer += f.EmployerKey != null ? 1 : 0;
        }
        Check(worded == rig.C.Voices.Length && digits && most && none, "flare persona city: every one of the city's voices has words, three at most, none empty or over its length, none with a digit (" + worded + " of " + rig.C.Voices.Length + ")");
        Check(tastes > 0 && work > 0 && home > 0 && employer > 0 && regular > 0,
            "flare persona city: the city's residents give work, household, tastes, an employer and a shop they follow (" + work + " workers, " + home + " households, " + tastes + " with tastes, " + employer + " employers, " + regular + " regulars)");
        var nobody = new FlarePersonaFacts();
        FlareTextsPersona.Read(s, rig.C, s.People.Count + 5, s.Day, ref nobody);
        FlareTextsPersona.Read(s, rig.C, -1, s.Day, ref nobody);
        var noCity = new FlarePersonaFacts();
        int first = FlareCityRules.Slot(rig.Pass.PersonSlot, s, rig.C.Voices[0]);
        FlareTextsPersona.Read(s, null, first, s.Day, ref noCity);
        Check(!nobody.Resident && nobody.EmployerKey == null && nobody.RegularKey == null && noCity.Resident && noCity.RegularKey == null,
            "flare persona city: a slot past the table or none is nobody: no resident, no employer, no shop, no exception; without Flare's city a resident has no shop");
    }

    // The friend's real age is on the service card only; the pack's card is byte for byte what it was.
    private static void FlarePersonaAge()
    {
        var serviceQ = new TextQueue();
        var hub = new TextsHub(new TextQueue(), serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };
        TextRequest withAge = TextsAskOf("age:service", "friend.crash", null, w => { });
        withAge.Who.ServiceAge = 44;
        hub.Ask(withAge, 0);
        TextJob service = serviceQ.Take(0.1, true);
        TextJob[] packs = new TextJob[2];
        for (int n = 0; n < 2; n++)
        {
            var q = new TextQueue();
            var plain = new TextsHub(q) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
            TextRequest r = TextsAskOf("age:pack", "friend.crash", null, w => { });
            r.Who.ServiceAge = n == 0 ? 44 : 0;
            plain.Ask(r, 0);
            packs[n] = q.Take(0.1, true);
        }
        TextJob pack = packs[0], before = packs[1];
        Check(service != null && service.Card.Contains("Dana Reyes, 44, nurse") && !service.Card.Contains("Dana Reyes, 30, nurse"),
            "flare persona age: the service's card has the age the request names for it");
        Check(pack != null && before != null && pack.Prompt.Contains("Dana Reyes, 30, nurse") && !pack.Prompt.Contains("44") && pack.Prompt == before.Prompt,
            "flare persona age: the pack's prompt keeps the age on the card, byte for byte as without a service age");
        // A card that cannot be built throws (no such intent): the pack's age is back on the speaker all the same.
        TextRequest thrower = TextsAskOf("age:throw", "friend.crash", null, w => { });
        thrower.Who.ServiceAge = 44;
        bool threw = false;
        try
        {
            TextsHub.BuildService(null, thrower, new TextSheet());
        }
        catch (NullReferenceException)
        {
            threw = true;
        }
        TextRequest fine = TextsAskOf("age:fine", "friend.crash", null, w => { });
        fine.Who.ServiceAge = 44;
        var made = new TextSheet();
        bool built = TextsHub.BuildService(TextIntents.Find("friend.crash", null, TextIntents.DataV6), fine, made);
        Check(threw && thrower.Who.Age == 30 && thrower.Who.ServiceAge == 44 && built && fine.Who.Age == 30 && made.Who.Contains(", 44, "),
            "flare persona age: a card that throws while it is built leaves the pack's age on the speaker; one that is built names the true age and gives the pack's back");
        var who = new TextWho { Age = 20 };
        who.ServiceAge = 50;
        who.Clear();
        Check(who.ServiceAge == 0, "flare persona age: a cleared speaker has no service age");
        var extras = new TextRequest();
        extras.Who.Persona.Add("two children");
        extras.Who.Persona.Add("works at Studio 54");
        extras.Who.Persona.Add("in their thirties 5");
        extras.AddServiceFact("5th Avenue Fair");
        extras.AddServiceFact("a street fair");
        var sheet = new TextSheet();
        TextServiceExtras.Add(extras, sheet);
        Check(sheet.Traits.Count == 1 && sheet.Traits[0] == "two children" && sheet.Facts.Count == 1 && sheet.Facts[0] == "a street fair",
            "flare persona: an item with a digit never reaches the card, 'two children' does");
    }

    private static void FlarePersonaSources()
    {
        string persona = TextsSource("Social/Flare/FlareTextsPersona.cs"), resident = TextsSource("Social/Flare/FlareTextsPersona.Resident.cs"), dir = TextsSource("Social/Flare/FlareDirector.Persona.cs");
        string texts = TextsSource("Social/Flare/FlareDirector.Texts.cs"), comments = TextsSource("Social/Flare/FlareDirector.Comments.cs"), answers = TextsSource("Social/Flare/FlareDirector.Answers.cs");
        string hub = TextsSource("Texts/TextsHub.cs"), faces = TextsSource("Texts/TextFaces.cs"), look = TextsSource("Texts/TextsHub.Look.cs");
        bool free = true;
        foreach (string source in new[] { persona, resident })
        {
            free &= !source.Contains("UnityEngine") && !source.Contains("FlareCityGame") && !source.Contains("Localizor") && !source.Contains("FlareBridges") && !source.Contains("using System.Linq");
        }
        Check(free && persona.Contains("namespace RealLifeOverhaul.Flare") && dir.Contains("FlareCityGame.NameOf("), "flare persona sources: the words and the resident's read are game-free; only the director names a business");
        int citizen = texts.IndexOf("private bool Citizen(int number, TextRequest r, long at = -1)", StringComparison.Ordinal);
        int friendReply = texts.IndexOf("private TextRequest FriendReplyRequest(", StringComparison.Ordinal);
        int commenter = comments.IndexOf("private bool Commenter(", StringComparison.Ordinal);
        int poster = comments.IndexOf("private FlareCommentPost Poster(", StringComparison.Ordinal);
        int dmWho = answers.IndexOf("private bool DmWho(", StringComparison.Ordinal);
        int dmEnd = dmWho >= 0 ? answers.IndexOf("case FlareDmSpeaker.Friend:", dmWho, StringComparison.Ordinal) : -1;
        Check(citizen >= 0 && texts.IndexOf("CitizenPersona(number, c, r.Who);", citizen, StringComparison.Ordinal) > citizen
              && friendReply >= 0 && texts.IndexOf("FriendPersona(person, r.Who);", friendReply, StringComparison.Ordinal) > friendReply
              && commenter >= 0 && poster > commenter && comments.IndexOf("CitizenPersona(c.Who, citizen, who);", commenter, StringComparison.Ordinal) > commenter
              && comments.IndexOf("FriendPersona(person, who);", commenter, StringComparison.Ordinal) > commenter && comments.IndexOf("InfluencerPersona(inf, who);", commenter, StringComparison.Ordinal) > commenter
              && dmWho >= 0 && dmEnd > dmWho && answers.IndexOf("CitizenPersona(number, c, r.Who);", dmWho, StringComparison.Ordinal) > dmWho && answers.IndexOf("InfluencerPersona(inf, r.Who);", dmWho, StringComparison.Ordinal) > dmWho,
            "flare persona sources: a city person's post, a friend's reply, a comment's three writers and a message's citizen and influencer each get their persona");
        Check(dir.Contains("who.ServiceAge = person.Age;") && !texts.Contains("Age = person.Age") && !comments.Contains("Age = person.Age") && !answers.Contains("Age = person.Age"),
            "flare persona sources: a friend's real age goes to the service card only, the pack's age as before");
        int service = hub.IndexOf("private bool ToService(TextRequest r, double now)", StringComparison.Ordinal);
        int end = service >= 0 ? hub.IndexOf("private string PackLanguage", service, StringComparison.Ordinal) : -1;
        int fill = faces.IndexOf("public static void Fill(", StringComparison.Ordinal);
        int buildAt = hub.IndexOf("internal static bool BuildService(", StringComparison.Ordinal);
        string built = buildAt > 0 ? hub.Substring(buildAt, hub.IndexOf("private string PackLanguage", buildAt, StringComparison.Ordinal) - buildAt) : string.Empty;
        Check(service >= 0 && end > service && hub.IndexOf("BuildService(intent, r, sheet)", service, StringComparison.Ordinal) > service && hub.IndexOf("BuildService(intent, r, sheet)", service, StringComparison.Ordinal) < end
              && built.Contains("finally") && built.IndexOf("r.Who.Age = packAge;", built.IndexOf("finally", StringComparison.Ordinal), StringComparison.Ordinal) > 0
              && hub.IndexOf("ServiceAge", StringComparison.Ordinal) > buildAt && hub.LastIndexOf("ServiceAge", StringComparison.Ordinal) < buildAt + built.Length
              && fill > 0 && !PersonaSourceReads(faces.Substring(fill)) && !PersonaSourceReads(look) && !PersonaSourceReads(TextsSource("Texts/TextIntents.cs")) && !PersonaSourceReads(TextsSource("Texts/TextsStore.cs")),
            "flare persona sources: only ToService reads the service age; the fallback, the builders and the faces' Fill never do");
        Check(!TextsSource("Social/Flare/FlareCommentRules.cs").Contains("Persona") && !dir.Contains("TextTag") && !dir.Contains("About"),
            "flare persona sources: the persona is not part of what a comment is kept against");
        Check(PersonaSourceReads(look + " who.ServiceAge") && PersonaSourceReads(faces.Substring(fill) + " s.Who = w.ServiceAge;"),
            "flare persona sources: the guard catches a service age read in the fallback or in Fill");
    }

    private static bool PersonaSourceReads(string source) => source.Contains("ServiceAge");
}
