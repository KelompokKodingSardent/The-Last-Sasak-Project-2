#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using TheLastSasak.Diagnostics;

namespace TheLastSasak.Tests.Editor
{
    /// <summary>
    /// T-125 EditMode coverage for deterministic §45 Quality Gates.
    /// </summary>
    public sealed class QualityGateEditModeTests
    {
        [Test]
        public void Gate_45_1_CombatResponse_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateCombatResponse();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_2_ParryUnparryable_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateParryAndUnparryable();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_3_DodgeValidation_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateDodgeValidation();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_4_CrowdFairness_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateCrowdFairness();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_5_BossReadability_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateBossReadability();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_6_DamageQueueShield_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateDamageQueueAndShield();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_7_PoolSafetyLogic_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluatePoolSafetyLogic();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_8_ProceduralReproducibility_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateProceduralReproducibility();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_9_ProgressionBalance_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateProgressionBalance();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_10_BuildExpression_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluateBuildExpression();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void Gate_45_11_PerformanceScaffold_Passes()
        {
            QualityGateResult result = QualityGateRunner.EvaluatePerformanceScaffold();
            Assert.IsTrue(result.Passed, result.Detail);
        }

        [Test]
        public void AllDeterministicGates_Pass()
        {
            var results = QualityGateRunner.EvaluateAllDeterministic();
            for (int i = 0; i < results.Count; i++)
                Assert.IsTrue(results[i].Passed, results[i].ToString());
        }
    }
}
#endif
