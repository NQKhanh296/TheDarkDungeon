using Assets.Scripts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DoorDir
{
    North,
    South,
    East,
    West
}
public class DungeonGenerator : MonoBehaviour
{
    [Header("Room Set (drag your ScriptableObject here)")]
    [SerializeField] private RoomSet roomSet;

    [Header("Parent (optional)")]
    [SerializeField] private Transform roomsParent;

    [Header("Grid")]
    [SerializeField] private Vector2 roomSize = new Vector2(34f, 22f);
    [SerializeField] private int seed = 0;

    [Header("Player")]
    [SerializeField] private GameObject player;
    [SerializeField] private bool disablePlayerDuringGeneration = true;

    private readonly Dictionary<Vector2Int, RoomBase> rooms = new(); // <-- change to RoomBase if needed

    private readonly Vector2Int startPos = Vector2Int.zero;
    private Vector2Int firstPos;
    private DoorDir startExitDir;

    private Vector2Int portalPos;
    private DoorDir portalExitDir;

    private Vector2Int bossPos;
    private DoorDir bossExitDir;
    private bool bossUsed;

    private static readonly (DoorDir dir, Vector2Int delta)[] dirs =
    {
        (DoorDir.North, new Vector2Int(0, 1)),
        (DoorDir.East,  new Vector2Int(1, 0)),
        (DoorDir.South, new Vector2Int(0,-1)),
        (DoorDir.West,  new Vector2Int(-1,0)),
    };

    private IEnumerator Start()
    {
        if (disablePlayerDuringGeneration && player)
            player.SetActive(false);

        GenerateDungeon();

        yield return null;

        SpawnPlayerFromPlayerRoom();

        if (disablePlayerDuringGeneration && player)
            player.SetActive(true);
    }

    private void GenerateDungeon()
    {
        ClearOld();

        if (!roomSet || !roomSet.playerRoomPrefab || !roomSet.portalRoomPrefab)
        {
            Debug.LogError("RoomSet missing required prefabs (playerRoomPrefab / portalRoomPrefab).");
            return;
        }

        if (seed != 0) Random.InitState(seed);
        else Random.InitState(System.Environment.TickCount);

        // 0) Decide counts FIRST (so we know exact total rooms)
        int enemyCount = RandomInRange(roomSet.minEnemyRooms, roomSet.maxEnemyRooms);
        int itemCount = RandomInRange(roomSet.minItemRooms, roomSet.maxItemRooms);

        // Boss option (safe even if you don't have a boss prefab yet)
        bossUsed = roomSet.spawnBoss && roomSet.bossRoomPrefab != null;
        if (roomSet.spawnBoss && roomSet.bossRoomPrefab == null)
            Debug.LogWarning("Boss enabled in RoomSet, but bossRoomPrefab is not assigned. Skipping boss.");

        int totalRooms = 2 + enemyCount + itemCount + (bossUsed ? 1 : 0); // Player + Portal + types (+ Boss)

        if (totalRooms < 2)
        {
            Debug.LogError("Total rooms < 2, check your min/max settings.");
            return;
        }

        // ---- 1) Build layout of EXACT size totalRooms ----
        HashSet<Vector2Int> layout = new();
        layout.Add(startPos);

        // force start dead-end: pick ONE direction and remember it
        var firstEntry = dirs[Random.Range(0, dirs.Length)];
        startExitDir = firstEntry.dir;
        firstPos = startPos + firstEntry.delta;
        layout.Add(firstPos);

        // forbid the other 3 neighbors of start so it can't gain extra neighbors later
        HashSet<Vector2Int> forbidden = new();
        foreach (var (_, d) in dirs)
        {
            Vector2Int n = startPos + d;
            if (n != firstPos) forbidden.Add(n);
        }

        int safety = 30000;
        while (layout.Count < totalRooms && safety-- > 0)
        {
            Vector2Int[] existing = new Vector2Int[layout.Count];
            layout.CopyTo(existing);

            Vector2Int from = existing[Random.Range(0, existing.Length)];
            Vector2Int candidate = from + dirs[Random.Range(0, dirs.Length)].delta;

            if (layout.Contains(candidate)) continue;
            if (forbidden.Contains(candidate)) continue;

            layout.Add(candidate);
        }

        if (layout.Count < totalRooms)
        {
            Debug.LogError($"Failed to reach totalRooms={totalRooms}. Got {layout.Count}. Try increasing safety or reducing min/max.");
            return;
        }

        // ---- 2) BFS: find portal (farthest) + parent map ----
        var parent = new Dictionary<Vector2Int, Vector2Int>();
        var dist = new Dictionary<Vector2Int, int>();
        BFS(layout, parent, dist);

        portalPos = PickFarthest(dist);
        portalExitDir = DeltaToDir(parent[portalPos] - portalPos);

        // ---- 3) Optional boss: the room BEFORE portal (BFS parent) ----
        bossPos = Vector2Int.zero;
        bossExitDir = DoorDir.North;

        if (bossUsed)
        {
            bossPos = parent[portalPos]; // room before portal
            bossExitDir = DeltaToDir(parent[bossPos] - bossPos);
        }

        // ---- 4) Assign room types to cells (NO filler allowed) ----
        HashSet<Vector2Int> reserved = new() { startPos, portalPos };
        if (bossUsed) reserved.Add(bossPos);

        List<Vector2Int> candidates = new();
        foreach (var p in layout)
            if (!reserved.Contains(p))
                candidates.Add(p);

        // Must match exactly (no filler rooms allowed)
        int expectedCandidates = enemyCount + itemCount;
        if (candidates.Count != expectedCandidates)
        {
            Debug.LogError($"Type assignment mismatch. candidates={candidates.Count}, expected enemy+item={expectedCandidates}. " +
                           $"(reserved={reserved.Count}, totalRooms={totalRooms})");
            return;
        }

        Shuffle(candidates);

        HashSet<Vector2Int> enemyCells = new();
        HashSet<Vector2Int> itemCells = new();

        int idx = 0;
        for (int i = 0; i < enemyCount; i++, idx++)
            enemyCells.Add(candidates[idx]);

        for (int i = 0; i < itemCount; i++, idx++)
            itemCells.Add(candidates[idx]);

        // ---- 5) Instantiate rooms ----
        foreach (var gp in layout)
        {
            RoomBase prefabToUse = PickPrefabForCell(gp, enemyCells, itemCells);

            Vector3 pos = new Vector3(gp.x * roomSize.x, gp.y * roomSize.y, 0f);
            RoomBase r = roomsParent
                ? Instantiate(prefabToUse, pos, Quaternion.identity, roomsParent)
                : Instantiate(prefabToUse, pos, Quaternion.identity);

            r.gridPos = gp;
            rooms.Add(gp, r);
        }

        // ---- 6) Apply connections ----
        ApplyConnectionsByAdjacency();

        // ---- 7) Force dead-ends (start + portal) and prevent side-adjacent cheating ----
        ForceDeadEnd(startPos, startExitDir);
        ForceDeadEnd(portalPos, portalExitDir);
    }

    private RoomBase PickPrefabForCell(Vector2Int gp, HashSet<Vector2Int> enemyCells, HashSet<Vector2Int> itemCells)
    {
        if (gp == startPos) return roomSet.playerRoomPrefab;
        if (gp == portalPos) return roomSet.portalRoomPrefab;

        if (bossUsed && gp == bossPos) return roomSet.bossRoomPrefab;

        if (enemyCells.Contains(gp))
            return PickEnemy(roomSet.enemyRoomPrefabs) ?? roomSet.playerRoomPrefab;

        if (itemCells.Contains(gp))
            return PickItem(roomSet.itemRoomPrefabs) ?? roomSet.playerRoomPrefab;

        Debug.LogError($"No room type assigned for cell {gp}. This should never happen.");
        return roomSet.playerRoomPrefab;
    }

    private RoomBase PickEnemy(EnemyRoom[] arr)
    {
        if (arr == null || arr.Length == 0) return null;
        return arr[Random.Range(0, arr.Length)];
    }

    private RoomBase PickItem(ItemRoom[] arr)
    {
        if (arr == null || arr.Length == 0) return null;
        return arr[Random.Range(0, arr.Length)];
    }

    private void ApplyConnectionsByAdjacency()
    {
        foreach (var kv in rooms)
        {
            Vector2Int gp = kv.Key;
            RoomBase r = kv.Value;

            foreach (var (dir, d) in dirs)
            {
                bool hasNeighbor = rooms.ContainsKey(gp + d);
                r.SetConnected(dir, hasNeighbor);
            }
        }
    }

    private void ForceDeadEnd(Vector2Int roomPos, DoorDir openSide)
    {
        if (!rooms.TryGetValue(roomPos, out var room)) return;

        // dead-end itself
        room.ForceDeadEnd(openSide);

        // close other rooms connecting into it
        foreach (var (dir, delta) in dirs)
        {
            Vector2Int neighborPos = roomPos + delta;
            if (!rooms.TryGetValue(neighborPos, out var neighborRoom)) continue;

            if (dir != openSide)
            {
                DoorDir opposite = RoomBase.Opposite(dir);
                neighborRoom.SetConnected(opposite, false);
            }
        }
    }

    private void SpawnPlayerFromPlayerRoom()
    {
        if (!player) return;
        if (!rooms.TryGetValue(startPos, out var baseRoom)) return;

        // Only PlayerRoom has a playerSpawn
        var playerRoom = baseRoom.GetComponent<PlayerRoom>();
        if (!playerRoom || !playerRoom.playerSpawn)
        {
            Debug.LogError("Start room is not a PlayerRoom or PlayerSpawn not assigned.");
            return;
        }

        player.transform.position = playerRoom.playerSpawn.position;
    }

    // ---------- BFS helpers ----------
    private void BFS(HashSet<Vector2Int> layout, Dictionary<Vector2Int, Vector2Int> parent, Dictionary<Vector2Int, int> dist)
    {
        Queue<Vector2Int> q = new();
        q.Enqueue(startPos);

        dist[startPos] = 0;
        parent[startPos] = startPos;

        while (q.Count > 0)
        {
            var cur = q.Dequeue();

            foreach (var (_, d) in dirs)
            {
                var next = cur + d;
                if (!layout.Contains(next)) continue;
                if (dist.ContainsKey(next)) continue;

                dist[next] = dist[cur] + 1;
                parent[next] = cur;
                q.Enqueue(next);
            }
        }
    }

    private Vector2Int PickFarthest(Dictionary<Vector2Int, int> dist)
    {
        int best = -1;
        Vector2Int bestPos = startPos;

        foreach (var kv in dist)
        {
            if (kv.Key == startPos) continue;
            if (kv.Value > best)
            {
                best = kv.Value;
                bestPos = kv.Key;
            }
        }

        return bestPos;
    }

    private DoorDir DeltaToDir(Vector2Int delta)
    {
        if (delta == new Vector2Int(0, 1)) return DoorDir.North;
        if (delta == new Vector2Int(1, 0)) return DoorDir.East;
        if (delta == new Vector2Int(0, -1)) return DoorDir.South;
        return DoorDir.West;
    }

    // ---------- small utils ----------
    private int RandomInRange(int min, int max)
    {
        if (max < min) max = min;
        return Random.Range(min, max + 1);
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void ClearOld()
    {
        foreach (var r in rooms.Values)
            if (r) Destroy(r.gameObject);

        rooms.Clear();
        portalPos = Vector2Int.zero;
        firstPos = Vector2Int.zero;
        bossUsed = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        foreach (var kv in rooms)
        {
            var gp = kv.Key;
            Vector3 center = new Vector3(gp.x * roomSize.x, gp.y * roomSize.y, 0f);
            Gizmos.DrawWireCube(center, new Vector3(roomSize.x, roomSize.y, 0f));
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(new Vector3(0, 0, 0), Mathf.Min(roomSize.x, roomSize.y) * 0.20f);

        Gizmos.color = Color.magenta;
        Vector3 p = new Vector3(portalPos.x * roomSize.x, portalPos.y * roomSize.y, 0f);
        Gizmos.DrawWireSphere(p, Mathf.Min(roomSize.x, roomSize.y) * 0.30f);

        if (bossUsed)
        {
            Gizmos.color = Color.red;
            Vector3 b = new Vector3(bossPos.x * roomSize.x, bossPos.y * roomSize.y, 0f);
            Gizmos.DrawWireSphere(b, Mathf.Min(roomSize.x, roomSize.y) * 0.25f);
        }
    }
}
