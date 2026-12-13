using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharpEditor;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    const float ReefRadius = 22.5f;
    const int ReefSegments = 24;

    static void InstallLocalViews()
    {
        var lounge = Group("Lounge looking glass", cabin);
        var loungeGlass = ReflectionPanel(lounge);
        var shallows = GameObject.Find("04 | Basalt shallows").transform;
        var reef = Group("Reef looking glass", shallows);
        var reefGlass = ReflectionPanel(reef);
        ReefPerimeter(shallows);
        var controller = Group("Local mirrors and dive limits",systems).gameObject.AddUdonSharpComponent<TideLocalViews>();
        controller.loungeMirror = loungeGlass;
        controller.reefMirror = reefGlass;
        controller.reefLanding = cabin.Find("바닷속으로 landing");
        if (!controller.reefLanding) throw new System.Exception("Missing ladder landing");
        controller.recoveryRadius = ReefRadius + 1.5f;
        UdonSharpEditorUtility.CopyProxyToUdon(controller);
        FitLocalMirrorMenus(controller);
    }

    static GameObject ReflectionPanel(Transform anchor)
    {
        const string path = "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab";
        var surface = Object.Instantiate(Load<GameObject>(path), anchor);
        surface.name = "Local reflection";
        Object.DestroyImmediate(surface.GetComponent<Collider>());
        surface.SetActive(false);
        return surface;
    }

    static Vector3 ReefPost(int index)
    {
        float angle = (index % ReefSegments) * (Mathf.PI*2f/ReefSegments);
        Vector3 post = V(TideLocalViews.DiveCenterX+Mathf.Sin(angle)*ReefRadius,0,Mathf.Cos(angle)*ReefRadius*TideLocalViews.DiveAspect);
        post.y = BedHeight(post.x,post.z);
        return post;
    }

    static void ReefPerimeter(Transform shallows)
    {
        var perimeter = Group("Reef perimeter",shallows);
        var line = new ReefMesh();
        for (int i = 0; i < ReefSegments; i++)
        {
            Vector3 a = ReefPost(i), b = ReefPost(i+1);
            Vector3 chord = b-a;
            chord.y = 0;
            Vector3 middle = (a+b)*.5f;
            var boundary = Bound(perimeter,"Dive limit",V(middle.x,-3.20f,middle.z),V(.14f,9.60f,chord.magnitude+.16f));
            boundary.transform.localRotation = Quaternion.LookRotation(chord);
            // Three short mooring remnants mark the edge between the broken lava shelves.
            if (i!=3 && i!=12 && i!=19) continue;
            b = Vector3.Lerp(a,b,.48f);
            b.y = BedHeight(b.x,b.z);
            Vector3 top = a+Vector3.up*.36f, next = b+Vector3.up*.36f;
            line.Tube(new[]{b-Vector3.up*.10f,next+Vector3.up*.04f},new[]{.038f,.032f},Color.white,Color.white,8);
            line.Tube(new[]{a-Vector3.up*.18f,top+Vector3.up*.04f}, new[]{.038f,.032f},Color.white,Color.white,8);
            line.Tube(new[]{top,(top+next)*.5f-Vector3.up*.18f,next},new[]{.016f,.016f,.016f},Color.white,Color.white,6);
        }
        WaterShape(perimeter,"Guide rope and posts",line.Save("Reef guide line"),satin);
    }

    // Upgrade the occupied scene in place to preserve existing objects and scene references.
    public static void UpdateAccess()
    {
        Compile();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        cabin = GameObject.Find("01 | House on the water").transform;
        rafters = cabin.Find("Joinery");
        systems = GameObject.Find("03 | Atmosphere").transform;
        oak = Load<Material>(Root+"Materials/Cabinet oak.mat");
        satin = Load<Material>(Root+"Materials/Brushed alloy.mat");
        charcoal = Load<Material>(Root+"Materials/Charcoal aluminium.mat");
        basalt = Load<Material>(Root+"Materials/Volcanic coast.mat");
        var slab = cabin.Find("Forward edge over stair");
        slab.localPosition = V(slab.localPosition.x,slab.localPosition.y,(StairOpeningFront-2.88f)/2);
        slab.localScale = V(slab.localScale.x,slab.localScale.y,StairOpeningFront+2.88f);
        foreach (Transform joist in rafters)
        {
            if (joist.name!="Exposed oak joist" || joist.localPosition.z<StairOpeningFront || joist.localPosition.z>2.29f) continue;
            joist.localPosition = V((3.28f-1.87f)/2,joist.localPosition.y,joist.localPosition.z);
            joist.localScale = V(3.28f+1.87f,joist.localScale.y,joist.localScale.z);
        }
        if (!cabin.Find("Stair opening rails"))
        {
            foreach (Transform child in cabin.Cast<Transform>().ToArray())
            {
                var p = child.localPosition;
                if ((child.name!="Guard" && child.name!="Rail upright" && child.name!="Marine rail") || p.y<Upper-.01f) continue;
                if ((Mathf.Abs(p.x+1.85f)<.02f && p.z>=-1.01f && p.z<2.30f) ||
                    (Mathf.Abs(p.z+1f)<.025f && p.x>=-3.39f && p.x<=-1.84f)) Object.DestroyImmediate(child.gameObject);
            }
            StairOpeningRails();
        }
        var furniture = cabin.Find("Tea room");
        var chaise = furniture.Find("Terrace chaise");
        float adjustment = chaise.forward.z<0 ? 0f : -.75f - chaise.localPosition.x;
        foreach (Transform item in furniture)
            if (item==chaise || item.name.StartsWith("Terrace chaise seat ")) item.localPosition += Vector3.right * adjustment;
        var existing = systems.Find("Local mirrors and dive limits");
        if (existing) FitLocalMirrorMenus(existing.GetComponent<TideLocalViews>());
        else InstallLocalViews();
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Scene save failed");
        Debug.Log("TIDE_ACCESS_SAVED");
    }
}
