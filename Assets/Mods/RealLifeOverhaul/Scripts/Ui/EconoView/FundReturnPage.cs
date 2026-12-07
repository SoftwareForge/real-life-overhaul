using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Entities;
using Extensions;
using Localizor.LanguageChangeEvent;
using RealLifeOverhaul.GameUi;
using TMPro;
using UI;
using UI.Smartphone.Apps.EconoView;
using UI.Smartphone.Apps.EconoView.Investments;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Each fund's return (<see cref="FundReturn"/>, the kit's own) on the game's own EconoView › Investments page: beside the shown fund's current
    /// value, before the game's (i), the money and percent gained or lost in the game's money words and colours ("+$12,865 (+7.1%)"), and on each
    /// fund's button its percent, beside the name while the row has room, else under it. Built once from the interface director's slow tick: a copy
    /// of the value's words carries the watch, which looks each frame while the page is on (a few field reads) and writes on a change or once a
    /// second. It stands down while the kit draws EconoView. A game member missing or a fault: one line in Player.log, and off for the session.
    /// </summary>
    internal static partial class FundReturnPage
    {
        private const string Name = "RealLifeFundReturn";
        private const float Gap = 12f;          // the game's units between the value and the return
        private static EconoViewInvestments _page;
        private static TMP_Text _value, _label, _return;
        private static RectTransform _valueRect;
        private static Transform _holder;
        private static Vector2 _home;           // the value's place as the game built it
        private static float _homeWidth;
        private static float _labelLeft, _valueRight;
        private static string _written;
        private static long _sig;
        private static float _next;
        private static bool _hidden, _failed;   // failed: off for the session

        /// <summary>The interface director's slow tick: made once the game's EconoView is there.</summary>
        public static void Tick()
        {
            if (_failed || _return != null)
            {
                return;
            }
            try
            {
                Build();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>The page came on: looked at in this frame's watch.</summary>
        internal static void Again() => _sig = 0;

        private static void Build()
        {
            UIs uis = InstanceBehavior<UIs>.IsInitialized ? InstanceBehavior<UIs>.Instance : null;
            var app = uis != null && uis.fullMenu != null ? uis.fullMenu.econoView : null;
            if (app == null)
            {
                return;   // the phone is built a little after the city
            }
            if (GameContract.EconoBanking.Field == null || GameContract.EconoFund.Field == null || GameContract.EconoFundButtons.Field == null
                || GameContract.EconoValueLabel.Field == null || GameContract.EconoFundLabel.Field == null)
            {
                Off("the game lacks a member of EconoView's Investments page");
                return;
            }
            var banking = GameContract.EconoBanking.Field.GetValue(app) as EconoViewBanking;
            EconoViewInvestments page = banking != null ? banking.investmentsContainer : null;
            var value = page != null ? GameContract.EconoValueLabel.Field.GetValue(page) as TMP_Text : null;
            if (value == null || !(value.transform is RectTransform rect) || value.transform.parent == null)
            {
                Off("the game's EconoView Investments page is not built as expected");
                return;
            }
            Transform area = value.transform.parent;
            _holder = UiClone.Dormant(area, "RealLifeOverhaul Fund Return Holder");
            TMP_Text words = Copy(value, area);
            words.transform.SetSiblingIndex(value.transform.GetSiblingIndex() + 1);
            words.text = string.Empty;
            words.enabled = false;
            words.gameObject.AddComponent<FundReturnWatch>();
            _page = page;
            _value = value;
            _valueRect = rect;
            _home = rect.anchoredPosition;
            _homeWidth = rect.sizeDelta.x;
            _valueRight = Left(rect) + rect.rect.width;
            Transform label = area.Find("CurrentValueLabel");
            _label = label != null ? label.GetComponent<TMP_Text>() : null;
            _labelLeft = _label != null ? Left((RectTransform)label) : ((RectTransform)area).rect.xMin;
            _return = words;
            _written = string.Empty;
            _sig = 0;
            UiDirector.Logger?.Info("UI: each fund's return is on the game's EconoView Investments page.");
        }

        // A copy of one of the game's words, asleep until it stands under its parent: no script of the game's on it, nothing that sizes it itself.
        private static TMP_Text Copy(TMP_Text original, Transform parent)
        {
            GameObject copy = UiClone.Asleep(original.gameObject, _holder, Name);
            UiClone.StripGameScripts(copy, null);
            DestroyAll<TextLocalizationComponent>(copy);
            DestroyAll<ContentSizeFitter>(copy);
            var words = copy.GetComponent<TMP_Text>();
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.raycastTarget = false;
            copy.transform.SetParent(parent, false);
            return words;
        }

        private static void DestroyAll<T>(GameObject on) where T : Component
        {
            foreach (T c in on.GetComponents<T>())
            {
                UnityEngine.Object.DestroyImmediate(c);
            }
        }

        // A child's left edge in its parent's space.
        private static float Left(RectTransform r) => r.localPosition.x + r.rect.xMin * r.localScale.x;

        /// <summary>A frame of the page on screen (the watch): a cheap look, and the words written again only on a change or once a second.</summary>
        internal static void Frame()
        {
            if (_failed || _return == null || _page == null)
            {
                return;
            }
            try
            {
                if (EconoViewKit.Showing)
                {
                    Hide();
                    return;
                }
                if (_sayAt > 0 && Time.frameCount >= _sayAt)
                {
                    Say();
                }
                var fund = GameContract.EconoFund.Field.GetValue(_page) as InvestmentFund;
                var buttons = GameContract.EconoFundButtons.Field.GetValue(_page) as List<InvestmentFundButton>;
                long sig = Sig(fund, buttons);
                float now = Time.unscaledTime;
                if (sig == _sig && now < _next && !_hidden)
                {
                    return;
                }
                _sig = sig;
                _next = now + 1f;
                _hidden = false;
                Value(fund);
                Buttons(buttons);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private static long Sig(InvestmentFund fund, List<InvestmentFundButton> buttons)
        {
            long sig = 17;
            if (fund != null)
            {
                sig = sig * 31 + RuntimeHelpers.GetHashCode(fund);
                sig = sig * 31 + (long)(fund.CurrentValue * 100f);
                sig = sig * 31 + (long)(fund.RoundedInterestPayment * 100f);
                sig = sig * 31 + (long)((fund.initialDeposit + fund.additionalInvestment) * 100f);
            }
            int n = buttons != null ? buttons.Count : 0;
            sig = sig * 31 + n;
            return n > 0 && buttons[0] != null ? sig * 31 + buttons[0].GetInstanceID() : sig;
        }

        // ------------------------------------------------------------------------------------------------- the value's row

        private static void Value(InvestmentFund fund)
        {
            string text = string.Empty;
            int tone = 0;
            if (fund != null)
            {
                float invested = fund.initialDeposit + fund.additionalInvestment, interest = fund.RoundedInterestPayment;
                string full = FundReturn.Line(invested, interest, Money), alone = FundReturn.Words(invested, interest);
                float labelEnd = _labelLeft + (_label != null ? Mathf.Min(_label.preferredWidth, _label.rectTransform.rect.width) : 0f);
                float fullWidth = _label != null ? Width(_return, full) : float.MaxValue;   // no label to keep clear of: the percent alone
                int form = FundReturn.RowForm(labelEnd, _valueRight, _value.preferredWidth, fullWidth, Width(_return, alone), Gap);
                text = form == FundReturn.Full ? full : form == FundReturn.Short ? alone : string.Empty;
                tone = FundReturn.Tone(invested, interest);
            }
            float width = text.Length > 0 ? Width(_return, text) : 0f;
            _valueRect.anchoredPosition = _home - new Vector2(text.Length > 0 ? width + Gap : 0f, 0f);
            Fit((RectTransform)_return.transform, width);
            if (!string.Equals(text, _written, StringComparison.Ordinal))
            {
                _return.text = text;
                _written = text;
            }
            Colors colors = InstanceBehavior<GlobalReferences>.Instance != null ? InstanceBehavior<GlobalReferences>.Instance.colors : null;
            if (colors != null)
            {
                _return.color = tone > 0 ? colors.darkGreen : tone < 0 ? colors.red : colors.darkGrey;   // the value's own green and red
            }
            _return.enabled = text.Length > 0;
        }

        // The return's rect as wide as its words, its right edge kept at the value's own, so nothing of it is cut.
        private static void Fit(RectTransform r, float width)
        {
            float w = Mathf.Max(_homeWidth, Mathf.Ceil(width) + 1f), right = (1f - r.pivot.x);
            r.sizeDelta = new Vector2(w, r.sizeDelta.y);
            r.anchoredPosition = new Vector2(_home.x + right * _homeWidth - right * w, _home.y);
        }

        private static readonly Func<float, string> Money = amount => amount.ToShortCurrencyFormat();

        private static float Width(TMP_Text words, string text) => words.GetPreferredValues(text).x;

        // ------------------------------------------------------------------------------------------------- standing down

        // The kit draws EconoView: the game's page as it was, under the kit.
        private static void Hide()
        {
            if (_hidden)
            {
                return;
            }
            _hidden = true;
            _sig = 0;
            _return.enabled = false;
            if (_valueRect != null)
            {
                _valueRect.anchoredPosition = _home;
            }
            foreach (Tab t in Tabs)
            {
                if (t.Words != null && t.Button != null)
                {
                    Unstack(t);
                    t.Words.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>The city is going (or a fault): the page as the game built it, the copies gone.</summary>
        public static void Remove()
        {
            if (_valueRect != null)
            {
                _valueRect.anchoredPosition = _home;
            }
            foreach (Tab t in Tabs)
            {
                if (t.Button != null)
                {
                    Unstack(t);
                }
                if (t.Words != null)
                {
                    UnityEngine.Object.Destroy(t.Words.gameObject);
                }
            }
            Tabs.Clear();
            if (_return != null)
            {
                UnityEngine.Object.Destroy(_return.gameObject);
            }
            if (_holder != null)
            {
                UnityEngine.Object.Destroy(_holder.gameObject);
            }
            _page = null;
            _value = null;
            _label = null;
            _return = null;
            _valueRect = null;
            _holder = null;
            _hidden = false;
            _sayAt = 0;
        }

        private static void Off(string why)
        {
            _failed = true;
            UiClone.Fallback(why + ", so the funds' returns are not shown on it");
            Remove();
        }

        private static void Fail(Exception e) => Off("the fund return on EconoView's Investments page failed (" + FaultWords.Of(e) + ")");

        /// <summary>The watch's guard switched it off: the page as the game built it, and off for the session.</summary>
        internal static void Stop()
        {
            _failed = true;
            Remove();
        }
    }

    /// <summary>The fund return's look a frame while the game's Investments page is on (it is on the page's own copy, so it goes with it); guarded.</summary>
    internal sealed class FundReturnWatch : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("ui", "FundReturnWatch", typeof(FundReturnWatch));
        private static readonly int Hot = HotSpots.Slot("Ui: FundReturnWatch.LateUpdate");

        private void OnEnable() => FundReturnPage.Again();

        private void LateUpdate()
        {
            using var hotSpot = HotSpots.Time(Hot);
            if (FrameGuard.Off)
            {
                enabled = false;
                FundReturnPage.Stop();
                return;
            }
            try
            {
                FundReturnPage.Frame();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
                FundReturnPage.Stop();
            }
        }
    }
}
