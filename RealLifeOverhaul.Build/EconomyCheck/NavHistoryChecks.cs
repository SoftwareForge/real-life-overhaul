using RealLifeOverhaul.GameUi.History;

// The full menu's page history (Scripts/Core/GameUi/History): what is recorded, what a Back and a Forward do, what a landing
// elsewhere, a given-up move and an unreachable page do, the most it keeps.
internal static partial class Program
{
    private static NavStep NavS(string app, string address = null, string tab = null, string staff = null, string person = null)
    {
        return new NavStep { App = app, Address = address, Tab = tab, StaffTab = staff, Person = person };
    }

    private static NavHistory NavOf(params NavStep[] steps)
    {
        var h = new NavHistory();
        foreach (NavStep s in steps)
        {
            h.Observe(s);
        }
        return h;
    }

    private static void NavHistoryChecks()
    {
        NavStep a = NavS("A"), b = NavS("B", "biz1", "Staff"), c = NavS("C"), d = NavS("D"), e = NavS("E");

        NavHistory h = NavOf(a, b, c);
        Check(h.Count == 3 && h.Cursor == 2 && !h.Pending, "nav history: three pages seen are three steps, the cursor on the last");
        Check(a.SameKeys(NavS("A", person: "x")) && !b.SameKeys(NavS("B", "biz1", "Other")) && !a.SameKeys(NavS("a")),
            "nav history: the keys are compared ordinally and the payload is not a key");
        Check(NavS(null).SameKeys(NavS(null)) && !NavS("A").SameKeys(NavS("A", "x")), "nav history: no address equals no address, and an address is a difference");
        NavStep c2 = c;
        c2.Person = "p2";
        h.Observe(c2);
        Check(h.Count == 3 && h.Current.Person == "p2", "nav history: the same page with another person is the same step, its payload updated");

        Check(h.BeginBack(out NavStep t) && t.SameKeys(b) && h.Pending && h.Target.SameKeys(b), "nav history: Back heads for the step before, and waits");
        h.Observe(d);
        Check(h.Count == 3 && h.Cursor == 2, "nav history: nothing is recorded while a move is under way");
        h.Landed(b);
        Check(h.Cursor == 1 && !h.Pending && h.Count == 3, "nav history: the cursor moves when the page has landed");

        h.Observe(e);
        Check(h.Count == 3 && h.Cursor == 2 && h.At(2).SameKeys(e) && h.At(1).SameKeys(b), "nav history: a new page after going back cuts off what lay ahead");
        Check(!h.At(5).SameKeys(a) && h.At(-1).App == null, "nav history: a step out of range is empty");

        NavHistory z = NavOf(a, b);
        bool backed = z.BeginBack(out _);
        z.Landed(a);
        Check(backed && z.Cursor == 0 && !z.BeginBack(out NavStep none) && !z.Pending && none.App == null,
            "nav history: Back with nothing behind is refused and starts nothing");
        Check(h.BeginForward(out _) == false && !h.Pending, "nav history: Forward at the end is refused and starts nothing");
        Check(NavOf(a, b).Cursor == 1 && new NavHistory().BeginBack(out _) == false && new NavHistory().BeginForward(out _) == false,
            "nav history: an empty history has no Back and no Forward");

        NavHistory f = NavOf(a, b, c);
        f.BeginBack(out _);
        f.Landed(b);
        Check(f.BeginForward(out NavStep fw) && fw.SameKeys(c) && f.Pending, "nav history: Forward heads for the step after");
        f.Landed(c);
        Check(f.Cursor == 2 && !f.Pending, "nav history: Forward lands on the later step");

        NavHistory g = NavOf(a, b, c);
        g.BeginBack(out _);
        NavStep other = NavS("B", null, "List");
        g.Landed(other);
        Check(g.At(1).SameKeys(other) && !g.At(1).SameKeys(b) && g.Count == 3 && g.Cursor == 1, "nav history: a page that landed elsewhere takes the target's place");

        NavHistory k = NavOf(a, b, c);
        k.BeginBack(out _);
        k.Cancel();
        Check(k.Cursor == 2 && k.Count == 3 && !k.Pending && k.Current.SameKeys(c), "nav history: a move given up leaves everything where it was");
        k.Landed(a);
        k.Drop();
        Check(k.Cursor == 2 && k.Count == 3, "nav history: landing or dropping with no move under way does nothing");

        NavHistory p = NavOf(a, b, c);
        p.BeginBack(out _);
        p.Drop();
        Check(p.Count == 2 && p.Cursor == 1 && p.Current.SameKeys(c) && !p.Pending, "nav history: an unreachable step goes, the cursor stays on the page showing");
        Check(p.BeginBack(out NavStep next) && next.SameKeys(a), "nav history: the next Back after a drop heads for the step before the dropped one");

        NavHistory q = NavOf(a, b, c);
        q.BeginBack(out _);
        q.Landed(b);
        q.BeginForward(out _);
        q.Drop();
        Check(q.Count == 2 && q.Cursor == 1 && q.Current.SameKeys(b), "nav history: an unreachable step ahead goes and the cursor stays");

        NavHistory only = NavOf(a, b);
        only.BeginBack(out _);
        only.Drop();
        Check(only.Count == 1 && only.Cursor == 0 && only.Current.SameKeys(b), "nav history: the last two steps, one dropped, leave the other");

        NavHistory big = new NavHistory();
        for (int i = 1; i <= 60; i++)
        {
            big.Observe(NavS("S" + i));
        }
        Check(big.Count == NavHistory.Max && NavHistory.Max == 50 && big.At(0).App == "S11" && big.At(49).App == "S60" && big.Cursor == 49,
            "nav history: the history keeps 50 steps and the oldest go first");

        big.BeginBack(out _);
        big.Clear();
        Check(big.Count == 0 && big.Cursor == 0 && !big.Pending && big.Current.App == null, "nav history: clearing leaves nothing, and no move under way");
        big.Observe(a);
        Check(big.Count == 1 && big.Cursor == 0, "nav history: a cleared history starts again with the next page");
    }
}
