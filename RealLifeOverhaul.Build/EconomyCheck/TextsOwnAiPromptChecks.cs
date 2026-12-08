using System;
using System.Collections.Generic;
using System.Text;
using RealLifeOverhaul.Texts;

// The service's prompt of stage 3: the rules for the persona, the facts, the chat so far and the freedom with its limits, and the
// examples that show them; the pack's prompt as before; the longest direct message's request within the context (TextsOwnAiHubChecks.cs).
internal static partial class Program
{
    private static void OwnAiPromptStage3()
    {
        OwnAiPromptRules();
        OwnAiPromptExamples();
        OwnAiPromptSize();
    }

    private static readonly string[] PromptNew =
    {
        "traits: who the character is and what they care about; let one colour the message when it fits; never list them or introduce yourself with them.",
        "facts: what is true here: weather, event, candidate, the reaction the game chose; name it as it is and keep to it.",
        "Earlier lines are the chat so far; answer only the last one; do not repeat what was said.",
        "You may invent harmless everyday detail that fits the character (a feeling, an opinion, something they noticed). "
            + "Never invent figures, prices, times, dates, appointments, promises, people's names, businesses, places or events that are not on the card, not even written out in words."
    };

    // The rules say what the persona, the facts and the earlier lines are for; the pack's prompt never does.
    private static void OwnAiPromptRules()
    {
        string rules = TextServicePrompt.Rules;
        bool all = true;
        foreach (string line in PromptNew)
        {
            all &= rules.Contains(line);
        }
        Check(all && !rules.Contains("Never add amounts, prices, numbers"),
            "your own AI, the prompt: the rules explain traits (colour, never list), facts (name it as it is), the chat so far (answer the last, repeat nothing) and the freedom to invent harmless detail but never a figure, name or place, not even in words");
        bool pack = true;
        foreach (string text in new[] { TextCard.System, TextCard.SystemSix, TextCard.ServiceSystem(TextIntents.DataV6, "en"), TextCard.ServiceSystem(TextIntents.DataV6, "de") })
        {
            pack &= !text.Contains("colour the message") && !text.Contains("harmless everyday detail") && !text.Contains("answer only the last one") && !text.Contains("the reaction the game chose");
        }
        Check(pack, "your own AI, the prompt: the pack's system turns have none of the service's new rules");
    }

    // A post with traits and a weather fact, a reply with a reaction, a direct message with three earlier lines; no figure on a new line.
    private static void OwnAiPromptExamples()
    {
        string[] posts = TextServicePrompt.Examples(TextServicePrompt.Kind.Post), replies = TextServicePrompt.Examples(TextServicePrompt.Kind.Reply), messages = TextServicePrompt.Examples(TextServicePrompt.Kind.Message);
        bool post = false, reply = false, said3 = false, figures = false;
        for (int i = 0; i < 4; i += 2)
        {
            post |= posts[i].Contains("\ntraits: ") && posts[i].Contains("weather: rain today");
            reply |= replies[i].Contains("reaction: ") && replies[i].Contains("\nhistory:\n");
            int at = messages[i].IndexOf("\nhistory:\n", StringComparison.Ordinal);
            if (at >= 0)
            {
                int end = messages[i].IndexOf("\nwrite: ", at, StringComparison.Ordinal);
                said3 |= end > at && messages[i].Substring(at + 10, end - at - 10).Split('\n').Length == 3;
            }
        }
        foreach (TextServicePrompt.Kind kind in new[] { TextServicePrompt.Kind.Post, TextServicePrompt.Kind.Reply, TextServicePrompt.Kind.Message })
        {
            foreach (string card in TextServicePrompt.Examples(kind))
            {
                foreach (string line in card.Split('\n'))
                {
                    bool own = line.StartsWith("who: ", StringComparison.Ordinal) || line.StartsWith("when: ", StringComparison.Ordinal);
                    figures |= !own && TextServiceExtras.HasDigit(line);   // only the card's own figures: the age and the time
                }
            }
        }
        Check(post && reply && said3 && !figures,
            "your own AI, the prompt: the examples show a post with traits and a weather fact, a reply with a reaction, and a message with three earlier lines, and no figure beyond the card's own age and time");
    }

    // The longest direct message: a full persona, three facts, three earlier lines at the cap and the longest typed line, with the rules and the examples.
    private static void OwnAiPromptSize()
    {
        var serviceQ = new TextQueue();
        var hub = new TextsHub(new TextQueue(), serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };
        TextRequest r = TextsAskOf("size:dm", "friend.dm.answer", null, w => { });
        for (int i = 0; i < TextServiceExtras.PersonaMost; i++)
        {
            r.Who.Persona.Add(PromptFill(i));
            r.AddServiceFact(PromptFill(i + 3));
            r.AddServiceLine(i % 2 == 0 ? "Dana Reyes" : "Alex", PromptFill(i + 6));
        }
        r.History.Add(new TextSaid("Alex", HistoryLongLine()));
        bool asked = hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        int bytes = job == null ? int.MaxValue : Encoding.UTF8.GetByteCount(job.System) + Encoding.UTF8.GetByteCount(job.Card);
        for (int i = 0; job != null && job.Examples != null && i < job.Examples.Length; i++)
        {
            bytes += Encoding.UTF8.GetByteCount(job.Examples[i]);
        }
        int tokens = bytes / PromptBytesAToken;
        Console.WriteLine("    your own AI, the longest direct message: " + bytes + " bytes, about " + tokens + " tokens at " + PromptBytesAToken + " bytes a token, " + bytes / 3 + " at three");
        Check(asked && job != null && job.Card.Contains("history:\n") && tokens <= 1000,
            "your own AI, the prompt: the longest direct message's request (full persona, three facts, three earlier lines at the cap, the longest typed line, the rules and the examples) is at most 1000 tokens (" + tokens + " at " + PromptBytesAToken + " bytes a token)");
    }

    // English prose takes about four bytes a token (the history check's three overstates it on purpose, for the pack's small context);
    // the service's context is 4096 tokens or more, so four is the estimate here.
    private const int PromptBytesAToken = 4;

    // Plain words, cut at the item cap, so the card is as long as the caps let it be and not a run of letters.
    private static string PromptFill(int seed)
    {
        string[] words = { "likes", "a", "long", "quiet", "walk", "by", "the", "river", "after", "work", "and", "loves", "coffee", "with", "friends", "on", "sundays" };
        var b = new StringBuilder();
        for (int i = 0; b.Length < TextServiceExtras.ItemMost; i++)
        {
            b.Append(b.Length > 0 ? " " : string.Empty).Append(words[(seed + i) % words.Length]);
        }
        return TextServiceExtras.Cut(b.ToString());
    }
}
