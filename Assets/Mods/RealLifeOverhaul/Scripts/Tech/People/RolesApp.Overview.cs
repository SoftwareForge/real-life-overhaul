using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The Team tab with nothing picked: who is missing and who waits for an answer, read off the Tech app's to do list (RolesOverview) so the two never disagree,
    /// then the team; pay, roles changed together and the managers are pages of their own. Also the order of the team's rows and a person's open question.
    /// </summary>
    public sealed partial class RolesApp
    {
        private const int PagePay = 10, PageMoves = 11, PageManagers = 12;   // _page with nothing picked

        private readonly List<int> _waitDays = new List<int>(64), _teamOrder = new List<int>(64);
        private readonly List<MissingLine> _missing = new List<MissingLine>(8);
        private readonly List<WaitLine> _waits = new List<WaitLine>(4);
        private readonly TeamWaits _teamWaits = new TeamWaits();                // who waits, the box's counts and the table's pins alike
        private readonly List<TodoPerson> _teamPeople = new List<TodoPerson>(64);
        private string _adWanted, _adFor, _adReason;   // a shortage's new ad (WantAd): the place to choose once, the place it is for, and why
        private int _adForRole;                        // ...and its role: the reason stands while both are chosen

        // Who of the whole team waits for an answer (TeamWaits), and the order the rows are written in: they first, by the day they wait for (RolesOverview.Order).
        private void TeamOrder(IReadOnlyList<Person> people)
        {
            while (_teamPeople.Count < people.Count)
            {
                _teamPeople.Add(new TodoPerson());
            }
            _teamPeople.RemoveRange(people.Count, _teamPeople.Count - people.Count);
            for (int i = 0; i < people.Count; i++)
            {
                Seat seat = SeatOf(people[i]);
                TodoPerson m = _teamPeople[i];
                m.File = people[i].File;
                m.Name = people[i].Name;
                m.Main = people[i].MainPoints;
                m.NoDesk = seat == Seat.NoDesk;
                m.NoShift = seat == Seat.NoShift;
            }
            _teamWaits.Read(_director.TeamWorld(), _teamPeople);
            _waitDays.Clear();
            for (int i = 0; i < people.Count; i++)
            {
                _waitDays.Add(_teamWaits.DayOf(people[i].File.Id));
            }
            RolesOverview.Order(_waitDays, _teamOrder);
        }

        // Where everyone shown waits, nothing is pinned: they stand in the order written, and the table does not call itself empty under its pinned rows.
        private void KeepOrdered()
        {
            int pinned = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                pinned += _rows[i].Pinned ? 1 : 0;
            }
            for (int i = 0; pinned > 0 && pinned == _raiseIds.Count && i < _rows.Count; i++)
            {
                _rows[i].Pinned = false;
            }
        }

        private void WriteOverview(InfoBox box, int people, int leaving, int morale)
        {
            box.Title(TechText.T("reallife_roles_team_title"));
            TodoList list = _director.Todo();
            _missing.Clear();
            RolesOverview.Missing(_director.TeamWorld(), list, _missing);   // the list's shortages and the gaps the Firms table shows
            box.Section("reallife_roles_sec_missing");
            for (int i = 0; i < _missing.Count; i++)
            {
                MissingLine m = _missing[i];
                TodoPress press = m.Press;
                box.EntryLink(m.Who, TechText.Say(m.State), TechText.Say(m.For), m.Tone, () => OverviewPress(press));
            }
            if (_missing.Count == 0)
            {
                box.Note(TechText.T("reallife_roles_missing_none"));
            }
            _waits.Clear();
            RolesOverview.Waiting(_teamWaits.Rows, _waits);   // the whole team, as the table pins it (TeamOrder)
            box.Section("reallife_roles_sec_waiting");
            for (int i = 0; i < _waits.Count; i++)
            {
                WaitLine w = _waits[i];
                TodoPress press = w.Press;
                box.EntryLink(TechText.T(w.Key), w.Count.ToString(), null, w.Tone, () => OverviewPress(press));
            }
            if (_waits.Count == 0)
            {
                box.Note(TechText.T("reallife_roles_waiting_none"));
            }
            else
            {
                box.Note(TechText.T("reallife_roles_badge_about"));   // what the number on the phone's app is, and where each is answered
            }
            box.Section("reallife_roles_sec_team");
            box.Row("reallife_roles_sum_people", people.ToString());
            box.Row("reallife_roles_sum_morale", people > 0 ? TechText.Mille(morale / people) : "-");
            box.Row("reallife_roles_sum_leaving", leaving.ToString());
            box.Note(TechText.T("reallife_roles_team_about"));
            // one a row: the box's foot sets them two to a line
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_switches", () => Page(PagePay));
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_roles", () => Page(PageMoves));
            if (_director.ManagersOn)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_managers", () => Page(PageManagers));
            }
        }

        // Pay, roles changed together or the managers: today's parts of the Team tab, each alone with a way back. False on the overview.
        private bool WriteTeamPage(InfoBox box)
        {
            if (_page != PagePay && _page != PageMoves && _page != PageManagers)
            {
                return false;
            }
            box.Title(TechText.T("reallife_roles_team_title"));
            switch (_page)
            {
                case PagePay: WriteSwitches(box); break;   // the raise for many is on the ticks (Marks.cs)
                case PageMoves: WriteMoveRoles(box); break;   // Moves.cs
                case PageManagers: WriteManagers(box); break;
            }
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_back", () => Page(0));
            Meta.Guide.Point(box, PeopleGuide);
            return true;
        }

        // A line of the overview pressed: the new ad for a shortage, the applicants or ads of help under way, or the first person waiting. Within the app.
        private void OverviewPress(TodoPress p)
        {
            switch (p.Act)
            {
                case TodoAct.NewAd:
                    if (_director.WantAdFor(p.Short))
                    {
                        Go(TechDirector.TabJobs, NewAdRow);
                    }
                    break;
                case TodoAct.Applicants:
                    Go(p.Arg == TodoLines.AdsOnly ? TechDirector.TabJobs : TechDirector.TabApplicants, null);
                    break;
                default:
                    Go(TechDirector.TabTeam, p.Pick);
                    break;
            }
        }

        private void Go(int tab, string pick)
        {
            _tab = tab;
            _picked = pick;
            _page = 0;
            Refresh();
        }

        // A person's page: a rival's offer or a raise asked, with the buttons that answer it, in a card of its own on top.
        private void WriteWaits(InfoBox box, Person person, int day, bool offer)
        {
            Profile p = person.File;
            if (!offer && p.RaiseAsk <= 0)
            {
                return;
            }
            Transform card = box.Section("reallife_roles_file_sec_waits");
            string key = p.Id;
            if (offer)
            {
                box.Line(TechText.Fill("reallife_roles_file_offer", "rival", p.PoachBy, "percent", TechText.Bp(p.PoachBp), "day", p.PoachDay.ToString()));
                Transform answer = box.ButtonRow(card);
                InfoBox.Button(answer, InfoBox.Positive, "reallife_roles_button_match", () => Do(() => _director.AnswerRival(key, true)));
                InfoBox.Button(answer, InfoBox.Negative, "reallife_roles_button_let_them", () => Do(() => _director.AnswerRival(key, false)));
                return;
            }
            int ask = p.RaiseAsk, by = RolesOverview.WaitDay(p, day, false);   // the morning of AskEnd counts it as refused: the day before, as the table and the to do list say
            box.Line(TechText.Fill("reallife_roles_file_asks", "percent", TechText.Bp(ask), "day", (by != RolesOverview.NoDay ? by : p.AskEnd).ToString()));
            Transform answers = box.ButtonRow(card);
            InfoBox.Button(answers, InfoBox.Positive, "reallife_roles_button_give", () => Do(() => _director.GiveRise(key, ask)));
            InfoBox.Button(answers, InfoBox.Negative, "reallife_roles_button_refuse", () => Do(() => _director.RefuseRise(key)));
        }
    }
}
