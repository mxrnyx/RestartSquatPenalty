using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using UnityEngine;

namespace RestartSquatPenalty
{
    [ViewDefinition("RestartSquatPenalty.FloatingCounter.bsml")]
    internal sealed class SquatCounterFloatingViewController : BSMLAutomaticViewController
    {
        [UIValue("total-count")]
        public string TotalCount => RunState.TotalSquatsCompleted.ToString("N0");

        [UIValue("detail-text")]
        public string DetailText => RunState.SquatsOwed > 0
            ? "Do " + RunState.SquatsOwed + " squats to continue"
            : "Total completed";

        private float _nextRefreshTime;

        private void Update()
        {
            if (Time.realtimeSinceStartup < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.realtimeSinceStartup + 0.5f;
            NotifyPropertyChanged(nameof(TotalCount));
            NotifyPropertyChanged(nameof(DetailText));
        }
    }
}
