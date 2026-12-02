using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.World;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.AI;

public class MapValidationReport
{
    public bool IsValid => Errors.Count == 0;
    public readonly List<string> Errors = new List<string>();
    public readonly List<string> Warnings = new List<string>();

    public string BuildSummary()
    {
        if (IsValid)
            return $"[MapValidator] PASS ({Warnings.Count} warning).";

        return $"[MapValidator] FAIL ({Errors.Count} error, {Warnings.Count} warning): {string.Join(" | ", Errors)}";
    }
}

public class MapValidator
{
    private const float NavMeshCheckRadius = 3.0f;

    /// <summary>§23 chunk-map validation (count, anti-repetition, sockets, optional NavMesh).</summary>
    public MapValidationReport ValidateChunkMap(
        GeneratedChunkMap map,
        RuntimeNavMeshBuilder navMeshBuilder)
    {
        MapValidationReport report = new MapValidationReport();
        if (map == null || map.Route == null)
        {
            report.Errors.Add("GeneratedChunkMap is null.");
            return report;
        }

        int count = map.InstantiatedChunkCount;
        if (count < CombatTaxonomy.StoryLevelChunkInstanceMin
            || count > CombatTaxonomy.StoryLevelChunkInstanceMax)
        {
            report.Errors.Add(
                $"Instantiated chunk count {count} outside §23.1 range " +
                $"{CombatTaxonomy.StoryLevelChunkInstanceMin}-{CombatTaxonomy.StoryLevelChunkInstanceMax}.");
        }

        // Unselected forks must not be counted in Route.
        for (int i = 0; i < map.UnselectedForkBranches.Count; i++)
        {
            ChunkPlanEntry fork = map.UnselectedForkBranches[i];
            if (fork != null && fork.IsSelectedForkBranch)
                report.Errors.Add("Unselected fork branch incorrectly marked selected.");
        }

        for (int i = 0; i < map.Route.Count; i++)
        {
            ChunkPlanEntry entry = map.Route[i];
            if (entry == null || entry.Metadata == null)
            {
                report.Errors.Add($"Route entry {i} missing metadata.");
                continue;
            }

            if (i > 0)
            {
                ChunkPlanEntry prev = map.Route[i - 1];
                if (ChunkMetadataSO.ViolatesConsecutiveRepeat(prev.Metadata, entry.Metadata))
                    report.Errors.Add($"§23.5 consecutive repeat at index {i}: {entry.ChunkId}");
                if (ChunkMetadataSO.ViolatesConsecutiveFork(prev.Metadata, entry.Metadata))
                    report.Errors.Add($"§23.5 consecutive forks at index {i}.");

                if (prev.Metadata.RequiresCompatibleFloorGeometry
                    && !prev.Metadata.IsSocketCompatibleWith(entry.Metadata))
                {
                    report.Warnings.Add(
                        $"Socket soft-mismatch {prev.ChunkId} → {entry.ChunkId} (generation may have relaxed).");
                }
            }

            if (i >= 2)
            {
                ChunkPlanEntry a = map.Route[i - 2];
                ChunkPlanEntry b = map.Route[i - 1];
                if (i >= 5)
                {
                    ChunkPlanEntry p0 = map.Route[i - 5];
                    ChunkPlanEntry p1 = map.Route[i - 4];
                    ChunkPlanEntry p2 = map.Route[i - 3];
                    if (ChunkMetadataSO.ViolatesIdenticalThreeChunkSequence(
                            p0.AntiRepetitionKey, p1.AntiRepetitionKey, p2.AntiRepetitionKey,
                            a.AntiRepetitionKey, b.AntiRepetitionKey, entry.AntiRepetitionKey))
                    {
                        report.Errors.Add($"§23.5 identical three-chunk sequence ending at {i}.");
                    }
                }
            }
        }

        bool hasBoss = false;
        for (int i = 0; i < map.Route.Count; i++)
        {
            if (map.Route[i] != null && map.Route[i].IsBossArena)
                hasBoss = true;
        }

        if (!hasBoss)
            report.Warnings.Add("Route has no IsBossArena flag (expected final chunk).");

        if (navMeshBuilder != null)
        {
            // Bake is deferred until chunks are streamed; continuity checked when baked.
            if (navMeshBuilder.IsBaked)
            {
                var continuityErrors = new List<string>();
                if (!navMeshBuilder.ValidateChunkRouteContinuity(map, continuityErrors))
                {
                    for (int i = 0; i < continuityErrors.Count; i++)
                        report.Errors.Add(continuityErrors[i]);
                }
            }
            else
            {
                report.Warnings.Add("NavMesh not baked yet — continuity will be validated after streaming.");
            }
        }
        else
        {
            report.Warnings.Add("RuntimeNavMeshBuilder missing; chunk NavMesh continuity skipped.");
        }

        return report;
    }

    public MapValidationReport ValidateAndBake(
        GeneratedMapData mapData,
        RuntimeNavMeshBuilder navMeshBuilder)
    {
        MapValidationReport report = new MapValidationReport();

        if (mapData == null || mapData.Graph == null)
        {
            report.Errors.Add("GeneratedMapData atau RoomGraph bernilai null.");
            return report;
        }

        // 1. Validasi Keberadaan Start & Exit Room
        if (mapData.StartRoom == null || mapData.StartRoom.RoomObject == null)
            report.Errors.Add("StartRoom tidak ditemukan pada hasil assembly.");

        if (mapData.ExitRoom == null || mapData.ExitRoom.RoomObject == null)
            report.Errors.Add("ExitRoom tidak ditemukan pada hasil assembly.");

        // 2. Validasi Setiap Ruangan Terpasang & Socket Perimeter
        for (int i = 0; i < mapData.RoomList.Count; i++)
        {
            AssembledRoomInstance room = mapData.RoomList[i];
            if (room.RoomObject == null)
            {
                report.Errors.Add($"RoomObject untuk NodeId={room.NodeId} hilang.");
                continue;
            }

            // Cek apakah jumlah connector aktif sesuai dengan derajat node pada graph
            int connectedCount = 0;
            if (room.Connectors != null)
            {
                for (int c = 0; c < room.Connectors.Length; c++)
                {
                    RoomConnector conn = room.Connectors[c];
                    if (conn.IsConnected)
                    {
                        connectedCount++;
                        if (conn.OpenFrame == null || !conn.OpenFrame.activeSelf)
                            report.Errors.Add($"Connector terhubung '{conn.name}' pada '{room.RoomObject.name}' gagal mengaktifkan OpenFrame.");
                    }
                    else
                    {
                        if (conn.ClosedWall == null || !conn.ClosedWall.activeSelf)
                            report.Errors.Add($"Connector tertutup '{conn.name}' pada '{room.RoomObject.name}' tidak mengaktifkan ClosedWall (risiko lubang ke void).");
                    }
                }
            }

            if (connectedCount != room.NodeData.Degree)
            {
                report.Errors.Add($"Jumlah connector aktif ({connectedCount}) pada '{room.RoomObject.name}' tidak sama dengan graph degree ({room.NodeData.Degree}).");
            }

            // Cek kapasitas titik spawn musuh pada ruangan Combat/Elite
            if ((room.NodeData.Role == RoomRole.Combat || room.NodeData.Role == RoomRole.Elite) &&
                room.Controller != null && room.NodeData.AssignedEncounter != null)
            {
                if (!RoomEncounterController.CanRoomSupportEncounter(room.Controller, room.NodeData.AssignedEncounter))
                {
                    report.Warnings.Add($"Ruangan '{room.RoomObject.name}' kekurangan EnemySpawnPoint untuk encounter '{room.NodeData.AssignedEncounter.CompositionName}'.");
                }
            }
        }

        if (!report.IsValid)
            return report;

        // 3. Bake Runtime NavMesh & Validasi Keterjangkauan Jalur (Start -> Exit & Semua Ruangan)
        if (navMeshBuilder == null)
        {
            report.Warnings.Add("RuntimeNavMeshBuilder tidak di-assign; validasi NavMesh dilewati.");
            return report;
        }

        if (!navMeshBuilder.BakeNavMeshRuntime())
        {
            report.Errors.Add("RuntimeNavMeshBuilder gagal membangun NavMeshSurface.");
            return report;
        }

        if (!navMeshBuilder.TrySamplePosition(mapData.PlayerSpawnPosition, NavMeshCheckRadius, out Vector3 navStartPos))
        {
            report.Errors.Add($"Titik PlayerSpawn ({mapData.PlayerSpawnPosition}) tidak berada di atas NavMesh.");
            return report;
        }

        mapData.PlayerSpawnPosition = navStartPos;
        NavMeshPath path = new NavMeshPath();

        for (int i = 0; i < mapData.RoomList.Count; i++)
        {
            AssembledRoomInstance targetRoom = mapData.RoomList[i];
            if (targetRoom == mapData.StartRoom)
                continue;

            Vector3 targetRawPos = targetRoom.GetWorldCenter();
            if (!navMeshBuilder.TrySamplePosition(targetRawPos, NavMeshCheckRadius, out Vector3 navTargetPos))
            {
                report.Errors.Add($"Area tengah ruangan '{targetRoom.RoomObject.name}' tidak memiliki permukaan NavMesh.");
                continue;
            }

            bool pathFound = NavMesh.CalculatePath(navStartPos, navTargetPos, NavMesh.AllAreas, path);
            if (!pathFound || path.status != NavMeshPathStatus.PathComplete)
            {
                report.Errors.Add($"Jalur NavMesh dari StartRoom menuju '{targetRoom.RoomObject.name}' terputus (Status: {path.status}).");
            }
        }

        return report;
    }
}