using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    // A compact window for an owner that lists many short lines (BizMan's pricing strategy): an entry's smaller line beside its name,
    // the room under the headline cut to the lines it holds, and the window as tall as its entries, within its canvas.
    public sealed partial class TravelList
    {
        private const float InfoGap = 8f;   // between the lines under the headline and the first entry

        /// <summary>Entries written from now on put their smaller line beside the name instead of under it.</summary>
        public bool OneLine { get; set; }

        /// <summary>
        /// The lines under the headline get <paramref name="height"/> (0 for none) and the entries start right under them, where
        /// the game's search field left more room. Measured against the window's own parts, so it may be called again.
        /// </summary>
        public void InfoRoom(float height)
        {
            if (_root == null || _info == null || _top == null || _scroll == null)
            {
                return;
            }
            height = Mathf.Max(0f, height);
            var info = (RectTransform)_info.transform;
            info.sizeDelta = new Vector2(info.sizeDelta.x, height);
            if (info.gameObject.activeSelf != height > 0f)
            {
                info.gameObject.SetActive(height > 0f);
            }
            var top = (RectTransform)_top;
            var view = (RectTransform)_scroll.transform;
            var corners = new Vector3[4];
            top.GetWorldCorners(corners);
            float topEdge = corners[1].y;
            view.GetWorldCorners(corners);
            float viewTop = corners[1].y;
            var layout = top.GetComponent<VerticalLayoutGroup>();
            float pad = layout != null ? layout.padding.top : 0f;
            float want = topEdge - (pad + height + (height > 0f ? InfoGap : 0f)) * top.lossyScale.y;
            float scale = view.parent != null ? Mathf.Max(0.0001f, view.parent.lossyScale.y) : 1f;
            view.offsetMax += new Vector2(0f, (want - viewTop) / scale);
        }

        /// <summary>
        /// The window as tall as its entries need, at least <paramref name="least"/> and at most its canvas less
        /// <paramref name="margin"/> at top and bottom; after the filling and after <see cref="MoveTo"/>.
        /// </summary>
        public void FitHeight(float least, float margin)
        {
            RectTransform root = Window;
            RectTransform content = _scroll != null ? _scroll.content : null;
            if (root == null || content == null)
            {
                return;
            }
            float need = 0f;
            for (int i = 0; i < _used; i++)
            {
                need += ((RectTransform)_rows[i].Object.transform).sizeDelta.y;
            }
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
            {
                need += layout.spacing * Mathf.Max(0, _used - 1) + layout.padding.top + layout.padding.bottom;
            }
            RectTransform view = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
            float most = root.parent is RectTransform canvas && canvas.rect.height > 0f ? canvas.rect.height - 2f * margin : float.MaxValue;
            float height = Mathf.Clamp(root.sizeDelta.y + need + 2f - view.rect.height, least, Mathf.Max(least, most));
            if (!Mathf.Approximately(root.sizeDelta.y, height))
            {
                root.sizeDelta = new Vector2(root.sizeDelta.x, height);
                Version++;
            }
        }
    }
}
