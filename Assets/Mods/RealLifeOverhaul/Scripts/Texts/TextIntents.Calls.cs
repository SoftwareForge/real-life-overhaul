using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The cards of a phone call, which only Your own AI is asked (see TextIntents.Service.cs): a friend, the partner or Mom answers what
    /// the player said on the phone. The pack keeps its Flare message cards for a friend and the partner, and has none for Mom. Game-free.
    /// </summary>
    public static partial class TextIntents
    {
        private const string CallNews = "{player} is on the phone with you; answer what they just said";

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
