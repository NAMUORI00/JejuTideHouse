using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharpEditor;
using VRC.SDKBase;
using JejuCozyLoft;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class TidePlayCheck
{
    const string Key="TideHouseLocalCheck";
    static double started;
    static Vector3 startSea;
    static Vector3 lastWalkPosition;
    static int maxDry, testedFrames;
    static TidePlayCheck(){EditorApplication.update+=Check;}
    public static void Run()
    {
        EditorSceneManager.OpenScene(TideHouse.ScenePath);SessionState.SetInt(Key,1);
        SessionState.SetFloat(Key+"Deadline",(float)EditorApplication.timeSinceStartup+115);
        EditorApplication.EnterPlaymode();
    }
    static void Demand(bool ok,string message){if(!ok)throw new Exception(message);}
    static int IndoorParticles(ParticleSystem ps)
    {
        var population=new ParticleSystem.Particle[ps.main.maxParticles];int n=ps.GetParticles(population);int indoors=0;
        for(int j=0;j<n;j++){
            var p=population[j].position;
            if(ps.main.simulationSpace==ParticleSystemSimulationSpace.Local)p=ps.transform.TransformPoint(p);
            bool gallery=Mathf.Abs(p.x)<5.60f && p.z>-7.51f && p.z<-2.75f && p.y>.84f && p.y<3.12f;
            bool tea=Mathf.Abs(p.x)<3.13f && p.z>-2.4f && p.z<4.43f && p.y>.84f && p.y<3.25f;
            bool upstairs=p.x>-1.25f && p.x<3.10f && p.z>1.28f && p.z<4.42f && p.y>3.63f && p.y<5.66f;
            bool stairs=p.x>-3.21f && p.x< -1.63f && p.z>-1.85f && p.z<3.56f && p.y>3.63f && p.y<5.67f;
            if(gallery || tea || upstairs || stairs)indoors++;
        }
        return indoors;
    }
    static void VerifyControlTargets(JejuMirrorController menu)
    {
        var canvas=menu.opacitySlider.GetComponentInParent<Canvas>();
        Demand(canvas.transform.parent==menu.transform,"Detached mirror panel");
        Demand(menu.GetComponentsInChildren<MeshRenderer>(true).All(r=>menu.adjustableViews.Contains(r)),"Physical mirror furniture");
        Demand(menu.GetComponentsInChildren<Collider>(true).All(c=>c.isTrigger && c.transform==canvas.transform),"Solid reflection surface");
        Canvas.ForceUpdateCanvases();
        var panel=(RectTransform)canvas.transform;
        var raycaster=panel.GetComponent<GraphicRaycaster>();
        Demand(panel.GetComponent<VRC.SDK3.Components.VRCUiShape>() && raycaster,"VR/desktop pointer components");
        var eye=new GameObject("Panel pointer check").AddComponent<Camera>();
        eye.enabled=false;
        eye.transform.SetPositionAndRotation(panel.position-panel.forward*.85f,panel.rotation);
        var previous=canvas.worldCamera;
        canvas.worldCamera=eye;
        try{
            foreach(var target in panel.GetComponentsInChildren<Selectable>()){
                var rt=(RectTransform)target.transform;
                var point=rt.TransformPoint(rt.rect.center);
                var ray=point-eye.transform.position;
                Demand(Physics.Raycast(eye.transform.position,ray.normalized,out var hit,ray.magnitude+.035f,~0,QueryTriggerInteraction.Collide) && hit.transform==panel,"Control obscured "+target.name);
                var hits=new List<RaycastResult>();
                raycaster.Raycast(new PointerEventData(EventSystem.current){position=eye.WorldToScreenPoint(point)},hits);
                Demand(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Selectable>()==target,"Graphic hit target "+target.name);
            }
        }finally{canvas.worldCamera=previous;Object.DestroyImmediate(eye.gameObject);}
    }


    static void CheckLights(Canvas canvas,float offset){
        Canvas.ForceUpdateCanvases();
        var panel=(RectTransform)canvas.transform;
        var raycaster=panel.GetComponent<GraphicRaycaster>();
        Demand(panel.GetComponent<VRC.SDK3.Components.VRCUiShape>() && raycaster,"VR/desktop pointer components");
        var eye=new GameObject("Panel pointer check").AddComponent<Camera>();
        eye.enabled=false;
        eye.transform.SetPositionAndRotation(panel.position-panel.forward*.82f+Vector3.up*offset,panel.rotation);
        var previous=canvas.worldCamera;
        canvas.worldCamera=eye;
        try{
            foreach(var target in panel.GetComponentsInChildren<Selectable>()){
                var rt=(RectTransform)target.transform;
                var point=rt.TransformPoint(rt.rect.center);
                var ray=point-eye.transform.position; eye.nearClipPlane=.02f; eye.fieldOfView=136f; eye.ResetProjectionMatrix();
                Demand(Physics.Raycast(eye.transform.position,ray.normalized,out var hit,ray.magnitude+.035f,~0,QueryTriggerInteraction.Collide) && hit.transform==panel,"Light control obscured "+panel.name+" "+target.name+" eyeOffset="+offset+" hit="+(hit.transform?hit.transform.name:"NONE"));
                var hits=new List<RaycastResult>();
                Canvas.ForceUpdateCanvases();
                raycaster.Raycast(new PointerEventData(EventSystem.current){position=eye.WorldToScreenPoint(point)},hits);
                Demand(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Selectable>()==target,"Graphic hit target "+target.name+" skin "+offset+" at "+canvas.name+" ray "+ray+" candidates "+hits.Count+" first "+(hits.Any()?hits[0].gameObject.name:"--")+" rule "+target.targetGraphic.raycastTarget+" depth "+target.targetGraphic.depth+" culled="+target.targetGraphic.canvasRenderer.cull+" screen "+eye.WorldToScreenPoint(point)+" rect "+eye.pixelRect+" main "+Screen.width+"x"+Screen.height+" registered "+GraphicRegistry.GetGraphicsForCanvas(canvas).Count+" controller "+raycaster.GetType().Name+" mat="+eye.worldToCameraMatrix.MultiplyPoint(point)+" screenLocal="+(RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,eye.WorldToScreenPoint(point),eye,out var loc)?loc.ToString():"none")+" bounds="+rt.rect+" corner="+eye.WorldToScreenPoint(rt.TransformPoint(rt.rect.max))+" isCam="+(eye==raycaster.eventCamera)+" block="+raycaster.blockingObjects+" rectContains="+RectTransformUtility.RectangleContainsScreenPoint(rt,eye.WorldToScreenPoint(point),eye)+" raycast="+target.targetGraphic.Raycast(eye.WorldToScreenPoint(point),eye)+" local="+rt.InverseTransformPoint(eye.ScreenToWorldPoint(eye.WorldToScreenPoint(point)))+" z-depth="+Vector3.Dot(target.transform.position-eye.transform.position-eye.transform.forward*eye.nearClipPlane,target.transform.forward)+" evt="+(raycaster.eventCamera?raycaster.eventCamera.name:"---"));
            }
        }finally{canvas.worldCamera=previous;Object.DestroyImmediate(eye.gameObject);}
    }


    static void CabinLamps(bool restore){
        var controls=GameObject.Find("Tide light panels").GetComponentsInChildren<Canvas>().OrderBy(a=>a.transform.position.y).ToArray();
        Demand(controls.Length==2,"Two switch plates");
        var views=Object.FindObjectOfType<TideLocalViews>();
        var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(views);
        var lamps=views.cabinLamps;
        var labels=views.cabinState;
        Demand(lamps.Length==8 && labels.Length==16 && views.cabinDiffusers.Length==8,"Switch addresses");
        if(!restore){
            Physics.SyncTransforms();
            foreach(var board in controls)
            foreach(var h in new[]{.54f,1.6f,2.32f}){
                float floor=board.transform.position.y>3?3.55f:.71f;
                CheckLights(board,floor+h-board.transform.position.y);
            }
        }
        var switches=controls[restore?1:0].GetComponentsInChildren<Button>();
        for(int i=0;i<8;i++){
             Demand(lamps[i].gameObject.activeSelf!=restore,"Lamp state lost across weather "+i);
             switches[i].onClick.Invoke();
             Demand(lamps[i].gameObject.activeSelf==restore,"Lamp activation "+i);
             Demand(labels[i].text==(restore?"켬":"끔")&&labels[i].text==labels[8+i].text,"Incorrect labels "+i);
             Demand((views.cabinDiffusers[i].GetColor("_EmissionColor").r>.1f)==restore,"Emission "+i);
             for(int j=0;j<8;j++)Demand(lamps[j].gameObject.activeSelf==(j<=i?restore:!restore),"Wrong circuit "+i+"/"+j);
        }
        Debug.Log("CABIN_LIGHTS_OK "+(restore?"8 restored from loft, local state survived rain":"8 off from galley, 60 UI and physics rays at three body heights"));
    }
    static void SelectMode(JejuMirrorController menu,string action)
    {
        var button=menu.opacitySlider.transform.parent.Find("Btn_"+action).GetComponent<Button>();
        button.onClick.Invoke();
    }

    static void VerifyMode(JejuMirrorController menu,GameObject expected,JejuMirrorController other,float opacity)
    {
        Demand(menu.opacitySlider.gameObject.activeInHierarchy,"Mirror controls hidden");
        foreach(var surface in menu.adjustableViews){
            bool visible=surface.gameObject.activeInHierarchy && surface.enabled;
            Demand(visible==(surface.gameObject==expected),"Active mirror mode "+surface.name+" on "+menu.name);
            Demand(Mathf.Abs(surface.material.GetFloat("_MirrorOpacity")-opacity)<.01f,"Opacity material "+menu.name);
        }
        Demand(!other.adjustableViews.Any(r=>r.enabled && r.gameObject.activeInHierarchy),"Second reflection active");
    }

    static void Check()
    {
        int step=SessionState.GetInt(Key,0);if(step==0)return;
        try{
            Demand(EditorApplication.timeSinceStartup<SessionState.GetFloat(Key+"Deadline",0),"Playmode verification timed out at "+step);
            if(!EditorApplication.isPlaying || Networking.LocalPlayer==null || Time.timeSinceLevelLoad<3f)return;
            var wx=Object.FindObjectOfType<JejuTimeWeatherController>();var behaviour=UdonSharpEditorUtility.GetBackingUdonBehaviour(wx);
            var motion=Object.FindObjectOfType<TideMotion>();var sea=motion.seascape;
            if(step==1){
                CabinLamps(false);
                var player=Networking.LocalPlayer.GetPosition();Demand(Mathf.Abs(player.x)<3.32f && Mathf.Abs(player.z)<2.30f && player.y>.59f && player.y<1.1f,"Spawn "+player);
                Demand((bool)behaviour.GetProgramVariable("globalTimeMode") && (bool)behaviour.GetProgramVariable("fixedNight") && (int)behaviour.GetProgramVariable("weatherOverride")==0,"Night and automatic weather at spawn");
                Demand(Object.FindObjectsOfType<TideDial>(true).Length==0 && Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>(true).Length==0,"Unwanted weather or sit interactions");
                var guest=Object.FindObjectOfType<JejuPlayerRosterController>();
                Demand(guest && guest.profileNicknameLabel.text==Networking.LocalPlayer.displayName,"Guest book local entry");
                var pen=Object.FindObjectOfType<QvPen.UdonScript.QvPen_PenManager>();
                Demand(pen && GameObject.Find("Lounge video player"),"Pen and player");
                Demand(Networking.LocalPlayer.GetJumpImpulse()>3.5f,"Jump disabled");
                behaviour.SendCustomEvent("CycleWeatherMode");behaviour.SendCustomEvent("CycleWeatherMode");
                startSea=sea.localPosition;started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,2);return;
            }
            if(step==2){
                if(EditorApplication.timeSinceStartup-started<9)return;
                Demand((int)behaviour.GetProgramVariable("weatherOverride")==2 && wx.skyboxMaterial.GetFloat("_NightWeight")>.99f && wx.fleetSea.GetVector("_CoastSun").w<.001f,"Weather override and fixed night");
                Demand(Vector3.Distance(startSea,sea.localPosition)>.03f,"Sea motion");

                float drops=(float)behaviour.GetProgramVariable("_smoothRain");
                float cover=(float)behaviour.GetProgramVariable("cabinCover");
                float water=(float)behaviour.GetProgramVariable("_surfaceWetness");
                float snow=(float)behaviour.GetProgramVariable("_smoothSnow");
                float scale=(float)behaviour.GetProgramVariable("_rainVolumeScale");
                float seaScale=(float)behaviour.GetProgramVariable("_natureVolumeScale");
                float level=wx.rainAudio.volume, surf=wx.oceanWavesAudio.volume;
                string sample=$" drops={drops} wetness={water} snow={snow} cover={cover} scale={scale}/{seaScale} rain={level} surf={surf} particles={wx.rainParticles.particleCount}";
                if(testedFrames==0)Debug.Log("CABIN_MIX"+sample);
                float runoff=water*Mathf.Clamp01(1f-snow*1.15f)*.20f;
                float gain=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.015f,.92f,drops+runoff));
                float reference=.126f*.716f*gain*scale*(1f-.66f*cover);
                Demand(drops>.04f && cover>.9f && wx.rainParticles.particleCount>0 && wx.rainAudio.isPlaying && wx.oceanWavesAudio.isPlaying,"Missing rain or surf"+sample);
                Demand(level>.00005f && level<.034f && Mathf.Abs(level-reference)<.0001f && surf>.024f && surf<.09f,"Cabin attenuation"+sample+" expected="+reference);
                int dry=IndoorParticles(wx.rainParticles), count=wx.rainParticles.particleCount;
                maxDry=Mathf.Max(dry,maxDry);if(++testedFrames<24)return;
                Demand(maxDry==0,"Rain was found in the cabin "+maxDry);
                Debug.Log("TIDE_CLIENTSIM_OK cabin spawn, fixed night and automatic weather, relative swell, sea and rain audio, rain particles="+count+", indoor rain="+maxDry+" across both storeys over "+testedFrames+" frames.");
                CabinLamps(true);
                var hatch=Object.FindObjectsOfType<TideSlider>().First(q=>q.name=="Door latch");
                var slider=UdonSharpEditorUtility.GetBackingUdonBehaviour(hatch);bool was=(bool)slider.GetProgramVariable("opened");slider.Interact();Demand(was!=(bool)slider.GetProgramVariable("opened"),"Slider interaction");
                var ladder=Object.FindObjectsOfType<TideDive>().Single(x=>x.name=="바닷속으로");
                UdonSharpEditorUtility.GetBackingUdonBehaviour(ladder).Interact();started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,3);return;
            }
            if(step==3 && EditorApplication.timeSinceStartup-started>1){
                Demand(Networking.LocalPlayer.GetPosition().y < -3.4f && Networking.LocalPlayer.GetPosition().y > -6,"Seabed landing "+Networking.LocalPlayer.GetPosition());
                Demand(RenderSettings.fog && Mathf.Abs(RenderSettings.fogDensity-.026f)<.002f,"Submerged atmosphere");
                var ladder=Object.FindObjectsOfType<TideDive>().Single(x=>x.name=="데크로");UdonSharpEditorUtility.GetBackingUdonBehaviour(ladder).Interact();
                started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,4);return;
            }
            if(step==4 && EditorApplication.timeSinceStartup-started>1){
                Demand(Networking.LocalPlayer.GetPosition().y>.55f && !RenderSettings.fog,"Deck return");
                Debug.Log("TIDE_DIVE_AND_RETURN_OK");
                behaviour.SendCustomEvent("CycleWeatherMode");
                testedFrames=0;maxDry=0;started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,5);return;
            }
            if(step==5 && EditorApplication.timeSinceStartup-started>12){
                Demand(wx.snowParticles.particleCount>0 && (int)behaviour.GetProgramVariable("weatherOverride")==3,"Snow weather");
                maxDry=Mathf.Max(maxDry,IndoorParticles(wx.snowParticles));if(++testedFrames<24)return;
                Demand(maxDry==0,"Snow in occupied room");
                Debug.Log("TIDE_SNOW_ROOM_OK exterior snow="+wx.snowParticles.particleCount+" indoor snow="+maxDry);
                Demand(wx.nightFleetBoats.All(b=>!b.gameObject.activeSelf),"Snow fishing fleet");
                Demand(motion.sky.GetFloat("_MarinePhase")>0, "Shared marine clock");
                Networking.LocalPlayer.TeleportTo(new Vector3(.18f,.75f,-6.51f),Quaternion.identity);
                started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,6);return;
            }
            if(step>=6 && EditorApplication.timeSinceStartup-started>1.0){
                var mirrors=Object.FindObjectOfType<TideLocalViews>();
                var player=Networking.LocalPlayer;
                var lounge=mirrors.loungeMirror.GetComponentInParent<JejuMirrorController>(true);
                var reef=mirrors.reefMirror.GetComponentInParent<JejuMirrorController>(true);
                if(step<14){
                    var current=step<10?lounge:reef;
                    var other=step<10?reef:lounge;
                    int modeStep=(step-6)%4;
                    float opacity=step<10?.42f:.75f;
                    GameObject[] expected={current.mirrorCutout,current.mirrorLQ,current.mirrorCutout,null};
                    VerifyMode(current,expected[modeStep],other,modeStep==0?1f:opacity);
                    if(modeStep==0){
                        VerifyControlTargets(current);
                        current.opacitySlider.value=opacity;
                        Demand(current.opacityReadout.text.Contains(Mathf.RoundToInt(opacity*100)+"%"),"Slider readout");
                        SelectMode(current,"SetMirrorLQ");
                    }else if(modeStep==1) SelectMode(current,"SetMirrorCutout");
                    else if(modeStep==2) SelectMode(current,"SetMirrorOff");
                    else if(step==9) player.TeleportTo(new Vector3(10.1f,-4.23f,-3.22f),Quaternion.identity);
                    else player.TeleportTo(new Vector3(.18f,.75f,-6.51f),Quaternion.identity);
                }else if(step==14){
                    VerifyMode(lounge,null,reef,.42f);
                    SelectMode(lounge,"SetMirrorHQ");
                }else if(step==15){
                    VerifyMode(lounge,lounge.mirrorHQ,reef,.42f);
                    Demand(Mathf.Abs(reef.opacitySlider.value-.75f)<.01f,"Independent reef setting");
                    player.TeleportTo(new Vector3(24.70f,-4.0f,-3.75f),Quaternion.identity);
                }else if(step==16){
                    lastWalkPosition=player.GetPosition();
                    Demand(lastWalkPosition.x>24f && player.IsPlayerGrounded(),"East arch landing "+lastWalkPosition);
                    player.TeleportTo(new Vector3(4f,-3.72f,20.4f),Quaternion.identity);
                }else if(step==17){
                    Demand(Vector3.Distance(player.GetPosition(),lastWalkPosition)<.65f,"North rim return to last safe footing "+player.GetPosition());
                    player.TeleportTo(new Vector3(34f,-7.3f,0f),Quaternion.identity);
                }else{
                    Demand(Vector3.Distance(player.GetPosition(),mirrors.reefLanding.position)<.65f,"Dive boundary recovery "+player.GetPosition());
                    VerifyMode(lounge,null,reef,.42f);
                    Debug.Log("TIDE_LOCAL_VIEWS_OK both panels, four modes, slider events, five pointer targets each, independent settings, nearest renderer and boundary return");
                    SessionState.SetInt(Key,0);EditorApplication.ExitPlaymode();EditorApplication.Exit(0);return;
                }
                started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,step+1);
            }
        }catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key,0);EditorApplication.Exit(1);}
    }
}
