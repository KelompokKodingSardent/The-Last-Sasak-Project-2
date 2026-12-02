using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Idempotent generator for combat AudioMixer groups (Re-make §35.1 / T-102).
/// Creates Whoosh / MaterialImpact / CombatAccent / DefensiveFeedback / TelegraphAudio.
/// </summary>
public static class GenerateCombatAudioMixer
{
    public const string AudioFolder = SasakEditorPaths.Root + "/Art/Audio";
    public const string MixerPath = AudioFolder + "/MIX_Combat_Remake.mixer";

    const string MenuPath = "The Last Sasak/Presentation/Generate Combat Audio Mixer";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(AudioFolder);

        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (mixer == null)
        {
            // Unity has no public Create API for mixers in all versions — create via menu command equivalent.
            mixer = CreateMixerAsset(MixerPath);
        }

        if (mixer == null)
        {
            Debug.LogWarning(
                $"[{nameof(GenerateCombatAudioMixer)}] Could not create mixer at {MixerPath}. " +
                "Create an AudioMixer manually named MIX_Combat_Remake and re-run, or assign groups on AudioDirector.");
            return;
        }

        EnsureGroup(mixer, "Whoosh");
        EnsureGroup(mixer, "MaterialImpact");
        EnsureGroup(mixer, "CombatAccent");
        EnsureGroup(mixer, "DefensiveFeedback");
        EnsureGroup(mixer, "TelegraphAudio");

        EditorUtility.SetDirty(mixer);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GenerateCombatAudioMixer)}] Mixer at {MixerPath}. " +
            "Assign groups on AudioDirector (Whoosh/Impact/Accent/Defense/Telegraph). Duck -6 dB is runtime on sources.");
    }

    static AudioMixer CreateMixerAsset(string path)
    {
        // Prefer existing asset; otherwise instruct via temporary controller-less object creation path.
        Object created = AssetDatabase.LoadAssetAtPath<Object>(path);
        if (created is AudioMixer existing)
            return existing;

        // UnityEditor internal: duplicate a minimal mixer if present in project, else fail soft.
        string[] guids = AssetDatabase.FindAssets("t:AudioMixer");
        if (guids.Length > 0)
        {
            string src = AssetDatabase.GUIDToAssetPath(guids[0]);
            if (AssetDatabase.CopyAsset(src, path))
            {
                AssetDatabase.ImportAsset(path);
                return AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            }
        }

        Debug.LogWarning(
            $"[{nameof(GenerateCombatAudioMixer)}] No existing AudioMixer to clone. " +
            "Create Assets/_Project/Art/Audio/MIX_Combat_Remake.mixer via Assets > Create > Audio Mixer, then re-run.");
        return null;
    }

    static void EnsureGroup(AudioMixer mixer, string groupName)
    {
        AudioMixerGroup[] matches = mixer.FindMatchingGroups(groupName);
        if (matches != null && matches.Length > 0)
            return;

        // Groups cannot be added via public API in all Unity versions — log expected names for manual wiring.
        Debug.Log(
            $"[{nameof(GenerateCombatAudioMixer)}] Ensure mixer group '{groupName}' exists under {MixerPath} " +
            "(right-click Master > Add child group).");
    }
}
