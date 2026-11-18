using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BossFinalArenaArt
{
    private const string Root = "Assets/_Project/";
    private const string ScenePath = Root + "Scenes/BossFinal.unity";
    private const string Art = Root + "Art/Environment/Maps/BossFinal/";

    [MenuItem("Tools/Maps/Detail BossFinal Arena")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de decorar BossFinal.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios pendientes de BossFinal.");
        var environment = scene.GetRootGameObjects().Single(g => g.name == "Environment").transform;
        if (environment.Find("Fortificación de la arena") != null) return;

        var floor = environment.Find("Arena final - piso circular").GetComponent<Renderer>();
        var walls = environment.Cast<Transform>().Where(t => t.name.StartsWith("Muro circular")).ToArray();
        if (walls.Length != 24) throw new InvalidOperationException("Se esperaban 24 tramos de muro.");
        var hub = new GameObject("Fortificación de la arena");
        SceneManager.MoveGameObjectToScene(hub, scene);
        hub.transform.SetParent(environment, false);

        var stone = Finish("Piedra", 0x77513F);
        var shade = Finish("Juntas", 0x382724);
        var trim = Finish("Arenisca", 0xBD8254);
        var iron = Finish("Hierro", 0x302C32);
        var gold = Finish("Bronce", 0xD29B58);
        var fabric = Finish("Tela", 0x922F36);
        var ember = Finish("Brasas", 0xFA862E, true);
        floor.sharedMaterial = TextureFloor();
        var cube = PrimitiveMesh(PrimitiveType.Cube);
        var round = PrimitiveMesh(PrimitiveType.Cylinder);
        var spike = Spike();
        var parts = new Dictionary<Material, List<CombineInstance>>();
        var random = new System.Random(37017);
        float Variation(float range) => ((float)random.NextDouble() - .5f) * range;

        foreach (var wall in walls)
        {
            var pivot = wall.position;
            var orientation = wall.rotation;
            Vector3 At(float x, float y, float z) => pivot + orientation * new Vector3(x, y - 1.4f, z);
            void Block(Material material, float x, float y, float z, Vector3 size)
                => Add(cube, material, At(x, y, z), orientation, size);
            var surface = wall.GetComponent<Renderer>();
            surface.sharedMaterial = shade;
            bool gate = Mathf.Abs(pivot.x) < .1f;
            if (gate)
            {
                surface.enabled = false;
                for (int i = -4; i <= 4; i++)
                {
                    Block(iron, i * .34f, 1.58f, 0, new Vector3(.13f, 3.1f, .16f));
                    Add(spike, gold, At(i * .34f, 3.08f, 0), orientation, new Vector3(.23f, .46f, .23f));
                }
                foreach (float y in new[] { .42f, 1.55f, 2.68f })
                    Block(iron, 0, y, 0, new Vector3(3.06f, .19f, .27f));
                foreach (float x in new[] { -1.85f, 1.85f })
                {
                    Pillar(x, 4.75f);
                    Add(spike, iron, At(x, 4.91f, 0), orientation * Quaternion.Euler(0, 0, x < 0 ? 22 : -22),
                        new Vector3(.78f, 1.3f, .78f));
                }
                Block(stone, 0, 3.85f, 0, new Vector3(4.34f, .72f, 1.08f));
                Block(trim, 0, 4.28f, 0, new Vector3(4.55f, .22f, 1.23f));
                Block(fabric, 0, 4.86f, .04f, new Vector3(2.08f, .78f, .11f));
                Block(gold, 0, 4.88f, -.05f, new Vector3(.30f, .42f, .07f));
                continue;
            }
            var dimensions = wall.GetComponent<BoxCollider>().size;
            float span = wall.TransformVector(Vector3.right * dimensions.x).magnitude;
            float depth = wall.TransformVector(Vector3.forward * dimensions.z).magnitude;
            for (int row = 0; row < 3; row++)
            {
                int blocks = row == 1 ? 4 : 3;
                float width = span / blocks;
                for (int i = 0; i < blocks; i++)
                    Block((row + i) % 5 == 0 ? trim : stone, (i + .5f) * width - span / 2,
                        .53f + row * .79f + Variation(.035f), 0,
                        new Vector3(width - .055f, .72f, depth + .11f + Variation(.04f)));
            }
            Block(trim, 0, 2.86f, 0, new Vector3(span - .04f, .28f, depth + .42f));
            Block(stone, 0, .18f, 0, new Vector3(span, .30f, depth + .33f));
            Pillar(-span / 2 + .12f, 3.13f);
            Add(spike, trim, At(-span / 2 + .12f, 3.35f, 0), orientation,
                new Vector3(.66f, .89f + Variation(.38f), .66f));
            if (Mathf.Abs(pivot.x) > 10 && Mathf.Abs(pivot.z) > 5 && Mathf.Abs(pivot.z) < 9)
            {
                Block(iron, 0, 3.17f, -.81f, new Vector3(1.8f, .13f, .13f));
                Block(fabric, 0, 2.35f, -.83f, new Vector3(1.31f, 1.48f, .09f));
                Block(gold, 0, 1.72f, -.89f, new Vector3(1.31f, .12f, .035f));
                Block(gold, 0, 2.35f, -.89f, new Vector3(.25f, .43f, .045f));
            }

            void Pillar(float x, float height)
            {
                Block(stone, x, height / 2, 0, new Vector3(.77f, height, 1.35f));
                foreach (float y in new[] { .25f, height * .51f, height - .13f })
                    Block(trim, x, y, 0, new Vector3(.99f, .24f, 1.58f));
            }
        }

        for (int i = 0; i < 8; i++)
        {
            float angle = 22.5f + i * 45;
            var rotation = Quaternion.Euler(0, angle, 0);
            var position = rotation * Vector3.forward * 14.05f;
            Add(round, stone, position + Vector3.up * .36f, rotation, new Vector3(.62f, .36f, .62f));
            Add(round, iron, position + Vector3.up * .8f, rotation, new Vector3(.88f, .12f, .88f));
            Add(spike, ember, position + Vector3.up * .86f, rotation, new Vector3(.53f, .63f, .53f));
            Add(spike, gold, position + new Vector3(.12f, .88f, -.11f), rotation, new Vector3(.28f, .38f, .28f));
        }
        for (int i = 0; i < 48; i++)
        {
            var rotation = Quaternion.Euler(0, i * 7.5f, 0);
            var forward = rotation * Vector3.forward;
            Add(cube, trim, forward * 12.7f + Vector3.up * .018f, rotation, new Vector3(1.53f, .022f, .35f));
            if (i % 4 == 0)
                Add(cube, shade, forward * 11.9f + Vector3.up * .02f, rotation, new Vector3(.15f, .023f, .77f));
        }
        for (int i = 0; i < 24; i++)
        {
            var rotation = Quaternion.Euler(0, i * 15, 0);
            Vector3 direction = rotation * Vector3.forward;
            Add(cube, i % 3 == 0 ? gold : shade, direction * 3.6f + Vector3.up * .039f,
                rotation, new Vector3(.88f, .018f, .26f));
        }
        var apron = Apron();
        Add(apron, Finish("Exterior", 0x705248), Vector3.zero, Quaternion.identity, Vector3.one);
        for (int i = 0; i < 34; i++)
        {
            var rotation = Quaternion.Euler(0, i * 360f / 34 + Variation(6), 0);
            var point = rotation * Vector3.forward * (24 + Variation(10));
            Add(spike, i % 3 == 0 ? stone : shade, point + Vector3.down * 2.6f,
                rotation * Quaternion.Euler(0, 0, Variation(25)), new Vector3(4, 4 + Variation(4.8f), 3.6f));
        }

        foreach (var pair in parts)
        {
            var mesh = new Mesh { name = "Arena_" + pair.Key.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(Art + mesh.name + ".asset"));
            var piece = new GameObject(pair.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(hub.transform, false);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = pair.Key;
            piece.isStatic = true;
        }
        UnityEngine.Object.DestroyImmediate(spike);
        UnityEngine.Object.DestroyImmediate(apron);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar BossFinal.");

        void Add(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (!parts.TryGetValue(material, out var list))
                parts.Add(material, list = new List<CombineInstance>());
            list.Add(new CombineInstance
            {
                mesh = mesh,
                transform = hub.transform.worldToLocalMatrix * Matrix4x4.TRS(position, rotation, scale)
            });
        }
    }

    [MenuItem("Tools/Maps/Texture BossFinal Arena Floor")]
    public static void ApplyFloorTexture() => TextureFloor();

    private static Material TextureFloor()
    {
        const string path = Art + "Arena_CompactSand.asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null)
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            var random = new System.Random(72031);
            var dark = new Color32(137, 99, 68, 255);
            var light = new Color32(217, 177, 126, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float patches = TileNoise(u, v, 5);
                float flecks = TileNoise(u, v, 26);
                float grit = (float)random.NextDouble();
                pixels[y * size + x] = Color32.Lerp(dark, light, .54f * patches + .32f * flecks + .14f * grit);
            }
            texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = "Arena_CompactSand",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            AssetDatabase.CreateAsset(texture, path);
        }
        var material = Finish("Suelo", 0xFFFFFF);
        material.color = Color.white;
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", new Vector2(10, 10));
        material.SetFloat("_Smoothness", .025f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static float TileNoise(float u, float v, float frequency)
    {
        float x = 17.37f + u * frequency;
        float y = 29.63f + v * frequency;
        return Mathf.Lerp(
            Mathf.Lerp(Mathf.PerlinNoise(x, y), Mathf.PerlinNoise(x - frequency, y), u),
            Mathf.Lerp(Mathf.PerlinNoise(x, y - frequency), Mathf.PerlinNoise(x - frequency, y - frequency), u), v);
    }

    private static Material Finish(string name, int rgb, bool glow = false)
    {
        string path = Art + "Arena_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        material.SetFloat("_Smoothness", name == "Hierro" ? .25f : .08f);
        if (glow)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", material.color * 1.4f);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Mesh PrimitiveMesh(PrimitiveType kind)
    {
        var temporary = GameObject.CreatePrimitive(kind);
        var mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.DestroyImmediate(temporary);
        return mesh;
    }

    private static Mesh Spike()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            float b = (i + 1) * Mathf.PI / 3;
            int first = vertices.Count;
            vertices.Add(new Vector3(.5f * Mathf.Cos(a), 0, .5f * Mathf.Sin(a)));
            vertices.Add(new Vector3(.5f * Mathf.Cos(b), 0, .5f * Mathf.Sin(b)));
            vertices.Add(new Vector3(.13f, 1, 0));
            triangles.AddRange(new[] { first, first + 2, first + 1 });
        }
        var mesh = new Mesh { name = "Punta facetada" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh Apron()
    {
        var mesh = new Mesh { name = "Exterior circular" };
        var vertices = new Vector3[144];
        var triangles = new int[432];
        for (int i = 0; i < 72; i++)
        {
            float angle = i * Mathf.PI / 36;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            vertices[i * 2] = direction * 15.55f + Vector3.down * .12f;
            vertices[i * 2 + 1] = direction * 43 + Vector3.up * (Mathf.Sin(angle * 7) * 1.4f - 2.6f);
            int a = i * 2, b = (i + 1) % 72 * 2, offset = i * 6;
            triangles[offset] = a;
            triangles[offset + 1] = b;
            triangles[offset + 2] = a + 1;
            triangles[offset + 3] = a + 1;
            triangles[offset + 4] = b;
            triangles[offset + 5] = b + 1;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }
}
