using System;
using System.Collections;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The rota planner's jobs: the game read in one frame, then the advice and the ladder a few steps a frame, by a
    /// coroutine that lives only while a job waits. The steps do not depend on the cut, so the result is the checks'.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        // A business worked out for its page, a rota filled, or the notice that ends a run of test fills.
        private struct RotaJob
        {
            public string Place;
            public int Kind;
            public bool Test;
            public int Rung;        // the ladder's plan to write; -1: a rota for the hours kept now
            public long Stamp;      // the sheet the player confirmed (RotaSheet.Stamp); 0: nothing was put to them
        }

        private void RotaAsk(string place, int kind, bool test, int rung = -1, long stamp = 0)
        {
            for (int i = 0; i < _rotaJobs.Count; i++)
            {
                if (_rotaJobs[i].Place == place && _rotaJobs[i].Kind == kind)
                {
                    return;
                }
            }
            if (RotaQueue.Add(_rotaJobs, new RotaJob { Place = place, Kind = kind, Test = test, Rung = rung, Stamp = stamp }, KindOf, _rotaStepping))
            {
                RotaBegin();   // a click went before a survey under way
            }
            if (!_rotaWorking)
            {
                _rotaWorking = true;
                RotaBegin();
                StartCoroutine(Guard.Routine(RotaWork()));
            }
        }

        private static readonly Func<RotaJob, int> KindOf = job => job.Kind;

        private void RotaBegin()
        {
            _rotaStage = StageRead;
            _rotaRestarts = _rotaFrames = 0;
            _rotaSpent = _rotaLongest = 0;
        }

        private IEnumerator RotaWork()
        {
            try
            {
                while (RotaSlice())
                {
                    yield return null;
                }
            }
            finally
            {
                _rotaWorking = false;   // however it ends, a fault the guard caught included: the next job starts a coroutine again
            }
        }

        // One frame's share of the first job. False when there is nothing left to do.
        private bool RotaSlice()
        {
            if (!RotaOn || Save == null || _rotaJobs.Count == 0)
            {
                _rotaJobs.Clear();
                return false;
            }
            RotaJob job = _rotaJobs[0];
            bool done;
            _rotaClock.Restart();
            _rotaSliceMs = RotaQueue.SliceMs(job.Kind);
            _rotaStepping = true;
            try
            {
                do
                {
                    done = RotaStep(job);
                }
                while (!done && _rotaClock.Elapsed.TotalMilliseconds < _rotaSliceMs);
            }
            catch (Exception e)
            {
                done = true;
                RotaPlace at = RotaPlaceAt(job.Place);
                if (job.Kind == JobSurvey)
                {
                    SurveyCaught(at, e);   // the overview's own: the page's sheet and its marks are left alone
                }
                else if (_rotaStage == StageWrite || at == null)
                {
                    RotaFault("a rota for " + (at != null ? at.Name : job.Place), e);
                    if (_rotaWriting == job.Place)
                    {
                        RotaRescue(job.Place);
                    }
                }
                else if (_rotaStage == StageRead)
                {
                    RotaUnreadable(at, e);   // the game's figures are read in this stage alone
                }
                else
                {
                    RotaPlannerFailed(at, e);
                }
            }
            _rotaStepping = false;
            double took = _rotaClock.Elapsed.TotalMilliseconds;
            _rotaFrames++;
            _rotaSpent += took;
            _rotaLongest = Math.Max(_rotaLongest, took);
            if (done)
            {
                if (_rotaJobs.Count > 0)
                {
                    _rotaJobs.RemoveAt(0);
                }
                RotaBegin();
                if (job.Kind == JobSurvey)
                {
                    SurveyDone();   // the list is drawn again at most once a second, the kit's face not at all
                }
                else if (job.Kind != JobTell)
                {
                    RealLifeOverhaul.Ui.CompanyLive.Touch();   // the kit's face reads the finished week again, once
                }
                if (_view != null && job.Kind != JobTell && job.Kind != JobSurvey)
                {
                    try
                    {
                        _view.Changed();
                    }
                    catch (Exception e)
                    {
                        Logger?.Error(e);   // the page is written again on its next change; the planner goes on
                    }
                }
            }
            return _rotaJobs.Count > 0;
        }

        // The next piece of a job; true when it is finished. Reading the game and writing to it are one piece each.
        private bool RotaStep(RotaJob job)
        {
            if (job.Kind == JobTell)
            {
                Logger?.Warn("Company test: " + _rotaTestFilled + " rota(s) filled, " + _rotaTestShifts
                             + " shift(s) written; the weeks as they were are kept for 'Test: put every rota back'.");
                Notifications.Show(NotificationType.Info, "reallife_rota_test_filled",
                    new Dictionary<string, string> { { "count", _rotaTestFilled.ToString() }, { "shifts", _rotaTestShifts.ToString() } },
                    9f, null, Guard.Wrap(() => Open(TabRota, null)), true, false);
                Changed();
                return true;
            }
            if (job.Kind == JobSurvey)
            {
                return SurveyStep(job);
            }
            RotaPlace place = RotaPlaceAt(job.Place);
            RotaSheet sheet = _rotaSheet;
            if (place == null || _rotaUnread.Contains(job.Place))
            {
                return true;   // no longer the player's, or unreadable
            }
            switch (_rotaStage)
            {
                case StageRead:
                    if (RotaFresh(place))
                    {
                        sheet.Place = place;
                        _rotaStage = StageWrite;
                        return RotaToFill(job, sheet);
                    }
                    if (RotaFailed(place))
                    {
                        return true;   // it failed as it stands: waits for a change
                    }
                    _rotaSheetGood = false;
                    RotaReadSheet(sheet, place);
                    return false;
                case StageAdvise:
                    _rotaStage = _rotaAdvisor.Step(RotaStepsAtOnce) ? StageRate : StageAdvise;
                    return false;
                case StageRate:
                    RotaRate(sheet, place);
                    return false;
                case StageLadder:
                    if (!_rotaLadder.Step(RotaStepsAtOnce))
                    {
                        return false;
                    }
                    if (RotaGame.Stamp(place, RotaDays(place)) != sheet.Stamp)
                    {
                        return RotaAgain(job, place);   // the business changed while it was worked out
                    }
                    sheet.Late = !sheet.Permit && RotaLate(sheet.Shop.Open);
                    // Just written: the week as it stands. Else the rota for the hours kept, as Fill the rota writes it (BizMan's Fill the gaps fills from it).
                    sheet.Shown = _rotaMade == place.Place && _rotaMadeStamp == sheet.Stamp ? sheet.Now : sheet.Ladder.Fill;
                    _rotaSheetGood = true;
                    RotaCheck(place, sheet);
                    RotaPlansLog(place, sheet, false);
                    SurveyKeep(place, sheet);   // any full ladder is the overview's row too
                    RotaHoldKeep(place, sheet);
                    _rotaStage = StageWrite;
                    return RotaToFill(job, sheet);
                default:
                    if (!RotaFresh(place))
                    {
                        return RotaAgain(job, place);   // never a rota from a reading that is no longer true
                    }
                    if (job.Stamp != 0 && sheet.Stamp != job.Stamp)
                    {
                        return RotaUnwritten(job, place, "it changed after the plan was confirmed, so what was confirmed is no longer the plan");
                    }
                    RotaRung rung = job.Kind == JobFillHours ? RotaRungOf(sheet, job.Rung) : null;
                    if (job.Kind == JobFillHours && rung == null)
                    {
                        return RotaUnwritten(job, place, "the plan is no longer one that can be written");   // one that takes a hire, or no longer there
                    }
                    if (job.Kind == JobManager && !ManagerRotaJudged(job.Place, sheet))
                    {
                        return true;   // a manager's week is written only whole, and only while the rota is theirs: nothing is touched
                    }
                    return RotaWrite(job, place, sheet, rung != null ? rung.Plan : sheet.Ladder.Fill, rung)
                           || RotaUnwritten(job, place, "the plan no longer fits the stations and people there");
            }
        }

        // The game read into a sheet in one piece, and the advice begun on it.
        private void RotaReadSheet(RotaSheet sheet, RotaPlace place)
        {
            _rotaRaise = _rotaRaise ?? RaiseOf;
            int days = RotaDays(place);
            RotaGame.Plan = RotaPlanFor(place.Place, RotaPlanDay());   // the plan in use for the week this rota is for
            try
            {
                RotaGame.Read(sheet, place, _rotaPromotion, _rotaRaise);
            }
            finally
            {
                RotaGame.Plan = null;
            }
            RotaKindsSeen(place.Place, sheet);   // the kinds of station a plan may fill (upstream 1.0.43+)
            RotaGame.ReadDeep(sheet, RotaMarket(place));
            sheet.Stamp = RotaGame.Stamp(place, days);
            sheet.Permit = (days & 2) != 0;
            if (!sheet.Permit)
            {
                RotaAdvisor.LateHours(_rotaBarred);
            }
            _rotaAdvisor.Begin(sheet.Shop, sheet.Problem, _rotaSolver, sheet.Now.At, sheet.Permit ? null : _rotaBarred, sheet.Outlook);
            _rotaStage = StageAdvise;
        }

        private void RotaRate(RotaSheet sheet, RotaPlace place)
        {
            _rotaAdvisor.Grid(sheet.Shop, sheet.Shop.Open, sheet.Problem);
            _rotaSolver.Rate(sheet.Problem, sheet.Now);
            RotaHoldBegin(place, sheet);   // CompanyDirector.RotaHold.cs
            _rotaLadder.Begin(sheet.Shop, sheet.Problem, _rotaSolver, _rotaAdvisor, sheet.Outlook, sheet.Now, sheet.Permit ? null : _rotaBarred,
                RotaModeOf(place.Place), sheet.Ladder);
            _rotaStage = StageLadder;
        }

        private bool RotaToFill(RotaJob job, RotaSheet sheet)
        {
            if (job.Kind == JobShow && job.Test)
            {
                RotaPlansLog(sheet.Place, sheet, true);
            }
            if (job.Kind == JobShow)
            {
                return true;
            }
            if (RotaRefusal(sheet) != null || (job.Kind == JobFillHours && RotaRungOf(sheet, job.Rung) == null))
            {
                string refusal = RotaRefusal(sheet);
                return RotaUnwritten(job, sheet.Place, refusal != null ? "it cannot be filled (" + refusal + ")" : "the plan is no longer one that can be written");
            }
            _rotaStage = StageWrite;
            return false;
        }

        // A fill that ends with nothing written: said in the log, and to the player unless a test or a manager asked for it.
        private bool RotaUnwritten(RotaJob job, RotaPlace place, string why)
        {
            string name = place != null ? place.Name : job.Place;
            Logger?.Info("Company: the rota of " + name + " was not written: " + why + ".");
            if (job.Kind == JobManager)
            {
                ManagerRotaUnwritten(job.Place);
            }
            else if (!job.Test)
            {
                Notify(NotificationType.Warning, "reallife_rota_changed", new Dictionary<string, string> { { "business", name } }, 8f);
            }
            return true;
        }

        // After a fault in the middle of a write: the week kept before it is put back, so nothing half written stays.
        private void RotaRescue(string place)
        {
            _rotaWriting = null;
            try
            {
                RotaPlace at = RotaPlaceAt(place);
                string name = at != null ? at.Name : place;
                if (RotaPutBack(place) >= 0)
                {
                    Notify(NotificationType.Success, "reallife_rota_note_back", new Dictionary<string, string> { { "business", name } }, 7f);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                Logger?.Warn("Company: the week of " + place + " as it was before the planner wrote it could not be put back after the error above.");
            }
        }

        private bool RotaAgain(RotaJob job, RotaPlace place)
        {
            _rotaSheetGood = false;
            _rotaStage = StageRead;
            if (++_rotaRestarts <= RotaRestartsMost)
            {
                return false;
            }
            Logger?.Warn("Company: " + place.Name + " kept changing while its rota was worked out (" + _rotaRestarts + " readings); nothing was written.");
            if (job.Kind == JobManager)
            {
                ManagerRotaUnwritten(job.Place);
            }
            else if (job.Kind != JobShow && !job.Test)
            {
                Notify(NotificationType.Warning, "reallife_rota_changed", new Dictionary<string, string> { { "business", place.Name } }, 8f);
            }
            return true;
        }
    }
}
