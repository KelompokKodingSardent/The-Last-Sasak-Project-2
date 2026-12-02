using System;
using TheLastSasak.Presentation;
using UnityEngine;

/// <summary>
/// Camera presentation event bus.
/// T-81: trauma events route through <see cref="CameraFeedbackController"/> (§31.5).
/// Legacy <see cref="OnCameraShake"/> remains for impulse adapters / fallbacks.
/// </summary>
public static class CameraEventManager
{
    public struct TraumaEventPayload
    {
        public CameraFeedbackController.TraumaEventKind Kind;
        public int HitCount;
        public Vector3 DirectionalKickWorld;

        public static TraumaEventPayload Create(
            CameraFeedbackController.TraumaEventKind kind,
            int hitCount = 1,
            Vector3 directionalKickWorld = default)
        {
            return new TraumaEventPayload
            {
                Kind = kind,
                HitCount = Mathf.Max(1, hitCount),
                DirectionalKickWorld = directionalKickWorld
            };
        }
    }

    public static event Action<string> OnSwitchCamera;
    public static event Action<float> OnCameraShake;
    public static event Action<TraumaEventPayload> OnTraumaEvent;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticEventsOnLoad()
    {
        ClearAll();
    }

    public static void TriggerSwitchCamera(string cameraID)
    {
        if (!string.IsNullOrWhiteSpace(cameraID))
            OnSwitchCamera?.Invoke(cameraID);
    }

    /// <summary>
    /// Legacy shake force. <see cref="CameraFeedbackController"/> maps this into bounded trauma.
    /// </summary>
    public static void TriggerCameraShake(float force)
    {
        if (force > 0f)
            OnCameraShake?.Invoke(force);
    }

    public static void TriggerTrauma(
        CameraFeedbackController.TraumaEventKind kind,
        int hitCount = 1,
        Vector3 directionalKickWorld = default)
    {
        OnTraumaEvent?.Invoke(TraumaEventPayload.Create(kind, hitCount, directionalKickWorld));
    }

    public static void TriggerLightAttackTrauma(int hitCount = 1) =>
        TriggerTrauma(CameraFeedbackController.TraumaEventKind.LightAttack, hitCount);

    public static void TriggerHeavyFinisherTrauma(int hitCount = 1, Vector3 kickDirection = default) =>
        TriggerTrauma(CameraFeedbackController.TraumaEventKind.HeavyFinisher, hitCount, kickDirection);

    public static void TriggerPerfectParryTrauma(int hitCount = 1) =>
        TriggerTrauma(CameraFeedbackController.TraumaEventKind.StandardPerfectParry, hitCount);

    public static void TriggerCinematicBossParryTrauma(int hitCount = 1) =>
        TriggerTrauma(CameraFeedbackController.TraumaEventKind.CinematicBossParry, hitCount);

    public static void TriggerGuardBreakTrauma(int hitCount = 1) =>
        TriggerTrauma(CameraFeedbackController.TraumaEventKind.GuardBreak, hitCount);

    public static void ClearAll()
    {
        OnSwitchCamera = null;
        OnCameraShake = null;
        OnTraumaEvent = null;
    }
}
