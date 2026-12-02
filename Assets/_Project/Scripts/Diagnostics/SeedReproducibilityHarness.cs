using TheLastSasak.Core;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Diagnostics
{
    /// <summary>
    /// §45.8 procedural reproducibility harness (T-82).
    /// Context-menu / Play-mode smoke check for identical RunSeed + GeneratorVersion.
    /// </summary>
    public sealed class SeedReproducibilityHarness : MonoBehaviour
    {
        [SerializeField] int testRunSeed = 42;
        [SerializeField] int biomeId = 1;
        [SerializeField] int zoneIndex;
        [SerializeField] int chunkIndex = 3;
        [SerializeField] bool runOnStart;

        void Start()
        {
            if (runOnStart)
                RunReproducibilityCheck();
        }

        [ContextMenu("Run Seed Reproducibility Check")]
        public void RunReproducibilityCheck()
        {
            bool hierarchyPass = SeedHierarchy.VerifyReproducibility(out string hierarchyReport);
            if (hierarchyPass)
                Debug.Log($"[TLS SeedHarness] {hierarchyReport}");
            else
                Debug.LogError($"[TLS SeedHarness] {hierarchyReport}");

            SeedHierarchy.Snapshot a = SeedHierarchy.Build(testRunSeed, biomeId, zoneIndex, chunkIndex, 0, 0);
            SeedHierarchy.Snapshot b = SeedHierarchy.Build(testRunSeed, biomeId, zoneIndex, chunkIndex, 0, 0);

            DeterministicRng rngA = SeedHierarchy.CreateRng(a.ChunkSeed);
            DeterministicRng rngB = SeedHierarchy.CreateRng(b.ChunkSeed);
            bool drawsMatch = true;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(128);
            sb.Append("[TLS SeedHarness] chunk draws:");
            for (int i = 0; i < 8; i++)
            {
                int va = rngA.Next(0, 1000);
                int vb = rngB.Next(0, 1000);
                sb.Append(' ').Append(va);
                if (va != vb)
                    drawsMatch = false;
            }

            SeedHierarchy.Snapshot lootPerturb = SeedHierarchy.Build(
                testRunSeed, biomeId, zoneIndex, chunkIndex, encounterIndex: 0, lootIndex: 77);
            bool lootSafe = lootPerturb.ChunkSeed == a.ChunkSeed && lootPerturb.EncounterSeed == a.EncounterSeed;

            if (drawsMatch && lootSafe)
            {
                Debug.Log($"{sb} | lootPerturbIsolated=true | PASS");
            }
            else
            {
                Debug.LogError(
                    $"{sb} | drawsMatch={drawsMatch} lootPerturbIsolated={lootSafe} | FAIL");
            }

            if (RunDirector.Instance != null)
            {
                Debug.Log($"[TLS SeedHarness] RunDirector: {RunDirector.Instance.SeedAlgorithmDiagnostics}");
            }
        }
    }
}
