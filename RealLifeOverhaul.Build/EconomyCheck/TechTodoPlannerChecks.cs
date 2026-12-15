using System;
using System.Collections.Generic;
using RealLifeOverhaul.Planner;
using RealLifeOverhaul.Tech;

// The to do list's tasks with a day in the Planner (Tech/Todo/TodoPlan, Wiring/Wiring.TechPlanLinks): which tasks, on which day, under which kind, with which words, and the wiring.
// Run with --tech-todo.
internal static partial class Program
{
    private static void TodoPlanner()
    {
        TodoPlanDays();
        TodoPlanWords();
        TodoPlanOnce();
        TodoPlanIds();
        TodoPlanWiring();
    }

    private static string TodoPlanWords(ViewLine l) => l == null ? string.Empty : l.Key + (l.Pairs != null ? "(" + string.Join(",", l.Pairs) + ")" : string.Empty);

    private static PlannerList TodoPlanOf(TodoList list, int from, int to, bool text)
    {
        var into = new PlannerList();
        into.Begin(from, to, text);
        TodoPlan.Fill(list, into, TodoPlanWords);
        return into;
    }

    private static string TodoPlanDaysOf(PlannerList into)
    {
        var days = new List<string>();
        foreach (PlannerEntry e in into.Items)
        {
            days.Add(e.Day.ToString());
        }
        return string.Join(",", days);
    }

    // Only a task with a day inside the span is there; none with no day, and one past the span is left out.
    private static void TodoPlanDays()
    {
        TodoList list = TodoListOf(
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "in1", 12),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "in2", 17),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "b", "first", 10),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "b", "after", 18),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "b", "before", 9),
            TodoRow(TodoKind.TermSheet, TodoUrgency.Decide, "a", "none", -1));
        TechTask ongoing = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "owed", -1);
        ongoing.Ongoing = true;
        list.Tasks.Add(ongoing);
        PlannerList into = TodoPlanOf(list, 10, 17, true);
        Check(TodoPlanDaysOf(into) == "12,17,10", "todo planner: the tasks with a day inside the span, on that day (" + TodoPlanDaysOf(into) + ")");
        Check(TodoPlanOf(list, 20, 30, true).Items.Count == 0 && TodoPlanOf(new TodoList(), 1, 99, true).Items.Count == 0,
            "todo planner: nothing when no task falls in the span, nothing from an empty list");
        TechTask underWay = TodoRow(TodoKind.Offer, TodoUrgency.UnderWay, "a", "wait", 13);
        TechTask late = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "late", 11);
        late.Late = true;
        PlannerList open = TodoPlanOf(TodoListOf(underWay, late), 10, 17, true);
        Check(TodoPlanDaysOf(open) == "13,11", "todo planner: every open task of the list with a day counts, under way or late (" + TodoPlanDaysOf(open) + ")");
        foreach (PlannerEntry e in into.Items)
        {
            Check(e.Category == PlannerCategory.Work && e.Id.Source == "techfirms" && e.Id.Source == TodoPlan.SourceId && !e.Own && !e.Done,
                "todo planner: an entry is of the source 'techfirms', under work, not the player's own");
        }
        Check(into.Items.Count > 0 && into.Items[0].AllDay && !into.Items[0].Attend && !into.Items[0].Deadline,
            "todo planner: a task is a thing for its day, no hour and nothing to attend, so it is never a clash or a miss by itself");
    }

    // The words are the To do tab's own: the task's What for the title, the firm's name where the Planner has a place; with no text asked, none is made.
    private static void TodoPlanWords()
    {
        TechTask t = TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "offer", 12, "Northside Web");
        t.What = new ViewLine { Key = "what_offer", Pairs = new[] { "name", "Ann" }, Tone = ViewTone.Warn };
        TodoList list = TodoListOf(t);
        PlannerEntry with = TodoPlanOf(list, 10, 17, true).Items[0];
        Check(with.Title == "what_offer(name,Ann)" && with.Where == "Northside Web" && !with.HasPlace && string.IsNullOrEmpty(with.Street),
            "todo planner: the title is the task's What as the tab writes it, the firm's name is its place, no spot on the map (" + with.Title + " / " + with.Where + ")");
        PlannerEntry bare = TodoPlanOf(list, 10, 17, false).Items[0];
        Check(bare.Title == null && bare.Where == null && bare.Day == 12, "todo planner: no texts are made while the Planner only counts");
        Check(with.Money == null && with.IfMissed == null && with.Owes == 0f, "todo planner: no sum, no 'if missed' sentence and nothing owed is made up");
    }

    // A grouped row is one task and so one entry, as in the tab; the same task stays the same entry from one build to the next.
    private static void TodoPlanOnce()
    {
        TodoList four = TodoListOf(TodoRaises("a", 4).ToArray());
        TodoRules.Finish(four, TodoToday);
        PlannerList into = TodoPlanOf(four, 1, 99, true);
        Check(four.Tasks.Count == 1 && into.Items.Count == 1 && into.Items[0].Day == 20, "todo planner: four raises grouped to one row are one entry, on the group's day (" + into.Items.Count + ")");
    }

    private static void TodoPlanIds()
    {
        TodoList list = TodoListOf(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "one", 12), TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "two", 12),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "b", "one", 12));
        PlannerList first = TodoPlanOf(list, 10, 17, false);
        PlannerList second = TodoPlanOf(list, 10, 17, true);
        Check(first.Items.Count == 3 && !first.Items[0].Id.Equals(first.Items[1].Id) && !first.Items[0].Id.Equals(first.Items[2].Id) && !first.Items[1].Id.Equals(first.Items[2].Id),
            "todo planner: each task is its own entry id");
        Check(first.Items[0].Id.Equals(second.Items[0].Id) && first.Items[1].Id.Equals(second.Items[1].Id) && first.Items[2].Id.Equals(second.Items[2].Id)
              && first.Items[0].Id.A == PlannerLogic.Stable(list.Tasks[0].Id),
            "todo planner: an entry is the same from one look to the next (the stable hash of the task's id)");
    }

    // The text of a member of the nested wiring class, from its signature to the closing brace at the given indent; empty if it is not there.
    private static string TodoPlanBlock(string source, string signature, int indent)
    {
        int at = source.IndexOf(signature, StringComparison.Ordinal);
        int end = at < 0 ? -1 : source.IndexOf("\n" + new string(' ', indent) + "}", at, StringComparison.Ordinal);
        return end < 0 ? string.Empty : source.Substring(at, end - at);
    }

    private static void TodoPlanWiring()
    {
        string links = ModSource(@"Wiring\Wiring.TechPlanLinks.cs"), wiring = ModSource(@"Wiring\Wiring.cs"), calendar = ModSource(@"Wiring\Wiring.CalendarLinks.cs");
        string available = TodoPlanBlock(links, "public bool Available", 16);
        string step = "Step(\"the tech tasks in the planner\", TechPlanLinks.";
        Check(links.Contains("PlannerDirector.Instance?.AddSource(Source);") && links.Contains("_linked = true;")
              && TodoPlanBlock(links, "internal static void Disconnect(", 12).Contains("_linked = false;")
              && wiring.Contains(step + "Connect);") && wiring.Contains(step + "Disconnect);"),
            "todo planner wiring: the source is registered on connect, switched off on disconnect, and both steps are in the start and stop lists");
        Check(links.Contains("public string Id => TodoPlan.SourceId;") && TodoPlan.SourceId == "techfirms" && available.Contains("_linked")
              && available.Contains("TechDirector.Instance.Firms != null"),
            "todo planner wiring: 'techfirms', asked only while connected and the tech firms run (the switch the To do tab uses)");
        string collect = TodoPlanBlock(links, "public void Collect(", 16), kept = MethodText(ModSource(@"Tech\TechDirector.Todo.cs"), "internal TodoList TodoKept()");
        Check(collect.Contains("into.WantText ? director.Todo() : director.TodoKept()") && !links.Contains("Update(") && !links.Contains("GlobalEvents"),
            "todo planner wiring: the hourly look (no texts) takes the director's kept list, a look for texts the fresh one; asked only when the Planner looks, no timer of its own");
        Check(kept.Contains("ReferenceEquals(_todoOf, Save) ? _todo : NoTodo") && !kept.Contains("Todo()") && !kept.Contains("BuildTodo") && !kept.Contains("TodoFresh"),
            "todo planner wiring: the kept list is never built by the Planner's hourly look, only by the badge and the shown pages");
        Check(!calendar.Contains("techfirms") && !calendar.Contains("TodoPlan") && !links.Contains("Notifications") && !links.Contains("PlannerStore.SetReminder"),
            "todo planner wiring: not in the calendar's list of the Planner's sources, and no reminder of its own");
    }
}
