using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ProceduralLevelGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject floorTilePrefab;
    [SerializeField] private GameObject cubiclePrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject dataDiscPrefab;
    [SerializeField] private GameObject arrivalElevatorPrefab;
    [SerializeField] private GameObject elevatorPrefab;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject cabinetLeftPrefab;
    [SerializeField] private GameObject cabinetCenterPrefab;
    [SerializeField] private GameObject cabinetRightPrefab;
    [SerializeField] private Material perimeterWallMaterial;
    [SerializeField] private MonoBehaviour navMeshSurface;

    [Header("Layout")]
    [SerializeField, Min(0f)] private float floorY;
    [SerializeField, Min(0f)] private float floorTileThickness = 0.2f;
    [SerializeField, Min(0.1f)] private float perimeterWallHeight = 4f;
    [SerializeField, Min(0.01f)] private float perimeterWallThickness = 0.1f;
    [SerializeField, Min(0)] private int cabinetCount = 5;
    [SerializeField, Min(0)] private int cubicleClearanceCells;
    [SerializeField] private float arrivalElevatorYaw = 90f;
    [SerializeField] private float exitElevatorYaw = 270f;
    [SerializeField] private int randomSeed = -1;

    private Transform generatedRoot;
    private bool[,] placementReserved;
    private bool[,] blocked;
    private readonly List<Vector2Int> route = new List<Vector2Int>();
    private GameSession game;
    private PlayerMotor player;
    private Vector3 playerSpawnPosition;
    private Quaternion playerSpawnRotation = Quaternion.identity;

    private IEnumerator Start()
    {
        game = GameSession.GetOrCreateInstance();

        int width = 40;
        int height = 40;
        int enemyCount = GameSettings.Instance != null ? GameSettings.Instance.GeneratedEnemyCount : 5;
        width = Mathf.Max(6, width);
        height = Mathf.Max(6, height);

        if (cubiclePrefab == null || playerPrefab == null || dataDiscPrefab == null
            || arrivalElevatorPrefab == null || elevatorPrefab == null)
        {
            Debug.LogError("Assign cubicle, player, DataDisc, arrival elevator, and exit elevator prefabs.", this);
            yield break;
        }

        game.BeginLevel();
        int seed = randomSeed >= 0 ? randomSeed : System.Environment.TickCount;
        Random.InitState(seed);

        generatedRoot = new GameObject("Generated Level").transform;
        generatedRoot.SetParent(transform, false);
        placementReserved = new bool[width, height];
        blocked = new bool[width, height];

        BuildGuaranteedRoute(width, height);
        ReserveImportantCells();
        SpawnFloor(width, height);
        SpawnPerimeterWalls(width, height);
        PlaceCubicles(width, height);
        SpawnCabinets(width, height);

        if (navMeshSurface != null)
            navMeshSurface.SendMessage("BuildNavMesh", SendMessageOptions.DontRequireReceiver);
        else
            Debug.LogWarning("No NavMeshSurface assigned; generated enemies require a baked NavMesh.", this);

        SpawnArrivalElevator();
        SpawnPlayer();
        SpawnDataDisc();
        SpawnElevator();

        yield return null;
        SpawnEnemies(enemyCount, width, height);
    }

    private void BuildGuaranteedRoute(int width, int height)
    {
        route.Clear();
        Vector2Int cell = new Vector2Int(2, 1);
        route.Add(cell);
        bool moveXFirst = Random.value < 0.5f;
        for (int axis = 0; axis < 2; axis++)
        {
            bool xAxis = axis == 0 ? moveXFirst : !moveXFirst;
            int target = xAxis ? width - 3 : height - 2;
            while ((xAxis ? cell.x : cell.y) < target)
            {
                cell += xAxis ? Vector2Int.right : Vector2Int.up;
                route.Add(cell);
            }
        }
    }

    private void ReserveImportantCells()
    {
        foreach (Vector2Int cell in route)
            placementReserved[cell.x, cell.y] = true;

        ReserveFootprint(new Vector2Int(0, 0));
        ReserveFootprint(new Vector2Int(placementReserved.GetLength(0) - 2,
                                        placementReserved.GetLength(1) - 2));
    }

    private void ReserveFootprint(Vector2Int origin)
    {
        for (int x = origin.x; x < origin.x + 2; x++)
        for (int z = origin.y; z < origin.y + 2; z++)
            placementReserved[x, z] = true;
    }

    private void SpawnFloor(int width, int height)
    {
        if (floorTilePrefab == null) return;

        for (int x = 0; x < width; x++)
        for (int z = 0; z < height; z++)
        {
            Vector3 position = CellPosition(new Vector2Int(x, z)) + Vector3.down * (floorTileThickness * 0.5f);
            Instantiate(floorTilePrefab, position, Quaternion.identity, generatedRoot);
        }
    }

    private void SpawnPerimeterWalls(int width, int height)
    {
        float south = transform.position.z;
        float west = transform.position.x;
        float north = south + height;
        float east = west + width;

        SpawnWallSegment(true, south, 0f, width, "SouthWall");
        SpawnWallSegment(true, north, 0f, width, "NorthWall");
        SpawnWallSegment(false, west, 0f, height, "WestWall");
        SpawnWallSegment(false, east, 0f, height, "EastWall");
    }

    private void SpawnWallSegment(bool alongX, float fixedCoordinate, float start, float length, string wallName)
    {
        if (length <= 0f) return;

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = wallName;
        if (perimeterWallMaterial != null)
            wall.GetComponent<Renderer>().sharedMaterial = perimeterWallMaterial;
        wall.transform.SetParent(generatedRoot, true);
        wall.transform.position = alongX
            ? new Vector3(transform.position.x + start + length * 0.5f,
                          floorY + perimeterWallHeight * 0.5f, fixedCoordinate)
            : new Vector3(fixedCoordinate, floorY + perimeterWallHeight * 0.5f,
                          transform.position.z + start + length * 0.5f);
        wall.transform.localScale = alongX
            ? new Vector3(length, perimeterWallHeight, perimeterWallThickness)
            : new Vector3(perimeterWallThickness, perimeterWallHeight, length);
    }

    private void PlaceCubicles(int width, int height)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x <= width - 2; x++)
        for (int z = 0; z <= height - 2; z++)
            candidates.Add(new Vector2Int(x, z));

        Shuffle(candidates);
        foreach (Vector2Int origin in candidates)
        {
            int minX = origin.x - cubicleClearanceCells;
            int minZ = origin.y - cubicleClearanceCells;
            int maxX = origin.x + 1 + cubicleClearanceCells;
            int maxZ = origin.y + 1 + cubicleClearanceCells;
            if (minX < 0 || minZ < 0 || maxX >= width || maxZ >= height) continue;

            bool canPlace = true;
            for (int x = minX; x <= maxX && canPlace; x++)
            for (int z = minZ; z <= maxZ; z++)
            {
                if (placementReserved[x, z] || blocked[x, z])
                {
                    canPlace = false;
                    break;
                }
            }
            if (!canPlace) continue;

            Vector3 position = CellPosition(origin) + new Vector3(1f, 0f, 1f);
            Instantiate(cubiclePrefab, position, Quaternion.Euler(0f, Random.Range(0, 4) * 90f, 0f), generatedRoot);
            blocked[origin.x, origin.y] = true;
            blocked[origin.x + 1, origin.y] = true;
            blocked[origin.x, origin.y + 1] = true;
            blocked[origin.x + 1, origin.y + 1] = true;

            for (int x = minX; x <= maxX; x++)
            for (int z = minZ; z <= maxZ; z++)
                placementReserved[x, z] = true;
        }
    }

    private void SpawnCabinets(int width, int height)
    {
        if (cabinetLeftPrefab == null || cabinetRightPrefab == null || cabinetCount == 0) return;

        List<Vector2Int> origins = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        for (int z = 0; z < height; z++)
            origins.Add(new Vector2Int(x, z));

        Shuffle(origins);
        int spawned = 0;
        foreach (Vector2Int origin in origins)
        {
            if (spawned >= cabinetCount) break;

            bool includeCenter = cabinetCenterPrefab != null && Random.value < 0.5f;
            Vector2Int direction = Random.value < 0.5f ? Vector2Int.right : Vector2Int.up;
            int pieceCount = includeCenter ? 3 : 2;
            List<Vector2Int> cells = new List<Vector2Int>(pieceCount);
            bool canPlace = true;
            for (int i = 0; i < pieceCount; i++)
            {
                Vector2Int cell = origin + direction * i;
                if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height
                    || blocked[cell.x, cell.y] || placementReserved[cell.x, cell.y])
                {
                    canPlace = false;
                    break;
                }
                cells.Add(cell);
            }
            if (!canPlace) continue;

            float yaw = direction == Vector2Int.right ? 90f : 180f;
            GameObject[] prefabs = includeCenter
                ? new[] { cabinetLeftPrefab, cabinetCenterPrefab, cabinetRightPrefab }
                : new[] { cabinetLeftPrefab, cabinetRightPrefab };
            for (int i = 0; i < prefabs.Length; i++)
            {
                GameObject cabinet = Instantiate(prefabs[i], CellPosition(cells[i]),
                    Quaternion.Euler(0f, yaw, 0f), generatedRoot);
                if (cabinet.GetComponentInChildren<Collider>() == null)
                    cabinet.AddComponent<BoxCollider>();
                placementReserved[cells[i].x, cells[i].y] = true;
            }
            spawned++;
        }
    }

    private void SpawnArrivalElevator()
    {
        Vector3 position = transform.position + new Vector3(1f, floorY, 1f);
        Quaternion rotation = Quaternion.Euler(0f, arrivalElevatorYaw + 180f, 0f);
        GameObject arrival = Instantiate(arrivalElevatorPrefab, position, rotation, generatedRoot);

        playerSpawnPosition = position;
        playerSpawnRotation = rotation;
        foreach (Transform child in arrival.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "PlayerSpawn") continue;
            playerSpawnPosition = child.position;
            playerSpawnRotation = child.rotation;
            return;
        }

        Vector2Int spawnCell = route[0];
        Vector2Int routeDirection = route[1] - route[0];
        playerSpawnPosition = CellPosition(spawnCell);
        playerSpawnRotation = Quaternion.LookRotation(
            new Vector3(routeDirection.x, 0f, routeDirection.y));
        Debug.LogWarning("Arrival elevator has no child named PlayerSpawn; spawning player on the starting route cell.", arrival);
    }

    private void SpawnPlayer()
    {
        GameObject instance = Instantiate(playerPrefab, playerSpawnPosition, playerSpawnRotation, generatedRoot);
        player = instance.GetComponentInChildren<PlayerMotor>();
        if (player == null)
            Debug.LogError("Player prefab must contain PlayerMotor on its root or a child.", instance);
    }

    private void SpawnDataDisc()
    {
        int discIndex = Mathf.Clamp(route.Count * 3 / 4, 1, route.Count - 2);
        Instantiate(dataDiscPrefab, CellPosition(route[discIndex]), Quaternion.identity, generatedRoot);
    }

    private bool IsBlocked(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < blocked.GetLength(0)
            && cell.y >= 0 && cell.y < blocked.GetLength(1)
            && blocked[cell.x, cell.y];
    }

    private void SpawnElevator()
    {
        int width = placementReserved.GetLength(0);
        int height = placementReserved.GetLength(1);
        Vector3 position = transform.position + new Vector3(width - 1f, floorY, height - 1f);
        Instantiate(elevatorPrefab, position, Quaternion.Euler(0f, exitElevatorYaw + 180f, 0f), generatedRoot);
    }

    private void SpawnEnemies(int count, int width, int height)
    {
        if (count <= 0) return;
        if (enemyPrefab == null)
        {
            Debug.LogWarning("Enemy count is configured above zero but no enemy prefab is assigned.", this);
            return;
        }

        List<Vector2Int> candidates = new List<Vector2Int>();
        Vector2Int playerStartCell = route[0];
        for (int x = 0; x < width; x++)
        for (int z = 0; z < height; z++)
        {
            Vector2Int cell = new Vector2Int(x, z);
            if (!blocked[x, z] && !placementReserved[x, z])
                candidates.Add(cell);
        }

        candidates.Sort((a, b) =>
            (b - playerStartCell).sqrMagnitude.CompareTo((a - playerStartCell).sqrMagnitude));

        int spawnCount = Mathf.Min(count, candidates.Count);
        if (spawnCount < count)
            Debug.LogWarning($"Only {spawnCount} valid enemy spawn cells are available for requested count {count}.", this);

        for (int i = 0; i < spawnCount; i++)
        {
            GameObject enemy = Instantiate(enemyPrefab, CellPosition(candidates[i]), Quaternion.identity, generatedRoot);
            QuietHours.SentinelAI ai = enemy.GetComponent<QuietHours.SentinelAI>();
            if (ai == null)
            {
                Debug.LogError("Enemy prefab must have the QuietHours component on its root.", enemy);
                continue;
            }
            Transform[] patrolPoints = CreatePatrolPoints(width, height, i);
            ai.Configure(player, game, patrolPoints);
        }
    }

    private Transform[] CreatePatrolPoints(int width, int height, int enemyIndex)
    {
        int midX = width / 2;
        int midZ = height / 2;
        List<Vector2Int> targets = new List<Vector2Int>
        {
            new Vector2Int(1, 1),
            new Vector2Int(midX, 1),
            new Vector2Int(width - 2, 1),
            new Vector2Int(width - 2, midZ),
            new Vector2Int(width - 2, height - 2),
            new Vector2Int(midX, height - 2),
            new Vector2Int(1, height - 2),
            new Vector2Int(1, midZ)
        };

        List<Vector2Int> freeCells = new List<Vector2Int>();
        for (int x = 1; x < width - 1; x++)
        for (int z = 1; z < height - 1; z++)
            if (!blocked[x, z] && !placementReserved[x, z])
                freeCells.Add(new Vector2Int(x, z));

        List<Vector2Int> selectedCells = new List<Vector2Int>();
        foreach (Vector2Int target in targets)
        {
            Vector2Int nearest = target;
            float nearestDistance = float.PositiveInfinity;
            foreach (Vector2Int candidate in freeCells)
            {
                if (selectedCells.Contains(candidate)) continue;
                float distance = (candidate - target).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }
            if (nearestDistance < float.PositiveInfinity)
                selectedCells.Add(nearest);
        }

        int pointCount = selectedCells.Count;
        Transform[] points = new Transform[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            int routeIndex = (i + enemyIndex) % pointCount;
            GameObject point = new GameObject($"Enemy_{enemyIndex}_PatrolPoint_{i}");
            point.transform.SetParent(generatedRoot, false);
            point.transform.position = CellPosition(selectedCells[routeIndex]);
            points[i] = point.transform;
        }
        return points;
    }

    private Quaternion RouteRotation(int routeIndex)
    {
        if (routeIndex >= route.Count - 1) routeIndex = route.Count - 2;
        Vector2Int direction = route[routeIndex + 1] - route[routeIndex];
        return direction.x != 0 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
    }

    private Vector3 CellPosition(Vector2Int cell)
    {
        return transform.position + new Vector3(cell.x + 0.5f, floorY, cell.y + 0.5f);
    }

    private static void Shuffle<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
