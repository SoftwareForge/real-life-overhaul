namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of the city's startups: what founders ask of the player, and the follow-on that keeps the player's share. Both are paid out of the player's
    /// own money or their fund, a choice, so the button opens the page. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoStartups
    {
        internal static void Add(TodoWorld w, TodoList into)
        {
            for (int i = 0; w.Venture != null && i < w.Venture.Startups.Count; i++)
            {
                Startup s = w.Venture.Startups[i];
                if (s.Alive && s.Ask != null && w.Day <= s.Ask.Lapse)
                {
                    TechTask t = Row(s, TodoKind.FoundersAsk, "ask", s.Ask.Lapse);
                    t.About = TodoLines.Line("about_ask", "founder", s.Founder, "amount", w.Format.Money(s.Ask.Amount));
                    into.Tasks.Add(t);
                }
                if (VentureRules.FollowOnOpen(s, w.Day))
                {
                    TechTask t = Row(s, TodoKind.FollowOn, "follow", s.RoundDay + VentureCatalogue.ProRataDays);
                    t.About = TodoLines.Line("about_follow", "amount", w.Format.Money(VentureRules.FollowOnAmount(s)));
                    into.Tasks.Add(t);
                }
            }
        }

        // A startup stands where a firm does: its place is the pick of its page.
        private static TechTask Row(Startup s, TodoKind kind, string word, int day)
        {
            string pick = TodoRules.StartupPick + TodoLines.Number(s.Id);
            TodoPlace p = TodoLines.Stand(pick, s.Name);
            TechTask t = TodoLines.Row(kind, TodoUrgency.Decide, p, null, TodoRules.TabStartups, pick);
            t.Day = day;
            t.Names.Add(s.Name);
            TodoLines.What(t, "what_" + word);
            t.How = TodoLines.Line("how_" + word);
            t.Leave = TodoLines.Line("leave_" + word, "day", TodoLines.Number(day));
            t.Main = TodoLines.Open(t, p);
            return t;
        }
    }
}
