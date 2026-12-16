using System;
using System.Collections.Generic;
using BigAmbitions.ModsInternal;
using Localizor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The box's slider: the game's settings menu's own, copied when a page first asks and reshaped for the white card
    /// (<see cref="SliderShape"/>). A drag writes only its row and tells the page each new step, so it is never cut short.
    /// </summary>
    public sealed partial class InfoBox
    {
        private const string SliderTrackName = "RloTrack";   // the track the box draws under the game's cleared pictures
        private const string SliderHitName = "RloHit";       // a clear picture over the whole row that takes the pointer

        private static readonly string[] SliderHarmless = { "ButtonEffects", "ToggleClickSound", "HoverEffect" };   // the game's scripts that only sound or show a hover

        private GameObject _sliderT;   // made the first time a page asks; null until then, or if it could not be had
        private bool _sliderTried;

        /// <summary>A slider over steps 0 to <paramref name="steps"/> under a row of its label and step; false without the game's slider.</summary>
        public bool Slider(string labelKey, int steps, int index, Func<int, string> text, Action<int> changed)
        {
            using var own = Timed();
            if (steps < 1 || text == null || changed == null || !SliderMade())
            {
                return false;
            }
            string label = LookRules.Label(labelKey.GetLocalization());
            int at = Mathf.Clamp(index, 0, steps);
            TMP_Text row = RowWords(label, text(at), CellTone.Plain);
            GameObject part = Add(_sliderT);
            var slider = part.GetComponent<Slider>();
            PaintSlider(slider);
            slider.onValueChanged = new Slider.SliderEvent();
            slider.wholeNumbers = true;
            slider.minValue = 0f;
            slider.maxValue = steps;
            slider.SetValueWithoutNotify(at);
            slider.interactable = true;
            int shown = at;
            slider.onValueChanged.AddListener(value => UiClone.Safe(() =>
            {
                int to = Mathf.Clamp(Mathf.RoundToInt(value), 0, steps);
                if (to == shown)
                {
                    return;
                }
                shown = to;
                row.text = text(to);
                SaveMarks.Player();   // a step the player moved the slider to (set without notice when the box is drawn)
                changed(to);
            }));
            _headerText = null;
            _headerRow = null;
            return true;
        }

        // Copied asleep among the templates once: the settings row's Slider with its track, fill and knob, none of its words.
        private bool SliderMade()
        {
            if (_sliderT != null)
            {
                return true;
            }
            if (_sliderTried || _parked == null)
            {
                return false;
            }
            _sliderTried = true;
            try
            {
                var uis = InstanceBehavior<UI.UIs>.Instance;
                var row = uis != null && uis.options != null ? uis.options.GetComponentInChildren<ModOptionsSliderControl>(true) : null;
                var game = row != null ? row.GetComponentInChildren<Slider>(true) : null;
                if (game == null)
                {
                    UiClone.Fallback("the game's settings menu has no slider for the apps' boxes to copy; their choices are shown with arrows instead");
                    return false;
                }
                GameObject copy = UiClone.Asleep(game.gameObject, _parked.parent, "Slider");
                UiClone.StripGameScripts(copy, script => Array.IndexOf(SliderHarmless, script.GetType().Name) >= 0);
                foreach (TMP_Text words in copy.GetComponentsInChildren<TMP_Text>(true))
                {
                    words.gameObject.SetActive(false);   // the row's number: the box writes the step in its own row
                }
                string built = SliderParts(copy.transform);
                if (!ShapeSlider(copy.GetComponent<Slider>()))
                {
                    UnityEngine.Object.DestroyImmediate(copy);
                    UiClone.Fallback("the game's settings slider has no fill or knob of its own to reshape (" + built + "); the apps' boxes show their choices with arrows instead");
                    return false;
                }
                Logger?.Info("Game UI: the apps' boxes' slider is the settings menu's, reshaped; the game's was " + built);
                var element = copy.GetComponent<LayoutElement>() ?? copy.AddComponent<LayoutElement>();
                element.ignoreLayout = false;
                element.minHeight = element.preferredHeight = SliderShape.Height;
                element.flexibleWidth = 1f;
                element.minWidth = 0f;
                _sliderT = copy;
                return true;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                UiClone.Fallback("the game's slider could not be copied for the apps' boxes; their choices are shown with arrows instead");
                return false;
            }
        }

        // The card's own shape on any build of the game's slider whose fill and knob each have an area of their own straight
        // under it: the game's pictures made clear, a clear picture over the whole row to take the pointer, a round track of
        // the box's under the rest, the fill's and the knob's areas inset by the knob's half, the fill a pill of the track's
        // height and the knob a circle.
        private bool ShapeSlider(Slider slider)
        {
            RectTransform fill = slider != null ? slider.fillRect : null, knob = slider != null ? slider.handleRect : null;
            var fillArea = fill != null ? fill.parent as RectTransform : null;
            var knobArea = knob != null ? knob.parent as RectTransform : null;
            var fillImage = fill != null ? fill.GetComponent<Image>() : null;
            var knobImage = knob != null ? knob.GetComponent<Image>() : null;
            if (_round == null || fillImage == null || knobImage == null || fillArea == null || knobArea == null || fillArea == knobArea
                || fillArea.parent != slider.transform || knobArea.parent != slider.transform)
            {
                return false;
            }
            foreach (Image picture in slider.GetComponentsInChildren<Image>(true))
            {
                picture.color = Color.clear;
            }
            slider.transition = Selectable.Transition.None;   // a tint, sprite swap or animation made for the dark menu would undo the look
            slider.SetDirection(UnityEngine.UI.Slider.Direction.LeftToRight, false);

            Image hit = Picture(slider.transform, SliderHitName, null, Color.clear);
            hit.raycastTarget = true;   // the whole row grabs the slider, whatever the game's pictures covered
            var hitRect = (RectTransform)hit.transform;
            hitRect.anchorMin = Vector2.zero;
            hitRect.anchorMax = Vector2.one;
            hitRect.offsetMin = hitRect.offsetMax = Vector2.zero;
            hit.transform.SetAsFirstSibling();

            Image track = Picture(slider.transform, SliderTrackName, _round, Color.clear);
            track.transform.SetSiblingIndex(1);
            Band((RectTransform)track.transform, SliderShape.Track);
            Round(track, SliderShape.Track);

            Band(fillArea, SliderShape.Track);
            fill.anchorMin = new Vector2(fill.anchorMin.x, 0f);   // the slider sets x; the fill takes its area's height
            fill.anchorMax = new Vector2(fill.anchorMax.x, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.sizeDelta = fill.anchoredPosition = Vector2.zero;
            fillImage.sprite = _round;
            fillImage.type = Image.Type.Sliced;   // not Filled: the slider then moves the fill by its anchors
            Round(fillImage, SliderShape.Track);

            // The slider drives the knob's anchors to 0..1 across its area's height, so the area is the knob's height.
            Band(knobArea, SliderShape.Knob);
            knobArea.SetAsLastSibling();   // the knob over the fill, whatever order the game built them in
            knob.pivot = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(SliderShape.Knob, 0f);
            knob.anchoredPosition = Vector2.zero;
            knobImage.sprite = _round;
            knobImage.type = Image.Type.Simple;
            knobImage.preserveAspect = false;
            Round(knobImage, SliderShape.Knob);
            return true;
        }

        // A band across the slider's middle, inset at both ends by the knob's half.
        private static void Band(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-2f * SliderShape.Inset, height);
        }

        // Its track as a meter's, its fill and knob in the app's colour.
        private void PaintSlider(Slider slider)
        {
            Transform back = slider.transform.Find(SliderTrackName);
            var track = back != null ? back.GetComponent<Image>() : null;
            if (track != null)
            {
                track.color = Color.Lerp(_rule, Color.white, 0.35f);
            }
            var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            if (fill != null)
            {
                fill.color = Paint(CellTone.Plain);
            }
            var knob = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
            if (knob != null)
            {
                knob.color = Paint(CellTone.Plain);
            }
        }

        // The game's slider as it was built, for the log: each part's name and its picture's sprite.
        private static string SliderParts(Transform part)
        {
            var image = part.GetComponent<Image>();
            string text = part.name + (image != null ? "[" + (image.sprite != null ? image.sprite.name : "-") + "]" : string.Empty);
            if (part.childCount == 0)
            {
                return text;
            }
            var inner = new List<string>();
            for (int i = 0; i < part.childCount; i++)
            {
                inner.Add(SliderParts(part.GetChild(i)));
            }
            return text + " (" + string.Join(", ", inner) + ")";
        }
    }
}
