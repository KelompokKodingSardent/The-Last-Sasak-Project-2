using TheLastSasak.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.Editor.QualityGates
{
    /// <summary>
    /// T-127 — Editor visibility for §44.3 P2 polish backlog (no premature implementation).
    /// </summary>
    public static class P2PolishBacklogMenu
    {
        const string MenuStatus = "The Last Sasak/Quality Gates/T-127 P2 Polish Backlog Status";
        const string MenuAuthorizeSample = "The Last Sasak/Quality Gates/T-127 Check P2 Authorization (Kujang)";

        [MenuItem(MenuStatus)]
        public static void ShowBacklogStatus()
        {
            string report = P2PolishBacklog.FormatReport();
            bool p1 = P2PolishBacklog.AreP1QualityGatesPassing(out _);
            if (p1)
                Debug.Log(report);
            else
                Debug.LogWarning(report);

            EditorUtility.DisplayDialog(
                "T-127 P2 Polish Backlog",
                p1
                    ? "P1 Quality Gates PASS.\nP2 polish items may proceed (see Console for full backlog)."
                    : "P1 Quality Gates incomplete.\nP2 remains DEFERRED per §0.2 / §47#20.\nSee Console for backlog + failing gates.",
                "OK");
        }

        [MenuItem(MenuAuthorizeSample)]
        public static void CheckKujangAuthorization()
        {
            bool ok = P2PolishBacklog.IsImplementationAuthorized("p2.kujang", out string reason);
            if (ok)
                Debug.Log("[T-127] " + reason);
            else
                Debug.LogWarning("[T-127] " + reason);
        }
    }
}
