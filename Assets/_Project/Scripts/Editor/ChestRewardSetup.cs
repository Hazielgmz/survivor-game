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
            var sourcePanel = AssetDatabase.LoadAssetAtPath<GameObject>(Source)
                .GetComponentInChildren<LevelUpPanel>(true);
            panel.GetComponent<UnityEngine.UI.Image>().color = sourcePanel.GetComponent<UnityEngine.UI.Image>().color;

            // The source prefab owns the design. Keep the panel and controller IDs used by map instances.
            var previousContent = panel.Find("Content");
            var content = UnityEngine.Object.Instantiate(sourcePanel.heading.transform.parent.gameObject, panel, false).transform;
            UnityEngine.Object.DestroyImmediate(previousContent.gameObject);
            content.name = "Content";
            var cards = content.Find("Cards");
            for (int i = cards.childCount - 1; i > 0; i--)
                UnityEngine.Object.DestroyImmediate(cards.GetChild(i).gameObject);
            var card = cards.Find("Card0");
            UnityEngine.Object.DestroyImmediate(card.GetComponent<UnityEngine.UI.Button>());
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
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
            so.FindProperty("cardCategory").objectReferenceValue = card.Find("SurvivorCategory/CategoryLabel").GetComponent<TMP_Text>();
            so.FindProperty("cardName").objectReferenceValue = card.Find("SurvivorName/PowerName").GetComponent<TMP_Text>();
            so.FindProperty("cardRank").objectReferenceValue = card.Find("SurvivorRarity/RarityLabel").GetComponent<TMP_Text>();
            so.FindProperty("cardBand").objectReferenceValue = card.Find("SurvivorCategory").GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("cardIcon").objectReferenceValue = card.Find("SurvivorIcon").GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("takeText").objectReferenceValue = take.Find("Text").GetComponent<TMP_Text>();
            so.FindProperty("sellText").objectReferenceValue = sell.Find("Text").GetComponent<TMP_Text>();
            so.FindProperty("cardBackground").objectReferenceValue = card.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("cardOutline").objectReferenceValue = card.GetComponent<UnityEngine.UI.Outline>();
            so.FindProperty("takeButton").objectReferenceValue = take.GetComponent<UnityEngine.UI.Button>();
            so.FindProperty("sellButton").objectReferenceValue = sell.GetComponent<UnityEngine.UI.Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, Target);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        ChestItemArtwork.Assign();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Target);
        foreach (string map in new[] { "Map1", "Map2" })
        {
            string path = "Assets/_Project/Scenes/" + map + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { BindScene(scene, prefab); }
            finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Tarjeta de cofre basada en LevelUpUI conectada en Map1 y Map2.");
    }

    private static void BindScene(Scene scene, GameObject prefab)
    {
        string map = scene.name;
        var roots = scene.GetRootGameObjects();
        var level = roots.SelectMany(x => x.GetComponentsInChildren<LevelUpPanel>(true)).FirstOrDefault();
        var spawner = roots.SelectMany(x => x.GetComponentsInChildren<ChestSpawner>(true)).FirstOrDefault();
        if (level == null || spawner == null || level.transform.parent.parent == null)
            throw new InvalidOperationException(map + ": falta LevelUpUI, ChestSpawner o Canvas.");
        var uiGroup = level.transform.parent.parent;
        var reward = roots.SelectMany(x => x.GetComponentsInChildren<ChestRewardPanel>(true)).FirstOrDefault();
        bool wasDirty = scene.isDirty;
        if (reward == null)
        {
            if (wasDirty) throw new InvalidOperationException(map + ": guarda los cambios pendientes.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(uiGroup, false);
            instance.transform.SetAsLastSibling();
            reward = instance.GetComponentInChildren<ChestRewardPanel>(true);
        }
        var so = new SerializedObject(spawner);
        var panelReference = so.FindProperty("rewardPanel");
        if (panelReference.objectReferenceValue != reward)
        {
            if (wasDirty) throw new InvalidOperationException(map + ": guarda los cambios pendientes.");
            panelReference.objectReferenceValue = reward;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar " + map);
        }
        if (scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true)).Count() != 1)
            throw new InvalidOperationException(map + ": se esperaba un EventSystem.");
        if (reward.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>() == null)
            throw new InvalidOperationException(map + ": la tarjeta no tiene GraphicRaycaster.");
    }
}
