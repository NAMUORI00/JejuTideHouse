using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using JejuCozyLoft;
using UdonSharp;
using UdonSharp.Compiler;
using UdonSharpEditor;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using VRC.SDK3.Components;
using VRC.Udon;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    public const string Root = "Assets/TideHouse/";
    public const string ScenePath = Root + "Scenes/JejuTideHouse.unity";
    const string Old = "Assets/JejuCozyLoft/";
    static Material timber, lining, trim, exposed, dark, zinc, brass, hull, ivory, moss, wool, clay, amber, red, glass, basalt, grass, sea, deck, lens;
    static Transform cabin, decor, rafters, ocean, buoy, systems;
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static T Load<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception("Missing "+path);
    static Transform Group(string name,Transform parent=null)
    {
        var t=new GameObject(name).transform; t.SetParent(parent,false); return t;
    }
    static Material Finish(string name,string color,float gloss=0.25f,string tex=null, float metal=0)
    {
        string p=Root+"Materials/"+name+".mat";
        Material m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(!m){m=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m,p);}
        m.shader=Shader.Find("Standard");
        Color c; ColorUtility.TryParseHtmlString("#"+color,out c); m.color=c;
        m.SetFloat("_Glossiness",gloss);m.SetFloat("_Metallic",metal);
        if(tex!=null){m.mainTexture=Load<Texture2D>(Old+"Textures/"+tex+"_diff.jpg");m.SetTexture("_BumpMap",Load<Texture2D>(Old+"Textures/"+tex+"_norm.jpg"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.22f);}
        EditorUtility.SetDirty(m); return m;
    }
    static void Palette()
    {
        timber=Finish("Oiled larch","E1B995",.27f,"floor_wood");
        lining=Finish("Pale cedar","F4E1CC",.23f,"deck_wood");
        trim=Finish("Walnut","80563E",.32f,"floor_wood"); exposed=Finish("Celadon siding","91ADA0",.29f,"deck_wood");
        dark=Finish("Irons","283739",.40f,null,.30f);zinc=Finish("Folded zinc","365B58",.44f,null,.25f);
        brass=Finish("Satin brass","BE9357",.46f,null,.52f); hull=Finish("Lower hull","283F40");
        ivory=Finish("Enamel","EEE7D8",.43f);moss=Finish("Seaweed linen","ABC0B0",.12f,"woven_fabric");
        wool=Finish("Oat linen","E4D2B5",.15f,"woven_fabric");clay=Finish("Oxide","C77F66",.21f,"woven_fabric");
        red=Finish("Buoy vermilion","C54B36",.36f); amber=Finish("Lantern diffuser","FFDE9B",.38f);
        amber.EnableKeyword("_EMISSION");amber.SetColor("_EmissionColor",new Color(.8f,.42f,.13f));
        lens=Finish("Marine optic","FFF0C2",.49f);lens.EnableKeyword("_EMISSION");
        basalt=Finish("Volcanic coast","4B5656"); grass=Finish("Coastal turf","76816A");
        glass=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Window glass.mat");
        if(!glass){glass=new Material(Shader.Find("Tide House/Rain glass"));AssetDatabase.CreateAsset(glass,Root+"Materials/Window glass.mat");}
        glass.shader=Shader.Find("Tide House/Rain glass");glass.renderQueue=3000;
        sea=Load<Material>(Old+"Materials/Mat_SeaFar.mat");deck=Load<Material>(Old+"Materials/Mat_WoodDeck.mat");
    }
    static GameObject Part(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 size,Material m,bool solid=false)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;
        var t=go.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=size;
        var r=go.GetComponent<Renderer>();r.sharedMaterial=m;
        if(m==glass)r.shadowCastingMode=ShadowCastingMode.Off;
        if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    static GameObject Box(Transform p,string n,Vector3 pos,Vector3 size,Material mat,bool solid=false)
        =>Part(p,n,PrimitiveType.Cube,pos,size,mat,solid);
    static GameObject Ell(Transform p,string n,Vector3 pos,Vector3 size,Material mat)
        =>Part(p,n,PrimitiveType.Sphere,pos,size,mat);
    static GameObject Rod(Transform p,string n,Vector3 a,Vector3 b,float radius,Material mat)
    {
        var d=b-a;var g=Part(p,n,PrimitiveType.Cylinder,(a+b)*.5f,V(radius*2,d.magnitude*.5f,radius*2),mat);
        g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,d);return g;
    }
    static BoxCollider Bound(Transform parent,string name,Vector3 center,Vector3 size)
    {
        var t=Group(name,parent); t.localPosition=center;var col=t.gameObject.AddComponent<BoxCollider>();col.size=size;return col;
    }
    static Transform Prop(string name,Vector3 pos,float yaw=0,float scale=1,Transform parent=null)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root+"Models/"+name+".prefab"),parent??decor);
        var t=go.transform;t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw,0);t.localScale=Vector3.one*scale;return t;
    }
    static Mesh SaveMesh(string name,List<Vector3> verts,List<int> tris)
    {
        string path=Root+"Models/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.name=name;mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
    }
    static void Shape(Transform parent,string name,Mesh mesh,Material m)
    {
        var t=Group(name,parent);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
    }
    static void Compile()
    {
        foreach(string name in new[]{"TideMotion","TideSlider","TideCurtain","TideDive","TideLocalViews"})
        {
            string p=Root+"Scripts/"+name;
            if(AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(p+".asset"))continue;
            var a=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();a.sourceCsScript=Load<MonoScript>(p+".cs");a.ScriptVersion=UdonSharpProgramVersion.CurrentVersion;AssetDatabase.CreateAsset(a,p+".asset");
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        typeof(UdonSharpProgramAsset).GetMethod("ClearProgramAssetCache",BindingFlags.Static|BindingFlags.NonPublic)?.Invoke(null,null);
        UdonSharpCompilerV1.CompileSync(new UdonSharpCompileOptions{IsEditorBuild=true});
    }
    [MenuItem("Tide House/Rebuild concept scene")]
    public static void Build()
    {
        Compile();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); Palette();
        cabin=Group("01 | House on the water");rafters=Group("Joinery",cabin);decor=Group("Tea room",cabin);
        ocean=Group("02 | Open sea"); systems=Group("03 | Atmosphere");
        NewHouse(); Rooms(); Fittings(); Seascape(); Reef(); Horizon(); Atmosphere(); World(); InstallLocalViews();
        var dynamicParts=new HashSet<MeshRenderer>();
        foreach(var slider in cabin.GetComponentsInChildren<TideSlider>())
            foreach(var r in slider.leaf.GetComponentsInChildren<MeshRenderer>())dynamicParts.Add(r);
        foreach(var curtain in cabin.GetComponentsInChildren<TideCurtain>())
            dynamicParts.Add(curtain.cloth.GetComponent<MeshRenderer>());
        foreach(var fixture in new[]{"Writing desk QvPen","Lounge video player"})
            foreach(var r in decor.Find(fixture).GetComponentsInChildren<MeshRenderer>(true))dynamicParts.Add(r);
        foreach(var renderer in cabin.GetComponentsInChildren<MeshRenderer>())
            if(!dynamicParts.Contains(renderer) && renderer.sharedMaterial && renderer.sharedMaterial.renderQueue<2500 && !renderer.GetComponent<TextMesh>())
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        Debug.Log("TIDE_HOUSE_SAVED "+ScenePath);
    }
    static void World()
    {
        var desc=new GameObject("VRCWorld").AddComponent<VRCSceneDescriptor>();
        if(!desc.GetComponent<VRC.Core.PipelineManager>())desc.gameObject.AddComponent<VRC.Core.PipelineManager>();
        var spawn=Group("Arrival",desc.transform);spawn.localPosition=V(1.68f,.752f,.32f);spawn.rotation=Quaternion.Euler(0,191,0);
        var pov=Group("Main Camera");pov.tag="MainCamera";pov.position=spawn.position+Vector3.up*1.54f;pov.rotation=spawn.rotation;
        var camera=pov.gameObject.AddComponent<Camera>();camera.nearClipPlane=.035f;camera.farClipPlane=1350;camera.clearFlags=CameraClearFlags.Skybox;pov.gameObject.AddComponent<AudioListener>();
        desc.spawns=new[]{spawn,In("Arrival by veranda",V(1.89f,.752f,-1.21f),220,desc.transform),
            In("Arrival by library",V(.50f,.752f,2.11f),160,desc.transform),In("Arrival by tea bench",V(-1.34f,.752f,-1.18f),176,desc.transform)};
        desc.spawnOrder=VRC.SDKBase.VRC_SceneDescriptor.SpawnOrder.Random;desc.ReferenceCamera=camera.gameObject;desc.RespawnHeightY=-12f;desc.capacity=10;
    }
}
