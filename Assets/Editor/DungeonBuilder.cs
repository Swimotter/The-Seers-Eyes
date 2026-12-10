using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;


public static class DungeonBuilder
{
  private enum Side
  {
    North,
    South,
    East,
    West
  }

  private const string ScenePath = "Assets/Scenes/Game.unity";
  private const string NavMeshDataPath = "Assets/Scenes/Game/NavMesh-NavMeshSurface.asset";
  private const string RootName = "Dungeon";
  private const string PrefabFolder = "Assets/Prefabs";
  private const string RoomMaterialPath = "Assets/VRTemplateAssets/Materials/Environment/Concrete Grey.mat";
  private const string PlateMaterialPath = "Assets/VRTemplateAssets/Materials/Locomotion/Blue Standard.mat";

  private const float WallThickness = 0.3f;
  private const float WallHeight = 4f;
  private const float DoorWidth = 3f;
  private const float DoorHeight = 3f;
  private const float CorridorLength = 5f;
  private const float HubHalf = 7f;

  private static readonly Vector3 DoorOpenOffset = new(0f, 3.2f, 0f);
  private static readonly Vector3 PlayerStart = new(0f, 0f, -4f);

  private static readonly Dictionary<string, Door> doors = new();

  private static Material roomMaterial;
  private static Material plateMaterial;
  private static GameObject playerObject;
  private static readonly List<GameObject> spawned = new();
  private static readonly List<GameObject> sleepers = new();

  [MenuItem("Seer/Build Dungeon")]
  public static void Build()
  {
    if (SceneManager.GetActiveScene().path != ScenePath)
    {
      Debug.LogWarning($"[Dungeon] The active scene is not {ScenePath}; nothing built.");
      return;
    }

    roomMaterial = AssetDatabase.LoadAssetAtPath<Material>(RoomMaterialPath);
    if (roomMaterial == null)
    {
      Debug.LogWarning($"[Dungeon] Material not found at {RoomMaterialPath}; using the default material.");
    }

    plateMaterial = AssetDatabase.LoadAssetAtPath<Material>(PlateMaterialPath);
    if (plateMaterial == null)
    {
      Debug.LogWarning($"[Dungeon] Material not found at {PlateMaterialPath}; using the default material.");
    }

    PlayerController player = Object.FindFirstObjectByType<PlayerController>();
    playerObject = player != null ? player.gameObject : null;

    doors.Clear();
    spawned.Clear();
    sleepers.Clear();

    GameObject oldRoot = FindSceneObject(RootName);
    if (oldRoot != null)
    {
      Object.DestroyImmediate(oldRoot);
    }

    GameObject root = new(RootName);
    Undo.RegisterCreatedObjectUndo(root, "Build Dungeon");

    // Hub: a doorway with a door slab on each side
    Transform hub = Room("Hub", Vector3.zero, new Vector3(14f, 0f, 14f), root.transform,
      new[] { Side.North, Side.South, Side.East, Side.West });
    doors["hubWest"] = Doorway(hub, "Door West", new Vector3(-HubHalf, 0f, 0f), true, true);
    doors["hubEast"] = Doorway(hub, "Door East", new Vector3(HubHalf, 0f, 0f), true, false);
    doors["hubNorth"] = Doorway(hub, "Door North", new Vector3(0f, 0f, HubHalf), false, false);
    doors["hubSouth"] = Doorway(hub, "Door South", new Vector3(0f, 0f, -HubHalf), false, false);

    // Spoke rooms, each with a corridor back to the hub
    Transform puzzle1 = Room("Puzzle 1", new Vector3(-17f, 0f, 0f), new Vector3(10f, 0f, 10f), root.transform, new[] { Side.East });
    Corridor("Corridor West", root.transform, new Vector3(-9.5f, 0f, 0f), true);
    Transform fight2 = Room("Fight 2", new Vector3(18f, 0f, 0f), new Vector3(12f, 0f, 12f), root.transform, new[] { Side.West });
    Corridor("Corridor East", root.transform, new Vector3(9.5f, 0f, 0f), true);
    Transform puzzle2 = Room("Puzzle 2", new Vector3(0f, 0f, 17f), new Vector3(10f, 0f, 10f), root.transform, new[] { Side.South });
    Corridor("Corridor North", root.transform, new Vector3(0f, 0f, 9.5f), false);
    ExitCorridor(root.transform);

    PlacePlayer();
    DeactivateSceneObject("Floor");
    CreatePrefab("SwordEnemy", "SwordEnemy");
    CreatePrefab("Watcher Statue", "WatcherStatue");

    BuildPuzzle1(puzzle1);
    BuildHubSwitch(hub);
    BuildFight2(fight2);
    BuildPuzzle2(puzzle2);
    SpawnEnemy(hub, new Vector3(-4f, 0f, 4f));
    SpawnEnemy(hub, new Vector3(4f, 0f, 4f));

    BakeNavMesh();
    ActivateSpawned();

    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
  }

  public static void BuildFromCommandLine()
  {
    EditorSceneManager.OpenScene(ScenePath);
    Build();
    ReportNavMesh();
    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    AssetDatabase.SaveAssets();
    Debug.Log("Dungeon built");
  }

  // Bakes the scene NavMeshSurface over the finished geometry; closed door slabs are left out so doorways stay walkable
  private static void BakeNavMesh()
  {
    NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
    if (surface == null)
    {
      Debug.LogWarning("[Dungeon] No NavMeshSurface in the scene; NavMesh not baked.");
      return;
    }

    List<Collider> doorColliders = new();
    try
    {
      foreach (Door door in doors.Values)
      {
        Collider doorCollider = door.GetComponent<Collider>();
        doorCollider.enabled = false;
        doorColliders.Add(doorCollider);
      }

      BakeSurface(surface);
    }
    finally
    {
      foreach (Collider doorCollider in doorColliders)
      {
        doorCollider.enabled = true;
      }
    }
  }

  private static void BakeSurface(NavMeshSurface surface)
  {

    string dataPath = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : string.Empty;
    if (string.IsNullOrEmpty(dataPath))
    {
      dataPath = NavMeshDataPath;
    }

    // Bake into fresh data every time and store it over the old asset, so the scene keeps pointing at the same file
    surface.navMeshData = null;
    surface.BuildNavMesh();
    EditorUtility.SetDirty(surface);
    if (surface.navMeshData != null)
    {
      AssetDatabase.CreateAsset(surface.navMeshData, dataPath);
    }
  }

  // Spawned objects stay inactive until the bake is done so they do not cut holes in it; agents are then warped onto it
  private static void ActivateSpawned()
  {
    foreach (GameObject instance in spawned)
    {
      instance.SetActive(true);
      NavMeshAgent agent = instance.GetComponent<NavMeshAgent>();
      if (agent == null || agent.Warp(instance.transform.position))
      {
        continue;
      }

      // Agents are not simulated in edit mode, so Warp can refuse; snap the pivot onto the baked mesh instead
      Vector3 feet = instance.transform.position - Vector3.up * agent.baseOffset;
      if (NavMesh.SamplePosition(feet, out NavMeshHit hit, 0.5f, NavMesh.AllAreas))
      {
        instance.transform.position = hit.position + Vector3.up * agent.baseOffset;
      }
      else
      {
        Debug.LogWarning($"[Dungeon] Warp failed for {instance.name} at {instance.transform.position}.");
      }
    }

    // Fight enemies sleep until the encounter starts
    foreach (GameObject sleeper in sleepers)
    {
      sleeper.SetActive(false);
    }
  }

  private static void ReportNavMesh()
  {
    NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
    Debug.Log($"[Dungeon] NavMesh vertices {triangulation.vertices.Length}, triangles {triangulation.indices.Length / 3}");

    GameObject root = FindSceneObject(RootName);
    foreach (SwordEnemy enemy in Object.FindObjectsByType<SwordEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    {
      if (root == null || !enemy.transform.IsChildOf(root.transform))
      {
        continue;
      }

      // The agent pivot sits baseOffset above the feet, so sample at the feet
      NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
      Vector3 position = enemy.transform.position - Vector3.up * agent.baseOffset;
      bool onMesh = NavMesh.SamplePosition(position, out NavMeshHit hit, 0.5f, NavMesh.AllAreas);
      Debug.Log($"[Dungeon] Enemy {enemy.name} at {position} on NavMesh: {onMesh}" + (onMesh ? $" (hit {hit.position})" : string.Empty));
    }
  }

  // Floor (top at y 0) and four walls, with a doorway cut in the middle of each wall in gaps
  private static Transform Room(string name, Vector3 centre, Vector3 size, Transform parent, Side[] gaps)
  {
    GameObject room = new(name);
    room.transform.SetParent(parent, false);
    room.transform.position = centre;

    Slab(room.transform, "Ground", centre + new Vector3(0f, -0.1f, 0f), new Vector3(size.x, 0.2f, size.z), roomMaterial);

    float halfX = size.x / 2f;
    float halfZ = size.z / 2f;
    Wall(room.transform, "Wall North", centre + new Vector3(0f, 0f, halfZ), size.x + WallThickness, true, gaps, Side.North);
    Wall(room.transform, "Wall South", centre + new Vector3(0f, 0f, -halfZ), size.x + WallThickness, true, gaps, Side.South);
    Wall(room.transform, "Wall East", centre + new Vector3(halfX, 0f, 0f), size.z - WallThickness, false, gaps, Side.East);
    Wall(room.transform, "Wall West", centre + new Vector3(-halfX, 0f, 0f), size.z - WallThickness, false, gaps, Side.West);
    return room.transform;
  }

  // A wall along X (alongX) or Z, split around a doorway when its side is in gaps
  private static void Wall(Transform parent, string name, Vector3 centre, float length, bool alongX, Side[] gaps, Side side)
  {
    if (System.Array.IndexOf(gaps, side) < 0)
    {
      Slab(parent, name, centre + new Vector3(0f, WallHeight / 2f, 0f), WallSize(length, alongX, WallHeight), roomMaterial);
      return;
    }

    float sideLength = (length - DoorWidth) / 2f;
    float sideOffset = DoorWidth / 2f + sideLength / 2f;
    Vector3 along = alongX ? Vector3.right : Vector3.forward;
    Slab(parent, name + " A", centre + along * -sideOffset + new Vector3(0f, WallHeight / 2f, 0f), WallSize(sideLength, alongX, WallHeight), roomMaterial);
    Slab(parent, name + " B", centre + along * sideOffset + new Vector3(0f, WallHeight / 2f, 0f), WallSize(sideLength, alongX, WallHeight), roomMaterial);

    float lintelHeight = WallHeight - DoorHeight;
    Slab(parent, name + " Lintel", centre + new Vector3(0f, DoorHeight + lintelHeight / 2f, 0f), WallSize(DoorWidth, alongX, lintelHeight), roomMaterial);
  }

  // Floor and two side walls joining the gap between the hub and a spoke room
  private static void Corridor(string name, Transform parent, Vector3 centre, bool alongX)
  {
    GameObject corridor = new(name);
    corridor.transform.SetParent(parent, false);
    corridor.transform.position = centre;

    Vector3 across = alongX ? Vector3.forward : Vector3.right;
    float wallOffset = (DoorWidth + WallThickness) / 2f;
    Slab(corridor.transform, "Ground", centre + new Vector3(0f, -0.1f, 0f), WallSize(CorridorLength, alongX, 0.2f, DoorWidth), roomMaterial);
    Slab(corridor.transform, "Wall A", centre + across * wallOffset + new Vector3(0f, WallHeight / 2f, 0f), WallSize(CorridorLength, alongX, WallHeight), roomMaterial);
    Slab(corridor.transform, "Wall B", centre - across * wallOffset + new Vector3(0f, WallHeight / 2f, 0f), WallSize(CorridorLength, alongX, WallHeight), roomMaterial);
  }

  // Dead-end corridor south of the hub with an exit marker on its end wall
  private static void ExitCorridor(Transform parent)
  {
    Corridor("Corridor South", parent, new Vector3(0f, 0f, -9.5f), false);
    Transform corridor = parent.Find("Corridor South");
    float endZ = -HubHalf - CorridorLength;
    Slab(corridor, "End Wall", new Vector3(0f, WallHeight / 2f, endZ - WallThickness / 2f), new Vector3(DoorWidth + WallThickness * 2f, WallHeight, WallThickness), roomMaterial);
    Slab(corridor, "Exit Marker", new Vector3(0f, 1.5f, endZ + 0.05f), new Vector3(1f, 1f, 0.1f), plateMaterial);
  }

  // Door slab filling the doorway of a wall at position (floor level), reusable for later rooms
  private static Door Doorway(Transform parent, string name, Vector3 position, bool wallAlongZ, bool startOpen)
  {
    Vector3 size = wallAlongZ ? new Vector3(WallThickness, DoorHeight, DoorWidth) : new Vector3(DoorWidth, DoorHeight, WallThickness);
    GameObject slab = Slab(parent, name, position + new Vector3(0f, DoorHeight / 2f, 0f), size, roomMaterial);
    Door door = slab.AddComponent<Door>();

    SerializedObject serialized = new(door);
    serialized.FindProperty("openOffset").vector3Value = DoorOpenOffset;
    serialized.FindProperty("startOpen").boolValue = startOpen;
    serialized.ApplyModifiedPropertiesWithoutUndo();
    return door;
  }

  // Plate and watcher; solving reveals the boomerang on a pedestal
  private static void BuildPuzzle1(Transform room)
  {
    PressurePlate plate = Plate(room, "Plate", new Vector3(-17f, 0f, 0f));
    SpawnWatcher(room, new Vector3(-21f, 0.5f, 3f));
    PlateLock plateLock = PlateLockFor(room, "Plate Lock", plate);

    Slab(room, "Pedestal", new Vector3(-21f, 0.5f, -3f), Vector3.one, roomMaterial);
    GameObject boomerang = FindSceneObject("Boomerang");
    if (boomerang == null)
    {
      Debug.LogWarning("[Dungeon] No object named Boomerang in the scene; reveal not wired.");
      return;
    }

    boomerang.SetActive(false);
    boomerang.transform.position = new Vector3(-21f, 1.2f, -3f);
    UnityEventTools.AddBoolPersistentListener(plateLock.onSolved, boomerang.SetActive, true);
  }

  // Boomerang switch on the inside of the hub east wall that opens the east door
  private static void BuildHubSwitch(Transform hub)
  {
    GameObject switchObject = Slab(hub, "Boomerang Switch", new Vector3(6.7f, 3.6f, -3f), Vector3.one * 0.4f, plateMaterial);
    BoomerangSwitch boomerangSwitch = switchObject.AddComponent<BoomerangSwitch>();
    boomerangSwitch.onHit = new UnityEvent();
    UnityEventTools.AddVoidPersistentListener(boomerangSwitch.onHit, doors["hubEast"].Open);
  }

  // Encounter trigger just inside the door; seals the door while enemies live
  private static void BuildFight2(Transform room)
  {
    GameObject triggerObject = new("Encounter");
    triggerObject.transform.SetParent(room, false);
    triggerObject.transform.position = new Vector3(15f, 1.5f, 0f);
    BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
    trigger.isTrigger = true;
    trigger.size = new Vector3(2f, 3f, 2f);
    RoomEncounter encounter = triggerObject.AddComponent<RoomEncounter>();
    encounter.onStarted = new UnityEvent();
    encounter.onCleared = new UnityEvent();

    Slab(room, "Platform A", new Vector3(22f, 1.25f, -4.5f), new Vector3(3f, 2.5f, 3f), roomMaterial);
    Slab(room, "Platform B", new Vector3(22f, 1.25f, 4.5f), new Vector3(3f, 2.5f, 3f), roomMaterial);

    SwordEnemy[] enemies =
    {
      SpawnEnemy(room, new Vector3(19f, 0f, -1.5f)),
      SpawnEnemy(room, new Vector3(19f, 0f, 1.5f)),
      SpawnEnemy(room, new Vector3(22f, 2.5f, -4.5f)),
      SpawnEnemy(room, new Vector3(22f, 2.5f, 4.5f))
    };

    SerializedObject serialized = new(encounter);
    SerializedProperty list = serialized.FindProperty("enemies");
    list.arraySize = enemies.Length;
    for (int i = 0; i < enemies.Length; i++)
    {
      list.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];
    }

    serialized.ApplyModifiedPropertiesWithoutUndo();

    UnityEventTools.AddVoidPersistentListener(encounter.onStarted, doors["hubEast"].Close);
    foreach (SwordEnemy enemy in enemies)
    {
      UnityEventTools.AddBoolPersistentListener(encounter.onStarted, enemy.gameObject.SetActive, true);
      sleepers.Add(enemy.gameObject);
    }
    UnityEventTools.AddVoidPersistentListener(encounter.onCleared, doors["hubEast"].Open);
    UnityEventTools.AddVoidPersistentListener(encounter.onCleared, doors["hubNorth"].Open);
  }

  // Two plates and watchers; solving opens the south exit
  private static void BuildPuzzle2(Transform room)
  {
    PressurePlate plateA = Plate(room, "Plate A", new Vector3(-2f, 0f, 17f));
    PressurePlate plateB = Plate(room, "Plate B", new Vector3(2f, 0f, 17f));
    SpawnWatcher(room, new Vector3(-2f, 0.5f, 21f));
    SpawnWatcher(room, new Vector3(2f, 0.5f, 21f));
    PlateLock plateLock = PlateLockFor(room, "Plate Lock", plateA, plateB);
    UnityEventTools.AddVoidPersistentListener(plateLock.onSolved, doors["hubSouth"].Open);
  }

  // Flat plate whose trigger reaches 1 m above it
  private static PressurePlate Plate(Transform parent, string name, Vector3 position)
  {
    GameObject slab = Slab(parent, name, position + new Vector3(0f, 0.05f, 0f), new Vector3(1.5f, 0.1f, 1.5f), plateMaterial);
    BoxCollider box = slab.GetComponent<BoxCollider>();
    box.isTrigger = true;
    // Local size is divided by the 0.1 height scale, so 10 is 1 m tall
    box.size = new Vector3(1f, 10f, 1f);
    box.center = new Vector3(0f, 4.5f, 0f);
    return slab.AddComponent<PressurePlate>();
  }

  private static PlateLock PlateLockFor(Transform parent, string name, params PressurePlate[] plates)
  {
    GameObject lockObject = new(name);
    lockObject.transform.SetParent(parent, false);
    PlateLock plateLock = lockObject.AddComponent<PlateLock>();
    plateLock.onSolved = new UnityEvent();

    SerializedObject serialized = new(plateLock);
    SerializedProperty list = serialized.FindProperty("plates");
    list.arraySize = plates.Length;
    for (int i = 0; i < plates.Length; i++)
    {
      list.GetArrayElementAtIndex(i).objectReferenceValue = plates[i];
    }

    serialized.ApplyModifiedPropertiesWithoutUndo();
    return plateLock;
  }

  private static SwordEnemy SpawnEnemy(Transform parent, Vector3 position)
  {
    GameObject instance = SpawnPrefab("SwordEnemy", parent, position);
    return instance != null ? instance.GetComponent<SwordEnemy>() : null;
  }

  private static void SpawnWatcher(Transform parent, Vector3 position)
  {
    SpawnPrefab("WatcherStatue", parent, position);
  }

  // Instances a prefab at a position and points its target at the player
  private static GameObject SpawnPrefab(string prefabName, Transform parent, Vector3 position)
  {
    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab");
    if (prefab == null)
    {
      Debug.LogWarning($"[Dungeon] Prefab {prefabName} not found; not spawned.");
      return null;
    }

    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    // Positions are floor points; an agent's pivot sits baseOffset above its feet
    NavMeshAgent spawnAgent = instance.GetComponent<NavMeshAgent>();
    instance.transform.position = spawnAgent != null ? position + Vector3.up * spawnAgent.baseOffset : position;
    instance.SetActive(false);
    spawned.Add(instance);

    if (playerObject != null)
    {
      Component script = instance.GetComponent<SwordEnemy>();
      if (script == null)
      {
        script = instance.GetComponent<WatcherStatue>();
      }

      SerializedObject serialized = new(script);
      serialized.FindProperty("target").objectReferenceValue = playerObject;
      serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    return instance;
  }

  private static GameObject Slab(Transform parent, string name, Vector3 centre, Vector3 size, Material material)
  {
    GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
    slab.name = name;
    slab.transform.SetParent(parent, false);
    slab.transform.position = centre;
    slab.transform.localScale = size;
    if (material != null)
    {
      slab.GetComponent<Renderer>().sharedMaterial = material;
    }

    return slab;
  }

  // Size of a slab running along X or Z with the wall thickness across it
  private static Vector3 WallSize(float length, bool alongX, float height, float thickness = WallThickness)
  {
    return alongX ? new Vector3(length, height, thickness) : new Vector3(thickness, height, length);
  }

  private static void PlacePlayer()
  {
    PlayerController player = Object.FindFirstObjectByType<PlayerController>();
    if (player == null)
    {
      Debug.LogWarning("[Dungeon] No PlayerController in the scene; player not moved.");
      return;
    }

    player.transform.position = PlayerStart;
  }

  private static void DeactivateSceneObject(string name)
  {
    GameObject target = FindSceneObject(name);
    if (target == null)
    {
      Debug.LogWarning($"[Dungeon] No object named {name} in the scene; skipped.");
      return;
    }

    target.SetActive(false);
  }

  // Makes the prefab from a scene object once, then deactivates the original
  private static void CreatePrefab(string sceneName, string prefabName)
  {
    string path = $"{PrefabFolder}/{prefabName}.prefab";
    if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
    {
      return;
    }

    GameObject source = FindSceneObject(sceneName);
    if (source == null)
    {
      Debug.LogWarning($"[Dungeon] No object named {sceneName} in the scene; prefab {prefabName} not created.");
      return;
    }

    if (!AssetDatabase.IsValidFolder(PrefabFolder))
    {
      AssetDatabase.CreateFolder("Assets", "Prefabs");
    }

    PrefabUtility.SaveAsPrefabAsset(source, path);
    source.SetActive(false);
  }

  // Finds a scene object by name, including inactive ones
  private static GameObject FindSceneObject(string name)
  {
    foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    {
      if (candidate.name == name && candidate.gameObject.scene.IsValid())
      {
        return candidate.gameObject;
      }
    }

    return null;
  }
}
