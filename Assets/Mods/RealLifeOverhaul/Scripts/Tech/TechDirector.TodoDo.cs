using System;
using System.Globalization;
using RealLifeOverhaul.Sessions;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The to do list's buttons, each through the very method the thing's own page calls: no rule, price or question of its own.</summary>
    public sealed partial class TechDirector
    {
        /// <summary>Carries out a task's button (TodoPress says what each act reads). False when nothing was done: what there is to say about it the act's own method has shown.</summary>
        internal bool DoTodo(TodoPress p)
        {
            if (p == null || _broken || !_firmsOn || Save == null)
            {
                return false;
            }
            _todoOld = true;   // some acts change what only the game knows (a rota, a plan), which no counter tells; before the act, so what it writes again is built once
            return TodoActs(p);
        }

        private bool TodoActs(TodoPress p)
        {
            FirmPlace firm = FirmOf(p.Place);
            string who = TodoWho(p.Pick);
            int id = TodoNumber(p.Pick);
            switch (p.Act)
            {
                case TodoAct.Open:
                    OpenTech(p.Tab, p.Pick);
                    return true;
                case TodoAct.Person:
                    bool applicant = p.Pick != null && p.Pick.StartsWith(RolesApp.ApplicantRow, StringComparison.Ordinal);
                    OpenRoles(applicant ? TabApplicants : TabTeam, p.Pick);
                    return true;
                case TodoAct.NewAd:
                    if (p.Short != null)
                    {
                        OpenAdFor(p.Short);   // filled in for the shortage, saying why
                    }
                    else
                    {
                        OpenAdFor(p.Place, p.Arg);
                    }
                    return true;
                case TodoAct.Applicants:
                    OpenRoles(p.Arg == TodoLines.AdsOnly ? TabJobs : TabApplicants, p.Arg == TodoLines.AdsOnly ? null : p.Pick);
                    return true;
                case TodoAct.Take:
                    return TakeContract(id);
                case TodoAct.Decline:
                    DeclineContract(id);
                    return true;
                case TodoAct.Launch:
                    return Launch(id);
                case TodoAct.GiveRise:
                    return GiveRise(who, p.Arg);
                case TodoAct.RefuseRise:
                    RefuseRise(who);
                    return true;
                case TodoAct.MatchRival:
                    AnswerRival(who, true);
                    return true;
                case TodoAct.LetGo:
                    AnswerRival(who, false);
                    return true;
                case TodoAct.TakeCounter:
                    TakeCounter(id);
                    return true;
                case TodoAct.Desk:
                    return SectorDo(SectorAct.Desk, p.Place, 0);
                case TodoAct.HandSession:
                    return TechBridges.HandSessionNow(p.Place, p.Pick) || NobodyToHand(firm);
                case TodoAct.Register:
                    return Register(p.Place);
                case TodoAct.Internet:
                    return OpenInternet();
                case TodoAct.Rota:
                case TodoAct.Schedule:
                    return OpenRota(firm) || OpenSchedule(firm);   // the rota where it can be opened, else the game's schedule
                case TodoAct.BriefCrew:
                    BriefCrew(p.Place);
                    return true;
                case TodoAct.Bonus:
                    StudioDo(StudioAct.Bonus, p.Place, id, p.Arg);
                    return true;
                case TodoAct.Licence:
                    return RenewLicence();
                default:
                    return false;
            }
        }

        // What the desk's own panel says and opens when no manager is at work to take a session. Refused for anything else, nothing is said: the list shows how it stands.
        private static bool NobodyToHand(FirmPlace firm)
        {
            if (firm != null && !SessionBridges.ManagerAt(firm.File.Place, out _, out _))
            {
                Notifications.Show(NotificationType.Warning, "reallife_session_note_no_manager", Data("business", firm.File.Name), 10f);
                SessionBridges.OpenManagersNow();
            }
            return false;
        }

        // The number at the end of "work:7", "prod:7" and "app:7"; -1 for a pick that has none.
        private static int TodoNumber(string pick)
        {
            int colon = pick != null ? pick.LastIndexOf(':') : -1;
            return colon >= 0 && int.TryParse(pick.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) ? id : -1;
        }

        // The person's id behind "pro:"; the rest is theirs, whatever it holds.
        private static string TodoWho(string pick) => pick != null && pick.StartsWith(RolesApp.TeamRow, StringComparison.Ordinal) ? pick.Substring(RolesApp.TeamRow.Length) : null;
    }
}
