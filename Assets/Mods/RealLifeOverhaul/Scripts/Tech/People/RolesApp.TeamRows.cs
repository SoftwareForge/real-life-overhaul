using System.Globalization;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Team table's rows: both skills, the pay against the going rate, the most urgent need with a count of the rest, and the filter panel's switches.</summary>
    public sealed partial class RolesApp
    {
        private const int StateChars = 34;   // the state cell's room, a Chinese character counted twice (TeamStateRules.Text)

        /// <summary>The Team table: with the game's filter panel where the frame has it, else the old drop-down of states.</summary>
        private TableSpec TeamSpec => _shell != null && _shell.FilterPanel != null ? RolesColumns.Team : RolesColumns.TeamWithoutPanel;

        private TableRow WriteTeamRow(Person person, TableFilter businesses, int day, int year, bool waits)
        {
            Profile p = person.File;
            TableRow row = Row(TeamRow + p.Id);
            row.Set(0, person.Name);
            row.Set(1, TechText.Role(p.Role) + ", " + TechText.Level(p.Level), p.Level);
            row.Set(2, TechText.Percent(person.MainPoints), person.MainPoints);
            row.Set(3, TechText.Score(p.A), p.A);
            row.Set(4, TechText.Score(p.B), p.B);
            PayOf(person, out int paid, out int going);
            TeamFlag flags = FlagsOf(person, day, year, paid, going);
            int under = going > 0 ? (int)((long)(paid - going) * 100 / going) : 0;
            row.Set(5, going > 0 ? (under > 0 ? "+" : string.Empty) + under.ToString(CultureInfo.InvariantCulture) + "%" : "-", going > 0 ? under : double.NaN,
                (flags & TeamFlag.Underpaid) != 0 ? TableRow.Yellow : TableRow.Plain);
            row.Set(6, TechText.Mille(p.Morale), p.Morale, p.Morale < 400 ? TableRow.Red : p.Morale < 550 ? TableRow.Yellow : TableRow.Plain);
            TeamFlag top = TeamStateRules.Top(flags);
            row.Set(7, TeamStateRules.Text(StateWords(person, top, day, paid, going), TeamStateRules.Rest(flags), StateChars),
                TeamStateRules.Attention(flags) ? TableRow.Yellow : TableRow.Plain);
            row.Flags = (ulong)flags;
            row.Kind = KindOf(businesses, person.Business);
            row.Kind2 = waits ? RolesColumns.Waiting : p.NoticeEnd > 0 ? RolesColumns.Leaving : p.OnCourse(day) ? RolesColumns.Learning : RolesColumns.Settled;
            row.Pinned = waits;   // on top whatever the order; the table filters pinned rows too (TableSpec.PinsFollowFilters)
            return row;
        }

        // What the game pays them and the going rate, both at the city's prices for one of the game's (as the File page names them).
        private static void PayOf(Person person, out int paid, out int going)
        {
            Profile p = person.File;
            paid = person.Game != null ? TalentGame.PaidCents(person.Game) : p.GameWage;
            going = person.Game != null ? PaidWage.Cents(p.Going, Prices.Level, 0) : p.Going;
        }

        private TeamFlag FlagsOf(Person person, int day, int year, int paid, int going)
        {
            Profile p = person.File;
            TeamFlag f = TeamFlag.None;
            f |= TalentRules.OfferOpen(p, day) ? TeamFlag.Offer : 0;
            f |= p.NoticeEnd > 0 ? TeamFlag.Leaving : 0;
            f |= p.RaiseAsk > 0 ? TeamFlag.Asks : 0;
            f |= TalentRules.CanPromote(p, day, year, person.MainPoints) ? TeamFlag.Promote : 0;
            f |= p.Sick ? TeamFlag.Sick : 0;
            Seat seat = SeatOf(person);
            f |= seat == Seat.NoDesk ? TeamFlag.NoDesk : seat == Seat.NoShift ? TeamFlag.NoShift : 0;
            f |= FirmManagerRules.WearingThin(p.Burnout, FirmManagerCatalogue.SeesThroughAt) ? TeamFlag.Worn : 0;
            f |= !TalentRules.Content(p, _director.TalentSeed) ? TeamFlag.Wish : 0;
            f |= TeamStateRules.Underpaid(paid, going) ? TeamFlag.Underpaid : 0;
            bool learning = p.OnCourse(day);
            f |= learning ? TeamFlag.Course : TeamFlag.CanCourse;
            f |= !learning && CanSitExam(p) ? TeamFlag.CanExam : 0;
            f |= TalentRules.CanRise(p, day) ? TeamFlag.CanRise : 0;
            f |= p.Work == (int)Arrangement.Remote ? TeamFlag.Remote : p.Work == (int)Arrangement.Hybrid ? TeamFlag.Hybrid : TeamFlag.OnSite;
            return f;
        }

        // A certificate they lack whose exam they have a chance at, as the Career page offers it.
        private static bool CanSitExam(Profile p)
        {
            for (int c = 0; c < TalentCatalogue.CertCount; c++)
            {
                if (!p.Has(c) && p.ScoreOf(TalentCatalogue.Certs[c].Skill) >= 0 && TalentRules.ExamChance(p, c) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private string StateWords(Person person, TeamFlag top, int day, int paid, int going)
        {
            Profile p = person.File;
            switch (top)
            {
                case TeamFlag.Offer: return TechText.T("reallife_roles_state_offer_day", "day", p.PoachDay.ToString());
                case TeamFlag.Leaving: return TechText.T("reallife_roles_state_leaving", "day", p.NoticeEnd.ToString());
                case TeamFlag.Asks:
                    int by = RolesOverview.WaitDay(p, day, false);   // the day the to do list gives it
                    return by != RolesOverview.NoDay ? TechText.Fill("reallife_roles_state_asks_day", "percent", TechText.Bp(p.RaiseAsk), "day", by.ToString())
                        : TechText.T("reallife_roles_state_asks", "percent", TechText.Bp(p.RaiseAsk));
                case TeamFlag.Promote: return TechText.T("reallife_roles_state_promote");
                case TeamFlag.Sick: return TechText.T("reallife_roles_state_sick");
                case TeamFlag.NoDesk: return TechText.T("reallife_roles_state_no_desk");
                case TeamFlag.NoShift: return TechText.T("reallife_roles_state_no_shift");
                case TeamFlag.Worn: return TechText.T("reallife_roles_state_burnout");
                case TeamFlag.Wish: return TechText.T("reallife_roles_state_wish", "work", TechText.Work((int)TalentRules.Wants(p, _director.TalentSeed)));
                case TeamFlag.Underpaid:
                    int under = going > 0 ? (int)((long)(going - paid) * 100 / going) : 0;
                    return TechText.T("reallife_roles_state_underpaid", "percent", TechText.Percent(under));
                case TeamFlag.Course: return TechText.T(p.Exam >= 0 ? "reallife_roles_state_exam" : "reallife_roles_state_course");
                default: return TechText.T("reallife_roles_state_fine");
            }
        }
    }
}
