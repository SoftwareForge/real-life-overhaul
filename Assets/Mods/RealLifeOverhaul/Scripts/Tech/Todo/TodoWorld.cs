using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One of the player's tech firms as the to do list's collectors read it. The director fills every field; what it cannot know it leaves as it starts here.</summary>
    public sealed class TodoPlace
    {
        public SectorPlace Firm;                // TechDirector.SectorPlaceOf; with the sector off at least Place, Name, Kind, Team, Crew, Customers, SupportNeeded, Idle, IdleWords
        public Firm File;                       // the firm's record in FirmsFile
        public ForecastAsk Ask;                 // what Forecast was asked, so an offer can be asked about with the same people
        public Forecast Forecast;               // FirmForecast.Run(Ask); never null
        public readonly List<RoleShort> Short = new List<RoleShort>(8);   // TechShort.Of for the firm
        public ManagerPost Post;                // the manager named in Tech, or null
        public string ManagerName;              // ...their name
        public string ManagerAway;              // ...why they do not act now: TodoPeople.AwaySick, AwayNotice or AwayGone (anything else that keeps them from it); null when they do
        public string DeskManager;              // who at work there takes desk sessions (SessionBridges.ManagerAt), or null
        public long StudioPoints = -1;          // TechDirector.StudioPointsAt; -1 before the studio's first day since loading (no entry), which is not the same as 0
        public long StudioTickets;              // TechDirector.StudioTicketsAt; 0 without one
        public BakeOff Bake;                    // TechDirector.BakeFor; a row only while its meeting waits among Sessions
        public bool VcMeets;                    // an investor would meet the firm now: NextVc(CapOf(place), day) is 0 or more, asked only while it raises money
        public string HandRefusal;              // ExitBridges.WhyNotHand, or SaleTermRules.WhyBoss where HandOverReady says no; asked only while a sale is agreed or a contract has ended
        public bool OwnWorked;                  // the owner's minutes at a desk there yesterday gave points (FirmPlace.OwnPoints)
        public Idle OwnIdle;                    // what would stop the owner there too (OwnerIdle of the firm's facts)...
        public string OwnIdleWords;             // ...in the player's language, a whole sentence

        public string Place => Firm.Place;
        public string Name => Firm.Name;
        public Crew Crew => Firm.Crew;
        public Idle Idle => OwnerWorks ? OwnIdle : (Idle)Firm.Idle;               // why nobody can work there now (FirmsRules.Why, not yesterday's)
        public string IdleWords => OwnerWorks ? OwnIdleWords : Firm.IdleWords;  // ...in the player's language, a whole sentence

        /// <summary>
        /// Nobody of the staff can work, but the owner does at a desk: yesterday, or on a day of the usual week with nobody employed. FirmsRules.Why does not count them,
        /// the list and the pages do; the firm's own pages keep the rule's word.
        /// </summary>
        public bool OwnerWorks => ((Idle)Firm.Idle == Idle.NoStaff || (Idle)Firm.Idle == Idle.NoWorkers) && (OwnWorked || OwnWeek());

        private bool OwnWeek()
        {
            WeekDay[] days = File != null ? File.Week.Days : null;
            for (int i = 0; days != null && i < days.Length; i++)
            {
                if (days[i].Seen && days[i].OwnEngineering + days[i].OwnDesign + days[i].OwnWeb > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>What stops the owner at a desk of their own as well: the firm closed, its internet or its power. Opening hours, seats and shifts are the staff's.</summary>
        public static Idle OwnerIdle(FirmFacts f)
        {
            f.Staff = f.Workers = f.OpenDays = f.Stations = f.ShiftHours = 1;
            return FirmsRules.Why(f, false);
        }
    }

    /// <summary>
    /// The save as the to do list's collectors read it: filled by the director for one build and read only, but for the meetings a row has taken in.
    /// Game-free: EconomyCheck compiles this file. TodoMeetings.Add goes last, because what no other row has taken becomes a row of its own.
    /// </summary>
    public sealed class TodoWorld
    {
        public int Day;                         // today; its morning has been worked through
        public FirmsFile Firms;
        public StudioFile Studio;               // null while the studio's rules do not run
        public SectorFile Sector;               // null while the sector's rules do not run
        public HiringFile Hiring;               // null without Open Roles
        public VentureFile Venture;             // TechDirector.Ventures; null while startups are off
        public ExitFile Exits;                  // TechDirector.Exits; null while startups are off
        public TermFile Terms;                  // TechDirector.Terms; null without them
        public InfraFile Infra;                 // the data centres and the cloud as read today (Name, Power, Net, Technicians); null without them
        public bool Desks = true;               // desk sessions run (TechBridges.DesksNow)
        public int Year = 365;                  // GameCalendar.DaysPerYear
        public int AgreeBp;                     // the player's own limit for agreeing a raise: RivalMatchRules.Limit(Settings.EconomyCompanyAgreeUpTo, CompanyCatalogue.AgreeUpToMost) * 100
        public bool PayrollFull;                // TalentFile.PayrollCount() has reached TalentStore.PayrollMost
        public long LicenceCents;               // a year of the cloud's licence, cents at the start's prices: InfraRules.Licence(BuyScale)
        public string OwedWords;                // TechText.Cents(InfraFile.Owed): it is kept at the prices of its day, unlike every other sum here
        public readonly List<TodoPlace> Places = new List<TodoPlace>(8);         // every tech firm of the player's, in the Firms tab's order
        public readonly List<TodoPerson> People = new List<TodoPerson>(64);      // TechDirector.People, whole: those elsewhere are left out here
        public readonly Dictionary<string, int> Mbps = new Dictionary<string, int>(4);   // TechBridges.CentreMbps of each data centre, by its place
        public readonly List<SessionWait> Sessions = new List<SessionWait>(16);  // TechBridges.SessionsWaiting, whole: those elsewhere are left out here
        public IStudioFormat Format;

        /// <summary>TechText.Rate: an hourly pay in cents with its cents. Format.Money would put the price level on a second time: the hiring file's pays have it.</summary>
        public Func<int, string> Rate = cents => (cents / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        private readonly HashSet<SessionWait> _taken = new HashSet<SessionWait>();

        public TodoPlace At(string place)
        {
            for (int i = 0; i < Places.Count; i++)
            {
                if (Places[i].Place == place)
                {
                    return Places[i];
                }
            }
            return null;
        }

        /// <summary>The meeting of a kind that waits at a place, or null.</summary>
        public SessionWait Waits(string place, string session)
        {
            for (int i = 0; i < Sessions.Count; i++)
            {
                if (Sessions[i].Place == place && Sessions[i].Session == session)
                {
                    return Sessions[i];
                }
            }
            return null;
        }

        /// <summary>Marks a meeting (null is none) as part of another row, so it does not get one of its own.</summary>
        public void Take(SessionWait s)
        {
            if (s != null)
            {
                _taken.Add(s);
            }
        }

        public bool Taken(SessionWait s) => _taken.Contains(s);

        /// <summary>The meetings taken in so far, for <see cref="TakenBack"/> should the source that runs next fail.</summary>
        public SessionWait[] TakenNow()
        {
            var taken = new SessionWait[_taken.Count];
            _taken.CopyTo(taken);
            return taken;
        }

        /// <summary>Only those meetings are taken in: what a failed source took is free for a row of its own.</summary>
        public void TakenBack(SessionWait[] taken)
        {
            _taken.Clear();
            _taken.UnionWith(taken);
        }
    }
}
