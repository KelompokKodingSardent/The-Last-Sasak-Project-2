using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Progression;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice Jampi / Stamp / Weapon Evolution catalogs
/// (Re-make §25.2–25.3 / §26.1–26.3 / §46.4 / T-18).
/// Batch-generates Level 1–5 Jampi (incl. Angin Rinjani, Bara Tambora),
/// Stamps (Pembelah, Penghancur), Evolutions (Keris Nagasasra Badai, Kujang Kawah Merah).
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateJampiStampEvolutionDatabase
{
    public const string ProgressionFolder = SasakEditorPaths.DataRoot + "/Progression";
    public const string JampiFolder = ProgressionFolder + "/Jampi";
    public const string StampsFolder = ProgressionFolder + "/Stamps";
    public const string EvolutionsFolder = ProgressionFolder + "/Evolutions";

    private const string MenuPath = "The Last Sasak/Data/Generate Jampi Stamp Evolution Database";

    private const string AnginRinjaniPath = JampiFolder + "/JMP-VS_Angin_Rinjani.asset";
    private const string BaraTamboraPath = JampiFolder + "/JMP-VS_Bara_Tambora.asset";
    private const string LangkahAnginPath = JampiFolder + "/JMP-VS_Langkah_Angin.asset";
    private const string KulitBajaPath = JampiFolder + "/JMP-VS_Kulit_Baja.asset";
    private const string RitmePedangPath = JampiFolder + "/JMP-VS_Ritme_Pedang.asset";

    private const string PembelahPath = StampsFolder + "/STP-VS_Pembelah.asset";
    private const string PenghancurPath = StampsFolder + "/STP-VS_Penghancur.asset";

    private const string NagasasraPath = EvolutionsFolder + "/EVO-VS_Keris_Nagasasra_Badai.asset";
    private const string KawahMerahPath = EvolutionsFolder + "/EVO-VS_Kujang_Kawah_Merah.asset";

    private const string KerisWeaponId = "wpn-001";
    private const string KujangWeaponId = "wpn-015";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(ProgressionFolder);
        SasakEditorPaths.EnsureFolder(JampiFolder);
        SasakEditorPaths.EnsureFolder(StampsFolder);
        SasakEditorPaths.EnsureFolder(EvolutionsFolder);

        JampiDefinitionSO angin = WriteAnginRinjani();
        JampiDefinitionSO bara = WriteBaraTambora();
        WriteLangkahAngin();
        WriteKulitBaja();
        WriteRitmePedang();

        StampDefinitionSO pembelah = WritePembelah();
        StampDefinitionSO penghancur = WritePenghancur();

        WeaponEvolutionDefinitionSO nagasasra = WriteNagasasraBadai(angin);
        WeaponEvolutionDefinitionSO kawah = WriteKawahMerah(bara);

        // Cross-link evolution ids onto required Jampi after evolution assets exist.
        LinkJampiEvolution(angin, nagasasra);
        LinkJampiEvolution(bara, kawah);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        bool guaranteeSample = nagasasra != null && nagasasra.ShouldOfferGuaranteedJampiDraft(
            KerisWeaponId, WeaponType.Keris, weaponLevel: 7, ownsRequiredJampi: false,
            EvolutionAltarSite.RelicAltarZoneII);

        Debug.Log(
            $"[{nameof(GenerateJampiStampEvolutionDatabase)}] Progression DB under {ProgressionFolder}. " +
            $"Jampi: Angin={angin?.JampiId} Bara={bara?.JampiId} (+3 utility). " +
            $"Stamps: Pembelah wind={pembelah?.WindProjectileRangeMeters:F1}m " +
            $"Penghancur poise=+{(penghancur?.PoiseDamageBonus ?? 0f) * 100f:F0}% " +
            $"(max slots={StampDefinitionSO.RemakeMaxEquippedSlots}). " +
            $"Evo: {nagasasra?.DisplayName} / {kawah?.DisplayName} " +
            $"(req Lv.{WeaponEvolutionDefinitionSO.RemakeRequiredWeaponLevel}; " +
            $"guaranteeDraftSample={guaranteeSample}).");
    }

    private static JampiDefinitionSO WriteAnginRinjani()
    {
        JampiDefinitionSO jampi = SasakEditorPaths.LoadOrCreate<JampiDefinitionSO>(AnginRinjaniPath);
        Undo.RecordObject(jampi, "Apply Remake Jampi Angin Rinjani");

        JampiLevelEffect[] effects = JampiDefinitionSO.BuildLinearLevelEffects(
            effectVerb: "Angin Rinjani — wind affinity / lightning chain synergy",
            level1Primary: 0.04f,
            level5Primary: 0.12f,
            StatType.AttackDamage,
            ModifierOperation.Multiplicative);

        // Annotate elemental progression text.
        for (int i = 0; i < effects.Length; i++)
        {
            effects[i].EffectDescription =
                $"Wind/lightning affinity Lv.{effects[i].Level}: +{effects[i].PrimaryValue * 100f:F0}% Attack Damage. " +
                "Required for Keris Nagasasra Badai (§26.2).";
            effects[i].SecondaryValue = effects[i].Level; // chain depth hint
        }

        jampi.EditorConfigureRemake(
            id: "jmp.vs.angin.rinjani",
            name: "Angin Rinjani",
            itemRarity: ItemRarity.Rare,
            category: JampiDesignCategory.Elemental,
            desc: "Jampi angin puncak Rinjani — affinity kilat berantai. Evolution component for Keris (§26.2).",
            weaponIds: new[] { KerisWeaponId },
            weaponTypes: new[] { WeaponType.Keris },
            linkedEvolutionId: "evo.vs.keris.nagasasra.badai",
            evolutionRequired: true,
            draftWeight: 1.25f,
            affinity: AnomalyElement.Petir,
            effects: effects);

        EditorUtility.SetDirty(jampi);
        return jampi;
    }

    private static JampiDefinitionSO WriteBaraTambora()
    {
        JampiDefinitionSO jampi = SasakEditorPaths.LoadOrCreate<JampiDefinitionSO>(BaraTamboraPath);
        Undo.RecordObject(jampi, "Apply Remake Jampi Bara Tambora");

        JampiLevelEffect[] effects = JampiDefinitionSO.BuildLinearLevelEffects(
            effectVerb: "Bara Tambora — volcanic fire affinity",
            level1Primary: 0.04f,
            level5Primary: 0.12f,
            StatType.AttackDamage,
            ModifierOperation.Multiplicative);

        for (int i = 0; i < effects.Length; i++)
        {
            effects[i].EffectDescription =
                $"Volcanic fire affinity Lv.{effects[i].Level}: +{effects[i].PrimaryValue * 100f:F0}% Attack Damage. " +
                "Required for Kujang Kawah Merah (§26.2).";
            effects[i].SecondaryValue = CombatTaxonomy.BaraDamagePerSecond * (0.5f + 0.125f * effects[i].Level);
        }

        jampi.EditorConfigureRemake(
            id: "jmp.vs.bara.tambora",
            name: "Bara Tambora",
            itemRarity: ItemRarity.Rare,
            category: JampiDesignCategory.Elemental,
            desc: "Jampi bara gunung Tambora — leave heat in every cut. Evolution component for Kujang (§26.2).",
            weaponIds: new[] { KujangWeaponId },
            weaponTypes: new[] { WeaponType.Kujang },
            linkedEvolutionId: "evo.vs.kujang.kawah.merah",
            evolutionRequired: true,
            draftWeight: 1.25f,
            affinity: AnomalyElement.Bara,
            effects: effects);

        EditorUtility.SetDirty(jampi);
        return jampi;
    }

    private static void WriteLangkahAngin()
    {
        JampiDefinitionSO jampi = SasakEditorPaths.LoadOrCreate<JampiDefinitionSO>(LangkahAnginPath);
        Undo.RecordObject(jampi, "Apply Remake Jampi Langkah Angin");

        jampi.EditorConfigureRemake(
            id: "jmp.vs.langkah.angin",
            name: "Langkah Angin",
            itemRarity: ItemRarity.Common,
            category: JampiDesignCategory.Movement,
            desc: "Movement Jampi — stride faster between engagements (§25.2 non-damage category).",
            weaponIds: System.Array.Empty<string>(),
            weaponTypes: System.Array.Empty<WeaponType>(),
            linkedEvolutionId: string.Empty,
            evolutionRequired: false,
            draftWeight: 1.1f,
            affinity: AnomalyElement.None,
            effects: JampiDefinitionSO.BuildLinearLevelEffects(
                "Move Speed",
                level1Primary: 0.03f,
                level5Primary: 0.10f,
                StatType.MoveSpeed,
                ModifierOperation.Multiplicative));

        EditorUtility.SetDirty(jampi);
    }

    private static void WriteKulitBaja()
    {
        JampiDefinitionSO jampi = SasakEditorPaths.LoadOrCreate<JampiDefinitionSO>(KulitBajaPath);
        Undo.RecordObject(jampi, "Apply Remake Jampi Kulit Baja");

        jampi.EditorConfigureRemake(
            id: "jmp.vs.kulit.baja",
            name: "Kulit Baja",
            itemRarity: ItemRarity.Uncommon,
            category: JampiDesignCategory.Survival,
            desc: "Survival Jampi — raises Maximum HP (§25.2 non-damage category).",
            weaponIds: System.Array.Empty<string>(),
            weaponTypes: System.Array.Empty<WeaponType>(),
            linkedEvolutionId: string.Empty,
            evolutionRequired: false,
            draftWeight: 1.0f,
            affinity: AnomalyElement.None,
            effects: JampiDefinitionSO.BuildLinearLevelEffects(
                "Maximum HP",
                level1Primary: 5f,
                level5Primary: 20f,
                StatType.MaxHealth,
                ModifierOperation.Additive));

        EditorUtility.SetDirty(jampi);
    }

    private static void WriteRitmePedang()
    {
        JampiDefinitionSO jampi = SasakEditorPaths.LoadOrCreate<JampiDefinitionSO>(RitmePedangPath);
        Undo.RecordObject(jampi, "Apply Remake Jampi Ritme Pedang");

        jampi.EditorConfigureRemake(
            id: "jmp.vs.ritme.pedang",
            name: "Ritme Pedang",
            itemRarity: ItemRarity.Uncommon,
            category: JampiDesignCategory.AttackBehavior,
            desc: "Attack-behavior Jampi — raises Attack Speed (§25.2 non-damage category).",
            weaponIds: System.Array.Empty<string>(),
            weaponTypes: System.Array.Empty<WeaponType>(),
            linkedEvolutionId: string.Empty,
            evolutionRequired: false,
            draftWeight: 1.05f,
            affinity: AnomalyElement.None,
            effects: JampiDefinitionSO.BuildLinearLevelEffects(
                "Attack Speed",
                level1Primary: 0.03f,
                level5Primary: 0.10f,
                StatType.AttackSpeed,
                ModifierOperation.Multiplicative));

        EditorUtility.SetDirty(jampi);
    }

    private static StampDefinitionSO WritePembelah()
    {
        StampDefinitionSO stamp = SasakEditorPaths.LoadOrCreate<StampDefinitionSO>(PembelahPath);
        Undo.RecordObject(stamp, "Apply Remake Stamp Pembelah");

        stamp.EditorConfigureRemake(
            id: "stp.vs.pembelah",
            name: "Stamp Pembelah",
            itemRarity: ItemRarity.Rare,
            desc: "Adds a wind projectile to a configured weapon attack (§25.3).",
            kind: StampEffectKind.WindProjectile,
            poiseBonus: 0f,
            windRange: 4.5f,
            windDamage: 18f,
            attackId: "configured_weapon_attack",
            dinarCost: 60);

        EditorUtility.SetDirty(stamp);
        return stamp;
    }

    private static StampDefinitionSO WritePenghancur()
    {
        StampDefinitionSO stamp = SasakEditorPaths.LoadOrCreate<StampDefinitionSO>(PenghancurPath);
        Undo.RecordObject(stamp, "Apply Remake Stamp Penghancur");

        stamp.EditorConfigureRemake(
            id: "stp.vs.penghancur",
            name: "Stamp Penghancur",
            itemRarity: ItemRarity.Rare,
            desc: "Adds +50% Poise Damage (§25.3).",
            kind: StampEffectKind.PoiseDamageBonus,
            poiseBonus: StampDefinitionSO.RemakePenghancurPoiseDamageBonus,
            windRange: 0f,
            windDamage: 0f,
            attackId: string.Empty,
            dinarCost: 60);

        EditorUtility.SetDirty(stamp);
        return stamp;
    }

    private static WeaponEvolutionDefinitionSO WriteNagasasraBadai(JampiDefinitionSO anginRinjani)
    {
        WeaponEvolutionDefinitionSO evo = SasakEditorPaths.LoadOrCreate<WeaponEvolutionDefinitionSO>(NagasasraPath);
        Undo.RecordObject(evo, "Apply Remake Evolution Keris Nagasasra Badai");

        evo.EditorConfigureRemake(
            id: "evo.vs.keris.nagasasra.badai",
            name: "Keris Nagasasra Badai",
            desc: "Keris Lv.7 + Jampi Angin Rinjani at an authorized Evolution Altar (§26.1–26.2).",
            summary: "Weapon thrusts summon chained lightning.",
            weaponId: KerisWeaponId,
            weaponType: WeaponType.Keris,
            jampi: anginRinjani,
            jampiId: "jmp.vs.angin.rinjani",
            kind: WeaponEvolutionEffectKind.ChainedLightningThrusts,
            primary: 28f,
            secondary: 4f);

        EditorUtility.SetDirty(evo);
        return evo;
    }

    private static WeaponEvolutionDefinitionSO WriteKawahMerah(JampiDefinitionSO baraTambora)
    {
        WeaponEvolutionDefinitionSO evo = SasakEditorPaths.LoadOrCreate<WeaponEvolutionDefinitionSO>(KawahMerahPath);
        Undo.RecordObject(evo, "Apply Remake Evolution Kujang Kawah Merah");

        evo.EditorConfigureRemake(
            id: "evo.vs.kujang.kawah.merah",
            name: "Kujang Kawah Merah",
            desc: "Kujang Lv.7 + Jampi Bara Tambora at an authorized Evolution Altar (§26.1–26.2).",
            summary: "Weapon attacks leave explosive lava fractures.",
            weaponId: KujangWeaponId,
            weaponType: WeaponType.Kujang,
            jampi: baraTambora,
            jampiId: "jmp.vs.bara.tambora",
            kind: WeaponEvolutionEffectKind.ExplosiveLavaFractures,
            primary: 32f,
            secondary: 2.5f);

        EditorUtility.SetDirty(evo);
        return evo;
    }

    private static void LinkJampiEvolution(JampiDefinitionSO jampi, WeaponEvolutionDefinitionSO evo)
    {
        if (jampi == null || evo == null)
            return;

        Undo.RecordObject(jampi, "Link Jampi Evolution Id");
        jampi.EditorConfigureRemake(
            id: jampi.JampiId,
            name: jampi.DisplayName,
            itemRarity: jampi.Rarity,
            category: jampi.DesignCategory,
            desc: jampi.Description,
            weaponIds: jampi.CompatibleWeaponIds,
            weaponTypes: jampi.CompatibleWeaponTypes,
            linkedEvolutionId: evo.EvolutionId,
            evolutionRequired: true,
            draftWeight: jampi.DraftAppearanceWeight,
            affinity: jampi.ElementalAffinity,
            effects: jampi.LevelEffects);
        EditorUtility.SetDirty(jampi);
    }
}
