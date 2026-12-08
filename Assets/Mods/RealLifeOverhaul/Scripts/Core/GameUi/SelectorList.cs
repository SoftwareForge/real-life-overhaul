using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// On a selector's list: a canvas of its own just over the one the box is drawn by, so that no mask of the box's scroll view
    /// cuts the open list, and a raycaster, so that it takes the pointer. Set as the list comes on, when its selector also starts
    /// watching the scroll it stands in. Costs nothing a frame.
    /// </summary>
    public sealed class SelectorList : MonoBehaviour
    {
        internal SelectorDrop Drop;   // set by the copy's SelectorDrop when it is first written

        private void OnEnable()
        {
            UiClone.Safe(() =>
            {
                Above(GetComponent<Canvas>());
                if (Drop != null)
                {
                    Drop.Watch();
                }
            });
        }

        private void OnDisable()
        {
            if (Drop != null)
            {
                Drop.Unwatch();
            }
        }

        /// <summary>The list's canvas sorted on its own, one over the nearest canvas above it that sorts (an engine canvas switched off does not keep it).</summary>
        internal static void Above(Canvas canvas)
        {
            if (canvas == null || !canvas.isActiveAndEnabled)
            {
                return;
            }
            Canvas over = null;
            for (Transform t = canvas.transform.parent; t != null && over == null; t = t.parent)
            {
                var c = t.GetComponent<Canvas>();
                over = c != null && c.isActiveAndEnabled && (c.overrideSorting || c.isRootCanvas) ? c : null;
            }
            canvas.overrideSorting = true;
            if (over != null)
            {
                canvas.sortingLayerID = over.sortingLayerID;
                canvas.sortingOrder = over.sortingOrder + 1;
                canvas.additionalShaderChannels |= over.additionalShaderChannels;
            }
        }
    }
}
