using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Single-slot player input buffer + priority ranks (Re-make §10.1–10.2 / §15.5 / §45.1 / T-53).
/// Only one buffered action may exist. Higher-priority requests invalidate lower ones.
/// Baseline expiration: 0.15 s.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-90)]
public class PlayerInputBuffer : MonoBehaviour
{
    public const float RemakeBufferExpirationSeconds = 0.15f;

    [SerializeField] [Min(0f)] float bufferExpirationSeconds = RemakeBufferExpirationSeconds;

    PlayerBufferedAction buffered = PlayerBufferedAction.None;
    float expireAtUnscaled;
    bool knockdownLocked;
    bool hitReactionLocked;
    bool cinematicLocked;
    bool deadLocked;

    public PlayerBufferedAction BufferedAction => IsBufferLive() ? buffered : PlayerBufferedAction.None;
    public bool HasBufferedAction => BufferedAction != PlayerBufferedAction.None;
    public float BufferExpirationSeconds => bufferExpirationSeconds;
    public bool IsDeadLocked => deadLocked;
    public bool IsKnockdownLocked => knockdownLocked;
    public bool IsHitReactionLocked => hitReactionLocked;
    public bool IsCinematicLocked => cinematicLocked;

    void OnEnable()
    {
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    void OnDisable()
    {
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        Clear();
    }

    void OnValidate()
    {
        bufferExpirationSeconds = Mathf.Max(0f, bufferExpirationSeconds);
    }

    void Update()
    {
        if (buffered != PlayerBufferedAction.None && Time.unscaledTime > expireAtUnscaled)
            Clear();
    }

    /// <summary>
    /// Attempts to store <paramref name="action"/>. Higher priority replaces lower.
    /// Equal priority refreshes the timer. Lower priority is rejected while a live buffer exists.
    /// </summary>
    public bool TryBuffer(PlayerBufferedAction action)
    {
        if (action == PlayerBufferedAction.None)
            return false;

        if (deadLocked || knockdownLocked)
            return false;

        if (!IsBufferLive())
        {
            buffered = action;
            expireAtUnscaled = Time.unscaledTime + bufferExpirationSeconds;
            return true;
        }

        int incoming = GetPriorityRank(action);
        int current = GetPriorityRank(buffered);

        if (incoming > current)
        {
            buffered = action;
            expireAtUnscaled = Time.unscaledTime + bufferExpirationSeconds;
            return true;
        }

        if (incoming == current && action == buffered)
        {
            // Refresh window for repeated eligible input (§45.1 — no silent loss).
            expireAtUnscaled = Time.unscaledTime + bufferExpirationSeconds;
            return true;
        }

        return false;
    }

    public bool Has(PlayerBufferedAction action)
    {
        return IsBufferLive() && buffered == action;
    }

    public bool TryConsume(PlayerBufferedAction action)
    {
        if (!Has(action))
            return false;
        Clear();
        return true;
    }

    /// <summary>Consumes whatever is buffered, if any.</summary>
    public PlayerBufferedAction ConsumeAny()
    {
        if (!IsBufferLive())
            return PlayerBufferedAction.None;

        PlayerBufferedAction value = buffered;
        Clear();
        return value;
    }

    public void Clear()
    {
        buffered = PlayerBufferedAction.None;
        expireAtUnscaled = 0f;
    }

    /// <summary>§10.1 — clear on death.</summary>
    public void NotifyDeath()
    {
        deadLocked = true;
        Clear();
    }

    public void NotifyRevived()
    {
        deadLocked = false;
    }

    /// <summary>§10.1 — clear on mandatory knockdown.</summary>
    public void NotifyMandatoryKnockdownEntered()
    {
        knockdownLocked = true;
        Clear();
    }

    public void NotifyMandatoryKnockdownExited()
    {
        knockdownLocked = false;
    }

    /// <summary>§10.2 / §15.5 — mandatory hit reaction blocks new actions + clears lower buffer.</summary>
    public void NotifyMandatoryHitReactionEntered()
    {
        hitReactionLocked = true;
        Clear();
    }

    public void NotifyMandatoryHitReactionExited()
    {
        hitReactionLocked = false;
    }

    /// <summary>§10.2 #3 — cinematic boss parry lockout.</summary>
    public void NotifyCinematicBossParryEntered()
    {
        cinematicLocked = true;
        Clear();
    }

    public void NotifyCinematicBossParryExited()
    {
        cinematicLocked = false;
    }

    /// <summary>
    /// §10.1 — state transition may explicitly invalidate buffer (e.g. entering Dash cancels Attack buffer).
    /// </summary>
    public void InvalidateForStateTransition(PlayerActionState newState)
    {
        if (!IsBufferLive())
            return;

        switch (newState)
        {
            case PlayerActionState.Dead:
                Clear();
                break;
            case PlayerActionState.Dodging:
                if (buffered == PlayerBufferedAction.Attack || buffered == PlayerBufferedAction.Artifact)
                    Clear();
                break;
            case PlayerActionState.Parrying:
                if (buffered == PlayerBufferedAction.Attack || buffered == PlayerBufferedAction.Artifact)
                    Clear();
                break;
        }
    }

    /// <summary>
    /// §10.2 ranks (higher = more important). Used for buffer replacement + combat gate ordering.
    /// </summary>
    public static int GetPriorityRank(PlayerBufferedAction action)
    {
        switch (action)
        {
            case PlayerBufferedAction.Death:
                return 100;
            case PlayerBufferedAction.MandatoryHitReaction:
                return 90;
            case PlayerBufferedAction.CinematicBossParry:
                return 80;
            case PlayerBufferedAction.Dash:
                return 70;
            case PlayerBufferedAction.Parry:
                return 60;
            case PlayerBufferedAction.CounterOpportunity:
                return 50;
            case PlayerBufferedAction.Attack:
                return 40;
            case PlayerBufferedAction.Artifact:
                return 35;
            case PlayerBufferedAction.Locomotion:
                return 10;
            default:
                return 0;
        }
    }

    /// <summary>
    /// Picks the highest-priority actionable request among pressed flags + live buffer for this frame.
    /// Returns None when locks block gameplay actions.
    /// </summary>
    public PlayerBufferedAction ResolveFrameAction(
        bool death,
        bool mandatoryHitReaction,
        bool cinematicBossParry,
        bool dash,
        bool parry,
        bool counterOpportunity,
        bool attack,
        bool artifact)
    {
        if (death || deadLocked)
            return PlayerBufferedAction.Death;

        if (mandatoryHitReaction || hitReactionLocked)
            return PlayerBufferedAction.MandatoryHitReaction;

        if (cinematicBossParry || cinematicLocked)
            return PlayerBufferedAction.CinematicBossParry;

        if (knockdownLocked)
            return PlayerBufferedAction.None;

        PlayerBufferedAction best = PlayerBufferedAction.None;
        int bestRank = -1;

        Consider(ref best, ref bestRank, dash, PlayerBufferedAction.Dash);
        Consider(ref best, ref bestRank, parry, PlayerBufferedAction.Parry);
        Consider(ref best, ref bestRank, counterOpportunity, PlayerBufferedAction.CounterOpportunity);
        Consider(ref best, ref bestRank, attack, PlayerBufferedAction.Attack);
        Consider(ref best, ref bestRank, artifact, PlayerBufferedAction.Artifact);

        if (IsBufferLive())
        {
            int bufRank = GetPriorityRank(buffered);
            if (bufRank > bestRank)
            {
                best = buffered;
                bestRank = bufRank;
            }
        }

        return best;
    }

    static void Consider(ref PlayerBufferedAction best, ref int bestRank, bool pressed, PlayerBufferedAction action)
    {
        if (!pressed)
            return;
        int rank = GetPriorityRank(action);
        if (rank > bestRank)
        {
            best = action;
            bestRank = rank;
        }
    }

    bool IsBufferLive()
    {
        if (buffered == PlayerBufferedAction.None)
            return false;
        if (Time.unscaledTime > expireAtUnscaled)
        {
            buffered = PlayerBufferedAction.None;
            return false;
        }
        return true;
    }

    void HandleSceneUnloaded(Scene scene)
    {
        // §10.1 — clear when scene changes.
        Clear();
    }
}

/// <summary>Buffered / prioritized player actions for T-53 gate (§10.1–10.2).</summary>
public enum PlayerBufferedAction
{
    None = 0,
    Locomotion = 1,
    Attack = 2,
    Artifact = 3,
    CounterOpportunity = 4,
    Parry = 5,
    Dash = 6,
    CinematicBossParry = 7,
    MandatoryHitReaction = 8,
    Death = 9
}
