using System;
using UI.Smartphone.Apps.MyEmployees;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// MyEmployees' own tick boxes for the apps' tables (TableTickRules): the row's box and the mass actions' "all" box, taken
    /// out of AppShell.Make's copies under fixed names before the copies are trimmed, each outside the layout in the left
    /// padding and above the row's click. Also keeps the rows from growing under the pointer. A box the game no longer has is
    /// one log line; the table then shows its square (DataCellView.MakeMark).
    /// </summary>
    internal static class TableTickBox
    {
        public const string RowName = "RloTick", AllName = "RloTickAll";

        /// <summary>The row's massActionToggle, moved to be the row's own child named RowName, asleep and with no listener.</summary>
        public static void TakeRowBox(GameObject rowSource, GameObject rowCopy)
        {
            var cell = rowSource != null ? rowSource.GetComponent<EmployeeCellView>() : null;
            Transform box = cell != null && cell.massActionToggle != null ? Same(rowSource.transform, cell.massActionToggle.transform, rowCopy) : null;
            if (box == null)
            {
                UiClone.Fallback("the game's employee row has no tick box, so the tables keep their square");
                return;
            }
            Place(box, rowCopy.transform, RowName);
        }

        /// <summary>The mass actions' "all" box, moved under the header row as AllName, asleep and with no listener; null if missing.</summary>
        public static Toggle TakeAllBox(GameObject myEmployees, GameObject rootCopy, Transform headers)
        {
            var app = myEmployees != null ? myEmployees.GetComponent<MyEmployees>() : null;
            Toggle all = app != null && app.massActionsUI != null ? app.massActionsUI.massActionAllToggle : null;
            Transform box = all != null && headers != null ? Same(myEmployees.transform, all.transform, rootCopy) : null;
            if (box == null)
            {
                UiClone.Fallback("the game's tick-all box is not there, so the tables' headers have none");
                return null;
            }
            Place(box, headers, AllName);
            return box.GetComponent<Toggle>();
        }

        /// <summary>The row no longer grows under the pointer (ButtonEffects.scaleOnHover, as BuildModeKit.KeepSize); its box keeps its own.</summary>
        public static void KeepRowSize(GameObject rowPrefab)
        {
            if (rowPrefab == null)
            {
                return;
            }
            Transform box = rowPrefab.transform.Find(RowName);
            ButtonEffects[] effects = rowPrefab.GetComponentsInChildren<ButtonEffects>(true);
            for (int i = 0; i < effects.Length; i++)
            {
                if (box != null && effects[i].transform.IsChildOf(box))
                {
                    continue;
                }
                try
                {
                    JsonUtility.FromJsonOverwrite("{\"scaleOnHover\":false}", effects[i]);
                    if (JsonUtility.ToJson(effects[i]).IndexOf("\"scaleOnHover\":true", StringComparison.Ordinal) >= 0)
                    {
                        effects[i].enabled = false;
                    }
                }
                catch (Exception)
                {
                    effects[i].enabled = false;
                }
            }
        }

        // The copy's object at the original's place: the path below the original root, found below the copy's root.
        private static Transform Same(Transform originalRoot, Transform original, GameObject copyRoot)
        {
            if (copyRoot == null || !original.IsChildOf(originalRoot) || original == originalRoot)
            {
                return null;
            }
            string path = original.name;
            for (Transform t = original.parent; t != null && t != originalRoot; t = t.parent)
            {
                path = t.name + "/" + path;
            }
            return copyRoot.transform.Find(path);
        }

        // Outside the layout, centred in the left padding, above everything else of the parent, asleep until a table ticks.
        private static void Place(Transform box, Transform parent, string name)
        {
            box.SetParent(parent, false);
            box.name = name;
            LayoutElement element = box.GetComponent<LayoutElement>() ?? box.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            var rect = (RectTransform)box;
            Vector2 size = rect.rect.size;   // as authored, before the anchors change what sizeDelta means
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(TableTickRules.BoxPadLeft / 2f, 0f);
            float side = Math.Max(size.x, size.y);
            float scale = side > TableTickRules.BoxSize ? TableTickRules.BoxSize / side : 1f;   // the game's look, shrunk only to fit
            rect.localScale = new Vector3(scale, scale, 1f);
            Toggle toggle = box.GetComponent<Toggle>();
            if (toggle != null)
            {
                toggle.group = null;
                toggle.onValueChanged = new Toggle.ToggleEvent();   // nothing of the game's own wiring
                toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            box.SetAsLastSibling();
            box.gameObject.SetActive(false);
        }
    }
}
