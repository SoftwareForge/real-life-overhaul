using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Professionals ticked on the Team tab (DataTable.Marks). While any are ticked and nobody is open, the card offers what can
    /// be done to all of them at once: each action says whom it reaches, who is left out and why, and what it costs, and runs the
    /// director's one-person action for each, so the rules stay as they are. It reaches every ticked row, also those a filter
    /// hides now (said). A lay-off and anything that costs money names them first.
    /// </summary>
    public sealed partial class RolesApp
    {
        private const int NamesShown = 10;

        private readonly List<string> _markedIds = new List<string>(64);   // the ticked professionals' file ids, in the list's order
        private readonly List<string> _bulkIds = new List<string>(64), _bulkNames = new List<string>(64);
        private readonly TeamBulkPlan _bulk = new TeamBulkPlan();
        private readonly int[] _riseWhy = new int[3];
        private string _marksNote;   // the last bulk action's result, until the ticks change
        private int _bulkCert;

        private void MarksOn()
        {
            _table.Markable = Markable;
            _table.MarksChanged = () => UiClone.Safe(MarksChanged);
        }

        private bool Markable(string id) => _tab == TechDirector.TabTeam && id != null && id.StartsWith(TeamRow, StringComparison.Ordinal);

        private void MarksChanged()
        {
            _marksNote = null;
            if (_picked != null && _table.Marked > 0)
            {
                _picked = null;   // the card speaks of the ticked ones now
                _table.ClearSelection();
            }
            Refresh();
        }

        // How many of the rows written now are ticked; their file ids in _markedIds.
        private int MarkedPeople()
        {
            _markedIds.Clear();
            for (int i = 0; _table != null && _table.Marked > 0 && i < _rows.Count; i++)
            {
                string id = _rows[i].Id;
                if (Markable(id) && _table.IsMarked(id))
                {
                    _markedIds.Add(id.Substring(TeamRow.Length));
                }
            }
            return _markedIds.Count;
        }

        private void WriteTeamMarks(InfoBox box, int day, int year)
        {
            int hidden = 0;
            for (int i = 0; i < _markedIds.Count; i++)
            {
                hidden += _table.Shows(TeamRow + _markedIds[i]) ? 0 : 1;
            }
            box.Title(TechText.T("reallife_roles_marks_title", "count", _markedIds.Count.ToString()));
            if (hidden > 0)
            {
                box.Note(TechText.T("reallife_roles_marks_hidden", "count", hidden.ToString()));
            }
            if (_marksNote != null)
            {
                box.Line(_marksNote, CellTone.Green);
            }
            WriteBulkRise(box);
            WriteBulkGoing(box);
            WriteBulk(box, TeamBulk.CourseA, day, year);
            WriteBulk(box, TeamBulk.CourseB, day, year);
            WriteBulk(box, TeamBulk.Wish, day, year);
            WriteBulk(box, TeamBulk.Promote, day, year);
            WriteBulk(box, TeamBulk.Exam, day, year);
            WriteBulk(box, TeamBulk.Clause, day, year);
            WriteBulk(box, TeamBulk.LayOff, day, year);
            Transform buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_co_marks_all", () => _table.MarkShown());
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_co_marks_clear", () => _table.ClearMarks());
            box.Note(TechText.T("reallife_co_marks_how"));
        }

        // The rise, as the Pay page had it for everyone shown: 3 to 20%, what it adds a month, who rose lately or is leaving.
        private void WriteBulkRise(InfoBox box)
        {
            int bp = BulkRaiseRules.Bp(_raiseAt), month = GameCalendar.MonthDays;
            BulkRaiseRules.Plan plan = _director.PlanRaises(_markedIds, bp);
            box.Section("reallife_roles_bulk_sec_rise");
            if (box.HasSelector)
            {
                box.Selector(BulkRaiseRules.Percents.Length, BulkRaiseRules.At(_raiseAt), i => TechText.Bp(BulkRaiseRules.Bp(i)), i =>
                {
                    _raiseAt = i;
                    Refresh();
                });
            }
            box.Line(TechText.Fill("reallife_roles_bulk_reach_month", "count", plan.Raised.ToString(), "cost", TechText.Cents(plan.ExtraMonthly(month))));
            _riseWhy[0] = plan.Rested;
            _riseWhy[1] = plan.Leaving;
            _riseWhy[2] = _markedIds.Count - plan.Shown + plan.Capped;
            string left = LeftWords(null, _riseWhy);
            if (left != null)
            {
                box.Note(left);
            }
            if (plan.Any)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_roles_bulk_do", () => AskBulk(TeamBulk.Rise, bp, _director.PlanRaises(_markedIds, bp).ExtraMonthly(month)));
            }
        }

        // Up to the going rate: each one paid under it raised to it at once, though they rose lately; it counts as a raise.
        private void WriteBulkGoing(InfoBox box)
        {
            int month = GameCalendar.MonthDays;
            BulkRaiseRules.Plan plan = _director.ToGoing(_markedIds, false);
            box.Section("reallife_roles_bulk_sec_going");
            box.Line(TechText.Fill("reallife_roles_bulk_reach_month", "count", plan.Raised.ToString(), "cost", TechText.Cents(plan.ExtraMonthly(month))));
            var parts = new List<string>(2);
            Reason(parts, "reallife_roles_bulk_why_leaving", plan.Leaving);
            Reason(parts, "reallife_roles_bulk_why_at_going", _markedIds.Count - plan.Shown + plan.Capped);
            if (parts.Count > 0)
            {
                box.Note(TechText.T("reallife_roles_bulk_left", "list", string.Join(", ", parts)));
            }
            box.Note(TechText.T("reallife_roles_bulk_going_note"));
            if (plan.Any)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_roles_bulk_do", () => AskBulk(TeamBulk.Going, 0, _director.ToGoing(_markedIds, false).ExtraMonthly(month)));
            }
        }

        private void WriteBulk(InfoBox box, TeamBulk act, int day, int year)
        {
            box.Section(SectionKey(act));
            int cert = TalentCatalogue.Clamp(_bulkCert, 0, TalentCatalogue.CertCount - 1);
            if (act == TeamBulk.Exam && box.HasSelector)
            {
                box.Selector(TalentCatalogue.CertCount, cert, TechText.Cert, i =>
                {
                    _bulkCert = i;
                    _marksNote = null;
                    Refresh();
                });
            }
            PlanBulk(act, day, year, cert);
            string count = _bulk.Reached.ToString();
            box.Line(act == TeamBulk.Wish ? TechText.T("reallife_roles_bulk_reach_free", "count", count)
                : act == TeamBulk.LayOff ? TechText.Fill("reallife_roles_bulk_reach_severance", "count", count, "cost", TechText.Cents(_bulk.Cost))
                : act == TeamBulk.Promote || act == TeamBulk.Clause ? TechText.Fill("reallife_roles_bulk_reach_month", "count", count, "cost", TechText.Cents(_bulk.Cost))
                : TechText.Fill("reallife_roles_bulk_reach", "count", count, "cost", TechText.Cents(_bulk.Cost)));
            string left = LeftWords(_bulk, null);
            if (left != null)
            {
                box.Note(left);
            }
            if (_bulk.Reached > 0)
            {
                long cost = _bulk.Cost;
                InfoBox.Button(box.ButtonRow(), act == TeamBulk.LayOff ? InfoBox.Negative : InfoBox.Positive, act == TeamBulk.LayOff ? "reallife_roles_bulk_do_layoff" : "reallife_roles_bulk_do",
                    () => AskBulk(act, cert, cost));
            }
        }

        // Whom an action reaches (in _bulkIds, their names in _bulkNames), who is left out and why, the hidden ones, and the cost in cents.
        private void PlanBulk(TeamBulk act, int day, int year, int cert)
        {
            _bulk.Clear();
            _bulkIds.Clear();
            _bulkNames.Clear();
            int month = GameCalendar.MonthDays, seed = _director.TalentSeed;
            for (int i = 0; i < _markedIds.Count; i++)
            {
                Person person = _director.PersonOf(_markedIds[i]);
                TeamBulkWhy why = person == null ? TeamBulkWhy.Gone : TeamBulkRules.Why(act, person.File, day, year, person.MainPoints, cert, seed);
                long cost = why == TeamBulkWhy.None ? CostOf(act, person, cert, month, day, year) : 0;
                _bulk.Add(why == TeamBulkWhy.None, why, cost, !_table.Shows(TeamRow + _markedIds[i]));
                if (why == TeamBulkWhy.None)
                {
                    _bulkIds.Add(_markedIds[i]);
                    _bulkNames.Add(person.Name);
                }
            }
        }

        // Cents: a course's or an exam's fee now; a promotion's or a clause's extra pay a month; a lay-off's severance (paid when they go, as the Contract page says).
        private static long CostOf(TeamBulk act, Person person, int cert, int month, int day, int year)
        {
            Profile p = person.File;
            switch (act)
            {
                case TeamBulk.CourseA:
                case TeamBulk.CourseB:
                    return (long)Prices.At(TalentRules.CourseFee(p.Slot(act == TeamBulk.CourseA ? 0 : 1) / 1000)) * TechBridges.CourseShare() / 10000 * 100;
                case TeamBulk.Exam:
                    return (long)Prices.At(TalentCatalogue.Certs[cert].Fee) * 100;
                case TeamBulk.Promote:
                case TeamBulk.Clause:
                    PayOf(person, out int paid, out int going);
                    int bp = act == TeamBulk.Promote ? TalentCatalogue.PromotePayBp : TalentCatalogue.NonCompeteBp;
                    return RivalMatchRules.Monthly((long)paid * bp / 10000, month);
                case TeamBulk.LayOff:
                    return TalentRules.Severance(p, day, year, p.GameWage * TalentCatalogue.WeekHours, LeaveKind.LaidOff);
                default:
                    return 0;
            }
        }

        // The question a lay-off or anything that costs money asks first, naming them; then the action for each, as one press.
        private void AskBulk(TeamBulk act, int arg, long cost)
        {
            int day = SaveGameManager.Current != null ? SaveGameManager.Current.Day : 0;
            if (act == TeamBulk.Rise)
            {
                PlanBulk(TeamBulk.Rise, day, GameCalendar.DaysPerYear, -1);
                KeepRaised(arg);   // the card's plan also leaves out those at the cap
            }
            else if (act == TeamBulk.Going)
            {
                PlanBulk(TeamBulk.Going, day, GameCalendar.DaysPerYear, -1);
                KeepBelowGoing();
            }
            else
            {
                PlanBulk(act, day, GameCalendar.DaysPerYear, arg);
            }
            var ids = new List<string>(_bulkIds);
            if (ids.Count == 0)
            {
                return;
            }
            if (act == TeamBulk.Wish)
            {
                Do(() => RunBulk(act, ids, arg));
                return;
            }
            string names = TeamBulkRules.Names(_bulkNames, NamesShown, TechText.T("reallife_roles_bulk_and"), TechText.T("reallife_roles_bulk_more"));
            string title = TechText.Fill("reallife_roles_bulk_confirm_title", "action", TechText.T(SectionKey(act)), "count", ids.Count.ToString());
            string body = TechText.Fill("reallife_roles_bulk_confirm_body_cost", "names", names, "cost", TechText.Cents(cost));
            GameConfirm.Show(title, body, () => UiClone.Safe(() => Do(() => RunBulk(act, ids, arg))), null, null, null, true, act == TeamBulk.LayOff);
        }

        // Only those a rise of bp would raise: the rest stand at the cap of WageRules, as the card's plan leaves them out.
        private void KeepRaised(int bp)
        {
            for (int i = _bulkIds.Count - 1; i >= 0; i--)
            {
                Person person = _director.PersonOf(_bulkIds[i]);
                if (person == null || !TechDirector.RaiseReaches(person, bp))
                {
                    _bulkIds.RemoveAt(i);
                    _bulkNames.RemoveAt(i);
                }
            }
        }

        // Only those raising to the going rate would raise: under it, and not at the cap.
        private void KeepBelowGoing()
        {
            for (int i = _bulkIds.Count - 1; i >= 0; i--)
            {
                Person person = _director.PersonOf(_bulkIds[i]);
                if (person == null || !TechDirector.GoingReaches(person))
                {
                    _bulkIds.RemoveAt(i);
                    _bulkNames.RemoveAt(i);
                }
            }
        }

        // The director's one-person action for each; one refused (no money left, the rule) is counted with those left out, and once the money is
        // short the rest are not asked (each would say so again).
        private void RunBulk(TeamBulk act, List<string> ids, int arg)
        {
            var done = new TeamBulkPlan();
            if (act == TeamBulk.Rise || act == TeamBulk.Going)
            {
                BulkRaiseRules.Plan raised = act == TeamBulk.Going ? _director.ToGoing(ids, true) : _director.GiveRaises(ids, BulkRaiseRules.Bp(_raiseAt));
                for (int i = 0; i < ids.Count; i++)
                {
                    done.Add(i < raised.Raised, i < raised.Raised ? TeamBulkWhy.None : TeamBulkWhy.Refused, 0, false);
                }
            }
            else
            {
                TeamBulkRules.Run(ids, TeamBulkRules.Money(act), id => RunOne(act, id, arg), done);
            }
            _marksNote = TechText.Fill("reallife_roles_bulk_done", "done", done.Reached.ToString(), "left", (_markedIds.Count - done.Reached).ToString());
        }

        private bool RunOne(TeamBulk act, string id, int arg)
        {
            Person person = _director.PersonOf(id);
            if (person == null)
            {
                return false;
            }
            switch (act)
            {
                case TeamBulk.CourseA: return _director.Course(id, 0);
                case TeamBulk.CourseB: return _director.Course(id, 1);
                case TeamBulk.Promote: return _director.Promote(id);
                case TeamBulk.Exam: return _director.Exam(id, arg);
                case TeamBulk.LayOff: return _director.LetGo(id, false);
                case TeamBulk.Clause:
                    _director.AddClause(id);
                    return person.File.NonCompete;
                case TeamBulk.Wish:
                    int to = TeamBulkRules.Target(person.File, _director.TalentSeed);
                    _director.SetWork(id, to);
                    return person.File.Work == to;
                default:
                    return false;
            }
        }

        // "Left out: 4 rose lately, 1 leaving", from a plan's reasons or the rise's three (rested, leaving, other); null for nobody.
        private static string LeftWords(TeamBulkPlan plan, int[] rise)
        {
            var parts = new List<string>(4);
            if (rise != null)
            {
                Reason(parts, "reallife_roles_bulk_why_rested", rise[0]);
                Reason(parts, "reallife_roles_bulk_why_leaving", rise[1]);
                Reason(parts, "reallife_roles_bulk_why_capped", rise[2]);
            }
            else
            {
                Reason(parts, "reallife_roles_bulk_why_rested", plan.Reason(TeamBulkWhy.Rested));
                Reason(parts, "reallife_roles_bulk_why_leaving", plan.Reason(TeamBulkWhy.Leaving));
                Reason(parts, "reallife_roles_bulk_why_course", plan.Reason(TeamBulkWhy.OnCourse));
                Reason(parts, "reallife_roles_bulk_why_nopromo", plan.Reason(TeamBulkWhy.NoPromotion));
                Reason(parts, "reallife_roles_bulk_why_noexam", plan.Reason(TeamBulkWhy.NoExam));
                Reason(parts, "reallife_roles_bulk_why_clause", plan.Reason(TeamBulkWhy.HasClause));
                Reason(parts, "reallife_roles_bulk_why_wished", plan.Reason(TeamBulkWhy.AlreadyWished));
                Reason(parts, "reallife_roles_bulk_why_gone", plan.Reason(TeamBulkWhy.Gone));
            }
            return parts.Count == 0 ? null : TechText.T("reallife_roles_bulk_left", "list", string.Join(", ", parts));
        }

        private static void Reason(List<string> parts, string key, int count)
        {
            if (count > 0)
            {
                parts.Add(TechText.T(key, "count", count.ToString()));
            }
        }

        private static string SectionKey(TeamBulk act)
        {
            switch (act)
            {
                case TeamBulk.Rise: return "reallife_roles_bulk_sec_rise";
                case TeamBulk.Going: return "reallife_roles_bulk_sec_going";
                case TeamBulk.CourseA: return "reallife_roles_bulk_sec_course_a";
                case TeamBulk.CourseB: return "reallife_roles_bulk_sec_course_b";
                case TeamBulk.Wish: return "reallife_roles_bulk_sec_wish";
                case TeamBulk.Promote: return "reallife_roles_bulk_sec_promote";
                case TeamBulk.Exam: return "reallife_roles_bulk_sec_exam";
                case TeamBulk.Clause: return "reallife_roles_bulk_sec_clause";
                default: return "reallife_roles_bulk_sec_layoff";
            }
        }
    }
}
