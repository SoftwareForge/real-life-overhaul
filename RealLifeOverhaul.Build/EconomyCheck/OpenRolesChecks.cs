using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Open Roles › Team rebuilt (docs/superpowers/plans/2026-12-19-open-roles-team.md): the table kit's filter panel over the model
// (pinned rows follow the filters where the table asks), run game-free on made-up rows.
internal static partial class Program
{
    private static void OpenRoles()
    {
        OpenRolesPanelModel(true);
        OpenRolesPanelModel(false);
        OpenRolesState();
        OpenRolesBulk();
        OpenRolesPromotion();
        OpenRolesWish();
        OpenRolesGoing();
    }

    // The state column: the most urgent first, in the owner's order, with a count of the rest that a cut never drops.
    private static void OpenRolesState()
    {
        Check(TeamStateRules.Underpaid(950, 1000) && !TeamStateRules.Underpaid(951, 1000) && !TeamStateRules.Underpaid(0, 0) && !TeamStateRules.Underpaid(1200, 1000),
            "roles: under the going rate counts from 5% under it");
        TeamFlag three = TeamFlag.Wish | TeamFlag.Asks | TeamFlag.Underpaid;
        Check(TeamStateRules.Top(three) == TeamFlag.Asks && TeamStateRules.Rest(three) == 2, "roles: a request for a rise comes before the wish and the pay, the other two counted");
        Check(TeamStateRules.Top(TeamFlag.Course) == TeamFlag.Course && !TeamStateRules.Attention(TeamFlag.Course) && TeamStateRules.Attention(TeamFlag.Underpaid)
              && TeamStateRules.Top(TeamFlag.None) == TeamFlag.None && TeamStateRules.Top(TeamFlag.CanRise | TeamFlag.OnSite) == TeamFlag.None
              && TeamStateRules.Rest(TeamFlag.CanCourse | TeamFlag.Hybrid) == 0,
            "roles: a course under way is no call for attention, and what may be given or where they work is no state");
        TeamFlag[] order = { TeamFlag.Offer, TeamFlag.Leaving, TeamFlag.Asks, TeamFlag.Promote, TeamFlag.Sick, TeamFlag.NoDesk, TeamFlag.NoShift, TeamFlag.Worn,
            TeamFlag.Wish, TeamFlag.Underpaid, TeamFlag.Course };
        bool ordered = true;
        for (int i = 0; i < order.Length; i++)
        {
            for (int j = i + 1; j < order.Length; j++)
            {
                ordered &= TeamStateRules.Top(order[i] | order[j]) == order[i];
            }
        }
        Check(ordered, "roles: the state's order is the owner's: deadlines, then problems, then the wish, then the pay, a course last");
        Check(TeamStateRules.Text("Wants Hybrid", 2, 40) == "Wants Hybrid +2" && TeamStateRules.Text("Settled", 0, 40) == "Settled", "roles: the state names the most urgent and how many more");
        string cut = TeamStateRules.Text(new string('a', 60), 3, 20);
        Check(cut.Length == 20 && cut.EndsWith(" +3") && cut.Contains("..."), "roles: a long state is cut in its words, never in its count (" + cut + ")");
        string wide = TeamStateRules.Text(new string('\u5DE5', 30), 4, 20);
        Check(wide.EndsWith(" +4") && wide.Contains("...") && wide.Length < 20, "roles: Chinese words count double when the state is cut (" + wide + ")");
    }

    private static void OpenRolesPanelModel(bool follow)
    {
        var panel = new FilterPanelSpec().Group("g", ("a", 1UL), ("b", 2UL));
        panel.Set(0, 0, true);
        TableSpec spec = new TableSpec("Check", follow ? "Pins follow" : "Pins stay").Column("name", 300f, TableSort.Text, flexible: true).Filter("all");
        spec.Panel = panel;
        spec.PinsFollowFilters = follow;
        var rows = new List<TableRow>
        {
            OpenRolesRow("pinned none", 0UL, true),
            OpenRolesRow("pinned a", 1UL, true),
            OpenRolesRow("a", 1UL, false),
            OpenRolesRow("none", 0UL, false),
            OpenRolesRow("b", 2UL, false)
        };
        var model = new TableModel();
        model.Begin(spec, rows);
        model.Apply();
        var shown = new List<string>();
        for (int i = 0; i < model.Count; i++)
        {
            shown.Add(rows[model.RowAt(i)].Id);
        }
        string got = string.Join(", ", shown);
        if (follow)
        {
            Check(got == "pinned a, a" && model.Pinned == 1, "roles: with a panel switch on, a waiting (pinned) row the panel leaves out is not shown, one it lets through comes first (" + got + ")");
        }
        else
        {
            Check(got == "pinned none, pinned a, a" && model.Pinned == 2, "roles: a table that keeps its pinned rows shows them whatever the panel (" + got + ")");
        }
    }

    private static TableRow OpenRolesRow(string id, ulong flags, bool pinned)
    {
        var row = new TableRow().Reset(id);
        row.Text[0] = id;
        row.Flags = flags;
        row.Pinned = pinned;
        row.Kind = 0;
        return row;
    }

    // The bulk actions on the ticked rows: each leaves out whom its one-person action refuses, grouped, and counts the hidden ones.
    private static void OpenRolesBulk()
    {
        int day = 400, year = 365, seed = 7;
        Profile Fresh()
        {
            Profile p = TalentRules.Make(seed, 1, 0, 1, 0);
            p.Id = "pro:1";
            p.RecognisedDay = -1000;
            p.NoticeEnd = 0;
            p.CourseSkill = -1;
            p.Rating = 3;
            return p;
        }
        Profile rested = Fresh();
        rested.RecognisedDay = day;
        Profile learning = Fresh();
        learning.CourseSkill = 0;
        learning.CourseEnd = day + 5;
        Profile leaving = Fresh();
        leaving.NoticeEnd = day + 10;
        Profile clause = Fresh();
        clause.NonCompete = true;
        Profile content = Fresh();
        content.Work = TeamBulkRules.Target(content, seed);
        Check(TeamBulkRules.Why(TeamBulk.Rise, rested, day, year, 50, -1, seed) == TeamBulkWhy.Rested
              && TeamBulkRules.Why(TeamBulk.CourseA, learning, day, year, 50, -1, seed) == TeamBulkWhy.OnCourse
              && TeamBulkRules.Why(TeamBulk.Promote, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.NoPromotion
              && TeamBulkRules.Why(TeamBulk.Wish, content, day, year, 50, -1, seed) == TeamBulkWhy.AlreadyWished
              && TeamBulkRules.Why(TeamBulk.Clause, clause, day, year, 50, -1, seed) == TeamBulkWhy.HasClause
              && TeamBulkRules.Why(TeamBulk.LayOff, leaving, day, year, 50, -1, seed) == TeamBulkWhy.Leaving
              && TeamBulkRules.Why(TeamBulk.Exam, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.NoExam
              && TeamBulkRules.Why(TeamBulk.LayOff, null, day, year, 50, -1, seed) == TeamBulkWhy.Gone
              && TeamBulkRules.Why(TeamBulk.CourseB, Fresh(), day, year, 50, -1, seed) == TeamBulkWhy.None,
            "roles bulk: each action leaves out whom its one-person action refuses, and says why");
        Profile wantsHome = Fresh();
        bool hybrid = true;
        for (int i = 0; i < 400; i++)
        {
            wantsHome.Id = "g" + i;   // one of the game's (not the mod's payroll)
            hybrid &= TeamBulkRules.Target(wantsHome, seed) != (int)Arrangement.Remote;
        }
        Check(hybrid, "roles bulk: one the game employs is never set to work from home; their wish comes to hybrid");
        // the run itself: a payment refused (no money left) ends the asking for the rest, a rule's refusal does not
        var asked = new List<string>();
        var money = new TeamBulkPlan();
        TeamBulkRules.Run(new[] { "a", "b", "c", "d", "e", "f" }, true, id => { asked.Add(id); return asked.Count < 3; }, money);
        int moneyAsked = asked.Count;
        asked.Clear();
        var rule = new TeamBulkPlan();
        TeamBulkRules.Run(new[] { "a", "b", "c", "d", "e", "f" }, false, id => { asked.Add(id); return id != "c"; }, rule);
        Check(money.Reached == 2 && money.Reason(TeamBulkWhy.Refused) == 4 && moneyAsked == 3 && rule.Reached == 5 && rule.Reason(TeamBulkWhy.Refused) == 1 && asked.Count == 6
              && TeamBulkRules.Money(TeamBulk.CourseA) && TeamBulkRules.Money(TeamBulk.Exam) && !TeamBulkRules.Money(TeamBulk.Promote) && !TeamBulkRules.Money(TeamBulk.LayOff),
            "roles bulk: once a course or an exam is refused for money the rest are counted refused without asking; a rule's refusal leaves the rest asked");
        Check(TeamBulkRules.Names(new[] { "A", "B", "C" }, 2, "and", "more") == "A, B and 1 more" && TeamBulkRules.Names(new[] { "A", "B" }, 10, "and", "more") == "A and B"
              && TeamBulkRules.Names(new[] { "A" }, 10, "and", "more") == "A" && TeamBulkRules.Names(null, 10, "and", "more") == string.Empty,
            "roles bulk: a confirm names the people, the first ten and how many more");
    }

    // The Career page's promotion lines: each need with its figures, all met exactly when the rule opens a promotion.
    private static void OpenRolesPromotion()
    {
        var rnd = new System.Random(11);
        bool same = true;
        int open = 0;
        for (int i = 0; i < 200; i++)
        {
            int role = rnd.Next(TalentCatalogue.Roles.Length), year = rnd.Next(2) == 0 ? 365 : 120, day = 400 + rnd.Next(800);
            Profile p = TalentRules.Make(7, i, TalentCatalogue.Roles[role].Id, rnd.Next(TalentCatalogue.Levels), 0);
            p.Rating = 3 + rnd.Next(3);   // round each need's edge, so both answers come often
            p.LevelDay = day - TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, year) + rnd.Next(-3, 4);
            p.NoticeEnd = rnd.Next(8) == 0 ? day + 10 : 0;
            p.PromoteEnd = rnd.Next(8) == 0 ? -1 : rnd.Next(3) == 0 ? day + 5 : 0;
            int main = TalentCatalogue.LevelSkillLeast[System.Math.Min(p.Level + 1, TalentCatalogue.Levels - 1)] - 5 + rnd.Next(-2, 3);
            bool can = TalentRules.CanPromote(p, day, year, main);
            open += can ? 1 : 0;
            same &= PromotionSteps.Of(p, day, year, main).All == can;
        }
        Check(same && open >= 20 && open <= 180, "roles promotion: the career page's needs are all met exactly when a promotion opens (200 made-up people at each need's edge, " + open + " open)");
        Profile mid = null;
        for (int r = 0; mid == null && r < TalentCatalogue.Roles.Length; r++)
        {
            mid = TalentCatalogue.Roles[r].MostLevel >= TalentCatalogue.Senior && TalentCatalogue.Roles[r].LeastLevel <= TalentCatalogue.Mid
                ? TalentRules.Make(7, 1, TalentCatalogue.Roles[r].Id, TalentCatalogue.Mid, 0) : null;
        }
        mid.Rating = 3;
        mid.LevelDay = 280;
        mid.NoticeEnd = 0;
        mid.PromoteEnd = 0;
        mid.ReviewDay = 450;
        PromotionSteps s = PromotionSteps.Of(mid, 400, 365, 48);
        Check(!s.RatingMet && s.Rating == 3 && s.RatingNeeds == 4 && s.NextReview == 450 && s.Days == 120 && s.DaysNeed == 180 && !s.DaysMet && s.Skill == 48 && s.SkillNeeds == 50
              && !s.SkillMet && s.LevelLeft && s.NotLeaving && s.WindowOpen && !s.All,
            "roles promotion: a mid-level person with rating 3, 120 of 180 days and main skill 48 of 50 sees each figure");
    }

    // The arrangement a hire named in the interview is kept on their file, through a save and an older save without it.
    private static void OpenRolesWish()
    {
        bool kept = true, rolled = true;
        for (int seed = 0; seed < 60; seed++)
        {
            Profile p = TalentRules.Make(seed, 1, 0, 1, 0);
            p.Id = "pro:" + seed;
            int roll = TechRandom.Mille(seed, TechRandom.Of(p.Id), 71);
            Arrangement today = roll < 200 ? Arrangement.OnSite : roll < 750 || !p.Def.Remote ? Arrangement.Hybrid : Arrangement.Remote;
            rolled &= TalentRules.Wants(p, seed) == today;
            p.Wish = (int)Arrangement.Remote;
            kept &= TalentRules.Wants(p, seed) == Arrangement.Remote;
        }
        Check(kept && rolled, "roles wish: a named wish is what they want whatever the seed; without one the old roll stands");
        Profile moved = null;
        for (int r = 0; moved == null && r < TalentCatalogue.Roles.Length; r++)
        {
            moved = !TalentCatalogue.Roles[r].Remote ? TalentRules.Make(7, 1, TalentCatalogue.Roles[r].Id, 1, 0) : null;
        }
        moved.Wish = (int)Arrangement.Remote;
        Check(TalentRules.Wants(moved, 7) == Arrangement.Hybrid, "roles wish: one who named From home and now holds a role that cannot be done from home wants hybrid");
        var f = new TalentFile();
        f.People.Add(new Profile { Id = "pro:5", Role = TalentCatalogue.ItSupport, PromoteEnd = 431, Wish = (int)Arrangement.Hybrid });
        string text = TalentStore.Write(f);
        TalentFile back = TalentStore.Read(text, out _);
        int part = text.IndexOf("~p:", System.StringComparison.Ordinal), end = text.IndexOf('~', part + 1);
        string record = text.Substring(part, (end < 0 ? text.Length : end) - part);
        string old = text.Substring(0, part) + record.Substring(0, record.LastIndexOf('|')) + (end < 0 ? string.Empty : text.Substring(end));
        TalentFile before = TalentStore.Read(old, out _);
        Check(back.People.Count == 1 && back.People[0].Wish == (int)Arrangement.Hybrid && before.People.Count == 1 && before.People[0].Wish == -1 && before.People[0].PromoteEnd == 431,
            "roles wish: the wish survives a save, and a save from before it reads as no wish with the rest unchanged");
        var h = new HiringFile();
        var c = new CandidateFile { Id = "e1", Day = 3 };
        c.P.Role = TalentCatalogue.ItSupport;
        c.P.Wish = (int)Arrangement.OnSite;
        h.Candidates.Add(c);
        HiringFile hb = HiringStore.Read(HiringStore.Write(h), out _);
        Check(hb.Candidates.Count == 1 && hb.Candidates[0].P.Wish == (int)Arrangement.OnSite, "roles wish: the file made ahead for one the game hires keeps the wish through a save");
        string hiring = ModSource(@"Tech\TechDirector.Hiring.cs"), kit = ModSource(@"Ui\Work\RolesLive.People.cs");
        Check(WishKept(hiring, kit), "roles wish: both hires copy the wish they named, and the kit names the last review without the next one's day and the going pay at the city's prices");
        Check(!WishKept(hiring.Replace("p.Wish = s.Want;", string.Empty), kit), "roles wish: the rule rejects a payroll hire that forgets the wish");
        Check(!WishKept(hiring.Replace("ad.Work, true, s.Want)", "ad.Work, true)"), kit), "roles wish: the rule rejects a game hire that forgets the wish");
        Check(!WishKept(hiring, kit + "\" / 5, \" + TechText.Day(p.ReviewDay)"), "roles wish: the rule rejects the next review's day shown as the last one's");
    }

    // Up to the going rate: the least raise that reaches it, none for one already there.
    private static void OpenRolesGoing()
    {
        var rnd = new System.Random(5);
        bool least = true;
        for (int i = 0; i < 500; i++)
        {
            int paid = 500 + rnd.Next(9000), going = 500 + rnd.Next(9000);
            int bp = BulkRaiseRules.ToGoingBp(paid, going);
            least &= going <= paid ? bp == 0 : (long)paid * (10000 + bp) / 10000 >= going && (long)paid * (10000 + bp - 1) / 10000 < going;
        }
        Check(least && BulkRaiseRules.ToGoingBp(1000, 1100) == 1000 && BulkRaiseRules.ToGoingBp(1000, 1000) == 0 && BulkRaiseRules.ToGoingBp(0, 1000) == 0,
            "roles going: the raise to the going rate is the least that reaches it, and none for one paid it or more");
    }

    private static bool WishKept(string hiring, string kit)
    {
        return MethodText(hiring, "private bool StartPayroll(").Contains("p.Wish = s.Want;") && hiring.Contains("File(HiringGame.Id(candidate), s.P, day, ad.Work, true, s.Want);")
               && MethodText(hiring, "private void File(").Contains("p.Wish = wish;") && !kit.Contains("TechText.Day(p.ReviewDay)") && !kit.Contains("TechText.Day(f.ReviewDay)")
               && !kit.Contains("Value = TechText.Rate(p.Going)") && Occurrences(kit, "PaidWage.Cents(") >= 2;
    }
}
