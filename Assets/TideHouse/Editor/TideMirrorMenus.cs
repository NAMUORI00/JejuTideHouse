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
