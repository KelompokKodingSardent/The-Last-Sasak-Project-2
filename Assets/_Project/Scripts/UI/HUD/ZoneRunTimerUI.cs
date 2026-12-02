using TheLastSasak.Core;
using TheLastSasak.World.Events;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>
    /// Current zone label + run timer (§37 / T-111). Timer uses unscaled time so pause does not stall display incorrectly
    /// when reading wall-clock run length; pauses freeze the timer intentionally.
    /// </summary>
    public sealed class ZoneRunTimerUI : MonoBehaviour
    {
        [SerializeField] Text zoneLabel;
        [SerializeField] Text timerLabel;
        [SerializeField] Text greedBellLabel;
        [SerializeField] string defaultZoneName = "Zone 1";

        float _runElapsedUnscaled;
        bool _runTiming;
        string _zoneName;

        public float RunElapsedSeconds => _runElapsedUnscaled;

        void OnEnable()
        {
            _zoneName = defaultZoneName;
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnRunEnded += HandleRunEnded;
            GameEvents.OnRoomEntered += HandleRoomEntered;
            GameEvents.OnRoomCleared += HandleRoomCleared;

            if (RunDirector.Instance != null && RunDirector.Instance.IsRunActive)
                BeginTiming();

            RefreshLabels();
        }

        void OnDisable()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnRunEnded -= HandleRunEnded;
            GameEvents.OnRoomEntered -= HandleRoomEntered;
            GameEvents.OnRoomCleared -= HandleRoomCleared;
        }

        void Update()
        {
            if (_runTiming && !IsGloballyPaused())
                _runElapsedUnscaled += Time.unscaledDeltaTime;

            RefreshTimer();
            RefreshGreed();
        }

        public void SetZoneName(string zoneName)
        {
            if (string.IsNullOrWhiteSpace(zoneName))
                return;
            _zoneName = zoneName;
            RefreshLabels();
        }

        void HandleRunStarted(RunId id, string scene)
        {
            BeginTiming();
            if (!string.IsNullOrWhiteSpace(scene))
                _zoneName = scene;
            RefreshLabels();
        }

        void HandleRunEnded(RunId id, RunEndReason reason)
        {
            _runTiming = false;
        }

        void HandleRoomEntered(RoomController room)
        {
            if (room != null)
                SetZoneName(room.name.Replace("(Clone)", string.Empty).Trim());
        }

        void HandleRoomCleared(RoomController room)
        {
            if (zoneLabel != null && room != null)
                zoneLabel.text = $"{_zoneName} · Cleared";
        }

        void BeginTiming()
        {
            _runElapsedUnscaled = 0f;
            _runTiming = true;
        }

        void RefreshLabels()
        {
            if (zoneLabel != null)
                zoneLabel.text = string.IsNullOrEmpty(_zoneName) ? defaultZoneName : _zoneName;
            RefreshTimer();
        }

        void RefreshTimer()
        {
            if (timerLabel == null)
                return;

            int total = Mathf.FloorToInt(_runElapsedUnscaled);
            int m = total / 60;
            int s = total % 60;
            timerLabel.text = $"{m:00}:{s:00}";
        }

        void RefreshGreed()
        {
            if (greedBellLabel == null)
                return;

            GreedBellController bell = GreedBellController.ActiveInstance;
            if (bell != null && bell.IsActive)
            {
                greedBellLabel.enabled = true;
                greedBellLabel.text = $"GREED {bell.RemainingSeconds:0.0}s";
            }
            else
            {
                greedBellLabel.enabled = false;
                greedBellLabel.text = string.Empty;
            }
        }

        static bool IsGloballyPaused()
        {
            return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
        }
    }
}
