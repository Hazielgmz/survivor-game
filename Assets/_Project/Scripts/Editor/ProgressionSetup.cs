using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProgressionSetup
{
    public const string BalancePath="Assets/_Project/ScriptableObjects/Powers/ProgressionBalance.asset";
    public const string PanelPath="Assets/_Project/Prefabs/UI/LevelUpUI.prefab";
    private const string ItemFolder="Assets/_Project/ScriptableObjects/Items";
    [MenuItem("Tools/Progression/Configure current map")]
    public static void Setup()
    {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de configurar.");
        if(!AssetDatabase.IsValidFolder(ItemFolder)) AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects","Items");
        var balance=AssetDatabase.LoadAssetAtPath<ProgressionBalance>(BalancePath);
        if(balance==null) {
            balance=ScriptableObject.CreateInstance<ProgressionBalance>(); AssetDatabase.CreateAsset(balance,BalancePath);
            balance.items=new[] {
                Item("ExtraProjectiles","Más PP","Proyectiles adicionales para los poderes compatibles.",5,StatType.ExtraProjectiles,StatModifierType.Flat,new float[]{1,1,1,2,2}),
                Item("MoveSpeed","Velocidad","Aumenta la velocidad de movimiento.",10,StatType.MoveSpeed,StatModifierType.Percent,new float[]{.05f,.07f,.09f,.12f,.15f}),
                Item("AttackSpeed","Vel. de ataque","Aumenta la frecuencia de los ataques.",10,StatType.AttackSpeed,StatModifierType.Percent,new float[]{.06f,.08f,.10f,.13f,.16f}),
                Item("Experience","Experiencia","Aumenta la experiencia obtenida de enemigos.",10,StatType.ExperienceGain,StatModifierType.Percent,new float[]{.06f,.08f,.10f,.13f,.16f}),
                Item("Damage","Daño","Aumenta el daño de todos los poderes.",10,StatType.Damage,StatModifierType.Percent,new float[]{.08f,.11f,.14f,.18f,.23f}),
                Item("Health","Más PS","Aumenta la vida máxima y recupera la diferencia.",10,StatType.MaxHealth,StatModifierType.Flat,new float[]{10,14,18,24,32}),
                Item("Armor","Armadura","Reduce el daño recibido: armadura / (100 + armadura).",10,StatType.Armor,StatModifierType.Flat,new float[]{5,7,10,14,20}),
                Item("LifeSteal","Chupavidas","Recupera un porcentaje del daño efectivo causado.",10,StatType.LifeSteal,StatModifierType.Flat,new float[]{.01f,.015f,.02f,.025f,.03f}),
                Item("Area","Área","Aumenta el radio de los poderes con área.",10,StatType.Area,StatModifierType.Percent,new float[]{.08f,.11f,.14f,.18f,.23f}),
                Item("Regeneration","Regeneración/s","Recupera vida cada segundo.",10,StatType.HealthRegen,StatModifierType.Flat,new float[]{.2f,.3f,.4f,.55f,.75f}),
                Item("Evasion","Evasión","Probabilidad de evitar un golpe. Máximo 60%.",10,StatType.Evasion,StatModifierType.Flat,new float[]{.03f,.04f,.05f,.07f,.09f}),
                Item("Incense","Incienso","Más enemigos disponibles; +6% de EXP y dinero por copia.",10,StatType.SpawnRate,StatModifierType.Percent,new float[]{.10f,.14f,.18f,.24f,.30f}),
                Item("Thorns","Espinas","Devuelve daño fijo al atacante al recibir un golpe.",10,StatType.Thorns,StatModifierType.Flat,new float[]{3,5,7,10,14}),
                Item("Critical","Probabilidad de crítico","100% mostrado equivale a 0% efectivo. Máximo mostrado 200%.",10,StatType.CriticalChance,StatModifierType.Flat,new float[]{.03f,.04f,.05f,.07f,.09f}),
                Item("ProjectileSpeed","Velocidad de proyectiles","Aumenta la velocidad de desplazamiento de los proyectiles.",10,StatType.ProjectileSpeed,StatModifierType.Percent,new float[]{.10f,.14f,.18f,.24f,.30f}),
                Item("Luck","Suerte","Mejora las probabilidades de rarezas altas.",10,StatType.Luck,StatModifierType.Flat,new float[]{10,15,20,28,40})
            };
            var incense=balance.items[11];
            foreach(var rank in incense.ranks) rank.modifiers=rank.modifiers.Concat(new[]{
                new StatModifier(StatType.ExperienceGain,StatModifierType.Percent,.06f),
                new StatModifier(StatType.MoneyGain,StatModifierType.Percent,.06f)}).ToArray();
            EditorUtility.SetDirty(incense);
            var reserve=new List<ItemData>();
            foreach(var stat in new[]{StatType.Armor,StatType.Damage,StatType.MaxHealth,StatType.MoveSpeed,StatType.ExperienceGain,
                StatType.MoneyGain,StatType.CriticalChance,StatType.Luck,StatType.AttackSpeed,StatType.Area,StatType.HealthRegen}) {
                bool percent=stat==StatType.Damage || stat==StatType.MoveSpeed || stat==StatType.ExperienceGain || stat==StatType.MoneyGain || stat==StatType.AttackSpeed || stat==StatType.Area;
                float value=percent ? .02f : stat==StatType.CriticalChance ? .01f : stat==StatType.HealthRegen ? .1f : stat==StatType.MaxHealth ? 5 : 2;
                reserve.Add(Item("Reserve_"+stat,StatLabels.Name(stat),"Mejora permanente de esta partida al agotar las opciones normales.",1,stat,
                    percent ? StatModifierType.Percent : StatModifierType.Flat,new[]{value,value*1.25f,value*1.5f,value*1.75f,value*2}));
            }
            balance.reserveRewards=reserve.ToArray();
        }
        var water=AssetDatabase.LoadAssetAtPath<ProjectilePowerData>("Assets/_Project/ScriptableObjects/Powers/Water/WaterSphere_Power.asset");
        if(water!=null && !water.randomUpgrades) {
            Undo.RecordObject(water,"Configure water upgrades");
            water.displayName="Disparo de agua"; water.randomUpgrades=true; water.guaranteedDamagePerLevel=true;
            if(water.levels.Length>1 && water.levels[1].damage<=water.levels[0].damage) water.levels[1].damage=14;
            EditorUtility.SetDirty(water);
        }
        balance.powers=AssetDatabase.FindAssets("t:PowerData",new[]{"Assets/_Project/ScriptableObjects/Powers"})
            .Select(g=>AssetDatabase.LoadAssetAtPath<PowerData>(AssetDatabase.GUIDToAssetPath(g))).Where(x=>x!=null).ToArray();
        EditorUtility.SetDirty(balance);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
        if(prefab==null) prefab=CreatePanel();
        var manager=UnityEngine.Object.FindAnyObjectByType<LevelUpManager>();
        if(manager==null) {
            var managers=GameObject.Find("Managers");
            if(managers==null) managers=new GameObject("Managers");
            var obj=new GameObject("LevelUpManager"); obj.transform.SetParent(managers.transform); manager=obj.AddComponent<LevelUpManager>();
            Undo.RegisterCreatedObjectUndo(obj,"Add progression manager");
        }
        if(manager.panel==null) {
            var ui=GameObject.Find("UI"); if(ui==null) ui=new GameObject("UI");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,ui.transform);
            Undo.RegisterCreatedObjectUndo(instance,"Add level-up panel");
            manager.panel=instance.GetComponentInChildren<LevelUpPanel>(true);
        }
        manager.balance=balance; EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
    private static ItemData Item(string id,string name,string description,int max,StatType stat,StatModifierType type,float[] values)
    {
        string path=ItemFolder+"/"+id+".asset";
        var item=AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if(item!=null) return item;
        item=ScriptableObject.CreateInstance<ItemData>(); item.displayName=name; item.description=description; item.maxStacks=max;
        for(int i=0;i<5;i++) item.ranks[i]=new ItemData.Rank { modifiers=new[]{new StatModifier(stat,type,values[i])} };
        AssetDatabase.CreateAsset(item,path); return item;
    }
    private static RectTransform Rect(string name,Transform parent)
    {
        var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return (RectTransform)go.transform;
    }
    private static void Stretch(RectTransform rect)
    { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    private static TMP_Text Label(string name,Transform parent,string value,float size)
    {
        var rect=Rect(name,parent); Stretch(rect);
        var label=rect.gameObject.AddComponent<TextMeshProUGUI>(); label.text=value; label.fontSize=size;
        label.font=TMP_Settings.defaultFontAsset; label.color=Color.white; label.raycastTarget=false;
        label.alignment=TextAlignmentOptions.Center; label.margin=new Vector4(20,15,20,15); return label;
    }
    private static UnityEngine.UI.Button Button(string name,Transform parent,string value,out TMP_Text label)
    {
        var rect=Rect(name,parent);
        var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color=new Color(.13f,.17f,.23f);
        var button=rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
        var layout=rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); layout.flexibleWidth=1; layout.preferredHeight=70;
        label=Label("Text",rect,value,26); return button;
    }
    private static GameObject CreatePanel()
    {
        var root=new GameObject("LevelUpUI",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
        var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100;
        var scaler=root.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
        var content=Rect("LevelUpPanel",root.transform); Stretch(content);
        content.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(.025f,.035f,.06f,.96f);
        var panel=content.gameObject.AddComponent<LevelUpPanel>();
        var column=Rect("Content",content); column.anchorMin=new Vector2(.08f,.12f); column.anchorMax=new Vector2(.92f,.88f); column.offsetMin=column.offsetMax=Vector2.zero;
        var vertical=column.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>(); vertical.spacing=32;
        vertical.childControlWidth=vertical.childControlHeight=true; vertical.childForceExpandWidth=true; vertical.childForceExpandHeight=false;
        panel.heading=Label("Title",column,"¡SUBISTE DE NIVEL!",38);
        panel.heading.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight=80;
        var cards=Rect("Cards",column); var cardsSize=cards.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); cardsSize.flexibleHeight=1;
        var horizontal=cards.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); horizontal.spacing=24; horizontal.childControlWidth=horizontal.childControlHeight=true; horizontal.childForceExpandWidth=horizontal.childForceExpandHeight=true;
        panel.cards=new UnityEngine.UI.Button[3]; panel.cardTexts=new TMP_Text[3];
        for(int i=0;i<3;i++) {
            panel.cards[i]=Button("Card"+i,cards,"",out panel.cardTexts[i]);
            panel.cards[i].gameObject.AddComponent<UnityEngine.UI.Outline>().effectDistance=new Vector2(3,-3);
            panel.cardTexts[i].alignment=TextAlignmentOptions.TopLeft; panel.cardTexts[i].fontSize=25;
        }
        var footer=Rect("Actions",column); var footerSize=footer.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); footerSize.preferredHeight=70; footerSize.flexibleHeight=0;
        var footerLayout=footer.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); footerLayout.spacing=24;
        footerLayout.childControlWidth=footerLayout.childControlHeight=true; footerLayout.childForceExpandWidth=true;
        panel.refresh=Button("Refresh",footer,"Refrescar",out panel.refreshText);
        panel.skip=Button("Skip",footer,"Saltar",out panel.skipText);
        panel.banish=Button("Banish",footer,"Desterrar",out panel.banishText);
        panel.continueEmpty=Button("ContinueEmpty",column,"Continuar sin mejora",out _); panel.continueEmpty.gameObject.SetActive(false);
        content.gameObject.SetActive(false);
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,PanelPath); UnityEngine.Object.DestroyImmediate(root); return prefab;
    }
}
