using TheLastSasak.Core;
using UnityEngine;

/// <summary>
/// Scene ownership helper (Re-make §2.4 / §46.2). Intentionally never spawns GameObjects.
/// Managers, Player, Camera, and HUD must already exist in the loaded scene / DDOL.
/// </summary>
public static class SceneBootstrap
{
    public static GameStateController FindGameStateController()
    {
        if (GameStateController.Instance != null)
            return GameStateController.Instance;

        return Object.FindFirstObjectByType<GameStateController>();
    }

    public static RunDirector FindRunDirector()
    {
        if (RunDirector.Instance != null)
            return RunDirector.Instance;

        return Object.FindFirstObjectByType<RunDirector>();
    }

    public static TimeScaleCoordinator FindTimeScaleCoordinator()
    {
        if (TimeScaleCoordinator.Instance != null)
            return TimeScaleCoordinator.Instance;

        return Object.FindFirstObjectByType<TimeScaleCoordinator>();
    }

    /// <summary>
    /// Validates that core authorities are present. Returns false when a required owner is missing.
    /// Does not create or destroy objects.
    /// </summary>
    public static bool TryValidateCoreAuthorities(out string error)
    {
        if (FindGameStateController() == null)
        {
            error = "GameStateController missing (scene-owned / DDOL).";
            return false;
        }

        if (FindRunDirector() == null)
        {
            error = "RunDirector missing — add beside GameStateController on the core managers object.";
            return false;
        }

        if (FindTimeScaleCoordinator() == null)
        {
            error = "TimeScaleCoordinator missing — add to core managers (T-30).";
            return false;
        }

        error = null;
        return true;
    }
}
