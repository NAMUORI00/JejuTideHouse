using System;
using UdonSharpEditor;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using O = UnityEngine.Object;

// Small, local refits for the occupied house. Preserve the original scene's
// network IDs, objects referenced by Udon, and the unchanged imported meshes.
public static partial class TideHouse
{
    const string Supply = Root + "Materials/";
    static Material SupplyMat(string id) => Load<Material>(Supply+id+".mat");
    static Transform WaterHouse => GameObject.Find("01 | House on the water").transform;

    static void CheckHouse()
    {
        if (SceneManager.GetActiveScene().path!=ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the water house in edit mode.");
    }

    // Group rigid trim by material, independent of movable leaves and controls.
    // All input dimensions are in the part parent's local coordinate system.
    static void CabinBatches(Transform at, string prefix)
    {
        var pieces=at.GetComponentsInChildren<MeshFilter>(true);
        if (pieces.Any(q=>q.GetComponent<Collider>() || q.transform.childCount!=0))
            throw new Exception("Only rigid trim can be combined");
        var groups=pieces.GroupBy(q=>q.GetComponent<Renderer>().sharedMaterial)
            .OrderBy(q=>q.Key.name,StringComparer.Ordinal).ToArray();
        foreach (var g in groups)
        {
            var pack=g.Select(q=>new CombineInstance{
                mesh=q.sharedMesh,
                transform=at.worldToLocalMatrix*q.transform.localToWorldMatrix
            }).ToArray();
            string title=prefix+" "+g.Key.name;
            var mesh=new Mesh{name=title};
            if (pack.Sum(q=>q.mesh.vertexCount)>65000)
                mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(pack,true,true);
            mesh.RecalculateBounds();
            mesh=IslandDrive.Save(mesh,Supply+title+".asset");
            IslandDrive.Model(title,at,mesh,g.Key);
        }
        foreach(var f in pieces)O.DestroyImmediate(f.gameObject);
    }

    static void LiftReadingLamp()
    {
        var lights=O.FindObjectOfType<TideLocalViews>();
        var bulb=lights.cabinLamps.Single(q=>q.name=="Stair wall light");
        var mount=WaterHouse.GetComponentsInChildren<Transform>(true)
            .Single(t=>t.name=="Shielded opal sconce" && t.position.y<3.32f);
        Vector3 where=V(-3.215f,3.048f,-.430f), delta=where-mount.position;
        if (delta.sqrMagnitude<.000001f) return;
        if ((mount.position-V(-3.215f,2.66f,-.27f)).sqrMagnitude>.000001f)
            throw new Exception("Stair fixture has moved");
        // Before batching the oak mounting pad and the brass hood were separate
        // from the diffuser. Restore that relationship without shifting the rail.
        var oakPanel=GameObject.Find("Fittings 10 Cabin - Cabinet oak").GetComponent<MeshFilter>();
        var plate=O.Instantiate(oakPanel.sharedMesh);
        plate.name="Raised stair pattress";
        Vector3[] v=plate.vertices;
        int count=0;
        for (int i=0;i<v.Length;i++)
        {
            var w=oakPanel.transform.TransformPoint(v[i])-mount.position;
            if (Mathf.Abs(w.x)>.022f || Mathf.Abs(w.y)>.148f || Mathf.Abs(w.z)>.09f)continue;
            v[i]+=oakPanel.transform.InverseTransformVector(delta);
            count++;
        }
        if (count!=24)throw new Exception("Check the oak mounting pad "+count);
        plate.vertices=v;
        plate.RecalculateBounds();
        oakPanel.sharedMesh=IslandDrive.Save(plate,Supply+plate.name+".asset");
        var brassShell=GameObject.Find("Fittings 77 Satin brass").transform;
        if (brassShell.GetComponent<Renderer>().bounds.size.magnitude>.34f)
            throw new Exception("Stair shade is no longer a separate component");
        foreach(var t in new[]{mount,brassShell,bulb.transform})
        {
            t.position+=delta;
            EditorUtility.SetDirty(t);
        }
        EditorUtility.SetDirty(oakPanel);
    }

    static void CentreGuestLedger(Transform backing)
    {
        var f=GameObject.Find("Walnut surround").transform;
        var canvas=(RectTransform)f.parent.Find("Entry_RosterPanel_Canvas");
        // Keep the exact physical button layout and collider together. Offset
        // from the worktop and leave a finger width beside the radio shelf.
        f.position=V(2.082f,1.754f,2.045f);
        f.localScale=V(.969f,.624f,.034f);
        canvas.anchoredPosition3D=V(2.082f,1.754f,2.015f);
        canvas.localScale=Vector3.one*.00084f;
        EditorUtility.SetDirty(f);
        EditorUtility.SetDirty(canvas);
        var mat=SupplyMat("Cabin - Walnut");
        foreach(float x in new[]{1.706f,2.456f})
            Box(backing,"Ledger mounting strip",V(x,1.754f,2.088f),V(.043f,.526f,.058f),mat);
        var counter=GameObject.Find("Fittings 30 Cabin - Mineral composite").GetComponent<Renderer>();
        if (counter.bounds.min.x-f.GetComponent<Renderer>().bounds.max.x<.03f)
            throw new Exception("Ledger clearance");
    }

    static void WeatherStops(TideSlider slider)
    {
        var track=slider.leaf.parent;
        var before=track.Find("Meeting stiles");
        if (before)O.DestroyImmediate(before.gameObject);
        var group=Group("Meeting stiles",track);
        float d=Mathf.Sign(slider.open.x-slider.shut.x);
        float width=track.Find("Flush guide").localScale.x,edge=d*.5f*width;
        float h=track.Find("Top track").localPosition.y;
        if (Mathf.Abs(slider.shut.z+.177f)>.001f || h<2f || width<.93f)
            throw new Exception("Check slider track "+track.name);
        var finish=SupplyMat("Cabin - Cabinet oak");
        var seal=SupplyMat("Charcoal aluminium");
        var wood=SupplyMat("Cabin - Walnut");
        // Fixed return inside the plane of the moving sash. It overlaps the
        // trailing edge in projection. Its concealed brush meets the rear face.
        Box(group,"Pocket return",V(edge+d*.007f,h*.5f,-.039f),V(.093f,h,.171f),finish);
        Box(group,"Brush carrier",V(edge,h*.5f,-.130f),V(.065f,h-.02f,.012f),wood);
        Box(group,"Soft weatherstrip",V(edge-d*.0195f,h*.5f,-.1371f),V(.031f,h-.024f,.0022f),seal);
        Box(group,"Inner architrave",V(edge+d*.005f,h*.5f,.064f),V(.114f,h,.045f),finish);
        Box(group,"Shadow seam",V(edge-d*.047f,h*.5f,.025f),V(.008f,h-.026f,.071f),wood);
        // A second check rail closes the vertical slit on the receiving side.
        Box(group,"Latch lining",V(-edge-d*.011f,h*.5f,.051f),V(.082f,h,.045f),finish);
        Box(group,"Draught stop",V(-edge+d*.004f,h*.5f,-.086f),V(.035f,h-.026f,.093f),wood);
        Box(group,"Head flashing",V(0,h-.033f,-.099f),V(width+.036f,.057f,.058f),wood);
        bool low=track.name=="Sliding veranda entry";
        float top=low?-.005f:.0014f;
        Box(group,"Oak threshold",V(0,top-.030f,-.059f),V(width+.016f,.060f,.359f),finish);
        Box(group,"Inner track lip",V(0,.005f,-.123f),V(width,.010f,.018f),seal);
        if (low)
        {
            // The inside sole is 45 mm higher than the deck.
            Box(group,"Outside step",V(0,-.034f,-.280f),V(width+.017f,.025f,.094f),wood);
            var nosing=Box(group,"Tapered tread",V(0,-.021f,-.275f),V(width+.013f,.016f,.134f),finish);
            nosing.transform.localRotation=Quaternion.Euler(-16,0,0);
        }
        CabinBatches(group,"Jamb "+track.name);
    }

    [MenuItem("Tide House/Refit/Door seals and cabin floor")]
    public static void FitCabinSeals()
    {
        CheckHouse();
        var house=WaterHouse;
        var old=house.Find("Ledger support");
        if(old)O.DestroyImmediate(old.gameObject);
        var mount=Group("Ledger support",house);
        CentreGuestLedger(mount);
        CabinBatches(mount,"Ledger");
        LiftReadingLamp();
        foreach(var slider in house.GetComponentsInChildren<TideSlider>(true))WeatherStops(slider);
        foreach(var shade in house.GetComponentsInChildren<TideCurtain>(true))
        {
            if(shade.name=="Roof shade switch" || shade.pose!=TideCurtain.Privacy)continue;
            shade.pose=TideCurtain.Closed;
            shade.privacyWidth=shade.spreadWidth;
            var size=shade.cloth.localScale;
            size.x=shade.spreadWidth;
            shade.cloth.localScale=size;
            EditorUtility.SetDirty(shade.cloth);
            UdonSharpEditorUtility.CopyProxyToUdon(shade);
            EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(shade));
        }
        // These deck sections also form the bedroom floor. Keep the exterior
        // pontoon on its own weather material, including the exposed walkway.
        var dry=house.Find("Oak ground floor").GetComponent<MeshRenderer>().sharedMaterial;
        foreach(string id in new[]{"Gallery deck","Forward edge over stair","Stair landing"})
        {
            var surface=house.Find(id).GetComponent<MeshRenderer>();
            surface.sharedMaterial=dry;
            EditorUtility.SetDirty(surface);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tide House/Refit/Smart skylights and through switches")]
    public static void FitNightSwitches()
    {
        CheckHouse();
        var b=O.FindObjectOfType<TideLocalViews>();
        var roof=SupplyMat("Smoked roof glass");
        if(!roof.HasProperty("_Shade") || ShaderUtil.ShaderHasError(roof.shader))
            throw new Exception("Check shade shader");
        var panes=WaterHouse.GetComponentsInChildren<MeshRenderer>().Where(q=>
            q.name=="Stair roof glazing" || q.name=="Laminated skylight").ToArray();
        if(panes.Length!=3 || panes.Any(q=>q.sharedMaterial!=roof))throw new Exception("Roof count");
        var shades=WaterHouse.Find("Joinery/Skylight shades");
        if(shades)O.DestroyImmediate(shades.gameObject);
        var remaining=WaterHouse.GetComponentsInChildren<TideCurtain>(true);
        if (remaining.Any(q=>q.name=="Roof shade switch" || !q.cloth ||
            (q.companions!=null && q.companions.Any(c=>!c))))throw new Exception("Blind control");
        b.roofGlass=roof;
        roof.SetFloat("_Shade",0);
        EditorUtility.SetDirty(roof);
        // The weather controller writes its sunset colour every tick. Give
        // the indoor step lights their own material so they stay off all night.
        var lamps=O.FindObjectsOfType<MeshRenderer>().Where(q=>q.name=="Footwell lamp").ToArray();
        if(lamps.Length!=2)throw new Exception("Footwell lamps");
        var low=new Material(SupplyMat("Lantern diffuser")) {name="Cabin floor markers"};
        low.EnableKeyword("_EMISSION");
        low.SetColor("_EmissionColor",new Color(.43f,.227f,.088f));
        b.lowLights=IslandDrive.Save(low,Supply+"Cabin floor markers.mat");
        b.lowColour=b.lowLights.GetColor("_EmissionColor");
        foreach(var r in lamps)r.sharedMaterial=b.lowLights;
        HarbourFittings.RewireCabin();
        UdonSharpEditorUtility.CopyProxyToUdon(b);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
