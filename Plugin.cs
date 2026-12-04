using IPA.Config.Stores;
using IPA;
using IPA.Logging;
using SiraUtil.Zenject;
using System.Reflection;
using BS_Utils.Utilities;
using HarmonyLib;
using IPALogger = IPA.Logging.Logger;

namespace RestartSquatPenalty
{
    [Plugin(RuntimeOptions.SingleStartInit)]
    public sealed class Plugin
    {
        internal static IPALogger Log;
        internal static PluginConfig Config;
        private Harmony _harmony;

        internal static void SetEnabled(bool enabled)
        {
            if (Config == null)
            {
                return;
            }

            Config.Enabled = enabled;
            if (!enabled)
            {
                RunState.ClearPenaltyKeepChart();
                RestartPenaltyController.DisableActivePenalty();
            }
        }

        [Init]
        public void Init(IPALogger logger, IPA.Config.Config config, Zenjector zenjector)
        {
            Log = logger;
            Config = config.Generated<PluginConfig>();
            RunState.InitializeCounterPeriod();
            zenjector.UseLogger(logger);
            zenjector.Install<PenaltyInstaller>(Location.Singleplayer);
            zenjector.Install<MenuInstaller>(Location.Menu);

            BSEvents.levelRestarted += (data, results) => RunState.RegisterRestart(results);
            BSEvents.levelCleared += (data, results) =>
            {
                RunState.EndCurrentChart();
                Log?.Info("Cleared level; counter will reset when another chart starts.");
            };
            BSEvents.levelQuit += (data, results) =>
            {
                RunState.EndCurrentChart();
                Log?.Info("Left level; counter will reset when another chart starts.");
            };

            _harmony = new Harmony("com.mornyx.restartsquatpenalty");
            _harmony.PatchAll(Assembly.GetExecutingAssembly());

            Log.Info("Restart Squat Penalty loaded.");
        }

        [OnExit]
        public void OnExit()
        {
            _harmony?.UnpatchSelf();
            RunState.Reset();
        }
    }

    [HarmonyPatch(typeof(AudioTimeSyncController), "Resume")]
    internal static class AudioResumeGuard
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            return RestartPenaltyController.CanResumeAudio;
        }
    }

    [HarmonyPatch(typeof(PauseMenuManager), "RestartButtonPressed")]
    internal static class PauseMenuRestartPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            RestartPenaltyController.OnRestartButtonPressed();
        }
    }

    [HarmonyPatch(typeof(PauseMenuManager), "ContinueButtonPressed")]
    internal static class PauseMenuResumeGuard
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (RestartPenaltyController.CanResumeAudio)
            {
                return true;
            }

            Plugin.Log?.Info("Resume blocked until the restart penalty squats are complete.");
            return false;
        }
    }

    [HarmonyPatch(typeof(SoloFreePlayFlowCoordinator), "SinglePlayerLevelSelectionFlowCoordinatorDidActivate")]
    internal static class SoloMenuActivatedPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            SquatCounterFloatingWindow.SetSoloMenuActive(true);
        }
    }

    [HarmonyPatch(typeof(SoloFreePlayFlowCoordinator), "SinglePlayerLevelSelectionFlowCoordinatorDidDeactivate")]
    internal static class SoloMenuDeactivatedPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            SquatCounterFloatingWindow.SetSoloMenuActive(false);
        }
    }
}
