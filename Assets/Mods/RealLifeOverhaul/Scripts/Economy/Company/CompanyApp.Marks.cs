using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Rows ticked on the Staff and Cover tabs (DataTable.Marks). While any are ticked and no row is open, the box shows what
    /// a bulk action would do to them, its button, and the last one's result. Raises go only up to the going rate, for those
    /// the single page would offer one; cover skips what is insured already and what the insurer will not write. Ticking a
    /// row closes the row open; opening one shows it, and Back returns to the ticked ones.
    /// </summary>
    public sealed partial class CompanyApp
    {
        private readonly List<string> _markedIds = new List<string>(64);   // the ticked rows written now, in the list's order
        private string _marksNote;   // the last bulk action's result, until the ticks change

        private void MarksOn()
        {
            _table.Markable = Markable;
            _table.MarksChanged = () => UiClone.Safe(MarksChanged);
        }

        private bool Markable(string id)
        {
            return _tab == CompanyDirector.TabStaff ? id.StartsWith("emp:", StringComparison.Ordinal)
                : _tab == CompanyDirector.TabCover && id.StartsWith("pol:", StringComparison.Ordinal);
        }

        private void MarksChanged()
        {
            _marksNote = null;
            if (_pick != null && _table.Marked > 0)
            {
                _pick = null;   // the box speaks of the ticked rows now
                _table.ClearSelection();
            }
            Refresh();
        }

        // How many of the rows written now are ticked; their ids in _markedIds.
        private int MarkedRows()
        {
            _markedIds.Clear();
            for (int i = 0; _table != null && _table.Marked > 0 && i < _rows.Count; i++)
            {
                TableRow row = _rows[i];
                if (row.Pick && row.Id != null && Markable(row.Id) && _table.IsMarked(row.Id))
                {
                    _markedIds.Add(row.Id);
                }
            }
            return _markedIds.Count;
        }

        private void MarksHead(InfoBox box)
        {
            box.Title(CompanyText.T("reallife_co_marks_title", "count", _markedIds.Count.ToString()));
            if (_marksNote != null)
            {
                box.Line(_marksNote, CellTone.Green);
            }
        }

        private void MarksFoot(InfoBox box)
        {
            var buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_co_marks_all", () => _table.MarkShown());
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_co_marks_clear", () => _table.ClearMarks());
            box.Note(CompanyText.T("reallife_co_marks_how"));
        }

        private void WriteStaffMarks(InfoBox box, CompanyState state, int day)
        {
            int can = 0, skipped = 0, perHour = 0;
            for (int i = 0; i < _markedIds.Count; i++)
            {
                StaffFile f = state.Employee(_markedIds[i].Substring(4));
                if (f != null && StaffRules.CanGive(f, day))
                {
                    can++;
                    perHour += f.Going - f.Paid;
                }
                else
                {
                    skipped++;
                }
            }
            MarksHead(box);
            box.Section("reallife_ibox_sec_pay");
            box.Line(CompanyText.T("reallife_co_marks_raise_can", "count", can.ToString(), "amount", CompanyText.Wage(perHour)));
            if (skipped > 0)
            {
                box.Note(CompanyText.T("reallife_co_marks_raise_skip", "count", skipped.ToString()));
            }
            if (can > 0)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_co_marks_raise_do", RaiseMarked);
            }
            MarksFoot(box);
        }

        private void RaiseMarked()
        {
            var ids = new List<string>(_markedIds.Count);
            for (int i = 0; i < _markedIds.Count; i++)
            {
                ids.Add(_markedIds[i].Substring(4));
            }
            int skipped, raised = _director.GiveRaises(ids, out skipped);
            _marksNote = CompanyText.T("reallife_co_marks_raise_done", "done", raised.ToString(), "skipped", skipped.ToString());
            Refresh();
        }

        private void WriteCoverMarks(InfoBox box)
        {
            int insurer = CompanyCatalogue.Clamp(_insurer, 0, CompanyCatalogue.Insurers - 1);
            int can = 0, insured = 0, refused = 0, premiums = 0;
            for (int i = 0; i < _markedIds.Count; i++)
            {
                string place;
                int kind;
                CompanyShop shop = PolicyOf(_markedIds[i], out place, out kind) ? _director.ShopAt(place) : null;
                Policy p = shop != null ? shop.File.Cover[kind] : null;
                if (p == null)
                {
                    refused++;
                }
                else if (p.Active)
                {
                    insured++;
                }
                else if (!CoverRules.WillWrite(p, insurer))
                {
                    refused++;
                }
                else
                {
                    can++;
                    premiums += _director.Quote(shop, kind, insurer);
                }
            }
            MarksHead(box);
            box.Section("reallife_ibox_sec_terms");
            if (!box.HasSelector || !box.Selector(CompanyCatalogue.Insurers, insurer, CompanyText.Insurer, i =>
                {
                    _insurer = i;
                    _marksNote = null;
                    Refresh();
                }))
            {
                box.Line(CompanyText.Insurer(insurer));
            }
            box.Line(CompanyText.T("reallife_co_marks_cover_can", "count", can.ToString(), "insurer", CompanyText.Insurer(insurer),
                "amount", CompanyText.Money(premiums)));
            if (insured + refused > 0)
            {
                box.Note(CompanyText.T("reallife_co_marks_cover_skip", "insured", insured.ToString(), "refused", refused.ToString(),
                    "insurer", CompanyText.Insurer(insurer)));
            }
            if (can > 0)
            {
                int chosen = insurer;
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_co_marks_cover_do", () => CoverMarked(chosen));
            }
            MarksFoot(box);
        }

        private void CoverMarked(int insurer)
        {
            var places = new List<string>(_markedIds.Count);
            var kinds = new List<int>(_markedIds.Count);
            for (int i = 0; i < _markedIds.Count; i++)
            {
                string place;
                int kind;
                if (PolicyOf(_markedIds[i], out place, out kind))
                {
                    places.Add(place);
                    kinds.Add(kind);
                }
            }
            int skipped, bought = _director.BuyCovers(places, kinds, insurer, out skipped);
            skipped += _markedIds.Count - places.Count;
            _marksNote = CompanyText.T("reallife_co_marks_cover_done", "done", bought.ToString(), "skipped", skipped.ToString());
            Refresh();
        }

        // A Cover row's id ("pol:" + place + ":" + kind) read back; false for anything else.
        private static bool PolicyOf(string id, out string place, out int kind)
        {
            place = null;
            kind = -1;
            string rest = id != null && id.StartsWith("pol:", StringComparison.Ordinal) ? id.Substring(4) : null;
            int at = rest != null ? rest.LastIndexOf(':') : -1;
            if (at <= 0 || !int.TryParse(rest.Substring(at + 1), out kind) || kind < 0 || kind >= CompanyCatalogue.CoverKinds)
            {
                kind = -1;
                return false;
            }
            place = rest.Substring(0, at);
            return true;
        }
    }
}
