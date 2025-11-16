using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(SimpleTiledWFC))]
public class MazeGeneratorController : MonoBehaviour
{
    [Header("WFC References")]
    public SimpleTiledWFC wfc;           // assigné automatiquement dans Awake si null
    public Transform outputRoot;         // assigne l'Output GameObject du SimpleTiledWFC (Output field)
    
    [Header("Maze Settings")]
    public int width = 16;               // should match WFC width
    public int depth = 16;               // should match WFC depth
    public float gridSize = 1f;          // should match WFC grid size
    
    [Header("Prefabs (Optional)")]
    public GameObject wallPrefab;        // WFC tile prefabs (optional for replacements)
    public GameObject floorPrefab;
    public GameObject doorPrefab;        // Door prefab used when placing single exit

    [Header("Interactive Items")]
    public GameObject keyCubePrefab;   // ton Cube_Corner interactif
    public int numberOfKeyCubes = 1;   // nombre à placer dans la map
    
    [Header("Generation Settings")]
    public bool enforcePerimeter = true;
    public bool generateFullMaze = true;  // Generate a full maze instead of relying on WFC
    public float minFloorCoverage = 0.35f; // Minimum percentage of floors (35%)
    public float targetFloorCoverage = 0.45f; // Target percentage of floors (45%)
    public int maxRegens = 10;
    public bool useRandomSeed = true;
    public int fixedSeed = 0;
    
    [Header("Maze Generation")]
    public bool useMazeAlgorithm = true;  // Use recursive backtracking algorithm
    public Vector2Int playerStartPosition = new Vector2Int(-1, -1); // -1 means center
    
    [Header("Fake Paths (Dead Ends)")]
    public bool addFakePaths = true;      // Add dead ends to increase difficulty
    public int minFakePaths = 10;         // Minimum number of fake paths
    public int maxFakePaths = 30;         // Maximum number of fake paths
    public int minFakePathLength = 3;     // Minimum length of fake paths
    public int maxFakePathLength = 8;     // Maximum length of fake paths
    public float fakePathBranchProbability = 0.4f; // Probability to branch from existing paths

    private Transform groupTransform;    // The actual transform containing tiles (child of output)

    // Grid representation for connectivity checks
    private enum CellType
    {
        Empty,
        Corner,
        Wall,
        Floor,
        Door
    }

    private void Reset()
    {
        wfc = GetComponent<SimpleTiledWFC>();
        if (wfc != null)
        {
            width = wfc.width;
            depth = wfc.depth;
            gridSize = wfc.gridsize;
        }
    }

    private void Awake()
    {
        if (wfc == null) wfc = GetComponent<SimpleTiledWFC>();
        if (wfc != null)
        {
            // Sync settings with WFC component
            if (width != wfc.width || depth != wfc.depth || gridSize != wfc.gridsize)
            {
                Debug.LogWarning("[MazeController] Settings don't match WFC component. Syncing...");
                width = wfc.width;
                depth = wfc.depth;
                gridSize = wfc.gridsize;
            }
        }
    }

    [ContextMenu("Generate Maze & Enforce Single Exit")]
    public void GenerateAndFix()
    {
        Debug.Log("🔥🔥🔥 GenerateAndFix() APPELÉ EN MODE PLAY 🔥🔥🔥");
        if (wfc == null) 
        {
            wfc = GetComponent<SimpleTiledWFC>();
            if (wfc == null) 
            { 
                Debug.LogError("[MazeController] No SimpleTiledWFC found."); 
                return; 
            }
        }

        // Get output root
        if (outputRoot == null && wfc.output != null)
        {
            outputRoot = wfc.output.transform;
        }

        if (outputRoot == null)
        {
            Debug.LogError("[MazeController] Output root not assigned. Please assign the Output field of SimpleTiledWFC.");
            return;
        }

        // Clear previous generation
        ClearGeneratedOutput(outputRoot);

        // Set seed
        int seed = useRandomSeed ? Random.Range(0, int.MaxValue) : fixedSeed;
        Random.InitState(seed);
        wfc.seed = seed;

        Debug.Log($"[MazeController] Generating maze with seed: {seed}");

        // Find or create group transform
        FindGroupTransform();
        if (groupTransform == null)
        {
            if (wfc.xml != null)
            {
                GameObject groupObj = new GameObject(wfc.xml.name);
                groupObj.transform.parent = outputRoot;
                groupObj.transform.localPosition = Vector3.zero;
                groupObj.transform.localRotation = Quaternion.identity;
                groupTransform = groupObj.transform;
            }
            else
            {
                GameObject groupObj = new GameObject("Maze");
                groupObj.transform.parent = outputRoot;
                groupObj.transform.localPosition = Vector3.zero;
                groupObj.transform.localRotation = Quaternion.identity;
                groupTransform = groupObj.transform;
            }
        }

        // Generate maze using algorithm
        Dictionary<Vector2Int, GameObject> grid = new Dictionary<Vector2Int, GameObject>();

        if (useMazeAlgorithm || generateFullMaze)
        {
            // Generate full maze using recursive backtracking (skip WFC)
            Debug.Log("[MazeController] Generating maze with recursive backtracking algorithm...");
            grid = GenerateMazeWithAlgorithm();
        }
        else
        {
            // Try WFC first, then enhance if needed
            wfc.Generate();
            wfc.Run();
            
            #if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                // Force update in editor
            }
            #endif

            grid = BuildCompleteGridMap(groupTransform);
            
            // Check if WFC generated enough floors
            int floorCount = CountTilesByName(grid, "Cube_Floor");
            float coverage = floorCount > 0 ? (float)floorCount / (width * depth) : 0f;
            
            Debug.Log($"[MazeController] WFC coverage: {coverage:P2}");
            
            if (coverage < minFloorCoverage)
            {
                Debug.LogWarning($"[MazeController] WFC coverage too low ({coverage:P2}). Regenerating with maze algorithm...");
                // Clear WFC output
                ClearGeneratedOutput(groupTransform);
                grid = GenerateMazeWithAlgorithm();
            }
        }

        // Step 1: Enforce perimeter walls
        if (enforcePerimeter)
        {
            EnforcePerimeterWalls(grid);
        }

        // Step 2: Place door on perimeter
        Vector2Int doorPosition = PlaceDoorOnPerimeter(grid);
        Debug.Log($"[MazeController] Door placed at: ({doorPosition.x}, {doorPosition.y})");

        // Step 3: Ensure path from center to door
        Vector2Int startPos = playerStartPosition.x < 0 || playerStartPosition.y < 0 
            ? new Vector2Int(width / 2, depth / 2) 
            : playerStartPosition;
        
        EnsurePathFromStartToDoor(grid, startPos, doorPosition);

        // Step 4: Verify connectivity and expand if needed
        bool allConnected = VerifyAllFloorsConnected(grid, doorPosition);
        if (!allConnected)
        {
            Debug.LogWarning("[MazeController] Some floors are not connected. Connecting them...");
            ConnectAllFloors(grid, doorPosition);
        }
        
        // Step 5: Fill remaining space with maze paths if coverage is low
        int currentFloors = CountTilesByName(grid, "Cube_Floor");
        float currentCoverage = (float)currentFloors / (width * depth);
        if (currentCoverage < targetFloorCoverage && useMazeAlgorithm)
        {
            ExpandMazePaths(grid, startPos, doorPosition);
        }

        // Step 6: Add fake paths (dead ends) to increase difficulty
        int fakePathsCreated = 0;
        if (addFakePaths)
        {
            fakePathsCreated = AddFakePaths(grid, startPos, doorPosition);
        }

        // Step 7: Place interactive cubes
        if (keyCubePrefab != null && numberOfKeyCubes > 0)
        {
            PlaceKeyCubes(grid);
        }

        // Final statistics
        int doorsFound = CountTilesByName(grid, "Cube_Door");
        int floorsFound = CountTilesByName(grid, "Cube_Floor");
        float finalCoverage = (float)floorsFound / (width * depth);
        
        Debug.Log($"[MazeController] ✓ Maze generated successfully!");
        Debug.Log($"[MazeController]   - Doors: {doorsFound}");
        Debug.Log($"[MazeController]   - Floors: {floorsFound}");
        Debug.Log($"[MazeController]   - Coverage: {finalCoverage:P2}");
        Debug.Log($"[MazeController]   - Fake paths (dead ends): {fakePathsCreated}");
        Debug.Log($"[MazeController]   - Door position: ({doorPosition.x}, {doorPosition.y})");
        Debug.Log($"[MazeController]   - Start position: ({startPos.x}, {startPos.y})");
    }

    private Dictionary<Vector2Int, GameObject> GenerateMazeWithAlgorithm()
    {
        Dictionary<Vector2Int, GameObject> grid = new Dictionary<Vector2Int, GameObject>();
        
        // Initialize grid with walls (interior cells)
        bool[,] maze = new bool[width, depth]; // true = floor, false = wall
        
        // Initialize all as walls
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < depth; y++)
            {
                maze[x, y] = false;
            }
        }

        // Use Recursive Backtracking to generate maze
        // But with a twist: we'll create a more dense maze by starting from multiple points
        List<Vector2Int> startPoints = new List<Vector2Int>();
        
        // Add center and some random points
        startPoints.Add(new Vector2Int(width / 2, depth / 2));
        startPoints.Add(new Vector2Int(width / 4, depth / 4));
        startPoints.Add(new Vector2Int(3 * width / 4, depth / 4));
        startPoints.Add(new Vector2Int(width / 4, 3 * depth / 4));
        startPoints.Add(new Vector2Int(3 * width / 4, 3 * depth / 4));
        
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        int targetCells = Mathf.RoundToInt(width * depth * targetFloorCoverage);
        int currentCells = 0;
        
        // Generate maze from each start point
        foreach (var startPoint in startPoints)
        {
            if (startPoint.x <= 0 || startPoint.x >= width - 1 || 
                startPoint.y <= 0 || startPoint.y >= depth - 1)
                continue;
                
            Stack<Vector2Int> stack = new Stack<Vector2Int>();
            stack.Push(startPoint);
            
            if (!visited.Contains(startPoint))
            {
                maze[startPoint.x, startPoint.y] = true;
                visited.Add(startPoint);
                currentCells++;
            }
            
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),   // up (1 step for denser maze)
                new Vector2Int(0, -1),  // down
                new Vector2Int(1, 0),   // right
                new Vector2Int(-1, 0)   // left
            };
            
            while (stack.Count > 0 && currentCells < targetCells)
            {
                Vector2Int current = stack.Peek();
                List<Vector2Int> neighbors = new List<Vector2Int>();
                
                // Find unvisited neighbors (allowing adjacent cells for denser maze)
                foreach (var dir in directions)
                {
                    Vector2Int next = current + dir;
                    
                    if (next.x > 0 && next.x < width - 1 && 
                        next.y > 0 && next.y < depth - 1 && 
                        !visited.Contains(next))
                    {
                        neighbors.Add(next);
                    }
                }
                
                if (neighbors.Count > 0)
                {
                    // Choose random neighbor
                    Vector2Int chosen = neighbors[Random.Range(0, neighbors.Count)];
                    
                    // Carve path (no wall between for denser maze)
                    maze[chosen.x, chosen.y] = true;
                    visited.Add(chosen);
                    stack.Push(chosen);
                    currentCells++;
                    
                    // Sometimes add adjacent cell for wider paths
                    if (Random.value < 0.2f && currentCells < targetCells)
                    {
                        Vector2Int moveDir = chosen - current;
                        List<Vector2Int> adjacentDirs = new List<Vector2Int>();
                        foreach (var dir in directions)
                        {
                            // Don't go back, but allow perpendicular directions
                            if (dir != -moveDir)
                            {
                                adjacentDirs.Add(dir);
                            }
                        }
                        
                        if (adjacentDirs.Count > 0)
                        {
                            Vector2Int adjacentDir = adjacentDirs[Random.Range(0, adjacentDirs.Count)];
                            Vector2Int adjacent = chosen + adjacentDir;
                            if (adjacent.x > 0 && adjacent.x < width - 1 && 
                                adjacent.y > 0 && adjacent.y < depth - 1 && 
                                !visited.Contains(adjacent))
                            {
                                maze[adjacent.x, adjacent.y] = true;
                                visited.Add(adjacent);
                                currentCells++;
                            }
                        }
                    }
                }
                else
                {
                    // Backtrack
                    stack.Pop();
                }
            }
        }
        
        // Connect isolated areas by creating bridges (more aggressive)
        int bridgeAttempts = Mathf.Max(200, width * depth / 2);
        for (int attempt = 0; attempt < bridgeAttempts && currentCells < targetCells; attempt++)
        {
            int x = Random.Range(1, width - 1);
            int y = Random.Range(1, depth - 1);
            
            if (!maze[x, y])
            {
                // Count adjacent floors
                int adjacentFloors = 0;
                foreach (var dir in new Vector2Int[] { 
                    new Vector2Int(0, 1), new Vector2Int(0, -1), 
                    new Vector2Int(1, 0), new Vector2Int(-1, 0) })
                {
                    Vector2Int check = new Vector2Int(x, y) + dir;
                    if (check.x >= 0 && check.x < width && check.y >= 0 && check.y < depth && maze[check.x, check.y])
                    {
                        adjacentFloors++;
                    }
                }
                
                // Add floor if it connects areas (more permissive for denser maze)
                if (adjacentFloors >= 2 || (adjacentFloors >= 1 && Random.value < 0.4f) || currentCells < targetCells * 0.8f)
                {
                    maze[x, y] = true;
                    currentCells++;
                }
            }
        }
        
        Debug.Log($"[MazeController] Maze generation complete. Cells: {currentCells}/{targetCells} ({(float)currentCells/(width*depth):P2} coverage)");
        
        // Convert maze array to grid dictionary
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < depth; y++)
            {
                Vector2Int key = new Vector2Int(x, y);
                if (maze[x, y])
                {
                    CreateTileAt(grid, key, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                }
                else
                {
                    CreateTileAt(grid, key, wallPrefab, "WFC/Tiles_Maze/Cube_Wall", "Wall");
                }
            }
        }
        
        return grid;
    }

    private void ExpandMazePaths(Dictionary<Vector2Int, GameObject> grid, Vector2Int startPos, Vector2Int doorPos)
    {
        // Create additional branching paths to increase exploration
        List<Vector2Int> floorCells = new List<Vector2Int>();
        foreach (var kv in grid)
        {
            if (kv.Value != null)
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                if (name.Contains("Cube_Floor") || name.Contains("Floor"))
                {
                    floorCells.Add(kv.Key);
                }
            }
        }
        
        // Add branches from existing floors
        int branchesToAdd = Mathf.RoundToInt(floorCells.Count * 0.3f); // 30% more branches
        Vector2Int[] dirs = new Vector2Int[] { 
            new Vector2Int(0, 1), new Vector2Int(0, -1), 
            new Vector2Int(1, 0), new Vector2Int(-1, 0) 
        };
        
        for (int i = 0; i < branchesToAdd; i++)
        {
            if (floorCells.Count == 0) break;
            
            Vector2Int randomFloor = floorCells[Random.Range(0, floorCells.Count)];
            Vector2Int dir = dirs[Random.Range(0, dirs.Length)];
            Vector2Int newPos = randomFloor + dir;
            
            if (newPos.x > 0 && newPos.x < width - 1 && 
                newPos.y > 0 && newPos.y < depth - 1 &&
                !grid.ContainsKey(newPos))
            {
                CreateTileAt(grid, newPos, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                floorCells.Add(newPos);
            }
        }
    }

    private int AddFakePaths(Dictionary<Vector2Int, GameObject> grid, Vector2Int startPos, Vector2Int doorPos)
    {
        Debug.Log("[MazeController] Adding fake paths (dead ends) to increase difficulty...");
        
        // Get the main path from start to door (to avoid creating fake paths from it initially)
        HashSet<Vector2Int> mainPath = GetMainPathCells(grid, startPos, doorPos);
        
        // Collect all floor cells that can be used as branch points
        // Prioritize main path cells for more deceptive fake paths
        List<Vector2Int> mainPathBranchPoints = new List<Vector2Int>();
        List<Vector2Int> otherBranchPoints = new List<Vector2Int>();
        
        foreach (var kv in grid)
        {
            if (kv.Value != null)
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                if (name.Contains("Cube_Floor") || name.Contains("Floor") || name.Contains("Door"))
                {
                    // Skip start and door positions
                    if (kv.Key == startPos || kv.Key == doorPos)
                        continue;
                    
                    if (mainPath.Contains(kv.Key))
                    {
                        mainPathBranchPoints.Add(kv.Key);
                    }
                    else if (Random.value < fakePathBranchProbability)
                    {
                        otherBranchPoints.Add(kv.Key);
                    }
                }
            }
        }
        
        // Combine lists with preference for main path
        List<Vector2Int> branchPoints = new List<Vector2Int>();
        branchPoints.AddRange(mainPathBranchPoints);
        branchPoints.AddRange(otherBranchPoints);
        
        if (branchPoints.Count == 0)
        {
            Debug.LogWarning("[MazeController] No branch points found for fake paths.");
            return 0;
        }
        
        // Determine number of fake paths to create
        int numFakePaths = Random.Range(minFakePaths, maxFakePaths + 1);
        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // up
            new Vector2Int(0, -1),  // down
            new Vector2Int(1, 0),   // right
            new Vector2Int(-1, 0)   // left
        };
        
        int fakePathsCreated = 0;
        int attempts = 0;
        int maxAttempts = numFakePaths * 10; // Limit attempts to avoid infinite loop
        
        while (fakePathsCreated < numFakePaths && attempts < maxAttempts)
        {
            attempts++;
            
            // Pick a random branch point
            Vector2Int branchPoint = branchPoints[Random.Range(0, branchPoints.Count)];
            
            // Find available directions (where there's a wall or empty space)
            List<Vector2Int> availableDirs = new List<Vector2Int>();
            foreach (var dir in directions)
            {
                Vector2Int checkPos = branchPoint + dir;
                
                // Check if position is valid and has a wall or is empty
                if (checkPos.x > 0 && checkPos.x < width - 1 && 
                    checkPos.y > 0 && checkPos.y < depth - 1)
                {
                    bool canBranch = false;
                    if (!grid.ContainsKey(checkPos))
                    {
                        // Empty space, can create path
                        canBranch = true;
                    }
                    else if (grid.TryGetValue(checkPos, out GameObject tile))
                    {
                        string tileName = tile.name.Replace("(Clone)", "").Trim();
                        // Can branch if it's a wall (we'll replace it)
                        canBranch = tileName.Contains("Wall") || tileName.Contains("Corner");
                    }
                    
                    if (canBranch)
                    {
                        // Make sure we're not branching into the door
                        if (checkPos != doorPos)
                        {
                            availableDirs.Add(dir);
                        }
                    }
                }
            }
            
            if (availableDirs.Count == 0)
                continue;
            
            // Choose a direction
            Vector2Int chosenDir = availableDirs[Random.Range(0, availableDirs.Count)];
            int pathLength = Random.Range(minFakePathLength, maxFakePathLength + 1);
            
            // Create the fake path
            List<Vector2Int> fakePath = new List<Vector2Int>();
            Vector2Int currentPos = branchPoint;
            bool pathValid = true;
            
            for (int i = 0; i < pathLength; i++)
            {
                Vector2Int nextPos = currentPos + chosenDir;
                
                // Check bounds
                if (nextPos.x <= 0 || nextPos.x >= width - 1 || 
                    nextPos.y <= 0 || nextPos.y >= depth - 1)
                {
                    pathValid = false;
                    break;
                }
                
                // Don't create path through door or start position
                if (nextPos == doorPos || nextPos == startPos)
                {
                    pathValid = false;
                    break;
                }
                
                // Check if we hit an existing floor (path intersects with real path)
                if (grid.TryGetValue(nextPos, out GameObject existingTile))
                {
                    string tileName = existingTile.name.Replace("(Clone)", "").Trim();
                    if (tileName.Contains("Floor") || tileName.Contains("Door"))
                    {
                        // Hit an existing floor, stop here (but this path is still valid as fake)
                        break;
                    }
                    // If it's a wall, we can replace it
                }
                
                fakePath.Add(nextPos);
                currentPos = nextPos;
                
                // Sometimes change direction to make paths more winding and deceptive
                // 60% continue straight, 25% turn, 15% slight curve
                float directionChange = Random.value;
                if (directionChange < 0.25f && i > 0)
                {
                    // Turn perpendicular to current direction (sharp turn)
                    // Two vectors are perpendicular if their dot product is 0
                    // Dot product for Vector2Int: a.x * b.x + a.y * b.y
                    List<Vector2Int> perpendicularDirs = new List<Vector2Int>();
                    foreach (var dir in directions)
                    {
                        // Calculate dot product manually
                        int dotProduct = chosenDir.x * dir.x + chosenDir.y * dir.y;
                        if (dotProduct == 0)
                        {
                            perpendicularDirs.Add(dir);
                        }
                    }
                    
                    if (perpendicularDirs.Count > 0)
                    {
                        chosenDir = perpendicularDirs[Random.Range(0, perpendicularDirs.Count)];
                    }
                }
                else if (directionChange < 0.4f && i > 1)
                {
                    // Slight curve - continue mostly in same direction but allow diagonal-like movement
                    // This is handled by the natural path creation, but we can add variation
                }
            }
            
            if (pathValid && fakePath.Count > 0)
            {
                // Create the fake path (floors)
                foreach (var pos in fakePath)
                {
                    if (grid.TryGetValue(pos, out GameObject tile))
                    {
                        string tileName = tile.name.Replace("(Clone)", "").Trim();
                        if (tileName.Contains("Wall") || tileName.Contains("Corner"))
                        {
                            ReplaceTile(grid, pos, tile, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                        }
                    }
                    else
                    {
                        CreateTileAt(grid, pos, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                    }
                }
                
                // Block the end of the fake path with a wall (dead end)
                Vector2Int endPos = fakePath[fakePath.Count - 1];
                Vector2Int wallPos = endPos + chosenDir;
                
                // Make sure wall position is valid
                if (wallPos.x > 0 && wallPos.x < width - 1 && 
                    wallPos.y > 0 && wallPos.y < depth - 1 &&
                    wallPos != doorPos && wallPos != startPos)
                {
                    if (!grid.ContainsKey(wallPos))
                    {
                        CreateTileAt(grid, wallPos, wallPrefab, "WFC/Tiles_Maze/Cube_Wall", "Wall");
                    }
                    else if (grid.TryGetValue(wallPos, out GameObject endTile))
                    {
                        string endTileName = endTile.name.Replace("(Clone)", "").Trim();
                        if (!endTileName.Contains("Wall") && !endTileName.Contains("Corner"))
                        {
                            ReplaceTile(grid, wallPos, endTile, wallPrefab, "WFC/Tiles_Maze/Cube_Wall", "Wall");
                        }
                    }
                }
                
                fakePathsCreated++;
            }
        }
        
        Debug.Log($"[MazeController] Created {fakePathsCreated} fake paths (dead ends)");
        return fakePathsCreated;
    }

    private HashSet<Vector2Int> GetMainPathCells(Dictionary<Vector2Int, GameObject> grid, Vector2Int startPos, Vector2Int doorPos)
    {
        HashSet<Vector2Int> mainPath = new HashSet<Vector2Int>();
        
        // Find path using A* or BFS
        List<Vector2Int> path = FindPath(grid, startPos, doorPos);
        
        if (path != null && path.Count > 0)
        {
            foreach (var pos in path)
            {
                mainPath.Add(pos);
            }
        }
        else
        {
            // If pathfinding fails, use direct path
            path = CreateDirectPath(startPos, doorPos);
            foreach (var pos in path)
            {
                mainPath.Add(pos);
            }
        }
        
        return mainPath;
    }

    private void EnsurePathFromStartToDoor(Dictionary<Vector2Int, GameObject> grid, Vector2Int startPos, Vector2Int doorPos)
    {
        // Use A* or simple pathfinding to ensure there's a path
        // For simplicity, we'll use a direct path with some variation
        
        List<Vector2Int> path = FindPath(grid, startPos, doorPos);
        
        if (path == null || path.Count == 0)
        {
            // Create a direct path
            path = CreateDirectPath(startPos, doorPos);
        }
        
        // Ensure all path cells are floors
        foreach (var pos in path)
        {
            if (grid.TryGetValue(pos, out GameObject tile))
            {
                string name = tile.name.Replace("(Clone)", "").Trim();
                if (name.Contains("Wall") || name.Contains("Corner"))
                {
                    ReplaceTile(grid, pos, tile, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                }
            }
            else
            {
                CreateTileAt(grid, pos, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
            }
        }
    }

    private List<Vector2Int> FindPath(Dictionary<Vector2Int, GameObject> grid, Vector2Int start, Vector2Int goal)
    {
        // Simple BFS pathfinding
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        
        queue.Enqueue(start);
        visited.Add(start);
        cameFrom[start] = start;
        
        Vector2Int[] dirs = new Vector2Int[] { 
            new Vector2Int(0, 1), new Vector2Int(0, -1), 
            new Vector2Int(1, 0), new Vector2Int(-1, 0) 
        };
        
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            
            if (current == goal)
            {
                // Reconstruct path
                List<Vector2Int> path = new List<Vector2Int>();
                Vector2Int node = goal;
                while (node != start)
                {
                    path.Add(node);
                    node = cameFrom[node];
                }
                path.Add(start);
                path.Reverse();
                return path;
            }
            
            foreach (var dir in dirs)
            {
                Vector2Int next = current + dir;
                
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= depth)
                    continue;
                    
                if (visited.Contains(next))
                    continue;
                
                // Check if cell is walkable (floor, door, or can be converted)
                bool walkable = false;
                if (grid.TryGetValue(next, out GameObject tile))
                {
                    string name = tile.name.Replace("(Clone)", "").Trim();
                    walkable = name.Contains("Floor") || name.Contains("Door");
                }
                else
                {
                    // Empty cell, consider it walkable if we're pathfinding
                    walkable = true;
                }
                
                if (walkable)
                {
                    visited.Add(next);
                    cameFrom[next] = current;
                    queue.Enqueue(next);
                }
            }
        }
        
        return null; // No path found
    }

    private List<Vector2Int> CreateDirectPath(Vector2Int start, Vector2Int goal)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        
        // Create a winding path with some randomness
        Vector2Int current = start;
        path.Add(current);
        
        while (current != goal)
        {
            Vector2Int diff = goal - current;
            Vector2Int move = Vector2Int.zero;
            
            // Move towards goal with some randomness
            if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
            {
                move.x = diff.x > 0 ? 1 : -1;
                if (Random.value < 0.3f && diff.y != 0) // 30% chance to go perpendicular
                {
                    move.x = 0;
                    move.y = diff.y > 0 ? 1 : -1;
                }
            }
            else
            {
                move.y = diff.y > 0 ? 1 : -1;
                if (Random.value < 0.3f && diff.x != 0)
                {
                    move.y = 0;
                    move.x = diff.x > 0 ? 1 : -1;
                }
            }
            
            current += move;
            if (current.x >= 0 && current.x < width && current.y >= 0 && current.y < depth)
            {
                path.Add(current);
            }
            else
            {
                break;
            }
        }
        
        return path;
    }

    private bool VerifyAllFloorsConnected(Dictionary<Vector2Int, GameObject> grid, Vector2Int doorPosition)
    {
        // Build grid representation
        CellType[,] cellGrid = BuildCellTypeGrid(grid);
        
        // Flood fill from door
        HashSet<Vector2Int> connectedCells = FloodFillFromDoor(cellGrid, doorPosition);
        
        // Count all floors
        HashSet<Vector2Int> allFloors = new HashSet<Vector2Int>();
        foreach (var kv in grid)
        {
            if (kv.Value != null)
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                if (name.Contains("Cube_Floor") || name.Contains("Floor"))
                {
                    allFloors.Add(kv.Key);
                }
            }
        }
        
        // Check if all floors are connected
        foreach (var floor in allFloors)
        {
            if (!connectedCells.Contains(floor))
            {
                return false;
            }
        }
        
        return allFloors.Count > 0;
    }

    private void ConnectAllFloors(Dictionary<Vector2Int, GameObject> grid, Vector2Int doorPosition)
    {
        // Build grid representation
        CellType[,] cellGrid = BuildCellTypeGrid(grid);
        HashSet<Vector2Int> connectedCells = FloodFillFromDoor(cellGrid, doorPosition);
        
        // Find disconnected floor groups
        List<HashSet<Vector2Int>> floorGroups = new List<HashSet<Vector2Int>>();
        HashSet<Vector2Int> processed = new HashSet<Vector2Int>();
        
        foreach (var kv in grid)
        {
            if (kv.Value != null && !processed.Contains(kv.Key))
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                if ((name.Contains("Cube_Floor") || name.Contains("Floor")) && !connectedCells.Contains(kv.Key))
                {
                    // Found a disconnected floor, flood fill to find its group
                    HashSet<Vector2Int> group = FloodFillFromPosition(cellGrid, kv.Key);
                    floorGroups.Add(group);
                    foreach (var pos in group)
                    {
                        processed.Add(pos);
                    }
                }
            }
        }
        
        // Connect each disconnected group to the main connected area
        foreach (var group in floorGroups)
        {
            if (group.Count == 0) continue;
            
            // Find closest point in group to connected area
            Vector2Int groupPoint = group.First();
            Vector2Int closestConnected = FindClosestConnectedPoint(cellGrid, groupPoint, connectedCells);
            
            if (closestConnected.x >= 0)
            {
                // Create path between group and connected area
                List<Vector2Int> path = FindPathBetween(cellGrid, groupPoint, closestConnected);
                foreach (var pos in path)
                {
                    if (!grid.ContainsKey(pos) || grid[pos] == null)
                    {
                        CreateTileAt(grid, pos, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                    }
                    else
                    {
                        string name = grid[pos].name.Replace("(Clone)", "").Trim();
                        if (name.Contains("Wall") || name.Contains("Corner"))
                        {
                            ReplaceTile(grid, pos, grid[pos], floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
                        }
                    }
                    connectedCells.Add(pos);
                }
            }
        }
    }

    private HashSet<Vector2Int> FloodFillFromPosition(CellType[,] grid, Vector2Int start)
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        
        queue.Enqueue(start);
        visited.Add(start);
        
        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };
        
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            
            foreach (var dir in dirs)
            {
                Vector2Int next = current + dir;
                
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= depth)
                    continue;
                    
                if (visited.Contains(next))
                    continue;
                
                CellType cellType = grid[next.x, next.y];
                if (cellType == CellType.Floor || cellType == CellType.Door)
                {
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }
        }
        
        return visited;
    }

    private Vector2Int FindClosestConnectedPoint(CellType[,] grid, Vector2Int from, HashSet<Vector2Int> connected)
    {
        // BFS to find closest connected point
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        
        queue.Enqueue(from);
        visited.Add(from);
        
        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };
        
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            
            if (connected.Contains(current))
            {
                return current;
            }
            
            foreach (var dir in dirs)
            {
                Vector2Int next = current + dir;
                
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= depth)
                    continue;
                    
                if (visited.Contains(next))
                    continue;
                
                // Can traverse through walls to find connection
                visited.Add(next);
                queue.Enqueue(next);
            }
        }
        
        return new Vector2Int(-1, -1); // Not found
    }

    private List<Vector2Int> FindPathBetween(CellType[,] grid, Vector2Int start, Vector2Int goal)
    {
        // Simple pathfinding that can go through walls
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        
        queue.Enqueue(start);
        visited.Add(start);
        cameFrom[start] = start;
        
        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };
        
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            
            if (current == goal)
            {
                // Reconstruct path
                List<Vector2Int> path = new List<Vector2Int>();
                Vector2Int node = goal;
                while (node != start)
                {
                    path.Add(node);
                    node = cameFrom[node];
                }
                path.Reverse();
                return path;
            }
            
            foreach (var dir in dirs)
            {
                Vector2Int next = current + dir;
                
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= depth)
                    continue;
                    
                if (visited.Contains(next))
                    continue;
                
                visited.Add(next);
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }
        
        return new List<Vector2Int>(); // No path found
    }

    private CellType[,] BuildCellTypeGrid(Dictionary<Vector2Int, GameObject> map)
    {
        CellType[,] grid = new CellType[width, depth];
        
        // Initialize all as empty
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < depth; y++)
            {
                grid[x, y] = CellType.Empty;
            }
        }
        
        // Fill from map
        foreach (var kv in map)
        {
            var key = kv.Key;
            if (key.x < 0 || key.x >= width || key.y < 0 || key.y >= depth) continue;
            
            if (kv.Value != null)
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                
                if (name.Contains("Cube_Door") || name.Contains("Door"))
                {
                    grid[key.x, key.y] = CellType.Door;
                }
                else if (name.Contains("Cube_Floor") || name.Contains("Floor"))
                {
                    grid[key.x, key.y] = CellType.Floor;
                }
                else if (name.Contains("Cube_Wall") || name.Contains("Cube_Corner") || 
                         name.Contains("Wall") || name.Contains("Corner"))
                {
                    grid[key.x, key.y] = CellType.Wall;
                }
            }
        }
        
        return grid;
    }

    private HashSet<Vector2Int> FloodFillFromDoor(CellType[,] grid, Vector2Int doorPosition)
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        
        // Start from door (treat door as walkable)
        if (doorPosition.x >= 0 && doorPosition.x < width && 
            doorPosition.y >= 0 && doorPosition.y < depth)
        {
            queue.Enqueue(doorPosition);
            visited.Add(doorPosition);
        }
        
        // 4-directional neighbors
        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // up
            new Vector2Int(0, -1),  // down
            new Vector2Int(1, 0),   // right
            new Vector2Int(-1, 0)   // left
        };
        
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            
            foreach (var dir in directions)
            {
                Vector2Int next = current + dir;
                
                // Check bounds
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= depth)
                    continue;
                
                // Skip if already visited
                if (visited.Contains(next))
                    continue;
                
                // Only traverse floors and doors (walkable cells)
                CellType cellType = grid[next.x, next.y];
                if (cellType == CellType.Floor || cellType == CellType.Door)
                {
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }
        }
        
        return visited;
    }

    private void FindGroupTransform()
    {
        if (outputRoot == null) return;

        if (outputRoot.childCount > 0)
        {
            groupTransform = outputRoot.GetChild(0);
        }
        else
        {
            foreach (Transform child in outputRoot)
            {
                if (child.name.Contains("Training") || child.name.Contains("maze") || 
                    child.name.Contains("Tile") || child.name.Contains("Root"))
                {
                    groupTransform = child;
                    break;
                }
            }
        }
    }

    private Dictionary<Vector2Int, GameObject> BuildCompleteGridMap(Transform root)
    {
        var map = new Dictionary<Vector2Int, GameObject>();
        
        if (root == null) return map;

        foreach (Transform child in root)
        {
            if (child == null) continue;
            
            Vector3 localPos = child.localPosition;
            int gx = Mathf.RoundToInt(localPos.x / gridSize);
            int gy = Mathf.RoundToInt(localPos.y / gridSize);
            
            var key = new Vector2Int(gx, gy);
            
            if (gx < 0 || gx >= width || gy < 0 || gy >= depth)
                continue;
            
            if (!map.ContainsKey(key)) 
            {
                map[key] = child.gameObject;
            }
            else
            {
                var existing = map[key];
                string existingName = existing.name.Replace("(Clone)", "").Trim();
                string newName = child.name.Replace("(Clone)", "").Trim();
                
                bool existingIsWall = existingName.Contains("Wall") || existingName.Contains("Corner");
                bool newIsWall = newName.Contains("Wall") || newName.Contains("Corner");
                
                if (newIsWall && !existingIsWall)
                {
                    DestroyTile(existing);
                    map[key] = child.gameObject;
                }
                else
                {
                    DestroyTile(child.gameObject);
                }
            }
        }
        
        return map;
    }

    private void EnforcePerimeterWalls(Dictionary<Vector2Int, GameObject> map)
    {
        int minX = 0;
        int maxX = width - 1;
        int minY = 0;
        int maxY = depth - 1;

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                bool isPerimeter = (x == minX || x == maxX || y == minY || y == maxY);
                
                if (!isPerimeter) continue;

                var key = new Vector2Int(x, y);
                
                // Don't replace door
                if (map.TryGetValue(key, out GameObject go))
                {
                    string name = go.name.Replace("(Clone)", "").Trim();
                    if (name.Contains("Door"))
                    {
                        continue;
                    }
                }
                
                // Ensure perimeter is wall
                if (!map.TryGetValue(key, out GameObject existing) || 
                    (!existing.name.Contains("Wall") && !existing.name.Contains("Corner")))
                {
                    if (existing != null)
                    {
                        ReplaceTile(map, key, existing, wallPrefab, "WFC/Tiles_Maze/Cube_Wall", "Wall");
                    }
                    else
                    {
                        CreateTileAt(map, key, wallPrefab, "WFC/Tiles_Maze/Cube_Wall", "Wall");
                    }
                }
            }
        }
    }

    private Vector2Int PlaceDoorOnPerimeter(Dictionary<Vector2Int, GameObject> map)
    {
        // Remove all existing doors
        var doorsToRemove = new List<Vector2Int>();
        foreach (var kv in map)
        {
            if (kv.Value != null)
            {
                string name = kv.Value.name.Replace("(Clone)", "").Trim();
                if (name.Contains("Cube_Door") || name.Contains("Door"))
                {
                    doorsToRemove.Add(kv.Key);
                }
            }
        }
        
        foreach (var key in doorsToRemove)
        {
            if (map.TryGetValue(key, out GameObject door))
            {
                ReplaceTile(map, key, door, floorPrefab, "WFC/Tiles_Maze/Cube_Floor", "Floor");
            }
        }

        // Choose a perimeter position (prefer corners or mid-edges)
        int minX = 0;
        int maxX = width - 1;
        int minY = 0;
        int maxY = depth - 1;
        
        List<Vector2Int> candidates = new List<Vector2Int>();
        
        // Add corners
        candidates.Add(new Vector2Int(minX, minY));
        candidates.Add(new Vector2Int(maxX, minY));
        candidates.Add(new Vector2Int(minX, maxY));
        candidates.Add(new Vector2Int(maxX, maxY));
        
        // Add mid-edges
        candidates.Add(new Vector2Int(width / 2, minY));
        candidates.Add(new Vector2Int(width / 2, maxY));
        candidates.Add(new Vector2Int(minX, depth / 2));
        candidates.Add(new Vector2Int(maxX, depth / 2));
        
        // Filter valid candidates (not walls if possible)
        List<Vector2Int> validCandidates = new List<Vector2Int>();
        foreach (var candidate in candidates)
        {
            if (candidate.x >= 0 && candidate.x < width && candidate.y >= 0 && candidate.y < depth)
            {
                validCandidates.Add(candidate);
            }
        }
        
        if (validCandidates.Count == 0)
        {
            validCandidates.Add(new Vector2Int(minX, minY));
        }
        
        Vector2Int doorPos = validCandidates[Random.Range(0, validCandidates.Count)];
        
        // Place door
        if (map.TryGetValue(doorPos, out GameObject tile))
        {
            ReplaceTile(map, doorPos, tile, doorPrefab, "WFC/Tiles_Maze/Cube_Door", "Door");
        }
        else
        {
            CreateTileAt(map, doorPos, doorPrefab, "WFC/Tiles_Maze/Cube_Door", "Door");
        }
        
        return doorPos;
    }

    private int CountTilesByName(Dictionary<Vector2Int, GameObject> map, string shortName)
    {
        int c = 0;
        foreach (var kv in map)
        {
            if (kv.Value == null) continue;
            string name = kv.Value.name.Replace("(Clone)", "").Trim();
            if (name.Contains(shortName)) c++;
        }
        return c;
    }

    private void ReplaceTile(Dictionary<Vector2Int, GameObject> map, Vector2Int key, GameObject oldTile, 
        GameObject prefab, string resourceName, string namePattern)
    {
        if (oldTile == null) return;
        
        var pos = oldTile.transform.localPosition;
        var rot = oldTile.transform.localRotation;
        var parent = oldTile.transform.parent;
        
        GameObject newTile = null;
        
        if (prefab != null)
        {
            newTile = Instantiate(prefab, parent);
        }
        else
        {
            var resourcePrefab = Resources.Load<GameObject>(resourceName);
            if (resourcePrefab == null)
            {
                // Try alternative paths
                string[] alternatives = {
                    resourceName.Replace("WFC/Tiles_Maze/", ""),
                    "Cube_Floor", "Cube_Wall", "Cube_Door"
                };
                
                foreach (var alt in alternatives)
                {
                    resourcePrefab = Resources.Load<GameObject>(alt);
                    if (resourcePrefab != null) break;
                }
            }
            
            if (resourcePrefab != null)
            {
                newTile = Instantiate(resourcePrefab, parent);
            }
        }
        
        if (newTile != null)
        {
            newTile.transform.localPosition = pos;
            newTile.transform.localRotation = rot;
            newTile.name = prefab != null ? prefab.name : newTile.name;
            map[key] = newTile;
            DestroyTile(oldTile);
        }
        else
        {
            // Last resort: rename
            oldTile.name = oldTile.name.Replace("Wall", namePattern)
                                       .Replace("Floor", namePattern)
                                       .Replace("Door", namePattern);
        }
    }

    private void CreateTileAt(Dictionary<Vector2Int, GameObject> map, Vector2Int key, 
        GameObject prefab, string resourceName, string namePattern)
    {
        if (groupTransform == null) return;
        if (map.ContainsKey(key) && map[key] != null) return; // Already exists
        
        var pos = new Vector3(key.x * gridSize, key.y * gridSize, 0f);
        GameObject newTile = null;
        
        if (prefab != null)
        {
            newTile = Instantiate(prefab, groupTransform);
        }
        else
        {
            var resourcePrefab = Resources.Load<GameObject>(resourceName);
            if (resourcePrefab == null)
            {
                // Try alternative paths
                string[] alternatives = {
                    resourceName.Replace("WFC/Tiles_Maze/", ""),
                    "Cube_Floor", "Cube_Wall", "Cube_Door"
                };
                
                foreach (var alt in alternatives)
                {
                    resourcePrefab = Resources.Load<GameObject>(alt);
                    if (resourcePrefab != null) break;
                }
            }
            
            if (resourcePrefab != null)
            {
                newTile = Instantiate(resourcePrefab, groupTransform);
            }
        }
        
        if (newTile != null)
        {
            newTile.transform.localPosition = pos;
            newTile.transform.localRotation = Quaternion.identity;
            newTile.name = prefab != null ? prefab.name : (resourceName.Contains("/") ? resourceName.Split('/').Last() : resourceName);
            map[key] = newTile;
        }
    }

    private void ClearGeneratedOutput(Transform root)
    {
        if (root == null) return;
        
        var children = new List<GameObject>();
        foreach (Transform t in root)
        {
            if (t != null) children.Add(t.gameObject);
        }
        
        foreach (var g in children)
        {
            DestroyTile(g);
        }
        
        if (groupTransform != null && groupTransform != root)
        {
            children.Clear();
            foreach (Transform t in groupTransform)
            {
                if (t != null) children.Add(t.gameObject);
            }
            foreach (var g in children)
            {
                DestroyTile(g);
            }
        }
        
        if (wfc != null)
        {
            wfc.model = null;
            wfc.rendering = null;
        }
    }

    private void DestroyTile(GameObject tile)
    {
        if (tile == null) return;
        
        #if UNITY_EDITOR
        if (Application.isPlaying)
        {
            Destroy(tile);
        }
        else
        {
            DestroyImmediate(tile);
        }
        #else
        Destroy(tile);
        #endif
    }

    private void PlaceKeyCubes(Dictionary<Vector2Int, GameObject> grid)
    {
        List<Vector2Int> floorPositions = new List<Vector2Int>();

        // collect all floor cells
        foreach (var kv in grid)
        {
            if (kv.Value == null) continue;
            string name = kv.Value.name.Replace("(Clone)", "").Trim();

            if (name.Contains("Floor"))
                floorPositions.Add(kv.Key);
        }

        if (floorPositions.Count == 0)
        {
            Debug.LogWarning("[MazeController] No floors available to place key cubes.");
            return;
        }

        for (int i = 0; i < numberOfKeyCubes; i++)
        {
            Vector2Int pos = floorPositions[Random.Range(0, floorPositions.Count)];

            // Y = world vertical axis for VR
            Vector3 worldPos = new Vector3(
                pos.x * gridSize,
                1f,                 // spawn cube above the floor
                pos.y * gridSize
            );

            Instantiate(keyCubePrefab, worldPos, Quaternion.identity);
        }

        Debug.Log($"[MazeController] Placed {numberOfKeyCubes} interactive cubes.");
    }

    public void ClearInternalGroup()
    {
        groupTransform = null;
    }

    #if UNITY_EDITOR
    [CustomEditor(typeof(MazeGeneratorController))]
    public class MazeGeneratorControllerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            
            MazeGeneratorController controller = (MazeGeneratorController)target;
            
            GUILayout.Space(10);
            if (GUILayout.Button("Generate Maze & Enforce Single Exit", GUILayout.Height(30)))
            {
                controller.GenerateAndFix();
            }
        }
    }
    #endif
}

