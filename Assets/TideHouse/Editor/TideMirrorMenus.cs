using System;
using System.Linq;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VRC.SDKBase;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    static void FitLocalMirrorMenus(TideLocalViews sites)
    {
        bool alreadyFitted=GameObject.Find("Terrace looking glass");
        if(alreadyFitted){FitCabinMirrors();return;}
        var lounge = FitMirrorMenu(sites.loungeMirror, V(0,Floor+.055f,-7.535f), 180, 11.34f, 2.59f);
        var reef = FitMirrorMenu(sites.reefMirror, V(10.25f,BedHeight(10.25f,-4.55f)+.09f,-4.55f), 180, 4.24f, 2.36f);
        // The indoor panel is on the adjoining return pane, clear of the island vista.
        var sidePanel = (RectTransform)lounge.opacitySlider.transform.parent;
        sidePanel.rotation=Quaternion.Euler(0,-90,0);
        sidePanel.anchoredPosition3D=sidePanel.parent.InverseTransformPoint(V(-5.61f,Floor+1.22f,-6.99f));
        // Only one arbiter per client. Both panels retain independent local preferences.
        lounge.localReflectionSurfaces = lounge.adjustableViews.Concat(reef.adjustableViews).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(lounge);
    }

    static Bounds Seats(Vector3 p,Vector3 q) => new Bounds((p+q)*.5f,q-p);

    static JejuMirrorController SeaGlass(string id,string title,Vector3 basePoint,float w,float h,Vector3 control,
                                          float yaw,Bounds[] near)
    {
        var anchor=WaterHouse.Find(id);
        if(!anchor)anchor=Group(id,WaterHouse);
        var linked=anchor.GetComponent<JejuMirrorController>();
        var hq=linked?linked.mirrorHQ:ReflectionPanel(anchor);
        var menu=FitMirrorMenu(hq,basePoint,180,w,h);
        var ui=(RectTransform)menu.opacitySlider.transform.parent;
        if(!HarbourInstrumentFit.Screen(menu))throw new InvalidOperationException("Upper mirror buttons");
        ui.rotation=Quaternion.Euler(0,yaw,0);
        ui.anchoredPosition3D=ui.parent.InverseTransformPoint(control);
        ui.Find("MirrorTitle").GetComponent<Text>().text=title;
        menu.startWithAvatarCutout=true;
        menu.proximityMenu=true;
        menu.seating=near;
        menu.localMenu=ui.gameObject;
        menu.localReflectionSurfaces=new Renderer[0];
        // The controller remains active when its menu retracts.
        ui.gameObject.SetActive(false);
        foreach(var s in menu.adjustableViews)
        {
            s.enabled=false;s.gameObject.SetActive(false);
            if(s.GetComponent<Collider>())throw new InvalidOperationException("Solid reflection "+id);
        }
        UdonSharpEditorUtility.CopyProxyToUdon(menu);
        return menu;
    }

    [MenuItem("Tide House/Refit/Local mirrors by the seats and bed")]
    public static void FitCabinMirrors()
    {
        CheckHouse();
        var views=Object.FindObjectOfType<TideLocalViews>();
        var lounge=views.loungeMirror.GetComponentInParent<JejuMirrorController>(true);
        var reef=views.reefMirror.GetComponentInParent<JejuMirrorController>(true);
        // Span the front row end to end down to the sill. The two side
        // settees join it, leaving the central passage and staircase quiet.
        foreach(var surface in lounge.adjustableViews)
        {
            surface.transform.localScale=V(11.34f,2.626f,1);
            surface.transform.localPosition=V(0,1.313f,0);
        }
        lounge.transform.position=V(0,.722f,-7.535f);
        var side=(RectTransform)lounge.opacitySlider.transform.parent;
        side.anchoredPosition3D=side.parent.InverseTransformPoint(V(-5.61f,1.796f,-6.99f));
        lounge.seating=new[]{
            Seats(V(-5.76f,.53f,-7.556f),V(5.76f,1.69f,-5.114f)),
            Seats(V(-5.76f,.53f,-5.34f),V(-3.713f,1.69f,-2.99f)),
            Seats(V(3.713f,.53f,-5.34f),V(5.76f,1.69f,-2.99f))
        };
        var bed=SeaGlass("Berth looking glass","침실 거울",V(1.855f,3.508f,1.168f),2.416f,2.209f,V(3.182f,4.528f,1.792f),90,
            new[]{Seats(V(.555f,3.33f,1.257f),V(3.36f,4.742f,4.573f))});
        var terrace=SeaGlass("Terrace looking glass","테라스 거울",V(.963f,3.508f,-2.656f),4.632f,2.306f,V(-1.323f,4.539f,-1.55f),-90,
            new[]{Seats(V(-1.462f,3.31f,-2.686f),V(3.35f,4.566f,.41f))});
        lounge.proximityMenu=true;
        lounge.startWithAvatarCutout=true;
        lounge.localReflectionSurfaces=new[]{lounge,reef,bed,terrace}.SelectMany(c=>c.adjustableViews).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(lounge);
        if(lounge.localReflectionSurfaces.Length!=12)throw new InvalidOperationException("Four local mirrors");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static JejuMirrorController FitMirrorMenu(GameObject hq,Vector3 position,float yaw,float width,float height)
    {
        var anchor = hq.transform.parent;
        anchor.localPosition = position;
        anchor.localRotation = Quaternion.Euler(0,yaw,0);
        var c = anchor.GetComponent<JejuMirrorController>();
        if (!c)
        {
            c = anchor.gameObject.AddUdonSharpComponent<JejuMirrorController>();
            c.proximityMenu = true;
            c.mirrorHQ = hq;
            c.mirrorLQ = Object.Instantiate(hq,anchor);
            c.mirrorLQ.name = "Sky reflection";
            c.mirrorCutout = Object.Instantiate(hq,anchor);
            c.mirrorCutout.name = "Avatar cutout";
            ConfigureMirrorView(c.mirrorLQ, true, false);
            ConfigureMirrorView(hq, false, false);
            ConfigureMirrorView(c.mirrorCutout, false, true);
            c.adjustableViews = new[]{c.mirrorLQ.GetComponent<Renderer>(),hq.GetComponent<Renderer>(),c.mirrorCutout.GetComponent<Renderer>()};
        }
        foreach (var surface in c.adjustableViews)
        {
            surface.transform.localPosition = V(0,height*.5f,0);
            surface.transform.localRotation = Quaternion.identity;
            surface.transform.localScale = V(width,height,1);
        }
        var panel = c.opacitySlider ? (RectTransform)c.opacitySlider.transform.parent : null;
        bool createBindings = !panel;
        if (createBindings)
        {
            panel = (RectTransform)Object.Instantiate(Load<GameObject>(Root+"Models/Cozy mirror controls.prefab"),anchor).transform;
            panel.name = "Mirror options";
        }
        // The menu remains independently reachable and is the only visible element when off.
        panel.SetParent(anchor,false);
        panel.localScale = Vector3.one * .0013f;
        panel.localRotation = Quaternion.identity;
        panel.anchoredPosition3D = V(width*.5f+.285f,1.03f,-.012f);
        var hit = panel.GetComponent<BoxCollider>();
        float depth = .008f / panel.localScale.z;
        hit.size = V(panel.rect.width,panel.rect.height,depth);
        hit.center = V(0,0,depth*.5f);
        foreach (Transform part in anchor.Cast<Transform>().ToArray())
        {
            switch(part.name)
            {
                case "Side stile": case "Frame rail": case "Oak floor shoe": case "Transom bracket":
                case "Marine stanchion": case "Ballast shoe": case "Mirror control bracket":
                    Object.DestroyImmediate(part.gameObject);
                    break;
            }
        }
        c.startWithAvatarCutout = true;
        if (!createBindings) { UdonSharpEditorUtility.CopyProxyToUdon(c); return c; }
        c.mirrorStatusLabels = new[]{panel.Find("MirrorSideLabel").GetComponent<Text>()};
        c.opacityReadout = panel.Find("OpacityReadout").GetComponent<Text>();
        c.opacitySlider = panel.GetComponentInChildren<Slider>();
        var target = UdonSharpEditorUtility.GetBackingUdonBehaviour(c);
        foreach (var action in new[]{"SetMirrorOff","SetMirrorLQ","SetMirrorHQ","SetMirrorCutout"})
        {
            var button = panel.Find("Btn_"+action).GetComponent<Button>();
            UnityEventTools.AddStringPersistentListener(button.onClick, new UnityAction<string>(target.SendCustomEvent), action);
        }
        UnityEventTools.AddStringPersistentListener(c.opacitySlider.onValueChanged,
            new UnityAction<string>(target.SendCustomEvent), "ApplyMirrorOpacity");
        UdonSharpEditorUtility.CopyProxyToUdon(c);
        return c;
    }

    static void ConfigureMirrorView(GameObject surface,bool low,bool cutout)
    {
        var mirror = surface.GetComponent<VRC_MirrorReflection>();
        int players = LayerMask.GetMask("Player","MirrorReflection");
        mirror.m_ReflectLayers = low || cutout ? players : ~LayerMask.GetMask("PlayerLocal","Water","UiMenu","InternalUI","HardwareObjects");
        mirror.m_DisablePixelLights = true;
        var data = new SerializedObject(mirror);
        var resolution = data.FindProperty("mirrorResolution");
        resolution.enumValueIndex = Array.IndexOf(resolution.enumNames,low ? "X512" : "Auto");
        data.FindProperty("maximumAntialiasing").intValue = 2;
        data.FindProperty("TurnOffMirrorOcclusion").boolValue = true;
        var clear = data.FindProperty("cameraClearFlags");
        clear.enumValueIndex = Array.IndexOf(clear.enumNames,cutout ? "SolidColor" : "CustomSkybox");
        data.FindProperty("customSkybox").objectReferenceValue = cutout ? null : RenderSettings.skybox;
        data.FindProperty("customClearColor").colorValue = Color.clear;
        var material = Load<Material>(Old+"GuestFixtures/"+(cutout ? "MirrorSilhouette" : "MirrorBackground")+".mat");
        data.FindProperty("customShader").objectReferenceValue = material.shader;
        data.ApplyModifiedPropertiesWithoutUndo();
        var renderer = surface.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.enabled = false;
        surface.SetActive(false);
    }
}
