using System;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The staff overview's key (F9 by default): opens Company, Rota. The director has no Update, so this small watch
    /// sits on its object. Cost: one key read a frame; <see cref="Keys.Down"/> is quiet while typing or while a panel holds the keys.
    /// Not a diagnostic key: it works without Developer diagnostics. A fault switches it off for the session.
    /// </summary>
    public sealed class StaffOverviewKey : MonoBehaviour
    {
        // The rota's guard, not Company's: a fault here never stops the Company app. The press is caught below anyway.
        private static readonly FeatureGuard FrameGuard = Guard.For("economy_rota", "StaffOverviewKey", typeof(StaffOverviewKey));

        private bool _failed;   // the key did something that threw: it does nothing from now on

        private static readonly int HotUpdate = HotSpots.Slot("Economy: StaffOverviewKey.Update");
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
                if (Keys.Down(KeyAction.StaffOverview))
                {
                    CompanyDirector.Instance?.Open(CompanyDirector.TabRota, null);
                }
            }
            catch (Exception e)
            {
                SwitchOff(e);
            }
        }

        // Once: the key does nothing from now on.
        private void SwitchOff(Exception e)
        {
            _failed = true;
            enabled = false;
            CompanyDirector.Logger?.Warn("Company: the staff overview key switched off for this session after an error: " + e.GetType().Name + ": " + e.Message);
        }
    }
}
