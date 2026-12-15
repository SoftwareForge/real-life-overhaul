using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list over all tech firms (Scripts/Tech/Todo): kept, built anew when something has changed, its way in, and the phone's number from it. The save is read for it in
    /// TechDirector.TodoRead.cs, its buttons are carried out in TechDirector.TodoDo.cs. COST: nothing per frame; one build when a page asks or on the second after a change.
    /// </summary>
    public sealed partial class TechDirector
    {
        public const int TabTodo = 6;
        private const double TodoBudgetMs = 10.0;   // of one build, which the self-check says PASS or SLOW by

        private static readonly TodoList NoTodo = new TodoList();        // while no firms run; read only
        private static readonly RoleShort[] NoShort = new RoleShort[0];
        private static readonly Forecast NoForecast = new Forecast();    // not known: nothing is called late or short

        private TodoList _todo;
        private TodoWorld _todoWorld;                   // what _todo was built from: a firm's forecast and missing roles are read from it
        private GameInstance _todoOf;                   // the save, the day, the hour and the revision it was built at
        private int _todoRevision = -1, _todoDay = -1, _todoHour = -1;
        private int _todoParts = -1, _badgeParts = -1;  // the parts that ran (TodoParts) for the list, and for the number on the phone
        private bool _todoOld = true, _badgeWaits;      // a press or the app's opening asks for a new one; the phone's number waits for one
        private RolesApp _todoSeats;                    // reads who has a desk and a shift where Open Roles is not installed
        private readonly HashSet<string> _todoFaults = new HashSet<string>();   // the parts whose fault is in the log already

        /// <summary>True while the RLO interface draws the Tech app: it has no To do tab, and keeps its own number on the phone.</summary>
        internal static bool TechKit => RealLifeOverhaul.Ui.UiDirector.On && RealLifeOverhaul.Ui.UiScreenSwitches.On(RealLifeOverhaul.Ui.TechScreen.ScreenId);

        /// <summary>The list as things stand now, built anew if anything has changed since. Never null; empty while no firms run.</summary>
        internal TodoList Todo()
        {
            if (_broken || !_firmsOn || Save == null || _firmsFile == null)
            {
                return NoTodo;
            }
            if (!TodoFresh())
            {
                BuildTodo();
            }
            return _todo;
        }

        /// <summary>The list as last built for this save, never built here: the badge builds it after each change and each morning. Empty while none was built.</summary>
        internal TodoList TodoKept()
        {
            return !_broken && _firmsOn && Save != null && _todo != null && ReferenceEquals(_todoOf, Save) ? _todo : NoTodo;
        }

        /// <summary>What lies ahead of a firm's contracts and products with the people it has; not known for a firm not read. The list need never have been opened.</summary>
        internal Forecast ForecastOf(FirmPlace firm)
        {
            Todo();
            TodoPlace p = firm != null && _todoWorld != null ? _todoWorld.At(firm.File.Place) : null;
            return p != null ? p.Forecast : NoForecast;
        }

        /// <summary>The roles a firm lacks, as the list's rows have them.</summary>
        internal IReadOnlyList<RoleShort> ShortAt(string place)
        {
            Todo();
            TodoPlace p = _todoWorld != null ? _todoWorld.At(place) : null;
            return p != null ? p.Short : (IReadOnlyList<RoleShort>)NoShort;
        }

        /// <summary>What the list was read from, for the pages that show the same things: each firm with its forecast and missing roles. Without one, only the day and the words.</summary>
        internal TodoWorld TodoSeen()
        {
            Todo();
            return _todoWorld ?? new TodoWorld { Day = Save != null ? Save.Day : 0, Firms = _firmsFile, Format = new TechApp.StudioWords() };
        }

        /// <summary>
        /// What Open Roles reads the whole team's waits and gaps from: the list's world while the firms run, else the day, the hiring and the limit alone, with no firm
        /// (RolesOverview's TeamWaits runs the people rules at every business). Never a world left from before the firms were switched off.
        /// </summary>
        internal TodoWorld TeamWorld()
        {
            if (!ReferenceEquals(Todo(), NoTodo) && _todoWorld != null)
            {
                return _todoWorld;
            }
            return new TodoWorld
            {
                Day = Save != null ? Save.Day : 0, Year = GameCalendar.DaysPerYear, Hiring = Hiring, Format = new TechApp.StudioWords(), Rate = TechText.Rate,
                AgreeBp = RivalMatchRules.Limit(Settings.EconomyCompanyAgreeUpTo, Economy.CompanyCatalogue.AgreeUpToMost) * 100,
                PayrollFull = _talent != null && _talent.PayrollCount() >= TalentStore.PayrollMost
            };
        }

        // Any change of the firms, the people or the hiring moves Revision (ChangedTech); the hour covers what is due at the desks, which tells nobody.
        private bool TodoFresh()
        {
            return _todo != null && !_todoOld && Save != null && ReferenceEquals(_todoOf, Save) && _todoRevision == Revision && _todoDay == Save.Day && _todoHour == Save.Hour
                   && _todoParts == TodoParts();
        }

        // The options the list is read by, a bit each: switching one on or off tells nobody.
        private int TodoParts()
        {
            return (_sectorOn ? 1 : 0) | (_studioOn ? 2 : 0) | (_ventureOn ? 4 : 0) | (_hiringOn ? 8 : 0) | (ManagersOn ? 16 : 0) | (TechBridges.DesksNow() ? 32 : 0);
        }

        private void BuildTodo()
        {
            long started = Stopwatch.GetTimestamp();
            var list = new TodoList();
            TodoWorld world = null;
            try
            {
                world = TodoRead();
                TodoSources.Run(world, list, TodoSources.All, TodoFault);
            }
            catch (Exception e)
            {
                TodoFault("the whole list", e);
            }
            _todo = list;
            _todoWorld = world;
            _todoOf = Save;
            _todoRevision = Revision;
            _todoDay = Save.Day;
            _todoHour = Save.Hour;
            _todoParts = TodoParts();
            _todoOld = false;
            if (Verbose)
            {
                double ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
                Logger?.Info("Tech to do check (day " + Save.Day + "): " + list.Tasks.Count + " rows over " + list.Firms.Count + " firms in " + ms.ToString("0.0", CultureInfo.InvariantCulture)
                             + " ms, wanted under " + TodoBudgetMs.ToString("0", CultureInfo.InvariantCulture) + " ms: " + (ms < TodoBudgetMs ? "PASS" : "SLOW") + ".");
            }
        }

        // A part of the list that failed is left out of it and named once a session; the firms and the rest of the list go on.
        private void TodoFault(string part, Exception e)
        {
            if (_todoFaults.Add(part))
            {
                Logger?.Error(e);
                Logger?.Warn("Tech: the to do list is shown without " + part + " after an error there. Nothing of the firms is affected.");
            }
        }

        /// <summary>The list and all it was read from let go: the firms stop, or another save is loaded.</summary>
        private void ForgetTodo()
        {
            _todo = null;
            _todoWorld = null;
            _todoOf = null;
            _todoSeats = null;
            _todoOld = true;
            _badgeWaits = false;
            _badgeParts = -1;
        }

        /// <summary>The app was closed: what still waits is on the phone again a second later. The RLO interface keeps its own number as it was.</summary>
        internal void TechClosed()
        {
            _badgeWaits = !TechKit;
        }

        // Once a second: the number on the phone after a change, so a day's work or a row of changes counts once, when it is done.
        private void KeepTodoBadge()
        {
            if (_badgeParts != TodoParts())
            {
                _badgeParts = TodoParts();
                TechBadge();
            }
            if (!_badgeWaits)
            {
                return;
            }
            if (_techApp != null && _techApp.Showing)
            {
                return;   // still shown in the frame it closes: the number comes on the next second
            }
            _badgeWaits = false;
            if (_techApp != null)
            {
                _techApp.SetBadge(_techApp.Showing ? 0 : TechKit ? TechWaiting() : Todo().Badge);
            }
        }

        // ---------------------------------------------------------------- the way in

        /// <summary>The Tech app on its to do list, with a task picked if it is still there.</summary>
        internal void OpenTodo(string task = null)
        {
            OpenTech(TabTodo, task);
        }

        /// <summary>
        /// Open Roles on the Jobs tab with a new ad filled in for a shortage: its role, its firm, the middle level (within the role's) and why at the top,
        /// "For Northside Web: 2 engineers short for Harlow &amp; Sons."
        /// </summary>
        internal void OpenAdFor(RoleShort s)
        {
            if (WantAdFor(s))
            {
                OpenRoles(TabJobs, RolesApp.NewAdRow);
            }
        }

        /// <summary>The same for an ad of no shortage (one that ended empty, somebody to replace): the role given, the firm named as the reason.</summary>
        internal void OpenAdFor(string place, int role)
        {
            if (WantAd(place, role, null))
            {
                OpenRoles(TabJobs, RolesApp.NewAdRow);
            }
        }

        /// <summary>Fills in the next new ad of Open Roles for a shortage, which the caller then opens. False without the app.</summary>
        internal bool WantAdFor(RoleShort s)
        {
            if (s == null)
            {
                return false;
            }
            FirmPlace firm = FirmOf(s.Place);
            return WantAd(s.Place, s.RoleFor(firm != null ? firm.File.Kind : 0), s);
        }

        private bool WantAd(string place, int role, RoleShort s)
        {
            if (_rolesView == null || string.IsNullOrEmpty(place))
            {
                return false;
            }
            FirmPlace firm = FirmOf(place);
            BuildingRegistration at = firm == null ? TalentGame.Find(place) : null;
            string name = firm != null ? firm.File.Name : at != null ? TalentGame.NameOf(at) : place;
            TodoWorld seen = TodoSeen();
            _rolesView.WantAd(place, role, RolesOverview.AdLevel(role), TechText.Say(RolesOverview.Reason(seen.Format, seen.Firms, s, name)));
            return true;
        }

        // A notice's press: the task it is about (TodoRules.Told), where there is one, else the page it has always opened.
        private void OpenTold(int tab, string pick, TodoKind? about)
        {
            TechTask task = TechKit ? null : TodoRules.Told(Todo(), tab, pick, about);
            if (task != null)
            {
                OpenTodo(task.Id);
                return;
            }
            OpenTech(tab, pick);
        }

        // A calendar entry's press, "tab:pick": asked of both faces of the app, since the one that opens is the one that takes it.
        private static void TechWanted(string want)
        {
            RealLifeOverhaul.Ui.TechLive.WantFrom(want);
            TechApp view = Instance?._techView;
            int colon = want != null ? want.IndexOf(':') : -1;
            if (view != null && colon > 0 && int.TryParse(want.Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tab))
            {
                view.Want(tab, colon + 1 < want.Length ? want.Substring(colon + 1) : null);
            }
        }
    }
}
