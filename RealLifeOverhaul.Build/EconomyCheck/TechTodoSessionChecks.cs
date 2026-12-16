using System;
using System.Collections.Generic;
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
        TodoSessionsCount();
        TodoSessionsBridges();
        TodoSessionsReminder();
    }

    // The hour's turn and the list ask the same questions in the same order, so the list never names a session the reminder would not count.
    private static void TodoSessionsList()
    {
        string[] asked = { "SessionRules.Waits(def, SessionRules.Due(last, day, def.EveryDays)) || SatAt(firm, def)", "Ask(firm, day, hour, false, null, 100)", "Blocked(def, ask) != null",
            "def.Offer", "SessionBridges.ManagerAt(firm.Place, " };
        string[] reminds = { "Blocked(def, ask) != null", "def.Reminds" };
        string turn = MethodText(ModSource(@"Sessions\SessionDirector.Day.cs"), "private void HourTurn(int day, int hour)");
        string list = MethodText(ModSource(@"Sessions\SessionDirector.Waiting.cs"), "public bool Waiting(List<SessionWait> into)");
        Check(InOrder(turn, asked) && InOrder(list, "SessionRules.Waits(def, SessionRules.Due(last, day, def.EveryDays)) || SatAt(firm, def)", "Blocked(def, ask) != null || def.Offer || !def.Reminds",
            "SessionBridges.ManagerAt(firm.Place, ") && InOrder(turn, reminds),
            "todo sessions list: due and quiet, sat at, blocked, an offer, not reminded and the manager are asked as the hour's turn asks them, in its order");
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
        string ready = ModSource(@"Sessions\SessionDirector.Waiting.cs");
        foreach (string test in new[] { "LoadScene.isLoading", "GameManager.isCitySceneBeingUnloaded", "Meta.SaveTools.Dormant", "ModState.Loaded", "ReferenceEquals(Save, _save)" })
        {
            Check(Between(ready, "private bool Ready =>", ";").Contains(test), "todo sessions hand: nothing is read or written while the timer itself would not run (" + test + ")");
        }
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
        Check(InOrder(desks, "_deskAt == firm.Place", "desks = _desks;", "free = _free;", "return;", "FarDesks(firm.Place, out desks, out free);"),
            "todo sessions desks: the desk watch's own count where the player stands, the save's furniture anywhere else");
        string far = MethodText(all, "private void FarDesks(string place, out int desks, out int free)");
        Check(InOrder(far, "desks = free = SessionWaitRules.Unknown;", "reg == null || reg.itemInstances == null", "return;", "SessionWaitRules.Desks(_waitSeats, out desks, out free);")
              && !all.Contains("HasAnyMissingRequirements("),
            "todo sessions desks: an office that cannot be read counts as unknown, and a desk without its chair is noticed only in the office itself");
        string watch = MethodText(ModSource(@"Sessions\SessionDirector.Desk.cs"), "private void DeskWatch()"), verify = MethodText(all, "private void FarCheck()");
        Check(InOrder(watch, "SessionGame.OwnDesk(manager, reg, out _desks, out _free);", "FarCheck();")
              && InOrder(verify, "!Verbose || !_farChecked.Add(_here.Place)", "return;", "FarDesks(_here.Place, ", "PASS", "DIFFERS", "catch (Exception"),
            "todo sessions desks: the far count is logged beside the desk watch's once a place, with diagnostics on, and a fault in it stops no session");
        Check(all.Length > 0 && !all.Contains("BuildingManager") && !all.Contains("allItemControllers") && !all.Contains("FindChair"), "todo sessions desks: no object of a building's scene is read");

        SessionDef meeting = TodoSessionKind();
        var ask = new SessionAsk { Place = "Dock~4", Day = 9, Skill = 100 };
        SessionWait none = TodoSessionRow(meeting, ask, null, null, 0, 0), one = TodoSessionRow(meeting, ask, null, null, 1, 1);
        Check(none.DesksMissing == 2 && !none.OwnDeskMissing && one.DesksMissing == 1 && !one.OwnDeskMissing, "todo sessions desks: the row says how many desks are missing");
        SessionWait full = TodoSessionRow(meeting, ask, null, null, 2, 0), well = TodoSessionRow(meeting, ask, null, null, 2, 1);
        Check(full.DesksMissing == 0 && full.OwnDeskMissing && well.DesksMissing == 0 && !well.OwnDeskMissing,
            "todo sessions desks: with desks enough but all on the rota the player's own is missing");
        meeting.OwnDesk = false;
        Check(!TodoSessionRow(meeting, ask, null, null, 2, 0).OwnDeskMissing, "todo sessions desks: a kind that needs no own desk lacks none");
        meeting.OwnDesk = true;
        SessionWait unknown = TodoSessionRow(meeting, ask, null, null, SessionWaitRules.Unknown, SessionWaitRules.Unknown);
        Check(unknown.DesksMissing == 0 && !unknown.OwnDeskMissing && unknown.Minutes == 15 + 60, "todo sessions desks: an office whose desks are unknown lacks nothing in the row");

        meeting = TodoSessionKind();
        Check(well.Place == "Dock~4" && well.Session == "todo_meeting" && well.Title == "Meeting" && well.Minutes == 15 + 60,
            "todo sessions row: the place, the kind, its name and the minutes of the sound choices");
        meeting.Pick = null;
        Check(TodoSessionRow(meeting, ask, null, null, 2, 1).Minutes == 15 + 30, "todo sessions row: with no sound choice named the first ones count");
        meeting.Pick = (a, step) => throw new InvalidOperationException();
        SessionWait faulty = SessionWaitRules.Row(meeting, ask, "Meeting", null, null, 2, 1, out Exception fault);
        Check(faulty.Minutes == 15 + 30 && fault is InvalidOperationException,
            "todo sessions row: a fault in a kind's own judgement costs no row, the first choices count, and it is handed to the caller");
        string list = MethodText(all, "public bool Waiting(List<SessionWait> into)");
        Check(InOrder(list, "out Exception fault", "fault != null && _waitFaults.Add(def.Id)", "Logger?.Error(fault);"), "todo sessions row: the caller logs such a fault once a kind");

        meeting = TodoSessionKind();
        var rec = new SessionRecord { Place = "Dock~4", Session = "todo_meeting", Delegated = true };
        SessionWait held = TodoSessionRow(meeting, ask, rec, "Anna Reyes", 2, 1), away = TodoSessionRow(meeting, ask, rec, null, 2, 1);
        Check(held.Delegable && held.Delegated && held.Manager == "Anna Reyes" && away.Delegated && away.Manager == null,
            "todo sessions row: one handed over names its manager, and nobody while none is at work");
        rec.Delegated = false;
        SessionWait open = TodoSessionRow(meeting, ask, rec, "Anna Reyes", 2, 1);
        Check(open.Delegable && !open.Delegated && open.Manager == "Anna Reyes", "todo sessions row: one not handed over names who could take it");
        rec.Delegated = true;
        meeting.Delegable = false;
        SessionWait founding = TodoSessionRow(meeting, ask, rec, "Anna Reyes", 2, 1);
        Check(!founding.Delegable && !founding.Delegated && founding.Manager == null, "todo sessions row: a kind for no manager is never handed over, whatever an old record says");
    }

    private static SessionWait TodoSessionRow(SessionDef def, SessionAsk ask, SessionRecord rec, string manager, int desks, int free) =>
        SessionWaitRules.Row(def, ask, "Meeting", rec, manager, desks, free, out _);

    // Counted generously: a desk is said to be missing only when it is certain.
    private static void TodoSessionsCount()
    {
        var desk = new SessionSeat { Assignable = true, Computer = true, Workstation = true };
        SessionSeat taken = desk, shelf = desk, till = desk, home = desk;
        taken.Rostered = true;
        shelf.Assignable = false;
        till.Computer = false;
        home.Workstation = false;
        var seats = new List<SessionSeat>();
        SessionWaitRules.Desks(seats, out int desks, out int free);
        Check(desks == 0 && free == 0, "todo sessions count: an empty office has no desks");
        seats.AddRange(new[] { shelf, till, home });
        SessionWaitRules.Desks(seats, out desks, out free);
        Check(desks == 0 && free == 0, "todo sessions count: what nobody can be put at, is no computer or is no workstation is no desk");
        seats.Add(taken);
        SessionWaitRules.Desks(seats, out desks, out free);
        Check(desks == 1 && free == 0, "todo sessions count: a desk somebody is on the rota at is a desk, but not free");
        seats.Add(desk);
        seats.Add(desk);
        SessionWaitRules.Desks(seats, out desks, out free);
        Check(desks == 3 && free == 2, "todo sessions count: the desks nobody is on the rota at are free");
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
        Check(InOrder(MethodText(ModSource(@"Sessions\SessionGame.cs"), "public static void Tell("), "if (click == null)", "Notifications.Show(type, key, data, seconds);", "return;",
                "Notifications.Show(type, key, data, seconds, null, click, true, false);"),
            "todo sessions reminder: without a press the notice is shown as before; one with a press is not kept in the save, as the mod's others");
        string links = ModSource(@"Wiring\Wiring.SessionLinks.cs");
        Check(links.Contains("private static Action Reminder(string type) => FirmsGame.KindOf(type) >= 0 ? Guard.Wrap(OpenWaiting) : null;")
              && links.Contains("private static void OpenWaiting() => TechDirector.Instance?.OpenTodo();"),
            "todo sessions reminder: the press opens the Tech app for a tech firm, and does nothing for any other business");
    }
}
