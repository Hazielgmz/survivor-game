using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Map2Setup
{
    const string Root = "Assets/_Project/";
    [MenuItem("Tools/Maps/Build Map2 Withered Forest")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play mode first.");
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "Art/Environment/Ground/Map2Terrain.asset") != null) throw new Exception("Map2 already generated. Edit the existing scene; do not overwrite it.");
        var source = SceneManager.GetActiveScene();
        if (source.name != "Map1") throw new Exception("Open Map1 first; its current layout is the source.");
        // Save the user's live edits before copying; never rebuild Map1.
        EditorSceneManager.SaveScene(source);
        EditorSceneManager.SaveScene(source, Root + "Scenes/Map2.unity", true);
        var scene = EditorSceneManager.OpenScene(Root + "Scenes/Map2.unity");
        var roots = scene.GetRootGameObjects();
        Transform Group(string name) => roots.FirstOrDefault(g => g.name == name)?.transform ?? new GameObject(name).transform;
        var managers = Group("Managers"); var env = Group("Environment");
        var ui = Group("UI"); var cameras = Group("Cameras");
        foreach (var altar in UnityEngine.Object.FindObjectsByType<MinotaurAltar>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(altar.gameObject);
        foreach (var portal in UnityEngine.Object.FindObjectsByType<BossPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(portal.gameObject);
        foreach (var bossUI in UnityEngine.Object.FindObjectsByType<BossEncounterUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(bossUI.gameObject);
        var bossSpawn = GameObject.Find("BossSpawn"); if (bossSpawn != null) UnityEngine.Object.DestroyImmediate(bossSpawn);
        foreach (Transform child in env.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
        env.position = Vector3.zero; env.rotation = Quaternion.identity; env.localScale = Vector3.one;
        Transform Child(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        var ground = Child("Ground", env); Child("Buildings", env);
        var props = Child("Props", env); var bounds = Child("Boundaries", env); var lights = Child("Lighting", env);
        foreach (var root in roots)
        {
            if (root == null) continue;
            if (root.name == "Directional Light" || root.name == "Global Volume") root.transform.SetParent(lights, true);
            if (root.name == "EventSystem") root.transform.SetParent(ui, true);
            if (root.name == "LevelUpManager" || root.name == "RunStats" || root.name == "PoolManager") root.transform.SetParent(managers, true);
        }
        var spawner = UnityEngine.Object.FindAnyObjectByType<GolemSpawner>();
        // Preserve the Enemies container, moving only its spawner component via serialized copy.
        if (spawner != null && spawner.transform.parent != managers)
        {
            var destination = Child("EnemySpawner", managers).gameObject.AddComponent<GolemSpawner>();
            EditorUtility.CopySerialized(spawner, destination); UnityEngine.Object.DestroyImmediate(spawner);
        }
        EnsureFolder(Root + "Art/Environment/Ground");
        var data = new TerrainData { heightmapResolution = 257, size = new Vector3(180, 12, 180) };
        var heights = new float[257,257];
        for (int z=0; z<257; z++) for (int x=0; x<257; x++)
        {
            float nx=x/256f, nz=z/256f;
            float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Max(Mathf.Abs(nx-.5f),Mathf.Abs(nz-.5f))-.28f)/.22f));
            heights[z,x] = .025f + edge * (.12f + .06f * Mathf.PerlinNoise(nx*5,nz*5)) + .008f*Mathf.PerlinNoise(nx*9,nz*9);
        }
        data.SetHeights(0,0,heights);
        var layer = new TerrainLayer { tileSize = new Vector2(12,12) };
        var texture = new Texture2D(64,64,TextureFormat.RGBA32,true);
        var pixels = new Color[64*64];
        for(int z=0;z<64;z++) for(int x=0;x<64;x++) pixels[z*64+x]=Color.Lerp(new Color(.22f,.19f,.12f),new Color(.39f,.34f,.23f),Mathf.PerlinNoise(x*.15f,z*.15f));
        texture.SetPixels(pixels);texture.Apply();
        AssetDatabase.CreateAsset(texture, Root+"Art/Environment/Ground/Map2Soil.asset");
        layer.diffuseTexture=texture;
        AssetDatabase.CreateAsset(layer,Root+"Art/Environment/Ground/Map2Soil.terrainlayer");
        data.terrainLayers=new[]{layer};
        AssetDatabase.CreateAsset(data,Root+"Art/Environment/Ground/Map2Terrain.asset");
        var terrainGO=Terrain.CreateTerrainGameObject(data); terrainGO.name="Terrain_Map2";
        terrainGO.transform.SetParent(ground,false);terrainGO.transform.position=new Vector3(-90,0,-90);
        terrainGO.layer=LayerMask.NameToLayer("Ground")>=0?LayerMask.NameToLayer("Ground"):0;
        var terrain=terrainGO.GetComponent<Terrain>();
        // Use the URP terrain material already used by Map1 when present.
        var terrainMaterial=AssetDatabase.FindAssets("t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(m=>m!=null && m.shader.name=="Universal Render Pipeline/Terrain/Lit");
        if(terrainMaterial!=null) terrain.materialTemplate=terrainMaterial;
        terrainGO.isStatic=true;
        string basePath="Assets/ThirdParty/Polytope Studio/Lowpoly_Environments/Prefabs/";
        string[] paths={basePath+"Trees/PT_Pine_Tree_03_dead.prefab",basePath+"Trees/PT_Fruit_Tree_01_dead.prefab",basePath+"Trees/PT_Pine_Tree_03_stump.prefab",basePath+"Rocks/PT_Generic_Rock_01.prefab",basePath+"Shrubs/PT_Generic_Shrub_01_dead.prefab"};
        EnsureFolder(Root+"Prefabs/Environment");
        var prefabs=paths.Select(path=> {
            string dest=Root+"Prefabs/Environment/Map2_"+System.IO.Path.GetFileName(path);
            if(!System.IO.File.Exists(dest)) AssetDatabase.CopyAsset(path,dest);
            return AssetDatabase.LoadAssetAtPath<GameObject>(dest);
        }).ToArray();
        var rng=new System.Random(272);
        for(int i=0;i<200;i++)
        {
            float x=(float)rng.NextDouble()*164-82,z=(float)rng.NextDouble()*164-82;
            if(x*x+z*z<14*14 || (Mathf.Abs(x)<6 && Mathf.Abs(z)<65)) continue;
            int index=i%prefabs.Length; if(prefabs[index]==null) continue;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[index],props);
            go.transform.position=new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z)),z);
            go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
            go.transform.localScale*=.85f+(float)rng.NextDouble()*.5f;
            go.isStatic=true;
            if(LayerMask.NameToLayer("Obstacle")>=0) foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=LayerMask.NameToLayer("Obstacle");
        }
        for(int i=0;i<4;i++)
        {
            var wall=Child("Boundary_"+i,bounds).gameObject;
            wall.transform.position=i<2?new Vector3(i==0?-88:88,6,0):new Vector3(0,6,i==2?-88:88);
            wall.AddComponent<BoxCollider>().size=i<2?new Vector3(2,20,180):new Vector3(180,20,2);
            wall.isStatic=true;
        }
        var player=GameObject.FindGameObjectWithTag("Player");
        player.transform.position=new Vector3(0,terrain.SampleHeight(Vector3.zero)+2,0);
        var spawn=Child("PlayerSpawn",ground);spawn.position=player.transform.position;
        foreach(var c in UnityEngine.Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) c.transform.SetParent(cameras,true);
        foreach(var scaler in ui.GetComponentsInChildren<UnityEngine.UI.CanvasScaler>(true))
        { scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080); }
        var run=UnityEngine.Object.FindAnyObjectByType<RunStats>(); var serialized=new SerializedObject(run);serialized.FindProperty("startSeconds").floatValue=600;serialized.ApplyModifiedPropertiesWithoutUndo();
        foreach(var menu in ui.GetComponentsInChildren<PauseMenu>(true)) { var so=new SerializedObject(menu);var title=so.FindProperty("mapDisplayName");if(title!=null)title.stringValue="Map2 · Bosque marchito";so.ApplyModifiedPropertiesWithoutUndo(); }
        var scenes=EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s=>s.path==scene.path); scenes.Add(new EditorBuildSettingsScene(scene.path,true));EditorBuildSettings.scenes=scenes.ToArray();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("Map2 creada: bosque marchito, sistemas conectados y reloj 10:00.");
    }
    static void EnsureFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        var parent=System.IO.Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent,System.IO.Path.GetFileName(path));
    }
}
