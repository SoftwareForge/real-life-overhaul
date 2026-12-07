using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Entities;
using Helpers;
using UI.Smartphone;
using UI.Smartphone.Apps.Contacts;
using UI.Smartphone.Apps.MyEmployees;
using UnityEngine;
using BizManApp = UI.Smartphone.Apps.BizMan.BizMan;

namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>
    /// Opening a page of the history again (back-recon §8): a game app by FullMenu.ShowApp only when it is not the one
    /// showing, a mod app by PhoneApp.OpenById, BizMan by BizMan.Open (the business and tab a frame after the app switch,
    /// then the game's own tab where the business lacks the one asked for), My Employees by its initialTab, ShowApp and
    /// DelayShowEmployee (the person only while still an employee or candidate) and its scroll once the list is loaded,
    /// Contacts by ShowApp and OpenAppWithContact. Never an app's action buttons.
    /// </summary>
    internal static partial class NavGame
    {
        private enum Stage
        {
            None,
            BizOpen,    // BizMan switched on: its business and tab next
            TabCheck,   // the business opened: is its tab one it has
            Staff,      // My Employees switched on: its person next
            Scroll,     // its list loading: the scroll once it is there
            Chat        // Contacts switched on: the chat next
        }

        private const int MostFrames = 30;      // frames a follow-up waits for its page (a question up is not counted)
        private const int ListFrames = 2;       // My Employees loads its list a frame after its tab (MyEmployees.ChangeTab, RunAfterOneFrame)

        private static Stage _stage;
        private static NavStep _target;         // the step the last move was heading for
        private static int _since;              // frames the follow-up has waited
        private static bool _anyTab;            // the business lacked the target's tab: the game's own tab counts as landed

        /// <summary>
        /// Starts opening the page of a step. Unreachable, with nothing done, for a business no longer the player's, an app
        /// no longer there, or the map; Failed after a fault. Started: <see cref="Follow"/> finishes it in the next frames.
        /// </summary>
        internal static RestoreResult Restore(NavStep target)
        {
            if (_off)
            {
                return RestoreResult.Failed;
            }
            Abandon();
            _target = target;
            _anyTab = false;
            try
            {
                return Start(target);
            }
            catch (Exception e)
            {
                Fault(e, "opening a page again");
                return RestoreResult.Failed;
            }
        }

        /// <summary>Once a frame, before <see cref="Measure"/>: the rest of a move that needed the app switched first or a list loaded.</summary>
        internal static void Follow()
        {
            if (_stage == Stage.None || _off)
            {
                return;
            }
            try
            {
                Next();
            }
            catch (Exception e)
            {
                Fault(e, "finishing a page opened again");
            }
        }

        /// <summary>True while a move's follow-up is still to come.</summary>
        internal static bool Following => _stage != Stage.None;

        /// <summary>A move's follow-up given up (another move, the history cleared, a load).</summary>
        internal static void Abandon()
        {
            _stage = Stage.None;
            _since = 0;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static RestoreResult Start(NavStep target)
        {
            FullMenu menu = Menu();
            if (menu == null || !FullMenu.IsOpen || menu.appsContainer == null || string.IsNullOrEmpty(target.App))
            {
                return RestoreResult.Failed;
            }
            if (!GameApp(target.App, out AppName app))
            {
                // a mod's app: opened as its button opens it; false when it is not on the phone
                bool opens = target.App.IndexOf(PhoneApp.WantMark) < 0 && (Active(menu, target.App) || PhoneApp.OpenById(target.App));
                return opens ? RestoreResult.Started : RestoreResult.Unreachable;
            }
            if (target.App == NavKeys.Map || menu.appsContainer.Find(target.App) == null)
            {
                return RestoreResult.Unreachable;   // the map is no app of the menu's (CityMap)
            }
            switch (target.App)
            {
                case NavKeys.BizMan:
                    return Business(menu, app, target);
                case NavKeys.MyEmployees:
                    Staff(menu, app, target);
                    return RestoreResult.Started;
                case NavKeys.Contacts:
                    Chat(menu, app, target);
                    return RestoreResult.Started;
                default:
                    Show(menu, app);
                    return RestoreResult.Started;
            }
        }

        // A game app by its panel's name, as FullMenu.SelectApp names them.
        private static bool GameApp(string name, out AppName app)
        {
            app = default(AppName);
            return char.IsLetter(name[0]) && Enum.TryParse(name, false, out app) && Enum.IsDefined(typeof(AppName), app);
        }

        // The game's app switch, never onto the app showing: ShowApp on it switches it off and on, which builds its page again.
        private static void Show(FullMenu menu, AppName app)
        {
            if (Active(menu, app.ToString()))
            {
                return;
            }
            menu.ShowApp(app);
        }

        private static bool Active(FullMenu menu, string name)
        {
            Transform panel = menu.appsContainer != null ? menu.appsContainer.Find(name) : null;
            return panel != null && panel.gameObject.activeSelf;
        }

        private static RestoreResult Business(FullMenu menu, AppName app, NavStep target)
        {
            BizManApp biz = menu.bizMan;
            if (biz == null)
            {
                return RestoreResult.Unreachable;
            }
            if (target.Address == null)
            {
                Show(menu, app);
                if (Active(menu, NavKeys.BizMan))   // not when the switch was refused: Open would switch again, a second question
                {
                    biz.Open(null, null);   // the list
                }
                return RestoreResult.Started;
            }
            if (RegistrationOf(target.Address) == null)
            {
                return RestoreResult.Unreachable;
            }
            if (Active(menu, NavKeys.BizMan))
            {
                OpenBusiness(biz, target);
            }
            else
            {
                Show(menu, app);
                _stage = Stage.BizOpen;   // the business once the app switch has happened
            }
            return RestoreResult.Started;
        }

        // A business of the player's own, as CompanyGame.OpenBizMan takes it; null for one that is not, or is gone.
        private static BuildingRegistration RegistrationOf(string address)
        {
            if (!NavKeys.Split(address, out string street, out int number))
            {
                return null;
            }
            BuildingRegistration reg = BuildingHelper.GetBuildingRegistration(new Address(street, number));
            return reg != null && reg.RentedByPlayer && reg.Address != null && GoingPublic.Mine(reg) ? reg : null;
        }

        private static void OpenBusiness(BizManApp biz, NavStep target)
        {
            BuildingRegistration reg = RegistrationOf(target.Address);
            if (reg == null)
            {
                Abandon();
                return;
            }
            biz.Open(reg.Address, target.Tab);
            _stage = Stage.TabCheck;   // a frame later, once the mod's own tabs are in (InteriorTab, LoyaltyTab)
            _since = 0;
        }

        // The tab asked for, where the business no longer has it: the game's own first tab instead (BizMan.SetInitialTab without one).
        private static void CheckTab(FullMenu menu)
        {
            BizManBusiness b = menu.bizMan != null ? menu.bizMan.business : null;
            if (b == null || !b.gameObject.activeInHierarchy || b.address == null || NavKeys.Address(b.address.streetName, b.address.streetNumber) != _target.Address)
            {
                return;
            }
            var tabs = FieldOf(GameContract.BizManTabs).GetValue(b) as List<string>;
            string tab = FieldOf(GameContract.BizTab).GetValue(b) as string;
            if (tabs != null && tabs.Count > 0 && (tab == null || !tabs.Contains(tab)))
            {
                _anyTab = true;
                menu.bizMan.Open(b.address, null);
            }
            else if (!string.Equals(tab, _target.Tab, StringComparison.Ordinal))
            {
                _anyTab = true;   // the game chose another tab it has (SetInitialTab's own choice, the Interior tab taken out): that is the landing
            }
        }

        private static void Staff(FullMenu menu, AppName app, NavStep target)
        {
            MyEmployees staff = menu.myEmployees;
            if (staff == null)
            {
                Show(menu, app);
                return;
            }
            if (!Active(menu, NavKeys.MyEmployees))
            {
                string before = staff.initialTab;
                if (target.StaffTab == NavKeys.Candidates)
                {
                    staff.initialTab = NavKeys.Candidates;   // read and cleared by its OnEnable
                }
                Show(menu, app);
                if (!Active(menu, NavKeys.MyEmployees))
                {
                    staff.initialTab = before;   // the switch was refused (the game's question or notice): not left for the player's next opening
                }
            }
            else if (!string.IsNullOrEmpty(target.StaffTab) && staff.CurrentTab != target.StaffTab)
            {
                staff.ChangeTab(target.StaffTab);
            }
            _stage = Stage.Staff;
            _since = 0;
            if (Active(menu, NavKeys.MyEmployees))
            {
                ShowPerson(staff);
            }
        }

        // The person of the step, only while still on the tab's list: hired, let go or turned down, the list stays without one.
        private static void ShowPerson(MyEmployees staff)
        {
            EmployeeInstance person = PersonOf(_target.Person, _target.StaffTab == NavKeys.Candidates);
            if (person != null)
            {
                staff.DelayShowEmployee(person);
            }
            _stage = Stage.Scroll;
            _since = 0;
        }

        private static EmployeeInstance PersonOf(string id, bool candidate)
        {
            GameInstance save = SaveGameManager.Current;
            List<EmployeeInstance> people = string.IsNullOrEmpty(id) || save == null ? null : candidate ? save.CandidateEmployeeInstances : save.EmployeeInstances;
            for (int i = 0; people != null && i < people.Count; i++)
            {
                EmployeeInstance p = people[i];
                if (p != null && p.id == id && p.IsCandidate == candidate)
                {
                    return p;
                }
            }
            return null;
        }

        // The list's scroll, once the game has loaded it; true when done or given up.
        private static bool ScrollDone(FullMenu menu)
        {
            MyEmployees staff = menu.myEmployees;
            if (staff == null || !Active(menu, NavKeys.MyEmployees))
            {
                return true;
            }
            if (_since < ListFrames)
            {
                return false;
            }
            int rows = staff.CurrentTab == NavKeys.Candidates
                ? (staff.candidateScrollerController != null && staff.candidateScrollerController.data != null ? staff.candidateScrollerController.data.Count : 0)
                : (staff.employeeScrollerController != null && staff.employeeScrollerController.data != null ? staff.employeeScrollerController.data.Count : 0);
            if (rows == 0)
            {
                return _since >= MostFrames;
            }
            EnhancedUI.EnhancedScroller.EnhancedScroller scroller = ScrollerOf(staff, staff.CurrentTab);
            if (scroller != null && _target.Scroll > 0f && staff.CurrentTab == _target.StaffTab)
            {
                scroller.SetScrollPositionImmediately(_target.Scroll);
            }
            return true;
        }

        private static void Chat(FullMenu menu, AppName app, NavStep target)
        {
            Show(menu, app);
            if (ContactOf(target.Contact) == null)
            {
                return;   // no chat, or one gone: Contacts as it opens itself
            }
            _stage = Stage.Chat;
            _since = 0;
            OpenChat(menu);
        }

        private static void OpenChat(FullMenu menu)
        {
            ContactsApp chats = menu.contactsApp;
            Contact contact = ContactOf(_target.Contact);
            if (contact == null || chats == null || !Active(menu, NavKeys.Contacts) || !chats.isActiveAndEnabled)
            {
                return;   // not yet on: the next frame
            }
            if (chats.selectedContact != contact)
            {
                chats.OpenAppWithContact(contact);
            }
            Abandon();
        }

        private static Contact ContactOf(string id)
        {
            List<Contact> contacts = string.IsNullOrEmpty(id) || SaveGameManager.Current == null ? null : SaveGameManager.Current.Contacts;
            for (int i = 0; contacts != null && i < contacts.Count; i++)
            {
                if (contacts[i] != null && contacts[i].id == id)
                {
                    return contacts[i];
                }
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Next()
        {
            FullMenu menu = Menu();
            if (menu == null || !FullMenu.IsOpen)
            {
                Abandon();
                return;
            }
            if (HudConfirm.isOpen)
            {
                return;   // a question up: wait for it, uncounted
            }
            _since++;
            switch (_stage)
            {
                case Stage.BizOpen:
                    if (Active(menu, NavKeys.BizMan) && menu.bizMan != null)
                    {
                        OpenBusiness(menu.bizMan, _target);
                        return;
                    }
                    break;
                case Stage.TabCheck:
                    Abandon();
                    CheckTab(menu);
                    return;
                case Stage.Staff:
                    if (Active(menu, NavKeys.MyEmployees) && menu.myEmployees != null)
                    {
                        ShowPerson(menu.myEmployees);
                        return;
                    }
                    break;
                case Stage.Scroll:
                    if (ScrollDone(menu))
                    {
                        Abandon();
                        return;
                    }
                    break;
                case Stage.Chat:
                    OpenChat(menu);
                    break;
            }
            if (_since >= MostFrames)
            {
                Abandon();
            }
        }
    }
}
