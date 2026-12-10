using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
  private const string RootName = "Dungeon";
  private const string PrefabFolder = "Assets/Prefabs";
  private const string RoomMaterialPath = "Assets/VRTemplateAssets/Materials/Environment/Concrete Grey.mat";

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

  [MenuItem("Seer/Build Dungeon")]
  public static void Build()
  {
    roomMaterial = AssetDatabase.LoadAssetAtPath<Material>(RoomMaterialPath);
    if (roomMaterial == null)
    {
      Debug.LogWarning($"[Dungeon] Material not found at {RoomMaterialPath}; using the default material.");
    }

    doors.Clear();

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
    Room("Puzzle 1", new Vector3(-17f, 0f, 0f), new Vector3(10f, 0f, 10f), root.transform, new[] { Side.East });
    Corridor("Corridor West", root.transform, new Vector3(-9.5f, 0f, 0f), true);
    Room("Fight 2", new Vector3(18f, 0f, 0f), new Vector3(12f, 0f, 12f), root.transform, new[] { Side.West });
    Corridor("Corridor East", root.transform, new Vector3(9.5f, 0f, 0f), true);
    Room("Puzzle 2", new Vector3(0f, 0f, 17f), new Vector3(10f, 0f, 10f), root.transform, new[] { Side.South });
    Corridor("Corridor North", root.transform, new Vector3(0f, 0f, 9.5f), false);

    PlacePlayer();
    DeactivateSceneObject("Floor");
    CreatePrefab("SwordEnemy", "SwordEnemy");
    CreatePrefab("Watcher Statue", "WatcherStatue");

    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
  }

  public static void BuildFromCommandLine()
  {
    EditorSceneManager.OpenScene(ScenePath);
    Build();
    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    Debug.Log("Dungeon built");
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
