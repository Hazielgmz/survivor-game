using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

public static class CombatPresentationGenerator
{
    private const string UI = "Assets/_Project/Prefabs/UI/";
    [MenuItem("Tools/Combat Presentation/0 - Simplify boss health")]
    public static void BossHealth()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(UI + "HUD.prefab");
        var sourceBar = source.GetComponentsInChildren<Transform>(true).First(t => t.name == "HealthBar");
        var root = PrefabUtility.LoadPrefabContents(UI + "BossEncounterUI.prefab");
        try
        {
            var old = (RectTransform)root.transform.Find("MinotaurHealth");
            var bar = Object.Instantiate(sourceBar.gameObject, root.transform);
            bar.name = "MinotaurHealth";
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = old.anchorMin; rect.anchorMax = old.anchorMax; rect.pivot = old.pivot;
            rect.anchoredPosition = old.anchoredPosition; rect.sizeDelta = new Vector2(old.sizeDelta.x, 28);
            Object.DestroyImmediate(old.gameObject);
            var so = new SerializedObject(root.GetComponent<BossEncounterUI>());
            Set(so,"healthGroup",bar); Set(so,"healthFill",bar.transform.Find("Fill").GetComponent<UnityEngine.UI.Image>());
            Set(so,"healthText",bar.transform.Find("Text").GetComponent<TMP_Text>()); so.ApplyModifiedPropertiesWithoutUndo();
            bar.SetActive(false); PrefabUtility.SaveAsPrefabAsset(root, UI + "BossEncounterUI.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }
    private static void Set(SerializedObject so,string name,Object value) => so.FindProperty(name).objectReferenceValue=value;

    [MenuItem("Tools/Combat Presentation/1 - Damage numbers")]
    public static void DamageNumbers()
    {
        RequireEdit();
        string path=UI+"DamageText.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null)
        {
            var root=new GameObject("DamageText",typeof(RectTransform));
            var text=root.AddComponent<TextMeshPro>(); text.font=TMP_Settings.defaultFontAsset;
            text.fontSize=5; text.alignment=TextAlignmentOptions.Center; text.text="0";
            text.rectTransform.sizeDelta=new Vector2(4,1); text.GetComponent<MeshRenderer>().sortingOrder=200;
            root.AddComponent<DamageText>(); root.AddComponent<PooledObject>();
            prefab=PrefabUtility.SaveAsPrefabAsset(root,path); Object.DestroyImmediate(root);
        }
        var managers=GameObject.Find("Managers");
        if(managers==null) throw new System.InvalidOperationException("El mapa necesita Managers.");
        var manager=managers.GetComponent<DamageTextManager>(); if(manager==null) manager=managers.AddComponent<DamageTextManager>();
        var so=new SerializedObject(manager); Set(so,"damageTextPrefab",prefab); so.ApplyModifiedPropertiesWithoutUndo();
        SaveScene();
    }

    [MenuItem("Tools/Combat Presentation/2 - HUD counters")]
    public static void Counters()
    {
        RequireEdit();
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs/Enemies"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid); var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                if(root.GetComponent<GolemController>()==null&&root.GetComponent<MinotaurBoss>()==null) continue;
                if(root.GetComponent<EnemyPresence>()==null) root.AddComponent<EnemyPresence>();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        EditPrefab(UI+"HUD.prefab",root=>
        {
            var hud=root.GetComponentInChildren<HudController>(true);
            if(hud.transform.Find("PerformanceCounters")!=null) return;
            var group=Rect("PerformanceCounters",hud.transform,Vector2.zero,new Vector2(280,64),Vector2.zero);
            var fps=Label("FPS",group.transform,"FPS: 0",new Vector2(0,32),new Vector2(280,28));
            var enemies=Label("Enemies",group.transform,"Enemigos: 0",Vector2.zero,new Vector2(280,28));
            var counter=group.AddComponent<PerformanceHUD>(); var so=new SerializedObject(counter);
            Set(so,"fpsText",fps); Set(so,"enemyText",enemies); so.ApplyModifiedPropertiesWithoutUndo();
            PositionCounters((RectTransform)group.transform);
        });
        SaveScene();
    }

    internal static void PositionCounters(RectTransform group)
    {
        var bottomRight = new Vector2(1f, 0f);
        group.anchorMin = group.anchorMax = group.pivot = bottomRight;
        group.anchoredPosition = new Vector2(-24f, 34f);
        foreach (var label in group.GetComponentsInChildren<TMP_Text>(true))
            label.alignment = TextAlignmentOptions.MidlineRight;
    }

    [MenuItem("Tools/Combat Presentation/3 - Pause options")]
    public static void Options()
    {
        RequireEdit();
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs/Projectiles","Assets/_Project/Prefabs/Powers"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            EditPrefab(path,root=> { if(root.GetComponent<PlayerAttackVisuals>()==null) root.AddComponent<PlayerAttackVisuals>(); });
        }
        EditPrefab(UI+"PauseMenu.prefab",root=>
        {
            var pause=root.GetComponent<PauseMenu>(); var panel=pause.optionsPanel.transform;
            if(panel.GetComponent<GameplayOptions>()!=null)
            {
                var obsolete=panel.Find("RemoveEnemies");
                if(obsolete!=null) Object.DestroyImmediate(obsolete.gameObject);
                StyleDropdown(panel.GetComponentInChildren<TMP_Dropdown>(true),pause.theme);
                return;
            }
            ((RectTransform)panel).sizeDelta=new Vector2(680,780);
            var theme=pause.theme;
            var fpsLabel=Label("FrameRateLabel",panel,"Límite de FPS",new Vector2(32,-390),new Vector2(280,40));
            TopLeft(fpsLabel.rectTransform);
            var dropdownObject=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            dropdownObject.name="FrameRateLimit"; dropdownObject.transform.SetParent(panel,false);
            var dropdown=dropdownObject.GetComponent<TMP_Dropdown>();
            var dr=(RectTransform)dropdown.transform; dr.anchorMin=dr.anchorMax=new Vector2(1,1); dr.pivot=new Vector2(1,1);
            dr.sizeDelta=new Vector2(250,42); dr.anchoredPosition=new Vector2(-32,-390);
            dropdown.ClearOptions(); dropdown.AddOptions(new System.Collections.Generic.List<string>{"30","60","90","120","144","Sin límite"});
            foreach(var text in dropdown.GetComponentsInChildren<TMP_Text>(true)) { text.font=theme.font!=null?theme.font:TMP_Settings.defaultFontAsset; text.fontSize=22; text.color=theme.textColor; }
            foreach(var image in dropdown.GetComponentsInChildren<UnityEngine.UI.Image>(true)) image.color=theme.buttonColor;
            StyleDropdown(dropdown,theme);
            var hideAttacks=Toggle(panel,"HideAttacks","Ocultar ataques del personaje",-465,theme);
            var hideNumbers=Toggle(panel,"HideNumbers","Ocultar números de daño",-520,theme);
            var back=(RectTransform)pause.backButton.transform; back.anchorMin=back.anchorMax=new Vector2(.5f,0); back.pivot=new Vector2(.5f,0); back.anchoredPosition=new Vector2(0,24);
            var options=panel.gameObject.AddComponent<GameplayOptions>(); var so=new SerializedObject(options);
            Set(so,"fpsLimit",dropdown); Set(so,"hideAttacks",hideAttacks); Set(so,"hideNumbers",hideNumbers); so.ApplyModifiedPropertiesWithoutUndo();
            pause.ApplyTheme();
        });
        SaveScene();
    }
    private static UnityEngine.UI.Toggle Toggle(Transform parent,string name,string caption,float y,UITheme theme)
    {
        var obj=Rect(name,parent,new Vector2(0,1),new Vector2(616,40),new Vector2(32,y));
        TopLeft((RectTransform)obj.transform);
        var toggle=obj.AddComponent<UnityEngine.UI.Toggle>();
        var background=Rect("Background",obj.transform,new Vector2(0,.5f),new Vector2(30,30),new Vector2(15,0)).AddComponent<UnityEngine.UI.Image>();
        background.color=theme.buttonColor;
        var check=Rect("Checkmark",background.transform,Vector2.one*.5f,new Vector2(18,18),Vector2.zero).AddComponent<UnityEngine.UI.Image>();
        check.color=theme.accentColor;
        toggle.targetGraphic=background; toggle.graphic=check;
        var label=Label("Label",obj.transform,caption,new Vector2(48,0),new Vector2(550,40));
        label.color=theme.textColor;
        return toggle;
    }
    private static void StyleDropdown(TMP_Dropdown dropdown,UITheme theme)
    {
        var arrow=dropdown.transform.Find("Arrow");
        if(arrow!=null && arrow.Find("Chevron")==null)
        {
            arrow.GetComponent<UnityEngine.UI.Image>().enabled=false;
            var glyph=Label("Chevron",arrow,">",Vector2.zero,new Vector2(24,24));
            glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=glyph.rectTransform.pivot=Vector2.one*.5f;
            glyph.rectTransform.localEulerAngles=new Vector3(0,0,-90);
            glyph.alignment=TextAlignmentOptions.Center; glyph.color=theme.textColor;
        }
        var check=dropdown.template.GetComponentsInChildren<UnityEngine.UI.Toggle>(true).FirstOrDefault();
        if(check!=null&&check.graphic!=null) check.graphic.color=theme.accentColor;
    }
    private static GameObject Rect(string name,Transform parent,Vector2 anchor,Vector2 size,Vector2 position)
    {
        var obj=new GameObject(name,typeof(RectTransform)); var rect=(RectTransform)obj.transform; rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=anchor; rect.sizeDelta=size; rect.anchoredPosition=position; return obj;
    }
    private static TMP_Text Label(string name,Transform parent,string text,Vector2 position,Vector2 size)
    {
        var obj=Rect(name,parent,Vector2.zero,size,position); var rect=(RectTransform)obj.transform; rect.pivot=Vector2.zero;
        var label=obj.AddComponent<TextMeshProUGUI>(); label.font=TMP_Settings.defaultFontAsset; label.fontSize=24;
        label.color=Color.white; label.alignment=TextAlignmentOptions.MidlineLeft; label.raycastTarget=false; label.text=text; return label;
    }
    private static void TopLeft(RectTransform rect) { rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1); }
    private static void EditPrefab(string path,System.Action<GameObject> edit)
    {
        var root=PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root,path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    private static void RequireEdit() { if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Sal de Play para generar la interfaz."); }
    private static void SaveScene()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }
}
