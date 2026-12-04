using System;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.Settings;
using Zenject;

namespace RestartSquatPenalty
{
    internal sealed class SettingsTab : IInitializable, IDisposable
    {
        private const string TabName = "Restart Penalty";

        [InjectOptional]
        private GameplaySetup _gameplaySetup = null;

        [UIValue("enabled")]
        public bool Enabled
        {
            get { return Plugin.Config.Enabled; }
            set
            {
                Plugin.SetEnabled(value);
            }
        }

        [UIValue("squats-per-restart")]
        public int SquatsPerRestart
        {
            get { return Plugin.Config == null ? 2 : Plugin.Config.SquatsPerRestart; }
            set
            {
                if (Plugin.Config != null)
                {
                    Plugin.Config.SquatsPerRestart = value;
                    Plugin.Log?.Info("Squats per restart set to " + Plugin.Config.SquatsPerRestart + ".");
                }
            }
        }

        private GameplaySetup Setup
        {
            get { return _gameplaySetup ?? GameplaySetup.Instance; }
        }

        public void Initialize()
        {
            try
            {
                BSMLSettings.Instance.AddSettingsMenu(TabName, "RestartSquatPenalty.Settings.bsml", this);
            }
            catch (Exception exception)
            {
                Plugin.Log.Error(exception);
            }

            try
            {
                Setup.AddTab(TabName, "RestartSquatPenalty.Settings.bsml", this, MenuType.All);
            }
            catch (Exception exception)
            {
                Plugin.Log.Error(exception);
            }
        }

        public void Dispose()
        {
            try
            {
                BSMLSettings.Instance.RemoveSettingsMenu(this);
            }
            catch (Exception exception)
            {
                Plugin.Log.Warn(exception);
            }

            try
            {
                if (Setup != null)
                {
                    Setup.RemoveTab(TabName);
                }
            }
            catch (Exception exception)
            {
                Plugin.Log.Warn(exception);
            }
        }
    }

    internal sealed class MenuInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.Bind<RestartCounterViewController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<RestartCounterFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
            Container.Bind<SquatCounterFloatingViewController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesTo<RestartCounterMenuButton>().AsSingle();
            Container.BindInterfacesTo<SettingsTab>().AsSingle();
            Container.BindInterfacesTo<SquatCounterFloatingWindow>().AsSingle();
        }
    }
}

