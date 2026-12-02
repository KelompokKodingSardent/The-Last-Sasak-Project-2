using System;
using System.Collections.Generic;
using System.Text;

namespace TheLastSasak.Diagnostics
{
    public enum P2BacklogStatus : byte
    {
        DeferredUntilP1Gates = 0,
        DataTrackedEarly = 1,
        RuntimeStubPresent = 2,
        ReadyForP2Implementation = 3,
        SimplifiedForDeadline = 4
    }

    public readonly struct P2BacklogItem
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string SpecRef;
        public readonly string RelatedTaskId;
        public readonly P2BacklogStatus Status;
        public readonly string Notes;

        public P2BacklogItem(
            string id,
            string title,
            string specRef,
            string relatedTaskId,
            P2BacklogStatus status,
            string notes)
        {
            Id = id;
            Title = title;
            SpecRef = specRef;
            RelatedTaskId = relatedTaskId;
            Status = status;
            Notes = notes;
        }
    }

    /// <summary>
    /// T-127 — §44.3 P2 Demo Polish backlog (tracked / deferred).
    /// §0.2 [DEFERRED] + §47#20: no new major gameplay systems before Vertical Slice Quality Gates pass.
    /// </summary>
    public static class P2PolishBacklog
    {
        public const string BibleSection = "44.3";
        public const string GatePrerequisite = "T-125 §45.1–45.10 (P1 Quality Gates)";

        static readonly P2BacklogItem[] Items =
        {
            new P2BacklogItem(
                "p2.kujang",
                "Kujang combat polish",
                "§44.3 / §13.3",
                "T-64",
                P2BacklogStatus.DataTrackedEarly,
                "Weapon data + ground-slam runtime exist; full visual/VFX/animation polish deferred to P2."),
            new P2BacklogItem(
                "p2.second.evolution",
                "Second Weapon Evolution (Kujang Kawah Merah presentation)",
                "§44.3 / §26",
                "T-18 / T-93",
                P2BacklogStatus.DataTrackedEarly,
                "Evolution DefinitionSO tracked; expand presentation after P1 gates."),
            new P2BacklogItem(
                "p2.additional.jampi",
                "Additional Jampi beyond Vertical Slice baseline",
                "§44.3 / §25.2",
                "T-18 / T-91",
                P2BacklogStatus.DeferredUntilP1Gates,
                "Do not expand catalog before Vertical Slice gates pass (§47#20)."),
            new P2BacklogItem(
                "p2.two.stamps",
                "Two Stamps polish (Pembelah / Penghancur)",
                "§44.3 / §25.3",
                "T-18 / T-94",
                P2BacklogStatus.DataTrackedEarly,
                "Baseline Stamp assets exist; combat readability polish is P2."),
            new P2BacklogItem(
                "p2.hub.presentation",
                "Complete Hub presentation",
                "§44.3",
                "T-123",
                P2BacklogStatus.RuntimeStubPresent,
                "Hub scene/interactables wired for P1; art/lighting/NPC presentation polish deferred."),
            new P2BacklogItem(
                "p2.loom.ui",
                "Alat Tenun Sukarara (Loom) interface polish",
                "§44.3 / §37",
                "T-96 / T-113",
                P2BacklogStatus.RuntimeStubPresent,
                "LoomMetaManager + Hub stub present; full Loom UI polish is P2."),
            new P2BacklogItem(
                "p2.boss.dialogue",
                "Additional Boss dialogue",
                "§44.3 / §36",
                "T-103",
                P2BacklogStatus.DataTrackedEarly,
                "Wanara pre/post baseline exists; expand lines after P1."),
            new P2BacklogItem(
                "p2.audio.vfx",
                "Expanded audio and VFX polish",
                "§44.3 / §33–§35",
                "T-100 / T-102",
                P2BacklogStatus.DeferredUntilP1Gates,
                "Presentation systems must not become gameplay authorities (§47#19)."),
            new P2BacklogItem(
                "p2.animation",
                "Additional animation polish",
                "§44.3",
                "T-101",
                P2BacklogStatus.DeferredUntilP1Gates,
                "May be simplified if required by Demo Day deadline (§44.3).")
        };

        public static IReadOnlyList<P2BacklogItem> AllItems => Items;

        public static bool AreP1QualityGatesPassing(out string detail)
        {
            var results = QualityGateRunner.EvaluateAllDeterministic();
            int fail = 0;
            var sb = new StringBuilder(256);
            for (int i = 0; i < results.Count; i++)
            {
                // P1 subset for unlock: §45.1–45.10 (all deterministic gates).
                if (!results[i].Passed)
                {
                    fail++;
                    sb.Append(results[i].Gate).Append(": ").Append(results[i].Detail).Append(" | ");
                }
            }

            if (fail == 0)
            {
                detail = "P1 deterministic Quality Gates (§45.1–45.10) PASS — P2 polish may proceed.";
                return true;
            }

            detail = $"P1 gates incomplete ({fail} failing). P2 remains deferred. " + sb;
            return false;
        }

        public static bool IsImplementationAuthorized(string backlogId, out string reason)
        {
            if (!AreP1QualityGatesPassing(out string gateDetail))
            {
                reason = "Blocked by §0.2 [DEFERRED] / §47#20 until P1 Quality Gates pass. " + gateDetail;
                return false;
            }

            for (int i = 0; i < Items.Length; i++)
            {
                if (!string.Equals(Items[i].Id, backlogId, StringComparison.OrdinalIgnoreCase))
                    continue;

                reason = $"Authorized for P2 work: {Items[i].Title} ({Items[i].Status}). {gateDetail}";
                return true;
            }

            reason = $"Unknown backlog id '{backlogId}'.";
            return false;
        }

        public static string FormatReport()
        {
            bool p1 = AreP1QualityGatesPassing(out string gateDetail);
            var sb = new StringBuilder(2048);
            sb.AppendLine("[T-127 P2 Polish Backlog] §44.3 Demo Polish — tracked, deferred until P1 gates");
            sb.Append("Prerequisite: ").Append(GatePrerequisite).AppendLine();
            sb.Append("Gate status: ").AppendLine(gateDetail);
            sb.Append("P2 implementation authorized: ").AppendLine(p1 ? "YES" : "NO");
            sb.AppendLine("---");

            for (int i = 0; i < Items.Length; i++)
            {
                P2BacklogItem item = Items[i];
                sb.Append("- [")
                    .Append(item.Status)
                    .Append("] ")
                    .Append(item.Id)
                    .Append(" — ")
                    .Append(item.Title)
                    .Append(" (")
                    .Append(item.RelatedTaskId)
                    .Append(" / ")
                    .Append(item.SpecRef)
                    .Append("): ")
                    .AppendLine(item.Notes);
            }

            sb.AppendLine("---");
            sb.AppendLine("Deadline note: P2 features may be simplified if required (§44.3).");
            return sb.ToString();
        }
    }
}
