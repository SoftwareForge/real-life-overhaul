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
            Message,   // a text, a direct message, a spoken line
            Call       // an answer on the phone
        }

        /// <summary>The card's lines explained and the rules; the language follows.</summary>
        public const string Rules =
            "You write one message for a character in the game Big Ambitions, a life and business game in a big modern city. "
            + "You get a card, one field per line:\n"
            + "who, role, mood, style: the character who writes, and how they sound.\n"
            + "traits: who the character is and what they care about; let one colour the message when it fits; never list them or introduce yourself with them.\n"
            + "player: the player's character.\n"
            + "when: the day and time in the game.\n"
            + "news: what happened, the reason for this message.\n"
            + "facts: what is true here: weather, event, candidate, the reaction the game chose; name it as it is and keep to it.\n"
            + "memory: what the character remembers of the player.\n"
            + "history: the thread or the chat so far, oldest first; its last line is the message you answer.\n"
            + "write: the kind of message. must: words it has to contain. lang: the language to write in.\n"
            + "\n"
            + "When there is a history, reply to its last line and pick up one concrete detail from it. "
            + "Earlier lines are the chat so far; answer only the last one; do not repeat what was said.\n"
            + "You may invent harmless everyday detail that fits the character (a feeling, an opinion, something they noticed). "
            + "Never invent figures, prices, times, dates, appointments, promises, people's names, businesses, places or events that are not on the card, not even written out in words.\n"
            + "Write in the language the lang line names; English in plain British English.\n"
            + "No dashes and no exclamation marks. One short message on one line and nothing else: no quotes around it, no name in front, no notes.\n"
            + CopyRule + "\n"
            + "Stay in character and never say you are an AI.";

        /// <summary>The rule against the examples' wording: a small model copied the opening of one into nearly every reply.</summary>
        public const string CopyRule =
            "The cards and messages before the last card are only examples of the form: never reuse their phrases, and never start with the same word as any of them.";

        /// <summary>
        /// The rule of a phone call's cards, after the rules of every card: who is who on the card's lines, as TextCard writes them (a small
        /// model called the player by its own name), which history lines are an earlier call's (TextCallNotes), and whose life is told of (it took
        /// the player's shop for its own).
        /// </summary>
        public const string CallRule =
            "These cards are phone calls, and you are the character on the who line. "
            + "In role and memory the word you means the player; in news it means your character. "
            + "History lines that start with your first name were said by you, and lines that start with the name on the player line were said by the player. "
            + "Lines under \"" + TextCallNotes.Speaker + ": " + TextCallNotes.EarlierCall + "\" are from before, "
            + "lines under \"" + TextCallNotes.Speaker + ": " + TextCallNotes.ThisCall + "\" are from this call. "
            + "Answer only the last line, as on the phone, and never mention texting or chat. "
            + "Never call the player by your own name: use the name on the player line, or better no name. "
            + "What the player tells about their life, work and shop is theirs, never yours. "
            + "Earlier calls are over: never repeat their lines or take their days for today's. "
            + "End with a statement, not a question.";

        /// <summary>The rule of a citizen's post, after the rules of every card: what its opening line means (TextOpenings), and to stay with the topic.</summary>
        public const string PostRule =
            "These cards are posts on Flare. The topic in facts is what the whole post is about, from the first sentence to the last. "
            + "The opening line says what the first sentence is: follow it in your own words, and never begin with Just. "
            + "Write one or two whole sentences, never a title, and no price, hour or year. Do not tell where you are coming from or got back from.";

        // The examples of each kind, a card and its message in turn: sent as user and assistant turns. Their first words differ
        // from each other and are plain, since a model tends to begin as they do.
        private static readonly string[] Posts =
        {
            "who: Nora (@nora_eats), 31, lives in Midtown\nrole: a city resident on Flare\nstyle: dry\nwhen: Saturday 19:10\n"
            + "news: people in Midtown are talking about food\nfacts: topic: food; district: Midtown\nwrite: flare post\nlang: en",
            "Finally tried the noodle place by my office, and it is worth the queue, which I never say about anything.",
            "who: Sam (@sam_city), 44, lives in Hell's Kitchen\nrole: a city resident on Flare\ntraits: drives a delivery van; likes a quiet corner pub\n"
            + "style: grumpy, lowercase\nwhen: Monday 08:20\n"
            + "news: people in Hell's Kitchen are talking about the weather\n"
            + "facts: topic: weather; district: Hell's Kitchen; weather: rain today\nwrite: flare post\nlang: en",
            "rain again and the wipers on my van are losing the fight. very on brand for this street."
        };

        private static readonly string[] Replies =
        {
            "who: Kofi (@kofi), 20, lives in Midtown\nrole: a city resident on Flare\nstyle: cheerful\nwhen: Thursday 13:30\n"
            + "news: Kofi replies to a post by Imani about weather\nfacts: topic: weather; reaction: finds it funny\nhistory:\n"
            + "  @imani_city: Sunny all morning and I left my sunglasses at home. Classic.\n"
            + "write: flare reply\nlang: en",
            "Ha, same here, my sunglasses are sitting on the kitchen table feeling very smug.",
            "who: Green Leaf Grocers (@greenleaf), a shop in Murray Hill\nrole: a business on Flare\nstyle: warm\n"
            + "news: Green Leaf Grocers answers a review\nhistory:\n  @tasha: Lovely fresh herbs but the queue at the till took ages.\nwrite: flare reply\nlang: en",
            "Glad the herbs were a hit. Sorry about the wait at the till, that is not how we want a visit to feel."
        };

        private static readonly string[] Messages =
        {
            "who: Rosa Quinn, 47, bartender, lives in Lower Manhattan\nrole: a close friend\nmood: having a great day\nstyle: dry\nplayer: Noor\n"
            + "when: Friday 16:05\nhistory:\n  Noor: Signing the lease on the shop today. Wish me luck.\n  Rosa: You will be great, keep me posted.\n"
            + "  Noor: Survived my first week running the shop. My feet are destroyed.\nwrite: flare dm reply\nlang: en",
            "Sore feet mean the shop is busy, so I call that a good week. Proud of you, Noor.",
            "who: Marcus Shah, 40, barista, lives in Lower Manhattan\nrole: a close friend\nmood: fine\nstyle: warm\nplayer: Noor\n"
            + "when: Thursday 17:40\nnews: Marcus rang you and you did not answer\nwrite: text: missed call\nlang: en",
            "Tried to call you, no worries if you are swamped. Ring me back when the shop lets you breathe."
        };

        // Mom's first: a small model takes words from the last one. Her call is about her own street: a cold or a shelf of the player's here was the player's in real ones.
        private static readonly string[] Calls =
        {
            "who: Mom, 63, retired\nrole: your mother\nmood: in a good mood\nstyle: fussy\nplayer: Noor\nwhen: Sunday 11:20\n"
            + "news: your child Noor is on the phone with you; "
            + "you said \"The neighbour's cat sat on my step again.\" and they answered \"Again?\"; answer that\n"
            + "history:\n  Mom: The neighbour's cat sat on my step again.\n"
            + "  Noor: Again?\nwrite: phone call reply\nlang: en",
            "Every morning, and it looks at me as if I were the visitor.",
            "who: Rosa Quinn, 47, bartender, lives in Lower Manhattan\nrole: a close friend\nmood: fine\nstyle: dry\nplayer: Noor\n"
            + "when: Friday 16:05\nnews: Noor is on the phone with you; "
            + "you said \"How are things at Petal Lane?\" and they answered \"Not bad\"; answer that\nfacts: Petal Lane is Noor's own business, Rosa has no part in it\n"
            + "history:\n  " + TextCallNotes.Speaker + ": " + TextCallNotes.Earlier(2) + "\n"
            + "  Noor: The new heater came and nobody knows how to switch it on.\n  Rosa: Try the big button first.\n"
            + "  " + TextCallNotes.Speaker + ": " + TextCallNotes.ThisCall + "\n  Rosa: How are things at Petal Lane?\n"
            + "  Noor: Not bad\nwrite: phone call reply\nlang: en",
            "Not bad is better than most, and your flowers have earned it."
        };

        private const string EnglishExamples = "\n\nThe examples are in English only to show the form: write yours in the language of the lang line.";

        // Made the first time each is asked: a language in TextLanguages.All's order (English for any other code).
        private static readonly string[] Made = new string[TextLanguages.All.Length];
        private static readonly string[] MadeCall = new string[TextLanguages.All.Length];   // ...with the call rule after it
        private static readonly string[] MadePost = new string[TextLanguages.All.Length];   // ...with the post rule after it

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
                case "call":
                    return Kind.Call;
                default:
                    return Kind.Message;
            }
        }

        /// <summary>A kind's examples, a card and its message in turn. Never written to.</summary>
        public static string[] Examples(Kind kind) => kind == Kind.Post ? Posts : kind == Kind.Reply ? Replies : kind == Kind.Call ? Calls : Messages;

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

        /// <summary>The system turn for an intent in a language, a call's and a citizen's post's with their rule at the end; before data v6 the pack's own.</summary>
        public static string For(TextIntent intent, string lang)
        {
            if (intent == null || intent.Data < TextIntents.DataV6)
            {
                return TextCard.ServiceSystem(intent != null ? intent.Data : TextIntents.DataV6, lang);
            }
            int at = Math.Max(0, Array.IndexOf(TextLanguages.All, lang));
            string code = at > 0 ? lang : TextLanguages.English;
            if (KindOf(intent.Shape) == Kind.Call)
            {
                return MadeCall[at] ?? (MadeCall[at] = Of(code) + "\n\n" + CallRule);   // nothing of the request in it: a local server keeps the prefix
            }
            if (TextOpenings.Has(intent))
            {
                return MadePost[at] ?? (MadePost[at] = Of(code) + "\n\n" + PostRule);
            }
            return Made[at] ?? (Made[at] = Of(code));
        }

        /// <summary>The whole system turn in a language: the rules, and in another language the sentence that names it.</summary>
        public static string Of(string lang)
        {
            string native = TextCard.ServiceSystem(TextIntents.DataV6, lang).Substring(TextCard.SystemSix.Length);   // empty in English
            return Rules + native + (native.Length > 0 ? EnglishExamples : string.Empty);
        }
    }
}
