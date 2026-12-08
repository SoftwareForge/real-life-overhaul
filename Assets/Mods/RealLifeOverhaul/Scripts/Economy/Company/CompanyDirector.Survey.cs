using System;
using System.Collections;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The staff overview's cache: a <see cref="StaffSurvey"/> per business for the day, made by a rota job of its own
    /// (JobSurvey, 2 ms a frame like any) or taken from any full ladder the planner works out anyway. Made again after the
    /// day turns (one business at a time, only while no other job waits), at once when a business's staff change, and when
    /// the Rota list asks. Kept in memory only. A fault in it switches it off for the session; the Rota tab goes on.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        private const float SurveyGapSeconds = 1f;   // real seconds between the last job and the next background survey

        private readonly Dictionary<string, StaffSurvey> _surveys = new Dictionary<string, StaffSurvey>(16);
        private readonly HashSet<string> _surveyTried = new HashSet<string>();   // asked since the places were last read
        private RotaSheet _surveySheet;             // its own, so the sheet the player looks at stays
        private bool _surveyOff, _surveyPacing;

        /// <summary>Whether the overview's figures are worked out: the planner runs and no fault has stopped them.</summary>
        internal bool SurveyOn => RotaOn && !_surveyOff;

        /// <summary>
        /// A business's summary, or null before its first. One of an older day or older staff comes back marked
        /// <see cref="StaffSurvey.Stale"/> and is worked out again; so is a missing one.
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
                    s.Stale = at == null || StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, at.Roster);
                }
                if (at != null && (s == null || s.Stale))
                {
                    SurveyAsk(at);
                }
                return s;
            }
            catch (Exception e)
            {
                SurveyFault("reading a row", e);
                return null;
            }
        }

        /// <summary>Every business whose summary is missing or stale is queued (the Rota list opened).</summary>
        internal void SurveyAll()
        {
            if (!SurveyOn || Save == null)
            {
                return;
            }
            try
            {
                for (int i = 0; i < _rotaPlaces.Count; i++)
                {
                    if (SurveyStale(_rotaPlaces[i]))
                    {
                        SurveyAsk(_rotaPlaces[i]);
                    }
                }
            }
            catch (Exception e)
            {
                SurveyFault("asking for every row", e);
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

        private bool SurveyStale(RotaPlace place)
        {
            return !_surveys.TryGetValue(place.Place, out StaffSurvey s) || StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, place.Roster);
        }

        // Once between two readings of the places: a business that keeps changing is not asked for over and over.
        private void SurveyAsk(RotaPlace place)
        {
            if (_surveyTried.Add(place.Place))
            {
                RotaAsk(place.Place, JobSurvey, false);
            }
        }

        // The places were read (the day turned, the app opened, a save loaded): staff changes are queued at once, the rest paced.
        private void SurveyRead()
        {
            _surveyTried.Clear();
            if (!SurveyOn || Save == null)
            {
                return;
            }
            try
            {
                bool stale = false;
                for (int i = 0; i < _rotaPlaces.Count; i++)
                {
                    RotaPlace p = _rotaPlaces[i];
                    if (_surveys.TryGetValue(p.Place, out StaffSurvey s) && s.Roster != p.Roster)
                    {
                        SurveyAsk(p);   // hired, fired or moved: that row only, now
                    }
                    stale |= SurveyStale(p);
                }
                if (stale && !_surveyPacing)
                {
                    _surveyPacing = true;
                    StartCoroutine(Guard.Routine(SurveyPace()));
                }
            }
            catch (Exception e)
            {
                SurveyFault("reading the places", e);
            }
        }

        // One business at a time, a gap after whatever job ran last; lives only while a stale business is left untried.
        private IEnumerator SurveyPace()
        {
            try
            {
                float next = UnityEngine.Time.unscaledTime + SurveyGapSeconds;
                while (SurveyOn && Save != null)
                {
                    if (_rotaJobs.Count > 0)
                    {
                        next = UnityEngine.Time.unscaledTime + SurveyGapSeconds;
                    }
                    else if (UnityEngine.Time.unscaledTime >= next && !SurveyNext())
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

        private RotaSheet SurveySheet()
        {
            return _surveySheet ??= new RotaSheet();
        }

        // At a survey's start: nothing to do if the row stands, or if the player's sheet of the business is still true.
        private bool SurveyFound(RotaPlace place)
        {
            if (!SurveyOn || !SurveyStale(place))
            {
                return true;
            }
            if (RotaFresh(place))
            {
                SurveyKeep(place, _rotaSheet);
                return true;
            }
            return false;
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
                if (sheet.TooLarge)
                {
                    SurveyNone(place);
                    return;
                }
                var names = new string[sheet.Workers.Count];
                for (int w = 0; w < names.Length; w++)
                {
                    names[w] = RotaGame.WorkerName(sheet.Workers[w]);
                }
                var roles = new string[sheet.Shop.Groups];
                for (int g = 0; g < roles.Length; g++)
                {
                    string skill = RotaGame.GroupSkill(sheet, g);
                    roles[g] = !string.IsNullOrEmpty(skill) ? skill : g < sheet.GroupNames.Count ? sheet.GroupNames[g] : null;
                }
                _surveys[place.Place] = StaffSurvey.Summarize(place.Place, Save.Day, place.Roster, sheet.Ladder, SurveyShort(sheet), roles, names, sheet.Fixed);
            }
            catch (Exception e)
            {
                SurveyFault("summing up " + place.Name, e);
            }
            finally
            {
                if (ReferenceEquals(sheet, _surveySheet))
                {
                    sheet.Stations.Clear();   // the game's objects are not held past the job
                    sheet.Workers.Clear();
                    sheet.Place = null;
                    sheet.Reg = null;
                }
            }
        }

        // The heads each station group is short of full cover: the advisor's RotaRole.Hire, by group.
        private static int[] SurveyShort(RotaSheet sheet)
        {
            var into = new int[sheet.Shop.Groups];
            List<RotaRole> roles = sheet.Outlook.Roles;
            for (int i = 0; i < roles.Count; i++)
            {
                if (roles[i].Group >= 0 && roles[i].Group < into.Length)
                {
                    into[roles[i].Group] += Math.Max(0, roles[i].Hire);
                }
            }
            return into;
        }

        // A business the planner cannot plan (too large, unreadable, failed): a row of dashes, so it is not asked for again today.
        private void SurveyNone(RotaPlace place)
        {
            if (SurveyOn && place != null && Save != null)
            {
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
            _surveys.Clear();
            _surveyTried.Clear();
            _surveySheet = null;
        }
    }
}
