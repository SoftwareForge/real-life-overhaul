using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The box's selector: a copy of MyEmployees' "AssignedAddress", the game's own drop-down, kept working (SelectorDrop): the
    /// arrows step without wrapping and go grey at either end, a click on the middle opens the list of every option, typing
    /// filters it. Where the game's drop-down is not as expected, or throws, it is taken apart to the arrow-only selector the
    /// box had before (ArrowsOnly). Costs nothing a frame; a page's selector writes its options once.
    /// </summary>
    public sealed partial class InfoBox
    {
        private const string SelectorPath = "AssignedAddress";

        /// <summary>The white box's selector, whose scripts a copy of the box keeps when it takes the game's off; null if there is none.</summary>
        internal static Transform SelectorIn(Transform whiteBox)
        {
            return whiteBox != null ? whiteBox.Find(SelectorPath) : null;
        }

        /// <summary>A script of the white box's selector: kept on the copy, so that the selector is the game's working drop-down.</summary>
        internal static bool Keeps(MonoBehaviour script, Transform selector)
        {
            return selector != null && script != null && script.transform.IsChildOf(selector);
        }

        // The game's drop-down, live where it fits (SelectorDrop); else the arrow-only selector; else none, and choices are buttons.
        private void PrepareSelector()
        {
            if (_selector == null)
            {
                return;
            }
            if (!SelectorDrop.Off && SelectorDrop.Fits(_selector) && SelectorDrop.Prepare(_selector))
            {
                UiClone.Visible(_selector.GetComponent<CanvasGroup>());
                return;
            }
            if (!ArrowsOnly(_selector))
            {
                UiClone.Fallback("the game's selector is not built as expected, choices are shown as buttons instead");
                UnityEngine.Object.DestroyImmediate(_selector);
                _selector = null;
                return;
            }
            UiClone.Visible(_selector.GetComponent<CanvasGroup>());
        }

        // The arrow-only selector: the game's drop-down without its scripts, two arrow buttons and the box between, which only
        // shows the choice. Its search field goes (its text kept), and the list, the arrow that drops it, its hover and its
        // button. False without the arrows or the field.
        private static bool ArrowsOnly(GameObject selector)
        {
            Transform header = selector.transform.Find("Header");
            Transform middle = header != null ? header.Find("MiddleBox") : null;
            var field = middle != null ? middle.GetComponentInChildren<TMP_InputField>(true) : null;
            if (header == null || header.Find("LeftButton") == null || header.Find("RightButton") == null || field == null || field.textComponent == null)
            {
                return false;
            }
            SelectorDrop.Close(selector);
            var drop = selector.GetComponent<SelectorDrop>();
            if (drop != null)
            {
                UnityEngine.Object.DestroyImmediate(drop);
            }
            UiClone.StripGameScripts(selector, script => Array.IndexOf(AppShell.Harmless, script.GetType().Name) >= 0);   // the drop-down's and its list's
            TMP_Text text = field.textComponent;
            text.gameObject.name = "Choice";
            if (field.placeholder != null)
            {
                field.placeholder.gameObject.SetActive(false);
            }
            UnityEngine.Object.DestroyImmediate(field);
            text.raycastTarget = false;
            Transform options = selector.transform.Find("OptionsPanel");
            if (options != null)
            {
                UnityEngine.Object.DestroyImmediate(options.gameObject);
            }
            Transform arrow = middle.Find("Arrow");
            if (arrow != null)
            {
                UnityEngine.Object.DestroyImmediate(arrow.gameObject);   // "this drops down"
            }
            foreach (MonoBehaviour script in middle.GetComponents<MonoBehaviour>())
            {
                if (script != null && script.GetType().Name == "HoverEffect")
                {
                    UnityEngine.Object.DestroyImmediate(script);
                }
            }
            var open = middle.GetComponent<Button>();
            if (open != null)
            {
                UnityEngine.Object.DestroyImmediate(open);
            }
            header.Find("LeftButton").gameObject.SetActive(true);
            header.Find("RightButton").gameObject.SetActive(true);
            return true;
        }

        /// <summary>
        /// A selector over a fixed number of choices: the game's drop-down, whose middle opens the list of them all. The arrows do
        /// not wrap round: the arrow at either end goes grey. A pick or a step calls <paramref name="changed"/> once.
        /// </summary>
        public bool Selector(int count, int index, Func<int, string> text, Action<int> changed)
        {
            return Selector(count, index, text, changed, null);
        }

        /// <summary>The same in the box, or anywhere else.</summary>
        public bool Selector(int count, int index, Func<int, string> text, Action<int> changed, Transform parent)
        {
            using var own = Timed();
            if (_selector == null || count < 1)
            {
                return false;
            }
            GameObject row = Add(_selector, parent);
            int at = SelectorRules.Clamp(index, count);
            var drop = row.GetComponent<SelectorDrop>();
            if (drop != null && !SelectorDrop.Off && drop.Set(count, at, text, changed))
            {
                return true;
            }
            if (drop != null)
            {
                ArrowsOnly(row);   // the game's drop-down threw: this copy, and every one after it, has arrows only
            }
            Arrows(row, count, at, text, changed);
            return true;
        }

        // The arrow-only selector's steps: the choice written between the arrows, each arrow grey at its end.
        private static void Arrows(GameObject row, int count, int at, Func<int, string> text, Action<int> changed)
        {
            Transform header = row.transform.Find("Header");
            var left = header.Find("LeftButton").GetComponent<Button>();
            var right = header.Find("RightButton").GetComponent<Button>();
            Transform choice = Find(header, "Choice");
            Action show = () =>
            {
                UiClone.Words(choice, text(at));
                if (left != null)
                {
                    left.interactable = SelectorRules.CanBack(at);
                }
                if (right != null)
                {
                    right.interactable = SelectorRules.CanOn(at, count);
                }
            };
            Action<int> step = by =>
            {
                int to = SelectorRules.Step(at, by, count);
                if (to != at)
                {
                    at = to;
                    show();
                    changed(at);
                }
            };
            Hook(header.Find("LeftButton"), () => step(-1));
            Hook(header.Find("RightButton"), () => step(1));
            show();
        }

        /// <summary>The game's arrow is a button inside a button: each gets the click, and loses what it did before.</summary>
        internal static void Hook(Transform arrow, Action click)
        {
            foreach (Button button in arrow.GetComponentsInChildren<Button>(true))
            {
                UiClone.Rewire(button, click);
            }
        }

        private static Transform Find(Transform under, string name)
        {
            foreach (Transform child in under.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }
            return null;
        }
    }
}
