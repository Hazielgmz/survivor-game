using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

public static class DesertMapBuilder
{
    const string Folder="Assets/_Project/Art/Environment/Maps/Map2/";
    [MenuItem("Tools/Maps/Build BossFinal Desert")]
    public static void Build()
    {
        if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Sal de Play.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.name!="BossFinal") throw new System.InvalidOperationException("Abre BossFinal.");
        if(GameObject.Find("DesertEnvironment")!=null) throw new System.InvalidOperationException("El desierto ya existe; no se sobrescribe.");
        var sourceScene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Map1.unity",OpenSceneMode.Additive);
        var source=sourceScene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Terrain>()).First();
        Vector3 size=source.terrainData.size, origin=source.transform.position;
        var terrainMaterial=source.materialTemplate;
        EditorSceneManager.CloseScene(sourceScene,true);
        var environment=GameObject.Find("Environment")??new GameObject("Environment");
        var root=new GameObject("DesertEnvironment"); root.transform.SetParent(environment.transform);
        var data=new TerrainData {heightmapResolution=513,size=new Vector3(size.x,30,size.z),alphamapResolution=256};
        var heights=new float[513,513];
        for(int z=0;z<513;z++) for(int x=0;x<513;x++)
        {
            float u=x/512f,v=z/512f;
            float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Max(Mathf.Abs(u-.5f),Mathf.Abs(v-.5f))-.22f)*4));
            heights[z,x]=(1.2f+Mathf.PerlinNoise(u*5+17,v*5+32)*2.8f+edge*(2+Mathf.Sin(u*21+v*12)*1.7f+Mathf.PerlinNoise(u*11,v*11)*4))/30f;
        }
        data.SetHeights(0,0,heights);
        AssetDatabase.CreateAsset(data,Folder+"DesertTerrain.asset");
        var texture=new Texture2D(128,128);
        var rng=new System.Random(742);
        var pixels=new Color[128*128];
        for(int i=0;i<pixels.Length;i++){float n=(float)rng.NextDouble()*.09f; pixels[i]=new Color(.76f+n,.59f+n,.34f+n);}
        texture.SetPixels(pixels);texture.Apply();
        AssetDatabase.CreateAsset(texture,Folder+"SandTexture.asset");
        var layer=new TerrainLayer {diffuseTexture=texture,tileSize=new Vector2(5,5), smoothness=0, metallic=0,
            diffuseRemapMin=new Vector4(0,0,0,0), diffuseRemapMax=new Vector4(1,1,1,0)};
        AssetDatabase.CreateAsset(layer,Folder+"SandLayer.terrainlayer");data.terrainLayers=new[]{layer};
        var ground=Terrain.CreateTerrainGameObject(data);ground.name="DesertTerrain";ground.transform.SetParent(root.transform);ground.transform.position=origin;
        ground.layer=Mathf.Max(0,LayerMask.NameToLayer("Ground"));ground.isStatic=true;
        var terrain=ground.GetComponent<Terrain>();terrain.materialTemplate=terrainMaterial;
        var rock=Material("Sandstone",new Color(.56f,.32f,.16f));
        var wood=Material("DryWood",new Color(.28f,.19f,.12f));
        var grass=Material("DryGrass",new Color(.57f,.43f,.20f));
        string pack="Assets/_Project/Art/Environment/Imported/Polytope Studio/Lowpoly_Environments/Prefabs/";
        for(int i=0;i<160;i++)
        {
            float x=(float)rng.NextDouble()*96+2,z=(float)rng.NextDouble()*96+2;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(50,50))<13) continue;
            bool tree=i%17==0, shrub=i%3==0;
            string path=pack+(tree?"Trees/PT_Fruit_Tree_01_dead.prefab":shrub?"Shrubs/PT_Generic_Shrub_01_dead.prefab":i%7==0?"Rocks/PT_Menhir_Rock_02.prefab":"Rocks/PT_Generic_Rock_01.prefab");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null) continue;
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
            PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            obj.name=tree?"Arbol seco":shrub?"Matorral seco":"Roca de arenisca";
            var renderers=obj.GetComponentsInChildren<Renderer>();
            var bounds=new Bounds(obj.transform.position,Vector3.zero);
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            float desired=tree?4:shrub?.6f:i%7==0?5.5f:.35f+(float)rng.NextDouble()*1.6f;
            obj.transform.localScale*=desired/Mathf.Max(.1f,bounds.size.y);
            obj.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
            Vector3 p=origin+new Vector3(x,0,z);p.y=terrain.SampleHeight(p)+origin.y;
            obj.transform.position=p;
            float min=renderers.Min(r=>r.bounds.min.y);obj.transform.position+=Vector3.up*(p.y-min-.06f);
            foreach(var r in renderers){r.sharedMaterials=Enumerable.Repeat(tree?wood:shrub?grass:rock,r.sharedMaterials.Length).ToArray();r.gameObject.isStatic=true;}
            if(!shrub && obj.GetComponentInChildren<Collider>()==null){var c=obj.AddComponent<BoxCollider>(); var b=new Bounds(); foreach(var r in renderers)b.Encapsulate(obj.transform.InverseTransformPoint(r.bounds.center)); c.center=b.center;c.size=new Vector3(.5f,desired,.5f);}
            obj.isStatic=true;
        }
        var light=Object.FindFirstObjectByType<Light>();if(light!=null){light.transform.rotation=Quaternion.Euler(40,-35,0);light.color=new Color(1,.91f,.75f);light.intensity=2;}
        RenderSettings.ambientLight=new Color(.58f,.66f,.74f);
        var camera=Camera.main;if(camera!=null){camera.transform.position=origin+new Vector3(50,18,8);camera.transform.rotation=Quaternion.Euler(22,0,0);camera.farClipPlane=300;}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(origin+new Vector3(50,3,50),Quaternion.Euler(38,0,0),75);
        Debug.Log("BossFinal desierto generado: "+size.x+" x "+size.z);
    }
    static Material Material(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(m,Folder+name+".mat");return m;}
}
