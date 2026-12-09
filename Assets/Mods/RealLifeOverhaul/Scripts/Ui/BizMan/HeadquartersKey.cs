using System;
using System.Collections.Generic;
using System.Reflection;
using BAModAPI;
using Helpers;
using UI;
using UI.Smartphone;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The headquarters key (Delete by default): opens BizMan at the player's headquarters in this city, on the tab last open
    /// there (the game's first tab until one was), as the game's own BizMan key opens its list (GameManager: not while the
    /// game blocks its shortcuts, only where BizMan.CanOpenFromShortcut). Pressed while BizMan shows the headquarters, it
    /// closes the menu as the game's BizMan key does. The game's BizMan key is untouched.
    /// COST: one key read a frame, and while BizMan shows a business one look at its tab.
    /// </summary>
    public sealed class HeadquartersKey : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "HeadquartersKey", typeof(HeadquartersKey));

        public static IModLogger Logger;

        internal const string HeadquartersType = "ba:businesstype_headquarters";

        private static readonly int HotUpdate = HotSpots.Slot("Ui: HeadquartersKey.Update");
        private static readonly FieldInfo TabField = GameContract.BizTab.Field;   // BizManBusiness._selectedTab

        private bool _failed;    // the key did something that threw: it does nothing from now on
        private string _lastTab; // the headquarters' tab last seen open, this session

        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off || _failed)
            {
                enabled = false;
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            try
            {
                BizManBusiness shown = Shown();
                if (shown != null && IsHeadquarters(shown.buildingRegistration) && TabField != null)
                {
                    _lastTab = TabField.GetValue(shown) as string ?? _lastTab;
                }
                if (Keys.Down(KeyAction.Headquarters) && !GameManager.ShouldBlockKeyboardShortcuts())
                {
                    Press(shown);
                }
            }
            catch (Exception e)
            {
                SwitchOff(e);
            }
        }

        // BizMan's business page while it is on screen, else null.
        private static BizManBusiness Shown()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            FullMenu menu = uis != null ? uis.fullMenu : null;
            BizMan bizMan = menu != null ? menu.bizMan : null;
            BizManBusiness business = bizMan != null ? bizMan.business : null;
            return business != null && business.gameObject.activeInHierarchy ? business : null;
        }

        private void Press(BizManBusiness shown)
        {
            FullMenu menu = InstanceBehavior<UIs>.Instance.fullMenu;
            if (shown != null && IsHeadquarters(shown.buildingRegistration))
            {
                menu.CloseFullMenu();   // as the game's BizMan key closes BizMan
                return;
            }
            BuildingRegistration headquarters = First(BuildingHelper.GetPlayerBuildingRegistrations(IsHeadquarters));
            if (headquarters == null)
            {
                Logger?.Info("Headquarters key: no headquarters of the player's in this city; nothing opened.");
                return;
            }
            if (menu.bizMan.gameObject.activeInHierarchy || BizMan.CanOpenFromShortcut())
            {
                menu.bizMan.Open(headquarters.Address, _lastTab);
            }
        }

        internal static bool IsHeadquarters(BuildingRegistration reg)
        {
            return reg != null && reg.businessTypeName == HeadquartersType;
        }

        private static BuildingRegistration First(List<BuildingRegistration> list)
        {
            return list != null && list.Count > 0 ? list[0] : null;
        }

        // Once: the key does nothing from now on.
        private void SwitchOff(Exception e)
        {
            _failed = true;
            enabled = false;
            Logger?.Warn("Headquarters key: switched off for this session after an error: " + e.GetType().Name + ": " + e.Message);
        }
    }
}
