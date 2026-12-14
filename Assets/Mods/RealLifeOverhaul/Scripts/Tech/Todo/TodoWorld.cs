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
        public string ManagerAway;              // ...the key of why they do not act now (sick, on notice, not at work), null when they do
        public string DeskManager;              // who at work there takes desk sessions (SessionBridges.ManagerAt), or null
        public long StudioPoints = -1;          // TechDirector.StudioPointsAt; -1 before the studio's first day since loading (no entry), which is not the same as 0
        public long StudioTickets;              // TechDirector.StudioTicketsAt; 0 without one

        public string Place => Firm.Place;
        public string Name => Firm.Name;
        public Crew Crew => Firm.Crew;
        public Idle Idle => (Idle)Firm.Idle;        // why nobody can work there now (FirmsRules.Why, not yesterday's)
        public string IdleWords => Firm.IdleWords;  // ...in the player's language, a whole sentence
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
        public bool Desks = true;               // desk sessions run (TechBridges.DesksNow)
        public readonly List<TodoPlace> Places = new List<TodoPlace>(8);         // every tech firm of the player's, in the Firms tab's order
        public readonly List<SessionWait> Sessions = new List<SessionWait>(16);  // TechBridges.SessionsWaiting, whole: those elsewhere are left out here
        public IStudioFormat Format;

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
    }
}
