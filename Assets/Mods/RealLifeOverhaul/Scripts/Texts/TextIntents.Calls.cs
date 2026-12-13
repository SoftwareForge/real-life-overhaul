using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The cards of a phone call, which only Your own AI is asked (see TextIntents.Service.cs): a friend, the partner or Mom answers what
    /// the player said on the phone. The pack keeps its Flare message cards for a friend and the partner, and has none for Mom. Game-free.
    /// </summary>
    public static partial class TextIntents
    {
        /// <summary>The slot of what was just said, which a call's news quotes: filled with <see cref="SaidOnCall"/>. No card of the pack's has it.</summary>
        public const string CallSaid = "said";

        // The last line said again in the news: on a long history a small model answered older lines otherwise (measured on llama-3.1-8b).
        private const string CallNews = "{player} is on the phone with you; {" + CallSaid + "}; answer that";

        /// <summary>
        /// What was just said as the news tells it: the line of theirs the player answered, when there is one, and the player's words. Without the line a
        /// short answer ("Kind of") was taken as one to an older question. Null when the player said nothing, and then there is no card.
        /// </summary>
        public static string SaidOnCall(string words, string asked = null)
        {
            string said = Quoted(words), before = Quoted(asked);
            return said == null ? null : before == null ? "they just said \"" + said + "\"" : "you said \"" + before + "\" and they answered \"" + said + "\"";
        }

        // Words as the news quotes them: one line, double quotes single so the news' own close it; null for none.
        private static string Quoted(string words)
        {
            if (string.IsNullOrWhiteSpace(words))
            {
                return null;
            }
            string said = Plain(words).Trim();
            for (int i = 0; i < DoubleQuotes.Length; i++)
            {
                said = said.Replace(DoubleQuotes[i], '\'');
            }
            return said;
        }

        private const string DoubleQuotes = "\"\u201C\u201D\u201E\u201F\uFF02";   // straight, the curly ones, the low one and the full-width one

        private static void ServiceCallCards()
        {
            CallCard("friend.call.answer", "friend", TextFace.Friend, CallNews);
            CallCard("partner.call.answer", "partner", TextFace.Friend, CallNews);
            CallCard("mom.call.answer", "mom", TextFace.Mom, "your child " + CallNews);
        }

        private static void CallCard(string key, string voice, TextFace face, string news)
        {
            var t = new TextIntent(key, null, voice, "phone", 200, face, TextUse.People, news, null, "phone call reply", null, DataV6);
            t.Shape = ShapeOf(t);
            t.MemoryKinds = MemoryOf(t);
            t.MemoryMost = TextMemoryRules.CardMost;
            ServiceCards.Add(t);
        }

        /// <summary>A style line for spoken words: how somebody is (dry, brief), without how they write (TextWords: lowercase, emoji, a sign-off).</summary>
        public static string SpokenStyle(string style)
        {
            if (style == null)
            {
                return null;
            }
            int sign = style.IndexOf(", signs off", StringComparison.Ordinal);   // always last, and Mom's has a comma of its own
            string spoken = sign >= 0 ? style.Substring(0, sign) : style;
            return spoken.Replace(", lowercase", string.Empty).Replace(", uses emoji", string.Empty);
        }
    }
}
