using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Enemy Root locomotion + soft crowd separation (Re-make §2.3 / §19.2 / T-63 / T-70).
/// Lives on Root with NavMeshAgent + EnemyBrain. Visual/Animator stay on the Visual child.
/// Neighbor + player soft-push prevent permanent body trapping; body colliders never deal damage.
/// Decision ticks (§19.2 0.10s outer-ring) may throttle AI; this component keeps per-frame pathing.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMovement : MonoBehaviour
{
    /// <summary>§2.3 / §45.4 — baseline soft separation from the player to avoid body trapping.</summary>
    public const float RemakePlayerSoftSeparationRadiusMeters = 1.1f;
    public const float RemakePlayerSoftSeparationStrength = 2.8f;
    public const float RemakePlayerSoftSeparationMaxPushMetersPerSecond = 1.6f;

    private NavMeshAgent _agent;
    private Coroutine _lungeRoutine;

    public bool IsMoving => _agent != null && _agent.enabled && _agent.velocity.sqrMagnitude > 0.05f;
    public bool IsLunging => _lungeRoutine != null;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.updateRotation = false; // Rotasi dikontrol manual agar responsif saat telegraph

        // Soft avoidance so ordinary crowds do not hard-block the player (§2.3 / §45.4).
        if (_agent != null)
        {
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.GoodQualityObstacleAvoidance;
            if (_agent.avoidancePriority < 30)
                _agent.avoidancePriority = 40;
        }
    }

    public void MoveTo(Vector3 destination, float speed)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;

        _agent.isStopped = false;
        _agent.speed = speed;
        _agent.SetDestination(destination);
    }

    public void Stop()
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;

        _agent.isStopped = true;
        _agent.ResetPath();
    }

    public void FacePosition(Vector3 worldTarget, float rotationSpeed)
    {
        Vector3 dir = worldTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    public void FacePositionImmediate(Vector3 worldTarget)
    {
        Vector3 dir = worldTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    /// <summary>
    /// Mendukung jarak positif (lunge maju) maupun negatif (retreat backstep).
    /// </summary>
    public void PerformLunge(Vector3 direction, float distance, float duration)
    {
        if (Mathf.Abs(distance) <= 0.01f || duration <= 0.01f) return;

        if (_lungeRoutine != null)
            StopCoroutine(_lungeRoutine);

        Vector3 moveDir = direction.normalized * Mathf.Sign(distance);
        _lungeRoutine = StartCoroutine(LungeRoutine(moveDir, Mathf.Abs(distance), duration));
    }

    public void CancelLunge()
    {
        if (_lungeRoutine != null)
        {
            StopCoroutine(_lungeRoutine);
            _lungeRoutine = null;
        }
    }

    private IEnumerator LungeRoutine(Vector3 dir, float distance, float duration)
    {
        Stop();
        float elapsed = 0f;
        float speed = distance / duration;

        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Move(dir * (speed * dt));
            }
            elapsed += dt;
            yield return null;
        }

        _lungeRoutine = null;
    }

    public void ApplyNeighborSeparation(IReadOnlyList<EnemyBrain> neighbors, float radius, float strength, float dt)
    {
        ApplyNeighborSeparation(neighbors, radius, strength, dt, maxPushMetersPerSecond: 2.4f);
    }

    /// <summary>
    /// §2.3 / §45.4 / T-78 — soft-push away from neighboring ordinary enemies.
    /// Clamped so packs of ~30 cannot permanently trap the player or each other.
    /// </summary>
    public void ApplyNeighborSeparation(
        IReadOnlyList<EnemyBrain> neighbors,
        float radius,
        float strength,
        float dt,
        float maxPushMetersPerSecond)
    {
        if (neighbors == null || radius <= 0.01f || strength <= 0.01f) return;
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh || IsLunging) return;
        if (dt <= 0f) return;

        Vector3 push = Vector3.zero;
        float radiusSqr = radius * radius;
        Vector3 myPos = transform.position;

        for (int i = 0; i < neighbors.Count; i++)
        {
            EnemyBrain other = neighbors[i];
            if (other == null || other.gameObject == gameObject || other.CurrentState == EnemyBrainState.Dead)
                continue;

            // Elite/Boss are hard obstacles for ordinary packs — still soft-separate from them.
            Vector3 diff = myPos - other.transform.position;
            diff.y = 0f;
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist < 0.0001f)
            {
                push += transform.right * 0.5f;
                continue;
            }

            if (sqrDist < radiusSqr)
            {
                float dist = Mathf.Sqrt(sqrDist);
                float weight = (radius - dist) / radius;
                // Slightly stronger weight when deeply overlapped to break trapping clusters.
                float deepBoost = dist < radius * 0.45f ? 1.35f : 1f;
                push += (diff / dist) * (weight * deepBoost);
            }
        }

        if (push.sqrMagnitude <= 0.0001f)
            return;

        Vector3 step = Vector3.ClampMagnitude(push, 1.35f) * (strength * dt);
        float maxStep = Mathf.Max(0.01f, maxPushMetersPerSecond) * dt;
        if (step.sqrMagnitude > maxStep * maxStep)
            step = step.normalized * maxStep;

        _agent.Move(step);
    }

    /// <summary>
    /// §2.3 / §45.4 — soft-push this ordinary enemy away from the player so body contact
    /// cannot permanently trap movement. Never deals damage.
    /// </summary>
    public void ApplyPlayerSoftSeparation(
        Vector3 playerPosition,
        float radius,
        float strength,
        float dt,
        float maxPushMetersPerSecond = -1f)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh || IsLunging)
            return;
        if (dt <= 0f)
            return;

        if (radius <= 0.01f)
            radius = RemakePlayerSoftSeparationRadiusMeters;
        if (strength <= 0.01f)
            strength = RemakePlayerSoftSeparationStrength;
        if (maxPushMetersPerSecond < 0f)
            maxPushMetersPerSecond = RemakePlayerSoftSeparationMaxPushMetersPerSecond;

        Vector3 diff = transform.position - playerPosition;
        diff.y = 0f;
        float sqrDist = diff.sqrMagnitude;
        float radiusSqr = radius * radius;
        if (sqrDist >= radiusSqr)
            return;

        Vector3 pushDir;
        if (sqrDist < 0.0001f)
        {
            pushDir = transform.forward.sqrMagnitude > 0.001f
                ? transform.forward
                : Vector3.right;
            pushDir.y = 0f;
            pushDir.Normalize();
        }
        else
        {
            float dist = Mathf.Sqrt(sqrDist);
            pushDir = diff / dist;
        }

        float distClamped = Mathf.Sqrt(Mathf.Max(sqrDist, 0.0001f));
        float weight = (radius - distClamped) / radius;
        Vector3 push = pushDir * (weight * strength * dt);
        float maxStep = maxPushMetersPerSecond * dt;
        if (push.sqrMagnitude > maxStep * maxStep)
            push = push.normalized * maxStep;

        _agent.Move(push);
    }

    /// <summary>
    /// Combined neighbor + player soft separation used by ordinary crowd fairness (§2.3 / §45.4 / T-78).
    /// </summary>
    public void ApplySoftCrowdSeparation(
        IReadOnlyList<EnemyBrain> neighbors,
        float neighborRadius,
        float neighborStrength,
        Vector3 playerPosition,
        float playerRadius,
        float playerStrength,
        float dt)
    {
        ApplySoftCrowdSeparation(
            neighbors,
            neighborRadius,
            neighborStrength,
            playerPosition,
            playerRadius,
            playerStrength,
            dt,
            neighborMaxPushMetersPerSecond: 2.4f);
    }

    public void ApplySoftCrowdSeparation(
        IReadOnlyList<EnemyBrain> neighbors,
        float neighborRadius,
        float neighborStrength,
        Vector3 playerPosition,
        float playerRadius,
        float playerStrength,
        float dt,
        float neighborMaxPushMetersPerSecond)
    {
        ApplyNeighborSeparation(
            neighbors,
            neighborRadius,
            neighborStrength,
            dt,
            neighborMaxPushMetersPerSecond);
        ApplyPlayerSoftSeparation(playerPosition, playerRadius, playerStrength, dt);
    }

    public Vector3 GetRepositionPoint(Vector3 playerPos, float retreatDistance)
    {
        Vector3 away = (transform.position - playerPos);
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        away.Normalize();

        float sideAngle = Random.Range(-42f, 42f);
        Vector3 candidate = transform.position + (Quaternion.Euler(0f, sideAngle, 0f) * away * retreatDistance);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            return hit.position;

        return transform.position;
    }

    /// <summary>
    /// §19.0 Surround path when Attack Token is denied — orbit laterally at preferred combat distance.
    /// </summary>
    public Vector3 GetSurroundPoint(Vector3 playerPos, float preferredDistance, float sideSign)
    {
        Vector3 toEnemy = transform.position - playerPos;
        toEnemy.y = 0f;
        if (toEnemy.sqrMagnitude < 0.01f)
            toEnemy = -transform.forward;
        toEnemy.Normalize();

        Vector3 orbitDir = Quaternion.Euler(0f, 55f * Mathf.Sign(sideSign), 0f) * toEnemy;
        Vector3 candidate = playerPos + orbitDir * Mathf.Max(0.75f, preferredDistance);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.4f, NavMesh.AllAreas))
            return hit.position;

        Vector3 lateral = Vector3.Cross(Vector3.up, toEnemy) * Mathf.Sign(sideSign);
        Vector3 fallback = transform.position + lateral * Mathf.Max(1.2f, preferredDistance * 0.55f);
        if (NavMesh.SamplePosition(fallback, out NavMeshHit fallbackHit, 2.0f, NavMesh.AllAreas))
            return fallbackHit.position;

        return transform.position;
    }

    /// <summary>
    /// Refresh path speed without recomputing destination — used when outer-ring decisions throttle.
    /// </summary>
    public void ContinueCurrentPath(float speed)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            return;

        _agent.isStopped = false;
        _agent.speed = speed;
        if (!_agent.hasPath && _agent.pathStatus != NavMeshPathStatus.PathInvalid)
            return;
    }

    public Vector3 GetFlankDodgePoint(Vector3 playerPos, float preferredDistance, float sideSign, float dashDistance)
    {
        Vector3 toPlayer = playerPos - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
        toPlayer.Normalize();

        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer) * Mathf.Sign(sideSign);
        float currentDist = Vector3.Distance(transform.position, playerPos);
        float radialBias = currentDist > preferredDistance ? 0.35f : -0.25f;

        Vector3 dashDir = (lateral + toPlayer * radialBias).normalized;
        Vector3 candidate = transform.position + dashDir * dashDistance;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.8f, NavMesh.AllAreas))
            return hit.position;

        Vector3 oppositeCandidate = transform.position - lateral * dashDistance;
        if (NavMesh.SamplePosition(oppositeCandidate, out NavMeshHit oppHit, 1.8f, NavMesh.AllAreas))
            return oppHit.position;

        return transform.position;
    }

    /// <summary>
    /// Mencari titik geser menyamping di NavMesh ketika garis tembak Ranger terhalang pilar/obstacle.
    /// </summary>
    public Vector3 GetLateralSightlinePoint(Vector3 playerPos, float sideSign, float stepDistance)
    {
        Vector3 toPlayer = playerPos - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
        toPlayer.Normalize();

        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer) * Mathf.Sign(sideSign);
        Vector3 candidate = transform.position + lateral * stepDistance;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.2f, NavMesh.AllAreas))
            return hit.position;

        Vector3 opposite = transform.position - lateral * stepDistance;
        if (NavMesh.SamplePosition(opposite, out NavMeshHit oppHit, 2.2f, NavMesh.AllAreas))
            return oppHit.position;

        return transform.position;
    }
}