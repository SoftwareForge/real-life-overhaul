using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// The contracts table beside the first pages, how the app draws both, and their texts; the pages are in TechTodoPageChecks. Run with --tech-todo.
internal static partial class Program
{
    private static void WorkPageColumns()
    {
        TableSpec s = TechColumns.Contracts;
        string[] titles = { "client", "work", "firm", "progress", "due", "expected", "needs", "value" };
        float wide = 0f;
        for (int i = 0; i < s.Count; i++)
        {
            Check(i < titles.Length && s.Columns[i].TitleKey == "reallife_tech_col_" + titles[i], "work table: column " + i + " is " + s.Columns[i].TitleKey);
            wide += s.Columns[i].Width;
            OverNote(new ViewLine { Key = s.Columns[i].TitleKey }, false);
        }
        Check(s.Count == 8 && wide <= 1890f && s.Columns[7].Right && s.Columns[7].Sums && s.FilterCount == 1 && s.Filters[0].Kinds == 3,
            "work table: eight columns no wider than before, the value last and summed, the filter as it was (" + wide + ")");
    }

    private static TableRow OverCells(TodoWorld w, int id, string place = "todo")
    {
        TodoList list = TodoBuild(w);
        TableRow row = new TableRow().Reset("work:" + id);
        WorkPage.Cells(row, w, list, w.At(place), w.Firms.ContractOf(id), "Website build", "Todo Ltd");
        for (int c = 0; c < TechColumns.Contracts.Count - 1; c++)
        {
            string words = row.TextAt(c);
            Check(!string.IsNullOrEmpty(words), "work table: no empty cell (" + id + ", " + c + ")");
            if (words != null && words.StartsWith(OverKey, StringComparison.Ordinal))
            {
                OverKeysSeen.Add(words);
            }
        }
        return row;
    }

    private static bool OverCell(TableRow row, int column, string words, CellTone tone) => row.TextAt(column) == words && row.ToneAt(column) == (byte)tone;

    private static void WorkPageCells()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        TableRow row = OverCells(w, 7);
        Check(row.TextAt(0) == "Client 7" && row.TextAt(1) == "Website build" && row.TextAt(2) == "Todo Ltd" && OverCell(row, 3, "62%", CellTone.Plain) && row.KeyAt(3) == 620
            && OverCell(row, 4, "day 210", CellTone.Red) && row.KeyAt(4) == 210 && OverCell(row, 5, "day 227", CellTone.Red) && row.KeyAt(5) == 227
            && OverCell(row, 6, "reallife_todo_role_builders_many", CellTone.Red), "work table: a late contract");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        Check(OverCell(OverCells(w, 7), 6, "reallife_tech_todo_under", CellTone.Grey), "work table: help under way is grey");
        w.Hiring.Ads.Clear();
        w.Firms.Contracts[0].Due = 220;
        row = OverCells(w, 7);
        Check(OverCell(row, 4, "day 220", CellTone.Plain) && OverCell(row, 5, "day 227", CellTone.Orange) && row.ToneAt(6) == (byte)CellTone.Orange, "work table: one that will be late");
        w.Firms.Contracts[0].Due = 240;
        row = OverCells(w, 7);
        Check(row.KeyAt(5) <= 240 && row.ToneAt(5) == (byte)CellTone.Plain && OverCell(row, 6, OverKey + "covered", CellTone.Green),
            "work table: one in time is covered (" + row.TextAt(5) + ", " + row.TextAt(6) + ")");
        w.Places[0].Firm.Idle = (int)Idle.Shut;
        row = OverCells(w, 7);
        Check(OverCell(row, 5, OverKey + "never", CellTone.Orange) && row.KeyAt(5) > 10000 && OverCell(row, 6, OverKey + "idle", CellTone.Red),
            "work table: nobody can work, and never sorts after every day");
        w.Places[0].Firm.Idle = 0;
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        row = OverCells(w, 7);
        Check(OverCell(row, 5, "-", CellTone.Plain) && double.IsNaN(row.KeyAt(5)) && OverCell(row, 6, "-", CellTone.Plain), "work table: nothing known yet");
        w = TodoWorldOf(FirmKind.Consultancy, 1, 1, TodoWork(7, WorkKind.Website, 400000, 0, 211, 212));
        Check(OverCell(OverCells(w, 7), 6, OverKey + "time", CellTone.Orange), "work table: no people would save it, only more time");
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoService(700));
        row = OverCells(w, 8);
        Check(OverCell(row, 3, "-", CellTone.Plain) && OverCell(row, 4, OverKey + "monthly", CellTone.Plain) && OverCell(row, 5, "-", CellTone.Plain)
            && OverCell(row, 6, OverKey + "covered", CellTone.Green), "work table: a service");
        w.Firms.Contracts[0].Satisfaction = 449;
        Check(OverCell(OverCells(w, 8), 6, OverKey + "weekend", CellTone.Red), "work table: a service that loses its weekends");
        w.Firms.Contracts[0].Satisfaction = 700;
        w.Firms.Contracts.Insert(0, TodoWork(2, WorkKind.Integration, 8000, 3000, TodoDay - 5, TodoDay + 40));
        Check(OverCell(OverCells(w, 8), 6, OverKey + "less", CellTone.Orange), "work table: a service without its work");
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 1));
        row = OverCells(w, 1);
        double offered = row.KeyAt(3);
        Check(OverCell(row, 3, "reallife_tech_stage_offered", CellTone.Orange) && OverCell(row, 4, "day 213", CellTone.Orange) && OverCell(row, 5, "-", CellTone.Plain)
            && OverCell(row, 6, "-", CellTone.Plain), "work table: an offer with its last day, orange from the day before");
        w.Firms.Contracts[0].Stage = (int)WorkStage.Done;
        row = OverCells(w, 1);
        Check(OverCell(row, 3, "reallife_tech_stage_done", CellTone.Plain) && offered < 0 && row.KeyAt(3) > 1000 && OverCell(row, 6, "-", CellTone.Plain),
            "work table: by progress what waits comes first and what has ended last");
        w.Firms.Contracts[0].Stage = (int)WorkStage.Active;
        Check(OverCells(w, 1, "gone").TextAt(6) == "-", "work table: a contract without its firm has a row too");
    }

    private static void WorkPageSources()
    {
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), work = ModSource(@"Tech\Todo\TechApp.Work.cs"), look = ModSource(@"Core\GameUi\InfoBox.Look.cs");
        string table = MethodText(pages, "private TableSpec WriteContracts("), first = MethodText(work, "private void WriteWork("), press = MethodText(work, "private void OverPress(");
        Check(table.Contains("WriteWork(box, f, picked, day);") && !table.Contains("WriteContract(") && table.Contains("WorkPage.Cells(") && !table.Contains("FirmForecast."),
            "work page sources: a picked contract opens its first page, and the rows read the kept forecast");
        Check(table.Contains("row.Pinned = w.Stage == (int)WorkStage.Offered || w.Stage == (int)WorkStage.Tender;") && table.Contains("Row(ContractRow + w.Id)"),
            "work page sources: offers pinned and rows named as before");
        Check(InOrder(first, "if (_page == OverPage.Second)", "WriteContract(box, f, w, day);", "BackToFirst(box);", "return;", "WorkPage.Of("),
            "work page sources: the second page is today's whole page with a way back");
        Check(InOrder(first, "OverCards(box, page);", "BidChoice(", "OverButtons(box, page)", "\"reallife_tech_button_bid\"", "_director.BidTender("),
            "work page sources: a tender's choices stand above its buttons");
        Check(MethodText(pages, "private void WriteContract(").Contains("BidChoice(") && Occurrences(pages, "FirmsRules.Takes(firms[i].File.K, w.K)") == 1 && !work.Contains("FirmsRules.Takes("),
            "work page sources: both pages offer the bid by the same code");
        Check(press.Contains("Turn(OverPage.Second)") && MethodText(work, "private void Turn(").Contains("_page = page") && press.Contains("_director.DoTodo(p)"),
            "work page sources: a press turns the page or goes through the director");
        Check(Occurrences(look, "case CellTone.Orange:") == 2, "work page sources: the box paints orange, a text and a chip or a bar");
    }

    private static void WorkPageTexts()
    {
        OverPart entry = new OverCard().Entry("Ledgerly", "Late", null, CellTone.Red, null, "id");
        Check(entry.Kind == OverKind.Entry && entry.Label == "Ledgerly" && entry.Value == "Late" && entry.Tone == CellTone.Red && entry.Task == "id", "work page: an entry leads to a task");
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("work page texts", words, codes))
        {
            return;
        }
        foreach (Match m in Regex.Matches(ModSource(@"Tech\Todo\TechApp.Work.cs"), "\"(reallife_\\w+)\""))
        {
            OverKeysSeen.Add(m.Groups[1].Value);
        }
        for (int l = 0; l < ModLanguages.Required && l < codes.Length; l++)
        {
            foreach (string key in OverKeysSeen)
            {
                bool there = words[l].TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
                Check(there && string.Join(",", TodoNamesIn(text)) == string.Join(",", TodoNamesIn(words[0][key])), "work page texts: " + key + " is written in " + codes[l] + " with the same names");
                if (there && key.StartsWith(OverKey, StringComparison.Ordinal))
                {
                    Check(text.IndexOf('–') < 0 && text.IndexOf('—') < 0 && text.Length <= (TodoLongKeys.Contains(key) ? 120 : 45),
                        "work page texts: " + key + " in " + codes[l] + " is short (" + text + ")");
                    Check(l == 0 || key == OverKey + "hours" || text != words[0][key], "work page texts: " + key + " in " + codes[l] + " is no English copy");
                }
            }
        }
        foreach (string key in words[0].Keys)
        {
            Check(!key.StartsWith(OverKey, StringComparison.Ordinal) || OverKeysSeen.Contains(key), "work page texts: " + key + " is used by a page or the table");
        }
    }
}
