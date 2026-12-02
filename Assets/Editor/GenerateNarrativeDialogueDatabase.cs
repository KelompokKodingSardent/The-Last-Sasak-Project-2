using TheLastSasak.EditorTools;
using TheLastSasak.Narrative;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for 17 Memory Fragments + Wanara boss dialogues (Re-make §39.2–39.3 / T-103).
/// </summary>
public static class GenerateNarrativeDialogueDatabase
{
    public const string NarrativeFolder = SasakEditorPaths.DataRoot + "/Narrative";
    public const string FragmentsFolder = NarrativeFolder + "/MemoryFragments";
    public const string BossFolder = NarrativeFolder + "/BossDialogue";

    const string MenuPath = "The Last Sasak/Data/Generate Narrative Dialogue Database";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(NarrativeFolder);
        SasakEditorPaths.EnsureFolder(FragmentsFolder);
        SasakEditorPaths.EnsureFolder(BossFolder);

        for (int i = 1; i <= MemoryFragmentSO.TotalCount; i++)
        {
            string path = $"{FragmentsFolder}/MEM-VS_{i:00}.asset";
            MemoryFragmentSO fragment = AssetDatabase.LoadAssetAtPath<MemoryFragmentSO>(path);
            if (fragment == null)
            {
                fragment = ScriptableObject.CreateInstance<MemoryFragmentSO>();
                AssetDatabase.CreateAsset(fragment, path);
            }

            fragment.EditorApplyBaseline(i);
            EditorUtility.SetDirty(fragment);
        }

        BossDialogueSO pre = WriteBossDialogue(
            $"{BossFolder}/DLG-VS_Wanara_Pre.asset",
            BossDialogueTiming.PreEncounter);
        BossDialogueSO post = WriteBossDialogue(
            $"{BossFolder}/DLG-VS_Wanara_Post.asset",
            BossDialogueTiming.PostEncounter);

        CutsceneSequence legacy = AssetDatabase.LoadAssetAtPath<CutsceneSequence>(
            "Assets/_Project/Data/Cutscene/Cutscene_Bos_01.asset");
        if (pre != null && legacy != null)
        {
            SerializedObject so = new SerializedObject(pre);
            so.FindProperty("legacyCutsceneSequence").objectReferenceValue = legacy;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pre);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GenerateNarrativeDialogueDatabase)}] {MemoryFragmentSO.TotalCount} fragments under {FragmentsFolder}; " +
            $"Wanara Pre={pre?.DialogueId} Post={post?.DialogueId}. Assign on DialogueDirector; " +
            "Cutscene_Bos_01 consumers route via DialogueDirector.TryPlayLegacyBos01 / TryPlayWanaraPreEncounter.");
    }

    static BossDialogueSO WriteBossDialogue(string path, BossDialogueTiming timing)
    {
        BossDialogueSO dialogue = AssetDatabase.LoadAssetAtPath<BossDialogueSO>(path);
        if (dialogue == null)
        {
            dialogue = ScriptableObject.CreateInstance<BossDialogueSO>();
            AssetDatabase.CreateAsset(dialogue, path);
        }

        dialogue.EditorApplyWanaraBaseline(timing);
        EditorUtility.SetDirty(dialogue);
        return dialogue;
    }
}
