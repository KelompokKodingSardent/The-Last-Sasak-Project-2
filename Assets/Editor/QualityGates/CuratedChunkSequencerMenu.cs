using System.Collections.Generic;
using System.Text;
using TheLastSasak.World;
using TheLastSasak.World.Generation;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.Editor.QualityGates
{
    /// <summary>
    /// T-128 — Validate §44.4 curated fallback sequencer readiness.
    /// </summary>
    public static class CuratedChunkSequencerMenu
    {
        const string MenuValidate =
            "The Last Sasak/Quality Gates/T-128 Validate Curated Chunk Sequencer";
        const string MenuForceCurated =
            "The Last Sasak/Quality Gates/T-128 Force Curated Fallback On Active Generator";

        [MenuItem(MenuValidate)]
        public static void ValidateSequencer()
        {
            var sb = new StringBuilder(512);
            sb.AppendLine("[T-128] Curated Chunk Sequencer (§44.4)");

            ChunkMapGenerator generator = Object.FindFirstObjectByType<ChunkMapGenerator>();
            var library = new List<ChunkMetadataSO>();

            if (generator != null && generator.ChunkLibrary != null)
            {
                for (int i = 0; i < generator.ChunkLibrary.Count; i++)
                {
                    if (generator.ChunkLibrary[i] != null)
                        library.Add(generator.ChunkLibrary[i]);
                }
            }

            if (library.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:ChunkMetadataSO", new[] { "Assets/_Project/Data" });
                for (int i = 0; i < guids.Length; i++)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<ChunkMetadataSO>(
                        AssetDatabase.GUIDToAssetPath(guids[i]));
                    if (asset != null)
                        library.Add(asset);
                }

                sb.AppendLine($"Loaded {library.Count} ChunkMetadataSO from project Data (no scene generator library).");
            }
            else
            {
                sb.AppendLine($"Using scene ChunkMapGenerator library ({library.Count} entries).");
            }

            var sequencer = new CuratedChunkSequencer();
            var resolved = new List<ChunkMetadataSO>(10);
            bool ok = sequencer.TryResolveSequence(
                library,
                null, null, null, null, null, null,
                resolved,
                out string failure);

            if (!ok)
            {
                // Still report default build for diagnostics.
                CuratedChunkSequencer.BuildDefaultSequence(
                    library, null, null, null, null, null, null, resolved);
                ok = CuratedChunkSequencer.ValidateSequence(resolved, out failure);
            }

            if (ok)
            {
                sb.AppendLine($"PASS — curated route length {resolved.Count} (target 8–10) from shared library.");
                for (int i = 0; i < resolved.Count; i++)
                {
                    ChunkMetadataSO c = resolved[i];
                    sb.Append("  ").Append(i).Append(": ")
                        .Append(c != null ? c.ChunkID : "(null)")
                        .Append(" [").Append(c != null ? c.EncounterTag.ToString() : "?")
                        .AppendLine("]");
                }

                Debug.Log(sb.ToString());
            }
            else
            {
                sb.AppendLine("FAIL — " + failure);
                Debug.LogError(sb.ToString());
            }

            if (generator != null)
            {
                bool ready = generator.IsCuratedFallbackReady(out string detail);
                Debug.Log(ready
                    ? "[T-128] Scene generator curated ready: " + detail
                    : "[T-128] Scene generator curated NOT ready: " + detail);
            }

            EditorUtility.DisplayDialog(
                "T-128 Curated Chunk Sequencer",
                ok
                    ? $"Curated fallback ready ({resolved.Count} chunks from shared library)."
                    : "Curated fallback NOT ready — see Console.",
                "OK");
        }

        [MenuItem(MenuForceCurated)]
        public static void ForceCuratedOnActiveGenerator()
        {
            ChunkMapGenerator generator = Object.FindFirstObjectByType<ChunkMapGenerator>();
            if (generator == null)
            {
                EditorUtility.DisplayDialog(
                    "T-128",
                    "No ChunkMapGenerator in the active scene. Open Level1_VerticalSlice or Hub first.",
                    "OK");
                return;
            }

            Undo.RecordObject(generator, "Force Curated Fallback");
            generator.ForceCuratedFallbackOnly(true);
            EditorUtility.SetDirty(generator);
            Debug.Log("[T-128] ChunkMapGenerator.ForceCuratedFallbackOnly(true) — procedural skipped; §44.4 curated route used.");
        }
    }
}
