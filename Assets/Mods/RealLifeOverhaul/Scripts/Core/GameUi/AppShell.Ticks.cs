using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The frame's part of the tick boxes (TableTickBox): the header's "all" box and the header's left room.</summary>
    public sealed partial class AppShell
    {
        /// <summary>MyEmployees' "all" box in the header row, asleep; null if the game no longer has it.</summary>
        public Toggle TickAll { get; private set; }

        /// <summary>The header row's left padding, as the rows get it (TableTickRules.PadLeft).</summary>
        public void SetTickRoom(float padLeft)
        {
            var layout = Headers != null ? Headers.GetComponent<HorizontalLayoutGroup>() : null;
            if (layout == null || layout.padding.left == (int)padLeft)
            {
                return;
            }
            layout.padding.left = (int)padLeft;
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)Headers);
        }
    }
}
