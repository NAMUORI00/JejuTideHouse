using System;
using System.Linq;
using JejuCozyLoft;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UdonSharpEditor;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    public static void FitCabinLights()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new InvalidOperationException(scene.path);
        var views=Object.FindObjectOfType<TideLocalViews>();
        var weather=Object.FindObjectOfType<JejuTimeWeatherController>();
        if(!views || !weather || !weather.fixedNight)throw new InvalidOperationException("Night cabin required");
        var ids=new[]{"Pendant light","Shelf lantern","Port reading light","Starboard reading light",
            "Upper reading light","Washroom lamp","Stair wall light","Landing wall light"};
        var lamps=ids.Select(id=>weather.interiorLights.Single(q=>q && q.name==id)).ToArray();
        if(lamps.Any(q=>q.transform.childCount!=0))throw new Exception("Unexpected attachment on cabin light");

        var root=GameObject.Find("Tide light panels");
        if(root) Object.DestroyImmediate(root);
        var controls=Group("Tide light panels");
        var brassRim=Load<Material>(Root+"Materials/Satin brass.mat");
        var shade=Load<Material>(Root+"Materials/Lantern diffuser.mat");
        var metals=Load<Material>(Root+"Materials/Irons.mat");
        var switches=new Material[8];
        for(int i=0;i<switches.Length;i++){
            string key="Opal - "+ids[i];
            var glassLamp=new Material(shade){name=key};
            glassLamp.EnableKeyword("_EMISSION");
            glassLamp.SetColor("_EmissionColor",new Color(.50f,.276f,.095f,1));
            switches[i]=IslandDrive.Save(glassLamp, Root+"Materials/"+key+".mat");
        }

        // Existing wall lamps are grouped by room. Keep the two small deck lights
        // at floor level independent from the switchable reading lights.
        foreach(var r in Object.FindObjectsOfType<MeshRenderer>()){
            if(r.sharedMaterial!=shade || r.name=="Footwell lamp") continue;
            var p=r.bounds.center;
            var i=Enumerable.Range(0,8).OrderBy(n=>(lamps[n].transform.position-p).sqrMagnitude).First();
            if(r.name=="Opal shade")i=0;
            if(r.name=="Opal wall light" && p.x<0 && p.y<3)i=6;
            if(Vector3.Distance(lamps[i].transform.position,p) < 3 || r.name=="Opal wall light")
                r.sharedMaterial=switches[i];
        }
        var a=V(3.146f,2.312f,-.234f);
        Rod(controls,"Cupboard lamp foot",a,a+Vector3.up*.024f,.077f,metals);
        Rod(controls,"Brass ring",a+Vector3.up*.022f,a+Vector3.up*.038f,.062f,brassRim);
        Ell(controls,"Cupboard opal",a+Vector3.up*.122f,V(.144f,.19f,.144f),switches[1]);
        Rod(controls,"Lantern finial",a+Vector3.up*.214f,a+Vector3.up*.226f,.021f,brassRim);
        var target=UdonSharpEditorUtility.GetBackingUdonBehaviour(views);
        var font=Load<Font>(Old+"Fonts/NanumGothic-Regular.ttf");
        var readouts=new Text[16];
        var labels=new[]{"다실 펜던트","주방 선반","왼쪽 독서등","오른쪽 독서등","침실 벽등","욕실","계단 아래","계단 위"};
        var actions=new[]{"ToggleTeaLight","ToggleShelfLight","TogglePortLight","ToggleRightLight",
            "ToggleBedLight","ToggleWashLight","ToggleStairLight","ToggleLandingLight"};

        void Install(int floor,Vector3 p,float yaw){
            var rot=Quaternion.Euler(0,yaw,0);
            var bg=Box(controls,"Copper recess",p+rot*V(0,0,.011f),V(.39f,.65f,.018f),brassRim);
            bg.transform.rotation=rot;
            var board=Box(controls,"Slate surround",p+rot*V(0,0,.003f),V(.385f,.645f,.005f),metals);
            board.transform.rotation=rot;
            var canvas=new GameObject(floor==0 ? "Galley switches" : "Landing switches",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            var rt=(RectTransform)canvas.transform;
            rt.SetParent(controls,false);
            rt.sizeDelta=new Vector2(760,1280);
            rt.localScale=Vector3.one*.0005f;
            rt.SetPositionAndRotation(p,rot);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            canvas.AddComponent<VRC.SDK3.Components.VRCUiShape>();
            var hit=canvas.GetComponent<BoxCollider>();
            if(!hit) hit=canvas.AddComponent<BoxCollider>();
            hit.isTrigger=true;
            hit.size=V(760,1280,10);hit.center=V(0,0,5);
            RectTransform Node(Transform basePart,string id,float x,float y,float w,float h){
                var child=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
                child.SetParent(basePart,false);
                child.sizeDelta=new Vector2(w,h);child.anchoredPosition=new Vector2(x,y);
                return child;
            }
            Image Plate(RectTransform rect,Color tone){
                var face=rect.gameObject.AddComponent<Image>();face.color=tone;face.raycastTarget=false;return face;
            }
            Text Print(Transform basePart,string id,float x,float y,float width,int size,Color tone,TextAnchor align){
                var text=Node(basePart,id,x,y,width,size*1.7f).gameObject.AddComponent<Text>();
                text.font=font;text.text=id;text.alignment=align;text.fontSize=size;text.color=tone;
                text.raycastTarget=false;text.supportRichText=false;
                return text;
            }
            var ivory=new Color32(245,238,217,255);
            var amberText=new Color(1,.806f,.45f);
            Plate(rt,new Color32(32,30,27,255));
            Print(rt,"실내 조명",-143,540,365,68,ivory,TextAnchor.MiddleLeft);
            Print(rt,"나만 적용",176,532,292,44,new Color32(219,195,149,255),TextAnchor.MiddleRight);
            Plate(Node(rt,"Rule",0,456,652,3),new Color32(144,120,86,255));
            for(int i=0;i<8;i++){
                var cell=Node(rt,ids[i],0,372-i*130,682,116);
                var buttonFace=Plate(cell,new Color32(63,57,49,255));buttonFace.raycastTarget=true;
                var b=cell.gameObject.AddComponent<Button>();b.targetGraphic=buttonFace;
                var colors=b.colors;colors.highlightedColor=new Color(.99f,.91f,.72f);colors.pressedColor=new Color(.72f,.64f,.52f);
                colors.selectedColor=Color.white;colors.fadeDuration=.08f;b.colors=colors;
                b.navigation=new Navigation{mode=Navigation.Mode.None};
                Print(cell,labels[i],-67,2,468,56,ivory,TextAnchor.MiddleLeft);
                readouts[8*floor+i]=Print(cell,"켬",254,2,104,52,amberText,TextAnchor.MiddleRight);
                UnityEventTools.AddStringPersistentListener(b.onClick,new UnityAction<string>(target.SendCustomEvent),actions[i]);
            }
        }
        Install(0,V(1.353f,1.72f,2.013f),0);
        Install(1,V(-1.354f,4.52f,1.62f),-90);
        views.cabinLamps=lamps;views.cabinDiffusers=switches;views.cabinState=readouts;
        UdonSharpEditorUtility.CopyProxyToUdon(views);
        EditorUtility.SetDirty(views);EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}

