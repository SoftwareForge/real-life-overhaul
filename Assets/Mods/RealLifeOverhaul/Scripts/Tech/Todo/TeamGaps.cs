using System;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Where a gap stands: enough people, short, or help already on its way.</summary>
    public enum GapState
    {
        Fine,
        Short,
        UnderWay
    }

    /// <summary>One kind of people a firm's work needs: its people against what their work needs, and what the to do list says of it.</summary>
    public sealed class TeamGap
    {
        public ShortRole Role;
        public long Have, Want;
        public int Count;          // people short
        public TechTask Task;      // the list's row for it, or that row made for the firm alone; null where the list has none
        public int Starts;         // the day hires who still have to start come, 0 none
        public GapState State;

        /// <summary>Fine is green, help under way grey, a row that costs now red; the rest, and a gap the list has no row for, orange.</summary>
        public CellTone Tone => State == GapState.Fine ? CellTone.Green : State == GapState.UnderWay ? CellTone.Grey
            : Task != null && Task.Urgency == TodoUrgency.Now ? CellTone.Red : CellTone.Orange;
    }

    /// <summary>
    /// Support and testers as the product page, the firm page and both tables read them: the firm's people against their need, with the list's row and count where it
    /// has one, else short by the numbers (the list asks for testers only at none). Game-free.
    /// </summary>
    public static class TeamGaps
    {
        private const string Mod = "reallife", P = Mod + "_tech_prod_";   // the keys' start, so the source holds no key prefix as a literal

        /// <summary>The firm's support, on every live product; null where it needs none.</summary>
        public static TeamGap Support(TodoWorld w, TodoList list, TodoPlace p) => p.Firm.SupportNeeded <= 0 ? null
            : Resolve(w, list, p, new TeamGap { Role = ShortRole.Support, Have = p.Firm.Team.Support, Want = p.Firm.SupportNeeded });

        /// <summary>The testers its builders' bugs need, with the sector on; null where nobody builds and the list has no row for them.</summary>
        public static TeamGap Testers(TodoWorld w, TodoList list, TodoPlace p)
        {
            if (w.Sector == null)
            {
                return null;
            }
            Crew crew = p.Ask != null ? p.Ask.Crew : p.Crew;   // a whole working day each, not yesterday's hours
            RoleShort none = TodoLines.ShortOf(p, ShortRole.Testers);   // the list's row: no tester at all
            if (crew.Engineering <= 0 && none == null)
            {
                return null;
            }
            TesterNeed n = TeamNeedRules.Testers(crew, p.Firm.Team, p.Firm.Focus);
            return n.Points > 0 || none != null
                ? Resolve(w, list, p, new TeamGap { Role = ShortRole.Testers, Have = n.Have, Want = none != null ? Math.Max(n.People, n.Have + 1) : n.People }) : null;
        }

        /// <summary>The list's row for a missing role, or the same row made for this firm alone where the list has it in a group.</summary>
        public static TechTask TaskOf(TodoWorld w, TodoList list, TodoPlace p, RoleShort r)
        {
            TechTask own = TodoMeetings.Role(w, p, r);
            return own != null ? list.Find(own.Id) ?? own : null;
        }

        /// <summary>Support or testers as a bar of have and need.</summary>
        public static void Bar(OverCard card, TeamGap g) => card.Bar(P + (g.Role == ShortRole.Support ? "support" : "testers"), g.Have, g.Want,
            new ViewLine { Key = P + "people_of", Pairs = new[] { "have", TodoLines.Number(g.Have), "need", TodoLines.Number(g.Want) } }, g.Tone);

        /// <summary>What a gap that is not fine says: the help under way, or who is short and when hires still to start come.</summary>
        public static void Lines(OverCard card, TodoWorld w, TeamGap g)
        {
            if (g.State == GapState.Fine)
            {
                return;
            }
            if (g.State == GapState.UnderWay)
            {
                card.Line(g.Task != null && g.Task.Urgency == TodoUrgency.UnderWay ? g.Task.How : Starts(g), CellTone.Grey);
                return;
            }
            string who = TodoLines.People(w.Format, g.Role, g.Count);
            card.Line(g.Role == ShortRole.Builders ? new ViewLine { Key = P + "nobody" }
                : new ViewLine { Key = P + (g.Role == ShortRole.Support ? "support_why" : "testers_why"), Pairs = new[] { "who", who } }, g.Tone);
            if (g.Starts > 0)
            {
                card.Line(Starts(g));
            }
        }

        // Fine at what is needed; else the list's row with its count, or the hires still to start, or short by the numbers alone.
        private static TeamGap Resolve(TodoWorld w, TodoList list, TodoPlace p, TeamGap g)
        {
            if (g.Have >= g.Want)
            {
                return g;
            }
            RoleShort r = TodoLines.ShortOf(p, g.Role);
            int starting = TechShort.Starters(w.Hiring, p.Place, g.Role, w.Day, out int day);
            g.Starts = starting > 0 ? day : 0;
            g.Task = r != null ? TaskOf(w, list, p, r) : null;
            g.Count = r != null ? r.Count : (int)Math.Max(0L, g.Want - g.Have - starting);
            g.State = g.Task != null ? (g.Task.Urgency == TodoUrgency.UnderWay ? GapState.UnderWay : GapState.Short) : g.Count > 0 ? GapState.Short : GapState.UnderWay;
            return g;
        }

        private static ViewLine Starts(TeamGap g) => TodoLines.Line("under_starts", "day", TodoLines.Number(g.Starts));
    }
}
