using System;
using Localizor.LanguageChangeEvent;
using TMPro;
using Tooltip;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game's own tooltip on a cell of a game-look table (<see cref="DataTable"/>): when the cell's text is cut with dots,
    /// the pointer resting on it shows the column's title as the header and the whole text under it, after the game's tenth
    /// of a second (TooltipTarget). A text that fits shows nothing: the cut is the text engine's own (isTextTruncated), read
    /// as the pointer comes, so a resize that lets the text fit needs nothing. Put on each cell of the row pattern once
    /// (<see cref="On"/>, AppShell.PrepareRow), so every pooled row has one; the row hands it its words as it writes them
    /// (DataCellView.SetData), and words that change under the pointer start the tooltip again. The cell takes the pointer
    /// for the hover only: it has no handler of a press, a click, a drag or the wheel, so those still go up to the row's
    /// button and the scroller. Cost: nothing a frame; two strings kept per write, the cut read as the pointer comes.
    /// </summary>
    internal sealed partial class CellTip : TooltipTarget, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly FeatureGuard TipGuard = Guard.For(null, "CellTip", typeof(CellTip));   // the pointer's and the game's tooltip's calls

        private TMP_Text _label;
        private string _title;   // the column's title key, or null for a line of words
        private string _text;    // the words the cell shows
        private bool _over;      // the pointer is on the cell

        /// <summary>Gives a row pattern's cell its tip, once, and lets its text take the pointer.</summary>
        public static void On(TMP_Text text)
        {
            if (text == null)
            {
                return;
            }
            text.raycastTarget = true;   // for the hover; a click goes on up to the row's button
            if (text.GetComponent<CellTip>() == null)
            {
                text.gameObject.AddComponent<CellTip>();
            }
        }

        /// <summary>The words the cell shows now and its column's title; under the pointer, new words start the tooltip again.</summary>
        public void Set(string title, string text)
        {
            bool changed = _over && (!string.Equals(text, _text, StringComparison.Ordinal) || !string.Equals(title, _title, StringComparison.Ordinal));
            _title = title;
            _text = text;
            if (!changed || TipGuard.Off)
            {
                return;
            }
            try
            {
                Hide();   // never the old words
                OnPointerEnter(null);
            }
            catch (Exception e)
            {
                Guard.Fail(TipGuard, e);   // the tip's fault, not the row's
            }
        }

        public new void OnPointerEnter(PointerEventData eventData)
        {
            if (TipGuard.Off)
            {
                return;
            }
            try
            {
                _over = true;
                if (isActiveAndEnabled && Wants(Cut(), _text))
                {
                    base.OnPointerEnter(eventData);   // the game's delay, then ShowTooltip; a fitting cell never opens an empty tooltip
                }
            }
            catch (Exception e)
            {
                Guard.Fail(TipGuard, e);
            }
        }

        public new void OnPointerExit(PointerEventData eventData)
        {
            _over = false;
            try
            {
                base.OnPointerExit(eventData);
            }
            catch (Exception e)
            {
                Guard.Fail(TipGuard, e);
            }
        }

        // A pooled row comes back somewhere else: the pointer is not known to be on it.
        private void OnEnable()
        {
            _over = false;
        }

        protected override void ShowTooltip()
        {
            try
            {
                if (TipGuard.Off || !Wants(Cut(), _text))
                {
                    Hide();   // the words changed to fit during the game's delay: nothing to show
                    return;
                }
                if (!string.IsNullOrEmpty(_title))
                {
                    TooltipSystem.AddHeader(new LanguageChangeEventDataHolder { Key = _title });   // the column's key, written as the header's (TooltipSystem.SetHeader)
                    TooltipSystem.AddSplitter();
                }
                TooltipSystem.AddLabel(Plain(_text), Color.white);
            }
            catch (Exception e)
            {
                Guard.Fail(TipGuard, e);
            }
        }

        // The text engine's own cut, of the words written last.
        private bool Cut()
        {
            if (_label == null)
            {
                _label = GetComponent<TMP_Text>();
            }
            if (_label == null || !_label.isActiveAndEnabled)
            {
                return false;
            }
            if (_label.havePropertiesChanged)
            {
                _label.ForceMeshUpdate();   // new words not drawn yet
            }
            return _label.isTextTruncated;
        }
    }
}
