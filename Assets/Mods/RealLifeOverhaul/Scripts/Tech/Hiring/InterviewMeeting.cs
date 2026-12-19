using System;
using Helpers;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using UI;
using UI.Notification;
using UI.Smartphone;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// An interview in the game's own list window (<see cref="TravelList"/> through a <see cref="SceneDesk"/>; on the RLO
    /// interface the conversation, and the decision card at its end), the player standing still until it is over. Clicks do it all; the director checks once a second that the window is still there.
    /// Compact as the pricing strategy's list, it stands on the full menu's canvas over Open Roles, and Open Roles is there after it: the Applicants tab, the same person picked.
    /// </summary>
    internal sealed class InterviewMeeting
    {
        private const NavigationBlocker Blocker = (NavigationBlocker)7314;   // a value of our own, so nobody else's is ever lifted (each hold of the mod's has a value no other uses: TextBoxChecks)
        private const float InputDelay = 0.4f;   // seconds before a click on a new page counts
        private const int Leave = 10, Close = 11;
        private const string ButtonAsk = "reallife_hire_meet_ask";
        private const string ButtonEnd = "reallife_hire_meet_end";       // short words: the row says what it ends
        private const string ButtonClose = "reallife_hire_meet_close";
        private const float RowHeight = 76f;     // a question's row, its line beside its name
        private const float InfoRoom = 120f;     // what was said, how they took it, and the progress under the headline
        private const float NoteLine = 46f;      // a line of the summary
        private const int NoteChars = 110;       // characters of the summary on one line
        private const float Least = 520f, Margin = 60f;   // the window's least height, and its room from the canvas's edges

        private static readonly string[] TopicKeys =
        {
            "reallife_hire_topic_technical", "reallife_hire_topic_project", "reallife_hire_topic_motive", "reallife_hire_topic_pay", "reallife_hire_topic_team"
        };

        private static readonly string[] TopicDetailKeys =
        {
            "reallife_hire_topic_technical_detail", "reallife_hire_topic_project_detail", "reallife_hire_topic_motive_detail", "reallife_hire_topic_pay_detail",
            "reallife_hire_topic_team_detail"
        };

        private readonly TechDirector _director;
        private readonly SceneDesk _window = new SceneDesk("RealLifeOverhaul Interview", 1250f, RowHeight) { OneLine = true, InfoHeight = InfoRoom };
        private readonly MenuStand _stood = new MenuStand();
        private readonly Action<int> _onPick;
        private readonly Action _onClosed;

        private Applicant _a;
        private Seeker _s;
        private JobAd _ad;
        private PlayerController _held;
        private int _round, _asked;
        private string _heard = string.Empty;
        private bool _over, _leaving;
        private float _shownAt;

        public InterviewMeeting(TechDirector director)
        {
            _director = director;
            _onPick = Picked;
            _onClosed = Closed;
        }

        public bool Active { get; private set; }

        public bool Begin(Applicant a, Seeker s, JobAd ad)
        {
            PlayerController player = PlayerHelper.PlayerController;
            if (Active || player == null || _window.Failed || a == null || s == null)
            {
                return false;
            }
            _a = a;
            _s = s;
            _ad = ad;
            _round = 0;
            _asked = 0;
            _over = false;
            _heard = TechText.T("reallife_hire_meet_opening", "name", s.P.Name);
            Active = true;   // the full menu stays open: the window stands over Open Roles (Open)
            if (!Show())
            {
                Active = false;
                return false;
            }
            _held = player;
            player.ResetNavigation();
            player.SetNavigationBlocker(Blocker);
            return true;
        }

        private string Title => TechText.T("reallife_hire_meet_title", "name", _s.P.Name, "role", TechText.Role(_ad != null ? _ad.Role : _s.P.Role));

        private bool Show()
        {
            SceneList list = _window.Take(this);
            if (list == null)
            {
                return false;
            }
            string progress = TechText.T("reallife_hire_meet_progress", "number", (_round + 1).ToString(), "of", HiringCatalogue.InterviewRounds.ToString());
            list.Begin(Title, _heard + "\n<size=80%>" + progress + "</size>");
            list.Talk(_s.P.Name, TechText.Role(_ad != null ? _ad.Role : _s.P.Role));
            for (int t = 0; t < HiringRules.Topics; t++)
            {
                if ((_asked & (1 << t)) != 0)
                {
                    continue;
                }
                string detail = TechText.T(TopicDetailKeys[t]);
                list.Add(t, TechText.T(TopicKeys[t]), detail, ButtonAsk, true);
            }
            string leave = TechText.T("reallife_hire_meet_leave_detail");
            list.Add(Leave, TechText.T("reallife_hire_meet_leave"), leave, ButtonEnd, true);
            Open(list);
            return true;
        }

        private void Open(SceneList list)
        {
            list.Stand(_stood);
            list.FitHeight(Least, Margin);   // on the canvas it stands on
            list.Open(_onPick, _onClosed);
            list.ScrollToTop();
            list.Locked = true;
            _shownAt = Time.unscaledTime;
        }

        private void Picked(int id)
        {
            try
            {
                if (!Active || Time.unscaledTime - _shownAt < InputDelay)
                {
                    return;
                }
                if (_over || id == Close)
                {
                    Stop(true);
                    return;
                }
                if (id == Leave)
                {
                    ShowSummary();
                    return;
                }
                if (id < 0 || id >= HiringRules.Topics || (_asked & (1 << id)) != 0)
                {
                    return;
                }
                _asked |= 1 << id;
                int moved = HiringRules.Ask(_a, _s, id);
                string mood = moved > 30 ? "reallife_hire_meet_keen" : moved < 0 ? "reallife_hire_meet_cooler" : "reallife_hire_meet_even";
                _heard = Heard(id) + " " + TechText.T(mood, "name", _s.P.Name);
                _round++;
                if (_round >= HiringCatalogue.InterviewRounds)
                {
                    ShowSummary();
                }
                else if (!Show())
                {
                    End();
                }
            }
            catch (Exception e)
            {
                End();
                TechDirector.Logger?.Error(e);
            }
        }

        private string Heard(int topic)
        {
            switch (topic)
            {
                case HiringRules.TopicTechnical:
                    return TechText.Fill(_s.Claim > 5 ? "reallife_hire_meet_heard_skill_less" : "reallife_hire_meet_heard_skill", "name", _s.P.Name,
                        "skill", TechText.Percent(_s.P.Main / 1000), "cv", TechText.Percent(_s.CvMain));
                case HiringRules.TopicProject:
                    return TechText.Fill("reallife_hire_meet_heard_years", "name", _s.P.Name, "years", TechText.Years(_s.P.YearsDays), "a", TechText.Skill(_s.P.Def.SkillA),
                        "score", TechText.Score(_s.P.A));
                case HiringRules.TopicMotive:
                    return TechText.T(_s.Fit >= 650 ? "reallife_hire_meet_heard_fit_good" : _s.Fit >= 400 ? "reallife_hire_meet_heard_fit_fair" : "reallife_hire_meet_heard_fit_poor",
                        "name", _s.P.Name);
                case HiringRules.TopicPay:
                    return TechText.Fill("reallife_hire_meet_heard_ask", "name", _s.P.Name, "ask", TechText.Rate(_s.Ask), "work", TechText.Work(_s.Want));
                default:
                    return TechText.T(_s.Fit >= 700 ? "reallife_hire_meet_heard_team_good" : "reallife_hire_meet_heard_team", "name", _s.P.Name, "b", TechText.Skill(_s.P.Def.SkillB));
            }
        }

        private void ShowSummary()
        {
            SceneList list = _window.Take(this);
            if (list == null)
            {
                End();
                return;
            }
            string body = TechText.Fill("reallife_hire_meet_summary", "name", _s.P.Name, "interest", TechText.Mille(_a.Interest),
                "skill", (_a.Revealed & HiringRules.RevealSkill) != 0 ? TechText.Percent(_s.P.Main / 1000) : TechText.T("reallife_hire_unknown"),
                "ask", (_a.Revealed & HiringRules.RevealAsk) != 0 ? TechText.Rate(_s.Ask) : TechText.T("reallife_hire_unknown"));
            list.Begin(Title, TechText.T("reallife_hire_meet_over"));
            list.Moment(TechText.T("reallife_hire_meet_over"), UiIcon.IdBadge, _s.P.Name);
            int lines = Math.Max(1, (_s.P.Name.Length + body.Length + NoteChars - 1) / NoteChars);
            list.AddNote(_s.P.Name, body, NoteLine * lines - (lines > 1 ? 10f : 0f));
            list.Add(Close, TechText.T("reallife_hire_meet_close"), TechText.T("reallife_hire_meet_close_detail"), ButtonClose, true);
            _over = true;
            Open(list);
            _director.Changed();
        }

        // The player closed the window: the interview ends as they left it.
        private void Closed()
        {
            _stood.PutBack();
            if (Active && !_leaving)
            {
                Free(true);
            }
        }

        // Another of the game's windows took its place: cut short, not held.
        public void Watch()
        {
            if (!Active)
            {
                return;
            }
            if (!_window.OpenFor(this))
            {
                Free(false);
                return;
            }
            // The game's menu closed by its cancel key over the locked window: the window back on the HUD's canvas, and the interview goes on.
            if (_stood.OnMenu && !FullMenu.IsOpen)
            {
                _stood.PutBack();
            }
        }

        /// <summary>Ends an interview the player did not end (the hiring part stopping, a fault): nothing says it was held.</summary>
        public void End()
        {
            Stop(false);
        }

        private void Stop(bool held)
        {
            _leaving = true;
            if (_window.OpenFor(this))
            {
                _window.Close();
            }
            _leaving = false;
            Free(held);
        }

        // Gives the player back; "interviewed" is said only of one the player ended themselves.
        private void Free(bool held)
        {
            bool was = Active;
            Active = false;
            PlayerController player = _held;
            _held = null;
            try
            {
                if (player != null)
                {
                    player.UnsetNavigationBlocker(Blocker);
                }
            }
            catch (Exception e)
            {
                TechDirector.Logger?.Error(e);
            }
            if (!was)
            {
                return;
            }
            _director.Changed();
            if (held)
            {
                Notifications.Show(NotificationType.Info, "reallife_hire_note_interviewed", TechDirector.Data("name", _s != null ? _s.P.Name : "?"), 6f, null, null, false, false);
                if (!FullMenu.IsOpen && _a != null)
                {
                    _director.OpenRoles(TechDirector.TabApplicants, RolesApp.ApplicantRow + _a.Id);   // the next step (an offer, another interview) is there
                }
            }
        }

        public void Dispose()
        {
            End();
            _window.Destroy(e => TechDirector.Logger?.Error(e));
        }
    }
}
