using System.Collections.Generic;
using System.Text;
using Entities;
using Helpers;
using TMPro;
using UI.Smartphone.Apps.EconoView.Investments;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The fund return on the game's fund buttons: each fund's percent beside its name while the row fits; else under it with the
    /// button a line taller, where the game's layout lets a button grow; else beside it smaller; else none.
    /// </summary>
    internal static partial class FundReturnPage
    {
        private const float UnderScale = 0.7f;  // a percent under a fund's name, or beside it smaller, to the name's size
        private const float UnderRoom = 1.3f;   // and the line it takes, to its own size
        private const float UnderMargin = 4f;   // from the button's lower edge
        private const int Beside = 1, BesideSmall = 2, Under = 3, Hidden = 4;
        private static readonly string[] ModeNames = { "none", "beside", "beside, smaller", "under", "hidden" };

        private sealed class Tab
        {
            public InvestmentFundButton Button;
            public TMP_Text Name, Words;
            public LayoutElement Layout;
            public RectTransform Rect;
            public HorizontalLayoutGroup Group;
            public string Percent, Text;
            public bool Under;
            public float Height;
            public int Pad;
            public Vector2 AnchorMin, AnchorMax, Pivot, Size, At;   // the copy's rect as made
            public HorizontalAlignmentOptions Across;
            public VerticalAlignmentOptions Down;
        }

        private static readonly List<Tab> Tabs = new List<Tab>(8);
        private static readonly StringBuilder Said = new StringBuilder(160);
        private static int _sayAt;     // the frame the diagnostics line is written in, once the layout has run; 0 none due
        private static bool _said;     // written this session

        private static void Buttons(List<InvestmentFundButton> buttons)
        {
            Sync(buttons);
            if (Tabs.Count == 0)
            {
                return;
            }
            Transform row = Tabs[0].Button.transform.parent;
            var rowGroup = row != null ? row.GetComponent<HorizontalLayoutGroup>() : null;
            var room = row != null ? row.parent as RectTransform : null;
            int mode = Beside;
            string why = "the row has no layout group of its own";
            if (rowGroup != null && room != null)
            {
                float width = rowGroup.padding.horizontal + rowGroup.spacing * (Tabs.Count - 1), full = 0f, small = 0f;
                foreach (Tab t in Tabs)
                {
                    t.Percent = Percent(t.Button);
                    float spacing = t.Group != null ? t.Group.spacing : 0f;   // the button's own, between its name and the percent
                    width += (t.Group != null ? t.Group.padding.horizontal : 0) + t.Name.preferredWidth;
                    full += AtSize(t, " " + t.Percent, t.Name.fontSize) + spacing;
                    small += AtSize(t, " " + t.Percent, t.Name.fontSize * UnderScale) + spacing;
                }
                float space = room.rect.xMax - Left((RectTransform)row);
                why = "the row fits";
                mode = FundReturn.TabsInline(space, width, full) ? Beside : Growable(row, out why) ? Under
                    : FundReturn.TabsInline(space, width, small) ? BesideSmall : Hidden;
            }
            else
            {
                foreach (Tab t in Tabs)
                {
                    t.Percent = Percent(t.Button);
                }
            }
            if (!_said && _sayAt == 0 && Meta.Dev.Verbose)
            {
                Before(row, mode, why);
            }
            foreach (Tab t in Tabs)
            {
                Show(t, mode);
            }
        }

        private static string Percent(InvestmentFundButton button)
        {
            InvestmentFund f = InvestmentFundHelper.GetInvestmentByName(button.FundName);
            return f != null ? FundReturn.Words(f.initialDeposit + f.additionalInvestment, f.RoundedInterestPayment) : string.Empty;
        }

        // A text's width at another size than the copy has now (it scales with the size), so measuring never rewrites the copy.
        private static float AtSize(Tab t, string text, float size) => Width(t.Words, text) * size / Mathf.Max(1f, t.Words.fontSize);

        private static float Line(Tab t) => Mathf.Ceil(t.Name.fontSize * UnderScale * UnderRoom) + UnderMargin;

        // A button may be made taller only where nothing of the game's layout sets its height back or grows the row with it.
        private static bool Growable(Transform row, out string why)
        {
            var group = row.GetComponent<HorizontalLayoutGroup>();
            var fitter = row.GetComponent<ContentSizeFitter>();
            if (group != null && group.childControlHeight)
            {
                why = "the row sets its buttons' height";
                return false;
            }
            if (fitter != null && fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained)
            {
                why = "the row fits its height to its buttons";
                return false;
            }
            float rowHeight = ((RectTransform)row).rect.height;
            foreach (Tab t in Tabs)
            {
                var fixedBy = t.Button.GetComponent<LayoutElement>();
                if (t.Group == null || (fixedBy != null && fixedBy.enabled && (fixedBy.preferredHeight >= 0f || fixedBy.minHeight >= 0f)))
                {
                    why = "a button's height is fixed";
                    return false;
                }
                if ((t.Under ? t.Height : t.Rect.sizeDelta.y) + Line(t) > rowHeight)
                {
                    why = "the row has no room for a taller button";
                    return false;
                }
            }
            why = "the buttons can grow";
            return true;
        }

        // A tab for each of the game's buttons, made once; the game makes its buttons again each time the page is set up, the old ones going at the frame's end.
        private static void Sync(List<InvestmentFundButton> buttons)
        {
            for (int i = Tabs.Count - 1; i >= 0; i--)
            {
                Tab t = Tabs[i];
                if (t.Button != null && t.Words != null && buttons != null && buttons.Contains(t.Button))
                {
                    continue;
                }
                if (t.Button != null)
                {
                    Unstack(t);
                }
                if (t.Words != null)
                {
                    Object.Destroy(t.Words.gameObject);
                }
                Tabs.RemoveAt(i);
            }
            for (int i = 0; buttons != null && i < buttons.Count; i++)
            {
                InvestmentFundButton b = buttons[i];
                if (b == null || Has(b))
                {
                    continue;
                }
                var name = GameContract.EconoFundLabel.Field.GetValue(b) as TMP_Text;
                if (name == null || name.transform.parent != b.transform)
                {
                    Off("a fund button of EconoView's Investments page is not built as expected");
                    return;
                }
                TMP_Text words = Copy(name, b.transform);
                words.transform.SetSiblingIndex(name.transform.GetSiblingIndex() + 1);
                var r = (RectTransform)words.transform;
                Tabs.Add(new Tab
                {
                    Button = b, Name = name, Words = words, Layout = words.gameObject.AddComponent<LayoutElement>(), Rect = (RectTransform)b.transform,
                    Group = b.GetComponent<HorizontalLayoutGroup>(), AnchorMin = r.anchorMin, AnchorMax = r.anchorMax, Pivot = r.pivot, Size = r.sizeDelta,
                    At = r.anchoredPosition, Across = words.horizontalAlignment, Down = words.verticalAlignment
                });
            }
        }

        private static bool Has(InvestmentFundButton b)
        {
            foreach (Tab t in Tabs)
            {
                if (t.Button == b)
                {
                    return true;
                }
            }
            return false;
        }

        // Its percent as the row's mode has it; text, size and rect written only when they change.
        private static void Show(Tab t, int mode)
        {
            string text = t.Percent.Length == 0 || mode == Hidden ? string.Empty : mode == Under ? t.Percent : " " + t.Percent;
            bool on = text.Length > 0;
            if (t.Words.gameObject.activeSelf != on)
            {
                t.Words.gameObject.SetActive(on);
            }
            if (!on)
            {
                Unstack(t);
                return;
            }
            if (mode == Under)
            {
                Stack(t);
            }
            else
            {
                Unstack(t);
            }
            float size = mode == Beside ? t.Name.fontSize : t.Name.fontSize * UnderScale;
            if (t.Words.fontSize != size)
            {
                t.Words.fontSize = size;
            }
            if (t.Text != text)
            {
                t.Words.text = text;
                t.Text = text;
            }
        }

        // Under the name: the button a line taller and its bottom padding raised by as much, so the name keeps its place in it.
        private static void Stack(Tab t)
        {
            if (t.Under)
            {
                return;
            }
            float line = Line(t);
            t.Under = true;
            t.Height = t.Rect.sizeDelta.y;
            t.Pad = t.Group.padding.bottom;
            t.Rect.sizeDelta = new Vector2(t.Rect.sizeDelta.x, t.Height + line);
            t.Group.padding.bottom = t.Pad + (int)line;
            t.Layout.ignoreLayout = true;
            var r = (RectTransform)t.Words.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0f, UnderMargin);
            r.sizeDelta = new Vector2(0f, line - UnderMargin);
            t.Words.horizontalAlignment = HorizontalAlignmentOptions.Center;
            t.Words.verticalAlignment = VerticalAlignmentOptions.Middle;
            LayoutRebuilder.MarkLayoutForRebuild(t.Rect);
        }

        // Back beside the name, the button and the copy as they were.
        private static void Unstack(Tab t)
        {
            if (!t.Under || t.Rect == null)
            {
                return;
            }
            t.Under = false;
            t.Rect.sizeDelta = new Vector2(t.Rect.sizeDelta.x, t.Height);
            if (t.Group != null)
            {
                t.Group.padding.bottom = t.Pad;
            }
            if (t.Words != null)
            {
                t.Layout.ignoreLayout = false;
                var r = (RectTransform)t.Words.transform;
                r.anchorMin = t.AnchorMin;
                r.anchorMax = t.AnchorMax;
                r.pivot = t.Pivot;
                r.sizeDelta = t.Size;
                r.anchoredPosition = t.At;
                t.Words.horizontalAlignment = t.Across;
                t.Words.verticalAlignment = t.Down;
            }
            LayoutRebuilder.MarkLayoutForRebuild(t.Rect);
        }

        // ------------------------------------------------------------------------------------------------- diagnostics

        // Developer diagnostics, once a session: the row, the buttons' heights before and (a few frames later) after, and the mode.
        private static void Before(Transform row, int mode, string why)
        {
            Said.Clear();
            Said.Append("UI: fund return check (buttons): row height ").Append(row is RectTransform r ? Mathf.RoundToInt(r.rect.height) : -1)
                .Append(", ").Append(Tabs.Count).Append(" buttons, mode ").Append(ModeNames[mode]).Append(" (").Append(why).Append("), heights before ");
            Heights();
            _sayAt = Time.frameCount + 3;
        }

        private static void Say()
        {
            _sayAt = 0;
            _said = true;
            Said.Append(", after ");
            Heights();
            UiDirector.Logger?.Info(Said.Append('.').ToString());
        }

        private static void Heights()
        {
            for (int i = 0; i < Tabs.Count; i++)
            {
                Said.Append(i > 0 ? "/" : string.Empty).Append(Tabs[i].Rect != null ? Mathf.RoundToInt(Tabs[i].Rect.rect.height) : -1);
            }
        }
    }
}
