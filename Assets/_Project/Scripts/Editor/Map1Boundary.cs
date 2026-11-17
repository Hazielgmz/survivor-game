using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Map1Boundary
{
    private const string Root = "Assets/_Project/";

    [MenuItem("Tools/Maps/Apply Map1 Forest Boundary")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != Root + "Scenes/Map1.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Abre Map1 fuera de Play Mode.");
        var environment = scene.GetRootGameObjects().Single(g => g.name == "Environment").transform;
        var terrain = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).Single();
        var woodland = environment.Find("WoodlandDecoration");
        var water = Map1Decoration.WaterSurfaces(scene);
        var pine = LoadPrefab("Map1_PT_Pine_Tree_03_green");
        var broadleaf = LoadPrefab("Map1_PT_Fruit_Tree_01_green");

        var wall = environment.Find("ForestBoundary");
        if (wall == null)
        {
            wall = new GameObject("ForestBoundary").transform;
            wall.SetParent(environment, false);
            BuildBoundary(wall, scene, terrain, water, pine, broadleaf);
        }

        foreach (var prop in woodland.GetComponentsInChildren<Transform>())
            if (PrefabUtility.IsAnyPrefabInstanceRoot(prop.gameObject))
                AddSolid(prop.gameObject);
        foreach (Transform prop in wall)
            if (PrefabUtility.IsAnyPrefabInstanceRoot(prop.gameObject))
                AddSolid(prop.gameObject);

        foreach (var name in new[] { "EpicChest", "CrownedChest" })
        {
            var prefab = LoadPrefab(name);
            var path = AssetDatabase.GetAssetPath(prefab);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (AddSolid(contents)) PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("No se pudo guardar Map1.");
    }

    private static GameObject LoadPrefab(string name)
        => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Environment/" + name + ".prefab")
            ?? throw new System.InvalidOperationException("Falta el prefab " + name);

    private static void BuildBoundary(Transform wall, Scene scene, Terrain terrain, Renderer[] water,
        GameObject pine, GameObject broadleaf)
    {
        var size = terrain.terrainData.size;
        var origin = terrain.transform.position;
        var random = new System.Random(7013);
        for (int side = 0; side < 4; side++)
        {
            bool parallelX = side < 2;
            float length = parallelX ? size.x : size.z;
            float depth = parallelX ? size.z : size.x;
            bool farSide = side % 2 == 1;
            var barrier = new GameObject("Límite " + (side + 1), typeof(BoxCollider));
            barrier.transform.SetParent(wall, false);
            float edge = farSide ? depth - 10 : 10;
            barrier.transform.position = origin + (parallelX
                ? new Vector3(length / 2, size.y / 2, edge)
                : new Vector3(edge, size.y / 2, length / 2));
            var box = barrier.GetComponent<BoxCollider>();
            box.size = parallelX ? new Vector3(length, size.y + 20, .6f)
                : new Vector3(.6f, size.y + 20, length);
            barrier.isStatic = true;

            for (int row = 0; row < 3; row++)
            for (float along = 2 + row * 1.4f; along < length - 1; along += 3.8f)
            {
                float offset = 1.8f + 2.9f * row + (float)random.NextDouble() * .6f;
                float across = farSide ? depth - offset : offset;
                var pos = origin + (parallelX ? new Vector3(along, 0, across) : new Vector3(across, 0, along));
                if (Map1Decoration.IsUnderWater(pos, terrain, water)) continue;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(random.Next(4) == 0 ? pine : broadleaf, scene);
                tree.transform.SetParent(wall, false);
                tree.transform.position = pos;
                tree.transform.rotation = Quaternion.Euler(0, random.Next(360), 0);
                var renderers = tree.GetComponentsInChildren<MeshRenderer>();
                float height = renderers.Max(r => r.bounds.max.y) - renderers.Min(r => r.bounds.min.y);
                tree.transform.localScale *= (7.5f + (float)random.NextDouble() * 2.5f) / height;
                Map1Decoration.FitToGround(tree, terrain);
                foreach (var child in tree.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
            }
        }
    }

    internal static bool AddSolid(GameObject prop)
    {
        bool chest = prop.name.EndsWith("Chest");
        bool trunk = ((prop.name.Contains("_green") || prop.name.Contains("_dead")) && prop.name.Contains("_Tree_"))
            || prop.name.StartsWith("WitheredGrove_", System.StringComparison.Ordinal);
        bool rock = prop.name.Contains("_Rock") || prop.name.Contains("Menhir");
        bool wood = prop.name.Contains("_logs") || prop.name.Contains("_stump") || prop.name.Contains("Cactus");
        if ((!chest && !trunk && !rock && !wood)
            || prop.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger)) return false;

        var mesh = prop.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.sharedMesh != null);
        var body = chest ? prop.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(r => r.name.StartsWith("Chest ") && r.sharedMesh != null) : null;
        if (mesh == null && body == null) return false;
        var source = body != null ? body.transform : mesh.transform;
        var geometry = body != null ? body.sharedMesh : mesh.sharedMesh;
        var vertices = geometry.vertices.Select(v =>
            prop.transform.InverseTransformPoint(source.TransformPoint(v))).ToArray();
        var bounds = new Bounds(vertices[0], Vector3.zero);
        foreach (var vertex in vertices) bounds.Encapsulate(vertex);
        var collider = prop.AddComponent<BoxCollider>();
        int enemy = LayerMask.NameToLayer("Enemy");
        if (enemy >= 0) collider.excludeLayers = 1 << enemy;
        if (trunk)
        {
            float baseHeight = bounds.min.y + bounds.size.y * .19f;
            var foot = vertices.Where(v => v.y <= baseHeight).ToArray();
            var footBounds = new Bounds(foot[0], Vector3.zero);
            foreach (var vertex in foot) footBounds.Encapsulate(vertex);
            collider.center = new Vector3(footBounds.center.x, baseHeight, footBounds.center.z);
            collider.size = new Vector3(Mathf.Max(.08f, footBounds.size.x),
                bounds.size.y * .42f, Mathf.Max(.08f, footBounds.size.z));
        }
        else
        {
            collider.center = bounds.center;
            collider.size = bounds.size * (chest ? .95f : .84f);
        }
        return true;
    }
}
