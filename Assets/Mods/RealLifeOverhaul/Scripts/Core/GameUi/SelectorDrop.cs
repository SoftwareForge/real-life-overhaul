using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// On a copy of the white box's selector: the game's own drop-down (UI.Elements.Dropdown) kept whole and given the page's
    /// options. A click on its middle opens the list of all of them, typing filters it, and a pick is the page's change as an
    /// arrow's step is. The arrows stay the mod's (no wrap, grey at either end, SelectorRules): the game wires its own wrapping
    /// ones on every SetOptions and pick, so they are made the mod's again after each. Every call into the game's class is
    /// behind the guard; a drop-down that does not fit or throws is said once, and every selector after it has arrows only
    /// (InfoBox.ArrowsOnly). Costs nothing a frame; a pick reaches the page a frame later (SelectorDrop.Late).
    /// </summary>
    public sealed partial class SelectorDrop : MonoBehaviour
    {
        /// <summary>The game's drop-down did not fit or threw: every selector has arrows only, for the session.</summary>
        internal static bool Off;

        private global::UI.Elements.Dropdown _dropdown;
        private Canvas _list;   // the open list's own canvas (SelectorList)
        private Transform _leftArrow, _rightArrow;
        private Button _left, _right;
        private Action _back, _on;
        private readonly List<string> _options = new List<string>(8);   // the game's drop-down keeps this very list
        private readonly List<string> _written = new List<string>(8);   // the page's words, into _options only once all are written
        private int _count, _at;
        private Action<int> _changed;
        private bool _closing, _stale;
        private TMP_InputField _field;           // the game's search field
        private ScrollRect _scroll;              // the scroll the selector stands in, watched while the list is open
        private Vector2 _scrolledFrom;
        private UnityAction<Vector2> _scrolled;
        private CanvasGroup _fade;               // the game's fade of the list
        private global::UI.Elements.DropdownOptionScrollerController _scroller;

        /// <summary>Says once that the game's drop-down cannot be used, and why.</summary>
        internal static void Broken(string why)
        {
            if (!Off)
            {
                Off = true;
                UiClone.Fallback("the game's selector " + why + ", so choices have arrows only");
            }
        }

        /// <summary>
        /// True if the sleeping template is the game's drop-down with the parts it uses and nothing of it leads out of it (the rest
        /// of the copied app is destroyed after this, and a copy of the white box alone would still lead to the game's app).
        /// </summary>
        internal static bool Fits(GameObject selector)
        {
            string why = "threw while it was looked at";
            UiClone.Safe(() =>
            {
                var dropdown = selector.GetComponent<global::UI.Elements.Dropdown>();
                Transform header = selector.transform.Find("Header");
                Transform middle = header != null ? header.Find("MiddleBox") : null;
                Transform panel = selector.transform.Find("OptionsPanel");
                var field = middle != null ? middle.GetComponentInChildren<TMP_InputField>(true) : null;
                RectTransform list = dropdown != null ? dropdown.optionsPanelRect : null;
                if (dropdown == null)
                {
                    why = "has no drop-down script";
                }
                else if (header == null || header.Find("LeftButton") == null || header.Find("RightButton") == null || middle == null || middle.GetComponent<Button>() == null)
                {
                    why = "has no arrows or no middle";
                }
                else if (field == null || field.textComponent == null || !(field.placeholder is TMP_Text))
                {
                    why = "has no search field";
                }
                else if (Own<TMP_InputField>(dropdown, "selectedOptionInputField") != field)
                {
                    why = "searches in another field than the one in its middle";
                }
                else if (panel == null || list == null || !list.IsChildOf(panel))
                {
                    why = "has no list";
                }
                else
                {
                    why = Outside(dropdown, selector.transform, false) ?? Outside(list.GetComponentInChildren<global::UI.Elements.DropdownOptionScrollerController>(true), selector.transform, true)
                          ?? Outside(field, selector.transform, true);
                }
            });
            if (why != null)
            {
                Broken(why);
            }
            return why == null;
        }

        // A field of the game's drop-down the mod reads but the game keeps to itself; null if it is not there (any more).
        private static T Own<T>(global::UI.Elements.Dropdown dropdown, string name) where T : class
        {
            return typeof(global::UI.Elements.Dropdown).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(dropdown) as T;
        }

        // The first reference of a script that leads out of the selector, as words; null if none does. A UnityEvent's saved calls
        // count too, but the drop-down's own events, which Prepare makes new.
        private static string Outside(Component script, Transform root, bool events)
        {
            if (script == null)
            {
                return "has no list of options";
            }
            for (Type type = script.GetType(); type != null && type != typeof(MonoBehaviour) && type != typeof(object); type = type.BaseType)
            {
                foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    object value = f.GetValue(script);
                    if (value is UnityEngine.Object thing ? Away(thing, root) : events && value is UnityEventBase e && Leads(e, root))
                    {
                        return "leads out of itself (" + type.Name + "." + f.Name + ")";
                    }
                }
            }
            return null;
        }

        private static bool Leads(UnityEventBase e, Transform root)
        {
            for (int i = 0; i < e.GetPersistentEventCount(); i++)
            {
                if (Away(e.GetPersistentTarget(i), root))
                {
                    return true;
                }
            }
            return false;
        }

        // An object of the scene outside the selector (an asset, such as a prefab or a sprite, is no one's).
        private static bool Away(UnityEngine.Object thing, Transform root)
        {
            if (thing == null)
            {
                return false;
            }
            Transform at = thing is Component c ? c.transform : thing is GameObject g ? g.transform : null;
            return at != null && at.gameObject.scene.IsValid() && !at.IsChildOf(root);
        }

        /// <summary>
        /// Readies the sleeping template: no saved call left on its header's buttons (the game's script and the mod wire them), its
        /// header text cut as the arrow-only selector's is, the list a canvas of its own, and the copy its SelectorDrop.
        /// </summary>
        internal static bool Prepare(GameObject selector)
        {
            bool ready = false;
            UiClone.Safe(() =>
            {
                var dropdown = selector.GetComponent<global::UI.Elements.Dropdown>();
                dropdown.onOptionSelected = new UnityEvent<int>();
                dropdown.onSearchTextChanged = new UnityEvent<string>();
                dropdown.onMiddleBoxClicked = new UnityEvent();
                Transform header = selector.transform.Find("Header");
                foreach (Button button in header.GetComponentsInChildren<Button>(true))
                {
                    UiClone.Rewire(button, null);
                }
                header.Find("LeftButton").gameObject.SetActive(true);
                header.Find("RightButton").gameObject.SetActive(true);
                var field = header.Find("MiddleBox").GetComponentInChildren<TMP_InputField>(true);
                // Copied from the live app with whatever was typed there: emptied by the first SetOptions, the game would show the list.
                field.SetTextWithoutNotify(string.Empty);
                var shown = (TMP_Text)field.placeholder;   // the game's header writes the choice into the search field's placeholder
                shown.textWrappingMode = field.textComponent.textWrappingMode;
                shown.overflowMode = field.textComponent.overflowMode;
                GameObject list = dropdown.optionsPanelRect.gameObject;
                if (list.GetComponent<Canvas>() == null)
                {
                    list.AddComponent<Canvas>();
                }
                if (list.GetComponent<GraphicRaycaster>() == null)
                {
                    list.AddComponent<GraphicRaycaster>();
                }
                list.AddComponent<SelectorList>();   // after the canvas: it sets the canvas up as it comes on
                selector.AddComponent<SelectorDrop>();
                ready = true;
            });
            if (!ready)
            {
                Broken("threw while it was readied");
            }
            return ready;
        }

        /// <summary>Gives the game's drop-down this page's options and choice. False if it threw: the caller gives the row arrows only.</summary>
        internal bool Set(int count, int at, Func<int, string> text, Action<int> changed)
        {
            Close();   // a row laid aside with its list left open behind a closed app
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            SelectorRules.Options(count, text, _written);   // a page's words that throw leave the game's list as it was
            _count = count;
            _at = at;
            _changed = changed;
            _options.Clear();
            _options.AddRange(_written);
            bool fed = false;
            UiClone.Safe(() =>
            {
                if (_dropdown == null)
                {
                    Bind();
                    _dropdown = GetComponent<global::UI.Elements.Dropdown>();
                    _list = _dropdown.optionsPanelRect.GetComponent<Canvas>();
                    _fade = Own<CanvasGroup>(_dropdown, "optionsCanvasGroup");
                    _scroller = Own<global::UI.Elements.DropdownOptionScrollerController>(_dropdown, "optionScrollerController");
                    var shown = _dropdown.optionsPanelRect.GetComponent<SelectorList>();
                    if (shown != null)
                    {
                        shown.Drop = this;
                    }
                }
                _dropdown.onOptionSelected = new UnityEvent<int>();   // the last page's listener goes
                _dropdown.onOptionSelected.AddListener(i => UiClone.Safe(() => Picked(i)));
                _dropdown.onMiddleBoxClicked = new UnityEvent();
                _dropdown.onMiddleBoxClicked.AddListener(() => UiClone.Safe(Middle));
                _dropdown.SetOptions(_options, false, at);
                fed = true;
            });
            if (!fed)
            {
                Broken("threw when it was given its options");
                return false;
            }
            Arrows();
            Told(started);
            return true;
        }

        // The mod's parts of the copy, found once.
        private void Bind()
        {
            Transform header = transform.Find("Header");
            _leftArrow = header.Find("LeftButton");
            _rightArrow = header.Find("RightButton");
            _left = _leftArrow.GetComponent<Button>();
            _right = _rightArrow.GetComponent<Button>();
            _field = header.Find("MiddleBox").GetComponentInChildren<TMP_InputField>(true);
            _back = () => Step(-1);
            _on = () => Step(1);
            _scrolled = v => UiClone.Safe(Scrolled);
        }

        // The arrows the mod's: each of the game's arrow buttons (a button inside a button) loses the game's wrapping call.
        private void Arrows()
        {
            InfoBox.Hook(_leftArrow, _back);
            InfoBox.Hook(_rightArrow, _on);
            Grey();
        }

        private void Grey()
        {
            if (_left != null)
            {
                _left.interactable = SelectorRules.CanBack(_at);
            }
            if (_right != null)
            {
                _right.interactable = SelectorRules.CanOn(_at, _count);
            }
        }

        // An arrow: the game's drop-down marks the new choice in its header and list; the page is told as for a pick.
        private void Step(int by)
        {
            int to = SelectorRules.Step(_at, by, _count);
            if (to == _at)
            {
                return;
            }
            Close();   // an open or abandoned search goes first: emptied by SetOptions, the game would show the list again
            bool fed = false;
            UiClone.Safe(() =>
            {
                _dropdown.SetOptions(_options, false, to);
                fed = true;
            });
            _at = to;
            Arrows();
            if (!fed)
            {
                Broken("threw when an arrow was pressed");
            }
            _changed?.Invoke(to);
        }

        // A pick from the list: the game's SelectOption has wired its own arrows again with the options.
        private void Picked(int i)
        {
            Arrows();
            if (_closing || !SelectorRules.Changes(_at, i, _count))
            {
                return;
            }
            _at = i;
            Grey();
            Later(i);   // SelectorDrop.Late: after the game's pick has returned
        }

        // The middle was clicked and the list is on: over the box's masks, whatever the canvas kept.
        private void Middle()
        {
            SelectorList.Above(_list);
            if (_list != null && _list.isActiveAndEnabled)
            {
                Watch();
                StartCoroutine(Guard.Routine(Chosen()));
            }
        }

        // With a controller in, the game does not scroll the opened list to the choice: done once the list is sized.
        private IEnumerator Chosen()
        {
            yield return null;
            yield return null;   // the game sizes the list a frame after it opens; its coroutine and this one run in no set order
            UiClone.Safe(() =>
            {
                if (_scroller != null && _list != null && _list.isActiveAndEnabled && _field != null && string.IsNullOrEmpty(_field.text))
                {
                    _scroller.ScrollToSelectedOption(_at);
                }
            });
        }

        /// <summary>The list is open: a scroll of what the selector stands in closes it (it would float over the card's head or foot).</summary>
        internal void Watch()
        {
            Unwatch();
            for (Transform t = transform.parent; t != null && _scroll == null; t = t.parent)
            {
                _scroll = t.GetComponent<ScrollRect>();
            }
            if (_scroll == null || _scroll.content == null || _scrolled == null)
            {
                _scroll = null;
                return;
            }
            _scrolledFrom = _scroll.content.anchoredPosition;
            _scroll.onValueChanged.AddListener(_scrolled);
        }

        internal void Unwatch()
        {
            if (_scroll != null)
            {
                _scroll.onValueChanged.RemoveListener(_scrolled);
            }
            _scroll = null;
        }

        // The scroll moved (not only laid out again): the open list closes.
        private void Scrolled()
        {
            if (_scroll != null && _scroll.content != null && (_scroll.content.anchoredPosition - _scrolledFrom).sqrMagnitude > 1f)
            {
                Close();
            }
        }

        /// <summary>Closes the selector's list if it is open, or was left open behind its app: before its page lays it aside, while awake.</summary>
        internal static void Close(GameObject row)
        {
            SelectorDrop drop = row != null ? row.GetComponent<SelectorDrop>() : null;
            if (drop != null)
            {
                drop.Close();
            }
        }

        private void Close()
        {
            Unwatch();
            if (_dropdown == null)
            {
                return;
            }
            bool synced = false;
            UiClone.Safe(() =>
            {
                var current = global::UI.Elements.Dropdown.currentDropdown;
                bool open = _dropdown.optionsPanelRect != null && _dropdown.optionsPanelRect.gameObject.activeInHierarchy;
                bool typed = _field != null && !string.IsNullOrEmpty(_field.text);   // a search left behind with a click elsewhere
                if (current == _dropdown || open || _stale || typed)
                {
                    _closing = true;   // not the page's change, whatever the game does as it closes
                    try
                    {
                        if (typed)
                        {
                            // Emptied (here, or by the next SetOptions) the game's search shows the list again and, a frame later,
                            // takes the keys: emptied now, before anything is picked from it, and that showing stopped at once.
                            _dropdown.ResetSearch();
                            _dropdown.StopAllCoroutines();
                        }
                        _dropdown.HideOptions();
                    }
                    finally
                    {
                        _closing = false;
                    }
                    UiClone.Deselect(transform);
                    if (current != null && current != _dropdown && current.optionsPanelRect != null && current.optionsPanelRect.gameObject.activeInHierarchy)
                    {
                        global::UI.Elements.Dropdown.currentDropdown = current;   // HideOptions forgets any current one
                    }
                }
                if (_dropdown.SelectedOptionIndex != _at)
                {
                    _dropdown.SetOptions(_options, false, _at);   // the header back to the page's choice
                    synced = true;
                }
            });
            if (synced)
            {
                Arrows();
            }
            _stale = false;
            if (_list != null)
            {
                _list.enabled = true;
            }
        }

        // Switched off with its app: the game's current drop-down is let go of and the list hidden; it is closed when the app
        // shows again (Shut), as nothing is switched on or off while the engine switches the app off.
        private void OnDisable()
        {
            if (_dropdown == null)
            {
                return;
            }
            UiClone.Safe(() =>
            {
                if (global::UI.Elements.Dropdown.currentDropdown == _dropdown)
                {
                    global::UI.Elements.Dropdown.currentDropdown = null;
                    _stale = true;
                    if (_list != null)
                    {
                        _list.enabled = false;
                    }
                    if (_fade != null)
                    {
                        _fade.alpha = 0f;   // the list's graphics fall back to the box's canvas with its own off: unseen as well
                    }
                }
            });
        }

        private void OnEnable()
        {
            if (_stale)
            {
                StartCoroutine(Guard.Routine(Shut()));
            }
        }

        private IEnumerator Shut()
        {
            yield return null;
            if (_stale)
            {
                Close();
            }
        }
    }
}
