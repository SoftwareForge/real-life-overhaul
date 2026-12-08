using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// The city posts only Your own AI words: an accident, the market, a policy, a fire, a visit. The pack has no card for them (the
    /// topic's own <see cref="Talk"/> stays null), so these intents are asked only of the service. Game-free; no digit in a fact.
    /// Cost: a switch and a few strings a post.
    /// </summary>
    public static partial class FlareTextsMap
    {
        /// <summary>The service-only intent of a city post's topic (FlareTalk); null for every topic the pack words or none.</summary>
        public static string ServiceTalk(int topic)
        {
            switch ((FlareTalk)topic)
            {
                case FlareTalk.Accident: return "citizen.post.accident";
                case FlareTalk.Market: return "citizen.post.market";
                case FlareTalk.Policy: return "citizen.post.policy";
                case FlareTalk.Fire: return "citizen.post.fire";
                case FlareTalk.Visit: return "citizen.post.visit";
                default: return null;
            }
        }

        /// <summary>
        /// Adds the facts of a service-only post: the stock that moved and which way, the policy, the business and its kind. The name is
        /// what the director handed in (null, or one with a digit: none to tell, and no fact about it either); the place of an accident or a fire is the card's district.
        /// </summary>
        public static void ServiceFacts(FlarePost p, TextRequest r, string name)
        {
            bool named = !string.IsNullOrWhiteSpace(name) && !TextServiceExtras.HasDigit(name);   // a figure in a name would not reach the card: nor does a fact about it
            switch ((FlareTalk)(p.Arg / 10))
            {
                case FlareTalk.Market:
                    if (named)
                    {
                        r.AddServiceFact("stock in the news: " + name);
                        r.AddServiceFact(p.Arg % 10 == 0 ? "it rose today" : "it fell today");
                    }
                    break;
                case FlareTalk.Policy:
                    if (named)
                    {
                        r.AddServiceFact("the new rule: " + name);
                    }
                    break;
                case FlareTalk.Visit:
                    if (named)
                    {
                        r.AddServiceFact("business: " + name);
                    }
                    string kind = VisitKind(p.Topic);
                    if (kind != null)
                    {
                        r.AddServiceFact("kind of business: " + kind);
                    }
                    break;
            }
        }

        /// <summary>The kind of business a visit's post tags (FlareLiveRules.NicheTag) in words; null for none.</summary>
        public static string VisitKind(string tag)
        {
            switch (tag)
            {
                case "food": return "food and drink";
                case "style": return "fashion";
                case "fitness": return "fitness";
                case "nightlife": return "night life";
                case "tech": return "tech";
                case "shoplocal": return "a local shop";
                default: return null;
            }
        }
    }
}
