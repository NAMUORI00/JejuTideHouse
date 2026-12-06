using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UdonSharp;
using UdonSharpEditor;
using JejuCozyLoft;
using VRC.Udon;
using VRC.SDK3.Components;
using QvPen.UdonScript;
using QvPen.Udon.UI;
using System.Linq;
using Object=UnityEngine.Object;
public static partial class TideHouse
{
    static void InstallGuestAmenities(JejuTimeWeatherController wx)
    {
        BuildGuestBook(decor);
        // The desk leaves a clear approach to the pen from the central aisle.
        var pen=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Packages/net.ureishi.qvpen/Prefab/PenManager.prefab"),decor);
        pen.name="Writing desk QvPen";
        pen.transform.SetPositionAndRotation(V(-1.77f,Floor+.843f,4.19f),Quaternion.Euler(0,87,0));
        pen.transform.localScale=Vector3.one*.70f;
        var manager=pen.GetComponent<QvPen_PenManager>();
        var penData=new SerializedObject(manager);
        foreach(string field in new[]{"respawnButton","clearButton"}){
            var button=(GameObject)penData.FindProperty(field).objectReferenceValue;
            button.transform.SetPositionAndRotation(V(field=="clearButton"?-1.64f:-1.89f,Floor+.740f,3.93f),Quaternion.identity);
            var interaction=button.GetComponent<QvPen_InteractButton>();
            if(interaction && field=="respawnButton"){
                var data=new SerializedObject(interaction);
                data.FindProperty("customEventName").stringValue=nameof(QvPen_PenManager.ResetPen);
                data.FindProperty("isGlobalEvent").boolValue=true;data.ApplyModifiedPropertiesWithoutUndo();
                interaction.InteractionText="지우고 제자리로";UdonSharpEditorUtility.CopyProxyToUdon(interaction);
            }
        }
        var tv=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Packages/net.kwxxw.yama-stream/YamaPlayer.prefab"),decor);
        tv.name="Lounge video player";
        var screen=tv.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Screen");
        float panelWidth=2.18f;
        float scale=panelWidth/screen.bounds.size.x;
        var centre=tv.transform.InverseTransformPoint(screen.bounds.center);
        tv.transform.localScale=Vector3.one*scale;
        tv.transform.position=V(-4.43f,Floor+1.53f,-2.79f)-centre*scale;
        Box(decor,"Video screen surround",V(-4.43f,Floor+1.53f,-2.753f),V(panelWidth+.074f,panelWidth*9/16+.074f,.042f),trim);
        var basePoint=V(-39,4.82f,-99);
        var tower=In("Island lighthouse",basePoint,0,ocean);
        var towerMesh=Load<Mesh>(Old+"GuestFixtures/Village_OffshoreSectorBeacon.asset");
        var beaconLens=Load<Material>(Old+"GuestFixtures/OffshoreLanternLens.mat");
        tower.gameObject.AddComponent<MeshFilter>().sharedMesh=towerMesh;
        tower.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{ivory,trim,beaconLens,zinc,red};
        var pivot=In("Rotating seaward lantern",V(0,towerMesh.GetSubMesh(2).bounds.center.y,0),0,tower);
        pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=Load<Mesh>(Old+"GuestFixtures/Village_OffshoreBeam.asset");
        var beamRenderer=pivot.gameObject.AddComponent<MeshRenderer>();
        beamRenderer.sharedMaterial=Load<Material>(Old+"GuestFixtures/SeawardHaze.mat");
        beamRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;beamRenderer.receiveShadows=false;
        wx.marineBeam=pivot;wx.marineHaze=beamRenderer.sharedMaterial;wx.marineLens=beaconLens;
        InstallCabinShelter(wx);
        FitCabinInterior(wx);
        FitExteriorDoors(wx);
        FitWindowCurtains(wx);
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
    }
    public static void RefitNightCabin()
    {
        Compile();
        var scene=EditorSceneManager.OpenScene(ScenePath);
        cabin=GameObject.Find("01 | House on the water").transform; decor=cabin.Find("Tea room");
        ocean=GameObject.Find("02 | Open sea").transform; systems=GameObject.Find("03 | Atmosphere").transform;
        rafters=cabin.Find("Joinery"); Palette();oak=Load<Material>(Root+"Materials/Cabinet oak.mat");
        charcoal=Load<Material>(Root+"Materials/Charcoal aluminium.mat");
        satin=Load<Material>(Root+"Materials/Brushed alloy.mat");
        foreach(var seat in Object.FindObjectsOfType<VRCStation>(true)) Object.DestroyImmediate(seat.gameObject);
        foreach(var d in decor.Cast<Transform>().ToArray()){
            string n=d.name;
            if(n=="Wall cleat" || n=="Weather console" || n=="Weather dial" || n=="Automatic weather dial" || n=="Instrument bezel" || n=="Dial face" || n=="Graduation" || n=="Indicator" || (n=="Engraving" && d.GetComponent<TextMesh>()))
                Object.DestroyImmediate(d.gameObject);
        }
        var oldConsole=cabin.Find("Weather console");
        if(oldConsole)Object.DestroyImmediate(oldConsole.gameObject);
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        if(!decor.Find("Cabin guest book")) InstallGuestAmenities(wx);
        else
        {
            FitCabinInterior(wx);
            FitExteriorDoors(wx);
            FitWindowCurtains(wx);
        }
        var book=decor.Find("Cabin guest book");
        ((RectTransform)book.Find("Entry_RosterPanel_Canvas")).anchoredPosition3D=V(2.15f,1.72f,2.015f);
        book.Find("Walnut surround").localPosition=V(2.15f,1.72f,2.045f);
        FitLocalMirrorMenus(Object.FindObjectOfType<TideLocalViews>());
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Cabin save failed");
        AssetDatabase.SaveAssets();
        Debug.Log("NIGHT_CABIN_REFIT_SAVED");
    }
    static void BuildGuestBook(Transform parent)
        {
            var root=Group("Cabin guest book",parent);
            var rosterCtrl=root.gameObject.AddUdonSharpComponent<JejuPlayerRosterController>();
            var font=Load<Font>(Old+"Fonts/NanumGothic-Regular.ttf");
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/JejuCozyLoft/Textures/ui_roster_bg.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/JejuCozyLoft/Textures/ui_pill_btn.png");
            Texture2D fallbackAvatarTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/JejuCozyLoft/Textures/avatar_silhouette.png");

            string rtPath = $"Assets/JejuCozyLoft/Textures/AvatarProfile_RT.renderTexture";
            RenderTexture portraitRt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (portraitRt == null)
            {
                portraitRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
                portraitRt.name = "AvatarProfile_RT";
                AssetDatabase.CreateAsset(portraitRt, rtPath);
                AssetDatabase.SaveAssets();
            }

            GameObject profCamObj = new GameObject("AvatarProfile_Camera");
            profCamObj.transform.SetParent(root,false);
            Camera profCam = profCamObj.AddComponent<Camera>();
            profCam.enabled = false;
            profCam.clearFlags = CameraClearFlags.SolidColor;
            profCam.backgroundColor = new Color(0.16f, 0.14f, 0.12f, 1f);
            profCam.fieldOfView = 27f;
            profCam.nearClipPlane = 0.03f;
            profCam.farClipPlane = 1.6f;
            profCam.cullingMask = (1 << 18);
            profCam.targetTexture = portraitRt;

            GameObject fillLightObj = new GameObject("AvatarProfile_StudioLight");
            fillLightObj.transform.SetParent(profCamObj.transform, false);
            Light fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 3.0f;
            fillLight.intensity = 0.85f;
            fillLight.color = new Color(1.0f, 0.96f, 0.90f);
            fillLight.shadows = LightShadows.None;
            fillLight.cullingMask = (1 << 18) | (1 << 9);
            fillLight.enabled = false;

            GameObject canvasObj = new GameObject("Entry_RosterPanel_Canvas");
            canvasObj.transform.SetParent(root,false);
            canvasObj.transform.localPosition=V(2.15f,1.72f,2.015f);
            canvasObj.transform.localRotation=Quaternion.identity;

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            canvasObj.AddComponent<VRC.SDK3.Components.VRCUiShape>();

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1100f, 680f);
            rt.localScale = Vector3.one * 0.00095f;
            rt.anchoredPosition3D=V(2.15f,1.72f,2.015f);

            var hit=canvasObj.AddComponent<BoxCollider>();
            hit.isTrigger=true;hit.size=V(rt.sizeDelta.x,rt.sizeDelta.y,6);hit.center=V(0,0,3);
            Box(root,"Walnut surround",V(2.15f,1.72f,2.045f),V(1.095f,.702f,.034f),trim);
            Image bg = canvasObj.AddComponent<Image>();
            if (bgSprite != null) { bg.sprite = bgSprite; bg.color = Color.white; }
            else { bg.color = new Color(0.12f, 0.10f, 0.09f, 0.95f); }

            Color creamInk = new Color(0.95f, 0.91f, 0.82f);
            Color goldInk = new Color(0.94f, 0.78f, 0.52f);
            Color slateInk = new Color(0.78f, 0.86f, 0.92f);

            MakeLabel(canvasObj.transform, font, "RosterTitle", "GUEST ROSTER  ·  입실자 현황 & 프로필", new Vector2(-190f, 286f), new Vector2(620f, 44f), 26, FontStyle.Bold, creamInk);
            Text countHeaderTxt = MakeLabel(canvasObj.transform, font, "CountHeader", "접속 중  ·  아바타 얼굴 자동 인식", new Vector2(290f, 286f), new Vector2(460f, 40f), 20, FontStyle.Bold, goldInk);

            // Left Profile Card (Auto-Captured Live Avatar Face Portrait + Platform + Nickname + Eye Height Specs)
            GameObject portObj = new GameObject("ProfilePortraitFrame");
            portObj.transform.SetParent(canvasObj.transform, false);
            RectTransform prt = portObj.AddComponent<RectTransform>();
            prt.anchoredPosition = new Vector2(-295f, 92f);
            prt.sizeDelta = new Vector2(226f, 226f);
            RawImage rawPort = portObj.AddComponent<RawImage>();
            rawPort.texture = fallbackAvatarTex != null ? (Texture)fallbackAvatarTex : portraitRt;

            Text nickTxt = MakeLabel(canvasObj.transform, font, "ProfileNick", "Local Guest", new Vector2(-295f, -54f), new Vector2(360f, 40f), 25, FontStyle.Bold, creamInk);
            Text badgeTxt = MakeLabel(canvasObj.transform, font, "ProfileBadges", "INSTANCE VISITOR · AUTO FACE", new Vector2(-295f, -94f), new Vector2(360f, 30f), 17, FontStyle.Bold, goldInk);
            Text platTxt = MakeLabel(canvasObj.transform, font, "ProfilePlatform", "플랫폼: PC · VR / DESK", new Vector2(-295f, -132f), new Vector2(360f, 30f), 19, FontStyle.Normal, slateInk);
            Text specTxt = MakeLabel(canvasObj.transform, font, "ProfileSpecs", "아바타 신장 · 체류 시간 · AUTO", new Vector2(-295f, -168f), new Vector2(360f, 30f), 18, FontStyle.Normal, new Color(0.80f, 0.88f, 0.78f));

            MakeUdonButton(canvasObj.transform, font, "다음 유저 ▸", new Vector2(-385f, -242f), new Vector2(165f, 52f), new Color(0.25f, 0.36f, 0.44f), rosterCtrl, "NextPlayerProfile", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "내 프로필", new Vector2(-200f, -242f), new Vector2(165f, 52f), new Color(0.45f, 0.35f, 0.23f), rosterCtrl, "SelectMyProfile", pillSprite);

            // Right Connected Player List (6 interactive rows with live mini avatar face thumbnails + page button)
            Text[] rowTexts = new Text[6];
            Image[] rowBgs = new Image[6];
            RawImage[] rowPortraits = new RawImage[6];
            float[] rowYs = { 164f, 100f, 36f, -28f, -92f, -156f };
            for (int r = 0; r < 6; r++)
            {
                string defaultRow = r == 0 ? "[PC · VR]  입실 시 얼굴 프로필 자동 표시" : "";
                Text rTxt = MakeUdonButton(
                    canvasObj.transform, font, defaultRow,
                    new Vector2(205f, rowYs[r]), new Vector2(590f, 52f),
                    new Color(0.22f, 0.19f, 0.16f, r == 0 ? 0.78f : 0.42f),
                    rosterCtrl, "SelectRow" + r, pillSprite);
                rTxt.fontSize = 18;
                rTxt.fontStyle = FontStyle.Normal;
                rTxt.alignment = TextAnchor.MiddleLeft;
                RectTransform lrt = rTxt.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(64f, 4f);
                lrt.offsetMax = new Vector2(-12f, -4f);

                // Mini 44x44 live auto-captured avatar face thumbnail inside left side of each row
                GameObject thumbObj = new GameObject("RowThumb_" + r);
                thumbObj.transform.SetParent(rTxt.transform.parent, false);
                RectTransform trt = thumbObj.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.5f);
                trt.anchorMax = new Vector2(0f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(32f, 0f);
                trt.sizeDelta = new Vector2(42f, 42f);
                RawImage rowRaw = thumbObj.AddComponent<RawImage>();
                rowRaw.texture = fallbackAvatarTex != null ? (Texture)fallbackAvatarTex : portraitRt;
                rowRaw.enabled = (r == 0);

                rowTexts[r] = rTxt;
                rowBgs[r] = rTxt.transform.parent.GetComponent<Image>();
                rowPortraits[r] = rowRaw;
            }

            Text pageTxt = MakeLabel(canvasObj.transform, font, "PageIndicator", "1 / 1", new Vector2(85f, -242f), new Vector2(160f, 44f), 20, FontStyle.Bold, goldInk);
            MakeUdonButton(canvasObj.transform, font, "다음 페이지 ▸", new Vector2(325f, -242f), new Vector2(215f, 52f), new Color(0.27f, 0.40f, 0.33f), rosterCtrl, "NextPage", pillSprite);

            rosterCtrl.countHeaderLabel = countHeaderTxt;
            rosterCtrl.profilePortraitImage = rawPort;
            rosterCtrl.fallbackPortraitTexture = fallbackAvatarTex;
            rosterCtrl.portraitRenderTexture = portraitRt;
            rosterCtrl.profileSnapshotCamera = profCam;
            rosterCtrl.profileFillLight = fillLight;
            rosterCtrl.profileNicknameLabel = nickTxt;
            rosterCtrl.profileBadgesLabel = badgeTxt;
            rosterCtrl.profilePlatformLabel = platTxt;
            rosterCtrl.profileAvatarSpecLabel = specTxt;
            rosterCtrl.rowTextSlots = rowTexts;
            rosterCtrl.rowBackgrounds = rowBgs;
            rosterCtrl.rowPortraitImages = rowPortraits;

            rosterCtrl.pageIndicatorLabel = pageTxt;
            nickTxt.supportRichText=false;
            foreach(var text in rowTexts)text.supportRichText=false;
            UdonSharpEditorUtility.CopyProxyToUdon(rosterCtrl);
        }
    internal static Text MakeLabel(Transform parent, Font font, string name, string text, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
internal static Text MakeUdonButton(
            Transform parent, Font font, string label, Vector2 pos, Vector2 size,
            Color bgCol, UdonSharpBehaviour targetProxy, string methodName, Sprite pillSprite = null)
        {
            GameObject go = new GameObject("Btn_" + methodName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            if (pillSprite != null) img.sprite = pillSprite;
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();

            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(targetProxy);
            if (backing != null)
            {
                UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(backing.SendCustomEvent), methodName);
            }

            return MakeLabel(go.transform, font, "Label", label, Vector2.zero, size - new Vector2(12f, 8f), 21, FontStyle.Bold, new Color(0.97f, 0.95f, 0.90f));
        }
}
