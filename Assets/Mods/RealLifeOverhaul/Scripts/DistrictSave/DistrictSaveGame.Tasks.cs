using System;
using System.Collections.Generic;
using System.Reflection;
using Entities;
using UI;

namespace RealLifeOverhaul.DistrictSave
{
    /// <summary>
    /// The business alerts the district save puts back (the save's TodoTasks at the mod's addresses). The game gives an alert
    /// its entry in the objectives window once, as the window starts (TasksUI.Start), and completes only an alert with an
    /// entry (TasksUI.CompleteTodoTaskRoutine stops without one): an alert put back after that start stayed for good, true
    /// or not, and each load added the ones open at the save before it. Each one put back gets its entry after the city's
    /// pass, and the window checks them all at its next frame, which ends the stale ones.
    /// </summary>
    internal static partial class DistrictSaveGame
    {
        // A task goes back like any record with an id; one that went back is kept for its entry (Shown).
        private static Action Task(GameInstance save, StoredRecord record, object item, Return r)
        {
            Action back = Once<TodoTask>(save.TodoTasks, record.Index, item, x => x.id);
            if (back != null && !ReferenceEquals(back, Twice) && item is TodoTask task)
            {
                r.Tasks.Add(task);
            }
            return back;
        }

        /// <summary>
        /// The entries of the tasks a pass put back, through the window's own private step (TasksUI.AddTodoTaskToUI, which
        /// leaves a task with an entry alone and does nothing before the window started: its start gives them theirs), then
        /// the window's check of every alert. Cost: once per load, one entry per task put back.
        /// </summary>
        public static void Shown(List<TodoTask> tasks)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            if (tasks.Count == 0 || uis == null || uis.tasksUI == null)
            {
                return;
            }
            MethodInfo add = GameContract.TaskEntry.Method;
            if (add == null)
            {
                DistrictSaveDirector.Logger?.Warn("District save: the game's step that gives an alert its entry is gone; " + tasks.Count
                                                  + " alert(s) put back stay without one and are never completed.");
                return;
            }
            int failed = 0;
            for (int i = 0; i < tasks.Count; i++)
            {
                try
                {
                    add.Invoke(uis.tasksUI, new object[] { tasks[i], i == tasks.Count - 1 });   // the last one sizes and sorts the window
                }
                catch (Exception fault)
                {
                    if (failed++ == 0)
                    {
                        DistrictSaveDirector.Logger?.Error(fault);
                    }
                }
            }
            uis.tasksUI.forceCheckForCompletedTodoTasks = true;   // the stale ones end at the window's next frame
            if (failed > 0)
            {
                DistrictSaveDirector.Logger?.Warn("District save: " + failed + " of " + tasks.Count + " alert(s) put back got no entry in the objectives window.");
            }
        }
    }
}
