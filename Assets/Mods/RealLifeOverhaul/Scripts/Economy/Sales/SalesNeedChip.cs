using System;
using System.Collections;
using BAModAPI;
using EnhancedUI.EnhancedScroller;
using Extensions;
using Localizor.LanguageChangeEvent;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using TMPro;
using UI;
using UI.Load;
using UI.Smartphone;
using UI.Smartphone.Apps.BizMan;
using UI.Smartphone.Apps.BizMan.PurchasingAgent;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The game's own Purchasing agents page (BizMan › HQ) shows the week's need from the Company's Sales sheet: a fifth chip
    /// "Need/wk: 2.188" beside the game's "Sold" in the panel that opens under the chosen good. Opening a row always reloads the
    /// game's table (ReloadData, GetCellView, SetData, OpenBottomPart), so this stands in as the table's scroller delegate,
    /// hands every call on, and writes the chip into the cell the game's GetCellView returns. The chip is a copy of the Sold
    /// chip without the game's scripts, made once per cell; where the chips stand in no layout, the need goes after the Sold
    /// figure instead. Nothing of the game's plan, targets or orders is touched.
    /// COST: no Update; a one-second real-time timer (a reference comparison); a row the scroller draws, one look-up.
    /// </summary>
    public sealed class SalesNeedChip : MonoBehaviour
    {
        internal static readonly FeatureGuard Shown = Guard.For(null, "SalesNeedChip", typeof(SalesNeedChip));

        public static IModLogger Logger;

        internal const string ChipName = "RloNeedChip";
        private const string Arrow = " → ";

        private static bool _toldFallback;
        private NeedTable _table;

        private void Awake()
        {
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            _table?.GiveBack();
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    Guard.Fail(Shown, e, this);   // five faults in a row switch it off, and the table is given back
                }
            }
        }

        private void Step()
        {
            if (Shown.Off)
            {
                _table?.GiveBack();
                return;
            }
            if (SaveGameManager.Current == null || LoadScene.isLoading)
            {
                return;
            }
            PurchasingAgentProductsScrollerController goods = Goods();
            if (goods == null)
            {
                return;
            }
            if (_table == null || !ReferenceEquals(_table.Goods, goods))
            {
                _table?.GiveBack();
                _table = new NeedTable(goods);
            }
            _table.Keep();
        }

        // The city's purchasing agents' table of goods, or null while the phone or the page is not there.
        private static PurchasingAgentProductsScrollerController Goods()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            FullMenu menu = uis != null ? uis.fullMenu : null;
            BizMan bizMan = menu != null ? menu.bizMan : null;
            BizManBusiness business = bizMan != null ? bizMan.business : null;
            PurchasingAgentsPlanList list = business != null ? business.purchasingAgentsPlanList : null;
            PurchasingAgentPlanUI plan = list != null ? list.purchasingAgentPlanUISettings : null;
            return plan != null ? plan.productsScrollerController : null;
        }

        /// <summary>The chip's words for a need: "Need/wk: 2.188", a dash when the sheet does not know it.</summary>
        internal static string NeedText(int need)
        {
            return UiText.Fill("reallife_sales_note_need", "need", SalesText.NeedNote(need, n => n.ToFormattedNumber()));
        }

        /// <summary>The good's need from the sheet: -1 for a made good or one the sheet does not know.</summary>
        internal static int NeedOf(SalesSheet sheet, string item)
        {
            return sheet == null || item == null || sheet.Makes(item) ? -1 : sheet.NeedOf(item);
        }

        // The game's cell as its GetCellView handed it back: the chip written into its open panel.
        internal static void Write(PurchasingAgentProductCellView cell, PurchasingAgentProductModel model)
        {
            if (Shown.Off || cell == null || cell.bottomPanel == null || cell.soldLastWeekLabel == null || !cell.bottomPanel.activeSelf)
            {
                return;   // a closed row: a chip made before goes with its panel
            }
            CompanyDirector company = CompanyDirector.Instance;
            SalesSheet sheet = company != null ? company.Sales : null;
            string item = model != null && model.productRef != null ? model.productRef.itemName : null;
            Transform sold = SoldChip(cell);
            if (sold == null)
            {
                AfterSold(cell, sheet, item);
                return;
            }
            Transform chip = sold.parent.Find(ChipName);
            if (chip == null)
            {
                chip = MakeChip(sold);
                if (chip == null)
                {
                    return;
                }
            }
            bool known = sheet != null && item != null;   // no sheet (the company does not run): no chip
            if (chip.gameObject.activeSelf != known)
            {
                chip.gameObject.SetActive(known);
            }
            if (!known)
            {
                return;
            }
            string path = Path(sold, cell.soldLastWeekLabel.transform);
            Transform at = path.Length == 0 ? chip : chip.Find(path);
            var words = at != null ? at.GetComponent<TMP_Text>() : null;
            if (words != null)
            {
                words.text = NeedText(NeedOf(sheet, item));
            }
        }

        // The Sold chip: the child of the chips' row (the nearest parent the Sold and the Previous labels share) that holds the
        // Sold label. Null when that row is not a layout of the open panel, or the two labels share one chip.
        private static Transform SoldChip(PurchasingAgentProductCellView cell)
        {
            Transform panel = cell.bottomPanel.transform, sold = cell.soldLastWeekLabel.transform;
            Transform previous = cell.orderedLastWeekLabel != null ? cell.orderedLastWeekLabel.transform : null;
            Transform row = previous != null ? Shared(sold, previous) : null;
            if (row == null || (row != panel && !row.IsChildOf(panel)) || row.GetComponent<LayoutGroup>() == null)
            {
                return null;
            }
            for (Transform t = sold; t != null; t = t.parent)
            {
                if (t.parent == row)
                {
                    return previous.IsChildOf(t) ? null : t;
                }
            }
            return null;
        }

        // The nearest transform both stand under (or are).
        private static Transform Shared(Transform a, Transform b)
        {
            for (Transform t = a; t != null; t = t.parent)
            {
                if (b.IsChildOf(t))
                {
                    return t;
                }
            }
            return null;
        }

        // A copy of the Sold chip after it, made asleep and without the game's scripts (its localisation would write the game's
        // words again), then woken in the row.
        private static Transform MakeChip(Transform sold)
        {
            Transform sleep = UiClone.Dormant(sold.parent, "RloNeedChipAsleep");
            GameObject copy = UiClone.Asleep(sold.gameObject, sleep, ChipName);
            if (copy == null)
            {
                UnityEngine.Object.Destroy(sleep.gameObject);
                return null;
            }
            foreach (TextLocalizationComponent words in copy.GetComponentsInChildren<TextLocalizationComponent>(true))
            {
                UnityEngine.Object.DestroyImmediate(words);
            }
            UiClone.StripGameScripts(copy, null);
            copy.transform.SetParent(sold.parent, false);
            copy.transform.SetSiblingIndex(sold.GetSiblingIndex() + 1);
            copy.SetActive(true);
            UnityEngine.Object.Destroy(sleep.gameObject);
            return copy.transform;
        }

        // The label's path under the chip ("" when the chip is the label).
        private static string Path(Transform chip, Transform label)
        {
            string path = string.Empty;
            for (Transform t = label; t != null && t != chip; t = t.parent)
            {
                path = path.Length == 0 ? t.name : t.name + "/" + path;
            }
            return path;
        }

        // Chips in no layout: the need after the game's Sold figure ("Sold: 1.823 → 2.188"). What an earlier write put after the
        // arrow is cut first, so a cell reused for another good, or the game's own refresh, never keeps a need that is not its own.
        private static void AfterSold(PurchasingAgentProductCellView cell, SalesSheet sheet, string item)
        {
            var words = cell.soldLastWeekLabel.GetComponent<TMP_Text>();
            if (words == null || words.text == null)
            {
                return;
            }
            string text = words.text;
            int arrow = text.IndexOf(Arrow, StringComparison.Ordinal);
            if (arrow >= 0)
            {
                text = text.Substring(0, arrow);
            }
            int need = NeedOf(sheet, item);
            words.text = need < 0 ? text : text + Arrow + need.ToFormattedNumber();
            if (!_toldFallback)
            {
                _toldFallback = true;
                Logger?.Info("Sales need: the purchasing agents' chips stand in no layout; the week's need goes after the Sold figure instead of a chip of its own.");
            }
        }
    }

    /// <summary>
    /// The purchasing agents' scroller asks this for its rows instead of the game's table; every call is handed on, and the
    /// cell the game's GetCellView returns gets its need chip. The game's table makes itself the delegate in its Start: taken
    /// once it has, and again should it ever do so; given back when the guard switches the chip off.
    /// </summary>
    internal sealed class NeedTable : IEnhancedScrollerDelegate
    {
        internal readonly PurchasingAgentProductsScrollerController Goods;
        private bool _toldHeld;

        internal NeedTable(PurchasingAgentProductsScrollerController goods)
        {
            Goods = goods;
        }

        public void Keep()
        {
            EnhancedScroller scroller = Goods != null ? Goods.scroller : null;
            if (scroller == null)
            {
                return;
            }
            IEnhancedScrollerDelegate now = scroller.Delegate;
            if (ReferenceEquals(now, Goods))
            {
                scroller.Delegate = this;   // the scroller reloads at its next frame, so an open row gets its chip
            }
            else if (now != null && !ReferenceEquals(now, this) && !_toldHeld)
            {
                _toldHeld = true;
                SalesNeedChip.Logger?.Info("Sales need: the purchasing agents' goods are drawn by something else's hand; no need chip there.");
            }
        }

        public void GiveBack()
        {
            if (Goods != null && Goods.scroller != null && ReferenceEquals(Goods.scroller.Delegate, this))
            {
                Goods.scroller.Delegate = Goods;
            }
        }

        public int GetNumberOfCells(EnhancedScroller scroller)
        {
            try
            {
                return Goods.GetNumberOfCells(scroller);
            }
            catch (Exception e)
            {
                return Guard.Failed(SalesNeedChip.Shown, e, 0);
            }
        }

        public float GetCellViewSize(EnhancedScroller scroller, int dataIndex)
        {
            try
            {
                return Goods.GetCellViewSize(scroller, dataIndex);
            }
            catch (Exception e)
            {
                return Guard.Failed(SalesNeedChip.Shown, e, 100f);   // the game's closed row
            }
        }

        public EnhancedScrollerCellView GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)
        {
            EnhancedScrollerCellView cell = Goods.GetCellView(scroller, dataIndex, cellIndex);
            try
            {
                var data = Goods.data;
                SalesNeedChip.Write(cell as PurchasingAgentProductCellView, data != null && dataIndex >= 0 && dataIndex < data.Count ? data[dataIndex] : null);
            }
            catch (Exception e)
            {
                Guard.Fail(SalesNeedChip.Shown, e);
            }
            return cell;
        }
    }
}
