#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using TheLastSasak.Diagnostics;

namespace TheLastSasak.Tests.Editor
{
    /// <summary>T-127 — backlog catalog + P1 gate gating contract.</summary>
    public sealed class P2PolishBacklogEditModeTests
    {
        [Test]
        public void Backlog_ContainsSection443Items()
        {
            Assert.GreaterOrEqual(P2PolishBacklog.AllItems.Count, 9);
            bool hasKujang = false;
            bool hasLoom = false;
            for (int i = 0; i < P2PolishBacklog.AllItems.Count; i++)
            {
                if (P2PolishBacklog.AllItems[i].Id == "p2.kujang")
                    hasKujang = true;
                if (P2PolishBacklog.AllItems[i].Id == "p2.loom.ui")
                    hasLoom = true;
            }

            Assert.IsTrue(hasKujang);
            Assert.IsTrue(hasLoom);
        }

        [Test]
        public void Authorization_TracksP1GateResult()
        {
            bool p1 = P2PolishBacklog.AreP1QualityGatesPassing(out _);
            bool authorized = P2PolishBacklog.IsImplementationAuthorized("p2.kujang", out string reason);
            Assert.AreEqual(p1, authorized, reason);
        }

        [Test]
        public void FormatReport_IsNonEmpty()
        {
            string report = P2PolishBacklog.FormatReport();
            Assert.IsTrue(report.Contains("T-127"));
            Assert.IsTrue(report.Contains("44.3") || report.Contains("§44.3") || report.Contains("P2"));
        }
    }
}
#endif
