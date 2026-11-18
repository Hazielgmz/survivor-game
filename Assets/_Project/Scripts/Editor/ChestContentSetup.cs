using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChestContentSetup
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "ScriptableObjects/Objects";
    private static readonly List<ChestItemData> Created = new List<ChestItemData>();
    private static StatModifier F(StatType stat, float value) => new StatModifier(stat, StatModifierType.Flat, value);
    private static StatModifier P(StatType stat, float value) => new StatModifier(stat, StatModifierType.Percent, value);
    [MenuItem("Tools/Chests/Apply Scale and Map Bounds")]
    public static void ApplyLayoutFixes()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de ajustar mapas y prefabs.");
        foreach (string name in new[] { "EpicChest", "CrownedChest" })
        {
            string path = Root + "Prefabs/Environment/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = Vector3.one * .20f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var map1 = EditorSceneManager.OpenScene(Root + "Scenes/Map1.unity", OpenSceneMode.Single);
        var group = map1.GetRootGameObjects()
            .SelectMany(x => x.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(x => x.name == "colliders");
        if (group == null) throw new InvalidOperationException("Map1: no se encontró el grupo colliders.");
        SetBoundary(group, "Cube", new Vector3(0,15,90), new Vector3(180,50,2));
        SetBoundary(group, "Cube (1)", new Vector3(0,15,-90), new Vector3(180,50,2));
        SetBoundary(group, "Cube (2)", new Vector3(-90,15,0), new Vector3(2,50,180));
        SetBoundary(group, "Cube (3)", new Vector3(90,15,0), new Vector3(2,50,180));
        EditorSceneManager.MarkSceneDirty(map1);
        EditorSceneManager.SaveScene(map1);
        foreach (string map in new[] { "Map1", "Map2" })
        {
            var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + map + ".unity", OpenSceneMode.Single);
            var spawner = FindInScene<ChestSpawner>(scene);
            if (spawner == null) throw new InvalidOperationException(map + ": falta ChestSpawner.");
            var so = new SerializedObject(spawner);
            so.FindProperty("spacing").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Cofres a escala 0.20; límites de Map1 en ±90; separación horizontal mínima 12.");
    }
    private static void SetBoundary(Transform group, string name, Vector3 worldCenter, Vector3 worldSize)
    {
        var child = group.Find(name);
        if (child == null) throw new InvalidOperationException("Map1: falta pared " + name);
        var box = child.GetComponent<BoxCollider>();
        if (box == null) throw new InvalidOperationException("Map1: falta BoxCollider en " + name);
        child.position = worldCenter;
        child.rotation = Quaternion.identity;
        child.localScale = Vector3.one;
        box.center = Vector3.zero;
        var lossy = child.lossyScale;
        box.size = new Vector3(worldSize.x/Mathf.Abs(lossy.x),
            worldSize.y/Mathf.Abs(lossy.y), worldSize.z/Mathf.Abs(lossy.z));
    }
    private static void Add(string name, string description, UpgradeRarity rarity, int max, ChestItemEffect effect = ChestItemEffect.None, params StatModifier[] modifiers)
    {
        string path = Folder + "/" + name.Replace(' ', '_') + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<ChestItemData>(path);
        if (item == null) { item = ScriptableObject.CreateInstance<ChestItemData>(); AssetDatabase.CreateAsset(item, path); }
        item.displayName = name; item.description = description; item.rarity = rarity;
        if (item.icon == null)
            item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(
                Root + "Art/UI/ChestItems/Object_" + System.IO.Path.GetFileNameWithoutExtension(path) + ".png");
        item.maxCopies = max; item.effect = effect; item.modifiers = modifiers;
        EditorUtility.SetDirty(item); Created.Add(item);
    }
    [MenuItem("Tools/Chests/Build Content and Maps")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de configurar los cofres.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root + "ScriptableObjects", "Objects");
        Created.Clear();
        var C = UpgradeRarity.Common; var U = UpgradeRarity.Uncommon; var R = UpgradeRarity.Rare;
        var E = UpgradeRarity.Epic; var L = UpgradeRarity.Legendary;
        Add("Corazón de roble", "+15 PS máximos y +3% PS máximos.", C, 10, ChestItemEffect.None, F(StatType.MaxHealth,15), P(StatType.MaxHealth,.03f));
        Add("Botas del sendero", "+7% velocidad.", C, 10, ChestItemEffect.None, P(StatType.MoveSpeed,.07f));
        Add("Paso esquivo", "+4% evasión. Al esquivar, +15% velocidad durante 1,5 s.", C, 10, ChestItemEffect.DodgeSpeed, F(StatType.Evasion,.04f));
        Add("Bolsa del mercader", "+20% dinero.", C, 10, ChestItemEffect.None, P(StatType.MoneyGain,.2f));
        Add("Ojo certero", "+6% crítico.", C, 10, ChestItemEffect.None, F(StatType.CriticalChance,.06f));
        Add("Círculo expansivo", "+10% área.", C, 10, ChestItemEffect.None, P(StatType.Area,.1f));
        Add("Placa reforzada", "+5 armadura y +3% armadura.", C, 10, ChestItemEffect.None, F(StatType.Armor,5), P(StatType.Armor,.03f));
        Add("Trébol del tirador", "+10 suerte y +3% crítico.", C, 10, ChestItemEffect.None, F(StatType.Luck,10), F(StatType.CriticalChance,.03f));
        Add("Cupón del aventurero", "Cofres Crowned 8% más baratos por copia, hasta 40%. +5% dinero.", C, 5, ChestItemEffect.ChestDiscount, P(StatType.MoneyGain,.05f));
        Add("Incienso de caza", "+12% aparición de enemigos, +10% experiencia y +5 suerte.", C, 5, ChestItemEffect.None, P(StatType.SpawnRate,.12f), P(StatType.ExperienceGain,.1f), F(StatType.Luck,5));
        Add("Filo templado", "+15% daño.", U, 10, ChestItemEffect.None, P(StatType.Damage,.15f));
        Add("Guantes veloces", "+10% velocidad de ataque.", U, 10, ChestItemEffect.None, P(StatType.AttackSpeed,.1f));
        Add("Colmillo crítico", "+30% daño crítico.", U, 10, ChestItemEffect.None, F(StatType.CriticalDamage,.3f));
        Add("Sanguijuela", "Curas el 0,8% del daño efectivo que infliges por copia.", U, 10, ChestItemEffect.None, F(StatType.LifeSteal,.008f));
        Add("Semilla vital", "+1,2% regeneración y +0,15% de PS máximos por segundo.", U, 10, ChestItemEffect.PercentMaxRegen, P(StatType.HealthRegen,.012f));
        Add("Tomo del aprendiz", "+15% experiencia.", U, 10, ChestItemEffect.None, P(StatType.ExperienceGain,.15f));
        Add("Fervor del ascenso", "Al subir de nivel, +8% crítico durante 6 s. El factor ×1,05 espera definición.", U, 3, ChestItemEffect.LevelCritical);
        Add("Runa del altar", "Carga de altar +30% y descarga a mitad de velocidad. Pendiente: el altar actual se activa con E.", U, 2, ChestItemEffect.AltarCharge);
        Add("Pacto arriesgado", "+30% de estadística por definir; −10% PS máximos.", R, 5, ChestItemEffect.Unspecified, P(StatType.MaxHealth,-.1f));
        Add("Bastión vivo", "+12% armadura y +12% PS máximos.", R, 10, ChestItemEffect.None, P(StatType.Armor,.12f), P(StatType.MaxHealth,.12f));
        Add("Furia pesada", "+35% daño y −8% velocidad de ataque.", R, 5, ChestItemEffect.None, P(StatType.Damage,.35f), P(StatType.AttackSpeed,-.08f));
        Add("Ímpetu veloz", "+20% velocidad y +10% velocidad de ataque.", R, 5, ChestItemEffect.None, P(StatType.MoveSpeed,.2f), P(StatType.AttackSpeed,.1f));
        Add("Códice experto", "+25% experiencia.", R, 10, ChestItemEffect.None, P(StatType.ExperienceGain,.25f));
        Add("Saber a contrarreloj", "+50% experiencia y −10% velocidad.", R, 3, ChestItemEffect.None, P(StatType.ExperienceGain,.5f), P(StatType.MoveSpeed,-.1f));
        Add("Inversión bélica", "+10% dinero; daño ×1,01 por cada 300 gastados, hasta ×1,30.", R, 1, ChestItemEffect.SpendDamage, P(StatType.MoneyGain,.1f));
        Add("Amuleto afortunado", "+20% suerte.", R, 10, ChestItemEffect.None, P(StatType.Luck,.2f));
        Add("Verdugo", "Remata enemigos no jefes bajo 8% PS; +4 puntos por copia extra.", R, 4, ChestItemEffect.Execute);
        Add("Coraza de espinas", "+20 armadura, +15% PS máximos y +40 espinas.", E, 3, ChestItemEffect.None, F(StatType.Armor,20), P(StatType.MaxHealth,.15f), F(StatType.Thorns,40));
        Add("Danza relámpago", "+20% velocidad y +10% velocidad de ataque.", E, 5, ChestItemEffect.None, P(StatType.MoveSpeed,.2f), P(StatType.AttackSpeed,.1f));
        Add("Maestría de herramientas", "Tus herramientas pueden subir dos niveles más.", E, 1, ChestItemEffect.ToolLevels);
        Add("Marca del cazador", "Cada 100 bajas: +1% daño, hasta +30% por copia.", E, 2, ChestItemEffect.KillDamage);
        Add("Golpe devastador", "+40% daño crítico y +4 puntos de probabilidad crítica.", E, 10, ChestItemEffect.None, F(StatType.CriticalDamage,.4f), F(StatType.CriticalChance,.04f));
        Add("Poder dual", "+15% daño y +15% de estadística por definir.", E, 10, ChestItemEffect.Unspecified, P(StatType.Damage,.15f));
        Add("Tesoro de la fortuna", "+40% dinero y +30% suerte.", E, 10, ChestItemEffect.None, P(StatType.MoneyGain,.4f), P(StatType.Luck,.3f));
        Add("Reloj de combate", "+20% velocidad de ataque.", E, 10, ChestItemEffect.None, P(StatType.AttackSpeed,.2f));
        Add("Eco del hechizo", "Cada décimo ataque automático añade un proyectil por copia.", E, 3, ChestItemEffect.EveryTenthShot);
        Add("Furia soberana", "+30% daño y +20% velocidad de ataque.", L, 2, ChestItemEffect.None, P(StatType.Damage,.3f), P(StatType.AttackSpeed,.2f));
        Add("Maestría de poderes", "Tus poderes pueden subir dos niveles más.", L, 1, ChestItemEffect.PowerLevels);
        Add("Lluvia arcana", "+2 proyectiles a todos los poderes y +25% área.", L, 2, ChestItemEffect.None, F(StatType.ExtraProjectiles,2), P(StatType.Area,.25f));
        Add("Ascenso inmediato", "Subes dos niveles al instante y obtienes +5% daño.", L, 10, ChestItemEffect.InstantLevels, P(StatType.Damage,.05f));
        Add("Segunda oportunidad", "Un golpe mortal te deja con 60% PS y 3 s de invulnerabilidad.", L, 2, ChestItemEffect.FatalSave);
        AssetDatabase.SaveAssets();
        ConfigureScenes();
        Debug.Log($"Cofres: {Created.Count} objetos y Map1/Map2 configurados.");
    }
    private static void ConfigureScenes()
    {
        const string source = "Assets/ThirdParty/Stylized 3D Animated Chests – FREE Demo/URP/Chsets/";
        string prefabFolder = Root + "Prefabs/Environment";
        string epicPath = prefabFolder + "/EpicChest.prefab";
        string crownPath = prefabFolder + "/CrownedChest.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(epicPath) == null)
            AssetDatabase.CopyAsset(source + "Epic Chest/EpicChest_PF_URP.prefab", epicPath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(crownPath) == null)
            AssetDatabase.CopyAsset(source + "Crowned Chest/CrownedChest_PF_URP.prefab", crownPath);
        var epic = AssetDatabase.LoadAssetAtPath<GameObject>(epicPath);
        var crown = AssetDatabase.LoadAssetAtPath<GameObject>(crownPath);
        string altarPath = prefabFolder + "/MinotaurAltar_Map2.prefab";
        string portalPath = prefabFolder + "/BossPortal_Map2.prefab";
        string uiPath = Root + "Prefabs/UI/BossEncounterUI_Map2.prefab";
        var map1 = EditorSceneManager.OpenScene(Root + "Scenes/Map1.unity", OpenSceneMode.Single);
        var altar = FindInScene<MinotaurAltar>(map1);
        var altarSO = new SerializedObject(altar);
        var portal = altarSO.FindProperty("portal").objectReferenceValue as BossPortal;
        var bossUI = altarSO.FindProperty("ui").objectReferenceValue as BossEncounterUI;
        if (altar == null || portal == null || bossUI == null) throw new InvalidOperationException("Map1: encuentro del minotauro incompleto.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(altarPath) == null) PrefabUtility.SaveAsPrefabAsset(altar.gameObject, altarPath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(portalPath) == null) PrefabUtility.SaveAsPrefabAsset(portal.gameObject, portalPath);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(uiPath) == null) PrefabUtility.SaveAsPrefabAsset(bossUI.gameObject, uiPath);
        ResizeMap1(map1);
        AddSpawner(map1, epic, crown);
        EditorSceneManager.MarkSceneDirty(map1); EditorSceneManager.SaveScene(map1);
        var map2 = EditorSceneManager.OpenScene(Root + "Scenes/Map2.unity", OpenSceneMode.Single);
        if (FindInScene<MinotaurAltar>(map2) == null)
        {
            var env = map2.GetRootGameObjects().First(x => x.name == "Environment").transform;
            var uiRoot = map2.GetRootGameObjects().First(x => x.name == "UI").transform;
            var enemies = map2.GetRootGameObjects().First(x => x.name == "Enemies").transform;
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(altarPath), map2);
            boss.transform.SetParent(env, false);
            var ground = FindInScene<Terrain>(map2);
            boss.transform.position = new Vector3(35, ground.SampleHeight(new Vector3(35,0,35)) + ground.transform.position.y, 35);
            var gate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(portalPath), map2);
            gate.transform.SetParent(env, false); gate.SetActive(false);
            var canvas = uiRoot.GetComponentInChildren<Canvas>(true);
            var bossPanel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(uiPath), map2);
            bossPanel.transform.SetParent(canvas.transform, false);
            var component = boss.GetComponent<MinotaurAltar>();
            var so = new SerializedObject(component);
            so.FindProperty("portal").objectReferenceValue = gate.GetComponent<BossPortal>();
            so.FindProperty("ui").objectReferenceValue = bossPanel.GetComponent<BossEncounterUI>();
            so.FindProperty("enemyContainer").objectReferenceValue = enemies;
            so.ApplyModifiedPropertiesWithoutUndo();
            var portalSO = new SerializedObject(gate.GetComponent<BossPortal>());
            portalSO.FindProperty("nextScene").stringValue = "BossFinal";
            portalSO.ApplyModifiedPropertiesWithoutUndo();
        }
        AddSpawner(map2, epic, crown);
        EditorSceneManager.MarkSceneDirty(map2); EditorSceneManager.SaveScene(map2);
        AssetDatabase.SaveAssets();
    }
    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }
    private static void AddSpawner(Scene scene, GameObject epic, GameObject crown)
    {
        var player = scene.GetRootGameObjects().Select(x => x.GetComponentInChildren<PlayerInventory>(true)).FirstOrDefault(x => x != null);
        if (player != null && player.GetComponent<ChestItemRuntime>() == null) player.gameObject.AddComponent<ChestItemRuntime>();
        var managerRoot = scene.GetRootGameObjects().First(x => x.name == "Managers").transform;
        var existing = FindInScene<ChestSpawner>(scene);
        var spawner = existing != null ? existing : new GameObject("ChestSpawner").AddComponent<ChestSpawner>();
        spawner.transform.SetParent(managerRoot, false);
        var so = new SerializedObject(spawner);
        so.FindProperty("epicPrefab").objectReferenceValue = epic;
        so.FindProperty("crownedPrefab").objectReferenceValue = crown;
        var property = so.FindProperty("rewards"); property.arraySize = Created.Count;
        for (int i=0;i<Created.Count;i++) property.GetArrayElementAtIndex(i).objectReferenceValue = Created[i];
        if (existing == null)
        {
            so.FindProperty("epicCount").intValue = 5;
            so.FindProperty("crownedCount").intValue = 20;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        var uiRoot = scene.GetRootGameObjects().First(x => x.name == "UI");
        if (uiRoot.GetComponent<ChestItemInventoryView>() == null) uiRoot.AddComponent<ChestItemInventoryView>();
    }
    private static void ResizeMap1(Scene scene)
    {
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "Art/Environment/Ground/Map1Terrain.asset") != null) return;
        var tiles = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Terrain>(true)).ToArray();
        if (tiles.Length != 9) throw new InvalidOperationException("Map1: se esperaban nueve piezas de terreno antes de ajustar el tamaño.");
        var env = scene.GetRootGameObjects().First(x => x.name == "Environment").transform;
        Vector3 oldEnvironmentPosition = env.position;
        const float scale = .6f;
        Vector3 oldCenter = new Vector3(50,0,76.9f);
        var heights = new float[257,257];
        for (int z=0;z<257;z++) for (int x=0;x<257;x++)
        {
            float newX = -90f + x * 180f/256f, newZ = -90f + z * 180f/256f;
            float oldX = newX/scale + oldCenter.x, oldZ = newZ/scale + oldCenter.z;
            var tile = tiles.FirstOrDefault(t => oldX >= t.transform.position.x && oldX <= t.transform.position.x + 100 &&
                oldZ >= t.transform.position.z && oldZ <= t.transform.position.z + 100);
            float height = tile != null ? tile.SampleHeight(new Vector3(oldX,0,oldZ)) + tile.transform.position.y : 0;
            // Retain the central layout while softening selected high ridges.
            if (height > 8f && (newX < -25f || newZ > 25f)) height = 8f + (height - 8f) * .55f;
            heights[z,x] = Mathf.Clamp01(height/25f);
        }
        var data = new TerrainData { heightmapResolution = 257, size = new Vector3(180,25,180) };
        data.SetHeights(0,0,heights);
        data.terrainLayers = tiles.First(x => x.name == "Terrain").terrainData.terrainLayers;
        AssetDatabase.CreateAsset(data, Root + "Art/Environment/Ground/Map1Terrain.asset");
        foreach (var tile in tiles) UnityEngine.Object.DestroyImmediate(tile.gameObject);
        env.localScale = new Vector3(scale,1,scale);
        env.position = new Vector3((oldEnvironmentPosition.x-oldCenter.x)*scale,
            oldEnvironmentPosition.y, (oldEnvironmentPosition.z-oldCenter.z)*scale);
        var altar = FindInScene<MinotaurAltar>(scene);
        if (altar != null)
        {
            var altarScale = altar.transform.localScale;
            altar.transform.localScale = new Vector3(altarScale.x/scale, altarScale.y, altarScale.z/scale);
        }
        var terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Terrain_Map1";
        terrainObject.transform.position = new Vector3(-90,0,-90);
        terrainObject.layer = LayerMask.NameToLayer("Ground");
        var player = scene.GetRootGameObjects().Select(x => x.GetComponentInChildren<PlayerInventory>(true)).FirstOrDefault(x => x != null);
        if (player != null) player.transform.position = new Vector3((player.transform.position.x-oldCenter.x)*scale, player.transform.position.y, (player.transform.position.z-oldCenter.z)*scale);
    }
}
