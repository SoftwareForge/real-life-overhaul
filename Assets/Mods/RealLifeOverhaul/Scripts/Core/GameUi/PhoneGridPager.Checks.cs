using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The pager's checks for the session's tests: what shows against a page, and every button in exactly one place.</summary>
    public sealed partial class PhoneGridPager
    {
        /// <summary>
        /// "PASS" when the grid shows no more than a page: with this pager, a page's tiles and the page count it works out from
        /// what stands in the grid, and no app button hidden there without its mark (which other mods' pagers never show);
        /// stepped aside, whoever pages the grid shows and hides them. Else what is wrong.
        /// </summary>
        public string PageCheck()
        {
            int shown = 0, unmarked = 0, buttons = 0;
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child == _template || !(child is RectTransform placed) || Ignored(placed))
                {
                    continue;
                }
                bool on = child.gameObject.activeSelf;
                shown += on ? 1 : 0;
                if (child.GetComponent<AppButton>() != null)
                {
                    buttons++;
                    unmarked += !on && !PagedOff(child) ? 1 : 0;
                }
            }
            int tiles = _strip ? Tiles : PagerRules.PhoneTiles;
            int wanted = PagerRules.Pages(_items.Count, ItemTiles);
            string said = buttons + " app buttons in the grid, " + shown + " showing (a page holds " + tiles + ")";
            if (_aside)
            {
                return said + "; another mod pages this grid: PASS (it shows and hides them)";
            }
            string more = MoreSays(out bool moreOk);
            bool ok = shown <= tiles && Pages == wanted && unmarked == 0 && moreOk;
            return said + ", " + Pages + " page(s) for " + _items.Count + " item(s) (wanted " + wanted + "), " + unmarked + " hidden without a page mark, " + more + ": "
                   + (ok ? "PASS" : "FAIL");
        }

        /// <summary>"PASS" when every button is in exactly one place and each folder's tile stands while it has apps; else what is wrong.</summary>
        public string Check()
        {
            int count = _apps.Count;
            if (_aside)
            {
                return "another mod pages this grid: PASS (nothing of the folders is on it)";
            }
            if (!_foldered)
            {
                return count + " apps on " + Pages + " page(s), no folders (" + (PhoneLayoutPrefs.On ? "no room for them" : "the option is off") + "): "
                       + (_items.Count == count ? "PASS" : "FAIL, " + _items.Count + " on the pages");
            }
            var seen = new int[count];
            var view = new int[count + PhoneLayoutRules.FolderCount];
            var members = new int[PhoneLayoutRules.FolderCount];
            int tiles = 0;
            for (int folder = -1; folder < PhoneLayoutRules.FolderCount; folder++)
            {
                int n = PhoneLayoutRules.View(_kind, _place, count, folder, !_strip, view, members);
                for (int j = 0; j < n; j++)
                {
                    if (view[j] >= 0)
                    {
                        seen[view[j]]++;
                    }
                    else if (folder < 0)
                    {
                        tiles++;
                    }
                }
            }
            int lost = 0, twice = 0, folders = 0, inFolders = 0;
            for (int i = 0; i < count; i++)
            {
                lost += seen[i] == 0 ? 1 : 0;
                twice += seen[i] > 1 ? 1 : 0;
            }
            for (int f = 0; f < PhoneLayoutRules.FolderCount; f++)
            {
                folders += members[f] > 0 ? 1 : 0;
                inFolders += members[f];
            }
            bool ok = lost == 0 && twice == 0 && tiles == folders;
            return count + " buttons: " + inFolders + " in " + folders + " folder(s), " + _inDock + " kept first, " + (count - inFolders - _inDock) + " on the home screen; "
                   + (_open >= 0 ? "the folder " + PhoneLayoutRules.FolderIds[_open] + " open, " : string.Empty) + _items.Count + " item(s) on " + Pages + " page(s): "
                   + (ok ? "PASS" : "FAIL, " + lost + " lost, " + twice + " twice, " + tiles + " folder tile(s) for " + folders + " folder(s)");
        }
    }
}
