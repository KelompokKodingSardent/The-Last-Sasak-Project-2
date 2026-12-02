using System;
using UnityEngine;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;

/// <summary>
/// Legacy roguelike playstyle artifact template (pre-remake).
/// <para>
/// <b>Deprecated (T-16 / Re-make §15):</b> Vertical Slice Active Artifacts are authored on
/// <see cref="ArtifactDefinitionSO"/> (<see cref="ActiveArtifactKind.GendangBeleq"/>,
/// <see cref="ActiveArtifactKind.PerisaiSasak"/>). Do not create new <see cref="GameplayArtifactSO"/>
/// assets. Prefer <see cref="ArtifactDefinitionSO"/> for all remake equip / activation paths.
/// </para>
/// Kept compiling so any lingering editor/test references resolve until assets are purged.
/// </summary>
[Obsolete(
    "T-16: Use ArtifactDefinitionSO + ActiveArtifactKind (Gendang Beleq / Perisai Sasak). " +
    "GameplayArtifactSO is a legacy playstyle template and is deferred beyond Vertical Slice.")]
public enum ArtifactPlaystyleType
{
    AggressiveCombo,    // Kombo beruntun meningkatkan damage secara progresif
    ParryCounter,       // Parry menghasilkan bonus stagger besar + buff serangan balik
    DodgeMobility,      // Dodge memberikan burst damage counter sementara
    StaggerBreaker,     // Damage ekstra besar ke musuh yang sedang Staggered
    CriticalExecution,  // Bonus critical saat menyerang dari belakang / saat musuh recovery
    SoulRecovery        // Memulihkan HP saat membunuh musuh atau menyelesaikan ruangan
}

/// <inheritdoc cref="ArtifactPlaystyleType"/>
[Obsolete(
    "T-16: Remake Active Artifacts live on ArtifactDefinitionSO (ActiveArtifactKind). " +
    "This ScriptableObject is legacy-only and must not be used for VS equip slots.")]
[CreateAssetMenu(fileName = "NewGameplayArtifact", menuName = "TLS/Roguelike/Gameplay Artifact (Legacy Deprecated)")]
public class GameplayArtifactSO : ScriptableObject
{
    [Header("Identitas Artefak (Legacy)")]
    public string ArtifactName = "Sangkep Counter Crest";
    [TextArea(2, 3)] public string Description = "Sukses Parry memicu ledakan stagger dan memperkuat serangan berikutnya.";
    public ArtifactPlaystyleType Playstyle = ArtifactPlaystyleType.ParryCounter;

    [Header("Bonus Dasar (Opsional)")]
    [Min(0.5f)] public float BaseDamageMultiplier = 1.0f;
    public float MaxHealthBonus = 0f;

    [Header("Parry & Dodge Counter")]
    public float ParryBonusStagger = 0f;
    [Min(1f)] public float CounterDamageMultiplier = 1.0f;
    public float CounterWindowDuration = 2.5f;

    [Header("Aggressive Combo")]
    [Range(0f, 0.5f)] public float ComboDamagePerStack = 0f;
    [Min(1)] public int MaxComboStacks = 5;
    public float ComboResetTime = 3.0f;

    [Header("Stagger & Critical Execution")]
    [Min(1f)] public float StaggeredTargetDamageMultiplier = 1.0f;
    [Min(1f)] public float BackstabOrRecoveryCritMultiplier = 1.0f;

    [Header("Recovery")]
    public float HealOnKill = 0f;
    public float HealOnRoomClear = 0f;

    /// <summary>
    /// Always true — remake Active Artifact authority is <see cref="ArtifactDefinitionSO"/>.
    /// </summary>
    public bool IsDeferredBeyondVerticalSlice => true;

    /// <summary>
    /// Attempts to map a legacy playstyle onto a remake <see cref="ActiveArtifactKind"/>.
    /// No legacy playstyle maps 1:1 onto Gendang Beleq / Perisai Sasak — always returns false.
    /// Prefer generating VS assets via <c>The Last Sasak/Data/Generate Vertical Slice Artifacts</c>.
    /// </summary>
    public static bool TryMapPlaystyleToActiveKind(ArtifactPlaystyleType playstyle, out ActiveArtifactKind kind)
    {
        // Legacy playstyles were passive/counter templates, not §15 Active Artifacts.
        _ = playstyle;
        kind = ActiveArtifactKind.None;
        return false;
    }

    /// <summary>
    /// Bridge note for tooling: remake Active Artifact slot count (§15.1).
    /// </summary>
    public static int RemakeActiveArtifactSlotCount => ArtifactDefinitionSO.RemakeActiveArtifactSlotCount;

    [Obsolete("T-16: Create ArtifactDefinitionSO via Generate Vertical Slice Artifacts MenuItem instead.")]
    public static GameplayArtifactSO CreateRuntime(ArtifactPlaystyleType style)
    {
        GameplayArtifactSO art = CreateInstance<GameplayArtifactSO>();
        art.Playstyle = style;

        switch (style)
        {
            case ArtifactPlaystyleType.AggressiveCombo:
                art.ArtifactName = "Keris Ritme Beruntun";
                art.Description = "Setiap serangan beruntun menambah +12% damage hingga 5 tumpukan.";
                art.ComboDamagePerStack = 0.12f;
                art.MaxComboStacks = 5;
                art.ComboResetTime = 3.2f;
                break;

            case ArtifactPlaystyleType.ParryCounter:
                art.ArtifactName = "Perisai Pantul Sasak";
                art.Description = "Parry menambah +40 Stagger dan +50% damage selama 2.5 detik.";
                art.ParryBonusStagger = 40f;
                art.CounterDamageMultiplier = 1.50f;
                art.CounterWindowDuration = 2.5f;
                break;

            case ArtifactPlaystyleType.DodgeMobility:
                art.ArtifactName = "Gelang Langkah Angin";
                art.Description = "Dodge mengaktifkan serangan balik +40% damage selama 2.2 detik.";
                art.CounterDamageMultiplier = 1.40f;
                art.CounterWindowDuration = 2.2f;
                break;

            case ArtifactPlaystyleType.StaggerBreaker:
                art.ArtifactName = "Gada Pemecah Pertahanan";
                art.Description = "Menghasilkan +45% damage terhadap musuh yang sedang Staggered.";
                art.StaggeredTargetDamageMultiplier = 1.45f;
                break;

            case ArtifactPlaystyleType.CriticalExecution:
                art.ArtifactName = "Taring Senyap";
                art.Description = "Serangan dari belakang atau saat musuh Recovery menghasilkan 1.75x Critical.";
                art.BackstabOrRecoveryCritMultiplier = 1.75f;
                break;

            case ArtifactPlaystyleType.SoulRecovery:
                art.ArtifactName = "Jimat Hisap Jiwa";
                art.Description = "Memulihkan 6 HP setiap mengalahkan musuh dan 15 HP saat ruangan selesai.";
                art.HealOnKill = 6f;
                art.HealOnRoomClear = 15f;
                break;
        }

        return art;
    }
}
