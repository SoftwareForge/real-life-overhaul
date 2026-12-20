using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Localizor;
using TMPro;
using UI.Components;
using UI.Smartphone.Apps.MyEmployees;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// MyEmployees' filter panel (the funnel button, its badge and the window of switches in groups), copied with the frame and
    /// filled with the switches a table names (FilterPanelSpec). Taken before the copy loses the game's scripts: a group is a
    /// copy of one of the game's categories, a switch a copy of the game's switch without its script. Anything built otherwise
    /// is said once and the tables keep their drop-downs.
    /// </summary>
    public sealed partial class TableFilterPanel
    {
        public const string PanelName = "RloFilterPanel", ButtonName = "RloFilterButton";   // never a name of the game's: KeepOnly keeps only ours
        private const float Top = 230f, GameWidth = 720f;   // the panel starts under the drop-downs' row, so the funnel stays in reach

        private GameObject _panel;
        private GameObject _button;
        private global::UI.Elements.Badge _badge;
        private Transform _groupTemplate, _groupParent, _switchTemplate;
        private string _labelPath, _contentPath, _togglePath, _switchLabelPath;   // inside a group and inside a switch
        private FilterPanelSpec _builtFor, _spec;
        private float _width;
        private int _opened = -1;   // PhoneApp.OpenCount when last shown
        private IList<ulong> _rows;
        private Action _changed;
        private readonly List<GameObject> _groups = new List<GameObject>(4);
        private readonly List<Toggle> _toggles = new List<Toggle>(16);
        private readonly List<TMP_Text> _labels = new List<TMP_Text>(16);
        private readonly List<int> _groupOf = new List<int>(16), _indexOf = new List<int>(16);
        private static bool _missing, _described;   // the game's panel was not as expected (said once, not looked for again); its hierarchy logged

        /// <summary>
        /// The copy's panel, taken from <paramref name="rootCopy"/> (a sleeping copy of <paramref name="myEmployees"/> with its
        /// scripts still on); null, said once, if the game's is built otherwise.
        /// </summary>
        internal static TableFilterPanel Take(GameObject myEmployees, GameObject rootCopy)
        {
            if (_missing)
            {
                return null;   // said already; every app shell is built from the same game frame
            }
            try
            {
                var app = myEmployees != null ? myEmployees.GetComponent<MyEmployees>() : null;
                var toggles = Field<global::UI.Elements.TogglePanel>(app, "employeeFilterPanel");
                GameObject livePanel = toggles != null ? Field<GameObject>(toggles, "panel") : null;
                var badge = Field<global::UI.Elements.Badge>(app, "filterBadge");
                var controller = livePanel != null ? livePanel.GetComponentInChildren<EmployeeFilterController>(true) : null;
                if (controller == null && toggles != null)
                {
                    controller = toggles.GetComponentInChildren<EmployeeFilterController>(true);
                }
                var prefab = controller != null ? Field<GameObject>(controller, "togglePrefab") : null;
                var category = livePanel != null ? livePanel.GetComponentInChildren<CollapsibleFilterCategory>(true) : null;
                GameObject content = category != null ? Field<GameObject>(category, "content") : null;
                Component label = category != null ? Field<Component>(category, "label") : null;
                Transform funnel = badge != null ? ButtonAbove(badge.transform) : null;
                Transform root = myEmployees != null ? myEmployees.transform : null;
                Transform right = rootCopy != null ? rootCopy.transform.Find("Layout 30-70/Right") : null;
                Transform panel = Copy(root, livePanel, rootCopy), button = Copy(root, funnel, rootCopy), group = Copy(root, category, rootCopy);
                if (prefab == null || content == null || label == null || right == null || panel == null || button == null || group == null || badge == null
                    || !group.IsChildOf(panel))
                {
                    _missing = true;
                    UiClone.Fallback("the game's employee filter panel is not built as expected (panel " + (panel != null) + ", funnel " + (button != null) + ", group "
                                     + (group != null) + ", switch " + (prefab != null) + "), so the tables keep their drop-downs");
                    return null;
                }
                var made = new TableFilterPanel
                {
                    _panel = panel.gameObject,
                    _button = button.gameObject,
                    _badge = Copy(root, badge, rootCopy)?.GetComponent<global::UI.Elements.Badge>(),
                    _groupTemplate = group,
                    _groupParent = group.parent,
                    _labelPath = PathIn(category.transform, label.transform),
                    _contentPath = PathIn(category.transform, content.transform)
                };
                bool switched = made.TakeSwitch(prefab);   // read whatever else is missing, so the line below names every part
                if (made._labelPath == null || made._contentPath == null || !switched)
                {
                    _missing = true;
                    UiClone.Fallback("the game's filter categories or switches are not built as expected (label " + (made._labelPath != null) + ", content "
                                     + (made._contentPath != null) + ", switch " + (made._togglePath != null) + ", switch label " + (made._switchLabelPath != null)
                                     + "; the switch holds " + Scripts(prefab) + "), so the tables keep their drop-downs");
                    if (Meta.Dev.Verbose)
                    {
                        AppShell.Logger?.Info("Game UI: the employee filter panel not taken: " + Describe(panel, 3));
                    }
                    return null;
                }
                made.Trim(root, controller, rootCopy);
                if (Meta.Dev.Verbose && !_described)
                {
                    _described = true;
                    AppShell.Logger?.Info("Game UI: the employee filter panel taken: " + Describe(panel, 2) + "; funnel " + Describe(button, 0));
                }
                if (!button.IsChildOf(panel))
                {
                    button.SetParent(right, true);
                    button.name = ButtonName;
                }
                panel.SetParent(right, true);
                panel.name = PanelName;
                made._width = WidthOf(livePanel);
                made.Fit();
                Transform close = panel.Find("Headline/CloseButton");
                if (close != null)
                {
                    UiClone.Rewire(close, made.Close);   // its own listener went with the game's panel script
                }
                panel.gameObject.SetActive(false);
                button.gameObject.SetActive(false);
                UiClone.Rewire(button, () => made.Flip());
                return made;
            }
            catch (Exception e)
            {
                AppShell.Logger?.Error(e);
                _missing = true;
                UiClone.Fallback("the game's employee filter panel could not be taken, so the tables keep their drop-downs");
                return null;
            }
        }

        /// <summary>Shows the funnel with the switches of <paramref name="spec"/>, each with the number of rows that carry it.</summary>
        public void Show(FilterPanelSpec spec, IList<ulong> rows, Action changed, int drops)
        {
            PlaceButton(drops);
            if (_opened != PhoneApp.OpenCount)
            {
                _opened = PhoneApp.OpenCount;
                _panel.SetActive(false);   // an app opened since (this one again included): the panel starts shut, as the game's does
            }
            _spec = spec;
            _rows = rows;
            _changed = changed;
            if (!ReferenceEquals(_builtFor, spec))
            {
                Build(spec);
            }
            Write();
            _button.SetActive(true);
        }

        public void Hide()
        {
            if (_button != null)
            {
                _button.SetActive(false);
            }
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void Close()
        {
            _panel.SetActive(false);
        }

        // At the frame's right edge, as wide as the game's, from under the drop-downs to the bottom.
        private void Fit()
        {
            var rect = _panel.transform as RectTransform;
            if (rect == null)
            {
                return;
            }
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(_width, -Top);
            rect.anchoredPosition = new Vector2(FilterDrop.Right, -Top);
        }

        // The funnel in the drop-downs' row, left of every drop-down the table can have: never on the table's tick box.
        private void PlaceButton(int drops)
        {
            var rect = _button.transform as RectTransform;
            if (rect == null)
            {
                return;
            }
            Vector2 size = rect.rect.size;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = FilterDrop.LeftOf(drops, size.y);
        }

        private static float WidthOf(GameObject live)
        {
            var rect = live != null ? live.transform as RectTransform : null;
            float width = rect != null ? rect.rect.width : 0f;
            return width > 1f ? width : GameWidth;
        }

        private void Flip()
        {
            _panel.SetActive(!_panel.activeSelf);
            if (_panel.activeSelf)
            {
                _panel.transform.SetAsLastSibling();   // over the table
            }
        }

        // The game's switch, copied asleep inside the panel without its script: its toggle and its words are kept.
        private bool TakeSwitch(GameObject prefab)
        {
            GameObject made = UnityEngine.Object.Instantiate(prefab, _panel.transform, false);
            made.SetActive(false);
            made.name = "SwitchTemplate";
            MonoBehaviour script = null;
            foreach (MonoBehaviour m in made.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (m != null && Derives(m.GetType(), "BaseFilterToggle`1"))
                {
                    script = m;
                    break;
                }
            }
            var toggle = script != null ? Field<Toggle>(script, "toggle") : null;
            Component words = script != null ? Field<Component>(script, "label") : null;
            if (toggle == null)
            {
                toggle = made.GetComponentInChildren<Toggle>(true);   // the game's plain switch (BlueToggleWithLabel): the filter script is added at run time
            }
            if (words == null)
            {
                words = made.GetComponentInChildren<TMP_Text>(true);
            }
            _togglePath = toggle != null ? PathIn(made.transform, toggle.transform) : null;
            _switchLabelPath = words != null ? PathIn(made.transform, words.transform) : null;
            if (script != null)
            {
                UnityEngine.Object.DestroyImmediate(script);
            }
            UiClone.StripGameScripts(made, m => Array.IndexOf(AppShell.Harmless, m.GetType().Name) >= 0);
            _switchTemplate = made.transform;
            return _togglePath != null && _switchLabelPath != null;
        }

        // The copy keeps one category asleep as the template: the others, the game's own switches, its search and its orders go.
        private void Trim(Transform root, EmployeeFilterController controller, GameObject rootCopy)
        {
            foreach (CollapsibleFilterCategory other in _panel.GetComponentsInChildren<CollapsibleFilterCategory>(true))
            {
                if (other != null && other.transform != _groupTemplate)
                {
                    UnityEngine.Object.DestroyImmediate(other.gameObject);
                }
            }
            Transform content = _groupTemplate.Find(_contentPath);
            for (int i = content != null ? content.childCount - 1 : -1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
            }
            var toggleAll = Field<Toggle>(_groupTemplate.GetComponent<CollapsibleFilterCategory>(), "toggleAll");
            if (toggleAll != null)
            {
                toggleAll.gameObject.SetActive(false);
            }
            _groupTemplate.gameObject.SetActive(false);
            Hide(Copy(root, Field<Component>(controller, "searchField"), rootCopy));
            if (Field<object>(controller, "sortToggles") is Array sorts)
            {
                foreach (object sort in sorts)
                {
                    Hide(Copy(root, sort as Component, rootCopy));
                }
            }
            Transform clear = Copy(root, Field<Component>(controller, "clearFiltersButton"), rootCopy);
            if (clear != null)
            {
                UiClone.Rewire(clear, Clear);
            }
        }

        private void Build(FilterPanelSpec spec)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(_groups[i]);
            }
            _groups.Clear();
            _toggles.Clear();
            _labels.Clear();
            _groupOf.Clear();
            _indexOf.Clear();
            for (int g = 0; g < spec.Groups; g++)
            {
                GameObject group = UnityEngine.Object.Instantiate(_groupTemplate.gameObject, _groupParent, false);
                group.name = "Group" + g;
                group.SetActive(true);
                _groups.Add(group);
                UiClone.Key(group.transform.Find(_labelPath), spec.HeadingKey(g));
                Transform content = group.transform.Find(_contentPath);
                for (int i = 0; i < spec.SwitchesIn(g); i++)
                {
                    GameObject made = UnityEngine.Object.Instantiate(_switchTemplate.gameObject, content, false);
                    made.name = "Switch" + i;
                    made.SetActive(true);
                    var toggle = made.transform.Find(_togglePath)?.GetComponent<Toggle>() ?? made.GetComponent<Toggle>();
                    Transform words = made.transform.Find(_switchLabelPath);
                    if (toggle == null)
                    {
                        continue;
                    }
                    int at = g, index = i;
                    toggle.onValueChanged = new Toggle.ToggleEvent();
                    toggle.onValueChanged.AddListener(on => UiClone.Safe(() => Switched(at, index, on)));
                    _toggles.Add(toggle);
                    _labels.Add(words != null ? words.GetComponent<TMP_Text>() : null);
                    _groupOf.Add(g);
                    _indexOf.Add(i);
                }
            }
            _builtFor = spec;
        }

        private void Write()
        {
            for (int k = 0; k < _toggles.Count; k++)
            {
                int g = _groupOf[k], i = _indexOf[k];
                _toggles[k].SetIsOnWithoutNotify(_spec.IsOn(g, i));
                int count = FilterPanelRules.Count(_spec, _rows, g, i);
                UiClone.Words(_labels[k], _spec.SwitchKey(g, i).GetLocalization() + " (" + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
            }
            Badge();
        }

        private void Switched(int group, int index, bool on)
        {
            _spec.Set(group, index, on);
            Badge();
            _changed?.Invoke();
        }

        private void Clear()
        {
            if (_spec == null)
            {
                return;
            }
            _spec.Clear();
            Write();
            _changed?.Invoke();
        }

        private void Badge()
        {
            if (_badge != null)
            {
                _badge.UpdateBadge(_spec.OnCount);
            }
        }

        private static void Hide(Transform t)
        {
            if (t != null)
            {
                t.gameObject.SetActive(false);
            }
        }
    }
}
