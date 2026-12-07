using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The full menu row's room: it begins after the title's widest name (the label's own text and every app button's
    /// name, measured in the label's font) and the wheel turns the page anywhere over it, gaps included.
    /// </summary>
    public sealed partial class PhoneGridPager
    {
        private const string MeasureName = "RealLife Title Measure";
        private const string WheelName = "RealLife Row Wheel";
        private const int WidthsKept = 128;   // measured names before the record is started again

        private TMP_Text _title;             // the bar's app name (FullMenu.appNameLabel)
        private TextMeshProUGUI _measure;    // an unseen text in the title's font: measuring never touches the label itself
        private readonly Dictionary<string, float> _widths = new Dictionary<string, float>(32);
        private float _widthsSize = float.NaN;   // the font size the widths were measured at
        private float _titleEnd = float.NaN;     // in the row's space, as last measured
        private float _startFor = float.NaN;     // the row start the tiles were worked out for
        private float _gameStart = float.NaN;    // where the game's own row begins, in the row's space
        private string _titleSeen;
        private Action<TMP_TextInfo> _onTitle;
        private static bool _titleDeaf;      // the label's event is not there (another TextMeshPro): names measured at each pass only
        private static bool _roomOff;        // measuring or the wheel failed once: the row as before for the session
        private Image _wheel;                 // a clear target behind the row that hands the wheel to the pager
        private float _wheelLeft = float.NaN, _wheelRight = float.NaN;

        /// <summary>The bar's app name (FullMenu.appNameLabel) for the row's start; null, said once, on a game without it.</summary>
        internal static TMP_Text TitleOf(FullMenu menu)
        {
            try
            {
                return Label(menu);
            }
            catch (Exception e)
            {
                if (!Guard.DoesWithout(e, "the app's name on the full menu's bar", "the row begins where the game's own row begins"))
                {
                    Logger?.Warn("Game UI: the app's name on the full menu's bar could not be read (" + e.GetType().Name + "); the row begins where the game's own row begins.");
                }
                return null;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static TMP_Text Label(FullMenu menu)
        {
            return menu != null && menu.appNameLabel != null ? menu.appNameLabel.GetComponent<TMP_Text>() : null;
        }

        // The label's text changes when another app opens: a pass then if the row would move, never a look a frame. Without
        // the label's event (another TextMeshPro) the names are still measured at every pass.
        private void HearTitle(TMP_Text title)
        {
            if (title == _title)
            {
                return;
            }
            ForgetTitle();
            _title = title;
            if (_title == null || _titleDeaf)
            {
                return;
            }
            try
            {
                Hear();
            }
            catch (Exception e)
            {
                _titleDeaf = true;
                Logger?.Warn("Game UI: the full menu's row does not hear the app's name on the bar change (" + e.GetType().Name + ": " + e.Message
                             + "); it measures the names at each pass only.");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Hear()
        {
            Action<TMP_TextInfo> way = Guard.Way<TMP_TextInfo>(TitleDrawn);
            _title.OnPreRenderText += way;
            _onTitle = way;   // only once it is on: ForgetTitle takes off what was put on
        }

        private void ForgetTitle()
        {
            if (_onTitle == null)
            {
                return;
            }
            try
            {
                Unhear();
            }
            catch (Exception e)
            {
                Logger?.Warn("Game UI: the full menu's row could not stop hearing the app's name (" + e.GetType().Name + ").");
            }
            _onTitle = null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Unhear()
        {
            if (_title != null)
            {
                _title.OnPreRenderText -= _onTitle;
            }
        }

        private void TitleDrawn(TMP_TextInfo info)
        {
            if (this == null || _aside || _roomOff || _title == null || string.Equals(_title.text, _titleSeen, StringComparison.Ordinal))
            {
                return;
            }
            if (PagerRules.Remeasure(RoomStart((RectTransform)transform), _startFor))
            {
                Changed();   // the widest name moved: one pass; another app of a name no wider costs nothing
            }
        }

        // Where the row's pages may begin: after the title's widest name; where the game's own row begins once measuring failed.
        private float RoomStart(RectTransform strip)
        {
            if (_roomOff)
            {
                return _gameStart;
            }
            try
            {
                return PagerRules.RowStart(TitleEnd(strip), _gameStart);
            }
            catch (Exception e)
            {
                RoomFailed("measure the app names on the bar", e);
                return _gameStart;
            }
        }

        // The wheel's target over the room, or off for the session once placing it failed.
        private void PlaceWheel(RectTransform strip, float left, float right, bool on)
        {
            if (_roomOff)
            {
                return;
            }
            try
            {
                Catch(strip, left, right, on);
            }
            catch (Exception e)
            {
                RoomFailed("place the wheel's target over its gaps", e);
            }
        }

        // One warning; then the row as before this change for the session: from where the game's own row begins, at most the
        // game's seven a page, the wheel on the buttons only. The pages stay.
        private void RoomFailed(string what, Exception e)
        {
            _roomOff = true;
            _measuredFor = float.NaN;   // the next count is the old one
            if (_wheel != null)
            {
                _wheel.enabled = false;
            }
            Logger?.Warn("Game UI: the full menu's row could not " + what + " (" + e.GetType().Name + ": " + e.Message + "); for this session it pages as before:"
                         + " from where the game's own row begins, at most the game's " + PagerRules.StripTiles(_gameApps) + " a page, the wheel on the buttons only.");
        }

        // Where the title's widest name ends in the row's space; the last measured while it does not show, NaN without it.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private float TitleEnd(RectTransform strip)
        {
            if (_title == null || !_title.isActiveAndEnabled || !Measurer())
            {
                return _titleEnd;
            }
            _titleSeen = _title.text;
            float widest = Width(_titleSeen);
            for (int i = 0; i < _apps.Count; i++)
            {
                Transform name = _apps[i] != null ? _apps[i].Find("Title") : null;
                var words = name != null ? name.GetComponent<TMP_Text>() : null;
                if (words != null)
                {
                    widest = Mathf.Max(widest, Width(words.text));
                }
            }
            RectTransform box = _title.rectTransform;
            box.GetWorldCorners(Corners);
            float left = strip.InverseTransformPoint(Corners[0]).x;
            float right = strip.InverseTransformPoint(Corners[2]).x;
            float scale = box.rect.width > 1f ? (right - left) / box.rect.width : 1f;
            if (_title.horizontalAlignment != HorizontalAlignmentOptions.Left)
            {
                _titleEnd = right;   // not the game's left-aligned label: its whole box
            }
            else
            {
                _titleEnd = PagerRules.TitleEnd(left + _title.margin.x * scale, widest * scale, right - left - _title.margin.x * scale);
            }
            return _titleEnd;
        }

        // A name's width in the title's font, measured once.
        private float Width(string words)
        {
            if (string.IsNullOrEmpty(words))
            {
                return 0f;
            }
            if (_widths.TryGetValue(words, out float width))
            {
                return width;
            }
            if (_widths.Count >= WidthsKept)
            {
                _widths.Clear();
            }
            width = _measure.GetPreferredValues(words, float.PositiveInfinity, float.PositiveInfinity).x;
            _widths[words] = width;
            return width;
        }

        // Made beside the label once it shows, in its font; the widths kept start again when the font or its size change.
        private bool Measurer()
        {
            if (_measure == null)
            {
                var made = new GameObject(MeasureName, typeof(RectTransform));
                made.layer = _title.gameObject.layer;
                made.transform.SetParent(_title.transform.parent, false);
                made.transform.SetAsFirstSibling();
                _measure = made.AddComponent<TextMeshProUGUI>();
                _measure.raycastTarget = false;
                _measure.color = Color.clear;
                _measure.text = string.Empty;
                _widthsSize = float.NaN;
            }
            if (_measure.font != _title.font || _measure.fontSize != _title.fontSize || _measure.fontStyle != _title.fontStyle
                || _measure.characterSpacing != _title.characterSpacing || _measure.wordSpacing != _title.wordSpacing)
            {
                _measure.font = _title.font;
                _measure.fontSize = _title.fontSize;
                _measure.enableAutoSizing = false;
                _measure.fontStyle = _title.fontStyle;
                _measure.characterSpacing = _title.characterSpacing;
                _measure.wordSpacing = _title.wordSpacing;
                _widthsSize = float.NaN;
            }
            if (_widthsSize != _measure.fontSize)
            {
                _widths.Clear();
                _widthsSize = _measure.fontSize;
            }
            return _measure.font != null;
        }

        // The wheel's target: the room from the row's start to the money's box, as high as a button, behind the row so
        // the buttons keep their clicks; only while there are pages.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Catch(RectTransform strip, float left, float right, bool on)
        {
            on &= !_aside && !float.IsNaN(left) && right > left && right < float.MaxValue;
            if (_wheel == null)
            {
                if (!on || !(strip.parent is RectTransform))
                {
                    return;
                }
                var made = new GameObject(WheelName, typeof(RectTransform));
                made.layer = strip.gameObject.layer;
                made.transform.SetParent(strip.parent, false);
                _wheel = made.AddComponent<Image>();
                _wheel.color = Color.clear;   // drawn as nothing, still hit by the pointer
                _wheel.canvasRenderer.cullTransparentMesh = true;
                made.AddComponent<RowWheel>().Pager = this;
                RealLifeOverhaul.Ui.UiShell.Conceal(made.transform);   // made while the RLO frame has the bar: hidden with it
            }
            if (_wheel.enabled != on)
            {
                _wheel.enabled = on;
            }
            if (!on)
            {
                return;
            }
            var rect = (RectTransform)_wheel.transform;
            int at = rect.GetSiblingIndex(), row = strip.GetSiblingIndex();
            if (at != row - 1)
            {
                rect.SetSiblingIndex(at < row ? row - 1 : row);   // just before the row: the buttons are hit first
            }
            if (Mathf.Abs(left - _wheelLeft) < 0.5f && Mathf.Abs(right - _wheelRight) < 0.5f)
            {
                return;
            }
            _wheelLeft = left;
            _wheelRight = right;
            var bar = (RectTransform)rect.parent;
            var cell = _template as RectTransform;
            float high = Mathf.Max(strip.rect.height, cell != null ? cell.rect.height : 0f);
            float top = strip.rect.yMax;   // the buttons hang from the row's top (upper alignment)
            Vector3 from = bar.InverseTransformPoint(strip.TransformPoint(new Vector3(left, top - high, 0f)));
            Vector3 to = bar.InverseTransformPoint(strip.TransformPoint(new Vector3(right, top, 0f)));
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(to.x - from.x, to.y - from.y);
            rect.localPosition = (from + to) * 0.5f;
        }

        // Stepping aside, or the pager gone: the wheel's target and the measuring text taken away.
        private void DropRoom()
        {
            ForgetTitle();
            if (_wheel != null)
            {
                Destroy(_wheel.gameObject);
                _wheel = null;
            }
            if (_measure != null)
            {
                Destroy(_measure.gameObject);
                _measure = null;
            }
            _wheelLeft = _wheelRight = float.NaN;
        }
    }

    /// <summary>The clear target behind the full menu's row: the wheel over its gaps turns the page as over its buttons. Costs nothing a frame.</summary>
    public sealed class RowWheel : MonoBehaviour, IScrollHandler
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "RowWheel", typeof(RowWheel));   // the game's calls of it

        internal PhoneGridPager Pager;

        public void OnScroll(PointerEventData eventData)
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                if (Pager != null)
                {
                    Pager.Wheel(eventData);   // as over the row's buttons
                }
            }
            catch (System.Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }
    }
}
