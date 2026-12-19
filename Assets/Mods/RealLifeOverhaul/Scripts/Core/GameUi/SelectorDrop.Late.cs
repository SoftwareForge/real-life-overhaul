using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    // A pick told to the page a frame later, once the game's SelectOption has returned: a page rebuilt inside the game's own
    // pick (SetOptions again, then HideOptions after it) grew slower with every pick. The latest pick of a frame wins.
    public sealed partial class SelectorDrop
    {
        private int _pending = -1;
        private Action<int> _pendingCall;   // the page the pick was made on, not one written after it
        private int _waitAt = -1;

        private void Later(int i)
        {
            _pending = i;
            _pendingCall = _changed;
            if (_waitAt != Time.frameCount)   // a wait cut short with its app starts again on the next pick
            {
                _waitAt = Time.frameCount;
                StartCoroutine(Guard.Routine(Tell()));
            }
        }

        private IEnumerator Tell()
        {
            yield return null;
            int i = _pending;
            Action<int> call = _pendingCall;
            _pending = -1;
            _pendingCall = null;
            if (i >= 0 && call != null)
            {
                UiClone.Safe(() => call(i));
            }
        }

        // Verbose: how long the game's drop-down took to take a page's options, and how many parts its list holds by then.
        private void Told(long started)
        {
            if (!Meta.Dev.Verbose || AppShell.Logger == null || _dropdown == null)
            {
                return;
            }
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            int parts = _dropdown.optionsPanelRect != null ? _dropdown.optionsPanelRect.GetComponentsInChildren<Transform>(true).Length : 0;
            AppShell.Logger.Info("Game UI: a selector took " + ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms for " + _count.ToString(CultureInfo.InvariantCulture)
                                 + " options, its list holds " + parts.ToString(CultureInfo.InvariantCulture) + " parts");
        }
    }
}
