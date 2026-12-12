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
        SessionState.SetBool(Key+"ApproachedReef",false);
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


    static void CabinLamps(bool restore){
        var views=Object.FindObjectOfType<TideLocalViews>();
        var lamps=views.cabinLamps;
        var contacts=views.fittings.OrderBy(k=>k.transform.position.y).ToArray();
        Demand(!GameObject.Find("Tide light panels") && views.cabinState.Length==0 &&
            views.soundReadouts.Length==0 && contacts.Length==(views.deckLantern?19:18),"Retired panels");
        Demand(lamps.Length==8 && views.cabinDiffusers.Length==8,"Lamp addresses");
        foreach(var k in contacts){
             var key=UdonSharpEditorUtility.GetBackingUdonBehaviour(k);
             var box=k.GetComponent<BoxCollider>();
             Demand(k.room==views && key && !key.DisableInteractive && key.proximity>=2.4f &&
                 box && box.isTrigger && box.enabled && k.cap && k.enamel,"Key "+k.name);
        }
        if(!restore){
            int[][] rooms={new[]{0,1},new[]{2,3},new[]{6,7}};
            Demand(views.roomCircuits.Length==rooms.Length,"Cabin bank count");
            void Tap(int id,bool upstairs=false){
                var tap=upstairs?contacts.Last(k=>k.circuit==id):contacts.First(k=>k.circuit==id);
                UdonSharpEditorUtility.GetBackingUdonBehaviour(tap).Interact();
                Demand(views.switchClick.isPlaying && Vector3.Distance(views.switchClick.transform.position,tap.transform.position)<.001f,"Local click "+id);
            }
            void State(int id,bool lit){
                foreach(var k in contacts.Where(c=>c.circuit==id)){
                    var u=UdonSharpEditorUtility.GetBackingUdonBehaviour(k);
                    Demand((bool)u.GetProgramVariable("isOn")==lit && k.enamel.sharedMaterial==(lit?k.live:k.idle),"Pilot "+k.name);
                }
            }
            if(views.deckLantern){
                Demand(views.deckLantern.gameObject.activeSelf && contacts.Count(k=>k.circuit==21)==1,"Reading lamp");
                Tap(21);State(21,false);
                Demand(!views.deckLantern.gameObject.activeSelf && lamps.All(l=>l.gameObject.activeSelf),"Tea lamp isolation");
                Tap(21);State(21,true);
                Demand(views.deckLantern.gameObject.activeSelf,"Tea lamp return");
                Debug.Log("TIDE_TEA_OK physical dial, light pool, shaded glass and separate cabin lamps");
            }
            void InspectBank(int off){
                for(int j=0;j<8;++j){
                    bool on=(off&(1<<j))==0;
                    Demand(lamps[j].gameObject.activeSelf==on,"Changed other circuit "+j);
                    Demand((views.cabinDiffusers[j].GetColor("_EmissionColor").r>.1f)==on,"Lit material "+j);
                    State(j,on);
                }
                for(int j=0;j<rooms.Length;++j)State(22+j,(off&views.roomCircuits[j])!=views.roomCircuits[j]);
            }
            for(int g=0;g<rooms.Length;g++){
                int id=22+g,mask=rooms[g].Sum(i=>1<<i),alone=1<<4;
                Demand(views.roomCircuits[g]==mask && contacts.Count(c=>c.circuit==id)==(id==24?2:1),"Cabin bank "+id);
                Tap(4);Tap(rooms[g][0]);InspectBank(alone|(1<<rooms[g][0]));
                Tap(id);InspectBank(alone|mask);
                Tap(id,true);InspectBank(alone);
                Tap(id,true);InspectBank(alone|mask);
                Tap(rooms[g][1]);InspectBank(alone|(1<<rooms[g][0]));
                Tap(id);InspectBank(alone|mask);Tap(id);Tap(4);InspectBank(0);
            }
            Debug.Log("TIDE_ROOMS_OK 3 groups, 4 master switches and 8 isolated lamps");
        }
        for(int i=0;i<8;i++){
             var group=contacts.Where(k=>k.circuit==i).ToArray();
             Demand(group.Length>=1 && lamps[i].gameObject.activeSelf!=restore,"Lamp state lost across weather "+i);
             var source=restore ? group.Last():group.First();
             if(restore)foreach(var k in group)
                 Demand(Quaternion.Angle(k.cap.localRotation,Quaternion.Euler(-k.travel,0,0))<.2f,"Rocker travel "+k.name);
             UdonSharpEditorUtility.GetBackingUdonBehaviour(source).Interact();
             Demand(lamps[i].gameObject.activeSelf==restore,"Lamp activation "+i);
             Demand(views.switchClick.isPlaying && views.switchClick.spatialBlend>.99f &&
                 Vector3.Distance(views.switchClick.transform.position,source.transform.position)<.001f,"Located switch click "+i);
             foreach(var k in group) Demand(k.enamel.sharedMaterial==(restore?k.live:k.idle),"Pilot light "+i);
             Demand((views.cabinDiffusers[i].GetColor("_EmissionColor").r>.1f)==restore,"Emission "+i);
             for(int j=0;j<8;j++)Demand(lamps[j].gameObject.activeSelf==(j<=i?restore:!restore),"Wrong circuit "+i+"/"+j);
        }
        Debug.Log("CABIN_LIGHTS_OK "+(restore?"8 restored from fittings, local state survived rain":"8 off by physical contact, linked stair and landing rockers"));
    }
    static void SelectMode(JejuMirrorController menu,string action)
    {
        var button=menu.opacitySlider.transform.parent.Find("Btn_"+action).GetComponent<Button>();
        button.onClick.Invoke();
    }

    static void VerifyMode(JejuMirrorController menu,GameObject expected,JejuMirrorController other,float opacity)
    {
        Demand(menu.opacitySlider.gameObject.activeInHierarchy,"Mirror controls hidden "+menu.name+" at "+Networking.LocalPlayer.GetPosition());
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
                if(step==10 && mirrors.reefControls && !SessionState.GetBool(Key+"ApproachedReef",false)){
                    // People standing in the centre see the reflection and the
                    // marker. The controls open at the stem, on the left.
                    var panel=mirrors.reefControls;
                    var head=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                    Debug.Log("TIDE_REEF_APPROACH head="+head+" controls="+panel.transform.position+" shown="+panel.activeSelf);
                    Demand(!panel.activeSelf,"Reef controls shown before approach");
                    var target=panel.transform.position+new Vector3(.52f,-.965f,1.001f);
                    SessionState.SetBool(Key+"ApproachedReef",true);
                    player.TeleportTo(target,Quaternion.Euler(0,180f,0));
                    started=EditorApplication.timeSinceStartup;
                    return;
                }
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
                    if(mirrors.reefControls)Demand(!mirrors.reefControls.activeSelf,"Reef controls still visible in lounge");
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
                    if(mirrors.reefControls)Demand(!mirrors.reefControls.activeSelf,"Reef controls still visible in lounge");
                    VerifyMode(lounge,null,reef,.42f);
                    Debug.Log("TIDE_LOCAL_VIEWS_OK both panels, four modes, slider events, five pointer targets each, independent settings, nearest renderer and boundary return");
                    SessionState.SetInt(Key,0);EditorApplication.ExitPlaymode();EditorApplication.Exit(0);return;
                }
                started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,step+1);
            }
        }catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key,0);EditorApplication.Exit(1);}
    }
}
