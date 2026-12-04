using System;
using System.Linq;
using BeatSaberMarkupLanguage.FloatingScreen;
using BS_Utils.Utilities;
using HMUI;
using UnityEngine;
using Zenject;

namespace RestartSquatPenalty
{
    internal sealed class SquatCounterFloatingWindow : IInitializable, ILateTickable, IDisposable
    {
        private static SquatCounterFloatingWindow _instance;
        private readonly SquatCounterFloatingViewController _viewController;
        private FloatingScreen _screen;
        private float _nextCreateAttempt;
        private bool _soloMenuVisible;

        public SquatCounterFloatingWindow(SquatCounterFloatingViewController viewController)
        {
            _viewController = viewController;
        }

        public void Initialize()
        {
            _instance = this;
            BSEvents.gameSceneActive += OnGameSceneActive;
            BSEvents.menuSceneActive += OnMenuSceneActive;
            TryCreateWindow();
        }

        public void LateTick()
        {
            if (_screen == null && Time.realtimeSinceStartup >= _nextCreateAttempt)
            {
                TryCreateWindow();
            }
        }

        public void Dispose()
        {
            BSEvents.gameSceneActive -= OnGameSceneActive;
            BSEvents.menuSceneActive -= OnMenuSceneActive;
            if (_instance == this)
            {
                _instance = null;
            }

            if (_screen != null)
            {
                _screen.HandleReleased -= OnHandleReleased;
                SavePosition(_screen.ScreenPosition, _screen.ScreenRotation);
                UnityEngine.Object.Destroy(_screen.gameObject);
                _screen = null;
            }
        }

        private void TryCreateWindow()
        {
            _nextCreateAttempt = Time.realtimeSinceStartup + 1f;
            var camera = UnityEngine.Object.FindObjectsOfType<Camera>()
                .Where(item => item != null && item.isActiveAndEnabled)
                .FirstOrDefault(item => item.stereoEnabled)
                ?? UnityEngine.Object.FindObjectsOfType<Camera>()
                    .FirstOrDefault(item => item != null && item.isActiveAndEnabled && item.CompareTag("MainCamera"));

            if (camera == null)
            {
                return;
            }

            Vector3 position;
            Quaternion rotation;
            if (!TryLoadPosition(out position, out rotation))
            {
                // Place it beside the menu leaderboard, at roughly the same height as its rows.
                position = camera.transform.position
                    + camera.transform.forward * 2.2f
                    + camera.transform.right * 1.05f
                    + camera.transform.up * 0.15f;
                rotation = HalfTurn(Quaternion.LookRotation(camera.transform.position - position, camera.transform.up));
            }

            _screen = FloatingScreen.CreateFloatingScreen(
                screenSize: new Vector2(48f, 17f),
                createHandle: true,
                position: position,
                rotation: rotation);
            _screen.ShowHandle = true;
            _screen.SetRootViewController(_viewController, ViewController.AnimationType.None);
            _screen.HandleReleased += OnHandleReleased;
            _screen.gameObject.SetActive(_soloMenuVisible);
            Plugin.Log?.Info("Created movable squat counter floating screen.");
        }

        private void OnGameSceneActive() => SetSoloMenuVisible(false);

        private void OnMenuSceneActive() => SetSoloMenuVisible(false);

        internal static void SetSoloMenuActive(bool active)
        {
            if (_instance != null)
            {
                _instance.SetSoloMenuVisible(active);
            }
        }

        private void OnHandleReleased(object sender, FloatingScreenHandleEventArgs args)
        {
            SavePosition(args.Position, args.Rotation);
        }

        private bool TryLoadPosition(out Vector3 position, out Quaternion rotation)
        {
            PluginConfig config = Plugin.Config;
            if (config != null && config.HasFloatingCounterPosition)
            {
                position = new Vector3(config.FloatingCounterPositionX, config.FloatingCounterPositionY,
                    config.FloatingCounterPositionZ);
                rotation = new Quaternion(config.FloatingCounterRotationX, config.FloatingCounterRotationY,
                    config.FloatingCounterRotationZ, config.FloatingCounterRotationW);
                float rotationLengthSquared = rotation.x * rotation.x + rotation.y * rotation.y
                    + rotation.z * rotation.z + rotation.w * rotation.w;
                if (rotationLengthSquared > 0.5f)
                {
                    rotation = rotation.normalized;
                    if (!config.FloatingCounterRotated180)
                    {
                        rotation = HalfTurn(rotation);
                        SaveRotation(config, rotation);
                    }
                    return true;
                }
            }

            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }

        private void SavePosition(Vector3 position, Quaternion rotation)
        {
            PluginConfig config = Plugin.Config;
            if (config == null)
            {
                return;
            }

            config.FloatingCounterPositionX = position.x;
            config.FloatingCounterPositionY = position.y;
            config.FloatingCounterPositionZ = position.z;
            config.FloatingCounterRotationX = rotation.x;
            config.FloatingCounterRotationY = rotation.y;
            config.FloatingCounterRotationZ = rotation.z;
            config.FloatingCounterRotationW = rotation.w;
            config.FloatingCounterRotated180 = true;
            config.HasFloatingCounterPosition = true;
        }

        private static void SaveRotation(PluginConfig config, Quaternion rotation)
        {
            config.FloatingCounterRotationX = rotation.x;
            config.FloatingCounterRotationY = rotation.y;
            config.FloatingCounterRotationZ = rotation.z;
            config.FloatingCounterRotationW = rotation.w;
            config.FloatingCounterRotated180 = true;
        }

        private static Quaternion HalfTurn(Quaternion rotation)
        {
            return rotation * Quaternion.Euler(0f, 180f, 0f);
        }

        private void SetSoloMenuVisible(bool visible)
        {
            _soloMenuVisible = visible;
            if (_screen != null)
            {
                _screen.gameObject.SetActive(visible);
            }
        }
    }
}
