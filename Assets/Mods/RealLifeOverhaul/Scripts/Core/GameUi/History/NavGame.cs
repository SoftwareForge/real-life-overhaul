using System;
using System.Runtime.CompilerServices;
using EnhancedUI.EnhancedScroller;
using Entities;
using UI;
using UI.Smartphone;
using UI.Smartphone.Apps.MyEmployees;
using UnityEngine;

namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>What became of a move's opening: under way, a page that cannot be opened any more, or a fault.</summary>
    internal enum RestoreResult
    {
        Started,
        Unreachable,
        Failed
    }

    /// <summary>
    /// The full menu's pages as the history reads and opens them (back-recon §8): the app showing (the active child of
    /// appsContainer), BizMan's business and tab, My Employees' tab, person and scroll, the open chat. Opens only through
    /// the game's and the mod's own open calls, never an app's action buttons, never the app already showing. A move can take
    /// more than a frame: <see cref="Restore"/> starts it and <see cref="Follow"/>, once a frame, finishes it
    /// (NavGame.Restore.cs). Any fault switches it off for the session, said once. Costs a few field reads a frame.
    /// </summary>
    internal static partial class NavGame
    {
        private static bool _off;

        /// <summary>False after a fault: the history is off for the session.</summary>
        internal static bool Ready => !_off;

        /// <summary>The page showing; false when the menu is closed or nothing is readable.</summary>
        internal static bool Measure(out NavStep now)
        {
            now = default(NavStep);
            if (_off)
            {
                return false;
            }
            try
            {
                return Read(out now);
            }
            catch (Exception e)
            {
                Fault(e, "reading the full menu's page");
                now = default(NavStep);
                return false;
            }
        }

        /// <summary>True while a Back or Forward must wait: the game's help, a question or a dialog up, typing, the mod's keys held, the map or the options open.</summary>
        internal static bool Blocked()
        {
            if (_off)
            {
                return true;
            }
            if (TypingNow.Now || Keys.Suspended || GameConfirm.IsOpen)
            {
                return true;
            }
            try
            {
                return GameGates();
            }
            catch (Exception e)
            {
                Fault(e, "reading whether the game has a window up");
                return true;
            }
        }

        /// <summary>
        /// BizMan's settings with changes not saved, asked as the game asks (BizManUnsaved): true when that took the move,
        /// the game's notice or its question up. On yes the business page is left as the game leaves it, then <paramref name="go"/> runs.
        /// </summary>
        internal static bool AskUnsaved(Action go)
        {
            if (_off)
            {
                return true;
            }
            try
            {
                return Ask(go);
            }
            catch (Exception e)
            {
                Fault(e, "asking about BizMan's settings not saved");
                return true;
            }
        }

        /// <summary>The menu closed as Escape closes it (FullMenu.CloseFullMenu, with BizMan's question).</summary>
        internal static void Close()
        {
            if (_off)
            {
                return;
            }
            try
            {
                CloseMenu();
            }
            catch (Exception e)
            {
                Fault(e, "closing the full menu");
            }
        }

        /// <summary>True while the full menu is open.</summary>
        internal static bool MenuOpen()
        {
            if (_off)
            {
                return false;
            }
            try
            {
                return OpenNow();
            }
            catch (Exception e)
            {
                Fault(e, "reading whether the full menu is open");
                return false;
            }
        }

        /// <summary>The save being played, to tell a load by; null with none.</summary>
        internal static object Save()
        {
            if (_off)
            {
                return null;
            }
            try
            {
                return SaveNow();
            }
            catch (Exception e)
            {
                Fault(e, "reading the save being played");
                return null;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool OpenNow() => FullMenu.IsOpen;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static object SaveNow() => SaveGameManager.Current;

        /// <summary>True when the page now showing is where the move was heading, or the game's own page where the target's tab is gone; false while the move still sets its keys.</summary>
        internal static bool Reached(NavStep target, NavStep now)
        {
            bool mine = _target.SameKeys(target);
            if (mine && (_stage == Stage.BizOpen || _stage == Stage.TabCheck))
            {
                return false;   // the business or its tab is still to be set
            }
            return NavKeys.Reached(target, now, mine && _anyTab);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Read(out NavStep now)
        {
            now = default(NavStep);
            FullMenu menu = Menu();
            if (menu == null || !FullMenu.IsOpen || menu.appsContainer == null)
            {
                return false;
            }
            GameObject app = Showing(menu.appsContainer);
            if (app == null)
            {
                return false;
            }
            now.App = app.name;
            switch (now.App)
            {
                case NavKeys.BizMan:
                    ReadBusiness(menu, ref now);
                    break;
                case NavKeys.MyEmployees:
                    ReadStaff(menu.myEmployees, ref now);
                    break;
                case NavKeys.Contacts:
                    now.Contact = menu.contactsApp != null && menu.contactsApp.selectedContact != null ? menu.contactsApp.selectedContact.id : null;
                    break;
            }
            return true;
        }

        // The app panel showing: the one child of appsContainer the game (SelectApp) or the mod (PhoneApp.Select) left on.
        private static GameObject Showing(Transform apps)
        {
            for (int i = 0; i < apps.childCount; i++)
            {
                GameObject child = apps.GetChild(i).gameObject;
                if (child.activeSelf)
                {
                    return child;
                }
            }
            return null;
        }

        // A business's page, its address and tab; BizMan's list has neither.
        private static void ReadBusiness(FullMenu menu, ref NavStep now)
        {
            BizManBusiness b = menu.bizMan != null ? menu.bizMan.business : null;
            if (b == null || !b.gameObject.activeSelf || b.address == null)
            {
                return;
            }
            now.Address = NavKeys.Address(b.address.streetName, b.address.streetNumber);
            now.Tab = now.Address != null ? FieldOf(GameContract.BizTab).GetValue(b) as string : null;
        }

        // The game clears these as the app is left, in that frame: read every frame, they are the page's payload.
        private static void ReadStaff(MyEmployees staff, ref NavStep now)
        {
            if (staff == null)
            {
                return;
            }
            now.StaffTab = staff.CurrentTab;
            EmployeeInstance person = staff.SelectedEmployeeInstance;
            now.Person = person != null ? person.id : null;
            EnhancedScroller scroller = ScrollerOf(staff, now.StaffTab);
            now.Scroll = scroller != null ? scroller.ScrollPosition : 0f;
        }

        private static EnhancedScroller ScrollerOf(MyEmployees staff, string tab)
        {
            if (tab == NavKeys.Candidates)
            {
                return staff.candidateScrollerController != null ? staff.candidateScrollerController.scroller : null;
            }
            return staff.employeeScrollerController != null ? staff.employeeScrollerController.scroller : null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool GameGates()
        {
            return HelpSystem.IsVisible || HudConfirm.isOpen || DialogController.current != null || CityMap.IsOpen || Scenes.MainMenu.Options.IsVisible;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Ask(Action go)
        {
            return BizManUnsaved.Held(Menu(), "when Back or Forward leaves the page", () => Yes(go), NoQuestion);
        }

        // Yes to leaving the settings: the business page goes off as the game's own leaving takes it off, so its settings page
        // (the game tests whether that page is on) asks nothing again; then the move goes on.
        private static void Yes(Action go)
        {
            try
            {
                LeaveSettings();
                go?.Invoke();
            }
            catch (Exception e)
            {
                Fault(e, "leaving BizMan's settings not saved");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void LeaveSettings()
        {
            FullMenu menu = Menu();
            global::UI.Smartphone.Apps.BizMan.BizMan biz = menu != null ? menu.bizMan : null;
            if (biz != null && biz.gameObject.activeInHierarchy && biz.business != null && biz.business.gameObject.activeSelf)
            {
                biz.Open(null, null);
            }
        }

        private static bool _noQuestionSaid;

        private static void NoQuestion()
        {
            if (!_noQuestionSaid)
            {
                _noQuestionSaid = true;
                UiClone.Fallback("BizMan's settings have changes not saved, and this game's question whether to leave them could not be shown, so Back and Forward stay put");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CloseMenu()
        {
            FullMenu menu = Menu();
            if (menu != null && FullMenu.IsOpen)
            {
                menu.CloseFullMenu();
            }
        }

        private static FullMenu Menu()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            return uis != null ? uis.fullMenu : null;
        }

        // A private member through the game contract; one this game lacks is a fault like any other.
        private static System.Reflection.FieldInfo FieldOf(GameMember member)
        {
            System.Reflection.FieldInfo field = member.Field;
            if (field == null)
            {
                throw new MissingFieldException(member.TypeName, member.Name);
            }
            return field;
        }

        // The first fault switches the history off for the session, in one line.
        private static void Fault(Exception e, string doing)
        {
            if (_off)
            {
                return;
            }
            _off = true;
            Abandon();
            if (!Guard.DoesWithout(e, "the full menu's Back and Forward (" + doing + ")", "they are off for this session"))
            {
                UiClone.Fallback("the full menu's Back and Forward are off for this session after an error " + doing + ", " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
