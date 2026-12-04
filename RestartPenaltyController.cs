using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using Zenject;

namespace RestartSquatPenalty
{
    internal sealed class PenaltyInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<RestartPenaltyController>().AsSingle();
        }
    }

    internal sealed class RestartPenaltyController : IInitializable, ILateTickable, IDisposable
    {
        private const float SquatDepth = 0.35f;
        private const float ResetThreshold = 0.10f;
        private static RestartPenaltyController _activeController;

        private readonly AudioTimeSyncController _audio;
        private readonly float[] _noteTimes;
        private readonly string _mapKey;

        private Camera _headCamera;
        private PlayerTransforms _playerTransforms;
        private TextMeshPro _prompt;
        private int _nextNoteIndex;
        private int _squatsRemaining;
        private bool _allowPlay;
        private bool _isUnsquatted = true;
        private bool _pauseMenuOpenRequested;
        private bool _pauseMenuOpenWarningLogged;
        private float _standingHeight;
        private float _targetHeight;
        private bool _warnedHeadTrackingMissing;

        public static bool CanResumeAudio
        {
            get
            {
                return Plugin.Config == null || !Plugin.Config.Enabled
                    || _activeController == null || _activeController._allowPlay;
            }
        }

        public static void DisableActivePenalty()
        {
            if (_activeController != null)
            {
                _activeController.DisablePenalty();
            }
        }

        public bool AllowPlay
        {
            get { return _allowPlay; }
        }

        public RestartPenaltyController(AudioTimeSyncController audio, IReadonlyBeatmapData beatmapData)
        {
            _audio = audio;
            _activeController = this;

            var notes = new List<NoteData>();
            foreach (var item in beatmapData.allBeatmapDataItems)
            {
                var note = item as NoteData;
                if (note == null)
                {
                    continue;
                }

                if (note.gameplayType == NoteData.GameplayType.Normal
                    || note.gameplayType == NoteData.GameplayType.BurstSliderHead)
                {
                    notes.Add(note);
                }
            }

            notes.Sort((left, right) => left.time.CompareTo(right.time));
            _noteTimes = notes.Select(note => note.time).ToArray();
            _mapKey = BuildMapKey(notes);

            _squatsRemaining = RunState.StartGameplay(_mapKey, _noteTimes.Length);
            _allowPlay = _squatsRemaining <= 0;
        }

        public void Initialize()
        {
            if (_allowPlay)
            {
                return;
            }

            if (_audio != null && _audio.state == AudioTimeSyncController.State.Playing)
            {
                _audio.Pause();
            }
            EnsurePauseMenuOpen();
            FindHeadTrackingSources();
            Plugin.Log?.Info("Waiting for " + _squatsRemaining + " restart-penalty squats.");
        }

        public void LateTick()
        {
            if (_audio == null)
            {
                return;
            }

            UpdateRemainingNotes(_audio.songTime);

            if (Plugin.Config == null || !Plugin.Config.Enabled)
            {
                DisablePenalty();
                return;
            }

            if (_allowPlay)
            {
                return;
            }

            if (_audio.state == AudioTimeSyncController.State.Playing)
            {
                _audio.Pause();
            }

            EnsurePauseMenuOpen();

            float headHeight;
            if (!TryGetHeadHeight(out headHeight))
            {
                if (!_warnedHeadTrackingMissing)
                {
                    _warnedHeadTrackingMissing = true;
                    Plugin.Log?.Warn("No head-tracking source found; keeping the restart paused until tracking is available.");
                }
                return;
            }

            if (_headCamera != null)
            {
                EnsurePrompt();
            }

            if (_targetHeight == 0f)
            {
                _standingHeight = headHeight - Math.Max(ResetThreshold, SquatDepth * 0.25f);
                _targetHeight = headHeight - SquatDepth;
            }

            if (headHeight >= _standingHeight)
            {
                _isUnsquatted = true;
            }

            if (_isUnsquatted && headHeight < _targetHeight)
            {
                _isUnsquatted = false;
                _squatsRemaining--;
                RunState.RegisterSquatCompleted();
                RunState.UpdateSquatsOwed(_mapKey, _squatsRemaining);
                Plugin.Log?.Info("Penalty squat completed; " + _squatsRemaining + " remaining.");

                if (_squatsRemaining <= 0)
                {
                    FinishPenalty();
                }
                else
                {
                    UpdatePrompt();
                }
            }
        }

        public void Dispose()
        {
            if (_prompt != null)
            {
                UnityEngine.Object.Destroy(_prompt.gameObject);
            }

            if (ReferenceEquals(_activeController, this))
            {
                _activeController = null;
            }
        }

        private void UpdateRemainingNotes(float songTime)
        {
            while (_nextNoteIndex < _noteTimes.Length && _noteTimes[_nextNoteIndex] <= songTime)
            {
                _nextNoteIndex++;
            }

            RunState.UpdateRemainingNotes(_mapKey, _noteTimes.Length - _nextNoteIndex);
        }

        internal static void OnRestartButtonPressed()
        {
            var controller = _activeController;
            if (Plugin.Config == null)
            {
                Plugin.Log?.Warn("Pause-menu restart pressed before plugin configuration was initialized.");
                return;
            }

            if (!Plugin.Config.Enabled)
            {
                Plugin.Log?.Info("Pause-menu restart ignored because the squat penalty is disabled.");
                return;
            }

            if (controller == null || controller._audio == null)
            {
                Plugin.Log?.Error("Pause-menu restart pressed without an active gameplay penalty controller.");
                return;
            }

            controller.UpdateRemainingNotes(controller._audio.songTime);
            Plugin.Log?.Info("Pause-menu restart detected with "
                + (controller._noteTimes.Length - controller._nextNoteIndex) + " notes remaining.");
            RunState.RegisterPauseMenuRestart(controller._mapKey,
                controller._noteTimes.Length - controller._nextNoteIndex);
        }

        private void EnsurePauseMenuOpen()
        {
            if (_allowPlay || _pauseMenuOpenRequested)
            {
                return;
            }

            var manager = UnityEngine.Object.FindObjectsOfType<PauseMenuManager>()
                .FirstOrDefault(item => item != null && item.isActiveAndEnabled);
            if (manager == null)
            {
                return;
            }

            var showMenu = HarmonyLib.AccessTools.Method(typeof(PauseMenuManager), "ShowMenu");
            if (showMenu == null)
            {
                if (!_pauseMenuOpenWarningLogged)
                {
                    _pauseMenuOpenWarningLogged = true;
                    Plugin.Log?.Warn("Pause menu ShowMenu method was not found; restart remains paused.");
                }
                return;
            }

            try
            {
                var parameters = showMenu.GetParameters();
                var arguments = parameters.Select(parameter => parameter.HasDefaultValue
                    ? parameter.DefaultValue
                    : parameter.ParameterType.IsValueType
                        ? Activator.CreateInstance(parameter.ParameterType)
                        : null).ToArray();
                showMenu.Invoke(manager, arguments);
                _pauseMenuOpenRequested = true;
                Plugin.Log?.Info("Pause menu opened for the restart penalty.");
            }
            catch (Exception exception)
            {
                if (!_pauseMenuOpenWarningLogged)
                {
                    _pauseMenuOpenWarningLogged = true;
                    Plugin.Log?.Warn("Could not open the pause menu for the restart penalty: " + exception.GetBaseException().Message);
                }
            }
        }

        private bool TryGetHeadHeight(out float headHeight)
        {
            FindHeadTrackingSources();

            if (_playerTransforms != null)
            {
                headHeight = _playerTransforms.headPseudoLocalPos.y;
                if (headHeight != 0f)
                {
                    _warnedHeadTrackingMissing = false;
                    return true;
                }
            }

            if (_headCamera != null)
            {
                headHeight = _headCamera.transform.localPosition.y;
                if (headHeight != 0f)
                {
                    _warnedHeadTrackingMissing = false;
                    return true;
                }
            }

            headHeight = 0f;
            return false;
        }

        private void FindHeadTrackingSources()
        {
            if (_playerTransforms == null || !_playerTransforms.isActiveAndEnabled)
            {
                _playerTransforms = UnityEngine.Object.FindObjectsOfType<PlayerTransforms>()
                    .FirstOrDefault(transforms => transforms.isActiveAndEnabled);
                if (_playerTransforms != null)
                {
                    Plugin.Log?.Info("Using PlayerTransforms for squat detection.");
                    _warnedHeadTrackingMissing = false;
                }
            }

            if (_headCamera == null || !_headCamera.isActiveAndEnabled)
            {
                var cameras = UnityEngine.Object.FindObjectsOfType<Camera>()
                    .Where(camera => camera.isActiveAndEnabled)
                    .ToArray();
                _headCamera = cameras.FirstOrDefault(camera => camera.stereoEnabled)
                    ?? cameras.FirstOrDefault(camera => camera.CompareTag("MainCamera"))
                    ?? cameras.FirstOrDefault();
            }
        }

        private void EnsurePrompt()
        {
            if (_prompt == null)
            {
                var promptObject = new GameObject("RestartSquatPenaltyPrompt", typeof(TextMeshPro));
                _prompt = promptObject.GetComponent<TextMeshPro>();
                _prompt.fontSize = 4f;
                _prompt.alignment = TextAlignmentOptions.Center;
                _prompt.richText = true;
                promptObject.transform.SetParent(_headCamera.transform, false);
                promptObject.transform.localPosition = new Vector3(0f, 0f, 2.5f);
                promptObject.transform.localRotation = Quaternion.identity;
            }

            _prompt.gameObject.SetActive(true);
            UpdatePrompt();
        }

        private void UpdatePrompt()
        {
            if (_prompt != null)
            {
                _prompt.text = "Restart penalty\nDo " + _squatsRemaining + " squats to continue";
            }
        }

        private void DisablePenalty()
        {
            if (_allowPlay)
            {
                return;
            }

            _allowPlay = true;
            _squatsRemaining = 0;
            RunState.UpdateSquatsOwed(_mapKey, 0);
            if (_prompt != null)
            {
                _prompt.gameObject.SetActive(false);
            }
            ResumeAfterPenalty();
        }
        private void FinishPenalty()
        {
            _allowPlay = true;
            RunState.UpdateSquatsOwed(_mapKey, 0);

            if (_prompt != null)
            {
                _prompt.gameObject.SetActive(false);
            }

            ResumeAfterPenalty();
        }

        private void ResumeAfterPenalty()
        {
            if (_pauseMenuOpenRequested)
            {
                var manager = UnityEngine.Object.FindObjectsOfType<PauseMenuManager>()
                    .FirstOrDefault(item => item != null && item.isActiveAndEnabled);
                var resume = HarmonyLib.AccessTools.Method(typeof(PauseMenuManager), "ResumeButtonPressed");
                if (manager != null && resume != null)
                {
                    try
                    {
                        var parameters = resume.GetParameters();
                        var arguments = parameters.Select(parameter => parameter.HasDefaultValue
                            ? parameter.DefaultValue
                            : parameter.ParameterType.IsValueType
                                ? Activator.CreateInstance(parameter.ParameterType)
                                : null).ToArray();
                        resume.Invoke(manager, arguments);
                        _pauseMenuOpenRequested = false;
                        return;
                    }
                    catch (Exception exception)
                    {
                        Plugin.Log?.Warn("Could not close the pause menu after the restart penalty: "
                            + exception.GetBaseException().Message);
                    }
                }
            }

            _audio?.Resume();
        }

        private static string BuildMapKey(List<NoteData> notes)
        {
            ulong hash = 14695981039346656037UL;
            foreach (var note in notes)
            {
                string signature = note.time.ToString("R", CultureInfo.InvariantCulture) + "|"
                    + note.lineIndex.ToString(CultureInfo.InvariantCulture) + "|"
                    + ((int)note.colorType).ToString(CultureInfo.InvariantCulture) + "|"
                    + ((int)note.cutDirection).ToString(CultureInfo.InvariantCulture) + ";";

                for (int i = 0; i < signature.Length; i++)
                {
                    hash ^= signature[i];
                    hash *= 1099511628211UL;
                }
            }

            string lastTime = notes.Count == 0
                ? "0"
                : notes[notes.Count - 1].time.ToString("R", CultureInfo.InvariantCulture);
            return notes.Count.ToString(CultureInfo.InvariantCulture) + ":"
                + lastTime + ":" + hash.ToString("X16", CultureInfo.InvariantCulture);
        }
    }

}








