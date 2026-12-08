using System;
using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.GameUi;
using UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota box's link to a person: the game's My Employees app on them, as the game's own notification click opens it
    /// (EmployeeHelper.OnClickShowEmployee: ShowApp, then DelayShowEmployee). Where that cannot be (fired since, a time
    /// skip, BizMan's unsaved settings of a business with no name, a fault) the mod's Staff page instead. Research: .superpowers/research/2026-12-08-myemployees-link.md.
    /// </summary>
    public sealed partial class CompanyApp
    {
        private void RotaOpenPerson(string id)
        {
            if (!RotaShowEmployee(id))
            {
                OpenStaff("emp:" + id);   // lists nobody by that id when they are gone: the Staff page's overview, never a fault
            }
        }

        /// <summary>Opens My Employees on one of the player's employees; false, with nothing opened, where it cannot. On a click only.</summary>
        internal static bool RotaShowEmployee(string id)
        {
            try
            {
                EmployeeInstance person = RotaEmployed(id);
                UIs uis = InstanceBehavior<UIs>.Instance;
                var menu = uis != null ? uis.fullMenu : null;
                if (person == null || menu == null || menu.myEmployees == null || RotaTimeSkip(uis) || BizManUnsaved.Nameless(menu))
                {
                    return false;   // the last: ShowApp would refuse with the game's notice and open nothing
                }
                menu.ShowApp(AppName.MyEmployees);
                if (menu.myEmployees.isActiveAndEnabled)
                {
                    menu.myEmployees.DelayShowEmployee(person);   // a frame later, once its OnEnable has cleared the selection
                }
                return true;   // not active: the game asks first (unsaved BizMan settings) and opens it on its list once answered
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        // The game's own guard (EmployeeHelper.OnClickShowEmployee: the time machine's canvas up), and a skip running.
        private static bool RotaTimeSkip(UIs uis)
        {
            var machine = uis.timeMachine;
            return machine != null && ((machine.canvas != null && machine.canvas.isActiveAndEnabled) || machine.isRunning);
        }

        /// <summary>The player's employee by id, while still employed (not a candidate); null otherwise.</summary>
        internal static EmployeeInstance RotaEmployed(string id)
        {
            List<EmployeeInstance> people = !string.IsNullOrEmpty(id) && SaveGameManager.Current != null ? SaveGameManager.Current.EmployeeInstances : null;
            for (int i = 0; people != null && i < people.Count; i++)
            {
                EmployeeInstance p = people[i];
                if (p != null && p.id == id && !p.IsCandidate)
                {
                    return p;
                }
            }
            return null;
        }
    }
}
