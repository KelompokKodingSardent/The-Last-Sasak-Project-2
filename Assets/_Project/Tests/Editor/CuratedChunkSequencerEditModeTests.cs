#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using TheLastSasak.Data;
using TheLastSasak.World;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Tests.Editor
{
    /// <summary>T-128 — curated fallback sequencer contracts (§44.4).</summary>
    public sealed class CuratedChunkSequencerEditModeTests
    {
        [Test]
        public void TargetLength_MatchesStoryLevelBounds()
        {
            Assert.AreEqual(CombatTaxonomy.StoryLevelChunkInstanceMin, CuratedChunkSequencer.TargetMinChunks);
            Assert.AreEqual(CombatTaxonomy.StoryLevelChunkInstanceMax, CuratedChunkSequencer.TargetMaxChunks);
        }

        [Test]
        public void ValidateSequence_RejectsEmpty()
        {
            bool ok = CuratedChunkSequencer.ValidateSequence(new List<ChunkMetadataSO>(), out string reason);
            Assert.IsFalse(ok);
            Assert.IsFalse(string.IsNullOrEmpty(reason));
        }

        [Test]
        public void ExplicitSequence_MustComeFromSharedLibrary()
        {
            var libChunk = ScriptableObject.CreateInstance<ChunkMetadataSO>();
            var foreign = ScriptableObject.CreateInstance<ChunkMetadataSO>();
            try
            {
                var sequencer = new CuratedChunkSequencer();
                sequencer.SetExplicitSequence(new[] { foreign });
                var results = new List<ChunkMetadataSO>();
                bool ok = sequencer.TryResolveSequence(
                    new List<ChunkMetadataSO> { libChunk },
                    null, null, null, null, null, null,
                    results,
                    out string failure);
                Assert.IsFalse(ok, failure);
                Assert.IsTrue(failure.Contains("shared") || failure.Contains("Library") || failure.Contains("library"));
            }
            finally
            {
                Object.DestroyImmediate(libChunk);
                Object.DestroyImmediate(foreign);
            }
        }
    }
}
#endif
