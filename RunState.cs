using System;
using UnityEngine;

namespace RestartSquatPenalty
{
    internal static class RunState
    {
        private static readonly object Gate = new object();
        private static readonly long CounterPeriodTicks = TimeSpan.FromHours(10).Ticks;
        private static string _mapKey;
        private static int _restartCount;
        private static int _pendingSquats;
        private static int _squatsOwed;
        private static int _remainingNotes;
        private static bool _restartInProgress;
        private static float _lastRestartEventTime = float.NegativeInfinity;
        private static float _lastPauseButtonRestartTime = float.NegativeInfinity;
        private static LevelCompletionResults.LevelEndAction _lastAction;
        private static LevelCompletionResults.LevelEndStateType _lastState;

        public static int RestartCount
        {
            get { lock (Gate) return _restartCount; }
        }

        public static int SquatsOwed
        {
            get { lock (Gate) return _squatsOwed; }
        }

        public static int TotalSquatsCompleted
        {
            get
            {
                lock (Gate)
                {
                    UpdateCounterPeriodLocked();
                    return Plugin.Config == null ? 0 : Plugin.Config.TotalSquatsCompleted;
                }
            }
        }

        public static void InitializeCounterPeriod()
        {
            lock (Gate)
            {
                UpdateCounterPeriodLocked();
            }
        }

        public static int RemainingNotes
        {
            get { lock (Gate) return _remainingNotes; }
        }

        public static bool HasActiveChart
        {
            get { lock (Gate) return !String.IsNullOrEmpty(_mapKey); }
        }

        public static int NextRestartPenalty
        {
            get
            {
                lock (Gate)
                {
                    if (_remainingNotes <= 0)
                    {
                        return 0;
                    }

                    int step = Plugin.Config == null ? 2 : Plugin.Config.SquatsPerRestart;
                    int maxRestartCount = Int32.MaxValue / step;
                    int nextRestart = _restartCount >= maxRestartCount ? maxRestartCount : _restartCount + 1;
                    return nextRestart * step;
                }
            }
        }

        public static int StartGameplay(string mapKey, int totalNotes)
        {
            lock (Gate)
            {
                if (Plugin.Config != null && !Plugin.Config.Enabled)
                {
                    _mapKey = mapKey;
                    _restartCount = 0;
                    _pendingSquats = 0;
                    _squatsOwed = 0;
                    _remainingNotes = totalNotes;
                    _restartInProgress = false;
                    return 0;
                }

                if (!String.Equals(_mapKey, mapKey, StringComparison.Ordinal))
                {
                    _mapKey = mapKey;
                    _restartCount = 0;
                    _pendingSquats = 0;
                    _squatsOwed = 0;
                    _remainingNotes = 0;
                    Plugin.Log?.Info("New chart detected; restart counter reset.");
                }

                _remainingNotes = totalNotes;
                _restartInProgress = false;
                _lastRestartEventTime = float.NegativeInfinity;

                int pending = _pendingSquats;
                _pendingSquats = 0;
                _squatsOwed = pending;
                return pending;
            }
        }

        public static void UpdateRemainingNotes(string mapKey, int remaining)
        {
            lock (Gate)
            {
                if (String.Equals(_mapKey, mapKey, StringComparison.Ordinal))
                {
                    _remainingNotes = Math.Max(0, remaining);
                }
            }
        }

        public static void RegisterRestart(LevelCompletionResults results)
        {
            if (results == null)
            {
                return;
            }

            lock (Gate)
            {
                if (Plugin.Config == null || !Plugin.Config.Enabled)
                {
                    return;
                }

                if (results.levelEndStateType == LevelCompletionResults.LevelEndStateType.Cleared)
                {
                    Plugin.Log?.Info("Restart after a cleared map: no squat penalty or restart count.");
                    return;
                }

                if (results.levelEndAction != LevelCompletionResults.LevelEndAction.Restart)
                {
                    return;
                }

                if (String.IsNullOrEmpty(_mapKey))
                {
                    Plugin.Log?.Warn("Restart observed without an active chart; ignoring it.");
                    return;
                }

                // BS_Utils may raise levelRestarted twice for a failed level that is restarted.
                // A real second restart cannot happen during this short transition window.
                float now = Time.realtimeSinceStartup;
                if (now - _lastPauseButtonRestartTime < 5f)
                {
                    Plugin.Log?.Info("Restart completion event ignored; the pause-menu button already counted this restart.");
                    return;
                }

                if (now - _lastRestartEventTime < 0.25f
                    && _lastAction == results.levelEndAction
                    && _lastState == results.levelEndStateType)
                {
                    return;
                }

                _lastRestartEventTime = now;
                _lastAction = results.levelEndAction;
                _lastState = results.levelEndStateType;
                _restartInProgress = true;

                RegisterRestartLocked();
            }
        }

        public static void RegisterPauseMenuRestart(string mapKey, int remainingNotes)
        {
            lock (Gate)
            {
                if (Plugin.Config == null || !Plugin.Config.Enabled
                    || String.IsNullOrEmpty(_mapKey)
                    || !String.Equals(_mapKey, mapKey, StringComparison.Ordinal))
                {
                    return;
                }

                _remainingNotes = Math.Max(0, remainingNotes);
                _lastPauseButtonRestartTime = Time.realtimeSinceStartup;
                _lastRestartEventTime = _lastPauseButtonRestartTime;
                _restartInProgress = true;
                RegisterRestartLocked();
            }
        }

        public static void UpdateSquatsOwed(string mapKey, int remaining)
        {
            lock (Gate)
            {
                if (String.Equals(_mapKey, mapKey, StringComparison.Ordinal))
                {
                    _squatsOwed = Math.Max(0, remaining);
                }
            }
        }

        public static void RegisterSquatCompleted()
        {
            lock (Gate)
            {
                if (Plugin.Config == null)
                {
                    return;
                }

                UpdateCounterPeriodLocked();
                Plugin.Config.TotalSquatsCompleted++;
                Plugin.Log?.Info("Squats completed in the current 10-hour period: " + Plugin.Config.TotalSquatsCompleted + ".");
            }
        }

        private static void UpdateCounterPeriodLocked()
        {
            if (Plugin.Config == null)
            {
                return;
            }

            long nowTicks = DateTime.UtcNow.Ticks;
            long startTicks = Plugin.Config.CounterPeriodStartUtcTicks;
            if (startTicks <= 0 || startTicks > nowTicks)
            {
                Plugin.Config.CounterPeriodStartUtcTicks = nowTicks;
                return;
            }

            long elapsedTicks = nowTicks - startTicks;
            if (elapsedTicks < CounterPeriodTicks)
            {
                return;
            }

            long completedPeriods = elapsedTicks / CounterPeriodTicks;
            Plugin.Config.TotalSquatsCompleted = 0;
            Plugin.Config.CounterPeriodStartUtcTicks = startTicks + completedPeriods * CounterPeriodTicks;
            Plugin.Log?.Info("The 10-hour squat counter period elapsed; the total was reset.");
        }

        private static void RegisterRestartLocked()
        {
            if (String.IsNullOrEmpty(_mapKey))
            {
                Plugin.Log?.Warn("Restart observed without an active chart; ignoring it.");
                return;
            }

            if (_remainingNotes <= 0)
            {
                Plugin.Log?.Info("Restart ignored: no notes remained.");
                return;
            }

            int step = Plugin.Config == null ? 2 : Plugin.Config.SquatsPerRestart;
            int maxRestartCount = Int32.MaxValue / step;
            _restartCount = _restartCount >= maxRestartCount ? maxRestartCount : _restartCount + 1;
            _pendingSquats = _restartCount * step;
            _squatsOwed = _pendingSquats;
            Plugin.Log?.Info("Restart penalty: " + _pendingSquats + " squats (restart " + _restartCount + ").");
        }

        public static void EndCurrentChart()
        {
            lock (Gate)
            {
                if (_restartInProgress)
                {
                    return;
                }

                _mapKey = null;
                _pendingSquats = 0;
                _squatsOwed = 0;
                _lastRestartEventTime = float.NegativeInfinity;
                _lastPauseButtonRestartTime = float.NegativeInfinity;
            }
        }

        public static void ClearPenaltyKeepChart()
        {
            lock (Gate)
            {
                _restartCount = 0;
                _pendingSquats = 0;
                _squatsOwed = 0;
                _lastRestartEventTime = float.NegativeInfinity;
                _lastPauseButtonRestartTime = float.NegativeInfinity;
                _restartInProgress = false;
            }
        }
        public static void Reset()
        {
            lock (Gate)
            {
                ResetLocked();
            }
        }

        private static void ResetLocked()
        {
            _mapKey = null;
            _restartCount = 0;
            _pendingSquats = 0;
            _squatsOwed = 0;
            _remainingNotes = 0;
            _lastRestartEventTime = float.NegativeInfinity;
            _lastPauseButtonRestartTime = float.NegativeInfinity;
            _restartInProgress = false;
        }
    }
}


