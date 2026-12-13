using System.Collections.Generic;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The intents only Your own AI is asked: the city's posts about an accident, the market, a policy, a fire and a visit, and the
    /// phone calls (TextIntents.Calls.cs). The pack has no card for them, so they are kept apart from <see cref="All"/>: the pack's
    /// Find, the spec writer, the fixtures and the contract never see them. Game-free. COST: a pass over the cards (a few hundred key compares) a request.
    /// </summary>
    public static partial class TextIntents
    {
        private static readonly List<TextIntent> ServiceCards = new List<TextIntent>(8);

        private static void ServiceOnlyCards()
        {
            ServiceCard("accident", "people in {district} are talking about a traffic accident", L("topic: a traffic accident", "district: {district}"));
            ServiceCard("market", "people in {district} are talking about a stock that moved in the market", L("topic: the stock market", "district: {district}"));
            ServiceCard("policy", "people in {district} are talking about a new rule from the city council", L("topic: a new council policy", "district: {district}"));
            ServiceCard("fire", "people in {district} are talking about a fire", L("topic: a fire", "district: {district}"));
            ServiceCard("visit", "{first} is posting about a visit to a business in {district}", L("topic: a visit to a business", "district: {district}"));
            ServiceCallCards();
        }

        private static void ServiceCard(string kind, string news, string[] facts)
        {
            var t = new TextIntent("citizen.post." + kind, null, "citizen", "flare_post", 180, TextFace.Citizen, TextUse.Posts, news, facts, "flare post", null, DataV6);
            t.Shape = ShapeOf(t);
            t.MemoryKinds = MemoryOf(t);
            t.MemoryMost = 0;
            ServiceCards.Add(t);
        }

        /// <summary>True for an intent only Your own AI is asked: it has a service card and the pack has none of its key (a pack card added later takes it over).</summary>
        public static bool IsServiceOnly(string key) => IsServiceOnly(key, ServiceCards, List);

        internal static bool IsServiceOnly(string key, IReadOnlyList<TextIntent> service, IReadOnlyList<TextIntent> pack)
        {
            if (key == null || !Has(service, key))
            {
                return false;
            }
            return !Has(pack, key);
        }

        private static bool Has(IReadOnlyList<TextIntent> cards, string key)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Key == key)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The card Your own AI is given: the pack's newest one not above the data version, else a service-only one; null if none.</summary>
        public static TextIntent FindService(string key, string branch, int data)
        {
            TextIntent t = Find(key, branch, data);
            if (t != null || branch != null)
            {
                return t;
            }
            for (int i = 0; i < ServiceCards.Count; i++)
            {
                if (ServiceCards[i].Key == key && ServiceCards[i].Data <= data)
                {
                    return ServiceCards[i];
                }
            }
            return null;
        }
    }
}
