using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Managers tab's switches by type of business: a row a type the player's managed places have (and one for all of
    /// them), and for the type picked each kind of decision with how many of its managers have it and buttons to give it
    /// to all of them or take it back from all. Picks: "mt:" the page, "mt:type" a type, "mt:*" every business.
    /// </summary>
    public sealed partial class CompanyApp
    {
        private const string TypesPick = "mt:", TypesAll = CompanyDirector.TypeEvery;

        // 0 type, 1 managers of places of that type, 2 how many replace staff.
        private static readonly TableSpec TypeSpec = new TableSpec("Company", "Managers: by type")
            .Column("reallife_mgr_col_type", 640f, TableSort.None, flexible: true)
            .Column("reallife_mgr_col_count", 360f, TableSort.None)
            .Column("reallife_co_col_state", 520f, TableSort.None, right: true);

        private readonly List<string> _typeKeys = new List<string>(16), _typeNames = new List<string>(16);

        // The page of switches by type, when it is picked; false for any other pick.
        private bool WriteTypes(InfoBox box, ref string selected)
        {
            string type = Picked(TypesPick);
            if (type == null)
            {
                return false;
            }
            _spec = TypeSpec;
            ReadTypes();
            TypeRow(TypesAll, CompanyText.T("reallife_mgr_types_all"), ref selected);
            for (int i = 0; i < _typeKeys.Count; i++)
            {
                TypeRow(_typeKeys[i], _typeNames[i], ref selected);
            }
            if (type.Length == 0 || (type != TypesAll && _typeKeys.IndexOf(type) < 0))
            {
                box.Title(CompanyText.T("reallife_mgr_types_title"));
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_co_back", Back);
                box.Note(CompanyText.T(_typeKeys.Count > 0 ? "reallife_mgr_types_what" : "reallife_mgr_types_none"));
                return true;
            }
            WriteType(box, type);
            return true;
        }

        // The types of business the player's managed places have, each once, by name.
        private void ReadTypes()
        {
            _typeKeys.Clear();
            _typeNames.Clear();
            IReadOnlyList<ManagedPlace> all = _director.Managed;
            for (int i = 0; i < all.Count; i++)
            {
                string key = CompanyDirector.TypeOf(all[i]);
                if (key.Length == 0 || _typeKeys.IndexOf(key) >= 0)
                {
                    continue;
                }
                string name = RotaGame.TypeName(all[i].Place.Reg);
                int at = 0;
                while (at < _typeNames.Count && string.Compare(_typeNames[at], name, StringComparison.OrdinalIgnoreCase) <= 0)
                {
                    at++;
                }
                _typeKeys.Insert(at, key);
                _typeNames.Insert(at, name);
            }
        }

        private void TypeRow(string type, string name, ref string selected)
        {
            ManagerTypeCount n = _director.TypeCount(type, ManagerTask.Hiring);
            string state = n.Managers == 0 ? CompanyText.T("reallife_mgr_types_no_manager")
                : CompanyText.T("reallife_mgr_types_hiring", "count", n.Given.ToString(), "all", n.Applicable.ToString());
            Pick(TypesPick + type, name, Of(n.Managers, n.Places), state, string.Empty, 0, ref selected);
        }

        private void WriteType(InfoBox box, string type)
        {
            string name = type == TypesAll ? CompanyText.T("reallife_mgr_types_all") : _typeNames[_typeKeys.IndexOf(type)];
            ManagerTypeCount places = _director.TypeCount(type, ManagerTask.Hiring);
            box.Title(name);
            box.Chip(CompanyText.T("reallife_mgr_chip_count", "count", places.Managers.ToString()), places.Managers > 0 ? CellTone.Green : CellTone.Plain);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_co_back", () => Go(TypesPick));
            if (places.Managers == 0)
            {
                box.Note(CompanyText.T("reallife_mgr_types_none_here"));   // what is set here is still what the first ones start with
            }
            box.Section("reallife_mgr_sec_tasks");
            for (int t = 0; t < (int)ManagerTask.Count; t++)
            {
                ManagerTask task = (ManagerTask)t;
                ManagerTypeCount n = _director.TypeCount(type, task);
                if (!ManagerRules.Has(n.Kinds, task))
                {
                    continue;   // a kind none of these places has (a warehouse sets no prices)
                }
                TypeState state = ManagerTypeRules.State(n.Given, n.Applicable);
                bool starts = _director.TypeStartsWith(type, task);
                // A labelled switch as on a business's own page: on while every manager here has it and new ones start with it.
                string note = n.Applicable == 0 ? CompanyText.T("reallife_mgr_types_note_none")
                    : CompanyText.T("reallife_mgr_types_note", "count", n.Given.ToString(), "all", n.Applicable.ToString());
                note += starts ? string.Empty : " " + CompanyText.T("reallife_mgr_types_start_off");
                bool on = (n.Applicable == 0 || state == TypeState.All) && starts;
                Action<bool> set = v => _director.ManagerTaskSetType(type, task, v);
                if (box.Toggle(TaskKeys[t], note, on, set))
                {
                    continue;
                }
                string what = CompanyText.T(TaskKeys[t]);
                box.Line(n.Applicable == 0 ? CompanyText.T("reallife_mgr_types_given_none", "task", what)
                    : CompanyText.T("reallife_mgr_types_given", "task", what, "count", n.Given.ToString(), "all", n.Applicable.ToString()),
                    state == TypeState.Mixed ? CellTone.Yellow : CellTone.Plain);
                if (!starts)
                {
                    box.Line(CompanyText.T("reallife_mgr_types_start_off"));
                }
                Transform row = box.ButtonRow();
                if (state != TypeState.All || !starts)
                {
                    InfoBox.Button(row, InfoBox.Positive, "reallife_mgr_types_give_all", () => _director.ManagerTaskSetType(type, task, true));
                }
                if (state != TypeState.None || starts)
                {
                    InfoBox.Button(row, InfoBox.Negative, "reallife_mgr_types_take_all", () => _director.ManagerTaskSetType(type, task, false));
                }
            }
            box.Note(CompanyText.T("reallife_mgr_types_later"));
            Meta.Guide.Point(box, "reallife_meta_title_economy_managers");
        }
    }
}
