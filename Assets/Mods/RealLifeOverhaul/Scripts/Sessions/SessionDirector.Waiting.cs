using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Entities;
using RealLifeOverhaul.Tech;
using UI.Load;
using UI.Notification;

namespace RealLifeOverhaul.Sessions
{
    /// <summary>
    /// The sessions seen from afar, for the Tech app's to do list: what waits at every firm of the player's, and one handed to the manager there without the
    /// player standing in the office. The list asks what the hour's turn asks (SessionDirector.Day), in its order, and adds what the office lacks, which the turn
    /// never looks at. Read when a page asks, never per frame.
    /// </summary>
    public sealed partial class SessionDirector
    {
        // lists of their own: a page may ask while the hour's turn is on its way through its own
        private readonly List<SessionFirm> _waitFirms = new List<SessionFirm>(8), _waitPool = new List<SessionFirm>(8);
        private readonly List<SessionDef> _waitKinds = new List<SessionDef>(8);
        private readonly HashSet<string> _waitRota = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<SessionSeat> _waitSeats = new List<SessionSeat>(64);
        private readonly HashSet<string> _waitFaults = new HashSet<string>(StringComparer.Ordinal);   // kinds whose own judgement failed, logged once
        private readonly HashSet<string> _farChecked = new HashSet<string>(StringComparer.Ordinal);   // places whose two counts were compared in the log

        // The records read are the running save's, and may be written: what the timer asks before an hour's turn (Slow).
        private bool Ready => On && _file != null && Save != null && ReferenceEquals(Save, _save) && !LoadScene.isLoading && !GameManager.isCitySceneBeingUnloaded
                              && !Meta.SaveTools.Dormant && ModState.Loaded;

        /// <summary>Every session due and not blocked at any firm of the player's, the ones a manager there will hold among them; false, and none, while sessions are off.</summary>
        public bool Waiting(List<SessionWait> into)
        {
            into.Clear();
            if (!Ready)
            {
                return false;
            }
            int day = SessionGame.Day, hour = SessionGame.Hour;
            SessionGame.Firms(_waitFirms, _waitPool);
            for (int f = 0; f < _waitFirms.Count; f++)
            {
                SessionFirm firm = _waitFirms[f];
                int desks = 0, free = 0;
                bool counted = false;   // once a firm, and only where something waits
                SessionRegistry.For(firm.Type, _waitKinds);
                for (int k = 0; k < _waitKinds.Count; k++)
                {
                    SessionDef def = _waitKinds[k];
                    SessionRecord rec = _file.Find(firm.Place, def.Id);
                    int last = rec != null ? rec.Held : SessionRules.Never;
                    if (!SessionRules.Waits(def, SessionRules.Due(last, day, def.EveryDays)) || SatAt(firm, def))
                    {
                        continue;
                    }
                    SessionAsk ask = Ask(firm, day, hour, false, null, 100);
                    if (Blocked(def, ask) != null || def.Offer || !def.Reminds)
                    {
                        continue;   // as the hour's turn: an offer waits to be taken up, and a feature that says where to go in its own words is not listed
                    }
                    bool there = SessionBridges.ManagerAt(firm.Place, out string manager, out _);
                    if (!counted)
                    {
                        counted = true;
                        DesksAt(firm, out desks, out free);
                    }
                    into.Add(SessionWaitRules.Row(def, ask, SessionText.T(def.TitleKey), rec, there ? manager : null, desks, free, out Exception fault));
                    if (fault != null && _waitFaults.Add(def.Id))
                    {
                        Logger?.Error(fault);
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Hands a kind at a firm to the manager at work there for good, as <see cref="Hand"/> does at the desk. False, with nothing changed, for a kind no
        /// manager takes, a place that is not the player's or holds no such kind, or with nobody at work there.
        /// </summary>
        public bool HandOver(string place, string session)
        {
            SessionDef def = Ready ? SessionRegistry.Find(session) : null;
            if (def == null || !def.Delegable)
            {
                return false;
            }
            SessionGame.Firms(_waitFirms, _waitPool);
            SessionFirm firm = _waitFirms.Find(f => f.Place == place);
            if (firm == null || !def.HeldAt(firm.Type) || !SessionBridges.ManagerAt(firm.Place, out string manager, out int skill))
            {
                return false;
            }
            SessionRecord rec = _file.Get(firm.Place, def.Id);
            if (rec.Delegated)
            {
                return true;   // theirs already: never taken back from here
            }
            Note("hand to manager pressed from afar for " + def.Id + " at " + firm.Name);
            rec.Delegated = true;
            SessionGame.Tell(NotificationType.Success, "reallife_session_note_handed", new Dictionary<string, string>(4)
            {
                { "session", SessionText.T(def.TitleKey) }, { "business", firm.Name }, { "manager", manager },
                { "strength", SessionText.Whole(SessionRules.Strength(true, skill) / 10) + "%" }
            }, 10f);
            return true;
        }

        // The office's computer workstations and those nobody is rostered at: the desk watch's own count where the player stands, the save's anywhere else.
        private void DesksAt(SessionFirm firm, out int desks, out int free)
        {
            if (_deskAt == firm.Place)
            {
                desks = _desks;
                free = _free;
                return;
            }
            FarDesks(firm.Place, out desks, out free);
        }

        // An office's desks from what the save keeps of it, as its furniture is in the world only while the player is inside; unknown if it cannot be read.
        private void FarDesks(string place, out int desks, out int free)
        {
            desks = free = SessionWaitRules.Unknown;
            BuildingRegistration reg = TalentGame.Find(place);
            if (reg == null || reg.itemInstances == null)
            {
                return;
            }
            _waitRota.Clear();
            List<ScheduleDay> week = reg.scheduleDays;
            for (int d = 0; week != null && d < week.Count; d++)
            {
                List<WorkShift> shifts = week[d] != null ? week[d].workShifts : null;
                for (int s = 0; shifts != null && s < shifts.Count; s++)
                {
                    if (shifts[s] != null && !string.IsNullOrEmpty(shifts[s].employeeId) && !string.IsNullOrEmpty(shifts[s].itemInstanceId))
                    {
                        _waitRota.Add(shifts[s].itemInstanceId);
                    }
                }
            }
            _waitSeats.Clear();
            foreach (ItemInstance item in reg.itemInstances.Values)
            {
                Item data = item != null ? item.ItemCached : null;
                if (data != null)
                {
                    _waitSeats.Add(new SessionSeat
                    {
                        Assignable = data.assignable, Computer = (data.type & ItemType.Computer) != 0, Workstation = (data.type & ItemType.EmployeeWorkstation) != 0,
                        Rostered = _waitRota.Contains(item.id)
                    });
                }
            }
            SessionWaitRules.Desks(_waitSeats, out desks, out free);
        }

        // With diagnostics on, once a place and game session: the far count beside the one the desk watch has just made in the office the player stands in.
        private void FarCheck()
        {
            if (!Verbose || !_farChecked.Add(_here.Place))
            {
                return;
            }
            try
            {
                FarDesks(_here.Place, out int desks, out int free);
                Logger?.Info("Sessions check (far desks): " + _here.Name + ": " + desks + " desk(s) and " + free + " free from the save, " + _desks + " and " + _free
                             + " in the office (a desk without its chair counts only from the save): " + (desks == _desks && free == _free ? "PASS" : "DIFFERS"));
            }
            catch (Exception e)
            {
                Logger?.Error(e);   // a check only: the sessions run on
            }
        }
    }
}
