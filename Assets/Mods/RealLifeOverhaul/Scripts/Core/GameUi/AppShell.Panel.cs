using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The frame's part of the filter panel (TableFilterPanel): taken from MyEmployees before the copy loses the game's scripts.</summary>
    public sealed partial class AppShell
    {
        /// <summary>MyEmployees' filter panel on the copy; null if the game's is built otherwise (the tables keep their drop-downs).</summary>
        public TableFilterPanel FilterPanel { get; private set; }

        private void TakePanel(GameObject source, GameObject root)
        {
            FilterPanel = TableFilterPanel.Take(source, root);
        }
    }
}
