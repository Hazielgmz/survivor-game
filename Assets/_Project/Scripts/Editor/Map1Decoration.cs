using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Map1Decoration
{
    private const string Root = "Assets/_Project/";
    private const string Pack = "Assets/_Project/Art/Environment/Imported/Polytope Studio/Lowpoly_Environments/Prefabs/";

    [MenuItem("Tools/Maps/Decorate Map1")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de decorar.");
        var scene = SceneManager.GetSceneByPath(Root + "Scenes/Map1.unity");
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Root + "Scenes/Map1.unity", OpenSceneMode.Additive);
        var roots = scene.GetRootGameObjects();
        var environment = roots.First(g => g.name == "Environment").transform;
        var existing = environment.Find("WoodlandDecoration");
        var terrain = roots.SelectMany(g => g.GetComponentsInChildren<Terrain>()).First();
        var player = roots.First(g => g.CompareTag("Player")).transform;
        var reserves = roots.SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(c => c != null && (c.GetType().Name.Contains("Altar") || c.GetType().Name.Contains("Chest")))
            .Select(c => c.transform.position).ToList();
        reserves.Add(player.position);

        string[] paths = {
            "Trees/PT_Pine_Tree_03_green.prefab",
            "Trees/PT_Fruit_Tree_01_green.prefab",
            "Rocks/PT_Generic_Rock_01.prefab",
            "Shrubs/PT_Generic_Shrub_01_green.prefab",
            "Plants/PT_Grass_02.prefab",
            "Trees/PT_Pine_Tree_03_stump.prefab",
            "Trees/PT_Pine_Tree_03_logs.prefab"
        };
        var prefabs = paths.Select(Prepare).ToArray();
        var group = existing != null ? existing.gameObject : new GameObject("WoodlandDecoration");
        if (existing == null)
        {
            SceneManager.MoveGameObjectToScene(group, scene);
            group.transform.SetParent(environment, false);
        }
        var random = new System.Random(17112026);
        float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        Vector3 origin = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        var trees = new List<Vector3>();
        var water = WaterSurfaces(scene);
        foreach (Transform child in group.transform)
        {
            if (child.name == "DenseUnderstory") continue;
            FitToGround(child.gameObject, terrain);
            if (child.name.Contains("_green") && !child.name.Contains("Shrub"))
                trees.Add(child.position);
        }
        if (existing != null && existing.Find("DenseUnderstory") != null)
        {
            foreach (Transform child in existing.Find("DenseUnderstory"))
                FitToGround(child.gameObject, terrain);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return;
        }
        var destination = group.transform;
        if (existing != null)
        {
            destination = new GameObject("DenseUnderstory").transform;
            destination.SetParent(group.transform, false);
        }
        int placed = 0;
        for (int i = 0; i < 1800; i++)
        {
            var position = origin + new Vector3(Next(5, size.x - 5), 0, Next(5, size.z - 5));
            if (IsUnderWater(position, terrain, water)) continue;
            // Two broad crossing clearings keep routes through the woodland.
            float x = position.x - player.position.x;
            float z = position.z - player.position.z;
            bool route = Mathf.Abs(x + Mathf.Sin(z * .06f) * 8) < 5
                || Mathf.Abs(z - Mathf.Sin(x * .05f) * 10) < 5;
            int kind = i < 450 ? (i % 3 == 0 ? 1 : 0)
                : i < 650 ? 2 : i < 1100 ? 3 : i < 1740 ? 4 : i % 2 == 0 ? 5 : 6;
            if (reserves.Any(p => HorizontalDistance(p, position) < (kind == 4 ? 3 : 10))) continue;
            if (route && kind != 4) continue;
            float u = (position.x - origin.x) / size.x;
            float v = (position.z - origin.z) / size.z;
            if (terrain.terrainData.GetSteepness(u, v) > (kind < 2 ? 27 : 35)) continue;
            if (kind < 2)
            {
                float grove = Mathf.PerlinNoise(u * 7 + 8, v * 7 + 19);
                if (grove < .35f || trees.Any(p => HorizontalDistance(p, position) < 4.5f)) continue;
                trees.Add(position);
            }
            position.y = terrain.SampleHeight(position) + origin.y;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind], scene);
            instance.name = prefabs[kind].name + "_" + placed.ToString("000");
            instance.transform.SetParent(destination, false);
            instance.transform.rotation = Quaternion.Euler(0, Next(0, 360), 0);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float height = kind < 2 ? Next(4.5f, 7.5f) : kind == 2 ? Next(.5f, 1.7f)
                : kind == 3 ? Next(.55f, 1.1f) : kind == 4 ? Next(.25f, .5f) : Next(.5f, 1);
            instance.transform.localScale *= height / Mathf.Max(.01f, bounds.size.y);
            instance.transform.position = position;
            FitToGround(instance, terrain);
            foreach (var child in instance.GetComponentsInChildren<Transform>()) child.gameObject.isStatic = true;
            placed++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Map1 decorado con {placed} elementos, incluidos {trees.Count} árboles.");
    }

    internal static void FitToGround(GameObject instance, Terrain terrain)
    {
        bool tree = instance.name.Contains("_green") && !instance.name.Contains("Shrub");
        bool logs = instance.name.Contains("_logs");
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return;
        // LOD meshes share the same geometry footprint. Use the first visible LOD.
        var renderer = renderers.FirstOrDefault(r => r.GetComponent<MeshFilter>()?.sharedMesh != null);
        if (renderer == null) return;
        if (logs)
        {
            var size = renderer.bounds.size;
            instance.transform.localScale *= 2.8f / Mathf.Max(size.x, size.z);
        }
        Vector3 origin = terrain.transform.position;
        Vector3 position = instance.transform.position;
        float u = Mathf.Clamp01((position.x - origin.x) / terrain.terrainData.size.x);
        float v = Mathf.Clamp01((position.z - origin.z) / terrain.terrainData.size.z);
        float yaw = instance.transform.eulerAngles.y;
        instance.transform.rotation = tree ? Quaternion.Euler(0, yaw, 0)
            : Quaternion.FromToRotation(Vector3.up, terrain.terrainData.GetInterpolatedNormal(u, v))
                * Quaternion.Euler(0, yaw, 0);
        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        // Bottom vertices define support, unlike a world AABB on a slope.
        var vertices = mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();
        float bottom = vertices.Min(p => p.y);
        float meshHeight = vertices.Max(p => p.y) - bottom;
        float band = Mathf.Max(.035f, meshHeight * (tree ? .04f : .18f));
        float correction = float.PositiveInfinity;
        foreach (Vector3 world in vertices)
        {
            if (world.y > bottom + band) continue;
            float ground = terrain.SampleHeight(world) + origin.y;
            correction = Mathf.Min(correction, ground - world.y);
        }
        if (!float.IsInfinity(correction))
            instance.transform.position += Vector3.up * (correction - (tree ? .12f : .045f));
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
        => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    internal static Renderer[] WaterSurfaces(Scene scene)
        => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Where(r => r.sharedMaterials.Any(m => m != null &&
                (m.name.Contains("Water") || m.shader.name.Contains("Water")))).ToArray();

    internal static bool IsUnderWater(Vector3 position, Terrain terrain, Renderer[] water)
    {
        float height = terrain.SampleHeight(position) + terrain.transform.position.y;
        return water.Any(r => position.x >= r.bounds.min.x - 1.5f && position.x <= r.bounds.max.x + 1.5f
            && position.z >= r.bounds.min.z - 1.5f && position.z <= r.bounds.max.z + 1.5f
            && height < r.bounds.center.y + .4f);
    }

    [MenuItem("Tools/Maps/Repair Map1 Lake")]
    public static void RepairLake()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Map1" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abre Map1 fuera de Play Mode.");
        var water = WaterSurfaces(scene);
        if (water.Length == 0) throw new InvalidOperationException("No se encontró el agua.");
        const string materialPath = Root + "Art/Materials/Map1Water.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Project/Map1 Water"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        foreach (var surface in water)
        {
            surface.sharedMaterials = Enumerable.Repeat(material, surface.sharedMaterials.Length).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        }
        var terrain = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Terrain>()).First();
        var group = scene.GetRootGameObjects().First(g => g.name == "Environment").transform.Find("WoodlandDecoration");
        var props = group.Cast<Transform>().Where(t => t.name != "DenseUnderstory").ToList();
        if (group.Find("DenseUnderstory") != null) props.AddRange(group.Find("DenseUnderstory").Cast<Transform>());
        var random = new System.Random(913);
        int moved = 0;
        foreach (var prop in props)
        {
            if (!IsUnderWater(prop.position, terrain, water)) continue;
            bool relocated = false;
            for (int attempt = 0; attempt < 400; attempt++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2;
                float radius = 6 + attempt * .3f;
                Vector3 candidate = prop.position + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) * radius;
                Vector3 local = candidate - terrain.transform.position;
                if (local.x < 5 || local.z < 5 || local.x > terrain.terrainData.size.x - 5
                    || local.z > terrain.terrainData.size.z - 5 || IsUnderWater(candidate, terrain, water)) continue;
                if (terrain.terrainData.GetSteepness(local.x / terrain.terrainData.size.x,
                    local.z / terrain.terrainData.size.z) > 28) continue;
                var existing = props.Where(p => p != prop && p.gameObject.activeSelf);
                if (existing.Any(p => HorizontalDistance(p.position, candidate) < 2)) continue;
                candidate.y = terrain.SampleHeight(candidate) + terrain.transform.position.y;
                prop.position = candidate;
                FitToGround(prop.gameObject, terrain);
                relocated = true;
                moved++;
                break;
            }
            if (!relocated) throw new InvalidOperationException("No se encontró tierra para " + prop.name);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Agua reparada. {moved} elementos recolocados en tierra firme.");
    }

    private static GameObject Prepare(string relative)
    {
        string path = Root + "Prefabs/Environment/Map1_" + System.IO.Path.GetFileName(relative);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + relative);
        if (source == null) throw new InvalidOperationException("Falta " + relative);
        var instance = UnityEngine.Object.Instantiate(source);
        try
        {
            // Decoration is passable so direct pursuit and ground probes stay reliable.
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i];
                    if (original == null) continue;
                    string matPath = Root + "Art/Materials/Map1Woodland_" + original.name.Replace("/", "_") + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        var texture = original.HasProperty("_BaseTexture") ? original.GetTexture("_BaseTexture") : original.mainTexture;
                        material.SetTexture("_BaseMap", texture);
                        material.SetColor("_BaseColor", texture != null ? Color.white
                            : relative.StartsWith("Rocks") ? new Color(.43f,.47f,.40f)
                            : new Color(.35f,.55f,.27f));
                        material.SetFloat("_Smoothness", 0);
                        material.SetFloat("_Cull", 0);
                        AssetDatabase.CreateAsset(material, matPath);
                    }
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
            return PrefabUtility.SaveAsPrefabAsset(instance, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }
}
