using System.Collections.Generic;
using Entities;
using Helpers;
using TMPro;
using UI.Smartphone.Apps.EconoView.Investments;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>The fund return on the game's fund buttons: each fund's percent beside its name while the row fits, else under it.</summary>
    internal static partial class FundReturnPage
    {
        private const float UnderScale = 0.7f;  // a percent under a fund's name, to the name's size
        private const float UnderRoom = 1.3f;   // and the line it takes, to its own size

        private sealed class Tab
        {
            public InvestmentFundButton Button;
            public TMP_Text Name, Words;
            public LayoutElement Layout;
            public RectTransform Rect;
            public HorizontalLayoutGroup Group;
            public bool Under;
            public float Height;
            public int Pad;
        }

        private static readonly List<Tab> Tabs = new List<Tab>(8);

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
            bool inline = false;
            if (rowGroup != null && room != null)
            {
                float width = rowGroup.padding.horizontal + rowGroup.spacing * (Tabs.Count - 1), added = 0f;
                foreach (Tab t in Tabs)
                {
                    t.Words.fontSize = t.Name.fontSize;
                    width += (t.Group != null ? t.Group.padding.horizontal : 0) + t.Name.preferredWidth;
                    added += Width(t.Words, " " + Percent(t.Button));
                }
                inline = FundReturn.TabsInline(room.rect.xMax - Left((RectTransform)row), width, added);
            }
            foreach (Tab t in Tabs)
            {
                Show(t, Percent(t.Button), inline);
            }
        }

        private static string Percent(InvestmentFundButton button)
        {
            InvestmentFund f = InvestmentFundHelper.GetInvestmentByName(button.FundName);
            return f != null ? FundReturn.Words(f.initialDeposit + f.additionalInvestment, f.RoundedInterestPayment) : string.Empty;
        }

        // A tab for each of the game's buttons, made once: the game makes its buttons again each time the page is set up.
        private static void Sync(List<InvestmentFundButton> buttons)
        {
            Tabs.RemoveAll(t => t.Button == null || t.Words == null);
            for (int i = 0; buttons != null && i < buttons.Count; i++)
            {
                InvestmentFundButton b = buttons[i];
                if (b == null || Tabs.Exists(t => t.Button == b))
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
                Tabs.Add(new Tab
                {
                    Button = b, Name = name, Words = words, Layout = words.gameObject.AddComponent<LayoutElement>(), Rect = (RectTransform)b.transform,
                    Group = b.GetComponent<HorizontalLayoutGroup>()
                });
            }
        }

        // Its percent beside the name (as large, one space apart), or under it (smaller, the button made taller by its line and the name kept where it was).
        private static void Show(Tab t, string percent, bool inline)
        {
            if (!t.Words.gameObject.activeSelf)
            {
                t.Words.gameObject.SetActive(true);
            }
            if (inline || percent.Length == 0 || t.Group == null)
            {
                Unstack(t);
                t.Words.fontSize = t.Name.fontSize;
                t.Layout.ignoreLayout = false;
                t.Words.text = percent.Length > 0 ? " " + percent : string.Empty;
                return;
            }
            t.Words.fontSize = t.Name.fontSize * UnderScale;
            float line = Mathf.Ceil(t.Words.fontSize * UnderRoom);
            if (!t.Under)
            {
                t.Under = true;
                t.Height = t.Rect.sizeDelta.y;
                t.Pad = t.Group.padding.bottom;
                t.Rect.sizeDelta = new Vector2(t.Rect.sizeDelta.x, t.Height + line);
                t.Group.padding.bottom = t.Pad + (int)line;
                LayoutRebuilder.MarkLayoutForRebuild(t.Rect);
            }
            t.Layout.ignoreLayout = true;
            var r = (RectTransform)t.Words.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(0f, line);
            t.Words.horizontalAlignment = HorizontalAlignmentOptions.Center;
            t.Words.verticalAlignment = VerticalAlignmentOptions.Middle;
            t.Words.text = percent;
        }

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
                LayoutRebuilder.MarkLayoutForRebuild(t.Rect);
            }
        }
    }
}
