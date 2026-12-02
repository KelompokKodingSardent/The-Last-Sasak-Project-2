# code — Part 10


## `Assets/_Project/Scripts/Enviroment/SetDressingGenerator.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public class SetDressingGenerator : MonoBehaviour
{
    [System.Serializable]
    public struct BiomeDressing
    {
        public BiomeType Biome;
        public GameObject[] BackgroundPrefabs; // Pohon lebat, air laut, tebing batu
        public GameObject[] FringeDetails;     // Rumput kecil, kerikil, lumut, tong
    }

    [Header("Set Dressing Settings")]
    public int DressingPadding = 4; // Jarak jangkauan hiasan di luar Playable Area
    [Range(0f, 1f)] public float ScatterChance = 0.6f; // Peluang munculnya detail di perbatasan

    [Header("Biome Assets Mapping")]
    public BiomeDressing[] BiomeAssets;

    private Dictionary<BiomeType, BiomeDressing> assetDictionary = new Dictionary<BiomeType, BiomeDressing>();

    private void Awake()
    {
        foreach (var asset in BiomeAssets)
        {
            if (!assetDictionary.ContainsKey(asset.Biome))
                assetDictionary.Add(asset.Biome, asset);
        }
    }

    // Fungsi Utama: Dipanggil dari MapGenerator setelah fisik ruangan selesai di-spawn
    public void GenerateSetDressing(Dictionary<Vector2Int, MapNode> mapGraph, int gridSize, Transform parentTransform)
    {
        if (mapGraph.Count == 0) return;

        // 1. TENTUKAN BOUNDING BOX PLAYABLE AREA
        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (var pos in mapGraph.Keys)
        {
            if (pos.x < minX) minX = pos.x;
            if (pos.x > maxX) maxX = pos.x;
            if (pos.y < minY) minY = pos.y;
            if (pos.y > maxY) maxY = pos.y;
        }

        // 2. FLOOD FILL AREA NON-PLAYABLE (DI LUAR GRID UTAMA)
        for (int x = minX - DressingPadding; x <= maxX + DressingPadding; x++)
        {
            for (int y = minY - DressingPadding; y <= maxY + DressingPadding; y++)
            {
                Vector2Int currentGrid = new Vector2Int(x, y);

                // Jika grid ini adalah Playable Area, lewati
                if (mapGraph.ContainsKey(currentGrid)) continue;

                // Tentukan bioma berdasarkan ketinggian Y
                BiomeType currentBiome = GetBiomeByY(y);
                Vector3 worldPos = new Vector3(x * gridSize, 0, y * gridSize);

                // Check apakah grid hampa ini berbatasan langsung dengan Playable Area
                bool isBorder = IsAdjacentToPlayable(currentGrid, mapGraph);

                // Spawn Background Solid
                SpawnBackgroundTile(currentBiome, worldPos, parentTransform);

                // 3. FRINGE SCATTERING (Menyamarkan Garis Grid di Perbatasan)
                if (isBorder && Random.value <= ScatterChance)
                {
                    SpawnFringeScatter(currentBiome, worldPos, parentTransform);
                }
            }
        }
    }

    private bool IsAdjacentToPlayable(Vector2Int gridPos, Dictionary<Vector2Int, MapNode> mapGraph)
    {
        Vector2Int[] neighbors = new Vector2Int[]
        {
            gridPos + Vector2Int.up,
            gridPos + Vector2Int.down,
            gridPos + Vector2Int.left,
            gridPos + Vector2Int.right
        };

        foreach (var neighbor in neighbors)
        {
            if (mapGraph.ContainsKey(neighbor)) return true;
        }
        return false;
    }

    private void SpawnBackgroundTile(BiomeType biome, Vector3 position, Transform parent)
    {
        if (!assetDictionary.ContainsKey(biome)) return;

        GameObject[] prefabs = assetDictionary[biome].BackgroundPrefabs;
        if (prefabs == null || prefabs.Length == 0) return;

        GameObject chosenPrefab = prefabs[Random.Range(0, prefabs.Length)];
        
        // Rotasi acak kelipatan 90 derajat agar variasi visual terlihat organik
        Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0, 4) * 90f, 0);
        Instantiate(chosenPrefab, position, randomRotation, parent);
    }

    private void SpawnFringeScatter(BiomeType biome, Vector3 basePosition, Transform parent)
    {
        if (!assetDictionary.ContainsKey(biome)) return;

        GameObject[] details = assetDictionary[biome].FringeDetails;
        if (details == null || details.Length == 0) return;

        GameObject chosenDetail = details[Random.Range(0, details.Length)];

        // Beri sedikit offset posisi acak di dalam sel grid agar tidak terlalu simetris
        Vector3 randomOffset = new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
        Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

        Instantiate(chosenDetail, basePosition + randomOffset, randomRotation, parent);
    }

    private BiomeType GetBiomeByY(int y)
    {
        if (y > 60) return BiomeType.Castle;
        if (y > 30) return BiomeType.Forest;
        return BiomeType.Beach;
    }
}

```

## `Assets/_Project/Scripts/Player/Combat/AttackController.cs`

```csharp
using System.Collections;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Player.Stats;

public class AttackController : MonoBehaviour
{
    public AttackDefinitionSO Definition;
    public Transform AttackPoint;
    public LayerMask TargetMask;

    public int CurrentComboStep { get; private set; }
    public bool IsInComboWindow { get; private set; }
    public bool CanChainNextAttack => IsInComboWindow && activeAttack != null && GetNextComboAttack() != null;

    PlayerActionController actions;
    PlayerInputReader input;
    PlayerFacingController facing;
    PlayerMotor motor;
    PlayerStatController stats;
    EquipmentController equipment;
    ArtifactController artifact;
    HitboxController hitbox;
    PlayerAnimationController anim;

    Coroutine routine;
    AttackDefinitionSO activeAttack;
    AttackDefinitionSO[] activeChain;

    void Awake()
    {
        actions = GetComponent<PlayerActionController>();
        input = GetComponent<PlayerInputReader>();
        facing = GetComponent<PlayerFacingController>();
        motor = GetComponent<PlayerMotor>();
        stats = GetComponent<PlayerStatController>();
        equipment = GetComponent<EquipmentController>();
        artifact = GetComponent<ArtifactController>();
        hitbox = GetComponent<HitboxController>();
        anim = GetComponent<PlayerAnimationController>();

        if (AttackPoint == null)
            AttackPoint = transform;
        if (Definition == null)
            Definition = AttackDefinitionSO.CreateRuntime("Slash", 20f, 1.4f);
        if (TargetMask == 0)
            TargetMask = GameplayLayers.EnemyMask;
    }

    public AttackDefinitionSO CurrentActiveDefinition => activeAttack != null ? activeAttack : Definition;

    public bool TryAttack()
    {
        if (actions == null)
            return false;

        if (!actions.CanEnter(PlayerActionState.Attacking))
            return false;

        AttackDefinitionSO nextToExecute;
        int nextStep;

        if (actions.State == PlayerActionState.Attacking && CanChainNextAttack)
        {
            nextToExecute = GetNextComboAttack();
            nextStep = CurrentComboStep + 1;
        }
        else
        {
            RefreshComboChainSource();
            nextToExecute = GetComboStage(0);
            nextStep = 1;
        }

        if (nextToExecute == null)
            return false;

        input?.ConsumeAttack();

        if (routine != null)
            StopCoroutine(routine);

        activeAttack = nextToExecute;
        CurrentComboStep = nextStep;
        IsInComboWindow = false;
        routine = StartCoroutine(AttackRoutine(activeAttack));
        return true;
    }

    void RefreshComboChainSource()
    {
        if (equipment != null && equipment.ActiveWeapon != null &&
            equipment.ActiveWeapon.ComboChain != null && equipment.ActiveWeapon.ComboChain.Count > 0)
        {
            activeChain = System.Linq.Enumerable.ToArray(equipment.ActiveWeapon.ComboChain);
            return;
        }

        if (equipment != null && equipment.Loadout != null && equipment.Loadout.Length > 0)
        {
            activeChain = equipment.Loadout;
            return;
        }

        activeChain = null;
    }

    AttackDefinitionSO GetComboStage(int zeroBasedIndex)
    {
        if (activeChain != null && zeroBasedIndex >= 0 && zeroBasedIndex < activeChain.Length)
            return activeChain[zeroBasedIndex];
        return zeroBasedIndex == 0 ? Definition : null;
    }

    AttackDefinitionSO GetNextComboAttack()
    {
        if (activeAttack != null && activeAttack.NextAttack != null)
            return activeAttack.NextAttack;

        return GetComboStage(CurrentComboStep);
    }

    IEnumerator AttackRoutine(AttackDefinitionSO attackDef)
    {
        actions.SetState(PlayerActionState.Attacking);

        if (facing != null)
        {
            facing.SnapToAimDirection();
            facing.SetRotationLocked(true);
        }

        if (motor != null && attackDef.ForwardLungeSpeed > 0f)
        {
            motor.ApplyImpulse(transform.forward * attackDef.ForwardLungeSpeed, attackDef.ForwardLungeDuration);
        }

        anim?.PlayAttack();

        int attackId = CombatSystem.Instance != null ? CombatSystem.Instance.NextAttackId() : 1;
        hitbox?.BeginAttack(attackId);

        float speedMult = stats != null ? Mathf.Max(0.1f, stats.FinalAttackSpeed) : 1f;
        float startupDuration = attackDef.Startup / speedMult;
        float activeDuration = attackDef.Active / speedMult;
        float recoveryDuration = attackDef.Recovery / speedMult;
        float totalDuration = Mathf.Max(0.05f, startupDuration + activeDuration + recoveryDuration);
        float comboOpenElapsed = totalDuration * Mathf.Clamp01(attackDef.ComboWindowStartNormalized);

        float elapsed = 0f;

        // 1. Startup Phase
        while (elapsed < startupDuration && actions.State == PlayerActionState.Attacking)
        {
            elapsed += Time.deltaTime;
            UpdateComboWindow(elapsed, comboOpenElapsed);
            if (TryExecuteBufferedCombo())
                yield break;
            yield return null;
        }

        // 2. Active Phase
        float activeEnd = startupDuration + activeDuration;
        while (elapsed < activeEnd && actions.State == PlayerActionState.Attacking)
        {
            ResolveHits(attackDef, attackId);
            elapsed += Time.deltaTime;
            UpdateComboWindow(elapsed, comboOpenElapsed);
            if (TryExecuteBufferedCombo())
                yield break;
            yield return null;
        }

        // 3. Recovery Phase
        while (elapsed < totalDuration && actions.State == PlayerActionState.Attacking)
        {
            elapsed += Time.deltaTime;
            UpdateComboWindow(elapsed, comboOpenElapsed);
            if (TryExecuteBufferedCombo())
                yield break;
            yield return null;
        }

        CleanupAttackState();
    }

    void UpdateComboWindow(float elapsed, float comboOpenElapsed)
    {
        if (!IsInComboWindow && elapsed >= comboOpenElapsed)
        {
            IsInComboWindow = true;
            facing?.SetRotationLocked(false);
        }
    }

    bool TryExecuteBufferedCombo()
    {
        if (CanChainNextAttack && input != null && input.HasBufferedAction(BufferedActionType.Attack))
        {
            return TryAttack();
        }
        return false;
    }

    void CleanupAttackState()
    {
        IsInComboWindow = false;
        CurrentComboStep = 0;
        activeAttack = null;
        facing?.SetRotationLocked(false);

        if (actions != null && actions.State == PlayerActionState.Attacking)
            actions.SetState(PlayerActionState.Idle);

        routine = null;
    }

    public void CancelAttack()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        IsInComboWindow = false;
        CurrentComboStep = 0;
        activeAttack = null;
        facing?.SetRotationLocked(false);
    }

    void ResolveHits(AttackDefinitionSO attackDef, int attackId)
    {
        if (hitbox == null)
            return;

        Vector3 origin = (AttackPoint != null && AttackPoint != transform)
            ? AttackPoint.position
            : transform.position + Vector3.up * 0.9f + transform.forward * attackDef.Range;

        int count = hitbox.Overlap(origin, attackDef.Radius, TargetMask, hitbox.Buffer);
        for (int i = 0; i < count; i++)
        {
            Collider col = hitbox.Buffer[i];
            if (col == null || col.transform.IsChildOf(transform))
                continue;
            if (!hitbox.TryHit(col, attackId))
                continue;

            float damage = attackDef.Damage;
            if (artifact != null)
                damage = artifact.EvaluateContextualDamage(damage, col.gameObject);

            DamageInfo info = DamageInfo.Create(damage, gameObject);
            info.AttackId = attackId;
            info.Stagger = attackDef.Stagger;

            DamageResult result = CombatSystem.Instance != null
                ? CombatSystem.Instance.ApplyDamage(col, info)
                : DamageResult.Ignored;

            if (result.Outcome == DamageOutcome.Applied || result.Outcome == DamageOutcome.Killed)
            {
                if (attackDef.HitstopDuration > 0f)
                    TimeEffectController.Play(attackDef.HitstopDuration);
                if (attackDef.CameraShakeIntensity > 0f)
                    CameraEventManager.TriggerCameraShake(attackDef.CameraShakeIntensity);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        AttackDefinitionSO def = activeAttack != null ? activeAttack : Definition;
        if (def == null)
            return;

        Vector3 origin = (AttackPoint != null && AttackPoint != transform)
            ? AttackPoint.position
            : transform.position + Vector3.up * 0.9f + transform.forward * def.Range;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin, def.Radius);
    }
}
```

## `Assets/_Project/Scripts/Player/Combat/DodgeController.cs`

```csharp
using System.Collections;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Stats;
public class DodgeController : MonoBehaviour
{
    PlayerMovementConfig config;
    PlayerMotor motor;
    PlayerInputReader input;
    PlayerFacingController facing;
    PlayerActionController actions;
    PlayerStatController stats;
    InvulnerabilityHandler invuln;
    ArtifactController artifact;
    PlayerAnimationController anim;

    float cooldown;
    Coroutine dodgeRoutine;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        input = GetComponent<PlayerInputReader>();
        facing = GetComponent<PlayerFacingController>();
        actions = GetComponent<PlayerActionController>();
        stats = GetComponent<PlayerStatController>();
        invuln = GetComponent<InvulnerabilityHandler>();
        artifact = GetComponent<ArtifactController>();
        anim = GetComponent<PlayerAnimationController>();

        if (motor != null)
            config = motor.Config;
    }

    void Start()
    {
        if (config == null && motor != null)
            config = motor.Config;
    }

    public void BindConfig(PlayerMovementConfig movementConfig)
    {
        config = movementConfig;
    }

    public bool TryDodge()
    {
        if (cooldown > 0f || motor == null)
            return false;

        if (actions != null && !actions.CanEnter(PlayerActionState.Dodging))
            return false;

        Vector3 dir = facing != null && input != null && input.Move.sqrMagnitude > 0.01f
            ? facing.GetCameraRelativeMove(input.Move)
            : transform.forward;

        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dir.Normalize();

        float duration = config != null ? config.DodgeDuration : 0.22f;
        float distance = config != null ? config.DodgeDistance : 5f;
        float iframe = config != null ? config.DodgeIFrame : 0.18f;
        float baseCooldown = config != null ? config.DodgeCooldown : 0.45f;
        float recoveryMult = stats != null ? Mathf.Max(0.25f, stats.FinalDodgeRecoveryMultiplier) : 1f;

        if (dodgeRoutine != null)
            StopCoroutine(dodgeRoutine);

        actions?.SetState(PlayerActionState.Dodging);
        facing?.FaceDirection(dir, instant: true);
        motor.AddDash(dir * distance, duration);
        invuln?.Activate(iframe);
        artifact?.NotifyDodgeSuccess();
        anim?.PlayDodge();

        cooldown = baseCooldown / recoveryMult;
        dodgeRoutine = StartCoroutine(DodgeRoutine(duration));
        return true;
    }

    IEnumerator DodgeRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        if (actions != null && actions.State == PlayerActionState.Dodging)
            actions.SetState(PlayerActionState.Idle);

        dodgeRoutine = null;
    }

    void Update()
    {
        if (cooldown > 0f)
            cooldown -= Time.deltaTime;
    }
}
```

## `Assets/_Project/Scripts/Player/Combat/ParryController.cs`

```csharp
// ParryController.cs
using System.Collections;
using UnityEngine;
using TheLastSasak.Player.Stats;
public class ParryController : MonoBehaviour
{
    public float ActiveDuration = 0.2f;
    public float Recovery = 0.15f;
    public float BaseParryStagger = 15f;

    PlayerActionController actions;
    PlayerFacingController facing;
    PlayerStatController stats;
    ParryWindow window;
    PlayerAnimationController anim;
    Coroutine parryRoutine;

    void Awake()
    {
        actions = GetComponent<PlayerActionController>();
        facing = GetComponent<PlayerFacingController>();
        stats = GetComponent<PlayerStatController>();
        window = GetComponent<ParryWindow>();
        anim = GetComponent<PlayerAnimationController>();

        if (window != null)
            window.Duration = ActiveDuration;
    }

    public bool TryParry()
    {
        if (actions == null || !actions.CanEnter(PlayerActionState.Parrying))
            return false;

        if (parryRoutine != null)
            StopCoroutine(parryRoutine);

        float windowBonus = stats != null ? stats.FinalParryWindowBonus : 0f;
        float effectiveWindow = Mathf.Max(0.06f, ActiveDuration + windowBonus);

        if (window != null)
        {
            window.Duration = effectiveWindow;
            window.Open();
        }

        facing?.SnapToAimDirection();
        actions.SetState(PlayerActionState.Parrying);
        anim?.PlayParry();

        parryRoutine = StartCoroutine(ParryRoutine(effectiveWindow, Recovery));
        return true;
    }

    /// <summary>
    /// Dipanggil saat Perfect Parry berhasil: memotong recovery agar Player bisa langsung Counter-Attack.
    /// </summary>
    public void OnParrySuccess(GameObject instigator)
    {
        if (parryRoutine != null)
        {
            StopCoroutine(parryRoutine);
            parryRoutine = null;
        }

        window?.Close();
        anim?.PlayParrySuccess();

        if (instigator != null && BaseParryStagger > 0f)
        {
            StaggerComponent stagger = instigator.GetComponentInParent<StaggerComponent>();
            stagger?.Add(BaseParryStagger, true);
        }

        if (actions != null && actions.State == PlayerActionState.Parrying)
            actions.SetState(PlayerActionState.Idle);
    }

    IEnumerator ParryRoutine(float activeTime, float recoveryTime)
    {
        yield return new WaitForSeconds(activeTime);
        window?.Close();

        // Whiff recovery: berlaku penuh jika tidak ada serangan yang berhasil di-parry
        yield return new WaitForSeconds(recoveryTime);

        if (actions != null && actions.State == PlayerActionState.Parrying)
            actions.SetState(PlayerActionState.Idle);

        parryRoutine = null;
    }
}
```

## `Assets/_Project/Scripts/Player/Combat/PlayerActionController.cs`

```csharp
// PlayerActionController.cs
using UnityEngine;

public enum PlayerActionState
{
    Idle,
    Attacking,
    Parrying,
    Dodging,
    Dead
}

public class PlayerActionController : MonoBehaviour
{
    public PlayerActionState State { get; private set; } = PlayerActionState.Idle;

    PlayerInputReader input;
    DodgeController dodge;
    AttackController attack;
    ParryController parry;
    PlayerMotor motor;
    Health health;

    void Awake()
    {
        input = GetComponent<PlayerInputReader>();
        dodge = GetComponent<DodgeController>();
        attack = GetComponent<AttackController>();
        parry = GetComponent<ParryController>();
        motor = GetComponent<PlayerMotor>();
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        if (health != null)
            health.OnDied += HandleDeath;
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDied -= HandleDeath;
    }

    void Update()
    {
        if (State == PlayerActionState.Dead || input == null)
            return;

        if ((input.DodgePressed || input.HasBufferedAction(BufferedActionType.Dodge)) && CanEnter(PlayerActionState.Dodging))
        {
            if (dodge != null && dodge.TryDodge())
            {
                input.ConsumeDodge();
                return;
            }
        }

        if ((input.ParryPressed || input.HasBufferedAction(BufferedActionType.Parry)) && CanEnter(PlayerActionState.Parrying))
        {
            if (parry != null && parry.TryParry())
            {
                input.ConsumeParry();
                return;
            }
        }

        if ((input.AttackPressed || input.HasBufferedAction(BufferedActionType.Attack)) && CanEnter(PlayerActionState.Attacking))
        {
            attack?.TryAttack();
        }
    }

    public bool CanEnter(PlayerActionState next)
    {
        if (State == PlayerActionState.Dead)
            return false;

        if (State == PlayerActionState.Idle)
            return true;

        if (State == PlayerActionState.Attacking)
        {
            AttackDefinitionSO def = attack != null ? attack.CurrentActiveDefinition : null;

            if (next == PlayerActionState.Attacking)
                return attack != null && attack.CanChainNextAttack;

            if (next == PlayerActionState.Dodging)
                return def == null || def.CanCancelToDodge;

            if (next == PlayerActionState.Parrying)
                return def == null || def.CanCancelToParry;

            return false;
        }

        return false;
    }

    public bool CanSwitchWeapon()
    {
        if (State == PlayerActionState.Dead || State == PlayerActionState.Dodging || State == PlayerActionState.Parrying)
            return false;

        if (State == PlayerActionState.Attacking)
            return attack != null && attack.IsInComboWindow;

        return true;
    }

    public void SetState(PlayerActionState state)
    {
        if (State == PlayerActionState.Attacking && state != PlayerActionState.Attacking)
        {
            attack?.CancelAttack();
        }

        State = state;
        if (motor != null)
            motor.CanMove = state == PlayerActionState.Idle || state == PlayerActionState.Attacking || state == PlayerActionState.Parrying;
        if (input != null)
            input.Enabled = state != PlayerActionState.Dead;
    }

    void HandleDeath()
    {
        input?.ClearBuffer();
        SetState(PlayerActionState.Dead);
        GetComponent<PlayerAnimationController>()?.PlayDead();
    }
}
```

## `Assets/_Project/Scripts/Player/Health/InvulnerabilityHandler.cs`

```csharp
using UnityEngine;

public class InvulnerabilityHandler : MonoBehaviour
{
    public bool IsInvulnerable { get; private set; }

    float remaining;

    public void Activate(float duration)
    {
        remaining = Mathf.Max(remaining, duration);
        IsInvulnerable = remaining > 0f;
        enabled = true;
    }

    public void Clear()
    {
        remaining = 0f;
        IsInvulnerable = false;
    }

    void Update()
    {
        if (!IsInvulnerable)
            return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
            Clear();
    }
}

```

## `Assets/_Project/Scripts/Player/Health/PlayerDeathHandler.cs`

```csharp
using UnityEngine;

public class PlayerDeathHandler : MonoBehaviour
{
    Health health;
    bool raised;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        if (health != null)
            health.OnDied += Handle;
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDied -= Handle;
    }

    void Handle()
    {
        if (raised)
            return;
        raised = true;
        GameEvents.RaisePlayerDied();
    }
}

```

## `Assets/_Project/Scripts/Player/Input/PlayerInputReader.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

public enum BufferedActionType
{
    None,
    Attack,
    Parry,
    Dodge
}

public class PlayerInputReader : MonoBehaviour
{
    [Header("Input Buffer Settings")]
    [SerializeField] float bufferDuration = 0.16f;

    public Vector2 Move { get; private set; }
    public Vector2 AimScreenPosition { get; private set; }
    public Vector2 AimStick { get; private set; }
    public bool UsingGamepadAim { get; private set; }

    public bool AttackPressed { get; private set; }
    public bool ParryPressed { get; private set; }
    public bool DodgePressed { get; private set; }
    public bool InteractPressed { get; private set; }
    public int WeaponSlotPressed { get; private set; } = -1;
    public bool Enabled = true;

    public BufferedActionType BufferedAction { get; private set; } = BufferedActionType.None;
    float bufferExpireTime;

    InputActionMap gameplay;
    InputAction moveAction;
    InputAction aimStickAction;
    InputAction mousePosAction;
    InputAction attackAction;
    InputAction parryAction;
    InputAction dodgeAction;
    InputAction interactAction;
    InputAction weapon1Action;
    InputAction weapon2Action;

    void Awake()
    {
        gameplay = new InputActionMap("Gameplay");

        moveAction = gameplay.AddAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        aimStickAction = gameplay.AddAction("AimStick", InputActionType.Value);
        aimStickAction.AddBinding("<Gamepad>/rightStick");

        mousePosAction = gameplay.AddAction("MousePosition", InputActionType.Value);
        mousePosAction.AddBinding("<Mouse>/position");

        attackAction = gameplay.AddAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Mouse>/leftButton");
        attackAction.AddBinding("<Keyboard>/j");
        attackAction.AddBinding("<Gamepad>/buttonWest");

        parryAction = gameplay.AddAction("Parry", InputActionType.Button);
        parryAction.AddBinding("<Mouse>/rightButton");
        parryAction.AddBinding("<Keyboard>/k");
        parryAction.AddBinding("<Gamepad>/buttonNorth");

        dodgeAction = gameplay.AddAction("Dodge", InputActionType.Button);
        dodgeAction.AddBinding("<Keyboard>/space");
        dodgeAction.AddBinding("<Keyboard>/leftShift");
        dodgeAction.AddBinding("<Gamepad>/buttonEast");
        dodgeAction.AddBinding("<Gamepad>/rightShoulder");

        interactAction = gameplay.AddAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");

        weapon1Action = gameplay.AddAction("Weapon1", InputActionType.Button);
        weapon1Action.AddBinding("<Keyboard>/1");
        weapon1Action.AddBinding("<Gamepad>/dpad/left");

        weapon2Action = gameplay.AddAction("Weapon2", InputActionType.Button);
        weapon2Action.AddBinding("<Keyboard>/2");
        weapon2Action.AddBinding("<Gamepad>/dpad/right");
    }

    void OnEnable() => gameplay?.Enable();
    void OnDisable() => gameplay?.Disable();
    void OnDestroy() => gameplay?.Dispose();

    void Update()
    {
        AttackPressed = false;
        ParryPressed = false;
        DodgePressed = false;
        InteractPressed = false;
        WeaponSlotPressed = -1;

        if (!Enabled || gameplay == null)
        {
            Move = Vector2.zero;
            AimStick = Vector2.zero;
            ClearBuffer();
            return;
        }

        Vector2 value = moveAction.ReadValue<Vector2>();
        Move = value.sqrMagnitude > 1f ? value.normalized : value;

        Vector2 stick = aimStickAction.ReadValue<Vector2>();
        AimStick = stick;
        if (stick.sqrMagnitude > 0.04f)
            UsingGamepadAim = true;
        else if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.1f)
            UsingGamepadAim = false;

        AimScreenPosition = mousePosAction.ReadValue<Vector2>();

        AttackPressed = attackAction.WasPressedThisFrame();
        ParryPressed = parryAction.WasPressedThisFrame();
        DodgePressed = dodgeAction.WasPressedThisFrame();
        InteractPressed = interactAction.WasPressedThisFrame();

        if (weapon1Action.WasPressedThisFrame())
            WeaponSlotPressed = 0;
        else if (weapon2Action.WasPressedThisFrame())
            WeaponSlotPressed = 1;

        if (DodgePressed)
            BufferAction(BufferedActionType.Dodge);
        else if (ParryPressed)
            BufferAction(BufferedActionType.Parry);
        else if (AttackPressed)
            BufferAction(BufferedActionType.Attack);

        if (BufferedAction != BufferedActionType.None && Time.time > bufferExpireTime)
            ClearBuffer();
    }

    public void BufferAction(BufferedActionType action)
    {
        if (action == BufferedActionType.None)
            return;
        BufferedAction = action;
        bufferExpireTime = Time.time + bufferDuration;
    }

    public bool HasBufferedAction(BufferedActionType action)
    {
        return BufferedAction == action && Time.time <= bufferExpireTime;
    }

    public bool TryConsumeBufferedAction(BufferedActionType action)
    {
        if (!HasBufferedAction(action))
            return false;
        ClearBuffer();
        return true;
    }

    public void ClearBuffer()
    {
        BufferedAction = BufferedActionType.None;
        bufferExpireTime = 0f;
    }

    public void ConsumeAttack()
    {
        AttackPressed = false;
        if (BufferedAction == BufferedActionType.Attack)
            ClearBuffer();
    }

    public void ConsumeParry()
    {
        ParryPressed = false;
        if (BufferedAction == BufferedActionType.Parry)
            ClearBuffer();
    }

    public void ConsumeDodge()
    {
        DodgePressed = false;
        if (BufferedAction == BufferedActionType.Dodge)
            ClearBuffer();
    }
}
```

## `Assets/_Project/Scripts/Player/Movement/PlayerFacingController.cs`

```csharp
using UnityEngine;

public class PlayerFacingController : MonoBehaviour
{
    public PlayerMovementConfig Config;

    PlayerInputReader input;
    PlayerActionController actions;
    Camera mainCam;
    float turnVelocity;
    bool rotationLocked;
    Vector3 lastValidAimDir;

    public Vector3 LastValidAimDirection => lastValidAimDir.sqrMagnitude > 0.01f ? lastValidAimDir : transform.forward;

    void Awake()
    {
        input = GetComponent<PlayerInputReader>();
        actions = GetComponent<PlayerActionController>();
        lastValidAimDir = transform.forward;
        CacheCamera();
    }

    void CacheCamera()
    {
        if (mainCam == null)
            mainCam = Camera.main;
    }

    public void SetRotationLocked(bool locked)
    {
        rotationLocked = locked;
    }

    public Vector3 GetCameraRelativeMove(Vector2 inputMove)
    {
        CacheCamera();
        Transform camTransform = mainCam != null ? mainCam.transform : null;
        Vector3 camForward = camTransform != null ? camTransform.forward : Vector3.forward;
        Vector3 camRight = camTransform != null ? camTransform.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();
        Vector3 dir = camForward * inputMove.y + camRight * inputMove.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }

    public Vector3 GetAimDirection()
    {
        if (input == null)
            return LastValidAimDirection;

        if (input.UsingGamepadAim)
        {
            if (input.AimStick.sqrMagnitude > 0.04f)
            {
                Vector3 stickDir = GetCameraRelativeMove(input.AimStick).normalized;
                if (stickDir.sqrMagnitude > 0.01f)
                {
                    lastValidAimDir = stickDir;
                    return stickDir;
                }
            }
        }
        else
        {
            CacheCamera();
            if (mainCam != null)
            {
                Ray ray = mainCam.ScreenPointToRay(input.AimScreenPosition);
                Plane groundPlane = new Plane(Vector3.up, transform.position + Vector3.up * 0.8f);
                if (groundPlane.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    Vector3 toCursor = hitPoint - transform.position;
                    toCursor.y = 0f;
                    if (toCursor.sqrMagnitude > 0.04f)
                    {
                        lastValidAimDir = toCursor.normalized;
                        return lastValidAimDir;
                    }
                }
            }
        }

        if (input.Move.sqrMagnitude > 0.01f)
        {
            Vector3 moveDir = GetCameraRelativeMove(input.Move).normalized;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                lastValidAimDir = moveDir;
                return moveDir;
            }
        }

        return LastValidAimDirection;
    }

    public void SnapToAimDirection()
    {
        Vector3 aimDir = GetAimDirection();
        if (aimDir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
        }
    }

    public void FaceDirection(Vector3 worldDir, bool instant = false)
    {
        worldDir.y = 0f;
        if (worldDir.sqrMagnitude < 0.01f)
            return;

        worldDir.Normalize();
        lastValidAimDir = worldDir;

        if (instant)
        {
            transform.rotation = Quaternion.LookRotation(worldDir, Vector3.up);
            return;
        }

        float target = Mathf.Atan2(worldDir.x, worldDir.z) * Mathf.Rad2Deg;
        float smooth = Config != null ? Config.TurnSmoothTime : 0.08f;
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, target, ref turnVelocity, smooth);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    void Update()
    {
        if (rotationLocked || input == null)
            return;

        if (actions != null && actions.State == PlayerActionState.Dead)
            return;

        if (input.Move.sqrMagnitude < 0.01f)
            return;

        Vector3 dir = GetCameraRelativeMove(input.Move);
        FaceDirection(dir, instant: false);
    }
}
```

## `Assets/_Project/Scripts/Player/Movement/PlayerMotor.cs`

```csharp
using UnityEngine;
using TheLastSasak.Player.Stats;
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    public PlayerMovementConfig Config;
    public bool CanMove = true;

    CharacterController controller;
    PlayerInputReader input;
    PlayerFacingController facing;
    PlayerActionController actions;
    PlayerStatController stats;

    float velocityY;
    Vector3 dashVelocity;
    float dashTime;
    Vector3 impulseVelocity;
    float impulseTime;

    public bool IsGrounded => controller != null && controller.isGrounded;
    public Vector3 PlanarVelocity { get; private set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<PlayerInputReader>();
        facing = GetComponent<PlayerFacingController>();
        actions = GetComponent<PlayerActionController>();
        stats = GetComponent<PlayerStatController>();

        if (Config == null)
            Config = PlayerMovementConfig.CreateRuntime();
        ApplyControllerSettings();
    }

    public void ApplyControllerSettings()
    {
        if (controller == null || Config == null)
            return;

        controller.stepOffset = Config.StepOffset;
        controller.slopeLimit = Config.SlopeLimit;
        controller.minMoveDistance = 0f;
    }

    public void AddDash(Vector3 worldDelta, float duration)
    {
        duration = Mathf.Max(0.05f, duration);
        dashVelocity = worldDelta / duration;
        dashTime = duration;
    }

    public void ApplyImpulse(Vector3 worldVelocity, float duration)
    {
        duration = Mathf.Max(0.02f, duration);
        impulseVelocity = worldVelocity;
        impulseTime = duration;
    }

    void Update()
    {
        if (controller == null)
            return;

        Vector3 motion = Vector3.zero;

        if (dashTime > 0f)
        {
            motion += dashVelocity * Time.deltaTime;
            dashTime -= Time.deltaTime;
            if (dashTime <= 0f)
                dashVelocity = Vector3.zero;
        }
        else
        {
            if (impulseTime > 0f)
            {
                motion += impulseVelocity * Time.deltaTime;
                impulseTime -= Time.deltaTime;
                if (impulseTime <= 0f)
                    impulseVelocity = Vector3.zero;
            }

            if (CanMove && input != null && input.Move.sqrMagnitude > 0.01f)
            {
                Vector3 move = facing != null
                    ? facing.GetCameraRelativeMove(input.Move)
                    : new Vector3(input.Move.x, 0f, input.Move.y);

                float baseSpeed = stats != null ? stats.FinalMoveSpeed : (Config != null ? Config.MoveSpeed : 8f);
                float stateMultiplier = GetActionSpeedMultiplier();

                PlanarVelocity = move * (baseSpeed * stateMultiplier);
                motion += PlanarVelocity * Time.deltaTime;
                TryAutoJump(move);
            }
            else
            {
                PlanarVelocity = Vector3.zero;
            }
        }

        float gravity = Config != null ? Config.Gravity : -20f;
        if (controller.isGrounded && velocityY < 0f)
            velocityY = -2f;
        velocityY += gravity * Time.deltaTime;
        motion += Vector3.up * velocityY * Time.deltaTime;

        controller.Move(motion);
    }

    float GetActionSpeedMultiplier()
    {
        if (actions == null || Config == null)
            return 1f;

        switch (actions.State)
        {
            case PlayerActionState.Attacking:
                return Config.AttackMoveSpeedMultiplier;
            case PlayerActionState.Parrying:
                return Config.ParryMoveSpeedMultiplier;
            default:
                return 1f;
        }
    }

    void TryAutoJump(Vector3 moveDir)
    {
        if (Config == null || !controller.isGrounded)
            return;

        Vector3 origin = transform.position + Vector3.up * 0.2f;
        int mask = GameplayLayers.Mask(GameplayLayers.Environment);
        if (mask == 0)
            mask = Physics.DefaultRaycastLayers;
        if (!Physics.Raycast(origin, moveDir, out RaycastHit hit, 0.7f, mask))
            return;

        float height = hit.collider.bounds.max.y - transform.position.y;
        if (height > controller.stepOffset && height <= Config.AutoJumpHeight)
            velocityY = Mathf.Sqrt(height * -2f * Config.Gravity);
    }
}
```

## `Assets/_Project/Scripts/Player/PlayerAnimationController.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Player.Stats;
public class PlayerAnimationController : MonoBehaviour
{
    Animator animator;
    PlayerMotor motor;
    AttackController attack;
    PlayerStatController stats;
    Health health;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int MoveXHash = Animator.StringToHash("MoveX");
    static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");
    static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
    static readonly int AttackHash = Animator.StringToHash("Attack");
    static readonly int DodgeHash = Animator.StringToHash("Dodge");
    static readonly int ParryHash = Animator.StringToHash("Parry");
    static readonly int ParrySuccessHash = Animator.StringToHash("ParrySuccess");
    static readonly int HitHash = Animator.StringToHash("Hit");
    static readonly int DeadHash = Animator.StringToHash("Dead");

    readonly HashSet<int> validParameters = new HashSet<int>();
    float lastKnownHealth = -1f;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        motor = GetComponent<PlayerMotor>();
        attack = GetComponent<AttackController>();
        stats = GetComponent<PlayerStatController>();
        health = GetComponent<Health>();

        CacheAnimatorParameters();
    }

    void OnEnable()
    {
        if (health != null)
        {
            lastKnownHealth = health.CurrentHealth;
            health.OnHealthChanged += HandleHealthChanged;
        }
    }

    void OnDisable()
    {
        if (health != null)
            health.OnHealthChanged -= HandleHealthChanged;
    }

    public void RefreshAnimatorReference()
    {
        animator = GetComponentInChildren<Animator>();
        CacheAnimatorParameters();
    }

    void CacheAnimatorParameters()
    {
        validParameters.Clear();
        if (animator == null)
            return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            validParameters.Add(param.nameHash);
        }
    }

    void Update()
    {
        if (animator == null || motor == null)
            return;

        Vector3 vel = motor.PlanarVelocity;
        SetFloat(SpeedHash, vel.magnitude, 0.06f);

        Vector3 localVel = transform.InverseTransformDirection(vel);
        float maxSpeed = stats != null && stats.FinalMoveSpeed > 0.1f ? stats.FinalMoveSpeed : 8f;
        SetFloat(MoveXHash, Mathf.Clamp(localVel.x / maxSpeed, -1f, 1f), 0.08f);
        SetFloat(MoveZHash, Mathf.Clamp(localVel.z / maxSpeed, -1f, 1f), 0.08f);
    }

    public void PlayAttack()
    {
        int step = attack != null ? Mathf.Max(1, attack.CurrentComboStep) : 1;
        float atkSpeed = stats != null ? Mathf.Max(0.1f, stats.FinalAttackSpeed) : 1f;

        SetInt(AttackIndexHash, step);
        SetFloat(AttackSpeedHash, atkSpeed);
        SetTrigger(AttackHash);
    }

    public void PlayDodge() => SetTrigger(DodgeHash);
    public void PlayParry() => SetTrigger(ParryHash);
    public void PlayParrySuccess() => SetTrigger(ParrySuccessHash);
    public void PlayHit() => SetTrigger(HitHash);
    public void PlayDead() => SetBool(DeadHash, true);

    void HandleHealthChanged(float current, float max)
    {
        if (lastKnownHealth > 0f && current < lastKnownHealth && current > 0f)
        {
            PlayHit();
        }
        lastKnownHealth = current;
    }

    void SetTrigger(int hash)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetTrigger(hash);
    }

    void SetBool(int hash, bool value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetBool(hash, value);
    }

    void SetInt(int hash, int value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetInteger(hash, value);
    }

    void SetFloat(int hash, float value)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetFloat(hash, value);
    }

    void SetFloat(int hash, float value, float dampTime)
    {
        if (animator != null && validParameters.Contains(hash))
            animator.SetFloat(hash, value, dampTime, Time.deltaTime);
    }
}
```

## `Assets/_Project/Scripts/Player/PlayerAttack.cs`

```csharp
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    AttackController attack;

    void Awake()
    {
        attack = GetComponent<AttackController>();
    }

    void Update()
    {
        if (attack != null)
            return;

        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            Debug.Log("PlayerAttack legacy: tambahkan AttackController untuk combat baru.");
        }
    }
}

```

## `Assets/_Project/Scripts/Player/PlayerInteract.cs`

```csharp
using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public float Range = 2.2f;
    PlayerInputReader input;

    void Awake() => input = GetComponent<PlayerInputReader>();

    void Update()
    {
        if (input == null || !input.InteractPressed)
            return;

        Collider[] hits = Physics.OverlapSphere(transform.position, Range);
        Interactable closest = null;
        float best = Range;
        for (int i = 0; i < hits.Length; i++)
        {
            Interactable interactable = hits[i].GetComponentInParent<Interactable>();
            if (interactable == null)
                continue;
            float d = Vector3.Distance(transform.position, interactable.transform.position);
            if (d < best)
            {
                best = d;
                closest = interactable;
            }
        }

        closest?.Interact();
    }

    // Legacy Collectible auto-grant (+2 souls / +10 exp) removed.
    // Collectibles with LootPickup are handled by LootCollector via OnTriggerEnter
    // and/or ILootInteractable when using Interact input.
}
```

## `Assets/_Project/Scripts/Player/PlayerMovement.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float turnSmoothTime = 0.1f;

    [Header("Gravity")]
    public float gravity = -9.81f;

    // TAMBAHAN: State untuk mengunci pergerakan saat cutscene berjalan
    [Header("State")]
    public bool canMove = true;

    private float velocityY;
    private CharacterController controller;
    private Transform camTransform;
    private float turnSmoothVelocity;
    private PlayerMotor motor;

    private void Start()
    {
        motor = GetComponent<PlayerMotor>();
        controller = GetComponent<CharacterController>();

        // Ambil referensi kamera utama
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
        else
        {
            Debug.LogError(
                "Main Camera tidak ditemukan! Pastikan kamera memiliki tag 'MainCamera'."
            );
        }
    }

    // TAMBAHAN: Method ini akan dipanggil oleh SequenceManager nanti
    public void SetMovementState(bool state)
    {
        canMove = state;
    }

    private void Update()
    {
        if (motor != null)
            return;

        // TAMBAHAN: Cek canMove sebelum mengeksekusi pergerakan WASD
        if (canMove)
        {
            MovePlayer();
        }

        // Gravitasi selalu dipanggil setiap frame, meskipun canMove = false
        ApplyGravity();
    }

    private void MovePlayer()
    {
        // =========================================
        // 1. INPUT WASD - INPUT SYSTEM BARU
        // =========================================

        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed)
                horizontal = -1f;

            if (Keyboard.current.dKey.isPressed)
                horizontal = 1f;

            if (Keyboard.current.sKey.isPressed)
                vertical = -1f;

            if (Keyboard.current.wKey.isPressed)
                vertical = 1f;
        }

        // =========================================
        // 2. ARAH GERAK
        // =========================================

        Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;

        if (direction.magnitude >= 0.1f && camTransform != null)
        {
            // =========================================
            // 3. HITUNG ROTASI BERDASARKAN KAMERA
            // =========================================

            float targetAngle =
                Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg
                + camTransform.eulerAngles.y;

            // =========================================
            // 4. ROTASI PLAYER SMOOTH
            // =========================================

            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetAngle,
                ref turnSmoothVelocity,
                turnSmoothTime
            );

            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            // =========================================
            // 5. GERAK PLAYER
            // =========================================

            Vector3 moveDir =
                Quaternion.Euler(0f, targetAngle, 0f)
                * Vector3.forward;

            controller.Move(
                moveDir.normalized
                * moveSpeed
                * Time.deltaTime
            );
        }
    }

    // TAMBAHAN: Pisahkan blok gravitasi ke method tersendiri agar lebih rapi
    private void ApplyGravity()
    {
        // =========================================
        // 6. GRAVITASI
        // =========================================

        if (controller.isGrounded && velocityY < 0)
        {
            velocityY = -2f;
        }

        velocityY += gravity * Time.deltaTime;

        controller.Move(
            new Vector3(0f, velocityY, 0f)
            * Time.deltaTime
        );
    }
}
```

## `Assets/_Project/Scripts/Systems/CameraEventManager.cs`

```csharp
using System;
using UnityEngine;

public static class CameraEventManager
{
    public static event Action<string> OnSwitchCamera;
    public static event Action<float> OnCameraShake;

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

    public static void TriggerCameraShake(float force)
    {
        if (force > 0f)
            OnCameraShake?.Invoke(force);
    }

    public static void ClearAll()
    {
        OnSwitchCamera = null;
        OnCameraShake = null;
    }
}
```

## `Assets/_Project/Scripts/Systems/CameraManager.cs`

```csharp
// CameraManager.cs
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine; // <-- Update namespace di sini

[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraManager : MonoBehaviour
{
    [System.Serializable]
    public struct VCamData
    {
        public string id; 
        public CinemachineCamera vcam; // <-- Update nama class di sini
    }

    [Header("Virtual Cameras")]
    public List<VCamData> virtualCameras;

    private CinemachineImpulseSource impulseSource;

    private void Awake()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    private void OnEnable()
    {
        CameraEventManager.OnSwitchCamera += SwitchCamera;
        CameraEventManager.OnCameraShake += ShakeCamera;
    }

    private void OnDisable()
    {
        CameraEventManager.OnSwitchCamera -= SwitchCamera;
        CameraEventManager.OnCameraShake -= ShakeCamera;
    }

    private void SwitchCamera(string targetID)
    {
        foreach (var data in virtualCameras)
        {
            // Cinemachine otomatis melakukan blending/transisi ke kamera dengan Priority tertinggi
            data.vcam.Priority = (data.id == targetID) ? 10 : 0;
        }
    }

    private void ShakeCamera(float force)
    {
        if (impulseSource != null)
        {
            impulseSource.GenerateImpulseWithForce(force);
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Pooling/EnemyPool.cs`

```csharp
using UnityEngine;

public class EnemyPool : MonoBehaviour
{
    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        return ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Get(prefab, position, rotation)
            : Instantiate(prefab, position, rotation);
    }

    public void Release(GameObject instance)
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Release(instance);
        else if (instance != null)
            instance.SetActive(false);
    }
}

```

## `Assets/_Project/Scripts/Systems/Pooling/IPoolable.cs`

```csharp
public interface IPoolable
{
    void OnRentFromPool(PoolLeaseId leaseId);
    void OnReturnToPool();
}
```

## `Assets/_Project/Scripts/Systems/Pooling/ObjectPoolManager.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;

[Serializable]
public struct PoolMetricSnapshot
{
    public string PrefabName;
    public int TotalCreated;
    public int ActiveRented;
    public int InactiveAvailable;
}

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    [Header("Optional Prewarm Catalog")]
    [SerializeField] private PoolCatalogSO poolCatalog;
    [SerializeField] private Transform poolRootContainer;

    private class PoolWrap
    {
        public GameObject Prefab;
        public ObjectPool<GameObject> Pool;
        public int TotalCreated;
        public int ActiveRented;
    }

    private readonly Dictionary<GameObject, PoolWrap> _pools = new Dictionary<GameObject, PoolWrap>();
    private readonly Dictionary<GameObject, PoolWrap> _instanceToPool = new Dictionary<GameObject, PoolWrap>();
    private int _leaseCounter;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (poolRootContainer == null)
        {
            GameObject root = new GameObject("PooledInstances");
            root.transform.SetParent(transform);
            poolRootContainer = root.transform;
        }
    }

    private void Start()
    {
        PrewarmFromCatalog();
    }

    public void PrewarmFromCatalog()
    {
        if (poolCatalog == null || poolCatalog.Entries == null)
            return;

        IReadOnlyList<PoolCatalogSO.PoolEntry> entries = poolCatalog.Entries;
        for (int i = 0; i < entries.Count; i++)
        {
            PoolCatalogSO.PoolEntry entry = entries[i];
            if (entry.Prefab == null)
                continue;

            GetOrCreatePool(entry.Prefab, entry.DefaultCapacity, entry.MaxSize);
            if (entry.PrewarmCount > 0)
            {
                Prewarm(entry.Prefab, entry.PrewarmCount);
            }
        }
    }

    public void Prewarm(GameObject prefab, int targetCount)
    {
        if (prefab == null || targetCount <= 0)
            return;

        PoolWrap wrap = GetOrCreatePool(prefab, Mathf.Max(8, targetCount), Mathf.Max(64, targetCount * 2));
        int toCreate = targetCount - wrap.TotalCreated;
        if (toCreate <= 0)
            return;

        List<GameObject> temp = new List<GameObject>(toCreate);
        for (int i = 0; i < toCreate; i++)
        {
            temp.Add(wrap.Pool.Get());
        }

        for (int i = 0; i < temp.Count; i++)
        {
            wrap.Pool.Release(temp[i]);
        }
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
            return null;

        PoolWrap wrap = GetOrCreatePool(prefab, 8, 64);
        GameObject instance = wrap.Pool.Get();

        // 1. Posisikan & sinkronkan fisika/NavMesh SEBELUM objek diaktifkan
        instance.transform.SetPositionAndRotation(position, rotation);
        ResetComponentsBeforeActivate(instance);
        SyncNavigationAndPhysics(instance, position);

        // 2. Berikan LeaseId baru & picu IPoolable.OnRentFromPool
        _leaseCounter++;
        PoolLeaseId leaseId = new PoolLeaseId(_leaseCounter);

        PooledObject pooledMeta = instance.GetComponent<PooledObject>();
        if (pooledMeta != null)
            pooledMeta.MarkRented(leaseId);

        _instanceToPool[instance] = wrap;
        wrap.ActiveRented++;

        // 3. Aktifkan GameObject setelah seluruh posisi & state siap
        instance.SetActive(true);
        return instance;
    }

    public void Release(GameObject instance)
    {
        if (instance == null)
            return;

        PooledObject pooledMeta = instance.GetComponent<PooledObject>();
        if (pooledMeta != null && !pooledMeta.IsRented)
        {
            // Mencegah double-release yang menyebabkan exception pada Unity ObjectPool
            return;
        }

        if (_instanceToPool.TryGetValue(instance, out PoolWrap wrap))
        {
            if (pooledMeta != null)
                pooledMeta.MarkReturned();

            wrap.ActiveRented = Mathf.Max(0, wrap.ActiveRented - 1);
            wrap.Pool.Release(instance);
            return;
        }

        if (pooledMeta != null)
            pooledMeta.MarkReturned();

        instance.SetActive(false);
    }

    public List<PoolMetricSnapshot> GetPoolMetrics()
    {
        List<PoolMetricSnapshot> snapshots = new List<PoolMetricSnapshot>(_pools.Count);
        foreach (KeyValuePair<GameObject, PoolWrap> kvp in _pools)
        {
            PoolWrap wrap = kvp.Value;
            snapshots.Add(new PoolMetricSnapshot
            {
                PrefabName = wrap.Prefab != null ? wrap.Prefab.name : "NullPrefab",
                TotalCreated = wrap.TotalCreated,
                ActiveRented = wrap.ActiveRented,
                InactiveAvailable = wrap.Pool.CountInactive
            });
        }
        return snapshots;
    }

    private PoolWrap GetOrCreatePool(GameObject prefab, int defaultCapacity, int maxSize)
    {
        if (_pools.TryGetValue(prefab, out PoolWrap existing))
            return existing;

        PoolWrap wrap = new PoolWrap { Prefab = prefab };
        wrap.Pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                GameObject go = Instantiate(prefab, poolRootContainer);
                go.SetActive(false);

                PooledObject meta = go.GetComponent<PooledObject>();
                if (meta == null)
                    meta = go.AddComponent<PooledObject>();
                meta.BindPrefab(prefab);

                wrap.TotalCreated++;
                return go;
            },
            actionOnGet: null, // Aktivasi dilakukan secara deterministik di Get() setelah posisi & warp selesai
            actionOnRelease: go =>
            {
                if (go == null)
                    return;

                DisableNavigationBeforeRelease(go);
                go.SetActive(false);
                if (poolRootContainer != null)
                    go.transform.SetParent(poolRootContainer);
            },
            actionOnDestroy: go =>
            {
                if (go != null)
                {
                    _instanceToPool.Remove(go);
                    Destroy(go);
                }
            },
            collectionCheck: true,
            defaultCapacity: Mathf.Max(1, defaultCapacity),
            maxSize: Mathf.Max(1, maxSize));

        _pools.Add(prefab, wrap);
        return wrap;
    }

    private static void ResetComponentsBeforeActivate(GameObject go)
    {
        Health health = go.GetComponent<Health>();
        health?.ResetHealth();

        InvulnerabilityHandler invuln = go.GetComponent<InvulnerabilityHandler>();
        invuln?.Clear();

        EnemyBrain brain = go.GetComponent<EnemyBrain>();
        brain?.ResetBrain();

        Projectile projectile = go.GetComponent<Projectile>();
        if (projectile != null)
            projectile.Owner = null;

        go.GetComponent<StaggerComponent>()?.ResetStagger();
    }

    private static void SyncNavigationAndPhysics(GameObject go, Vector3 targetPosition)
    {
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (!agent.enabled)
                agent.enabled = true;

            agent.Warp(targetPosition);
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }
    }

    private static void DisableNavigationBeforeRelease(GameObject go)
    {
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
                agent.ResetPath();
            agent.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
```

## `Assets/_Project/Scripts/Systems/Pooling/PoolCatalogSO.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PoolCatalog", menuName = "The Last Sasak/Systems/Pool Catalog")]
public class PoolCatalogSO : ScriptableObject
{
    [Serializable]
    public struct PoolEntry
    {
        public GameObject Prefab;
        [Min(0)] public int PrewarmCount;
        [Min(1)] public int DefaultCapacity;
        [Min(1)] public int MaxSize;
    }

    [SerializeField] private List<PoolEntry> entries = new List<PoolEntry>();

    public IReadOnlyList<PoolEntry> Entries => entries;

    private void OnValidate()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            PoolEntry entry = entries[i];
            if (entry.DefaultCapacity < 1) entry.DefaultCapacity = 8;
            if (entry.MaxSize < entry.DefaultCapacity) entry.MaxSize = Mathf.Max(64, entry.DefaultCapacity);
            entries[i] = entry;
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Pooling/PooledObject.cs`

```csharp
using UnityEngine;

public class PooledObject : MonoBehaviour
{
    public GameObject SourcePrefab { get; private set; }
    public PoolLeaseId CurrentLeaseId { get; private set; }
    public bool IsRented { get; private set; }
    public int RentCount { get; private set; }

    private IPoolable[] _poolables;
    private bool _poolablesCached;

    internal void BindPrefab(GameObject sourcePrefab)
    {
        SourcePrefab = sourcePrefab;
        CachePoolables();
    }

    internal void MarkRented(PoolLeaseId leaseId)
    {
        CachePoolables();
        CurrentLeaseId = leaseId;
        IsRented = true;
        RentCount++;

        for (int i = 0; i < _poolables.Length; i++)
        {
            _poolables[i]?.OnRentFromPool(leaseId);
        }
    }

    internal void MarkReturned()
    {
        CachePoolables();
        IsRented = false;
        CurrentLeaseId = default;

        for (int i = 0; i < _poolables.Length; i++)
        {
            _poolables[i]?.OnReturnToPool();
        }
    }

    public void ReleaseSelf()
    {
        if (!IsRented)
            return;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Release(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void CachePoolables()
    {
        if (_poolablesCached)
            return;

        _poolables = GetComponentsInChildren<IPoolable>(true);
        _poolablesCached = true;
    }
}
```

## `Assets/_Project/Scripts/Systems/Pooling/ProjectilePool.cs`

```csharp
using UnityEngine;

public class ProjectilePool : MonoBehaviour
{
    public GameObject Prefab;

    public Projectile Spawn(Vector3 position, Vector3 direction, GameObject owner, bool fromPlayer, float damage)
    {
        if (Prefab == null)
            return null;

        GameObject go = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Get(Prefab, position, Quaternion.LookRotation(direction))
            : Instantiate(Prefab, position, Quaternion.LookRotation(direction));

        Projectile projectile = go.GetComponent<Projectile>();
        if (projectile == null)
            return null;
        projectile.Launch(direction, owner, fromPlayer, damage);
        return projectile;
    }
}

```

## `Assets/_Project/Scripts/Systems/Progression/CurrencyWallet.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Loot;
using TheLastSasak.Systems.Save;

public class CurrencyWallet : MonoBehaviour, ICurrencyReceiver, ISaveableSystem
{
    public static CurrencyWallet Instance { get; private set; }

    public int SoulsCoin { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        TryRegisterSaveable();
    }

    private void Start()
    {
        TryRegisterSaveable();
    }

    private void OnDisable()
    {
        if (SaveSystem.Instance != null)
            SaveSystem.Instance.UnregisterSaveable(this);
    }

    private void TryRegisterSaveable()
    {
        SaveSystem save = SaveSystem.Instance != null
            ? SaveSystem.Instance
            : FindFirstObjectByType<SaveSystem>();

        if (save != null)
            save.RegisterSaveable(this);
    }

    public void WriteToSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        data.CurrencyData.Souls = Mathf.Max(0, SoulsCoin);
    }

    public void ReadFromSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        Set(data.CurrencyData.Souls);
    }

    public void Set(int amount)
    {
        SoulsCoin = Mathf.Max(0, amount);
        GameEvents.RaiseCurrencyChanged(SoulsCoin);
    }

    public void AddCurrency(int amount) => Add(amount);

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        SoulsCoin += amount;
        GameEvents.RaiseCurrencyChanged(SoulsCoin);
        SaveSystem.SaveNow();
    }

    public bool Spend(int amount)
    {
        if (amount <= 0 || SoulsCoin < amount)
            return false;

        SoulsCoin -= amount;
        GameEvents.RaiseCurrencyChanged(SoulsCoin);
        SaveSystem.SaveNow();
        return true;
    }

    public void ResetRun()
    {
        // Souls bersifat meta-currency permanen antar-run
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
```

## `Assets/_Project/Scripts/Systems/Progression/ExperienceSystem.cs`

```csharp
using UnityEngine;
using TheLastSasak.Items.Loot;

public class ExperienceSystem : MonoBehaviour, IExperienceReceiver
{
    public static ExperienceSystem Instance { get; private set; }

    public int CurrentExp { get; private set; }
    public int Level { get; private set; } = 1;
    [Min(1)] public int ExpPerLevel = 50;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        ExpPerLevel = Mathf.Max(1, ExpPerLevel);
    }

    public void AddExperience(int amount) => Add(amount);

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        int threshold = Mathf.Max(1, ExpPerLevel);
        CurrentExp += amount;

        while (CurrentExp >= threshold)
        {
            CurrentExp -= threshold;
            Level++;
        }

        GameEvents.RaiseExperienceChanged(CurrentExp, Level);
    }

    public void ResetRun()
    {
        CurrentExp = 0;
        Level = 1;
        GameEvents.RaiseExperienceChanged(CurrentExp, Level);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
```

## `Assets/_Project/Scripts/Systems/Progression/PermanentUpgradeSystem.cs`

```csharp
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;

public class PermanentUpgradeSystem : MonoBehaviour, ISaveableSystem
{
    private const string HealthUpgradePrefix = "max_health_";

    public int HealthCost = 15;
    public float HealthBonus = 15f;

    private readonly List<float> _purchasedHealthBonuses = new List<float>();
    private float _accumulatedBonus;

    public float AccumulatedHealthBonus => _accumulatedBonus;

    private void OnEnable()
    {
        TryRegisterSaveable();
    }

    private void Start()
    {
        TryRegisterSaveable();
        ApplyBonusToActivePlayer();
    }

    private void OnDisable()
    {
        if (SaveSystem.Instance != null)
            SaveSystem.Instance.UnregisterSaveable(this);
    }

    private void TryRegisterSaveable()
    {
        SaveSystem save = SaveSystem.Instance != null
            ? SaveSystem.Instance
            : FindFirstObjectByType<SaveSystem>();

        if (save != null)
            save.RegisterSaveable(this);
    }

    public void WriteToSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        List<string> ids = data.PlayerProgressionData.PermanentUpgradeIds;
        ids.RemoveAll(id => !string.IsNullOrEmpty(id) && id.StartsWith(HealthUpgradePrefix));

        for (int i = 0; i < _purchasedHealthBonuses.Count; i++)
        {
            string formatted = _purchasedHealthBonuses[i].ToString(CultureInfo.InvariantCulture);
            ids.Add($"{HealthUpgradePrefix}{formatted}");
        }
    }

    public void ReadFromSave(TLS_SaveData data)
    {
        if (data == null)
            return;

        data.EnsureValidStructure();
        _purchasedHealthBonuses.Clear();
        _accumulatedBonus = 0f;

        List<string> ids = data.PlayerProgressionData.PermanentUpgradeIds;
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            if (string.IsNullOrEmpty(id) || !id.StartsWith(HealthUpgradePrefix))
                continue;

            string rawNumber = id.Substring(HealthUpgradePrefix.Length);
            if (float.TryParse(rawNumber, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedBonus) && parsedBonus > 0f)
            {
                _purchasedHealthBonuses.Add(parsedBonus);
                _accumulatedBonus += parsedBonus;
            }
        }

        ApplyBonusToActivePlayer();
    }

    public void BuyForPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            TryBuyHealth(player.GetComponent<Health>());
    }

    public bool TryBuyHealth(Health playerHealth)
    {
        if (playerHealth == null || CurrencyWallet.Instance == null || HealthBonus <= 0f)
            return false;

        if (!CurrencyWallet.Instance.Spend(HealthCost))
            return false;

        _purchasedHealthBonuses.Add(HealthBonus);
        _accumulatedBonus += HealthBonus;

        ApplyBonusToPlayer(playerHealth);
        SaveSystem.SaveNow();
        return true;
    }

    private void ApplyBonusToActivePlayer()
    {
        if (_accumulatedBonus <= 0f)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            ApplyBonusToPlayer(player.GetComponent<Health>());
        }
    }

    private void ApplyBonusToPlayer(Health playerHealth)
    {
        if (playerHealth == null)
            return;

        PlayerStatController statController = playerHealth.GetComponent<PlayerStatController>();
        if (statController != null)
            statController.SetPermanentHealthBonus(_accumulatedBonus);
        else
            playerHealth.SetMaxHealth(playerHealth.MaxHealth + HealthBonus, healDifference: false);
    }
}
```

## `Assets/_Project/Scripts/Systems/Progression/PlayerProgression.cs`

```csharp
using UnityEngine;
using TheLastSasak.Player.Stats;

public class PlayerProgression : MonoBehaviour
{
    public float HealthPerLevel = 8f;

    private Health _health;
    private PlayerStatController _statController;
    private int _appliedLevel = 1;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _statController = GetComponent<PlayerStatController>();
    }

    private void OnEnable()
    {
        GameEvents.OnExperienceChanged += HandleExperienceChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnExperienceChanged -= HandleExperienceChanged;
    }

    private void Start()
    {
        if (ExperienceSystem.Instance != null)
        {
            HandleExperienceChanged(ExperienceSystem.Instance.CurrentExp, ExperienceSystem.Instance.Level);
        }
    }

    private void HandleExperienceChanged(int exp, int level)
    {
        int clampedLevel = Mathf.Max(1, level);

        // Reset bonus level saat run baru dimulai ulang (level kembali ke 1)
        if (clampedLevel < _appliedLevel)
        {
            _appliedLevel = clampedLevel;
            float resetBonus = HealthPerLevel * (_appliedLevel - 1);
            if (_statController != null)
                _statController.SetRunLevelHealthBonus(resetBonus);
            return;
        }

        if (clampedLevel == _appliedLevel)
            return;

        int levelDiff = clampedLevel - _appliedLevel;
        _appliedLevel = clampedLevel;
        float totalLevelBonus = HealthPerLevel * (_appliedLevel - 1);

        if (_statController != null)
            _statController.SetRunLevelHealthBonus(totalLevelBonus);
        else if (_health != null)
            _health.SetMaxHealth(_health.MaxHealth + (HealthPerLevel * levelDiff), healDifference: false);
    }
}
```

## `Assets/_Project/Scripts/Systems/Progression/RewardCollector.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public class RewardCollector : MonoBehaviour
{
    private struct ClaimedDeathKey : System.IEquatable<ClaimedDeathKey>
    {
        public readonly int InstanceId;
        public readonly int LeaseId;

        public ClaimedDeathKey(int instanceId, int leaseId)
        {
            InstanceId = instanceId;
            LeaseId = leaseId;
        }

        public bool Equals(ClaimedDeathKey other) => InstanceId == other.InstanceId && LeaseId == other.LeaseId;
        public override bool Equals(object obj) => obj is ClaimedDeathKey other && Equals(other);
        public override int GetHashCode() => (InstanceId * 397) ^ LeaseId;
    }

    private readonly HashSet<ClaimedDeathKey> _claimedDeaths = new HashSet<ClaimedDeathKey>();

    private void OnEnable()
    {
        GameEvents.OnEntityDied += HandleEntityDied;
        GameEvents.OnRunStarted += HandleRunStarted;
    }

    private void OnDisable()
    {
        GameEvents.OnEntityDied -= HandleEntityDied;
        GameEvents.OnRunStarted -= HandleRunStarted;
        _claimedDeaths.Clear();
    }

    private void HandleRunStarted(RunId runId, string sceneName)
    {
        _claimedDeaths.Clear();
    }

    private void HandleEntityDied(Health health)
    {
        if (health == null || health.CompareTag("Player"))
            return;

        ClaimedDeathKey key = new ClaimedDeathKey(health.GetInstanceID(), health.CurrentLeaseId.Value);
        if (!_claimedDeaths.Add(key))
        {
            // Kematian instance & lease ini sudah pernah diproses; cegah double-payout
            return;
        }

        // Jika musuh memakai komponen RewardCollector domain Loot, delegasikan sepenuhnya ke sana
        var itemLootReward = health.GetComponent<TheLastSasak.Items.Loot.RewardCollector>();
        if (itemLootReward != null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            itemLootReward.DistributeRewards(player);
            return;
        }

        EnemyBrain brain = health.GetComponent<EnemyBrain>();
        int exp = brain != null && brain.Definition != null ? brain.Definition.ExpReward : 10;
        int souls = brain != null && brain.Definition != null ? brain.Definition.SoulsReward : 1;

        ExperienceSystem.Instance?.Add(exp);
        CurrencyWallet.Instance?.Add(souls);
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/EquipmentSaveData.cs`

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class ArtifactSaveData
    {
        public int MaxSlots = 2;
        public List<string> ArtifactIds = new List<string>();

        public void EnsureInitialized()
        {
            if (MaxSlots <= 0) MaxSlots = 2;
            ArtifactIds ??= new List<string>();
        }
    }

    [Serializable]
    public class EquipmentSaveData
    {
        public string WeaponSlot1Id = string.Empty;
        public string WeaponSlot2Id = string.Empty;
        public int ActiveWeaponSlot = 0; // 0 = None, 1 = Slot1, 2 = Slot2
        public string ArmorId = string.Empty;
        public ArtifactSaveData Artifacts = new ArtifactSaveData();

        public void EnsureInitialized()
        {
            WeaponSlot1Id ??= string.Empty;
            WeaponSlot2Id ??= string.Empty;
            ArmorId ??= string.Empty;
            Artifacts ??= new ArtifactSaveData();
            Artifacts.EnsureInitialized();
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/InventorySaveData.cs`

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public struct InventorySlotSaveEntry
    {
        public int SlotIndex;
        public string ItemId;
        public int Quantity;

        public InventorySlotSaveEntry(int slotIndex, string itemId, int quantity)
        {
            SlotIndex = slotIndex;
            ItemId = itemId;
            Quantity = quantity;
        }
    }

    [Serializable]
    public class InventorySaveData
    {
        public int Capacity = 20;
        public List<InventorySlotSaveEntry> Items = new List<InventorySlotSaveEntry>();

        public void EnsureInitialized()
        {
            if (Capacity <= 0) Capacity = 20;
            Items ??= new List<InventorySlotSaveEntry>();
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/ItemPersistenceCoordinator.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Catalog;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Inventory;
using TheLastSasak.Player.Stats;

namespace TheLastSasak.Systems.Save
{
    public class ItemPersistenceCoordinator : MonoBehaviour
    {
        [Header("Catalog Reference (Required)")]
        [SerializeField] private ItemCatalogSO itemCatalog;

        [Header("Domain Controllers")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private PlayerStatController playerStatController;

        [Header("Persistence Policy (Point 10.4)")]
        [Tooltip("Aktifkan jika koleksi Inventory & Equipment bertahan antar sesi/run.")]
        [SerializeField] private bool persistInventoryAndEquipment = true;

        public bool PersistInventoryAndEquipment
        {
            get => persistInventoryAndEquipment;
            set => persistInventoryAndEquipment = value;
        }

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
            if (equipmentController == null) equipmentController = GetComponent<EquipmentController>();
            if (artifactController == null) artifactController = GetComponent<ArtifactController>();
            if (playerStatController == null) playerStatController = GetComponent<PlayerStatController>();
        }

        public void CaptureToSaveData(TLS_SaveData saveData)
        {
            if (saveData == null) return;
            saveData.EnsureValidStructure();

            if (!persistInventoryAndEquipment)
            {
                saveData.InventorySaveData.Items.Clear();
                saveData.EquipmentSaveData = new EquipmentSaveData();
                return;
            }

            CaptureInventory(saveData.InventorySaveData);
            CaptureEquipmentAndArtifacts(saveData.EquipmentSaveData);
        }

        public void ApplyFromSaveData(TLS_SaveData saveData)
        {
            if (saveData == null) return;
            saveData.EnsureValidStructure();

            if (itemCatalog == null)
            {
                Debug.LogError("[ItemPersistenceCoordinator] ItemCatalogSO belum dipasang! Pemulihan item dibatalkan.", this);
                return;
            }

            if (!persistInventoryAndEquipment)
            {
                return;
            }

            // Langkah 4, 5 & 6: Resolve ItemId via ItemCatalogSO & pulihkan Inventory
            RestoreInventory(saveData.InventorySaveData);

            // Langkah 7 & 8: Pulihkan Equipment & Artifacts dengan validasi kepemilikan Inventory
            RestoreEquipmentAndArtifacts(saveData.EquipmentSaveData);

            // Langkah 9: Hitung ulang FinalStats dari konfigurasi & modifier aktif (tidak pernah dari JSON)
            if (playerStatController != null)
            {
                playerStatController.RecalculateStats();
            }
        }

        private void CaptureInventory(InventorySaveData invSave)
        {
            invSave.Items.Clear();
            if (inventory == null) return;

            invSave.Capacity = inventory.Capacity;
            IReadOnlyList<InventorySlot> slots = inventory.GetSlots();

            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlot slot = slots[i];
                if (slot != null && !slot.IsEmpty && slot.ItemDefinition != null)
                {
                    invSave.Items.Add(new InventorySlotSaveEntry(
                        slot.SlotIndex,
                        slot.ItemDefinition.ItemId,
                        slot.Quantity));
                }
            }
        }

        private void CaptureEquipmentAndArtifacts(EquipmentSaveData eqSave)
        {
            eqSave.WeaponSlot1Id = string.Empty;
            eqSave.WeaponSlot2Id = string.Empty;
            eqSave.ActiveWeaponSlot = 0;
            eqSave.ArmorId = string.Empty;
            eqSave.Artifacts.ArtifactIds.Clear();

            if (equipmentController != null)
            {
                PlayerEquipmentState state = equipmentController.State;
                eqSave.WeaponSlot1Id = state.WeaponSlot1 != null ? state.WeaponSlot1.ItemId : string.Empty;
                eqSave.WeaponSlot2Id = state.WeaponSlot2 != null ? state.WeaponSlot2.ItemId : string.Empty;
                eqSave.ActiveWeaponSlot = (int)state.ActiveWeaponSlot;
                eqSave.ArmorId = state.EquippedArmor != null ? state.EquippedArmor.ItemId : string.Empty;
            }

            if (artifactController != null)
            {
                eqSave.Artifacts.MaxSlots = artifactController.SlotCount;
                for (int i = 0; i < artifactController.SlotCount; i++)
                {
                    ArtifactDefinitionSO art = artifactController.GetArtifactInSlot(i);
                    eqSave.Artifacts.ArtifactIds.Add(art != null ? art.ItemId : string.Empty);
                }
            }
        }

        private void RestoreInventory(InventorySaveData invSave)
        {
            if (inventory == null) return;

            var resolvedEntries = new List<(int slotIndex, ItemDefinitionSO item, int quantity)>(invSave.Items.Count);

            for (int i = 0; i < invSave.Items.Count; i++)
            {
                InventorySlotSaveEntry entry = invSave.Items[i];
                if (string.IsNullOrWhiteSpace(entry.ItemId) || entry.Quantity <= 0)
                {
                    continue;
                }

                // Langkah 4 & 5: Validasi ID di ItemCatalogSO; laporkan & lewati jika tidak ditemukan (P05)
                if (!itemCatalog.TryGetItem(entry.ItemId, out ItemDefinitionSO definition))
                {
                    Debug.LogWarning($"[ItemPersistence] ItemId tidak ditemukan di catalog dan dilewati: '{entry.ItemId}'.", this);
                    continue;
                }

                int clampedQuantity = Mathf.Clamp(entry.Quantity, 1, definition.MaxStackSize);
                resolvedEntries.Add((entry.SlotIndex, definition, clampedQuantity));
            }

            inventory.Controller.RestoreFromSaveEntries(
                resolvedEntries,
                inventory.Controller.Model.AllowDuplicateEquipment);
        }

        private void RestoreEquipmentAndArtifacts(EquipmentSaveData eqSave)
        {
            if (equipmentController != null)
            {
                WeaponDefinitionSO slot1 = ResolveOwnedEquipment<WeaponDefinitionSO>(eqSave.WeaponSlot1Id, "WeaponSlot1");
                WeaponDefinitionSO slot2 = ResolveOwnedEquipment<WeaponDefinitionSO>(eqSave.WeaponSlot2Id, "WeaponSlot2");
                ArmorDefinitionSO armor = ResolveOwnedEquipment<ArmorDefinitionSO>(eqSave.ArmorId, "ArmorSlot");

                WeaponSlotType activeSlot = eqSave.ActiveWeaponSlot switch
                {
                    1 => WeaponSlotType.Slot1,
                    2 => WeaponSlotType.Slot2,
                    _ => WeaponSlotType.None
                };

                equipmentController.RestoreEquipmentState(slot1, slot2, activeSlot, armor);
            }

            if (artifactController != null && eqSave.Artifacts != null)
            {
                List<string> savedIds = eqSave.Artifacts.ArtifactIds;
                ArtifactDefinitionSO[] resolvedArtifacts = new ArtifactDefinitionSO[savedIds.Count];

                for (int i = 0; i < savedIds.Count; i++)
                {
                    resolvedArtifacts[i] = ResolveOwnedEquipment<ArtifactDefinitionSO>(savedIds[i], $"ArtifactSlot[{i}]");
                }

                artifactController.RestoreArtifactState(resolvedArtifacts);
            }
        }

        private T ResolveOwnedEquipment<T>(string itemId, string slotLabel) where T : EquipmentDefinitionSO
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            if (!itemCatalog.TryGetItem<T>(itemId, out T definition))
            {
                Debug.LogWarning($"[ItemPersistence] Referensi {slotLabel} ('{itemId}') tidak valid atau tidak ada di catalog.", this);
                return null;
            }

            // Langkah 8: Validasi item yang terpasang benar-benar dimiliki di Inventory
            if (inventory != null && !inventory.HasItem(definition))
            {
                Debug.LogWarning($"[ItemPersistence] Item '{itemId}' pada {slotLabel} tidak dimiliki di Inventory; dilepas otomatis.", this);
                return null;
            }

            return definition;
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/SaveSystem.cs`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public interface ISaveableSystem
    {
        void WriteToSave(TLS_SaveData data);
        void ReadFromSave(TLS_SaveData data);
    }

    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        [Header("File Settings")]
        [SerializeField] private string saveFileName = "tls_save.json";
        [SerializeField] private bool prettyPrintJson = true;
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Dependencies")]
        [SerializeField] private ItemPersistenceCoordinator itemPersistence;

        private readonly List<ISaveableSystem> _externalSaveables = new List<ISaveableSystem>();
        private TLS_SaveData _currentSaveData = new TLS_SaveData();

        public event Action<TLS_SaveData> OnGameSaved;
        public event Action<TLS_SaveData> OnGameLoaded;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
        public TLS_SaveData CurrentSaveData => _currentSaveData;
        public bool HasLoadedData { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (itemPersistence == null)
            {
                itemPersistence = FindFirstObjectByType<ItemPersistenceCoordinator>();
            }
        }

        private void Start()
        {
            if (autoLoadOnStart && HasSaveFile())
            {
                LoadGame();
            }
        }

        public void RegisterSaveable(ISaveableSystem saveable)
        {
            if (saveable == null)
                return;

            if (!_externalSaveables.Contains(saveable))
            {
                _externalSaveables.Add(saveable);
            }

            // Jika SaveSystem sudah memuat file sebelumnya, langsung sinkronkan komponen yang baru mendaftar
            if (HasLoadedData && _currentSaveData != null)
            {
                saveable.ReadFromSave(_currentSaveData);
            }
        }

        public void UnregisterSaveable(ISaveableSystem saveable)
        {
            if (saveable != null)
            {
                _externalSaveables.Remove(saveable);
            }
        }

        public bool HasSaveFile()
        {
            return File.Exists(SaveFilePath);
        }

        [ContextMenu("Save Game")]
        public bool SaveGame()
        {
            try
            {
                _currentSaveData ??= new TLS_SaveData();
                _currentSaveData.SaveVersion = TLS_SaveData.LatestSaveVersion;
                _currentSaveData.LastSavedUtc = DateTime.UtcNow.ToString("o");
                _currentSaveData.EnsureValidStructure();

                for (int i = 0; i < _externalSaveables.Count; i++)
                {
                    _externalSaveables[i]?.WriteToSave(_currentSaveData);
                }

                if (itemPersistence != null)
                {
                    itemPersistence.CaptureToSaveData(_currentSaveData);
                }

                string json = JsonUtility.ToJson(_currentSaveData, prettyPrintJson);
                WriteAtomicText(SaveFilePath, json);

                OnGameSaved?.Invoke(_currentSaveData);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Gagal menyimpan game: {ex.Message}", this);
                return false;
            }
        }

        [ContextMenu("Load Game")]
        public bool LoadGame()
        {
            if (!HasSaveFile())
            {
                Debug.LogWarning($"[SaveSystem] File save tidak ditemukan di: {SaveFilePath}", this);
                return false;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.LogError("[SaveSystem] File tls_save.json kosong.", this);
                    return false;
                }

                TLS_SaveData loadedData = JsonUtility.FromJson<TLS_SaveData>(json);
                if (loadedData == null)
                {
                    Debug.LogError("[SaveSystem] Gagal parse JSON tls_save.json.", this);
                    return false;
                }

                if (!SaveVersionMigrator.TryMigrateToLatest(loadedData, out _))
                {
                    return false;
                }

                if (!SaveValidator.IsValid(loadedData))
                {
                    Debug.LogError("[SaveSystem] Struktur data save tidak valid.", this);
                    return false;
                }

                _currentSaveData = loadedData;
                HasLoadedData = true;

                for (int i = 0; i < _externalSaveables.Count; i++)
                {
                    _externalSaveables[i]?.ReadFromSave(_currentSaveData);
                }

                if (itemPersistence != null)
                {
                    itemPersistence.ApplyFromSaveData(_currentSaveData);
                }

                OnGameLoaded?.Invoke(_currentSaveData);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Gagal memuat game: {ex.Message}", this);
                return false;
            }
        }

        [ContextMenu("Delete Save File")]
        public void DeleteSaveFile()
        {
            HasLoadedData = false;
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
                Debug.Log($"[SaveSystem] File save dihapus: {SaveFilePath}", this);
            }
        }

        private static void WriteAtomicText(string targetPath, string content)
        {
            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = targetPath + ".tmp";
            File.WriteAllText(tempPath, content);

            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            File.Move(tempPath, targetPath);
        }

        public static void SaveNow()
        {
            if (Instance == null)
                Instance = FindFirstObjectByType<SaveSystem>();

            Instance?.SaveGame();
        }

        public void AddPermanentHealth(float amount = 0f)
        {
            if (amount <= 0f)
                return;

            _currentSaveData ??= new TLS_SaveData();
            _currentSaveData.EnsureValidStructure();
            _currentSaveData.PlayerProgressionData.PermanentUpgradeIds.Add($"max_health_{amount}");
            SaveGame();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/SaveValidator.cs`

```csharp
namespace TheLastSasak.Systems.Save
{
    public static class SaveValidator
    {
        public const int CurrentVersion = 1;

        public static bool IsValid(TLS_SaveData data)
        {
            return data != null
                && data.SaveVersion > 0
                && data.CurrencyData != null
                && data.CurrencyData.Souls >= 0;
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/SaveVersionMigrator.cs`

```csharp
using UnityEngine;

namespace TheLastSasak.Systems.Save
{
    public static class SaveVersionMigrator
    {
        public static bool TryMigrateToLatest(TLS_SaveData data, out string migrationReport)
        {
            if (data == null)
            {
                migrationReport = "SaveData null.";
                return false;
            }

            data.EnsureValidStructure();

            if (data.SaveVersion > TLS_SaveData.LatestSaveVersion)
            {
                migrationReport = $"SaveVersion {data.SaveVersion} lebih baru dari versi aplikasi ({TLS_SaveData.LatestSaveVersion}).";
                Debug.LogError($"[SaveVersionMigrator] {migrationReport}");
                return false;
            }

            int originalVersion = data.SaveVersion;

            // Migrasi dari v0 (pre-Item Domain) ke v1
            if (data.SaveVersion < 1)
            {
                MigrateV0ToV1(data);
                data.SaveVersion = 1;
            }

            // Tambahkan langkah migrasi berikutnya di sini saat LatestSaveVersion naik:
            // if (data.SaveVersion == 1) { MigrateV1ToV2(data); data.SaveVersion = 2; }

            migrationReport = originalVersion == TLS_SaveData.LatestSaveVersion
                ? $"SaveVersion {data.SaveVersion} valid."
                : $"Migrasi SaveVersion {originalVersion} ke {data.SaveVersion} berhasil.";

            if (originalVersion != TLS_SaveData.LatestSaveVersion)
            {
                Debug.Log($"[SaveVersionMigrator] {migrationReport}");
            }

            return true;
        }

        private static void MigrateV0ToV1(TLS_SaveData data)
        {
            // Normalisasi seluruh ItemId lama ke format huruf kecil tanpa spasi
            for (int i = 0; i < data.InventorySaveData.Items.Count; i++)
            {
                InventorySlotSaveEntry entry = data.InventorySaveData.Items[i];
                if (!string.IsNullOrWhiteSpace(entry.ItemId))
                {
                    entry.ItemId = entry.ItemId.Trim().ToLowerInvariant();
                    data.InventorySaveData.Items[i] = entry;
                }
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.WeaponSlot1Id))
            {
                data.EquipmentSaveData.WeaponSlot1Id = data.EquipmentSaveData.WeaponSlot1Id.Trim().ToLowerInvariant();
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.WeaponSlot2Id))
            {
                data.EquipmentSaveData.WeaponSlot2Id = data.EquipmentSaveData.WeaponSlot2Id.Trim().ToLowerInvariant();
            }

            if (!string.IsNullOrWhiteSpace(data.EquipmentSaveData.ArmorId))
            {
                data.EquipmentSaveData.ArmorId = data.EquipmentSaveData.ArmorId.Trim().ToLowerInvariant();
            }
        }
    }
}
```

## `Assets/_Project/Scripts/Systems/Save/TLS_SaveData.cs`

```csharp
using System;
using System.Collections.Generic;

namespace TheLastSasak.Systems.Save
{
    [Serializable]
    public class PlayerProgressionSaveData
    {
        public int PermanentLevel = 1;
        public List<string> PermanentUpgradeIds = new List<string>();

        public void EnsureInitialized()
        {
            if (PermanentLevel < 1) PermanentLevel = 1;
            PermanentUpgradeIds ??= new List<string>();
        }
    }

    [Serializable]
    public class CurrencySaveData
    {
        public int Souls = 0;
    }

    [Serializable]
    public class SettingsSaveData
    {
        public float MasterVolume = 1.0f;
        public float SfxVolume = 1.0f;
        public float MusicVolume = 1.0f;
    }

    [Serializable]
    public class TLS_SaveData
    {
        public const int LatestSaveVersion = 1;

        public int SaveVersion = LatestSaveVersion;
        public string LastSavedUtc = string.Empty;

        public PlayerProgressionSaveData PlayerProgressionData = new PlayerProgressionSaveData();
        public CurrencySaveData CurrencyData = new CurrencySaveData();
        public InventorySaveData InventorySaveData = new InventorySaveData();
        public EquipmentSaveData EquipmentSaveData = new EquipmentSaveData();
        public SettingsSaveData SettingsData = new SettingsSaveData();

        public void EnsureValidStructure()
        {
            PlayerProgressionData ??= new PlayerProgressionSaveData();
            PlayerProgressionData.EnsureInitialized();

            CurrencyData ??= new CurrencySaveData();
            if (CurrencyData.Souls < 0) CurrencyData.Souls = 0;

            InventorySaveData ??= new InventorySaveData();
            InventorySaveData.EnsureInitialized();

            EquipmentSaveData ??= new EquipmentSaveData();
            EquipmentSaveData.EnsureInitialized();

            SettingsData ??= new SettingsSaveData();
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Equipment/EquipmentSlotUI.cs`

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Definitions;

namespace TheLastSasak.UI.Equipment
{
    public class EquipmentSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text slotHeaderText;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject activeWeaponBadge;
        [SerializeField] private Button selectSlotButton;
        [SerializeField] private Button unequipSlotButton;

        private EquipmentDefinitionSO _equippedItem;
        private Action<EquipmentDefinitionSO> _onSelectCallback;
        private Action _onUnequipCallback;

        private void Awake()
        {
            if (selectSlotButton != null) selectSlotButton.onClick.AddListener(HandleSelect);
            if (unequipSlotButton != null) unequipSlotButton.onClick.AddListener(HandleUnequip);
        }

        private void OnDestroy()
        {
            if (selectSlotButton != null) selectSlotButton.onClick.RemoveAllListeners();
            if (unequipSlotButton != null) unequipSlotButton.onClick.RemoveAllListeners();
        }

        public void Bind(
            string slotTitle,
            EquipmentDefinitionSO item,
            bool isActiveWeapon,
            Action<EquipmentDefinitionSO> onSelect,
            Action onUnequip)
        {
            _equippedItem = item;
            _onSelectCallback = onSelect;
            _onUnequipCallback = onUnequip;

            bool hasItem = item != null;

            if (slotHeaderText != null)
            {
                slotHeaderText.text = slotTitle;
            }

            if (itemNameText != null)
            {
                itemNameText.text = hasItem ? item.DisplayName : "Kosong";
            }

            if (iconImage != null)
            {
                Sprite sprite = item is ArtifactDefinitionSO art ? art.ArtifactVisual : (hasItem ? item.Icon : null);
                iconImage.enabled = sprite != null;
                iconImage.sprite = sprite;
            }

            if (activeWeaponBadge != null)
            {
                activeWeaponBadge.SetActive(hasItem && isActiveWeapon);
            }

            if (unequipSlotButton != null)
            {
                unequipSlotButton.gameObject.SetActive(hasItem);
            }
        }

        private void HandleSelect()
        {
            _onSelectCallback?.Invoke(_equippedItem);
        }

        private void HandleUnequip()
        {
            _onUnequipCallback?.Invoke();
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Equipment/EquipmentUI.cs`

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.UI.Inventory;

namespace TheLastSasak.UI.Equipment
{
    public class EquipmentUI : MonoBehaviour
    {
        [Header("Domain Dependencies")]
        [SerializeField] private EquipmentController equipmentController;
        [SerializeField] private ArtifactController artifactController;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private InventoryFeedbackUI feedbackUI;

        [Header("Equipment Slot Views")]
        [SerializeField] private EquipmentSlotUI weaponSlot1UI;
        [SerializeField] private EquipmentSlotUI weaponSlot2UI;
        [SerializeField] private EquipmentSlotUI armorSlotUI;
        [SerializeField] private EquipmentSlotUI artifactSlot1UI;
        [SerializeField] private EquipmentSlotUI artifactSlot2UI;

        [Header("Active Weapon Controls")]
        [SerializeField] private Button switchActiveWeaponButton;
        [SerializeField] private TMP_Text activeWeaponLabel;

        private void Awake()
        {
            if (equipmentController == null) equipmentController = FindFirstObjectByType<EquipmentController>();
            if (artifactController == null) artifactController = FindFirstObjectByType<ArtifactController>();
            if (inventoryUI == null) inventoryUI = FindFirstObjectByType<InventoryUI>();

            if (switchActiveWeaponButton != null)
            {
                switchActiveWeaponButton.onClick.AddListener(HandleSwitchWeaponClick);
            }
        }

        private void OnEnable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged += RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged += RefreshEquipmentSlots;

            RefreshEquipmentSlots();
        }

        private void OnDisable()
        {
            if (equipmentController != null) equipmentController.OnEquipmentChanged -= RefreshEquipmentSlots;
            if (artifactController != null) artifactController.OnArtifactsChanged -= RefreshEquipmentSlots;
        }

        private void OnDestroy()
        {
            if (switchActiveWeaponButton != null)
            {
                switchActiveWeaponButton.onClick.RemoveAllListeners();
            }
        }

        public void RefreshEquipmentSlots()
        {
            if (equipmentController != null)
            {
                PlayerEquipmentState state = equipmentController.State;

                if (weaponSlot1UI != null)
                {
                    weaponSlot1UI.Bind(
                        "Weapon Slot 1",
                        state.WeaponSlot1,
                        state.ActiveWeaponSlot == WeaponSlotType.Slot1,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot1));
                }

                if (weaponSlot2UI != null)
                {
                    weaponSlot2UI.Bind(
                        "Weapon Slot 2",
                        state.WeaponSlot2,
                        state.ActiveWeaponSlot == WeaponSlotType.Slot2,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipWeapon(WeaponSlotType.Slot2));
                }

                if (armorSlotUI != null)
                {
                    armorSlotUI.Bind(
                        "Armor",
                        state.EquippedArmor,
                        false,
                        HandleSlotSelected,
                        () => equipmentController.TryUnequipArmor());
                }

                if (activeWeaponLabel != null)
                {
                    WeaponDefinitionSO active = state.GetActiveWeapon();
                    activeWeaponLabel.text = active != null
                        ? $"Active: {active.DisplayName} ({state.ActiveWeaponSlot})"
                        : "Active: Tidak Ada";
                }
            }

            if (artifactController != null)
            {
                if (artifactSlot1UI != null)
                {
                    artifactSlot1UI.Bind(
                        "Artifact 1",
                        artifactController.GetArtifactInSlot(0),
                        false,
                        HandleSlotSelected,
                        () => artifactController.TryUnequipArtifact(0));
                }

                if (artifactSlot2UI != null)
                {
                    artifactSlot2UI.Bind(
                        "Artifact 2",
                        artifactController.GetArtifactInSlot(1),
                        false,
                        HandleSlotSelected,
                        () => artifactController.TryUnequipArtifact(1));
                }
            }
        }

        private void HandleSlotSelected(EquipmentDefinitionSO item)
        {
            if (inventoryUI != null && item != null)
            {
                inventoryUI.SelectItem(item);
            }
        }

        private void HandleSwitchWeaponClick()
        {
            if (equipmentController == null) return;

            bool switched = equipmentController.TryToggleWeaponSlot();
            if (!switched && feedbackUI != null)
            {
                feedbackUI.ShowWarning("Tidak dapat mengganti senjata saat ini.");
            }
        }
    }
}
```

## `Assets/_Project/Scripts/UI/Equipment/StatComparisonUI.cs`

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Player.Stats;

namespace TheLastSasak.UI.Equipment
{
    public class StatComparisonUI : MonoBehaviour
    {
        [Serializable]
        public struct StatRowView
        {
            public StatType statType;
            public string displayLabel;
            public bool isPercentage;
            public GameObject rowRoot;
            public TMP_Text labelText;
            public TMP_Text currentValueText;
            public TMP_Text newValueText;
            public TMP_Text deltaText;
        }

        [Header("Domain Dependency")]
        [SerializeField] private PlayerStatController playerStatController;

        [Header("Stat Rows")]
        [SerializeField] private List<StatRowView> statRows = new List<StatRowView>();

        [Header("Delta Colors")]
        [SerializeField] private Color positiveColor = new Color(0.35f, 0.88f, 0.45f, 1f);
        [SerializeField] private Color negativeColor = new Color(0.92f, 0.36f, 0.32f, 1f);
        [SerializeField] private Color neutralColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        private EquipmentDefinitionSO _candidateItem;

        private void Awake()
        {
            if (playerStatController == null)
            {
                playerStatController = FindFirstObjectByType<PlayerStatController>();
            }
        }

        private void OnEnable()
        {
            if (playerStatController != null)
            {
                playerStatController.OnStatsRecalculated += RefreshDisplay;
            }

            RefreshDisplay();
        }

        private void OnDisable()
        {
            if (playerStatController != null)
            {
                playerStatController.OnStatsRecalculated -= RefreshDisplay;
            }
        }

        public void ShowComparison(EquipmentDefinitionSO candidate)
        {
            _candidateItem = candidate;
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            if (playerStatController == null)
            {
                return;
            }

            Dictionary<StatType, float> previewStats = _candidateItem != null
                ? playerStatController.PreviewStatsWithCandidate(_candidateItem)
                : null;

            for (int i = 0; i < statRows.Count; i++)
            {
                StatRowView row = statRows[i];
                float currentVal = playerStatController.GetStat(row.statType);
                float nextVal = previewStats != null && previewStats.TryGetValue(row.statType, out float pVal)
                    ? pVal
                    : currentVal;

                float delta = nextVal - currentVal;
                bool hasChange = Mathf.Abs(delta) > 0.001f;

                if (row.labelText != null && !string.IsNullOrEmpty(row.displayLabel))
                {
                    row.labelText.text = row.displayLabel;
                }

                if (row.currentValueText != null)
                {
                    row.currentValueText.text = FormatStatValue(currentVal, row.isPercentage);
                }

                if (row.newValueText != null)
                {
                    row.newValueText.text = previewStats != null
                        ? FormatStatValue(nextVal, row.isPercentage)
                        : "-";
                }

                if (row.deltaText != null)
                {
                    if (!hasChange || previewStats == null)
                    {
                        row.deltaText.text = "-";
                        row.deltaText.color = neutralColor;
                    }
                    else
                    {
                        string sign = delta > 0f ? "+" : "";
                        row.deltaText.text = $"{sign}{FormatStatValue(delta, row.isPercentage)}";
                        row.deltaText.color = delta > 0f ? positiveColor : negativeColor;
                    }
                }
            }
        }

        private static string FormatStatValue(float value, bool isPercentage)
        {
            if (isPercentage)
            {
                return $"{value * 100f:0.#}%";
            }

            return Mathf.Approximately(value % 1f, 0f)
                ? $"{value:0}"
                : $"{value:0.##}";
        }
    }
}
```

## `Assets/_Project/Scripts/UI/GameOver/GameOverUI.cs`

```csharp
using UnityEngine;

public class GameOverUI : MonoBehaviour
{
    public CanvasGroup Group;

    void Awake()
    {
        if (Group == null)
            Group = GetComponent<CanvasGroup>();
        SetVisible(false);
    }

    void OnEnable()
    {
        GameEvents.OnGameStateChanged += HandleState;
    }

    void OnDisable()
    {
        GameEvents.OnGameStateChanged -= HandleState;
    }

    void HandleState(GameState state)
    {
        SetVisible(state == GameState.GameOver);
    }

    public void Retry()
    {
        GameManager.Instance?.RestartRun();
    }

    public void BackToMenu()
    {
        GameManager.Instance?.ReturnToMainMenu();
    }

    void SetVisible(bool visible)
    {
        if (Group == null)
            return;
        Group.alpha = visible ? 1f : 0f;
        Group.interactable = visible;
        Group.blocksRaycasts = visible;
    }
}

```

## `Assets/_Project/Scripts/UI/HUD/HealthBarUI.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    public Health Target;
    public Slider Slider;
    public Text Label;

    public void Bind(Health health)
    {
        if (Target != null)
            Target.OnHealthChanged -= Handle;

        Target = health;
        if (Target != null)
        {
            Target.OnHealthChanged += Handle;
            Handle(Target.CurrentHealth, Target.MaxHealth);
        }
    }

    void OnDisable()
    {
        if (Target != null)
            Target.OnHealthChanged -= Handle;
    }

    void Handle(float current, float max)
    {
        if (Slider != null)
        {
            Slider.maxValue = max;
            Slider.value = current;
        }

        if (Label != null)
            Label.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }
}

```

## `Assets/_Project/Scripts/UI/HUD/HUDController.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;
using TheLastSasak.Items.Inventory;
using TheLastSasak.UI.Inventory;

public class HUDController : MonoBehaviour
{
    public Health PlayerHealth;
    public HealthBarUI HealthBar;
    public Text SoulsLabel;
    public Text ExpLabel;
    public Text RoomLabel;
    public InventoryUI InventoryView;

    void Start()
    {
        if (PlayerHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                PlayerHealth = player.GetComponent<Health>();
        }

        HealthBar?.Bind(PlayerHealth);
        InventoryView?.Bind(PlayerHealth != null ? PlayerHealth.GetComponent<Inventory>() : null);
        HandleSouls(CurrencyWallet.Instance != null ? CurrencyWallet.Instance.SoulsCoin : 0);
        if (ExperienceSystem.Instance != null)
            HandleExp(ExperienceSystem.Instance.CurrentExp, ExperienceSystem.Instance.Level);
        else
            HandleExp(0, 1);
        if (RoomLabel != null && string.IsNullOrEmpty(RoomLabel.text))
            RoomLabel.text = "Encounter";
    }

    void OnEnable()
    {
        GameEvents.OnCurrencyChanged += HandleSouls;
        GameEvents.OnExperienceChanged += HandleExp;
        GameEvents.OnRoomCleared += HandleCleared;
    }

    void OnDisable()
    {
        GameEvents.OnCurrencyChanged -= HandleSouls;
        GameEvents.OnExperienceChanged -= HandleExp;
        GameEvents.OnRoomCleared -= HandleCleared;
    }

    void HandleSouls(int value)
    {
        if (SoulsLabel != null)
            SoulsLabel.text = $"Souls {value}";
    }

    void HandleExp(int exp, int level)
    {
        if (ExpLabel != null)
            ExpLabel.text = $"Lv {level}  EXP {exp}";
    }
void HandleCleared(RoomController room)
    {
        if (RoomLabel != null)
            RoomLabel.text = "Room Cleared";
    }
}
```

## `Assets/_Project/Scripts/UI/HUD/StaggerBarUI.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;

public class StaggerBarUI : MonoBehaviour
{
    public StaggerComponent Target;
    Slider slider;

    public void Bind(StaggerComponent stagger, Slider ui)
    {
        Target = stagger;
        slider = ui;
    }

    void Update()
    {
        if (slider == null || Target == null)
            return;
        slider.maxValue = Target.MaxStagger;
        slider.value = Target.Current;
    }
}

```
