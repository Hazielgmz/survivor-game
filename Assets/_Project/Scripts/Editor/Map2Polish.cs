using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Map2Polish
{
    public static void Apply()
    {
        foreach(var guid in AssetDatabase.FindAssets("Map2_ t:Prefab",new[]{"Assets/_Project/Prefabs/Environment"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var root=PrefabUtility.LoadPrefabContents(path);
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var source=mats[i]; if(source==null)continue;
                    string dest="Assets/_Project/Art/Materials/Map2_"+source.name+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(dest);
                    if(mat==null)
                    {
                        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        if(source.HasProperty("_BaseTexture"))mat.SetTexture("_BaseMap",source.GetTexture("_BaseTexture"));
                        else if(source.mainTexture!=null)mat.SetTexture("_BaseMap",source.mainTexture);
                        mat.SetColor("_BaseColor",new Color(.62f,.55f,.43f));
                        mat.SetFloat("_Smoothness",0);mat.SetFloat("_Cull",0);
                        AssetDatabase.CreateAsset(mat,dest);
                    }
                    mats[i]=mat;
                }
                r.sharedMaterials=mats;
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
        }
        var terrain=Object.FindAnyObjectByType<Terrain>();
        terrain.terrainData.terrainLayers[0].tileSize=new Vector2(4,4);
        EditorUtility.SetDirty(terrain.terrainData.terrainLayers[0]);
        var props=GameObject.Find("Environment/Props").transform;
        var tree=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/Map2_PT_Fruit_Tree_01_dead.prefab");
        for(int i=0;i<18;i++)
        {
            if (props.Find("WitheredGrove_"+i) != null) continue;
            float angle=i*2.39996f, radius=11+i%4*5;
            Vector3 pos=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
            pos.y=terrain.SampleHeight(pos);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(tree,props);
            go.name="WitheredGrove_"+i;go.transform.position=pos;
            go.transform.rotation=Quaternion.Euler(0,i*37,0);go.isStatic=true;
            Map1Boundary.AddSolid(go);
            int layer=LayerMask.NameToLayer("Obstacle");if(layer>=0)foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
        }
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
    }
}
