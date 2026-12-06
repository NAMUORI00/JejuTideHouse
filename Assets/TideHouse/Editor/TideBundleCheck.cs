using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Editor;
public static class TideBundleCheck
{
    public static async void Run()
    {
        try
        {
            EditorSceneManager.OpenScene(TideHouse.ScenePath);
            Type setup=AppDomain.CurrentDomain.GetAssemblies().SelectMany(a=>{
                try{return a.GetTypes();}
                catch(ReflectionTypeLoadException e){return e.Types.Where(t=>t!=null).ToArray();}
            }).First(t=>t.Name=="UpdateLayers" && t.GetMethod("AreLayersSetup")!=null);
            object Call(string n)=>setup.GetMethod(n,BindingFlags.Public|BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            bool Layers()=>(bool)Call("AreLayersSetup"); bool Matrix()=>(bool)Call("IsCollisionLayerMatrixSetup");
            Debug.Log("TIDE_SDK_SETUP before layers="+Layers()+" matrix="+Matrix()+" type="+setup.FullName);
            if(!Layers())Call("SetupEditorLayers");
            if(!Matrix())Call("SetupCollisionLayerMatrix");
            AssetDatabase.SaveAssets();
            Debug.Log("TIDE_SDK_SETUP after layers="+Layers()+" matrix="+Matrix());
            if(!Layers() || !Matrix())throw new Exception("SDK setup did not persist");
            var panel=EditorWindow.GetWindow<VRCSdkControlPanel>();
            var builder=new VRCSdkControlPanelWorldBuilder();
            builder.RegisterBuilder(panel);
            if(!builder.IsValidBuilder(out var problem))throw new Exception(problem);
            builder.OnSdkBuildError+=(s,e)=>Debug.LogError("TIDE_SDK_ERROR "+e);
            var bundle=await builder.Build();
            if(string.IsNullOrWhiteSpace(bundle) || !File.Exists(bundle))throw new Exception("No VRChat bundle");
            Directory.CreateDirectory("Builds"); File.Copy(bundle,"Builds/JejuTideHouse-PC.vrcw",true);
            var manifest=Path.Combine(Application.temporaryCachePath,Path.GetFileName(bundle)+".manifest");var record=File.ReadLines(manifest).Single(v=>v.StartsWith("CRC: "));uint crc=uint.Parse(record.Substring(5));
            Debug.Log("TIDE_BUNDLE_CRC "+crc);
            Debug.Log("TIDE_SDK_FULL_BUILD "+new FileInfo(bundle).Length);
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
