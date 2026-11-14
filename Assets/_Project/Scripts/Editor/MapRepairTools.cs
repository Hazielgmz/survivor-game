using System.Linq;
using UnityEditor;
using UnityEngine;

public static class MapRepairTools
{
    [MenuItem("Tools/Maps/Apply balance and desert fixes")]
    public static void Apply()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        const string final = "Assets/_Project/Scenes/BossFinal.unity";
        if (!scenes.Any(s => s.path == final)) scenes.Add(new EditorBuildSettingsScene(final, true));
        foreach (var s in scenes) if (s.path == final) s.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        foreach (string guid in AssetDatabase.FindAssets("t:TerrainLayer", new[]{"Assets/_Project"}))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains("sand")) continue;
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            layer.smoothness = 0; layer.metallic = 0;
            layer.diffuseRemapMin = Vector4.zero;
            layer.diffuseRemapMax = new Vector4(1,1,1,0);
            // TerrainLit can read smoothness directly from diffuse alpha.
            var texture=layer.diffuseTexture;
            if (texture != null && texture.isReadable && AssetDatabase.GetAssetPath(texture).StartsWith("Assets/_Project/"))
            {
                var pixels=texture.GetPixels();
                for (int i=0;i<pixels.Length;i++) pixels[i].a=0;
                texture.SetPixels(pixels); texture.Apply(); EditorUtility.SetDirty(texture);
            }
            EditorUtility.SetDirty(layer);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyData", new[]{"Assets/_Project/ScriptableObjects/Enemies"}))
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
            if (data.name.StartsWith("Enemy_") && int.TryParse(data.name.Substring(6), out int index))
            { int tier=(index-1)%3; data.maxHealth=48+24*tier; data.contactDamage=7+3*tier; data.attackCooldown=1.5f+.15f*tier; }
            else if (data.name == "Golem_01") { data.maxHealth=32; data.contactDamage=6; data.attackCooldown=1.5f; }
            else if (data.name == "Golem_02") { data.maxHealth=64; data.contactDamage=10; data.attackCooldown=1.65f; }
            else if (data.name == "Golem_03") { data.maxHealth=112; data.contactDamage=14; data.attackCooldown=1.8f; }
            else if (data.name == "Minotaur") { data.maxHealth=360; data.contactDamage=18; data.attackCooldown=1.8f; }
            EditorUtility.SetDirty(data);
        }
        var player=AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/_Project/ScriptableObjects/Characters/MaleAdventurer.asset");
        if (player != null) { player.baseStats.MaxHealth=120; player.baseStats.Damage=1; EditorUtility.SetDirty(player); }
        AssetDatabase.SaveAssets();
        Debug.Log("Balance y arena mate aplicados. BossFinal habilitado en Build Settings.");
    }
}
