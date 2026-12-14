using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Tech app's first tab: what needs the player over all tech firms, a row each; a task's card with its buttons, or the overview with nothing picked.</summary>
    public sealed partial class TechApp
    {
        private const int PartsShown = 6;

        private TableSpec WriteTodo(InfoBox box, FirmsFile f, int day)
        {
            TodoList list = _director.Todo();
            if (_director.FirmPlaces.Count == 0 && list.Tasks.Count == 0)
            {
                _picked = null;
                WriteFirms(box, f, day);   // the way to the first firm, and the row that says there is none
                return TodoColumns.Todo;
            }
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TodoColumns.Write(Row(list.Tasks[i].Id), list.Tasks[i], day, Words);
            }
            if (list.Tasks.Count == 0)
            {
                Say(TechText.T("reallife_tech_todo_none"));
            }
            TechTask task = list.Find(_picked);
            if (task != null)
            {
                WriteTask(box, task);
            }
            else
            {
                _picked = null;   // done meanwhile, or nothing was picked
                WriteOverview(box, list);
            }
            return TodoColumns.Todo;
        }

        private void WriteTask(InfoBox box, TechTask t)
        {
            box.Title(Words(t.What));
            string chip = TodoColumns.Chip(t, out CellTone tone);
            box.Chip(TechText.T(chip), tone);
            box.Subtitle(t.Firm);
            if (t.About != null || t.Parts.Count > 0)
            {
                box.Section("reallife_tech_todo_about");
                if (t.About != null)
                {
                    TodoLine(box, t.About);
                }
                else
                {
                    TodoLinesOf(box, t.Parts, PartsShown);
                }
            }
            if (t.Leave != null)
            {
                box.Section("reallife_tech_todo_leave");
                TodoLine(box, t.Leave);
            }
            if (t.WhoLines.Count > 0 || t.Who != null)
            {
                box.Section("reallife_tech_col_who");
                if (t.WhoLines.Count > 0)
                {
                    TodoLinesOf(box, t.WhoLines, t.WhoLines.Count);
                }
                else
                {
                    TodoLine(box, t.Who);
                }
            }
            if (t.Main == null && t.Other == null && t.Refuse == null)
            {
                return;
            }
            Transform row = box.ButtonRow();
            TodoButton(row, InfoBox.Positive, t.Main);
            TodoButton(row, InfoBox.Additional, t.Other);
            TodoButton(row, InfoBox.Negative, t.Refuse);
        }

        private void TodoLine(InfoBox box, ViewLine line) => box.Line(Words(line), Tone(line.Tone));

        private void TodoLinesOf(InfoBox box, List<ViewLine> lines, int most)
        {
            for (int i = 0; i < lines.Count && i < most; i++)
            {
                TodoLine(box, lines[i]);
            }
        }

        private void TodoButton(Transform row, int kind, TodoPress p)
        {
            if (p == null)
            {
                return;
            }
            Button button = InfoBox.Button(row, kind, p.Key, () => Do(() => _director.DoTodo(p)));
            if (button != null && p.Pairs != null)
            {
                UiClone.Words(button.GetComponentInChildren<TMP_Text>(true), TechText.Fill(p.Key, p.Pairs));
            }
        }

        // Nothing picked: how much there is to do, what the managers see to, and every firm with its state, each the way to its own page.
        private void WriteOverview(InfoBox box, TodoList list)
        {
            TodoBrief brief = TodoBrief.Of(list, place => _director.FirmOf(place) != null);
            box.Title(TechText.T("reallife_tech_todo_title"));
            box.Section("reallife_tech_todo_now");
            if (brief.Nothing)
            {
                box.Line(TechText.T("reallife_tech_todo_none"), CellTone.Green);
            }
            else
            {
                box.Row("reallife_tech_todo_count_now", TodoLines.Number(brief.Now), brief.Now > 0 ? CellTone.Red : CellTone.Plain);
                box.Row("reallife_tech_todo_count_decide", TodoLines.Number(brief.Decide), brief.Decide > 0 ? CellTone.Orange : CellTone.Plain);
                box.Row("reallife_tech_todo_count_later", TodoLines.Number(brief.Later));
            }
            if (brief.Handled > 0)
            {
                box.Row("reallife_tech_todo_handled", TodoLines.Number(brief.Handled));
            }
            if (brief.Firms.Count > 0)
            {
                box.Section("reallife_tech_todo_firms");
            }
            for (int i = 0; i < brief.Firms.Count; i++)
            {
                TodoFirm firm = brief.Firms[i];
                string state = TodoBrief.State(firm, out CellTone tone);
                box.EntryLink(firm.Name, TechText.T(state), Words(firm.Why), tone, () => Set(() =>
                {
                    _tab = TechDirector.TabFirms;
                    _picked = FirmRow + firm.Place;
                    _page = 0;
                }));
            }
            Meta.Guide.Point(box, SectorGuide);
        }

        // The tab's name with the number of tasks that will not wait; the bare name without any.
        private void TodoLabel()
        {
            TMP_Text label = _shell.TabLabels[TodoTabs.PlaceOf(TechDirector.TabTodo)];
            int n = _ready && !TechDirector.TechKit ? _director.Todo().Badge : 0;
            if (n > 0)
            {
                UiClone.Words(label, TechText.T("reallife_tech_tab_todo_count", "count", TodoLines.Number(n)));
            }
            else
            {
                UiClone.Key(label, TabKeys[TechDirector.TabTodo]);
            }
        }
    }
}
