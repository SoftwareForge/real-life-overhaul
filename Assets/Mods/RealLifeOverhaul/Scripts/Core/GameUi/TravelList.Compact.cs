using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    // A compact window for an owner that lists many short lines (BizMan's pricing strategy): an entry's smaller line beside its name,
    // the room under the headline cut to the lines it holds, the window as tall as its entries, within its canvas, a note as wide as
    // its row and a button's word made smaller where it would be cut.
    public sealed partial class TravelList
    {
        private const float InfoGap = 8f;   // between the lines under the headline and the first entry

        /// <summary>Entries written from now on put their smaller line beside the name instead of under it.</summary>
        public bool OneLine { get; set; }

        // An entry just written, in a one-line list: a note (no button) takes the row's width up to the left margin's mirror, an entry
        // with a button gets its label's own width back; the button's word may shrink to 70% rather than be cut.
        private void Compact(Row row)
        {
            if (!OneLine)
            {
                return;
            }
            var label = row.Label != null ? row.Label.transform as RectTransform : null;
            if (label != null && label.parent == row.Object.transform && Mathf.Approximately(label.anchorMin.x, 0f) && Mathf.Approximately(label.anchorMax.x, 1f))
            {
                if (float.IsNaN(row.LabelRight))
                {
                    row.LabelRight = label.offsetMax.x;
                }
                float right = row.Note ? -Mathf.Abs(label.offsetMin.x) : row.LabelRight;
                if (!Mathf.Approximately(label.offsetMax.x, right))
                {
                    label.offsetMax = new Vector2(right, label.offsetMax.y);
                }
            }
            if (row.ButtonLabel is TMP_Text words && !words.enableAutoSizing)
            {
                words.fontSizeMax = words.fontSize;
                words.fontSizeMin = words.fontSize * 0.7f;
                words.enableAutoSizing = true;
            }
        }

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

        // An entry's height as Dress gives it; a long list makes its objects only over the frames after Open.
        private float Tall(Row row) => row.Height > 0f ? row.Height : _template != null ? ((RectTransform)_template.transform).sizeDelta.y : 0f;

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
                need += Tall(_rows[i]);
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
