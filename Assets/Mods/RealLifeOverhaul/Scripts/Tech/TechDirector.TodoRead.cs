using System;
using RealLifeOverhaul.Sessions;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The save read for one build of the to do list: every field of TodoWorld and TodoPlace from the reader the rest of the app uses for it. No rule runs here, but what the
    /// readers keep is brought up to date as opening the app does: the crews, the data centres as they stand (ReadInfra), the managers' names. A part that fails is left as TodoWorld
    /// starts it and named in the log once, a firm that fails is left out.
    /// </summary>
    public sealed partial class TechDirector
    {
        private TodoWorld TodoRead()
        {
            var w = new TodoWorld
            {
                Day = Save.Day, Year = GameCalendar.DaysPerYear, Firms = _firmsFile, Studio = Studio, Sector = Sector, Hiring = Hiring, Venture = Ventures, Exits = Exits, Terms = Terms,
                Desks = TechBridges.DesksNow(), Format = new TechApp.StudioWords(), Rate = TechText.Rate,
                AgreeBp = RivalMatchRules.Limit(Settings.EconomyCompanyAgreeUpTo, Economy.CompanyCatalogue.AgreeUpToMost) * 100,
                PayrollFull = _talent != null && _talent.PayrollCount() >= TalentStore.PayrollMost
            };
            TodoPart("data centres", () => ReadTodoCentres(w));
            TodoPart("people", () => ReadTodoPeople(w));
            TodoPart("yesterday's work", KeepCrews);
            for (int i = 0; i < _firms.Count; i++)
            {
                FirmPlace firm = _firms[i];
                TodoPart("the firm " + firm.File.Name + " (" + firm.File.Place + ")", () => w.Places.Add(TodoPlaceOf(firm)));
            }
            TodoPart("desks and shifts", () => ReadTodoSeats(w));
            TechBridges.SessionsWaitingNow(w.Sessions);
            return w;
        }

        private void TodoPart(string part, Action read)
        {
            try
            {
                read();
            }
            catch (Exception e)
            {
                TodoFault(part, e);
            }
        }

        private void ReadTodoCentres(TodoWorld w)
        {
            if (_infra == null)
            {
                return;
            }
            if (_infra.Centres.Count > 0)
            {
                ReadInfra();   // their power, internet and technicians as they are now
            }
            w.Infra = Infra;
            w.LicenceCents = InfraRules.Licence(BuyScale);
            w.OwedWords = TechText.Cents(_infra.Owed);
            for (int i = 0; i < _infra.Centres.Count; i++)
            {
                w.Mbps[_infra.Centres[i].Place] = TechBridges.CentreMbps(TalentGame.Find(_infra.Centres[i].Place));
            }
        }

        private void ReadTodoPeople(TodoWorld w)
        {
            for (int i = 0; i < _people.Count; i++)
            {
                Person person = _people[i];
                w.People.Add(new TodoPerson { File = person.File, Name = person.Name, Main = person.MainPoints });
            }
        }

        // Only those at the firms listed: each business's week and workstations are gone through once.
        private void ReadTodoSeats(TodoWorld w)
        {
            RolesApp seats = _rolesView ?? (_todoSeats ??= new RolesApp(this));
            bool anew = true;
            for (int i = 0; i < w.People.Count; i++)
            {
                if (w.At(w.People[i].File.Place) == null)
                {
                    continue;
                }
                seats.SeatFlags(_people[i], anew, out w.People[i].NoDesk, out w.People[i].NoShift);
                anew = false;
            }
        }

        // The firms are read again as a save loads and after a move, their people's work not before the next morning: without it a firm would look as if nobody worked there.
        // Crews() writes FirmPlace.Crew from the people's files and yesterday's hours: the state that opening the app makes (TechOpened), never saved.
        private void KeepCrews()
        {
            for (int i = 0; i < _firms.Count; i++)
            {
                if (_firms[i].Crew.Seats == 0 && TeamAt(_firms[i].File.Place).People > 0)
                {
                    Crews();
                    return;
                }
            }
        }

        private TodoPlace TodoPlaceOf(FirmPlace firm)
        {
            string place = firm.File.Place;
            int day = Save.Day;
            SectorPlace s = SectorPlaceOf(firm) ?? PlainPlace(firm);
            var p = new TodoPlace
            {
                Firm = s, File = firm.File, Post = ManagerOf(place), StudioPoints = _studioPoints.TryGetValue(place, out long points) ? points : -1, StudioTickets = StudioTicketsAt(place),
                Ask = new ForecastAsk
                {
                    File = firm.File, Firms = _firmsFile, Crew = FullCrew(firm), Day = day, Builders = s.Team.Builders + s.Team.Ml, Designers = s.Team.Designers, Sector = _sectorOn
                }
            };
            p.Forecast = FirmForecast.Run(p.Ask);
            FirmFacts facts = FactsOf(firm, -1);
            p.OwnWorked = firm.OwnPoints > 0;
            p.OwnIdle = TodoPlace.OwnerIdle(facts);
            p.OwnIdleWords = p.OwnIdle != Idle.None ? TechText.IdleLine(p.OwnIdle, facts, false) : null;
            ReadTodoManager(p);
            TechShort.Of(s, _sectorOn, p.Forecast, Hiring, p.Post, p.Post != null && p.ManagerAway == null, day, p.Short, p.Ask.Crew);
            p.DeskManager = SessionBridges.ManagerAt(place, out string desk, out _) ? desk : null;
            p.Bake = BakeFor(place);
            Cap cap = _ventureOn ? _venture.CapOf(place) : null;
            p.VcMeets = cap != null && cap.RaiseUntil > 0 && day <= cap.RaiseUntil && NextVc(cap, day) >= 0;
            p.HandRefusal = HandRefusalAt(place, day);
            return p;
        }

        // The post's own name is the session's and empty until the manager has run the firm once: the list names them before that.
        private void ReadTodoManager(TodoPlace p)
        {
            if (p.Post == null)
            {
                return;
            }
            Person boss = PersonOf(p.Post.Id);
            if (boss != null && !string.IsNullOrEmpty(boss.Name))
            {
                p.Post.Name = boss.Name;
            }
            else if (string.IsNullOrEmpty(p.Post.Name))
            {
                p.Post.Name = TechText.T("reallife_tech_mgr_someone");
            }
            p.ManagerName = p.Post.Name;
            if (ManagerNameAt(p.Place) == null)
            {
                bool there = boss != null && boss.File.Place == p.Place;
                p.ManagerAway = there && boss.File.NoticeEnd != 0 ? TodoPeople.AwayNotice : there && boss.File.Sick ? TodoPeople.AwaySick : TodoPeople.AwayGone;
            }
        }

        // Why the business could not be handed over now, asked only where a contract that has ended or an agreed sale waits for it.
        private string HandRefusalAt(string place, int day)
        {
            TermDeal deal = _ventureOn && _terms != null ? _terms.BossOf(place) : null;
            if (deal != null && !deal.Open)
            {
                return ExitBridges.WhyNotHand(place) ?? (ExitBridges.HandOverReady != null && ExitBridges.HandOverReady(place) ? null : SaleTermRules.WhyBoss);
            }
            FirmExit exit = Exits?.Exit(place, false);
            return exit != null && ExitRules.Check(exit, day) == ExitRules.AgreedState.Standing ? ExitBridges.WhyNotHand(place) : null;
        }

        // What the list reads of a firm while the sector's rules are off: the rest of SectorPlace is the sector's.
        private SectorPlace PlainPlace(FirmPlace firm)
        {
            string place = firm.File.Place;
            var s = new SectorPlace { Place = place, Name = firm.File.Name, Kind = firm.File.Kind, Crew = firm.Crew, Team = TeamAt(place) };
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                if (p.Place != place || p.Stage >= 2 || StudioRuns(firm.File.K) && p.K == ProductKind.Game)
                {
                    continue;   // a running studio's players are its tickets' business, by rules of its own
                }
                s.Customers += SectorRules.Have(p);
                s.SupportNeeded += FirmsRules.SupportNeeded(p);
            }
            FirmFacts facts = FactsOf(firm, -1);
            Idle idle = FirmsRules.Why(facts, false);
            s.Idle = (int)idle;
            s.IdleWords = idle != Idle.None ? TechText.IdleLine(idle, facts, false) : null;
            return s;
        }

        // What the forecast reads of the people there (ForecastAsk.Crew), as Crews() counts it but at a whole working day each: after a weekend yesterday's hours are none.
        private Crew FullCrew(FirmPlace firm)
        {
            var c = new Crew();
            TechBridges.TeamWeekAt(firm.File.Place, Save.Day, out int week, out _);
            int seniors = 0;
            long faults = 0;
            const int hours = TalentCatalogue.DayHours;
            for (int i = 0; i < _people.Count; i++)
            {
                Profile p = _people[i].File;
                if (p.Place != firm.File.Place)
                {
                    continue;
                }
                int main = _people[i].MainPoints;
                int points = MeetingRules.Points(TalentRules.Output(p, main, Save.Day) * FirmsCatalogue.PointsPerDay / 1000, week);
                FirmsRules.Join(ref c, p.Def, points, hours, p.Level >= TalentCatalogue.Senior, TalentRules.Faults(p, main), ref seniors, ref faults);
            }
            c.SeniorShare = c.Engineering > 0 ? seniors * 1000 / c.Engineering : 0;
            c.Faults = c.Engineering > 0 ? (int)(faults / c.Engineering) : 150;
            return c;
        }
    }
}
