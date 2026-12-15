using System;
using System.Collections;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The staff overview's cache: a <see cref="StaffSurvey"/> per business for the day, made by a rota job of its own
    /// (JobSurvey, 2 ms a frame like any) or taken from any full ladder the planner works out anyway. Made again after the
    /// day turns and when the Rota list asks, one business at a time while no other job waits, a gap apart that grows with
    /// the last reading of the game; at once when a business's staff change. Kept in memory only. A fault in its own code
    /// switches it off for the session; the Rota tab goes on. Its job's steps are in CompanyDirector.SurveyJob.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        private const float SurveyRedrawSeconds = 1f;   // real seconds between two redraws of the list for finished surveys

        private readonly Dictionary<string, StaffSurvey> _surveys = new Dictionary<string, StaffSurvey>(16);
        private readonly HashSet<string> _surveyTried = new HashSet<string>();   // asked since the places were last read
        private readonly HashSet<string> _surveyForced = new HashSet<string>();  // to be worked out again whatever their day and staff (Recalculate)
        private readonly RotaMemory _rotaMemory = new RotaMemory();   // each business's last plans, for what a departure did
        private bool _surveyOff, _surveyPacing, _surveyMore, _surveyRedraw;
        private float _surveyRedrawAt;              // real time of the last redraw for finished surveys

        /// <summary>Whether the overview's figures are worked out: the planner runs and no fault has stopped them.</summary>
        internal bool SurveyOn => RotaOn && !_surveyOff;

        /// <summary>
        /// A business's summary, or null before its first. One of an older day or older staff comes back marked
        /// <see cref="StaffSurvey.Stale"/>, and the background pass is woken for it.
        /// </summary>
        internal StaffSurvey SurveyOf(string place)
        {
            if (!SurveyOn || place == null || Save == null)
            {
                return null;
            }
            try
            {
                RotaPlace at = RotaPlaceAt(place);
                _surveys.TryGetValue(place, out StaffSurvey s);
                if (s != null)
                {
                    s.Stale = at == null || StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, at.Roster) || _surveyForced.Contains(place);
                }
                if (at != null && (s == null || s.Stale))
                {
                    SurveyWake();
                }
                return s;
            }
            catch (Exception e)
            {
                SurveyFault("reading a row", e);
                return null;
            }
        }

        /// <summary>Every business whose summary is missing or stale is worked out, paced (the Rota list opened).</summary>
        internal void SurveyAll()
        {
            if (SurveyOn && Save != null)
            {
                SurveyWake();
            }
        }

        /// <summary>
        /// Every business worked out again, whatever its day and staff (the Rota list's Recalculate): the staff counted anew, the
        /// sheet a page shows dropped, a business the planner failed on tried again. The rows keep their figures until their new
        /// ones are there; the pass goes on one business at a time as ever.
        /// </summary>
        internal void SurveyRecalculate()
        {
            if (!SurveyOn || Save == null)
            {
                return;
            }
            try
            {
                RotaGame.CountStaff(_rotaPlaces);
                _rotaSheetGood = false;
                _rotaFailed.Clear();
                _surveyTried.Clear();
                for (int i = 0; i < _rotaPlaces.Count; i++)
                {
                    _surveyForced.Add(_rotaPlaces[i].Place);
                }
                SurveyWake();
            }
            catch (Exception e)
            {
                SurveyFault("recalculating", e);
            }
        }

        /// <summary>True while a job that will make this business's summary waits or runs (its page's own included).</summary>
        internal bool SurveyWorking(string place)
        {
            for (int i = 0; i < _rotaJobs.Count; i++)
            {
                if (_rotaJobs[i].Place == place && _rotaJobs[i].Kind != JobTell)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Each place's staff counted again; a business whose people changed is worked out at once. The game raises no event
        /// for a hire or a firing (its registration event fires for every building when BizMan's view is left), so this runs
        /// when the app opens (the places' reading) and when its Rota tab is shown.
        /// </summary>
        internal void SurveyRosters()
        {
            if (!SurveyOn || Save == null || _rotaPlaces.Count == 0)
            {
                return;
            }
            try
            {
                RotaGame.CountStaff(_rotaPlaces);
                SurveyQueueChanged();
            }
            catch (Exception e)
            {
                SurveyFault("counting the staff", e);
            }
        }

        private bool SurveyStale(RotaPlace place)
        {
            return !_surveys.TryGetValue(place.Place, out StaffSurvey s) || s.Due(Save.Day, place.Roster) || _surveyForced.Contains(place.Place);
        }

        // Once between two readings of the places: a business that keeps changing is not asked for over and over.
        private void SurveyAsk(RotaPlace place)
        {
            if (_surveyTried.Add(place.Place))
            {
                RotaAsk(place.Place, JobSurvey, false);
            }
        }

        private void SurveyQueueChanged()
        {
            for (int i = 0; i < _rotaPlaces.Count; i++)
            {
                RotaPlace p = _rotaPlaces[i];
                if (_surveys.TryGetValue(p.Place, out StaffSurvey s) && s.Roster != p.Roster)
                {
                    _surveyTried.Remove(p.Place);
                    SurveyAsk(p);   // hired, fired or moved: that row only, now
                }
            }
        }

        // The places were read (the day turned, the app opened, a save loaded): staff changes at once, the rest paced. Not while
        // the kit draws the Company app: it shows none of the overview's columns. Opening the game's Rota list still wakes it.
        private void SurveyRead()
        {
            _surveyTried.Clear();
            if (!SurveyOn || Save == null)
            {
                return;
            }
            try
            {
                if (SurveyKitFace)
                {
                    return;
                }
                SurveyQueueChanged();
                SurveyWake();
            }
            catch (Exception e)
            {
                SurveyFault("reading the places", e);
            }
        }

        private static bool SurveyKitFace => RealLifeOverhaul.Ui.UiDirector.On && RealLifeOverhaul.Ui.UiScreenSwitches.On(RealLifeOverhaul.Ui.CompanyScreen.ScreenId);

        private void SurveyWake()
        {
            _surveyMore = true;
            if (!_surveyPacing && SurveyOn)
            {
                _surveyPacing = true;
                StartCoroutine(Guard.Routine(SurveyPace()));
            }
        }

        // One business at a time a gap after whatever job ran last, and the list redrawn at most once a second; lives only
        // while a stale business is left untried, a job runs or a redraw waits.
        private IEnumerator SurveyPace()
        {
            try
            {
                float next = UnityEngine.Time.unscaledTime + SurveyGap();
                while (SurveyOn && Save != null)
                {
                    float now = UnityEngine.Time.unscaledTime;
                    if (_surveyRedraw && now >= _surveyRedrawAt + SurveyRedrawSeconds)
                    {
                        SurveyRedrawNow(now);
                    }
                    if (_rotaJobs.Count > 0)
                    {
                        next = now + SurveyGap();
                    }
                    else if (_surveyMore && now >= next)
                    {
                        _surveyMore = SurveyNext();
                    }
                    else if (!_surveyMore && !_surveyRedraw)
                    {
                        break;
                    }
                    yield return null;
                }
            }
            finally
            {
                _surveyPacing = false;
            }
        }

        private bool SurveyNext()
        {
            try
            {
                for (int i = 0; i < _rotaPlaces.Count; i++)
                {
                    RotaPlace p = _rotaPlaces[i];
                    if (!_surveyTried.Contains(p.Place) && SurveyStale(p))
                    {
                        SurveyAsk(p);
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                SurveyFault("the background pass", e);
            }
            return false;
        }

        // A survey finished (CompanyDirector.RotaJobs): the list is drawn again by the pass, at most once a second.
        private void SurveyDone()
        {
            _surveyRedraw = true;
            SurveyWake();
        }

        private void SurveyRedrawNow(float now)
        {
            _surveyRedraw = false;
            _surveyRedrawAt = now;
            try
            {
                if (_view != null && _view.ShowsRotaList)
                {
                    _view.Changed();
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);   // the page is written again on its next change; the overview goes on
            }
        }

        // A finished sheet summed up into the business's row.
        private void SurveyKeep(RotaPlace place, RotaSheet sheet)
        {
            if (!SurveyOn || place == null || sheet == null || Save == null)
            {
                return;
            }
            try
            {
                if (!StaffSurvey.Plans(place.Type == RotaType.Warehouse, sheet.TooLarge, sheet.Stations.Count))
                {
                    SurveyNone(place);   // a warehouse, or nothing to staff: no one of them is surplus
                    return;
                }
                var names = new string[sheet.Workers.Count];
                var ids = new string[names.Length];
                for (int w = 0; w < names.Length; w++)
                {
                    names[w] = RotaGame.WorkerName(sheet.Workers[w]);
                    ids[w] = sheet.Workers[w] != null ? sheet.Workers[w].id : null;
                }
                var roles = new string[sheet.Shop.Groups];
                for (int g = 0; g < roles.Length; g++)
                {
                    string skill = RotaGame.GroupSkill(sheet, g);
                    roles[g] = !string.IsNullOrEmpty(skill) ? skill : g < sheet.GroupNames.Count ? sheet.GroupNames[g] : null;
                }
                _surveyForced.Remove(place.Place);
                if (sheet.Shop.HasCustomers)
                {
                    _rotaMemory.Keep(place.Place, Save.Day, ids, names, sheet.Ladder);
                }
                _surveys[place.Place] = StaffSurvey.Summarize(place.Place, Save.Day, place.Roster, sheet.Ladder, SurveyShort(sheet), roles, names, sheet.Fixed, ids, RotaPastOf(sheet));
                _surveys[place.Place].Hurdle = RotaHoldHurdle(place.Place);
            }
            catch (Exception e)
            {
                SurveyFault("summing up " + place.Name, e);
            }
        }

        /// <summary>What a sheet's business came to before somebody left it lately (<see cref="RotaMemory"/>); null where nobody did.</summary>
        internal RotaPast RotaPastOf(RotaSheet sheet) => Save != null && sheet != null && sheet.Place != null && sheet.Shop.HasCustomers ? _rotaMemory.Of(sheet.Place.Place, Save.Day) : null;

        // The heads each station group is short of full cover: the best week's uncovered paying hours over 40 (StaffSurvey.ShortOf).
        private static int[] SurveyShort(RotaSheet sheet)
        {
            return StaffSurvey.ShortOf(sheet.Ladder, sheet.Shop.Groups);
        }

        // A business the planner cannot plan (too large, unreadable, failed): a row of dashes, not asked for again today.
        private void SurveyNone(RotaPlace place)
        {
            if (SurveyOn && place != null && Save != null)
            {
                _surveyForced.Remove(place.Place);
                _surveys[place.Place] = StaffSurvey.None(place.Place, Save.Day, place.Roster);
            }
        }

        private void SurveyFault(string where, Exception e)
        {
            if (_surveyOff)
            {
                return;
            }
            _surveyOff = true;
            _surveys.Clear();
            _surveyForced.Clear();
            for (int i = _rotaJobs.Count - 1; i >= 1; i--)
            {
                if (_rotaJobs[i].Kind == JobSurvey)
                {
                    _rotaJobs.RemoveAt(i);   // the first is the one running: its slice takes it off
                }
            }
            Logger?.Warn("Company: the staff overview switched off for this session after an error in " + where + " (" + FaultWords.Of(e)
                         + "); the Rota tab and the planner work as before.");
        }

        private void SurveyStop()
        {
            _rotaMemory.Clear();
            _surveys.Clear();
            _surveyTried.Clear();
            _surveyForced.Clear();
            _surveySheet = null;
            GapForget();   // the needs read from these surveys go with them
        }
    }
}
