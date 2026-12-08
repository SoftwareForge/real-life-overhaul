using System;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// What Your own AI is sent with a card of data v6: a system turn of rules only (what each line of the card means, to answer
    /// the history's last line, the freedom and the limits), and two short examples of the kind of message asked, sent as turns
    /// of their own before the card (TextServiceRules.Build), so the model answers a card instead of writing the pattern on.
    /// Only the service reads them: the pack keeps the turn it was trained on (TextCard.SystemSix). Free of "!" and dashes, as
    /// the replies must be. Game-free. COST: a string made once for each language.
    /// </summary>
    public static class TextServicePrompt
    {
        public enum Kind
        {
            Post,      // a post, a review, the paper
            Reply,     // a comment or a reply under a post
            Message    // a text, a direct message, a spoken line
        }

        /// <summary>The card's lines explained and the rules; the language follows.</summary>
        public const string Rules =
            "You write one message for a character in the game Big Ambitions, a life and business game in a big modern city. "
            + "You get a card, one field per line:\n"
            + "who, role, traits, mood, style: the character who writes, and how they sound.\n"
            + "player: the player's character.\n"
            + "when: the day and time in the game.\n"
            + "news: what happened, the reason for this message.\n"
            + "facts: what is true here; use it as it is.\n"
            + "memory: what the character remembers of the player.\n"
            + "history: the thread or the chat so far, oldest first; its last line is the message you answer.\n"
            + "write: the kind of message. must: words it has to contain. lang: the language to write in.\n"
            + "\n"
            + "When there is a history, reply to its last line and pick up one concrete detail from it.\n"
            + "Sound like a real person: an opinion, a feeling or a small everyday observation of the character's own is welcome.\n"
            + "Never add amounts, prices, numbers, times, dates, appointments, promises or events that are not on the card.\n"
            + "Write in the language the lang line names; English in plain British English.\n"
            + "No dashes and no exclamation marks. One short message on one line and nothing else: no quotes around it, no name in front, no notes.\n"
            + CopyRule + "\n"
            + "Stay in character and never say you are an AI.";

        /// <summary>The rule against the examples' wording: a small model copied the opening of one into nearly every reply.</summary>
        public const string CopyRule =
            "The cards and messages before the last card are only examples of the form: never reuse their phrases, and never start with the same word as any of them.";

        // The examples of each kind, a card and its message in turn: sent as user and assistant turns. Their first words differ
        // from each other and are plain, since a model tends to begin as they do.
        private static readonly string[] Posts =
        {
            "who: Nora (@nora_eats), 31, lives in Midtown\nrole: a city resident on Flare\nstyle: dry\nwhen: Saturday 19:10\n"
            + "news: people in Midtown are talking about food\nfacts: topic: food; district: Midtown\nwrite: flare post\nlang: en",
            "Finally tried the noodle place by my office, and it is worth the queue, which I never say about anything.",
            "who: Sam (@sam_city), 44, lives in Hell's Kitchen\nrole: a city resident on Flare\nstyle: grumpy, lowercase\nwhen: Monday 08:20\n"
            + "news: people in Hell's Kitchen are talking about the weather\nfacts: topic: weather; district: Hell's Kitchen\nwrite: flare post\nlang: en",
            "rain again and my umbrella gave up halfway down the block. very on brand for this street."
        };

        private static readonly string[] Replies =
        {
            "who: Kofi (@kofi), 20, lives in Midtown\nrole: a city resident on Flare\nstyle: cheerful\nwhen: Thursday 13:30\n"
            + "news: Kofi replies to a post by Imani about weather\nfacts: topic: weather\nhistory:\n  @imani_city: Sunny all morning and I left my sunglasses at home. Classic.\n"
            + "write: flare reply\nlang: en",
            "Left mine at home too, and the glare off the shop windows on my street is brutal today.",
            "who: Green Leaf Grocers (@greenleaf), a shop in Murray Hill\nrole: a business on Flare\nstyle: warm\n"
            + "news: Green Leaf Grocers answers a review\nhistory:\n  @tasha: Lovely fresh herbs but the queue at the till took ages.\nwrite: flare reply\nlang: en",
            "Glad the herbs were a hit. Sorry about the wait at the till, that is not how we want a visit to feel."
        };

        private static readonly string[] Messages =
        {
            "who: Rosa Quinn, 47, bartender, lives in Lower Manhattan\nrole: a close friend\nmood: having a great day\nstyle: dry\nplayer: Noor\n"
            + "when: Friday 16:05\nhistory:\n  Noor: Survived my first week running the shop. My feet are destroyed.\nwrite: flare dm reply\nlang: en",
            "Sore feet mean the shop is busy, so I call that a good week. Proud of you, Noor.",
            "who: Marcus Shah, 40, barista, lives in Lower Manhattan\nrole: a close friend\nmood: fine\nstyle: warm\nplayer: Noor\n"
            + "when: Thursday 17:40\nnews: Marcus rang you and you did not answer\nwrite: text: missed call\nlang: en",
            "Tried to call you, no worries if you are swamped. Ring me back when the shop lets you breathe."
        };

        private const string EnglishExamples = "\n\nThe examples are in English only to show the form: write yours in the language of the lang line.";

        // Made the first time each is asked: a language in TextLanguages.All's order (English for any other code).
        private static readonly string[] Made = new string[TextLanguages.All.Length];

        /// <summary>The kind of example a card's shape asks for (TextIntents.ShapeOf).</summary>
        public static Kind KindOf(string shape)
        {
            switch (shape)
            {
                case "post":
                case "review":
                case "paper":
                    return Kind.Post;
                case "comment":
                    return Kind.Reply;
                default:
                    return Kind.Message;
            }
        }

        /// <summary>A kind's examples, a card and its message in turn. Never written to.</summary>
        public static string[] Examples(Kind kind) => kind == Kind.Post ? Posts : kind == Kind.Reply ? Replies : Messages;

        /// <summary>The example turns sent before an intent's card; null before data v6, whose service keeps the pack's turn alone.</summary>
        public static string[] ExamplesFor(TextIntent intent)
        {
            return intent == null || intent.Data < TextIntents.DataV6 ? null : Examples(KindOf(intent.Shape));
        }

        /// <summary>
        /// Appends the examples as JSON turns, each with a comma after it: a card as the user's, its message as the assistant's;
        /// with <paramref name="parts"/> the message as an output_text part (the Responses API), else as a string.
        /// </summary>
        public static void Turns(string[] examples, StringBuilder t, bool parts = false)
        {
            if (examples == null)
            {
                return;
            }
            for (int i = 0; i + 1 < examples.Length; i += 2)
            {
                t.Append("{\"role\":\"user\",\"content\":");
                TextJson.Quote(examples[i], t);
                t.Append(parts ? "},{\"role\":\"assistant\",\"content\":[{\"type\":\"output_text\",\"text\":" : "},{\"role\":\"assistant\",\"content\":");
                TextJson.Quote(examples[i + 1], t);
                t.Append(parts ? "}]}," : "},");
            }
        }

        /// <summary>The characters of the examples, to size a request's builder.</summary>
        public static int Length(string[] examples)
        {
            int n = 0;
            for (int i = 0; examples != null && i < examples.Length; i++)
            {
                n += examples[i].Length + 48;
            }
            return n;
        }

        /// <summary>The system turn for an intent in a language; before data v6 the pack's own (TextCard.ServiceSystem).</summary>
        public static string For(TextIntent intent, string lang)
        {
            if (intent == null || intent.Data < TextIntents.DataV6)
            {
                return TextCard.ServiceSystem(intent != null ? intent.Data : TextIntents.DataV6, lang);
            }
            int at = Math.Max(0, Array.IndexOf(TextLanguages.All, lang));
            return Made[at] ?? (Made[at] = Of(at > 0 ? lang : TextLanguages.English));
        }

        /// <summary>The whole system turn in a language: the rules, and in another language the sentence that names it.</summary>
        public static string Of(string lang)
        {
            string native = TextCard.ServiceSystem(TextIntents.DataV6, lang).Substring(TextCard.SystemSix.Length);   // empty in English
            return Rules + native + (native.Length > 0 ? EnglishExamples : string.Empty);
        }
    }
}
