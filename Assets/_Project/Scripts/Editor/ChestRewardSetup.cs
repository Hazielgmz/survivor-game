using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChestRewardSetup
{
    private const string Source = "Assets/_Project/Prefabs/UI/LevelUpUI.prefab";
    private const string Target = "Assets/_Project/Prefabs/UI/ChestRewardUI.prefab";

    [MenuItem("Tools/Chests/Build Reward Card")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de editar la tarjeta.");
        var prefab = BuildPrefab();
        foreach (string map in new[] { "Map1", "Map2" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + map + ".unity", OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var level = roots.SelectMany(x => x.GetComponentsInChildren<LevelUpPanel>(true)).FirstOrDefault();
            var spawner = roots.SelectMany(x => x.GetComponentsInChildren<ChestSpawner>(true)).FirstOrDefault();
            if (level == null || spawner == null || level.transform.parent.parent == null)
                throw new InvalidOperationException(map + ": falta LevelUpUI, ChestSpawner o Canvas.");
            var uiGroup = level.transform.parent.parent;
            var reward = roots.SelectMany(x => x.GetComponentsInChildren<ChestRewardPanel>(true)).FirstOrDefault();
            if (reward == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(uiGroup, false);
                instance.transform.SetAsLastSibling();
                reward = instance.GetComponentInChildren<ChestRewardPanel>(true);
            }
            var so = new SerializedObject(spawner);
            so.FindProperty("rewardPanel").objectReferenceValue = reward;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true)).Count() != 1)
                throw new InvalidOperationException(map + ": se esperaba un EventSystem.");
            if (reward.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>() == null)
                throw new InvalidOperationException(map + ": la tarjeta no tiene GraphicRaycaster.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Tarjeta de cofre basada en LevelUpUI conectada en Map1 y Map2.");
    }

    internal static GameObject BuildPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Target) == null && !AssetDatabase.CopyAsset(Source, Target))
            throw new InvalidOperationException("No se pudo copiar LevelUpUI.");
        var root = PrefabUtility.LoadPrefabContents(Target);
        try
        {
            root.name = "ChestRewardUI";
            var panel = root.transform.Find("LevelUpPanel") ?? root.transform.Find("ChestRewardPanel");
            if (panel == null) throw new InvalidOperationException("El prefab de nivel no tiene panel.");
            panel.name = "ChestRewardPanel";
            var oldController = panel.GetComponent<LevelUpPanel>();
            if (oldController != null) UnityEngine.Object.DestroyImmediate(oldController);
            var content = panel.Find("Content");
            var cards = content.Find("Cards");
            foreach (string name in new[] { "Card1", "Card2" })
            {
                var extra = cards.Find(name);
                if (extra != null) UnityEngine.Object.DestroyImmediate(extra.gameObject);
            }
            var card = cards.Find("Card0");
            var cardButton = card.GetComponent<UnityEngine.UI.Button>();
            if (cardButton != null) UnityEngine.Object.DestroyImmediate(cardButton);
            var cardLayout = card.GetComponent<UnityEngine.UI.LayoutElement>();
            cardLayout.preferredWidth = 520f;
            cardLayout.flexibleWidth = 0f;
            var cardsLayout = cards.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            cardsLayout.childForceExpandWidth = false;
            cardsLayout.childAlignment = TextAnchor.MiddleCenter;
            var actions = content.Find("Actions");
            var take = actions.Find("Refresh") ?? actions.Find("Take");
            var sell = actions.Find("Skip") ?? actions.Find("Sell");
            if (take == null || sell == null) throw new InvalidOperationException("Faltan botones de la tarjeta de nivel.");
            take.name = "Take"; sell.name = "Sell";
            foreach (var button in new[] { take, sell })
            {
                var layout = button.GetComponent<UnityEngine.UI.LayoutElement>();
                layout.preferredWidth = 300f;
                layout.flexibleWidth = 0f;
            }
            var actionsLayout = actions.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            actionsLayout.childForceExpandWidth = false;
            actionsLayout.childAlignment = TextAnchor.MiddleCenter;
            var banish = actions.Find("Banish");
            if (banish != null) UnityEngine.Object.DestroyImmediate(banish.gameObject);
            var continueEmpty = content.Find("ContinueEmpty");
            if (continueEmpty != null) UnityEngine.Object.DestroyImmediate(continueEmpty.gameObject);
            var controller = panel.GetComponent<ChestRewardPanel>() ?? panel.gameObject.AddComponent<ChestRewardPanel>();
            var so = new SerializedObject(controller);
            so.FindProperty("heading").objectReferenceValue = content.Find("Title").GetComponent<TMP_Text>();
            so.FindProperty("cardText").objectReferenceValue = card.Find("Text").GetComponent<TMP_Text>();
            so.FindProperty("takeText").objectReferenceValue = take.Find("Text").GetComponent<TMP_Text>();
            so.FindProperty("sellText").objectReferenceValue = sell.Find("Text").GetComponent<TMP_Text>();
            so.FindProperty("cardBackground").objectReferenceValue = card.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("cardOutline").objectReferenceValue = card.GetComponent<UnityEngine.UI.Outline>();
            so.FindProperty("takeButton").objectReferenceValue = take.GetComponent<UnityEngine.UI.Button>();
            so.FindProperty("sellButton").objectReferenceValue = sell.GetComponent<UnityEngine.UI.Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            SurvivorUIStyle.StyleChestReward(root, controller);
            panel.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, Target);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(Target);
    }
}
