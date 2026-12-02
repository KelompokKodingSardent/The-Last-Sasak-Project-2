using System.IO;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Definitions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice weapons (Re-make §13 / §25.1 / T-12).
/// Overwrites Keris design-sheet stats, creates Kujang, authors remake combo chains,
/// and marks non-VS catalog weapons as deferred for P2+.
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateVerticalSliceWeapons
{
    public const string WeaponsFolder = SasakEditorPaths.Weapons;
    public const string CombosFolder = SasakEditorPaths.CombatCombos;

    private const string MenuPath = "The Last Sasak/Data/Generate Vertical Slice Weapons";

    private const string KerisAssetPath = WeaponsFolder + "/WPN-001_Keris.asset";
    private const string KujangAssetPath = WeaponsFolder + "/WPN-015_Kujang.asset";

    // Absolute seed timings (seconds) scaled so Keris Light×4 + Heavy = 1.65s (§13.1).
    // Proportional to T-10 seed ratios (original sum 2.01s → scale 1.65/2.01).
    private const float KerisDurationScale = WeaponDefinitionSO.KerisTotalComboDurationSeconds / 2.01f;

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(WeaponsFolder);
        SasakEditorPaths.EnsureFolder(CombosFolder);

        AttackComboSO[] kerisChain = WriteKerisComboChain();
        AttackComboSO[] kujangChain = WriteKujangComboChain();

        WriteKerisWeapon(kerisChain);
        WriteKujangWeapon(kujangChain);
        MarkNonVerticalSliceWeaponsDeferred();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        WeaponDefinitionSO keris = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(KerisAssetPath);
        WeaponDefinitionSO kujang = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(KujangAssetPath);
        float kerisDps = keris != null ? keris.ComputeExpectedTheoreticalDps() : 0f;
        float kujangDps = kujang != null ? kujang.ComputeExpectedTheoreticalDps() : 0f;

        Debug.Log(
            $"[{nameof(GenerateVerticalSliceWeapons)}] VS weapons ready under {WeaponsFolder}. " +
            $"Keris expected DPS={kerisDps:F2} (sheet {WeaponDefinitionSO.KerisExpectedTheoreticalDps}). " +
            $"Kujang expected DPS={kujangDps:F2} (sheet {WeaponDefinitionSO.KujangExpectedTheoreticalDps}). " +
            $"Keris combo sum={SumDurations(kerisChain):F3}s / Kujang combo sum={SumDurations(kujangChain):F3}s.");
    }

    private static AttackComboSO[] WriteKerisComboChain()
    {
        AttackComboSO light1 = WriteScaledLight(
            "ATK-Keris_Light_01",
            "keris_light_01",
            startup: 0.08f, active: 0.12f, recovery: 0.18f,
            comboStartNormalized: 0.45f,
            lunge: 0.16f, hitstop: 0.03f, trauma: 0.45f,
            KerisDurationScale);

        AttackComboSO light2 = WriteScaledLight(
            "ATK-Keris_Light_02",
            "keris_light_02",
            startup: 0.07f, active: 0.11f, recovery: 0.17f,
            comboStartNormalized: 0.42f,
            lunge: 0.18f, hitstop: 0.03f, trauma: 0.50f,
            KerisDurationScale);

        AttackComboSO light3 = WriteScaledLight(
            "ATK-Keris_Light_03",
            "keris_light_03",
            startup: 0.07f, active: 0.12f, recovery: 0.16f,
            comboStartNormalized: 0.40f,
            lunge: 0.20f, hitstop: 0.035f, trauma: 0.55f,
            KerisDurationScale);

        AttackComboSO light4 = WriteScaledLight(
            "ATK-Keris_Light_04",
            "keris_light_04",
            startup: 0.06f, active: 0.13f, recovery: 0.16f,
            comboStartNormalized: 0.38f,
            lunge: 0.22f, hitstop: 0.04f, trauma: 0.60f,
            KerisDurationScale);

        AttackComboSO heavy = WriteScaledHeavy(
            "ATK-Keris_Heavy_Finisher",
            "keris_heavy_finisher",
            startup: 0.14f, active: 0.16f, recovery: 0.28f,
            comboStartNormalized: 0.70f,
            lunge: 0.35f, hitstop: 0.05f, trauma: 0.90f,
            KerisDurationScale);

        return new[] { light1, light2, light3, light4, heavy };
    }

    private static AttackComboSO[] WriteKujangComboChain()
    {
        // Absolute timings already sum to 1.75s (§13.1 Kujang total combo duration).
        AttackComboSO light1 = WriteScaledLight(
            "ATK-Kujang_Light_01",
            "kujang_light_01",
            startup: 0.12f, active: 0.16f, recovery: 0.22f,
            comboStartNormalized: 0.48f,
            lunge: 0.22f, hitstop: 0.04f, trauma: 0.55f,
            durationScale: 1f);

        AttackComboSO light2 = WriteScaledLight(
            "ATK-Kujang_Light_02",
            "kujang_light_02",
            startup: 0.11f, active: 0.17f, recovery: 0.24f,
            comboStartNormalized: 0.45f,
            lunge: 0.26f, hitstop: 0.045f, trauma: 0.65f,
            durationScale: 1f);

        AttackComboSO heavy = WriteScaledHeavy(
            "ATK-Kujang_Heavy_GroundSlam",
            "kujang_heavy_ground_slam",
            startup: 0.18f, active: 0.22f, recovery: 0.33f,
            comboStartNormalized: 0.72f,
            lunge: 0.18f, hitstop: 0.06f, trauma: 1.10f,
            durationScale: 1f);

        return new[] { light1, light2, heavy };
    }

    private static void WriteKerisWeapon(AttackComboSO[] remakeChain)
    {
        WeaponDefinitionSO weapon = SasakEditorPaths.LoadOrCreate<WeaponDefinitionSO>(KerisAssetPath);
        weapon.EditorConfigureRemakeVerticalSlice(
            id: "wpn-001",
            displayName: "Keris — Pusaka Sukarara",
            english: "Keris — Heirloom of Sukarara",
            type: WeaponType.Keris,
            origin: "Sasak / Lombok",
            itemRarity: ItemRarity.Uncommon,
            hpDamage: WeaponDefinitionSO.KerisBaseHpDamage,
            poiseDamage: WeaponDefinitionSO.KerisBasePoiseDamage,
            weaponRange: WeaponDefinitionSO.KerisAttackRangeMeters,
            angleDegrees: WeaponDefinitionSO.KerisAttackAngleDegrees,
            crit: WeaponDefinitionSO.KerisCritChance,
            critMult: WeaponDefinitionSO.KerisCritMultiplier,
            hits: WeaponDefinitionSO.KerisComboHits,
            comboDurationSeconds: WeaponDefinitionSO.KerisTotalComboDurationSeconds,
            finisher: WeaponFinisherKind.WindProjectile,
            projectileRange: WeaponDefinitionSO.KerisWindProjectileRangeMeters,
            aoeRadius: 0f,
            remakeChain: remakeChain,
            parry: ParryType.Quick,
            mechanic: "Precision 5-hit chain; fifth strike releases a straight wind wave (4.5 m).",
            activeName: "Angin Sukarara",
            activeDesc: "Fifth-hit wind projectile — baseline range 4.5 m (§13.2).",
            itemSource: "Vertical Slice starter / Level-Up Draft",
            lore: "LOR-W01",
            flavor: "Bilah pusaka Sukarara — cepat, sempit, dan memburu satu sasaran.",
            visualId: "Keris");

        EditorUtility.SetDirty(weapon);
    }

    private static void WriteKujangWeapon(AttackComboSO[] remakeChain)
    {
        WeaponDefinitionSO weapon = SasakEditorPaths.LoadOrCreate<WeaponDefinitionSO>(KujangAssetPath);
        weapon.EditorConfigureRemakeVerticalSlice(
            id: "wpn-015",
            displayName: "Kujang — Crescent Blade",
            english: "Kujang — Crescent Blade",
            type: WeaponType.Kujang,
            origin: "Sunda / West Java",
            itemRarity: ItemRarity.Uncommon,
            hpDamage: WeaponDefinitionSO.KujangBaseHpDamage,
            poiseDamage: WeaponDefinitionSO.KujangBasePoiseDamage,
            weaponRange: WeaponDefinitionSO.KujangAttackRangeMeters,
            angleDegrees: WeaponDefinitionSO.KujangAttackAngleDegrees,
            crit: WeaponDefinitionSO.KujangCritChance,
            critMult: WeaponDefinitionSO.KujangCritMultiplier,
            hits: WeaponDefinitionSO.KujangComboHits,
            comboDurationSeconds: WeaponDefinitionSO.KujangTotalComboDurationSeconds,
            finisher: WeaponFinisherKind.GroundSlam,
            projectileRange: 0f,
            aoeRadius: WeaponDefinitionSO.KujangGroundSlamRadiusMeters,
            remakeChain: remakeChain,
            parry: ParryType.Heavy,
            mechanic: "Heavy 3-hit cleave; third strike ground slam (radius 2.8 m).",
            activeName: "Pukulan Bumi",
            activeDesc: "Third-hit ground impact — baseline radius 2.8 m (§13.3).",
            itemSource: "Vertical Slice unlock / Level-Up Draft",
            lore: "LOR-W15",
            flavor: "Kujang sabit — lambat berkomitmen, luas memotong, kuat menghancurkan poise.",
            visualId: "Kujang");

        EditorUtility.SetDirty(weapon);
    }

    private static void MarkNonVerticalSliceWeaponsDeferred()
    {
        string[] guids = AssetDatabase.FindAssets("t:WeaponDefinitionSO", new[] { WeaponsFolder });
        int marked = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            WeaponDefinitionSO weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(path);
            if (weapon == null)
                continue;

            bool isVs =
                weapon.WeaponType == WeaponType.Keris ||
                weapon.WeaponType == WeaponType.Kujang ||
                path == KerisAssetPath ||
                path == KujangAssetPath;

            if (isVs)
                continue;

            weapon.EditorMarkDeferredBeyondVerticalSlice(true);
            EditorUtility.SetDirty(weapon);
            marked++;
        }

        Debug.Log($"[{nameof(GenerateVerticalSliceWeapons)}] Marked {marked} non-VS weapons deferredBeyondVerticalSlice.");
    }

    private static AttackComboSO WriteScaledLight(
        string fileName,
        string attackId,
        float startup,
        float active,
        float recovery,
        float comboStartNormalized,
        float lunge,
        float hitstop,
        float trauma,
        float durationScale)
    {
        float s = Mathf.Max(0.0001f, durationScale);
        AttackComboSO.BuildNormalizedPhases(
            startup * s, active * s, recovery * s,
            out float total, out Vector2 startupRange, out Vector2 activeRange);

        AttackComboSO.ComputeLightCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        return WriteComboAsset(
            fileName,
            attackId,
            AttackCategory.Light,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStartNormalized), 1f),
            dash,
            parry,
            CombatTaxonomy.LightAttackDamageMultiplier,
            CombatTaxonomy.LightAttackPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
    }

    private static AttackComboSO WriteScaledHeavy(
        string fileName,
        string attackId,
        float startup,
        float active,
        float recovery,
        float comboStartNormalized,
        float lunge,
        float hitstop,
        float trauma,
        float durationScale)
    {
        float s = Mathf.Max(0.0001f, durationScale);
        AttackComboSO.BuildNormalizedPhases(
            startup * s, active * s, recovery * s,
            out float total, out Vector2 startupRange, out Vector2 activeRange);

        AttackComboSO.ComputeHeavyCancelWindows(activeRange, out Vector2 dash, out Vector2 parry);

        return WriteComboAsset(
            fileName,
            attackId,
            AttackCategory.Heavy,
            total,
            startupRange,
            activeRange,
            new Vector2(Mathf.Clamp01(comboStartNormalized), 1f),
            dash,
            parry,
            CombatTaxonomy.HeavyFinisherDamageMultiplier,
            CombatTaxonomy.HeavyFinisherPoiseMultiplier,
            lunge,
            hitstop,
            trauma);
    }

    private static AttackComboSO WriteComboAsset(
        string fileName,
        string attackId,
        AttackCategory category,
        float totalDuration,
        Vector2 startup,
        Vector2 active,
        Vector2 combo,
        Vector2 dash,
        Vector2 parry,
        float damageMul,
        float poiseMul,
        float lunge,
        float hitstop,
        float trauma)
    {
        string path = Path.Combine(CombosFolder, fileName + ".asset").Replace('\\', '/');
        AttackComboSO asset = SasakEditorPaths.LoadOrCreate<AttackComboSO>(path);
        asset.EditorConfigure(
            attackId,
            category,
            totalDuration,
            startup,
            active,
            combo,
            dash,
            parry,
            damageMul,
            poiseMul,
            lunge,
            hitstop,
            trauma);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static float SumDurations(AttackComboSO[] chain)
    {
        if (chain == null)
            return 0f;

        float sum = 0f;
        for (int i = 0; i < chain.Length; i++)
        {
            if (chain[i] != null)
                sum += chain[i].TotalActionDuration;
        }

        return sum;
    }
}
