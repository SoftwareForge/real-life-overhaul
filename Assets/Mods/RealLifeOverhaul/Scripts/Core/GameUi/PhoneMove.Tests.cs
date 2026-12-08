using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The options page's reset and the phone's two tests.</summary>
    public static partial class PhoneMove
    {
        /// <summary>The options page's button: every app back in its usual place, the game's too, and the default pins (the Planner and Flare) again.</summary>
        public static void ResetAll()
        {
            try
            {
                List.Close();
                PhoneLayoutPrefs.Reset();
                Notifications.Show(NotificationType.Success, "reallife_phone_layout_reset_done", null, NoticeSeconds, null, null, true, false);
                Logger?.Info("Game UI: every app is back in its usual place on the phone, the game's too, and the pins are the defaults again.");
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>Test: every button of both phones in exactly one place (PhoneGridPager.Check).</summary>
        public static void TestCheck()
        {
            try
            {
                PhoneGridPager hud = PhoneGridPager.Hud, strip = PhoneGridPager.Strip;
                if (hud == null && strip == null)
                {
                    Notifications.Show(NotificationType.Error, "reallife_phone_test_none", null, 8f, null, null, true, false);
                    return;
                }
                string hudSays = hud != null ? hud.Check() : "not there: PASS";
                string stripSays = strip != null ? strip.Check() : "not there: PASS";
                bool ok = !hudSays.Contains("FAIL") && !stripSays.Contains("FAIL");
                Logger?.Info("Phone check (folders): the HUD phone " + hudSays + "; the full menu's row " + stripSays + "; the layout moves " + PhoneLayoutPrefs.Layout.Moves
                             + " app(s) and keeps " + PhoneLayoutPrefs.Layout.Kept + " part(s) of another version: " + (ok ? "PASS" : "FAIL") + ".");
                Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_phone_test_pass" : "reallife_phone_test_fail", null, 8f, null, null, true, false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>Test: the HUD phone opens its first folder with an app; the Back tile or the cancel key closes it.</summary>
        public static void TestFolder()
        {
            try
            {
                PhoneGridPager hud = PhoneGridPager.Hud;
                if (hud == null || !hud.Foldered)
                {
                    Notifications.Show(NotificationType.Error, hud == null ? "reallife_phone_test_none" : "reallife_phone_test_off", null, 8f, null, null, true, false);
                    return;
                }
                for (int f = 0; f < PhoneLayoutRules.FolderCount; f++)
                {
                    if (hud.Members(f) > 0)
                    {
                        hud.OpenFolder(f);
                        Notifications.Show(NotificationType.Info, "reallife_phone_test_opened", new Dictionary<string, string> { { "folder", PlaceName(f) } }, 8f, null, null, true, false);
                        Logger?.Info("Phone check (folder): " + hud.Check() + ".");
                        return;
                    }
                }
                Notifications.Show(NotificationType.Error, "reallife_phone_test_empty", null, 8f, null, null, true, false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}
