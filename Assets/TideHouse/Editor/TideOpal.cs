using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using O=UnityEngine.Object;

public static partial class TideHouse{
    public static void FitLampGlass(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new Exception("Night cabin required");
        var cabin=O.FindObjectOfType<TideLocalViews>();
        var clock=O.FindObjectOfType<JejuTimeWeatherController>();
        if(!clock||!clock.fixedNight||!cabin||cabin.cabinDiffusers.Length!=8)throw new Exception("Switch panel missing");
        var old=cabin.cabinDiffusers;
        if(old.All(m=>m!=null&&m.shader.name=="Tide House/Opaline glass"))return;
        var fresh=new Material[old.Length];var hits=new int[old.Length];
        for(int k=0;k<old.Length;k++){
            if(!old[k]||!old[k].name.StartsWith("Opal - "))throw new Exception("Check light mapping");
            var m=new Material(Shader.Find("Tide House/Opaline glass")){name="Warm glass "+cabin.cabinLamps[k].name};
            m.SetColor("_EmissionColor",cabin.cabinLamps[k].gameObject.activeSelf?new Color(.50f,.276f,.095f,1):Color.black);
            fresh[k]=IslandDrive.Save(m,Root+"Materials/"+m.name+".mat");
        }
        foreach(var r in O.FindObjectsOfType<MeshRenderer>(true)){
            var materials=r.sharedMaterials;bool edit=false;
            for(int j=0;j<materials.Length;j++){
                int k=Array.IndexOf(old,materials[j]);if(k<0)continue;
                materials[j]=fresh[k];hits[k]++;edit=true;
            }
            if(edit){r.sharedMaterials=materials;EditorUtility.SetDirty(r);}
        }
        if(hits.Any(n=>n==0)||hits.Sum()!=12)throw new Exception("Unbound lamp shades: "+string.Join(",",hits));
        cabin.cabinDiffusers=fresh;
        UdonSharpEditorUtility.CopyProxyToUdon(cabin);
        EditorUtility.SetDirty(cabin);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(cabin));
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("OPAL linked "+hits.Sum()+" diffusers on "+hits.Length+" circuits.");
    }
}
