using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using Helpers;
using Localizor.LanguageChangeEvent;
using RealLifeOverhaul.GameUi;
using TMPro;
using UI;
using UI.Smartphone.Apps.BizMan;
using UI.Smartphone.Apps.BizMan.PricingManagers;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A pricing plan's strategy on the game's own Pricing Managers page, for the player on the game's interface: a Strategy button
    /// beside Apply suggested prices (a copy of it) that opens the game's list window with the plan's facts, its strategy's rows and
    /// Reset to yesterday. It stands only while the company keeps the plans' strategies, the kit does not draw BizMan, the page is on
    /// screen and the plan chosen is the player's own, whether or not the game shows Apply (hidden, its slot takes the button). The
    /// kit's plan page (Ui/BizMan/Ops/BizManScreen.Managers.cs) has the same rows; both read and write the director's own
    /// (CompanyDirector.PlanStrategy, SetPlanStrategy, ResetPlan) and show the facts of <see cref="PricePlanFacts"/>. Made once BizMan's
    /// page is there and looked at once a second from the director; nothing runs a frame. Put in place again only when Apply's edges
    /// move or it is shown or hidden, and only while the page is on screen. A page the game does not
    /// build as expected is left as it is, with one line in Player.log.
    /// </summary>
    internal static partial class PricingStrategyPage
    {
        private const string ButtonName = "RealLifePricingStrategy";
        private const float Gap = 16f;   // the game's units between the button and Apply suggested prices

        private static PricingManagerPlanUI _ui;
        private static GameObject _button;
        private static RectTransform _apply;
        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly List<PageBox> Others = new List<PageBox>(8);
        private static Vector4 _placed;   // Apply's edges (left, right, bottom, top) the button was last placed against
        private static bool _placedShown; // ...and whether Apply was shown then
        private static bool _spot;        // the button found a clear place there
        private static bool _toldNoRoom;
        private static bool _failed;

        /// <summary>A city loaded: the button may be made again.</summary>
        public static void Begin()
        {
            _failed = false;
            _toldNoRoom = false;
            Forget();
        }

        /// <summary>The city is unloading: the window and the button go with it.</summary>
        public static void End()
        {
            Window.Destroy(e => CompanyDirector.Logger?.Error(e));
            Forget();
        }

        private static void Forget()
        {
            _ui = null;
            _button = null;
            _apply = null;
            _plan = null;
            Stood.Forget();
        }

        /// <summary>Once a second from the director: the button is made once BizMan's pricing page is there, and shows while a plan of the player's is chosen.</summary>
        public static void Keep(bool wanted)
        {
            if (_failed)
            {
                return;
            }
            try
            {
                if (_button == null)
                {
                    if (!wanted)
                    {
                        return;
                    }
                    Make();
                    if (_button == null)
                    {
                        return;
                    }
                }
                // The menu's own state too: a closed menu may leave the page active. The plan is asked for last, as it reads the save's buildings.
                PricingManagerPlan chosen = wanted && global::UI.Smartphone.FullMenu.IsOpen && Placed() ? Chosen() : null;
                bool show = chosen != null;
                if (_button.activeSelf != show)
                {
                    _button.SetActive(show);
                }
                if (Window.IsOpen && _plan != null && (!show || chosen.id != _plan))
                {
                    // BizMan's page went away (or another plan was chosen): a list left open would be one the player cannot see, or one of another plan.
                    Window.Close();
                }
            }
            catch (Exception e)
            {
                _failed = true;
                CompanyDirector.Logger?.Error(e);
                CloseQuietly();   // Keep runs no more: a list left open would stay on the menu's canvas for the session
                Remove();
            }
        }

        private static void CloseQuietly()
        {
            try
            {
                Window.Close();
            }
            catch (Exception e)
            {
                CompanyDirector.Logger?.Error(e);
            }
        }

        // The plan the game's page shows now, when it is the player's own and still one of the game's (a deleted plan may stay in the page's field).
        private static PricingManagerPlan Chosen()
        {
            var plan = _ui != null && GameContract.PriceUiPlan.Field != null ? GameContract.PriceUiPlan.Field.GetValue(_ui) as PricingManagerPlan : null;
            return plan != null && !string.IsNullOrEmpty(plan.id) && PricingManagerHelper.GetPlanFromId(plan.id) != null && CompanyDirector.PlanMine(plan) ? plan : null;
        }

        private static void Make()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            PricingManagersPlanList list = business != null ? business.pricingManagersPlanList : null;
            if (list == null)
            {
                return;   // BizMan is not built yet
            }
            var ui = GameContract.PriceList.Field != null ? GameContract.PriceList.Field.GetValue(list) as PricingManagerPlanUI : null;
            var goods = ui != null && GameContract.PriceGoods.Field != null ? GameContract.PriceGoods.Field.GetValue(ui) as Component : null;
            var apply = goods != null && GameContract.PriceSuggest.Field != null ? GameContract.PriceSuggest.Field.GetValue(goods) as Button : null;
            if (ui == null || apply == null || GameContract.PriceUiPlan.Field == null || !(apply.transform is RectTransform) || apply.transform.parent == null
                || Label(apply.transform) == null)
            {
                UiClone.Fallback("the game's Pricing Managers page is not built as expected, so the pricing strategy is not put on it");
                _failed = true;
                return;
            }
            GameObject copy = UnityEngine.Object.Instantiate(apply.gameObject, apply.transform.parent, false);
            copy.name = ButtonName;
            UiClone.Key(Label(copy.transform), "reallife_ui_bizops_strategy");
            Button button = UiClone.Rewire(copy.transform, Clicked);
            foreach (TooltipTarget tip in copy.GetComponentsInChildren<TooltipTarget>(true))
            {
                UnityEngine.Object.Destroy(tip);   // Apply's tooltip would describe Apply
            }
            if (button != null)
            {
                button.interactable = true;   // a copy of a greyed Apply would be greyed for good
            }
            if (copy.transform.parent.GetComponent<LayoutGroup>() != null)
            {
                copy.transform.SetSiblingIndex(apply.transform.GetSiblingIndex());   // the game's layout puts it before Apply
            }
            copy.SetActive(false);
            _ui = ui;
            _button = copy;
            _apply = (RectTransform)apply.transform;
            _placed = new Vector4(float.NaN, 0f, 0f, 0f);
            CompanyDirector.Logger?.Info("Company: a Strategy button is on the game's Pricing Managers page.");
        }

        // The button's words: the game's localised text on it, else its plain text.
        private static Component Label(Transform button)
        {
            Component text = button.GetComponentInChildren<TextLocalizationComponent>(true);
            return text != null ? text : button.GetComponentInChildren<TMP_Text>(true);
        }

        // True while the page is on screen and the button stands clear in it. Apply shown: beside it; Apply hidden (the game hides it in
        // some states of a plan): in its slot, as last laid out. The page, not Apply, decides whether the button shows. Worked out again
        // only when an edge of Apply moved or Apply was shown or hidden.
        private static bool Placed()
        {
            if (_apply == null || _ui == null || !_ui.gameObject.activeInHierarchy)
            {
                return false;
            }
            var copy = (RectTransform)_button.transform;
            if (!copy.parent.gameObject.activeInHierarchy)
            {
                return false;   // the part of the page Apply stands in is hidden: so would the button be
            }
            if (copy.parent.GetComponent<LayoutGroup>() != null)
            {
                return true;   // one more of the game's buttons in its own layout, which takes Apply's place while it is hidden
            }
            bool shown = _apply.gameObject.activeInHierarchy;
            _apply.GetWorldCorners(Corners);
            var edges = new Vector4(Corners[0].x, Corners[2].x, Corners[0].y, Corners[2].y);
            if (!float.IsNaN(_placed.x) && shown == _placedShown && (edges - _placed).sqrMagnitude < 0.0001f)
            {
                return _spot;
            }
            _placed = edges;
            _placedShown = shown;
            _spot = Place(copy, _apply, shown);
            if (!_spot && !_toldNoRoom)
            {
                _toldNoRoom = true;
                UiClone.Fallback("the game's Pricing Managers page has no clear room beside Apply suggested prices, so the Strategy button is not shown");
            }
            return _spot;
        }

        // Apply shown: on its left, else its right, else under it; hidden: in its slot first. Inside their parent and clear of its other parts.
        private static bool Place(RectTransform copy, RectTransform apply, bool shown)
        {
            PageBox at = Box(apply);
            var parent = (RectTransform)apply.parent;
            Others.Clear();
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i) is RectTransform part && part != copy && part != apply && part.gameObject.activeInHierarchy)
                {
                    Others.Add(Box(part));
                }
            }
            float scale = Mathf.Max(0.0001f, apply.lossyScale.x);
            if (PricingPageRules.Spot(at, shown, Box(parent), Others, Gap * scale, out PageBox spot) == PricingPageRules.None)
            {
                return false;
            }
            copy.sizeDelta = apply.sizeDelta;
            copy.position = apply.position + new Vector3(spot.Left - at.Left, spot.Bottom - at.Bottom, 0f);
            return true;
        }

        private static PageBox Box(RectTransform r)
        {
            r.GetWorldCorners(Corners);
            return new PageBox(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
        }

        private static void Remove()
        {
            if (_button != null)
            {
                UnityEngine.Object.Destroy(_button);
            }
            _button = null;
            _apply = null;
        }
    }
}
