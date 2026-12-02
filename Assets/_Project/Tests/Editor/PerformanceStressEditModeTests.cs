#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using TheLastSasak.Diagnostics;

namespace TheLastSasak.Tests.Editor
{
    /// <summary>T-126 EditMode contracts for §43 / §45.11 subsystem readiness.</summary>
    public sealed class PerformanceStressEditModeTests
    {
        [Test]
        public void PerformanceSubsystemContracts_Pass()
        {
            PerformanceStressReport report = PerformanceStressHarness.EvaluateSubsystemContracts();
            Assert.IsTrue(report.PassedContracts, report.ContractDetail);
        }

        [Test]
        public void StressCaps_MatchQualityGateScaffold()
        {
            Assert.AreEqual(QualityGateRunner.StressEnemyCount, PerformanceStressHarness.StressEnemies);
            Assert.AreEqual(QualityGateRunner.StressProjectileCount, PerformanceStressHarness.StressProjectiles);
            Assert.AreEqual(QualityGateRunner.StressXpGemCount, PerformanceStressHarness.StressXpGems);
        }
    }
}
#endif
