using System;

// The business alerts the district save puts back (Scripts/DistrictSave/DistrictSaveGame.Tasks.cs): the owner's save (2026-12-15) held 60 alerts
// for Apex Electronics UT2 and 83 at two other Uptown shops, nearly all stale (an empty-shelf alert on a table with 16 watches), more after every
// load. The game gives alerts their entries once as its objectives window starts and completes only one with an entry; the city's pass put the
// alerts back after that start. Proved from the sources: every alert that went back is kept, after the city's pass each gets its entry through
// the game's own private step (ContractCheck holds its shape), then the window checks them all. The window ending the stale ones is in-game only.
internal static partial class Program
{
    private static void DistrictTaskChecks()
    {
        string restore = ModSource(@"DistrictSave\DistrictSaveGame.Restore.cs"), tasks = ModSource(@"DistrictSave\DistrictSaveGame.Tasks.cs");
        string director = ModSource(@"DistrictSave\DistrictSaveDirector.cs"), contract = ModSource(@"Core\GameContract.HudScreens.cs");
        Check(restore.Contains("case SaveKind.Task: return Task(save, record, item, r);") && !restore.Contains("case SaveKind.Task: return Once<TodoTask>(")
              && restore.Contains("public readonly List<TodoTask> Tasks = new List<TodoTask>(0);"),
            "district alerts: a task goes back through its own step, which keeps it in the pass's list");
        string task = MemberText(tasks, "private static Action Task(GameInstance save, StoredRecord record, object item, Return r)");
        Check(InOrder(task, "Once<TodoTask>(save.TodoTasks, record.Index, item, x => x.id)", "back != null && !ReferenceEquals(back, Twice) && item is TodoTask task",
                  "r.Tasks.Add(task);", "return back;"),
            "district alerts: only an alert that went back is kept (not one the game holds already, not a missing item), and it goes back as before");
        string refresh = MemberText(restore, "public static void Refresh(Return r)");
        string pass = MemberText(director, "private static void Pass(GameInstance save, PlaceSet places, bool city)");
        Check(refresh.Contains("Shown(r.Tasks);") && pass.Contains("if (city)\r\n            {\r\n                DistrictSaveGame.Refresh(r);"),
            "district alerts: the entries come after the city's pass, the one that runs after the objectives window started");
        string shown = MemberText(tasks, "public static void Shown(List<TodoTask> tasks)");
        Check(InOrder(shown, "if (tasks.Count == 0 || uis == null || uis.tasksUI == null)", "MethodInfo add = GameContract.TaskEntry.Method;", "if (add == null)", "return;",
                  "add.Invoke(uis.tasksUI, new object[] { tasks[i], i == tasks.Count - 1 });", "catch (Exception fault)", "uis.tasksUI.forceCheckForCompletedTodoTasks = true;"),
            "district alerts: each alert put back gets its entry through the game's step (one fault does not stop the rest), the last one sizes the window, then every alert is checked");
        Check(contract.Contains("TaskEntry = Optional(Method(HudScreens, Game, \"UI.Tasks.TasksUI\", \"AddTodoTaskToUI\", \"Void\", \"TodoTask\", \"Boolean\"));"),
            "district alerts: the game's step is a contract member, optional (gone, the alerts stay as before and the log says so)");
    }
}
