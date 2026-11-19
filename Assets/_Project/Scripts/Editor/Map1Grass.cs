using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class Map1Grass
{
    private const string Root = "Assets/_Project/";
    private const string ScenePath = Root + "Scenes/Map1.unity";
    private const string Ground = Root + "Art/Environment/Ground/";

    [MenuItem("Tools/Maps/Apply Map1 Grass")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar el terreno.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            var terrain = roots.SelectMany(g => g.GetComponentsInChildren<Terrain>()).Single();
            var data = terrain.terrainData;
            if (AssetDatabase.GetAssetPath(data) != Ground + "Map1Terrain.asset")
                throw new InvalidOperationException("El terreno no corresponde a Map1.");
            var layers = data.terrainLayers;
            int grassIndex = Array.FindIndex(layers, layer => layer != null && layer.diffuseTexture != null
                && layer.diffuseTexture.name.Contains("Grass", StringComparison.OrdinalIgnoreCase));
            if (grassIndex < 0) throw new InvalidOperationException("Falta la capa de pasto.");

            var mesh = GrassPrefab();
            var paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            var meadowLayer = GrassLayer(layers[grassIndex]);
            if (layers[grassIndex] != meadowLayer)
            {
                layers[grassIndex] = meadowLayer;
                data.terrainLayers = layers;
                data.SetAlphamaps(0, 0, paint);
            }
            var prototypes = data.detailPrototypes;
            if (prototypes.Length == 0 && data.detailResolution < 128)
                data.SetDetailResolution(256, 16);
            int slot = Array.FindIndex(prototypes, detail => detail.prototype == mesh);
            if (slot < 0)
            {
                slot = prototypes.Length;
                data.detailPrototypes = prototypes.Append(new DetailPrototype
                {
                    prototype = mesh,
                    usePrototypeMesh = true,
                    useInstancing = true,
                    renderMode = DetailRenderMode.VertexLit,
                    minWidth = .55f, maxWidth = 1.05f,
                    minHeight = .65f, maxHeight = 1.35f
                }).ToArray();
            }

            var origin = terrain.transform.position;
            var size = data.size;
            var player = roots.Single(g => g.CompareTag("Player")).transform.position;
            var environment = roots.Single(g => g.name == "Environment").transform;
            var altar = environment.Find("MinotaurAltar").position;
            var water = Map1Decoration.WaterSurfaces(scene);
            var bridge = environment.GetComponentsInChildren<Transform>()
                .Single(t => t.name == "PT_Wooden_Bridge_02").position;
            var trail = new[] { player + new Vector3(0, 0, -15), player, player + new Vector3(1.3f, 0, 3),
                altar + new Vector3(0, 0, -2), altar, new Vector3(-3, 0, -6.6f),
                Vector3.Lerp(bridge, altar, .28f), bridge };
            var trailLayer = GroundLayer("Map1Trail", new Color32(108, 77, 43, 255), new Color32(181, 143, 84, 255), 3.5f);
            var dryLayer = GroundLayer("Map1DryMeadow", new Color32(60, 76, 25, 255), new Color32(138, 150, 57, 255), 4.8f);
            data.terrainLayers = layers.Take(2).Concat(new[] { trailLayer, dryLayer }).ToArray();
            paint = PaintGround(data, terrain, water, trail, altar);
            data.SetAlphamaps(0, 0, paint);
            var grass = new int[data.detailHeight, data.detailWidth];
            for (int z = 0; z < data.detailHeight; z++)
            for (int x = 0; x < data.detailWidth; x++)
            {
                float u = (x + .5f) / data.detailWidth;
                float v = (z + .5f) / data.detailHeight;
                var point = origin + new Vector3(u * size.x, 0, v * size.z);
                if (Inside(point, altar, 7) || Map1Decoration.IsUnderWater(point, terrain, water)
                    || data.GetSteepness(u, v) > 36) continue;
                if (paint[(int)(v * data.alphamapHeight), (int)(u * data.alphamapWidth), 2] > .38f) continue;
                float patch = Mathf.PerlinNoise(13 + u * 28, 7 + v * 28);
                grass[z, x] = Inside(point, player, 10) ? (patch > .66f ? 1 : 0)
                    : patch > .7f ? 3 : patch > .53f ? 2 : patch > .40f ? 1 : 0;
            }
            data.SetDetailLayer(0, 0, slot, grass);
            terrain.Flush();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static bool Inside(Vector3 point, Vector3 center, float radius)
        => new Vector2(point.x - center.x, point.z - center.z).sqrMagnitude < radius * radius;

    private static float[,,] PaintGround(TerrainData data, Terrain terrain, Renderer[] water, Vector3[] trail, Vector3 altar)
    {
        int width = data.alphamapWidth, height = data.alphamapHeight;
        var weights = new float[height, width, 4];
        var origin = terrain.transform.position;
        for (int z = 0; z < height; z++)
        for (int x = 0; x < width; x++)
        {
            float u = x / (float)(width - 1), v = z / (float)(height - 1);
            var point = origin + new Vector3(u * data.size.x, 0, v * data.size.z);
            float fine = Mathf.PerlinNoise(u * 68 + 11, v * 68 + 8);
            float dry = Mathf.SmoothStep(0, .87f, Mathf.InverseLerp(.33f, .68f,
                Mathf.PerlinNoise(u * 10 + 8, v * 10 + 24) + .1f * (fine - .5f)));
            float track = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.02f, 2.45f,
                TrailDistance(point, trail) + .85f * (fine - .5f)));
            float altarGround = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.5f, 4.4f,
                new Vector2(point.x - altar.x, point.z - altar.z).magnitude + .6f * fine));
            float shore = 0;
            float groundY = terrain.SampleHeight(point) + origin.y;
            foreach (var edge in water)
            {
                var bounds = edge.bounds;
                if (point.x < bounds.min.x || point.x > bounds.max.x
                    || point.z < bounds.min.z || point.z > bounds.max.z) continue;
                shore = Mathf.Max(shore, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .8f,
                    groundY - bounds.center.y + .2f * fine)));
            }
            float dirt = Mathf.Max(track * .95f, altarGround * .68f, shore * .88f);
            float stone = Mathf.InverseLerp(28, 50, data.GetSteepness(u, v)) * .8f * (1 - dirt);
            float meadow = 1 - dirt - stone;
            weights[z, x, 0] = meadow * (1 - dry);
            weights[z, x, 1] = stone;
            weights[z, x, 2] = dirt;
            weights[z, x, 3] = meadow * dry;
        }
        return weights;
    }

    private static float TrailDistance(Vector3 point, Vector3[] trail)
    {
        var p = new Vector2(point.x, point.z);
        float closest = float.PositiveInfinity;
        for (int i = 1; i < trail.Length; i++)
        {
            var a = new Vector2(trail[i - 1].x, trail[i - 1].z);
            var b = new Vector2(trail[i].x, trail[i].z);
            var delta = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude);
            closest = Mathf.Min(closest, (p - a - t * delta).sqrMagnitude);
        }
        return Mathf.Sqrt(closest);
    }

    private static TerrainLayer GroundLayer(string name, Color32 dark, Color32 light, float meters)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Ground + name + ".terrainlayer");
        if (existing != null) return existing;
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
        { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
        var pixels = new Color32[size * size];
        var random = new System.Random(322);
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)size, v = z / (float)size;
            float broad = PeriodicNoise(u, v, 7, 8);
            float grain = PeriodicNoise(u, v, 48, name == "Map1Trail" ? 48 : 74);
            pixels[z * size + x] = Color32.Lerp(dark, light, .48f * broad + .39f * grain + .13f * (float)random.NextDouble());
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        AssetDatabase.CreateAsset(texture, Ground + name + "Texture.asset");
        var layer = new TerrainLayer { name = name, diffuseTexture = texture, tileSize = Vector2.one * meters };
        AssetDatabase.CreateAsset(layer, Ground + name + ".terrainlayer");
        return layer;
    }

    private static float PeriodicNoise(float u, float v, float width, float height)
    {
        float x = 9.4f + u * width, y = 16.8f + v * height;
        return Mathf.Lerp(
            Mathf.Lerp(Mathf.PerlinNoise(x, y), Mathf.PerlinNoise(x - width, y), u),
            Mathf.Lerp(Mathf.PerlinNoise(x, y - height), Mathf.PerlinNoise(x - width, y - height), u), v);
    }

    private static TerrainLayer GrassLayer(TerrainLayer source)
    {
        const string path = Ground + "Map1Meadow.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer != null) return layer;
        layer = UnityEngine.Object.Instantiate(source);
        layer.name = "Map1Meadow";
        layer.tileSize = new Vector2(3.6f, 3.6f);
        layer.metallic = 0;
        layer.smoothness = 0;
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    private static GameObject GrassPrefab()
    {
        const string path = Root + "Prefabs/Environment/Map1_MeadowGrass.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Environment/Map1_PT_Grass_02.prefab");
        var lod = source.GetComponent<LODGroup>().GetLODs()[1].renderers[0];
        var material = new Material(lod.sharedMaterial) { enableInstancing = true };
        material.SetFloat("_AlphaClip", 1);
        material.SetFloat("_Cutoff", .4f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = (int)RenderQueue.AlphaTest;
        AssetDatabase.CreateAsset(material, Root + "Art/Materials/Map1MeadowGrass.mat");
        var root = new GameObject("Map1_MeadowGrass", typeof(MeshFilter), typeof(MeshRenderer));
        try
        {
            root.GetComponent<MeshFilter>().sharedMesh = lod.GetComponent<MeshFilter>().sharedMesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
