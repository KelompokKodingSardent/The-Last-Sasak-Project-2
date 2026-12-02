using UnityEditor;
using UnityEngine;

namespace TheLastSasak.EditorTools
{
    public static class SasakFolderMaterialSetup
    {
        [MenuItem("Tools/The Last Sasak/1. Setup Folders & Materials")]
        public static void Execute()
        {
            SasakEditorPaths.EnsureFolders();

            SasakEditorPaths.LoadOrCreateUrpMaterial(
                SasakEditorPaths.Materials + "/M_Grey_Structure.mat",
                new Color(0.28f, 0.28f, 0.3f, 1f));

            SasakEditorPaths.LoadOrCreateUrpMaterial(
                SasakEditorPaths.Materials + "/M_Red_Hazard.mat",
                new Color(0.95f, 0.15f, 0.08f, 1f),
                emission: true);

            SasakEditorPaths.LoadOrCreateUrpMaterial(
                SasakEditorPaths.Materials + "/M_Yellow_Item.mat",
                new Color(0.95f, 0.82f, 0.15f, 1f),
                emission: true);

            SasakEditorPaths.LoadOrCreateUrpMaterial(
                SasakEditorPaths.Materials + "/M_Green_Player.mat",
                new Color(0.2f, 0.75f, 0.35f, 1f));

            SasakEditorPaths.LoadOrCreateUrpMaterial(
                SasakEditorPaths.Materials + "/M_Blue_Interactable.mat",
                new Color(0.2f, 0.45f, 0.95f, 1f),
                emission: true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TLS] Folders & greybox materials ready.");
        }
    }
}
