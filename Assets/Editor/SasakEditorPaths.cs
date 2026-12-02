using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.EditorTools
{
    public static class SasakEditorPaths
    {
        public const string Root = "Assets/_Project";
        public const string DataRoot = Root + "/Data";
        public const string Levels = DataRoot + "/Levels";
        public const string Weapons = DataRoot + "/Weapons";
        public const string Armors = DataRoot + "/Armors";
        public const string Artifacts = DataRoot + "/Artifacts";
        public const string Enemies = DataRoot + "/Enemies";
        public const string Bosses = DataRoot + "/Bosses";
        public const string Economy = DataRoot + "/Economy";
        public const string Materials = Root + "/Art/GreyboxMaterials";
        public const string Prefabs = Root + "/Prefabs/Greybox";
        public const string ScenesGreybox = Root + "/Scenes/Greybox";

        public static readonly string[] AllFolders =
        {
            Root,
            DataRoot,
            Levels,
            Weapons,
            Armors,
            Artifacts,
            Enemies,
            Bosses,
            Economy,
            Materials,
            Prefabs,
            ScenesGreybox,
            Root + "/Scripts/Data",
            Root + "/Scripts/Combat"
        };

        public static void EnsureFolders()
        {
            foreach (string folder in AllFolders)
                EnsureFolder(folder);
            AssetDatabase.Refresh();
        }

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
                return existing;

            EnsureFolder(Path.GetDirectoryName(assetPath)?.Replace('\\', '/'));
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        public static Material LoadOrCreateUrpMaterial(string assetPath, Color color, bool emission = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("HDRP/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            if (mat == null)
            {
                EnsureFolder(Path.GetDirectoryName(assetPath)?.Replace('\\', '/'));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);

            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", color * 1.5f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
