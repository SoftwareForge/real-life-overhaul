using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The box's entries that can be pressed: a list whose entries each open a page of their own. Nothing per frame.</summary>
    public sealed partial class InfoBox
    {
        private const float LinkTint = 0.12f;   // the app's colour behind the entry under the pointer, as strong as behind a current one

        /// <summary>
        /// An <see cref="Entry"/> that runs <paramref name="click"/> when it is pressed: its name underlined as a title's link is, on a tint of the app's colour while the
        /// pointer is on it. Returns the figure's text.
        /// </summary>
        public TMP_Text EntryLink(string title, string figure, string detail, CellTone tone, Action click)
        {
            using var own = Timed();
            TMP_Text value = Entry(title, figure, detail, tone);
            if (click == null)
            {
                return value;
            }
            GameObject entry = value.transform.parent.parent.gameObject;   // the figure stands in the entry's first line
            Button link = entry.GetComponent<Button>() ?? entry.AddComponent<Button>();
            link.enabled = false;   // set up asleep, so it wakes with the tint gone and does not fade it out
            var back = entry.GetComponent<Image>();
            back.color = new Color(_accent.r, _accent.g, _accent.b, LinkTint);
            back.raycastTarget = true;
            link.targetGraphic = back;
            link.transition = Selectable.Transition.ColorTint;
            ColorBlock tint = ColorBlock.defaultColorBlock;
            tint.normalColor = tint.selectedColor = tint.disabledColor = new Color(1f, 1f, 1f, 0f);
            tint.highlightedColor = tint.pressedColor = Color.white;
            link.colors = tint;
            link.navigation = new Navigation { mode = Navigation.Mode.None };
            link.onClick.AddListener(Guard.Listener(() => click()));
            link.enabled = true;
            NameOf(entry).fontStyle |= FontStyles.Underline;
            return value;
        }

        // An entry used again may have been a link: it is cleaned of it, as a header is of its own.
        private static void Unlink(GameObject entry)
        {
            Button link = entry.GetComponent<Button>();
            if (link == null)
            {
                return;
            }
            link.onClick.RemoveAllListeners();
            link.enabled = false;
            entry.GetComponent<Image>().raycastTarget = false;
            NameOf(entry).fontStyle &= ~FontStyles.Underline;
            UiClone.Deselect(entry.transform);   // pressed a moment ago, it is still what the confirm key would press
        }

        private static TMP_Text NameOf(GameObject entry) => entry.transform.GetChild(0).GetChild(0).GetComponent<TMP_Text>();
    }
}
