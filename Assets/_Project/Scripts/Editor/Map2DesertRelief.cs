using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Map2DesertRelief
{
    private const string Root = "Assets/_Project/";
    private const string ScenePath = Root + "Scenes/Map2.unity";

    [MenuItem("Tools/Maps/Apply Map2 Desert Relief")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar Map2.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios pendientes de Map2.");
        var roots = scene.GetRootGameObjects();
        var environment = roots.Single(g => g.name == "Environment").transform;
        var props = environment.Find("Props");
        if (props.Find("DesertOutcrops") != null) return;
        var terrain = environment.GetComponentInChildren<Terrain>();
        var data = terrain.terrainData;
        var reference = Load<TerrainData>("Art/Environment/Ground/Map1Terrain.asset");
        var sand = Load<TerrainLayer>("Art/Environment/Maps/Map2/SandLayer.terrainlayer");
        var rock = Load<GameObject>("Prefabs/Environment/Map2_PT_Generic_Rock_01.prefab");
        var scrub = Load<GameObject>("Prefabs/Environment/Map2_PT_Generic_Shrub_01_dead.prefab");
        var menhir = PrepareMenhir();
        var player = roots.Single(g => g.CompareTag("Player")).transform;
        var spawn = environment.Find("Ground/PlayerSpawn");
        var altar = environment.Find("MinotaurAltar_Map2");
        var portal = environment.Find("BossPortal_Map2");
        var landmarks = new[] { player, altar };
        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;

        var anchors = props.Cast<Transform>().Concat(new[] { player, spawn, altar, portal })
            .Where(t => t != null).ToArray();
        var previousGround = anchors.Select(t => terrain.SampleHeight(t.position)).ToArray();
        int resolution = data.heightmapResolution;
        var heights = data.GetHeights(0, 0, resolution, resolution);
        float verticalRange = reference.size.y;
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            float u = x / (float)(resolution - 1);
            float v = z / (float)(resolution - 1);
            var point = origin + new Vector3(u * size.x, 0, v * size.z);
            float distance = landmarks.Min(t => DistanceXZ(t.position, point));
            float influence = Mathf.SmoothStep(0, .83f, Mathf.InverseLerp(12, 36, distance));
            float dune = reference.GetInterpolatedHeight(u, v) * .91f;
            dune += Mathf.PerlinNoise(11 + u * 5, 15 + v * 5) * .55f;
            heights[z, x] = Mathf.Clamp01(Mathf.Lerp(heights[z, x] * size.y, dune, influence) / verticalRange);
        }
        data.size = new Vector3(size.x, verticalRange, size.z);
        data.SetHeights(0, 0, heights);
        PaintSand(data, sand);
        terrain.Flush();

        for (int i = 0; i < anchors.Length; i++)
        {
            var anchor = anchors[i];
            anchor.position += Vector3.up * (terrain.SampleHeight(anchor.position) - previousGround[i]);
            PrefabUtility.RecordPrefabInstancePropertyModifications(anchor);
        }
        foreach (Transform prop in props)
            Map1Decoration.FitToGround(prop.gameObject, terrain);

        var clusterRoot = new GameObject("DesertOutcrops");
        SceneManager.MoveGameObjectToScene(clusterRoot, scene);
        clusterRoot.transform.SetParent(props, false);
        Scatter(scene, terrain, clusterRoot.transform, anchors, landmarks, menhir, rock, scrub);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó Map2.");
    }

    private static void PaintSand(TerrainData data, TerrainLayer sand)
    {
        var soil = data.terrainLayers.First(layer => layer != sand);
        data.terrainLayers = new[] { soil, sand };
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = new float[height, width, 2];
        for (int z = 0; z < height; z++)
        for (int x = 0; x < width; x++)
        {
            float u = x / (float)(width - 1);
            float v = z / (float)(height - 1);
            float wind = Mathf.PerlinNoise(5 + u * 5, 8 + v * 4);
            float slope = Mathf.InverseLerp(12, 38, data.GetSteepness(u, v));
            float cover = Mathf.Clamp01(.58f + .52f * wind - .31f * slope);
            weights[z, x, 0] = 1 - cover;
            weights[z, x, 1] = cover;
        }
        data.SetAlphamaps(0, 0, weights);
    }

    private static void Scatter(Scene scene, Terrain terrain, Transform parent, Transform[] existing,
        Transform[] landmarks, GameObject menhir, GameObject rock, GameObject scrub)
    {
        var random = new System.Random(20262);
        var occupied = existing.Select(t => t.position).ToList();
        var origin = terrain.transform.position;
        var size = terrain.terrainData.size;
        int placed = 0;
        for (int attempt = 0; attempt < 700 && placed < 125; attempt++)
        {
            float u = .08f + .84f * (float)random.NextDouble();
            float v = .08f + .84f * (float)random.NextDouble();
            var point = origin + new Vector3(u * size.x, 0, v * size.z);
            if (landmarks.Any(t => DistanceXZ(t.position, point) < 15)
                || terrain.terrainData.GetSteepness(u, v) > 27
                || occupied.Any(p => DistanceXZ(p, point) < 3)) continue;
            var source = placed % 9 == 0 ? menhir : placed % 3 == 0 ? rock : scrub;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            instance.transform.SetParent(parent, false);
            point.y = terrain.SampleHeight(point) + origin.y;
            instance.transform.position = point;
            instance.transform.rotation = Quaternion.Euler(0, random.Next(360), 0);
            float scale = Mathf.Lerp(.65f, 1.4f, (float)random.NextDouble());
            instance.transform.localScale *= scale;
            Map1Decoration.FitToGround(instance, terrain);
            foreach (var child in instance.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
            occupied.Add(point);
            placed++;
        }
        Debug.Log($"Map2: {placed} elementos desérticos añadidos.");
    }

    private static GameObject PrepareMenhir()
    {
        const string destination = "Prefabs/Environment/Map2_DesertMenhir.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + destination);
        if (prefab != null) return prefab;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Art/Environment/Imported/Polytope Studio/Lowpoly_Environments/Prefabs/Rocks/PT_Menhir_Rock_02.prefab");
        var sandstone = Load<Material>("Art/Environment/Maps/Map2/Sandstone.mat");
        var model = UnityEngine.Object.Instantiate(source);
        try
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = Enumerable.Repeat(sandstone, renderer.sharedMaterials.Length).ToArray();
            return PrefabUtility.SaveAsPrefabAsset(model, Root + destination);
        }
        finally { UnityEngine.Object.DestroyImmediate(model); }
    }

    [MenuItem("Tools/Maps/Finish Map2 Desert")]
    public static void Finish()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar Map2.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios pendientes de Map2.");
        var environment = scene.GetRootGameObjects().Single(g => g.name == "Environment").transform;
        var props = environment.Find("Props");
        if (props.Find("DunesAndCacti") != null) return;
        var boundaries = environment.Find("Boundaries").GetComponentsInChildren<BoxCollider>();
        if (boundaries.Length != 4) throw new InvalidOperationException("Faltan los cuatro límites de Map2.");
        var terrain = environment.GetComponentInChildren<Terrain>();
        var data = terrain.terrainData;
        var cactus = PrepareCactus();
        var menhir = PrepareMenhir();
        var sand = PrepareLightSand();

        int resolution = data.heightmapResolution;
        var heights = data.GetHeights(0, 0, resolution, resolution);
        var size = data.size;
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            float u = x / (float)(resolution - 1);
            float v = z / (float)(resolution - 1);
            float edge = EdgeDistance(u, v, size);
            float crest = 5f + 3f * Mathf.PerlinNoise(u * 10, v * 10);
            float profile = Mathf.Exp(-Mathf.Pow((edge - crest) / 6.5f, 2));
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 22, edge));
            float dune = (5 + Mathf.PerlinNoise(u * 7 + 3, v * 7 + 3) * 5) * profile * fade;
            heights[z, x] = Mathf.Clamp01(heights[z, x] + dune / size.y);
        }
        data.SetHeights(0, 0, heights);
        PaintUniformSand(data, sand);
        terrain.Flush();

        var origin = terrain.transform.position;
        foreach (var boundary in boundaries)
        {
            var p = boundary.transform.position;
            bool parallelZ = boundary.size.z > boundary.size.x;
            if (parallelZ) p.x = origin.x + (p.x < origin.x + size.x / 2 ? 4 : size.x - 4);
            else p.z = origin.z + (p.z < origin.z + size.z / 2 ? 4 : size.z - 4);
            p.y = origin.y + size.y / 2;
            boundary.transform.position = p;
            boundary.size = new Vector3(boundary.size.x, size.y + 20, boundary.size.z);
        }

        var existing = props.Cast<Transform>().SelectMany(t =>
            t.name == "DesertOutcrops" ? t.Cast<Transform>() : new[] { t }).ToArray();
        foreach (var prop in existing)
        {
            Map1Decoration.FitToGround(prop.gameObject, terrain);
            Map1Boundary.AddSolid(prop.gameObject);
        }

        var group = new GameObject("DunesAndCacti").transform;
        SceneManager.MoveGameObjectToScene(group.gameObject, scene);
        group.SetParent(props, false);
        var random = new System.Random(8841);
        var occupied = existing.Select(t => t.position).ToList();
        var altar = environment.Find("MinotaurAltar_Map2").position;
        var spawn = environment.Find("Ground/PlayerSpawn").position;
        for (int attempt = 0; attempt < 650 && group.childCount < 150; attempt++)
        {
            float u = .035f + .93f * (float)random.NextDouble();
            float v = .035f + .93f * (float)random.NextDouble();
            bool perimeter = EdgeDistance(u, v, size) < 17;
            if (group.childCount < 45 && !perimeter) continue;
            var point = origin + new Vector3(u * size.x, 0, v * size.z);
            if (DistanceXZ(point, altar) < 16 || DistanceXZ(point, spawn) < 14
                || occupied.Any(p => DistanceXZ(p, point) < 3.2f)
                || data.GetSteepness(u, v) > 32) continue;
            var source = perimeter || group.childCount % 5 == 0 ? menhir : cactus;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            instance.transform.SetParent(group, false);
            instance.transform.SetPositionAndRotation(point, Quaternion.Euler(0, random.Next(360), 0));
            instance.transform.localScale *= Mathf.Lerp(.65f, 1.35f, (float)random.NextDouble());
            Map1Decoration.FitToGround(instance, terrain);
            Map1Boundary.AddSolid(instance);
            foreach (var child in instance.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
            occupied.Add(point);
        }
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó Map2.");
    }

    private static float EdgeDistance(float u, float v, Vector3 size)
        => Mathf.Min(Mathf.Min(u, 1 - u) * size.x, Mathf.Min(v, 1 - v) * size.z);

    [MenuItem("Tools/Maps/Repair Map2 Tree Colliders")]
    public static void RepairTreeColliders()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar Map2.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios pendientes de Map2.");
            var props = scene.GetRootGameObjects().Single(g => g.name == "Environment").transform.Find("Props");
            int added = props.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("WitheredGrove_", StringComparison.Ordinal)
                    || t.name.StartsWith("Map2_PT_", StringComparison.Ordinal) && t.name.Contains("_Tree_"))
                .Count(t => Map1Boundary.AddSolid(t.gameObject));
            if (added == 0) return;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó Map2.");
            Debug.Log($"Map2: {added} colliders de árboles añadidos.");
        }
        finally
        {
            if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [MenuItem("Tools/Maps/Unify Map2 Sand")]
    public static void UnifySand()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar Map2.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var terrain = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>()).Single();
            var data = terrain.terrainData;
            PaintUniformSand(data, PrepareLightSand());
            terrain.Flush();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void PaintUniformSand(TerrainData data, TerrainLayer sand)
    {
        data.terrainLayers = new[] { sand };
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = new float[height, width, 1];
        for (int z = 0; z < height; z++)
        for (int x = 0; x < width; x++)
            weights[z, x, 0] = 1;
        data.SetAlphamaps(0, 0, weights);
    }

    private static TerrainLayer PrepareLightSand()
    {
        const string path = Root + "Art/Environment/Ground/Map2LightSand.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer != null) return layer;
        var source = Load<TerrainLayer>("Art/Environment/Maps/Map2/SandLayer.terrainlayer");
        var texture = UnityEngine.Object.Instantiate(source.diffuseTexture);
        var pixels = texture.GetPixels();
        var cream = new Color(1f, .89f, .69f);
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.Lerp(pixels[i], cream, .53f);
            pixels[i].a = 0;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, Root + "Art/Environment/Ground/Map2LightSandTexture.asset");
        layer = UnityEngine.Object.Instantiate(source);
        layer.diffuseTexture = texture;
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    private static GameObject PrepareCactus()
    {
        const string path = Root + "Prefabs/Environment/Map2_Cactus.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = new Color(.26f, .43f, .20f);
        material.SetFloat("_Smoothness", .06f);
        AssetDatabase.CreateAsset(material, Root + "Art/Materials/Map2Cactus.mat");
        var root = new GameObject("Map2_Cactus");
        try
        {
            AddPiece("Tronco", new Vector3(0, 1.12f, 0), new Vector3(.48f, 1.12f, .42f), 0);
            AddPiece("Brazo izquierdo", new Vector3(-.43f, .98f, 0), new Vector3(.22f, .54f, .24f), 28);
            AddPiece("Brazo derecho", new Vector3(.45f, 1.27f, 0), new Vector3(.24f, .55f, .23f), -34);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        void AddPiece(string name, Vector3 position, Vector3 scale, float angle)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            piece.name = name;
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.transform.localRotation = Quaternion.Euler(0, 0, angle);
            piece.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
        }
    }

    private static float DistanceXZ(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    private static T Load<T>(string path) where T : UnityEngine.Object
        => AssetDatabase.LoadAssetAtPath<T>(Root + path) ?? throw new InvalidOperationException("Falta " + path);
}
