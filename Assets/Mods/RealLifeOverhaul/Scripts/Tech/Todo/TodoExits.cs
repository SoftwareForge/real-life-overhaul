namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of a firm on its way out of the player's hands: offers to buy it, a sale agreed and not done, its way to the stock market, and the contract
    /// the player stays on under after a sale. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoExits
    {
        public const string OfferDesk = "tech_exit_offer", RoadDesk = "tech_exit_road";

        internal static void Add(TodoWorld w, TodoPlace p, Cap c, TodoList into)
        {
            FirmExit e = w.Exits?.Exit(p.Place, false);
            if (e == null)
            {
                return;
            }
            if (ExitRules.Check(e, w.Day) == ExitRules.AgreedState.Standing)
            {
                into.Tasks.Add(Sale(w, p, e.Agreed));   // the other offers wait behind it
                w.Take(w.Waits(p.Place, OfferDesk));
            }
            else
            {
                ExitOffer lead = ExitRules.Lead(e);
                for (int i = 0; i < e.Offers.Count; i++)
                {
                    if (w.Day <= e.Offers[i].Lapse)
                    {
                        into.Tasks.Add(Buyer(w, p, e.Offers[i], e.Offers[i] == lead));
                    }
                }
            }
            if (e.Stage == ListStage.Bankers)
            {
                TechTask t = TodoMoney.Row(p, TodoKind.Roadshow, TodoUrgency.Later, "road", -1, "open", TodoRules.ExitPick);
                t.About = TodoLines.Line("about_road", "bank", e.BankName);
                TodoMoney.Desk(w, t, p, RoadDesk);
                into.Tasks.Add(t);
            }
            else if (e.Stage == ListStage.Roadshow && w.Day < e.PriceDay && ExitStockRules.ListBlocked(c) != ExitStockRules.BlockedNone)
            {
                into.Tasks.Add(Blocked(w, p, e, c));
            }
        }

        private static TechTask Sale(TodoWorld w, TodoPlace p, ExitAgreed a)
        {
            TechTask t = TodoMoney.Row(p, TodoKind.SaleNotDone, TodoUrgency.Now, "sale", a.Lapse, "open", TodoRules.ExitPick);
            t.Names.Add(a.Name);
            TodoLines.What(t, "what_sale", "buyer", a.Name);
            t.How = TodoLines.Line("how_sale_out");
            t.Who = TodoLines.Line("who_outside");
            t.About = TodoLines.Line("about_sale", "buyer", a.Name, "amount", w.Format.Money(a.Price));
            t.Leave = TodoLines.Line("leave_sale", "day", TodoLines.Number(a.Lapse));
            if (p.HandRefusal != null && !p.HandRefusal.EndsWith("_inside", System.StringComparison.Ordinal) && !Busy(p))
            {
                t.Who = TodoLines.Line("who_you");
                Waits(w, t, p);
            }
            return t;
        }

        // The game is busy for a moment: nothing the player can clear, and it is tried again by itself.
        private static bool Busy(TodoPlace p) => p.HandRefusal != null && p.HandRefusal.EndsWith("_busy", System.StringComparison.Ordinal);

        // What keeps the firm from changing hands, in the words of the contract's own page.
        private static void Waits(TodoWorld w, TechTask t, TodoPlace p)
        {
            t.How = TodoLines.Line("how_sale_clear");
            t.WhoLines.Add(TodoLines.Line("waits", "why", w.Format.Text(SaleTermRules.WaitKey(p.HandRefusal))));
        }

        private static TechTask Buyer(TodoWorld w, TodoPlace p, ExitOffer o, bool lead)
        {
            TechTask t = TodoMoney.Row(p, TodoKind.OfferToBuy, TodoUrgency.Decide, "buy", o.Lapse, "open", TodoRules.ExitPick, TodoLines.Number(o.Id));
            t.Names.Add(o.Name);
            TodoLines.What(t, o.Hire ? "what_hire" : "what_buy", "buyer", o.Name);
            t.About = TodoLines.Line(o.Hire ? "about_hire" : "about_buy", "buyer", o.Name, "firm", p.Name, "amount", w.Format.Money(o.Price));
            t.Leave = TodoLines.Line("leave_buy", "day", TodoLines.Number(o.Lapse));
            if (lead)
            {
                TodoMoney.Desk(w, t, p, OfferDesk);   // the desk works on this one
            }
            return t;
        }

        // Not settled by the morning the book is priced, the listing is called off.
        private static TechTask Blocked(TodoWorld w, TodoPlace p, FirmExit e, Cap c)
        {
            bool taken = ExitStockRules.ListBlocked(c) == ExitStockRules.BlockedTaken;
            TechTask t = TodoMoney.Row(p, TodoKind.ListingBlocked, TodoUrgency.Now, "listing", e.PriceDay - 1, taken ? "repay" : "open");
            t.How = TodoLines.Line(taken ? "how_listing_taken" : "how_listing_board");
            t.About = taken ? TodoLines.Line("about_listing_taken", "amount", w.Format.Money(c.Acc.Taken)) : TodoLines.Line("about_listing_board");
            t.Leave = TodoLines.Line("leave_listing", "day", TodoLines.Number(e.PriceDay));
            return t;
        }

        // ---------------------------------------------------------------- the player stays on as the boss

        internal static void Contract(TodoWorld w, TodoPlace p, TermDeal d, TodoList into)
        {
            if (d.Open)
            {
                long takings = ExitRules.ListMonth(FirmsRules.Arr(w.Firms, p.Place), p.File.Revenue30);
                if (d.Strikes == 0 || takings * 1000 >= d.Mrr0 * SaleTermCatalogue.KeepMille)
                {
                    return;
                }
                int last = System.Math.Max(w.Day, d.Review - 1);
                TechTask t = TodoMoney.Row(p, TodoKind.Strike, TodoUrgency.Now, "strike", last, "open", TodoRules.ExitPick);   // the contract is written there
                t.About = TodoLines.Line("about_strike", "buyer", d.Buyer, "takings", w.Format.Money(takings), "least", w.Format.Money(d.Mrr0 * SaleTermCatalogue.KeepMille / 1000), "day",
                    TodoLines.Number(last));
                t.Leave = TodoLines.Line("leave_strike", "buyer", d.Buyer);
                into.Tasks.Add(t);
                return;
            }
            if (!d.Handed && p.HandRefusal != null && !Busy(p))
            {
                TechTask t = TodoMoney.Row(p, TodoKind.HandOverStuck, TodoUrgency.Now, "handover", -1, "open", TodoRules.ExitPick);
                t.Ongoing = true;
                t.About = TodoLines.Line("about_handover", "buyer", d.Buyer);
                Waits(w, t, p);
                into.Tasks.Add(t);
            }
        }
    }
}
