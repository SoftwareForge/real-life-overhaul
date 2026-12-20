using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BAModAPI;
using Localizor.LanguageChangeEvent;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Pages for the HUD phone's grid and the full menu's row of app buttons (PagerRules), which the mod's apps would
    /// overflow: the game's apps first, the mod's in one order, other mods' after, a More apps button on every page's last
    /// tile; with the option App folders the mod's apps in folders and two kept first on the home screen
    /// (PhoneLayoutRules). The More apps button is a tile of the grid itself, after the page's apps and the empty tiles that
    /// fill a short page, so the grid's own layout puts it on the last tile of every page and every folder, wherever the
    /// grid moves (the owner, 1 Nov 2026: "The next button must be at the bottom instead it is random"). What it does is
    /// written on the grid (PageMark, RowAsBuilt) so any later pager carries on, and it steps aside for good for another
    /// mod paging the same grid (PagerAsideRules), keeping the phone within the screen after. Costs nothing a frame: it
    /// acts on the grid's events, at most one pass before the canvas is drawn; a change of the full menu bar's width is
    /// laid out once, after it has held still.
    /// </summary>
    public sealed partial class PhoneGridPager : MonoBehaviour, IScrollHandler
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "PhoneGridPager", typeof(PhoneGridPager));   // the game's calls of it

        private const string MoreName = "RealLife MoreApps";
        private const string GapName = "RealLife Page Gap";
        private const int RanksKept = 128;                               // before the record of names is started again
        private const string MoreTitleKey = "reallife_apps_more";       // "More apps", where the apps show their names
        private const string MorePageKey = "reallife_apps_page";        // "{page} / {pages}", under the name
        internal const string MoreGlyph = "Icon-Arrows";                  // the game's double chevron, white, 64 by 64
        private const string MoreIconName = "AppIcon-MoreApps";
        internal const float GlyphShare = 0.42f;                          // of the tile: the glyph's size on every app icon of the mod's
        private const float LineStep = 1.25f;                            // font sizes, from the name's line to the page's, on the HUD phone's button
        internal static readonly Color32 MoreTop = new Color32(240, 242, 245, 255);     // upper left of the tile: a light grey, unlike any app's colour
        internal static readonly Color32 MoreBottom = new Color32(196, 201, 209, 255);  // lower right of the tile
        internal static readonly Color32 MoreInk = new Color32(54, 62, 76, 255);        // the glyph: dark on the light tile

        public static IModLogger Logger;

        private static FieldInfo _pictureField;
        private static bool _pictureLooked;
        private static Sprite _drawnGlyph;

        private Transform _template;
        private readonly List<Transform> _apps = new List<Transform>(24);
        private readonly List<MonoBehaviour> _scripts = new List<MonoBehaviour>(4);
        private int _page;
        private bool _aside;        // someone else pages this grid
        private bool _working;      // our own changes must not start another pass
        private bool _ready;        // the template is known
        private float _lastTurn;
        private bool _strip;            // the full menu's row of app buttons, not the HUD phone's grid
        private RectTransform _rightData;
        private int _tiles;             // the strip's tiles on a page, for the bar's width it was worked out for (0: not yet)
        private int _gameApps = -1;     // the buttons of the game's own apps, found once (-1: not yet)
        private int _gameShown;         // of those, how many are among the apps now
        private float _measuredFor = float.NaN;   // the bar's width the strip's tiles were worked out for (NaN: not yet)
        private readonly HashSet<Transform> _gameButtons = new HashSet<Transform>();
        private readonly List<Transform> _found = new List<Transform>(24);
        private bool[] _isGame = new bool[32];
        private int[] _order = new int[32];
        private int[] _rank = new int[32];                                           // each button's place among the mod's apps, -1 for the game's and other mods'
        private readonly Dictionary<Transform, int> _ranks = new Dictionary<Transform, int>(32);   // ...read once from its name
        private float _pagesLeft;       // the strip's left edge for a page: a full page centred in the room
        private float _room = float.NaN;   // from where the game's row begins to the money's box (NaN: not measured)
        private bool _own;              // only the game's own apps: laid out as the game lays them out
        private bool _pending;          // a pass is asked for before the frame is drawn
        private bool _settling;         // the bar's width is watched until it holds still
        private const int SettleFrames = 3;   // frames the bar's width holds still before its tiles are worked out again
        private bool _checkDue;         // the menu has opened: one diagnostics line on where the row ends
        private RectTransform _more;    // the "More apps" button: a tile of the grid, the last of every page
        private readonly List<Transform> _gaps = new List<Transform>(PagerRules.PhoneTiles);   // the empty tiles that fill a short page
        private TextLocalizationComponent _morePage;
        private global::UI.Elements.Badge _moreBadge;
        private int _badgeShown = -1;   // the number last put on the button's badge
        private UnityEngine.Events.UnityAction<AppName> _onBadge;   // the game's word that a badge changed, through the guard: kept for taking off
        private int _labelPage = -1, _labelPages = -1;
        private Canvas.WillRenderCanvases _late;
        private static bool _toldByHand;
        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly Dictionary<Type, bool> KnownScripts = new Dictionary<Type, bool>(8);   // true for the game's, Unity's and the mod's scripts, false for another mod's

        private readonly List<Transform> _items = new List<Transform>(24);   // what the pages hold, in order: buttons and folders' tiles
        private readonly List<Transform> _sorted = new List<Transform>(40);  // every child in the order it is to stand (Order)
        private int[] _kind = new int[32];                                   // each of _apps: the game's, the mod's or another mod's
        private int[] _place = new int[32];                                  // ...where the layout puts it (the home screen while pinned)
        private int[] _pin = new int[32];                                    // ...its place among the pins, -1 for none
        private int[] _badge = new int[32];                                  // ...the number on its badge
        private int[] _itemOf = new int[32];                                 // ...its place among _items, -1 if not there
        private int[] _view = new int[48];
        private readonly int[] _members = new int[PhoneLayoutRules.FolderCount];   // each folder's apps on this phone
        private readonly int[] _sums = new int[PhoneLayoutRules.FolderCount];      // ...and their numbers added up
        private PhoneFolders _folders;   // the folders', Back and empty tiles: made when folders are first shown
        private bool _foldered;          // this pass lays the grid out in folders
        private int _open = -1;          // the folder whose page shows; -1 for the home screen
        private int _inDock;             // the apps pinned on this phone, any kind
        private Action _onLayout;        // the layout's word that it changed, kept for taking off
        private PhoneFolderKeys _keys;   // the game's cancel key while a folder of the HUD phone's is open
        private bool _noFolders;         // the folders' tiles could not be made: plain pages for this grid

        /// <summary>The HUD phone's pager and the full menu row's, while they stand.</summary>
        public static PhoneGridPager Hud { get; private set; }

        /// <summary>
        /// Above 0 while the mod's apps are put on the phone (PhoneApp): a button's arrival lays no grid out, and the line's last
        /// has each pager lay its grid out once for all of them.
        /// </summary>
        internal static int Holding;

        /// <summary>The passes laid out in the session, for PhoneApp's self-check: none while <see cref="Holding"/>.</summary>
        internal static int Passes { get; private set; }
        public static PhoneGridPager Strip { get; private set; }

        public int Pages { get; private set; } = 1;
        public int Count => _apps.Count;
        public bool SteppedAside => _aside;

        // The HUD phone's fifteen (the game's eight once another mod grew the phone); the full menu's as many as fit (the game's own row until measured).
        private int Tiles => _strip ? (_tiles > 0 ? _tiles : PagerRules.StripTiles(_gameApps)) : _classic ? PagerRules.PhoneTilesBuilt : PagerRules.PhoneTiles;

        // The tiles of a page that hold the view's items: all but a folder's Back tile.
        private int ItemTiles => _foldered ? PhoneLayoutRules.ItemTiles(_strip, Tiles, _open >= 0) : Tiles;

        /// <summary>The folder whose page shows, -1 for the home screen.</summary>
        public int Folder => _open;

        public bool Foldered => _foldered;

        /// <summary>The apps on this phone the layout pins first on the home screen.</summary>
        public int InDock => _inDock;

        /// <summary>A folder's apps on this phone, as last laid out.</summary>
        public int Members(int folder)
        {
            return folder >= 0 && folder < _members.Length ? _members[folder] : 0;
        }

        /// <summary>Pages for the HUD phone's grid.</summary>
        public static PhoneGridPager On(Transform grid, Transform template)
        {
            if (grid == null)
            {
                return null;
            }
            PhoneGridPager pager = grid.GetComponent<PhoneGridPager>();
            if (pager == null)
            {
                pager = grid.gameObject.AddComponent<PhoneGridPager>();   // its OnEnable runs here, before the template is known: it waits
            }
            pager._template = template;
            pager._ready = true;
            Hud = pager;
            pager.ReadFrame();
            pager.HearBadges();
            pager.HearLayout();
            if (Holding == 0)
            {
                pager.Refresh();
            }
            return pager;
        }

        // The button counts every badge on the pages not showing, the game's own too.
        private void HearBadges()
        {
            if (_onBadge != null)
            {
                return;
            }
            _onBadge = Guard.Listener<AppName>(BadgeChanged);
            try
            {
                ListenBadges(true);
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                Guard.DoesWithout(e, "the game's own badges on the More apps button");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void ListenBadges(bool on)
        {
            if (on)
            {
                SmartphoneUI.OnUpdatedBadgeCount.AddListener(_onBadge);
            }
            else
            {
                SmartphoneUI.OnUpdatedBadgeCount.RemoveListener(_onBadge);
            }
        }

        private void BadgeChanged(AppName app)
        {
            if (this != null)
            {
                Paint();
            }
        }

        /// <summary>
        /// Pages for the full menu's row, whose room begins after the <paramref name="title"/>'s widest name (the bar's app name)
        /// and ends at <paramref name="rightData"/>, the box of the money, date and time.
        /// </summary>
        public static PhoneGridPager OnStrip(Transform strip, Transform template, RectTransform rightData, TMP_Text title)
        {
            if (strip == null || !(strip is RectTransform) || strip.GetComponent<HorizontalLayoutGroup>() == null)
            {
                return null;   // not the row the game builds: left as it is
            }
            PhoneGridPager pager = strip.GetComponent<PhoneGridPager>();
            if (pager == null)
            {
                pager = strip.gameObject.AddComponent<PhoneGridPager>();
            }
            pager._strip = true;
            pager._rightData = rightData;
            pager.HearTitle(title);
            if (strip.parent is RectTransform bar)
            {
                RowBarWatch watch = bar.GetComponent<RowBarWatch>() ?? bar.gameObject.AddComponent<RowBarWatch>();
                watch.Pager = pager;   // the bar's width changes with the screen: the tiles are worked out again
            }
            pager._template = template;
            pager._ready = true;
            Strip = pager;
            pager.HearLayout();
            if (Holding == 0)
            {
                pager.Refresh();
            }
            return pager;
        }

        // A move, the option switched or the options read again: laid out again. Once for the pager.
        private void HearLayout()
        {
            if (_onLayout != null)
            {
                return;
            }
            _onLayout = Guard.Way(LayoutChanged);
            PhoneLayoutPrefs.Changed += _onLayout;
        }

        private void LayoutChanged()
        {
            if (this == null)
            {
                return;
            }
            if (!PhoneLayoutPrefs.On)
            {
                _open = -1;
            }
            Refresh();
        }

        private void Awake()
        {
            _late = new Canvas.WillRenderCanvases(Guard.Way(LatePass));   // one delegate for good: asking for a pass allocates nothing
        }

        private void OnEnable()
        {
            _checkDue = _strip;
            Refresh();
            if (_strip && !_aside)
            {
                ShowSelected();
            }
        }

        // The menu has opened: on the page (and folder) of the app it opens on.
        private void ShowSelected()
        {
            for (int i = 0; i < _apps.Count; i++)
            {
                Transform selected = _apps[i].Find("SelectedIcon");
                if (selected != null && selected.gameObject.activeSelf)
                {
                    ShowPageOf(_apps[i]);
                    return;
                }
            }
        }

        private void OnDisable()
        {
            if (_pending)
            {
                _pending = false;
                Canvas.willRenderCanvases -= _late;
            }
            if (_settling)
            {
                _settling = false;   // the grid's coroutines stop with it: a bar that changed width is measured when it shows again
                _measuredFor = float.NaN;
            }
        }

        private void OnTransformChildrenChanged()
        {
            if (Holding == 0)
            {
                Refresh();
            }
        }

        // The full menu bar's width changed (the screen or the interface's scale): its tiles are worked out again once the
        // width has held still, never a pass a frame while something tweens it. The HUD phone's grid needs nothing: its
        // tiles, the More apps button among them, are its own layout's.
        internal void BarChanged()
        {
            if (!_strip || _settling || _aside || !_ready || !isActiveAndEnabled)
            {
                return;
            }
            _settling = true;
            StartCoroutine(Guard.Routine(Settle()));
        }

        private System.Collections.IEnumerator Settle()
        {
            float last = float.NaN;
            int still = 0;
            while (still < SettleFrames)
            {
                yield return null;
                float width = transform.parent is RectTransform bar ? bar.rect.width : 0f;
                still = Mathf.Abs(width - last) <= PagerRules.WidthTolerance ? still + 1 : 0;
                last = width;
            }
            _settling = false;
            Changed();
        }

        /// <summary>
        /// A button was shown or hidden by any hand (its PageMark), or the phone changed size: one pass before the canvas is
        /// drawn, however many changed. Stood aside, the pass only keeps the phone within the screen.
        /// </summary>
        internal void Changed()
        {
            if (_aside && !_working)
            {
                FitLater();
                return;
            }
            if (_working || _aside || _pending || !_ready || !isActiveAndEnabled || Holding > 0)
            {
                return;   // our own changes, the grid is not showing (looked at again when it is), or apps going on (laid out after the last)
            }
            _pending = true;
            Canvas.willRenderCanvases += _late;
        }

        private void LatePass()
        {
            Canvas.willRenderCanvases -= _late;
            _pending = false;
            if (this != null && isActiveAndEnabled)
            {
                Refresh();
            }
        }

        public void Refresh()
        {
            if (_working || !_ready || this == null)
            {
                return;
            }
            _working = true;
            Passes++;
            try
            {
                if (!_aside && SomeoneElse())
                {
                    StepAside();
                }
                Collect();
                if (!_aside)
                {
                    View();
                    if (_strip)
                    {
                        StripPages();
                        if (_foldered != (FoldersWanted && !_noFolders))
                        {
                            View();   // the row was measured just now: it may have room for folders, or no longer
                            StripPages();
                        }
                    }
                    else
                    {
                        FitGrid();
                        Pages = PagerRules.Pages(_items.Count, ItemTiles);
                    }
                    _page = Mathf.Clamp(_page, 0, Pages - 1);
                    Apply();
                }
                else
                {
                    Fit();
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                StepAside();
            }
            finally
            {
                _working = false;
            }
        }

        private void OnDestroy()
        {
            if (_onLayout != null)
            {
                PhoneLayoutPrefs.Changed -= _onLayout;   // a static event: taken off on every path
                _onLayout = null;
            }
            if (Hud == this)
            {
                Hud = null;
                PhoneMove.Forget();   // the move list stands on the HUD
            }
            if (Strip == this)
            {
                Strip = null;
            }
            if (_onBadge != null)
            {
                try
                {
                    ListenBadges(false);   // the game's event outlives the city
                }
                catch (Exception e) when (Guard.Missing(e))
                {
                    Guard.DoesWithout(e, "the game's own badges on the More apps button");
                }
                _onBadge = null;
            }
            ForgetTitle();
            if (GameManager.isCitySceneBeingUnloaded)
            {
                return;   // the interface goes with the city
            }
            ShowAll();
            RestoreRow();
            RestoreGrid();
            DropTiles();
            DropRoom();
            DropFolders();
        }
    }
}
