using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>On the full menu's top bar: a change of its width has the row's tiles worked out again once it holds still. Costs nothing a frame.</summary>
    public sealed class RowBarWatch : MonoBehaviour
    {
        internal PhoneGridPager Pager;

        private void OnRectTransformDimensionsChange()
        {
            if (Pager != null)
            {
                Pager.BarChanged();
            }
        }
    }

    /// <summary>
    /// On each button of a paged grid: Off while a pager has it hidden for being on another page, so any pager counts it
    /// as an app; tells the pager when any hand shows or hides it. Costs nothing a frame.
    /// </summary>
    public sealed class PageMark : MonoBehaviour
    {
        public bool Off;
        internal PhoneGridPager Pager;   // not saved with the button: a copy of it waits for its own pager

        private void OnEnable()
        {
            if (Pager != null)
            {
                Pager.Changed();
            }
        }

        private void OnDisable()
        {
            if (Pager != null)
            {
                Pager.Changed();
            }
        }
    }

    /// <summary>The grid's alignment and left padding as the game built them, kept from the first paging. Costs nothing a frame.</summary>
    public sealed class RowAsBuilt : MonoBehaviour
    {
        public TextAnchor Alignment;
        public int Left;
    }
}
