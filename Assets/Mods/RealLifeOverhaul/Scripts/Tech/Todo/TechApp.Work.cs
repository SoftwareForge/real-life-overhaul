using RealLifeOverhaul.GameUi;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The first pages (OverPage) drawn in the Tech app's box and their buttons pressed, and the first pages of a contract (WorkPage) and a product (ProductPage). The second
    /// page of each thing is its whole page as it was before.
    /// </summary>
    public sealed partial class TechApp
    {
        /// <summary>A first page whole: its cards, then its buttons.</summary>
        internal void DrawOver(InfoBox box, OverPage page)
        {
            OverCards(box, page);
            OverButtons(box, page);
        }

        private void OverCards(InfoBox box, OverPage page)
        {
            box.Title(page.Title);
            if (page.Chip != null)
            {
                box.Chip(TechText.T(page.Chip), page.ChipTone);
            }
            if (!string.IsNullOrEmpty(page.Subtitle))
            {
                box.Subtitle(page.Subtitle);
            }
            for (int i = 0; i < page.Cards.Count; i++)
            {
                OverCard card = page.Cards[i];
                if (card.Parts.Count == 0)
                {
                    continue;
                }
                box.Section(card.TitleKey);
                for (int n = 0; n < card.Parts.Count; n++)
                {
                    DrawPart(box, card.Parts[n]);
                }
            }
        }

        private void DrawPart(InfoBox box, OverPart p)
        {
            string label = p.LabelKey != null ? TechText.T(p.LabelKey) : p.Label ?? string.Empty;
            switch (p.Kind)
            {
                case OverKind.Row:
                    box.RowWords(label, p.Value ?? Words(p.Says), p.Tone);
                    break;
                case OverKind.Bar:
                    box.MeterWords(label, p.Share / 1000f, p.Value ?? Words(p.Says), p.Tone);
                    break;
                case OverKind.Line:
                    box.Line(Words(p.Says), p.Tone);
                    break;
                case OverKind.Note:
                    box.Note(Words(p.Says));
                    break;
                default:
                    box.EntryLink(label, p.Value, Words(p.Says), p.Tone, p.Press != null ? () => OverPress(p.Press) : p.Task != null ? () => ShowTask(p.Task) : (System.Action)null);
                    break;
            }
        }

        // The page's buttons in one row, to which a page may add of its own; null without any.
        private Transform OverButtons(InfoBox box, OverPage page)
        {
            if (page.Main == null && page.Other == null && page.Refuse == null)
            {
                return null;
            }
            Transform row = box.ButtonRow();
            OverButton(row, InfoBox.Positive, page.Main);
            OverButton(row, InfoBox.Additional, page.Other);
            OverButton(row, InfoBox.Negative, page.Refuse);
            return row;
        }

        private void OverButton(Transform row, int kind, TodoPress p)
        {
            if (p == null)
            {
                return;
            }
            Button button = InfoBox.Button(row, kind, p.Key, () => OverPress(p));
            if (button != null && p.Pairs != null)
            {
                UiClone.Words(button.GetComponentInChildren<TMP_Text>(true), TechText.Fill(p.Key, p.Pairs));
            }
        }

        // The button to the thing's second page only turns the page; everything else is the director's to do.
        private void OverPress(TodoPress p)
        {
            if (p.Act == TodoAct.Open && p.Arg == OverPage.Second)
            {
                Turn(OverPage.Second);
                return;
            }
            Do(() => _director.DoTodo(p));
        }

        private void ShowTask(string id) => Set(() =>
        {
            _tab = TechDirector.TabTodo;
            _picked = id;
            _page = 0;
        });

        // Both pages have the same title, so the box would keep where it was scrolled to.
        private void Turn(int page)
        {
            _shell.Box.ScrollToTop();
            Set(() => _page = page);
        }

        // The way back from a second page.
        private void BackToFirst(InfoBox box)
        {
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_roles_button_back", () => Turn(0));
        }

        // ---------------------------------------------------------------- a contract

        private void WriteWork(InfoBox box, FirmsFile f, Contract w, int day)
        {
            if (_page == OverPage.Second)
            {
                WriteContract(box, f, w, day);
                BackToFirst(box);
                return;
            }
            FirmPlace firm = w.At == WorkStage.Tender ? Takers(w) : _director.FirmOf(w.Place);   // a tender's page speaks of the firm chosen to bid
            TodoList list = _director.Todo();
            TodoWorld world = _director.TodoSeen();
            OverPage page = WorkPage.Of(world, list, firm != null ? world.At(firm.File.Place) : null, w, ClientWords.WorkTag(w),
                firm != null && w.At == WorkStage.Active ? Yesterday(box, firm, w.Kind) : null);
            OverCards(box, page);
            string place = BidChoice(box, w, out int share);
            Transform row = OverButtons(box, page);
            if (place != null)
            {
                InfoBox.Button(row, InfoBox.Positive, "reallife_tech_button_bid", () => Do(() => _director.BidTender(w.Id, place, share)));
            }
            Meta.Guide.Point(box, SectorGuide);
        }

        // ---------------------------------------------------------------- a product

        private void WriteItem(InfoBox box, FirmsFile f, Product p, int day)
        {
            if (p.K == ProductKind.Game && WriteGame(box, p))
            {
                return;   // a running studio's game keeps its own page (Tech/Studio)
            }
            if (_page == OverPage.Second)
            {
                WriteProduct(box, f, p, day);   // Settings: the whole page as it was
                BackToFirst(box);
                return;
            }
            TodoWorld world = _director.TodoSeen();
            string kind = TechText.ProductName(p.K) + (p.K == ProductKind.Saas || p.K == ProductKind.Model ? ", " + TechText.SegmentName(p.S) : string.Empty);
            OverPage page = ProductPage.Of(world, _director.Todo(), world.At(p.Place), p, kind, _director.MonthOf(p));
            DrawOver(box, page);
            Meta.Guide.Point(box, SectorGuide);
        }

        private WorkedOn Yesterday(InfoBox box, FirmPlace firm, int kind)
        {
            var y = new WorkedOn();
            Idle why = WorkLines(box, firm, kind, true, y.People);
            if (y.People.Count == 0)
            {
                y.DayOff = why == Idle.DayOff;
                y.Why = TechText.IdleLine(why == Idle.None ? Idle.Away : why, _director.FactsOf(firm, kind), true);
            }
            return y;
        }
    }
}
