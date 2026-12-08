using System;
using System.Diagnostics;
using System.Globalization;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The staff overview's rota job (JobSurvey): the same read, advice and ladder as a business's page, on a sheet of its
    /// own, ending in the business's row and never in a write. Its read of the game is timed; the gap before the next
    /// survey grows with it. A fault in it costs that row only, and leaves the page's sheet and marks alone.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        private const int SurveyToldAfter = 10;         // reads before the diagnostics line on their cost
        private static readonly int HotSurveyRead = HotSpots.Slot("Economy: CompanyDirector.SurveyRead");
        private static bool _surveyToldReads, _surveyToldFault;   // once a session

        private readonly Stopwatch _surveyClock = new Stopwatch();
        private RotaSheet _surveySheet;             // its own, so the sheet the player looks at stays
        private double _surveyReadMs, _surveyReadMin, _surveyReadMax, _surveyReadSum;   // the game read, milliseconds
        private int _surveyReads;

        private float SurveyGap() => StaffSurvey.Gap(_surveyReadMs);

        private RotaSheet SurveySheet()
        {
            return _surveySheet ??= new RotaSheet();
        }

        // A survey's piece of work; the survey sheet lets go of the game's objects whenever it ends.
        private bool SurveyStep(RotaJob job)
        {
            bool done = SurveyStage(RotaPlaceAt(job.Place), SurveySheet());
            if (done)
            {
                SurveyRelease();
            }
            return done;
        }

        private bool SurveyStage(RotaPlace place, RotaSheet sheet)
        {
            if (place == null)
            {
                return true;   // no longer the player's
            }
            switch (_rotaStage)
            {
                case StageRead:
                    if (!SurveyOn || !SurveyStale(place))
                    {
                        return true;   // it stands already: the player's page or a manager's week made it
                    }
                    if (place.Type == RotaType.Warehouse)
                    {
                        SurveyNone(place);   // no rota for it: its row is dashes, and it costs no read
                        return true;
                    }
                    if (RotaFresh(place))
                    {
                        SurveyKeep(place, _rotaSheet);   // the player's sheet of it is still true
                        return true;
                    }
                    if (_rotaUnread.Contains(place.Place) || RotaFailed(place))
                    {
                        SurveyNone(place);
                        return true;
                    }
                    SurveyReadSheet(sheet, place);
                    if (!StaffSurvey.Plans(false, sheet.TooLarge, sheet.Stations.Count))
                    {
                        SurveyNone(place);   // refused by the planner as on its page, or no stations
                        return true;
                    }
                    return false;
                case StageAdvise:
                    _rotaStage = _rotaAdvisor.Step(RotaStepsAtOnce) ? StageRate : StageAdvise;
                    return false;
                case StageRate:
                    RotaRate(sheet, place);
                    return false;
                default:
                    if (!_rotaLadder.Step(RotaStepsAtOnce))
                    {
                        return false;
                    }
                    if (RotaGame.Stamp(place, RotaDays(place)) != sheet.Stamp)
                    {
                        _rotaStage = StageRead;
                        return ++_rotaRestarts > RotaRestartsMost && SurveyGaveUp(place);
                    }
                    RotaCheck(place, sheet);
                    SurveyKeep(place, sheet);
                    return true;
            }
        }

        // It kept changing while it was worked out: dashes rather than "…" that look like work going on, tried again at the
        // next reading of the places or the next day.
        private bool SurveyGaveUp(RotaPlace place)
        {
            if (SurveyOn && Save != null)
            {
                _surveys[place.Place] = StaffSurvey.GaveUp(place.Place, Save.Day, place.Roster);
            }
            return true;
        }

        // The game read in one frame, timed.
        private void SurveyReadSheet(RotaSheet sheet, RotaPlace place)
        {
            _surveyClock.Restart();
            using (HotSpots.Time(HotSurveyRead))
            {
                RotaReadSheet(sheet, place);
            }
            double ms = _surveyClock.Elapsed.TotalMilliseconds;
            _surveyReadMs = ms;
            _surveyReadMin = _surveyReads == 0 ? ms : Math.Min(_surveyReadMin, ms);
            _surveyReadMax = Math.Max(_surveyReadMax, ms);
            _surveyReadSum += ms;
            _surveyReads++;
            if (_surveyReads >= SurveyToldAfter && !_surveyToldReads && Verbose)
            {
                _surveyToldReads = true;
                Logger?.Info("Company check (staff overview): " + _surveyReads + " survey reads of the game took " + SurveyMs(_surveyReadMin) + " ms at least, "
                             + SurveyMs(_surveyReadSum / _surveyReads) + " on average and " + SurveyMs(_surveyReadMax) + " at most (each one frame); the gap before"
                             + " the next survey is now " + SurveyMs(SurveyGap()) + " s.");
            }
        }

        private static string SurveyMs(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        // A fault while a survey read the game or worked a business out: that row is dashes, the page's sheet and marks stay.
        private void SurveyCaught(RotaPlace place, Exception e)
        {
            SurveyRelease();
            SurveyNone(place);
            if (!_surveyToldFault)
            {
                _surveyToldFault = true;
                Logger?.Warn("Company: the staff overview could not work out " + (place != null ? place.Name : "a business") + " (" + FaultWords.Of(e)
                             + "); its row shows dashes today. Further businesses it cannot work out are not logged this session.");
            }
        }

        private void SurveyRelease()
        {
            if (_surveySheet != null)
            {
                _surveySheet.Stations.Clear();   // the game's objects are not held past the job
                _surveySheet.StationSkill.Clear();
                _surveySheet.StationSkills.Clear();
                _surveySheet.Workers.Clear();
                _surveySheet.Place = null;
                _surveySheet.Reg = null;
            }
        }
    }
}
