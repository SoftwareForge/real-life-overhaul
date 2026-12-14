using System;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

// The desk sessions that wait, for the to do list of the Tech app: the list over every firm and the hand-over from anywhere (Sessions/SessionDirector.Waiting,
// SessionWaitRules), the bridges to the tech part, and the daily reminder's press. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoSessions()
    {
        TodoSessionsList();
        TodoSessionsHand();
        TodoSessionsDesks();
        TodoSessionsBridges();
        TodoSessionsReminder();
    }

    // The hour's turn and the list ask the same questions in the same order, so the list never names a session the reminder would not count.
    private static void TodoSessionsList()
    {
        string[] asked = { "SessionRules.Due(last, day, def.EveryDays) || SatAt(firm, def)", "Ask(firm, day, hour, false, null, 100)", "Blocked(def, ask) != null",
            "SessionBridges.ManagerAt(firm.Place, " };
        string turn = MethodText(ModSource(@"Sessions\SessionDirector.Day.cs"), "private void HourTurn(int day, int hour)");
        string list = MethodText(ModSource(@"Sessions\SessionDirector.Waiting.cs"), "public bool Waiting(List<SessionWait> into)");
        Check(InOrder(turn, asked) && InOrder(list, asked), "todo sessions list: due, sat at, blocked and the manager are asked as the hour's turn asks them, in its order");
        Check(InOrder(list, "into.Clear();", "if (!Ready)", "return false;", "SessionGame.Firms(_waitFirms, _waitPool);", "SessionRegistry.For(firm.Type, _waitKinds);",
            "SessionWaitRules.Row(", "return true;"),
            "todo sessions list: nothing with sessions off; every firm of the player's with every kind held at its type, the founding steps among them");
        Check(list.Length > 0 && !list.Contains("_firms") && !list.Contains("_kinds") && !list.Contains("_file.Get(") && !list.Contains("HoldByManager"),
            "todo sessions list: it has lists of its own, and neither holds a session nor makes a record");
        string links = ModSource(@"Wiring\Wiring.FoundLinks.cs");
        Check(links.Contains("SessionRegistry.Add(Kind(i));") && links.Contains("Delegable = false") && links.Contains("def.Blocked = ask => Blocked(stage, ask);"),
            "todo sessions list: the founding steps are kinds of the same registry, blocked off their stage and for no manager");
    }

    private static void TodoSessionsHand()
    {
        string hand = MethodText(ModSource(@"Sessions\SessionDirector.Waiting.cs"), "public bool HandOver(string place, string session)");
        Check(InOrder(hand, "Ready ?", "!def.Delegable", "return false;", "!def.HeldAt(firm.Type)", "!SessionBridges.ManagerAt(firm.Place, out string manager, out int skill)",
            "return false;", "_file.Get(firm.Place, def.Id)", "rec.Delegated = true;", "return true;"),
            "todo sessions hand: with sessions off, a kind for no manager, another's place or nobody at work it is false, before any record is made");
        string desk = MethodText(ModSource(@"Sessions\SessionDirector.Desk.cs"), "internal void Hand(SessionDef def)");
        string[] told =
        {
            "rec.Delegated = true;", "NotificationType.Success, \"reallife_session_note_handed\"", "\"session\", SessionText.T(def.TitleKey)", "\"business\", ", "\"manager\", manager",
            "SessionText.Whole(SessionRules.Strength(true, skill) / 10) + \"%\"", "10f"
        };
        Check(InOrder(desk, told) && InOrder(hand, told), "todo sessions hand: the record and the notice are those of the hand-over at the desk");
    }

    // An office the player is not in has no furniture in the world: its desks are counted from the save.
    private static void TodoSessionsDesks()
    {
        string all = ModSource(@"Sessions\SessionDirector.Waiting.cs"), desks = MethodText(all, "private void DesksAt(SessionFirm firm, out int desks, out int free)");
        Check(InOrder(desks, "_deskAt == firm.Place", "desks = _desks;", "free = _free;", "return;", "reg.itemInstances", "ItemHelper.HasAnyMissingRequirements(item)", "desks++;"),
            "todo sessions desks: the desk watch's own count where the player stands, the save's furniture anywhere else, a desk without its chair not counted");
        Check(all.Length > 0 && !all.Contains("BuildingManager") && !all.Contains("allItemControllers") && !all.Contains("FindChair"), "todo sessions desks: no object of a building's scene is read");

        SessionDef meeting = TodoSessionKind();
        var ask = new SessionAsk { Place = "Dock~4", Day = 9, Skill = 100 };
        SessionWait none = SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 0, 0), one = SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 1, 1);
        Check(none.DesksMissing == 2 && !none.OwnDeskMissing && one.DesksMissing == 1 && !one.OwnDeskMissing, "todo sessions desks: the row says how many desks are missing");
        SessionWait full = SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 0), well = SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 1);
        Check(full.DesksMissing == 0 && full.OwnDeskMissing && well.DesksMissing == 0 && !well.OwnDeskMissing,
            "todo sessions desks: with desks enough but all on the rota the player's own is missing");
        meeting.OwnDesk = false;
        Check(!SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 0).OwnDeskMissing, "todo sessions desks: a kind that needs no own desk lacks none");

        meeting = TodoSessionKind();
        Check(well.Place == "Dock~4" && well.Session == "todo_meeting" && well.Title == "Meeting" && well.Minutes == 15 + 60,
            "todo sessions row: the place, the kind, its name and the minutes of the sound choices");
        meeting.Pick = null;
        Check(SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 1).Minutes == 15 + 30, "todo sessions row: with no sound choice named the first ones count");
        meeting.Pick = (a, step) => throw new InvalidOperationException();
        Check(SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 1).Minutes == 15 + 30, "todo sessions row: a fault in a kind's own judgement costs no row, the first choices count");

        meeting = TodoSessionKind();
        var rec = new SessionRecord { Place = "Dock~4", Session = "todo_meeting", Delegated = true };
        SessionWait held = SessionWaitRules.Row(meeting, ask, "Meeting", rec, "Anna Reyes", 2, 1), away = SessionWaitRules.Row(meeting, ask, "Meeting", rec, null, 2, 1);
        Check(held.Delegable && held.Delegated && held.Manager == "Anna Reyes" && away.Delegated && away.Manager == null,
            "todo sessions row: one handed over names its manager, and nobody while none is at work");
        rec.Delegated = false;
        SessionWait open = SessionWaitRules.Row(meeting, ask, "Meeting", rec, "Anna Reyes", 2, 1);
        Check(open.Delegable && !open.Delegated && open.Manager == "Anna Reyes", "todo sessions row: one not handed over names who could take it");
        rec.Delegated = true;
        meeting.Delegable = false;
        SessionWait founding = SessionWaitRules.Row(meeting, ask, "Interviews", rec, "Anna Reyes", 2, 1);
        Check(!founding.Delegable && !founding.Delegated && founding.Manager == null, "todo sessions row: a kind for no manager is never handed over, whatever an old record says");
    }

    private static SessionDef TodoSessionKind()
    {
        return new SessionDef
        {
            Id = "todo_meeting", Types = new[] { "firm" }, BaseMinutes = 15, DesksLeast = 2, Apply = (a, c) => default(SessionOutcome), Pick = (a, step) => 1,
            Steps = new[] { new SessionStep { Choices = new[] { new SessionChoice { Minutes = 30 }, new SessionChoice { Minutes = 60 } } } }
        };
    }

    private static void TodoSessionsBridges()
    {
        string bridges = ModSource(@"Tech\TechBridges.cs"), links = ModSource(@"Wiring\Wiring.SessionLinks.cs");
        string connect = MethodText(links, "internal static void Connect()"), off = MethodText(links, "internal static void Disconnect()"), reset = MethodText(bridges, "public static void Reset()");
        Check(connect.Contains("TechBridges.SessionsWaiting = SessionsWaiting;") && connect.Contains("TechBridges.HandSession = HandSession;")
              && connect.Contains("SessionBridges.Reminder = Reminder;"),
            "todo sessions bridges: the list, the hand-over and the reminder's press are connected");
        Check(off.Contains("TechBridges.SessionsWaiting = null;") && off.Contains("TechBridges.HandSession = null;") && off.Contains("SessionBridges.Reminder = null;")
              && reset.Contains("SessionsWaiting = null;") && reset.Contains("HandSession = null;"),
            "todo sessions bridges: cleared on disconnect, and with the tech part's other bridges");
        string list = MethodText(bridges, "public static bool SessionsWaitingNow(List<SessionWait> into)"),
            hand = MethodText(bridges, "public static bool HandSessionNow(string place, string session)");
        Check(InOrder(list, "into.Clear();", "SessionsWaiting != null && SessionsWaiting(into)", "catch (Exception)", "into.Clear();", "return false;")
              && InOrder(hand, "HandSession != null && HandSession(place, session)", "catch (Exception)", "return false;"),
            "todo sessions bridges: with no answer or a fault there is no list and nothing is handed over");
        Check(InOrder(links, "Fault(\"SessionLinks.SessionsWaiting\", e);", "into.Clear();", "return false;") && links.Contains("Fault(\"SessionLinks.HandSession\", e);"),
            "todo sessions bridges: a fault is named once in the log");
    }

    private static void TodoSessionsReminder()
    {
        string turn = MethodText(ModSource(@"Sessions\SessionDirector.Day.cs"), "private void HourTurn(int day, int hour)");
        Check(turn.Contains("}, 10f, SessionBridges.ReminderAt(firstFirm.Type));"), "todo sessions reminder: its press is asked for the first firm that waits");
        Check(ModSource(@"Sessions\SessionGame.cs").Contains("Notifications.Show(type, key, data, seconds, null, click);"), "todo sessions reminder: without a press the notice is shown as before");
        string links = ModSource(@"Wiring\Wiring.SessionLinks.cs");
        Check(links.Contains("private static Action Reminder(string type) => FirmsGame.KindOf(type) >= 0 ? Guard.Wrap(OpenWaiting) : null;")
              && links.Contains("TechDirector.Instance?.OpenTech(TechDirector.TabFirms, null)"),
            "todo sessions reminder: the press opens the Tech app for a tech firm, and does nothing for any other business");
    }
}
