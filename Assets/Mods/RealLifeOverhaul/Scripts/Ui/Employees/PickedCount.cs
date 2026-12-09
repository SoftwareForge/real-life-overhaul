using System;
using System.Collections;
using BAModAPI;
using TMPro;
using UI;
using UI.Load;
using UI.Smartphone.Apps.MyEmployees;
using UnityEngine;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The game's own My Employees shows how many people are picked for a mass action: the count goes before the words of the
    /// mass actions' drop-down ("17 picked · Mass actions") while nothing is chosen in it, on Employees and Candidates alike.
    /// The game's list of the picked is only read; when the game writes the label again, its words are taken up again.
    /// COST: no Update; a quarter-second real-time timer (a few reference reads) while My Employees is open.
    /// </summary>
    public sealed class PickedCount : MonoBehaviour
    {
        internal static readonly FeatureGuard Shown = Guard.For(null, "PickedCount", typeof(PickedCount));

        public static IModLogger Logger;

        private TMP_Text _label;
        private string _basis, _written;

        private void Awake()
        {
            StartCoroutine(Guard.Routine(Tick()));
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(0.25f);
            while (true)
            {
                yield return wait;
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    Guard.Fail(Shown, e, this);
                }
            }
        }

        private void Step()
        {
            if (Shown.Off || GameContract.PickedCountPart.Off)
            {
                Restore();
                return;
            }
            if (SaveGameManager.Current == null || LoadScene.isLoading)
            {
                return;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            MyEmployeesMassActionsUI ui = uis != null && uis.fullMenu != null && uis.fullMenu.myEmployees != null ? uis.fullMenu.myEmployees.massActionsUI : null;
            if (ui == null || !ui.isActiveAndEnabled)
            {
                return;
            }
            var drop = GameContract.PickedDrop.Field?.GetValue(ui) as global::UI.Elements.Dropdown;
            TMP_Text label = drop != null ? GameContract.PickedLabel.Field?.GetValue(drop) as TMP_Text : null;
            if (label == null)
            {
                return;
            }
            if (label != _label)
            {
                _label = label;
                _basis = label.text;
                _written = null;
            }
            string shown = label.text;
            _basis = PickedCountRules.Basis(shown, _written, _basis);
            int count = drop.SelectedOptionIndex == -1 && MyEmployeesMassActionsUI.massActionSelectedEmployees != null
                ? MyEmployeesMassActionsUI.massActionSelectedEmployees.Count : 0;
            string wanted = PickedCountRules.Wanted(_basis, count, count > 0 ? UiText.Fill("reallife_staff_picked_count", "count", count.ToString()) : null);
            if (shown != wanted)
            {
                label.text = wanted;
            }
            _written = wanted;
        }

        // Switched off: the game's own words back, if the label still reads ours.
        private void Restore()
        {
            if (_label != null && _written != null && _label.text == _written)
            {
                _label.text = _basis;
            }
            _label = null;
            _written = null;
        }
    }
}
