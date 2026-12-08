using System;
using System.Runtime.CompilerServices;
using UI.Smartphone;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Leaving BizMan's settings with changes not saved, asked as FullMenu.ShowApp asks it: refused while the business has
    /// no name (the game's notice), else the game's question, the leaving done only on yes. Shared by the mod's apps
    /// (PhoneApp.Open) and the full menu's Back and Forward (History/NavGame).
    /// </summary>
    internal static class BizManUnsaved
    {
        /// <summary>
        /// True when that took the leaving: the game's word on the name, or its question up (<paramref name="onYes"/> runs on
        /// yes). <paramref name="noQuestion"/> runs where the question could not be shown; the leaving is taken then too.
        /// <paramref name="leaving"/> ends the log line of a game without these members ("when ... is opened").
        /// </summary>
        internal static bool Held(FullMenu menu, string leaving, Action onYes, Action noQuestion)
        {
            bool unsaved, nameless;
            try
            {
                Changes(menu, out unsaved, out nameless);
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                Guard.DoesWithout(e, "BizMan's settings not saved " + leaving);
                return false;   // a game without them has none to keep
            }
            if (!unsaved)
            {
                return false;
            }
            if (nameless)
            {
                try
                {
                    NameFirst();
                }
                catch (Exception e) when (Guard.Missing(e))
                {
                    Guard.DoesWithout(e, "the game's word that a business needs a name before BizMan's settings are left");
                }
                return true;
            }
            if (!GameConfirm.TryShow(null, "change_character_clothes_unsaved_changes_warning", onYes, null, null, null, true, true))
            {
                noQuestion?.Invoke();
            }
            return true;
        }

        /// <summary>True when FullMenu.ShowApp would refuse outright: unsaved settings of a business with no name (it only shows its notice).</summary>
        internal static bool Nameless(FullMenu menu)
        {
            try
            {
                Changes(menu, out _, out bool nameless);
                return nameless;
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                return false;   // a game without them has none to keep
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Changes(FullMenu menu, out bool unsaved, out bool nameless)
        {
            BizManBusiness business = menu != null && menu.bizMan != null ? menu.bizMan.business : null;
            unsaved = business != null && business.bizManSettings != null && business.bizManSettings.HasUnsavedChanges;
            nameless = unsaved && business.buildingRegistration != null && string.IsNullOrEmpty(business.buildingRegistration.BusinessName);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void NameFirst()
        {
            global::UI.Notification.Notifications.ShowError("bizman_settings_notification_name_empty");
        }
    }
}
