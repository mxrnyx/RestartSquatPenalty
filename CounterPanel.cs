using System;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.MenuButtons;
using BeatSaberMarkupLanguage.ViewControllers;
using HMUI;
using UnityEngine;
using Zenject;

namespace RestartSquatPenalty
{
    [ViewDefinition("RestartSquatPenalty.CounterPanel.bsml")]
    internal sealed class RestartCounterViewController : BSMLAutomaticViewController
    {
        [UIValue("enabled")]
        public bool Enabled
        {
            get { return Plugin.Config == null || Plugin.Config.Enabled; }
            set
            {
                Plugin.SetEnabled(value);
                NotifyPropertyChanged(nameof(Enabled));
                NotifyPropertyChanged(nameof(StatusText));
            }
        }

        [UIValue("status-text")]
        public string StatusText
        {
            get
            {
                if (Plugin.Config == null || !Plugin.Config.Enabled)
                {
                    return "Penalty is disabled";
                }

                if (RunState.HasActiveChart)
                {
                    return "Counter is active for the current song";
                }

                return RunState.RestartCount > 0
                    ? "Last song ended; counting resets on the next song"
                    : "Start a song to begin counting";
            }
        }

        [UIValue("restart-count-text")]
        public string RestartCountText => "Penalized restarts: " + RunState.RestartCount;

        [UIValue("squats-owed-text")]
        public string SquatsOwedText => "Squats needed to continue: " + RunState.SquatsOwed;

        [UIValue("total-squats-text")]
        public string TotalSquatsText => "Total squats completed: " + RunState.TotalSquatsCompleted;

        [UIValue("remaining-notes-text")]
        public string RemainingNotesText => "Notes remaining: " + RunState.RemainingNotes;

        [UIValue("next-penalty-text")]
        public string NextPenaltyText => !RunState.HasActiveChart
            ? "Counting resets on the next song"
            : RunState.RemainingNotes > 0
            ? "Next restart: " + RunState.NextRestartPenalty + " "
                + (RunState.NextRestartPenalty == 1 ? "squat" : "squats")
            : "No penalty on the next restart";

        private float _nextRefreshTime;

        private void Update()
        {
            if (Time.realtimeSinceStartup < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.realtimeSinceStartup + 0.5f;
            NotifyPropertyChanged(nameof(StatusText));
            NotifyPropertyChanged(nameof(RestartCountText));
            NotifyPropertyChanged(nameof(SquatsOwedText));
            NotifyPropertyChanged(nameof(TotalSquatsText));
            NotifyPropertyChanged(nameof(RemainingNotesText));
            NotifyPropertyChanged(nameof(NextPenaltyText));
        }
    }

    internal sealed class RestartCounterMenuButton : IInitializable, IDisposable
    {
        private readonly MenuButtons _menuButtons;
        private readonly MainFlowCoordinator _mainFlowCoordinator;
        private readonly RestartCounterFlowCoordinator _flowCoordinator;
        private readonly MenuButton _button;

        public RestartCounterMenuButton(MenuButtons menuButtons, MainFlowCoordinator mainFlowCoordinator,
            RestartCounterFlowCoordinator flowCoordinator)
        {
            _menuButtons = menuButtons;
            _mainFlowCoordinator = mainFlowCoordinator;
            _flowCoordinator = flowCoordinator;
            _button = new MenuButton("Squats", "Open the lifetime squat counter", OnClick, true);
        }

        public void Initialize() => _menuButtons.RegisterButton(_button);

        public void Dispose() => _menuButtons.UnregisterButton(_button);

        private void OnClick() => _mainFlowCoordinator.PresentFlowCoordinator(_flowCoordinator);
    }

    internal sealed class RestartCounterFlowCoordinator : FlowCoordinator
    {
        private MainFlowCoordinator _mainFlowCoordinator;
        private RestartCounterViewController _counterViewController;

        [Inject]
        public void Construct(MainFlowCoordinator mainFlowCoordinator, RestartCounterViewController counterViewController)
        {
            _mainFlowCoordinator = mainFlowCoordinator;
            _counterViewController = counterViewController;
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                SetTitle("Squat Counter");
                showBackButton = true;
            }

            if (addedToHierarchy)
            {
                ProvideInitialViewControllers(_counterViewController);
            }
        }

        protected override void BackButtonWasPressed(ViewController topViewController)
        {
            _mainFlowCoordinator.DismissFlowCoordinator(this);
        }
    }
}
