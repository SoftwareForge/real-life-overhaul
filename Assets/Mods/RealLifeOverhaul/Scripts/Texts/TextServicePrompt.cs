using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The system turn Your own AI is sent with a card of data v6: what each line of the card means, to answer the history's
    /// last line, the freedom and the limits, and two short examples of the kind of message asked. Only the service reads it:
    /// the pack keeps the turn it was trained on (TextCard.SystemSix). Free of "!" and dashes, as the replies must be.
    /// Game-free. COST: a string made once for each kind and language.
    /// </summary>
    public static class TextServicePrompt
    {
        public enum Kind
        {
            Post,      // a post, a review, the paper
            Reply,     // a comment or a reply under a post
            Message    // a text, a direct message, a spoken line
        }

        /// <summary>The card's lines explained and the rules; the examples and the language follow.</summary>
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
            + "Stay in character and never say you are an AI.";

        public const string PostExamples =
            "Examples:\n"
            + "Card:\nwho: Nora (@nora_eats), 31, lives in Midtown\nrole: a city resident on Flare\nstyle: dry\nwhen: Saturday 19:10\n"
            + "news: people in Midtown are talking about food\nfacts: topic: food; district: Midtown\nwrite: flare post\nlang: en\n"
            + "Message: The new noodle place by my office is worth the queue, which I never say about anything.\n"
            + "Card:\nwho: Sam (@sam_city), 44, lives in Hell's Kitchen\nrole: a city resident on Flare\nstyle: grumpy, lowercase\nwhen: Monday 08:20\n"
            + "news: people in Hell's Kitchen are talking about the weather\nfacts: topic: weather; district: Hell's Kitchen\nwrite: flare post\nlang: en\n"
            + "Message: rain again and my umbrella gave up halfway down the block. very on brand for this street.";

        public const string ReplyExamples =
            "Examples:\n"
            + "Card:\nwho: Kofi (@kofi), 20, lives in Midtown\nrole: a city resident on Flare\nstyle: cheerful\nwhen: Thursday 13:30\n"
            + "news: Kofi replies to a post by Imani about weather\nfacts: topic: weather\nhistory:\n  @imani_city: Sunny all morning and I left my sunglasses at home. Classic.\n"
            + "write: flare reply\nlang: en\n"
            + "Message: Squinting in solidarity, the glare off the shop windows on my street is brutal today.\n"
            + "Card:\nwho: Green Leaf Grocers (@greenleaf), a shop in Murray Hill\nrole: a business on Flare\nstyle: warm\n"
            + "news: Green Leaf Grocers answers a review\nhistory:\n  @tasha: Lovely fresh herbs but the queue at the till took ages.\nwrite: flare reply\nlang: en\n"
            + "Message: Thank you, so glad the herbs were a hit. Sorry about the wait at the till, that is not how we want a visit to feel.";

        public const string MessageExamples =
            "Examples:\n"
            + "Card:\nwho: Rosa Quinn, 47, bartender, lives in Lower Manhattan\nrole: a close friend\nmood: having a great day\nstyle: dry\nplayer: Noor\n"
            + "when: Friday 16:05\nhistory:\n  Noor: Survived my first week running the shop. My feet are destroyed.\nwrite: flare dm reply\nlang: en\n"
            + "Message: Destroyed feet mean the shop is busy, so I call that a good week. Proud of you, Noor.\n"
            + "Card:\nwho: Marcus Shah, 40, barista, lives in Lower Manhattan\nrole: a close friend\nmood: fine\nstyle: warm\nplayer: Noor\n"
            + "when: Thursday 17:40\nnews: Marcus rang you and you did not answer\nwrite: text: missed call\nlang: en\n"
            + "Message: Tried to call you, no worries if you are swamped. Ring me back when the shop lets you breathe.";

        // Made the first time each is asked: a kind's row, a language in TextLanguages.All's order (English for any other code).
        private static readonly string[][] Made = { new string[TextLanguages.All.Length], new string[TextLanguages.All.Length], new string[TextLanguages.All.Length] };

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

        /// <summary>The system turn for an intent in a language; before data v6 the pack's own (TextCard.ServiceSystem).</summary>
        public static string For(TextIntent intent, string lang)
        {
            if (intent == null || intent.Data < TextIntents.DataV6)
            {
                return TextCard.ServiceSystem(intent != null ? intent.Data : TextIntents.DataV6, lang);
            }
            int kind = (int)KindOf(intent.Shape);
            int at = Math.Max(0, Array.IndexOf(TextLanguages.All, lang));
            return Made[kind][at] ?? (Made[kind][at] = Of((Kind)kind, at > 0 ? lang : TextLanguages.English));
        }

        /// <summary>The whole turn of a kind in a language: rules, examples, and in another language the sentence that names it.</summary>
        public static string Of(Kind kind, string lang)
        {
            string examples = kind == Kind.Post ? PostExamples : kind == Kind.Reply ? ReplyExamples : MessageExamples;
            string native = TextCard.ServiceSystem(TextIntents.DataV6, lang).Substring(TextCard.SystemSix.Length);   // empty in English
            return Rules + native + "\n\n" + examples + (native.Length > 0 ? "\n\nThe examples are in English only to show the form: write yours in the language of the lang line." : string.Empty);
        }
    }
}
