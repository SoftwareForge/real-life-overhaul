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
    /// (InfoBox.ArrowsOnly). Costs nothing a frame.
    /// </summary>
    public sealed class SelectorDrop : MonoBehaviour
    {
        /// <summary>The game's drop-down did not fit or threw: every selector has arrows only, for the session.</summary>
        internal static bool Off;

        private global::UI.Elements.Dropdown _dropdown;
        private Canvas _list;   // the open list's own canvas (SelectorList)
        private Transform _leftArrow, _rightArrow;
        private Button _left, _right;
        private Action _back, _on;
        private readonly List<string> _options = new List<string>(8);   // the game's drop-down keeps this very list
        private int _count, _at;
        private Action<int> _changed;
        private bool _closing, _stale;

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
                foreach (Button button in selector.transform.Find("Header").GetComponentsInChildren<Button>(true))
                {
                    UiClone.Rewire(button, null);
                }
                var field = selector.transform.Find("Header/MiddleBox").GetComponentInChildren<TMP_InputField>(true);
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
            _count = count;
            _at = at;
            _changed = changed;
            SelectorRules.Options(count, text, _options);
            bool fed = false;
            UiClone.Safe(() =>
            {
                if (_dropdown == null)
                {
                    Bind();
                    _dropdown = GetComponent<global::UI.Elements.Dropdown>();
                    _list = _dropdown.optionsPanelRect.GetComponent<Canvas>();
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
            _back = () => Step(-1);
            _on = () => Step(1);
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
            bool fed = false;
            UiClone.Safe(() =>
            {
                _dropdown.SetOptions(_options, false, to);
                fed = true;
            });
            Arrows();
            if (!fed)
            {
                Broken("threw when an arrow was pressed");
            }
            _at = to;
            Grey();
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
            _changed?.Invoke(i);
        }

        // The middle was clicked and the list is on: over the box's masks, whatever the canvas kept.
        private void Middle()
        {
            SelectorList.Above(_list);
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
            if (_dropdown == null)
            {
                return;
            }
            UiClone.Safe(() =>
            {
                var current = global::UI.Elements.Dropdown.currentDropdown;
                bool open = _dropdown.optionsPanelRect != null && _dropdown.optionsPanelRect.gameObject.activeInHierarchy;
                if (current == _dropdown || open || _stale)
                {
                    _closing = true;   // the game picks what was typed as it closes: not the page's change
                    try
                    {
                        _dropdown.HideOptions();
                    }
                    finally
                    {
                        _closing = false;
                    }
                    if (current != null && current != _dropdown)
                    {
                        global::UI.Elements.Dropdown.currentDropdown = current;   // HideOptions forgets any current one
                    }
                }
            });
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

    /// <summary>
    /// On a selector's list: a canvas of its own just over the one the box is drawn by, so that no mask of the box's scroll view
    /// cuts the open list, and a raycaster, so that it takes the pointer. Set as the list comes on. Costs nothing a frame.
    /// </summary>
    public sealed class SelectorList : MonoBehaviour
    {
        private void OnEnable()
        {
            UiClone.Safe(() => Above(GetComponent<Canvas>()));
        }

        /// <summary>The list's canvas sorted on its own, one over the nearest canvas above it that sorts (an engine canvas switched off does not keep it).</summary>
        internal static void Above(Canvas canvas)
        {
            if (canvas == null || !canvas.isActiveAndEnabled)
            {
                return;
            }
            Canvas over = null;
            for (Transform t = canvas.transform.parent; t != null && over == null; t = t.parent)
            {
                var c = t.GetComponent<Canvas>();
                over = c != null && c.isActiveAndEnabled && (c.overrideSorting || c.isRootCanvas) ? c : null;
            }
            canvas.overrideSorting = true;
            if (over != null)
            {
                canvas.sortingLayerID = over.sortingLayerID;
                canvas.sortingOrder = over.sortingOrder + 1;
                canvas.additionalShaderChannels |= over.additionalShaderChannels;
            }
        }
    }
}
