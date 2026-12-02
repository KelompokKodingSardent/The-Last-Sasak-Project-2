using System;
using TheLastSasak.Items.Definitions;
using UnityEngine;

namespace TheLastSasak.Player.Health
{
    /// <summary>
    /// Runtime Shield HP pool for Perisai Sasak (§11.7 / §15.3). Does not grant invulnerability,
    /// does not clear status, and expires unused HP when duration ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerShieldRuntime : MonoBehaviour
    {
        [SerializeField] private float currentShieldHp;
        [SerializeField] private float remainingDuration;

        public float CurrentShieldHp => currentShieldHp;
        public float RemainingDuration => remainingDuration;
        public bool IsActive => currentShieldHp > 0f && remainingDuration > 0f;

        public event Action<float, float> OnShieldChanged;
        public event Action OnShieldExpired;

        /// <summary>
        /// Activates or refreshes the Shield from an artifact definition (baseline 35 HP / 4.0s).
        /// </summary>
        public void ActivateFromArtifact(ArtifactDefinitionSO definition)
        {
            if (definition == null || !definition.IsPerisaiSasak)
            {
                Debug.LogWarning($"[{nameof(PlayerShieldRuntime)}] Activate requires Perisai Sasak definition.", this);
                return;
            }

            Activate(definition.ResolveShieldHp(), definition.ResolveShieldDurationSeconds());
        }

        /// <summary>Activates Shield with explicit HP and duration (editor / debug / artifact runtime).</summary>
        public void Activate(float shieldHp, float durationSeconds)
        {
            currentShieldHp = Mathf.Max(0f, shieldHp);
            remainingDuration = Mathf.Max(0f, durationSeconds);
            enabled = IsActive;
            RaiseChanged();
        }

        /// <summary>Clears Shield immediately (duration end, death, pool reset).</summary>
        public void Clear(bool raiseExpired = false)
        {
            bool wasActive = IsActive;
            currentShieldHp = 0f;
            remainingDuration = 0f;
            RaiseChanged();
            if (raiseExpired && wasActive)
                OnShieldExpired?.Invoke();
        }

        /// <summary>
        /// Absorbs eligible damage (§11.7). Returns HP overflow after Shield.
        /// Fully absorbed hits still report <paramref name="absorbedAmount"/> for impact feedback.
        /// </summary>
        public float Absorb(float incomingDamage, out float absorbedAmount, out bool fullyAbsorbed)
        {
            if (!IsActive || incomingDamage <= 0f)
            {
                absorbedAmount = 0f;
                fullyAbsorbed = false;
                return Mathf.Max(0f, incomingDamage);
            }

            ArtifactDefinitionSO.ApplyShieldAbsorption(
                incomingDamage,
                currentShieldHp,
                out float remainingShield,
                out float damageToHealth,
                out fullyAbsorbed);

            absorbedAmount = Mathf.Max(0f, incomingDamage - damageToHealth);
            currentShieldHp = remainingShield;
            if (currentShieldHp <= 0f)
                currentShieldHp = 0f;

            RaiseChanged();
            return damageToHealth;
        }

        private void Update()
        {
            if (remainingDuration <= 0f)
                return;

            remainingDuration -= Time.deltaTime;
            if (remainingDuration > 0f && currentShieldHp > 0f)
                return;

            // §11.7 — unused Shield HP expires with duration.
            remainingDuration = 0f;
            currentShieldHp = 0f;
            RaiseChanged();
            OnShieldExpired?.Invoke();
        }

        private void RaiseChanged()
        {
            OnShieldChanged?.Invoke(currentShieldHp, remainingDuration);
        }
    }
}
