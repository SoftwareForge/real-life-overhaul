using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// The facts only Your own AI's card carries about a city post and a reply: the weather as it is, the event and its day, the
    /// candidate, the reaction the game chose. Game-free; no digit (the extras guard drops one anyway). Cost: a switch and one string.
    /// </summary>
    public static partial class FlareTextsMap
    {
        /// <summary>True for the two topics whose fact names the street event (the director then hands in its name).</summary>
        public static bool NamesEvent(FlarePost p)
        {
            int topic = p.Arg / 10;
            return topic == (int)FlareTalk.Event || topic == (int)FlareTalk.EventTomorrow;
        }

        /// <summary>Adds the service-only facts of a city post: weather from the post's own topic (not its written variant), the event with today or tomorrow, the candidate.</summary>
        public static void PostFacts(FlarePost p, TextRequest r, string eventName)
        {
            switch ((FlareTalk)(p.Arg / 10))
            {
                case FlareTalk.Weather:
                    if (p.Topic == "rain" || p.Topic == "sunshine")
                    {
                        r.AddServiceFact("weather: " + p.Topic + " today");
                    }
                    break;
                case FlareTalk.Event:
                case FlareTalk.EventTomorrow:
                    if (!string.IsNullOrWhiteSpace(eventName))
                    {
                        r.AddServiceFact("event: " + eventName + (p.Arg / 10 == (int)FlareTalk.Event ? ", today" : ", tomorrow"));
                    }
                    break;
                case FlareTalk.Election:
                    if (!string.IsNullOrWhiteSpace(p.Name))
                    {
                        r.AddServiceFact("candidate: " + p.Name);
                    }
                    break;
            }
        }

        /// <summary>The fact for the reaction the game chose for a reply's words; null for a kind that never gets there.</summary>
        public static string ReactionFact(FlareReplyKind kind)
        {
            switch (kind)
            {
                case FlareReplyKind.Agree: return "reaction: agrees";
                case FlareReplyKind.Kind: return "reaction: is kind";
                case FlareReplyKind.Funny: return "reaction: finds it funny";
                case FlareReplyKind.Doubt: return "reaction: doubts it";
                case FlareReplyKind.Love: return "reaction: loves it";
                case FlareReplyKind.Question: return "reaction: asks a question";
                default: return null;
            }
        }
    }
}
