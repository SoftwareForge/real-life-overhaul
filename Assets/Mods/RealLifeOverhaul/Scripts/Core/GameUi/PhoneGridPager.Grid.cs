using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The HUD phone's grid in five rows of three (PhoneGridRules): the game's cells kept, the grid scaled so they fit the box
    /// the game built, on the same place of the screen. Read as built once; put back when the pager stands aside or goes, and
    /// for the session once another mod grows the phone by its buttons (Hotelier and Restaurateur), which would otherwise
    /// grow it for every row of three. Costs nothing a frame: a few assignments a pass, the same values left alone.
    /// </summary>
    public sealed partial class PhoneGridPager
    {
        private bool _gridRead, _gridFitted, _classic;
        private Vector2 _builtSize;
        private Vector3 _builtScale;
        private GridLayoutGroup.Constraint _builtConstraint;
        private int _builtCount;
        private float _toldScale = -1f;

        // Each pass the HUD phone is paged, before the pages are counted: three columns scaled into the box, or the game's two by four.
        private void FitGrid()
        {
            var grid = GetComponent<GridLayoutGroup>();
            var rect = transform as RectTransform;
            if (_strip || grid == null || rect == null)
            {
                return;
            }
            if (!_gridRead)
            {
                _gridRead = true;
                _builtSize = rect.rect.size;
                _builtScale = rect.localScale;
                _builtConstraint = grid.constraint;
                _builtCount = grid.constraintCount;
            }
            if (!_classic && Grew())
            {
                _classic = true;   // for the session: back and forth would have the other mod grow and shrink the phone at every page
                RestoreGrid();
                Logger?.Info("Game UI: another mod made the HUD phone taller for the buttons showing, so its apps stay in the game's two columns and four rows for the session.");
            }
            if (_classic)
            {
                return;
            }
            float scale = PhoneGridRules.Scale(_builtSize.x, _builtSize.y, grid.cellSize.x, grid.cellSize.y, grid.spacing.x, grid.spacing.y, grid.padding.horizontal, grid.padding.vertical);
            if (grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount || grid.constraintCount != PhoneGridRules.Columns)
            {
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;   // never two by a rounding of the box's width
                grid.constraintCount = PhoneGridRules.Columns;
            }
            var scaled = new Vector3(_builtScale.x * scale, _builtScale.y * scale, _builtScale.z);
            if (rect.localScale != scaled)
            {
                rect.localScale = scaled;
            }
            Size(rect, _builtSize / scale);   // times the scale: the box as built, around the same pivot
            _gridFitted = true;
            if (scale != _toldScale)
            {
                _toldScale = scale;
                Logger?.Info("Game UI: the HUD phone's apps in " + PhoneGridRules.Columns + " columns and " + PhoneGridRules.Rows + " rows at " + Mathf.RoundToInt(scale * 100f)
                             + "% (cells " + grid.cellSize.x.ToString("0") + " by " + grid.cellSize.y.ToString("0") + ", box " + _builtSize.x.ToString("0") + " by "
                             + _builtSize.y.ToString("0") + ").");
            }
        }

        // The grid as the game built it: its scale, size and column rule.
        private void RestoreGrid()
        {
            var grid = GetComponent<GridLayoutGroup>();
            var rect = transform as RectTransform;
            if (!_gridFitted || grid == null || rect == null)
            {
                return;
            }
            _gridFitted = false;
            _toldScale = -1f;
            grid.constraint = _builtConstraint;
            grid.constraintCount = _builtCount;
            rect.localScale = _builtScale;
            Size(rect, _builtSize);
        }

        // A part of the phone above the grid taller than built by half a row or more (the grid itself is sized here).
        private bool Grew()
        {
            for (int i = 1; _frame != null && i < _frame.Length; i++)
            {
                if (_frame[i] != null && PhoneGridRules.OtherGrew(_frameHeight[i], _frame[i].rect.height))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Size(RectTransform rect, Vector2 size)
        {
            Vector2 now = rect.rect.size;
            if (Mathf.Abs(now.x - size.x) > 0.01f)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            }
            if (Mathf.Abs(now.y - size.y) > 0.01f)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            }
        }
    }
}
