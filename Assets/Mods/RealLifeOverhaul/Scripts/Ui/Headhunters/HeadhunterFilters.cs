using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Buildings.Office.Headquarters;
using UI;
using UI.Load;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The game's headhunters keep the player's standard deal breakers (HeadhunterFilterRules): the game clears a plan's deal
    /// breakers on every change of job type (its check for other deal breakers compares two new arrays, so it always differs).
    /// The list learns only from the player's own clicks on the recruiting page (the page's own toggle event and Clear all), never
    /// from what the game clears; the plan shown is then held to the listed ones its job type has, as far as its points go. A plan
    /// recruiting, or with no headhunter, is only looked at. The first plan seen gives the list, so a save from before keeps its
    /// ticks. Works with the RLO interface too: it presses the game's own boxes and buttons.
    /// COST: no Update; a real-time timer, a tenth of a second while BizMan shows a business (a few reference reads and a compare
    /// of two short lists), else a second; the page found once; the game's deal breakers of a job type read when it changes.
    /// </summary>
    public sealed class HeadhunterFilters : MonoBehaviour
    {
        internal static readonly FeatureGuard Kept = Guard.For(null, "HeadhunterFilters", typeof(HeadhunterFilters));

        private static readonly Func<string, int> Cost = CostOf;

        private readonly List<string> _pick = new List<string>(8);
        private HeadhunterPlanUI _ui;
        private HeadhuntersRecruitingTab _tab;
        private HeadhuntersDealBreakers _breakers, _heard;
        private Button _clear, _clearHeard;
        private Action<string, bool> _onClick;
        private UnityAction _onClear;
        private HeadhunterPlan _plan;     // what the pick was made for: the plan, its job type, its points, the list's change count
        private string _skill;
        private string[][] _groups;
        private int _points = -1, _made = -1, _changes;
        private bool _open;

        private void Awake()
        {
            _onClick = Guard.Wrap<string, bool>(Kept, Clicked);
            _onClear = Guard.Listener(Cleared);
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            Unhook();
        }

        private IEnumerator Tick()
        {
            var soon = new WaitForSecondsRealtime(0.1f);
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return _open ? soon : wait;
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    _plan = null;
                    Guard.Fail(Kept, e, this);
                }
            }
        }

        private void Step()
        {
            _open = false;
            if (Kept.Off || GameContract.HeadhunterFiltersPart.Off)
            {
                Unhook();
                return;
            }
            if (SaveGameManager.Current == null || LoadScene.isLoading || !Find())
            {
                return;
            }
            _open = true;   // BizMan shows a business: quick, so a click on the page is heard and a cleared list put back at once
            Hook();
            HeadhunterPlan plan = Editable();
            if (plan == null || !_tab.isActiveAndEnabled)
            {
                return;
            }
            if (!HeadhunterFilterRules.Known)
            {
                Seed(plan);
                return;
            }
            if (string.IsNullOrEmpty(plan.skillRecruiting))
            {
                return;
            }
            int points = plan.AvailableDealBreakersPoints;
            if (!ReferenceEquals(plan, _plan) || plan.skillRecruiting != _skill || points != _points || _changes != _made)
            {
                if (plan.skillRecruiting != _skill)
                {
                    _groups = HeadhunterHelper.GetDealBreakersForSkill(plan.skillRecruiting);
                }
                _plan = plan;
                _skill = plan.skillRecruiting;
                _points = points;
                _made = _changes;
                HeadhunterFilterRules.Pick(HeadhunterFilterRules.Wanted, _groups, Cost, points, plan.dealBreakerTypes, _pick);
            }
            if (!HeadhunterFilterRules.Same(_pick, plan.dealBreakerTypes))
            {
                Apply(plan);   // the game cleared them (another job type), or the points changed
            }
        }

        // The plan shown, if the player can change its deal breakers: not recruiting, with a headhunter.
        private HeadhunterPlan Editable()
        {
            HeadhunterPlan plan = _ui != null ? _ui.currentPlan : null;
            return plan == null || plan.isRecruiting || string.IsNullOrEmpty(plan.assignedEmployeeId) || plan.dealBreakerTypes == null ? null : plan;
        }

        private static void Seed(HeadhunterPlan plan)
        {
            for (int i = 0; i < plan.dealBreakerTypes.Count; i++)
            {
                HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, plan.dealBreakerTypes[i]);
            }
            HeadhunterFilterRules.Known = true;
        }

        // The player's click on a box, beside the game's own handler (a tick the points cannot pay is refused before either).
        private void Clicked(string type, bool on)
        {
            HeadhunterPlan plan = Editable();
            if (!HeadhunterFilterRules.Known && plan != null)
            {
                Seed(plan);   // the plan's list already holds this click
            }
            HeadhunterFilterRules.Known = true;
            if (on)
            {
                HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, type);
            }
            else
            {
                HeadhunterFilterRules.Wanted.Remove(type);
            }
            _changes++;
        }

        // Clear all: none of this job type's deal breakers is wanted any more.
        private void Cleared()
        {
            HeadhunterPlan plan = Editable();
            HeadhunterFilterRules.Known = true;
            if (plan != null && !string.IsNullOrEmpty(plan.skillRecruiting))
            {
                HeadhunterFilterRules.Drop(HeadhunterFilterRules.Wanted, HeadhunterHelper.GetDealBreakersForSkill(plan.skillRecruiting));
            }
            _changes++;
        }

        // The plan page and its recruiting tab, found once in BizMan's business page while it is open.
        private bool Find()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            if (business == null || !business.isActiveAndEnabled)
            {
                return false;
            }
            if (_ui != null && _tab != null && _breakers != null && _clear != null)
            {
                return true;
            }
            _ui = business.GetComponentInChildren<HeadhunterPlanUI>(true);
            _tab = _ui != null ? _ui.GetComponentInChildren<HeadhuntersRecruitingTab>(true) : null;
            _breakers = _tab != null ? _tab.GetComponentInChildren<HeadhuntersDealBreakers>(true) : null;
            var button = _tab != null ? GameContract.HuntClearAll.Field?.GetValue(_tab) as GameObject : null;
            _clear = button != null ? button.GetComponentInChildren<Button>(true) : null;
            return _breakers != null && _clear != null;
        }

        // The player's clicks heard on the page found (the game's own event and button, beside the game's own handlers).
        private void Hook()
        {
            if (!ReferenceEquals(_breakers, _heard))
            {
                Unhook();
                _breakers.onDealBreakerToggled += _onClick;
                _heard = _breakers;
                _clear.onClick.AddListener(_onClear);
                _clearHeard = _clear;
            }
        }

        private void Unhook()
        {
            if (_heard != null)
            {
                _heard.onDealBreakerToggled -= _onClick;
            }
            if (_clearHeard != null)
            {
                _clearHeard.onClick.RemoveListener(_onClear);
            }
            _heard = null;
            _clearHeard = null;
            _plan = null;
        }

        // The picked deal breakers to the plan and the page, as the game's own page sets them up, and its points bubble.
        private void Apply(HeadhunterPlan plan)
        {
            plan.dealBreakerTypes.Clear();
            plan.dealBreakerTypes.AddRange(_pick);
            _breakers.toggledDealBreakersTypes = new List<string>(_pick);
            _breakers.availableDealBreakersPoints = plan.AvailableDealBreakersPoints;
            _breakers.SetDealBreakersForSkill(plan.skillRecruiting, true);
            MethodInfo points = GameContract.HuntPointsUsed.Method;
            if (points != null)
            {
                points.Invoke(_tab, new object[] { _breakers.usedDealBreakersPoints });
            }
        }

        private static int CostOf(string type)
        {
            var data = HeadhunterHelper.GetData(type);
            return data != null ? data.recruitmentPointCost : -1;
        }
    }
}
