using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>How soon a task needs the player. The order is the sort order of the list; the chip's colours are the drawing's business.</summary>
    public enum TodoUrgency
    {
        Now = 0,        // late or costing
        Decide = 1,     // runs out on a day
        Later = 2,      // when you can
        UnderWay = 3    // a shortage already acted on: last, not counted
    }

    /// <summary>What a task's button does; the director carries it out. TodoPress says what each reads of the button.</summary>
    public enum TodoAct
    {
        Open, Person, NewAd, Applicants, Take, Decline, Launch, GiveRise, RefuseRise, MatchRival, LetGo, TakeCounter, Desk, HandSession, Register, Internet, Rota, Schedule, BriefCrew,
        Bonus, Licence
    }

    /// <summary>
    /// What a task is: one value for each state of the spec's table, by name. The name is the stable text of an id and of the 'many' text
    /// of a group (TodoRules.ManyKey). A session's kind is the registry's; the values here say how urgent it is.
    /// </summary>
    public enum TodoKind
    {
        // Contracts
        Offer, Tender, NobodyCanWork,
        ContractLate,           // active, past its due day
        ContractFailing,        // will fail if nothing changes
        ContractUnhappy,        // a managed service whose client's satisfaction is low
        ContractSlipping,       // will be late at today's pace

        // Products
        SupportShort,           // customers leave for want of support
        NobodyBuilds,           // a studio's game nobody builds
        TicketsUnanswered,      // a studio's tickets nobody answers
        Milestone, HitBonus, ReadyToLaunch,
        NoProduct,              // a firm that makes products has none
        ConceptWaits, Playtest,
        Register,               // the register entry has ended or ends soon

        // People
        NoSeat,                 // no desk or no shift
        Leaving,                // somebody gives notice
        RivalOffer,             // a rival bids for one of the people
        GameOffer,              // the game's own offer for one of the people
        Raise, GameComplaint, Promotion, Burnout,

        // Hiring
        HireCannotStart, CounterOffer,
        RivalBid,               // a rival bids for an applicant
        Applicants,
        AdEndedEmpty,           // an ad ended and nobody came

        // Roles
        RoleLacking,            // one gap of one role at one firm

        // Meetings
        SessionOutage, SessionIncident, SessionSpike, SessionScope, SessionRevision,
        SessionDue,             // every other session that is due and can be held
        SessionFounding,        // a founding step
        SessionNoDesks,         // a session due that the office lacks desks for

        // Money
        RepayDemand, TargetMissed,
        SaleNotDone,            // an agreed sale not done
        ListingBlocked,         // a stock listing blocked by debt
        Strike, HandOverStuck, TermSheet,
        RoundOpen,              // an investor round still open
        BoardQuestion, DirectorLoan, OfferToBuy, BakeOff, Roadshow,

        // Startups
        FoundersAsk, FollowOn,

        // Infra
        CentreDown,             // no power or no internet
        CostsUnpaid, LicenceEnded, LicenceEnds, TooFewTechnicians,
        ReviewDue,              // the centre was down and the review is due
        GrowthBlocked
    }

    /// <summary>
    /// A button of a task: its text, what it does and where. Place is always the firm, or the data centre. What the acts read besides:
    /// Open: Tab (a Tech tab, never TabRoles) and Pick. Person: Pick, "pro:" and a person's id or "app:id" in Open Roles; null is its Team tab.
    /// NewAd: Arg, the TalentCatalogue role the ad starts with. Applicants: Arg 0 the applicants, 1 the ads (TodoLines.AdsOnly).
    /// With a Pick ("app:id") Applicants is that applicant's page. GiveRise (Arg the basis points), RefuseRise, MatchRival, LetGo: Pick "pro:" and the person's id.
    /// TakeCounter: Pick "app:id". BriefCrew: Place is the data centre. Licence: nothing.
    /// Take, Decline: Pick "work:id". Launch: Pick "prod:id". Bonus: Pick "prod:id", Arg the step of StudioCatalogue.BonusPool, 0 for no bonus.
    /// Desk: Pick, the meeting's id; null only marks the way to the office. HandSession: Pick, the meeting's id, handed to the manager at work there.
    /// Register, Internet, Rota, Schedule: the place alone.
    /// </summary>
    public sealed class TodoPress
    {
        public string Key;
        public string[] Pairs;
        public TodoAct Act;
        public int Tab, Arg;
        public string Place, Pick;
        public RoleShort Short;                 // NewAd: the role short the ad is for (TechDirector.OpenAdFor), null for one of no shortage; help under way: the role it is for
    }

    /// <summary>One row of the to do list. The collectors fill it; TodoRules.Finish groups, orders and counts.</summary>
    public sealed class TechTask
    {
        public string Id;                       // stable: kind, place and subject (TodoRules.Id); the table's row id
        public TodoKind Kind;
        public TodoUrgency Urgency;
        public string Place, Firm;
        public int Day = -1;                    // the last day to act, or the day it was due when Late; -1 with none
        public bool Ongoing;                    // costs something every day, with no day
        public bool Late;                       // set by the collector or by Finish (TodoRules.DueDay)
        public bool Group;                      // made by Finish out of several of a kind at one place
        public int Count = 1;
        public readonly List<string> Names = new List<string>(4);   // who or what it is about; of a group the first six
        public ViewLine What, How, Who, About, Leave;   // of a group About only when it has a single part
        public readonly List<ViewLine> Parts = new List<ViewLine>(2);   // of a group the What of its first six parts, in the names' order
        public readonly List<ViewLine> WhoLines = new List<ViewLine>(2);
        public TodoPress Main, Other, Refuse;
        public int Tab;                         // the page that belongs to it, for a notice's click
        public string Pick;                     // of a group null when its parts' pages differ
        public readonly List<string> Picks = new List<string>(2);   // of a group the picks of all its parts, so a notice about any of them finds the row
    }

    /// <summary>A firm, startup or data centre the list is told of, with what it has to do. Finish fills the counts and Why.</summary>
    public struct TodoFirm
    {
        public string Place, Name;
        public int Now, Decide, Other;          // rows by urgency; Other is whatever is neither
        public int Later;                       // of Other, the rows that can wait; the rest is under way
        public ViewLine Why;                    // the most urgent Now or Decide row's words; null when the firm is fine
    }

    /// <summary>The to do list over every tech firm of the player's.</summary>
    public sealed class TodoList
    {
        public readonly List<TechTask> Tasks = new List<TechTask>(32);
        public readonly List<TodoFirm> Firms = new List<TodoFirm>(8);
        public int Handled;                     // what the managers take over; set by the collectors
        public readonly List<RoleShort> Missing = new List<RoleShort>(8);   // the roles short the rows ask for or wait on, once a firm and kind (RolesOverview.Gather)

        /// <summary>The rows that are Now or Decide: the tab's and the phone's number. A group is one row.</summary>
        public int Badge
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Tasks.Count; i++)
                {
                    if (Tasks[i].Urgency <= TodoUrgency.Decide)
                    {
                        n++;
                    }
                }
                return n;
            }
        }

        public TechTask Find(string id)
        {
            for (int i = 0; id != null && i < Tasks.Count; i++)
            {
                if (string.Equals(Tasks[i].Id, id, System.StringComparison.Ordinal))
                {
                    return Tasks[i];
                }
            }
            return null;
        }

        /// <summary>The first row in order whose page is that tab and pick, or null; with <paramref name="kind"/> only a row of that kind.</summary>
        public TechTask At(int tab, string pick, TodoKind? kind = null)
        {
            for (int i = 0; i < Tasks.Count; i++)
            {
                TechTask t = Tasks[i];
                if (t.Tab != tab || kind.HasValue && t.Kind != kind.Value)
                {
                    continue;
                }
                bool own = (!t.Group || t.Pick != null) && string.Equals(t.Pick ?? string.Empty, pick ?? string.Empty, System.StringComparison.Ordinal);
                if (own || (!string.IsNullOrEmpty(pick) && t.Picks.Contains(pick)))
                {
                    return t;
                }
            }
            return null;
        }
    }
}
