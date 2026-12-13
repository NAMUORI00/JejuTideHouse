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
        if (!Application.isBatchMode) throw new InvalidOperationException("Run TidePlayCheck in a batch editor");
        EditorSceneManager.OpenScene(TideHouse.ScenePath);SessionState.SetInt(Key,1);
        SessionState.SetBool(Key+"ApproachedReef",false);
        SessionState.SetFloat(Key+"Deadline",(float)EditorApplication.timeSinceStartup+185);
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


    static void CabinLamps(bool restore)
    {
        var views=Object.FindObjectOfType<TideLocalViews>();
        var lamps=views.cabinLamps;
        var contacts=views.fittings;
        var master=contacts.Where(k=>k.circuit==22).ToArray();
        Demand(master.Length==9 && lamps.Length==8 && views.cabinDiffusers.Length==8,"House bank");
        Demand(!GameObject.Find("Skylight shades") && views.roofGlass &&
            Object.FindObjectsOfType<MeshRenderer>().Count(q=>q.sharedMaterial==views.roofGlass)==3,"Roof glazing");
        Demand(!GameObject.Find("Tide light panels") && views.cabinState.Length==0 &&
            views.soundReadouts.Length==0 && contacts.All(k=>k.circuit>=17),"Retired panels");
        foreach(var k in contacts)
        {
            var key=UdonSharpEditorUtility.GetBackingUdonBehaviour(k);
            var box=k.GetComponent<BoxCollider>();
            Demand(k.room==views && key && !key.DisableInteractive && key.proximity>=2.4f &&
                box && box.isTrigger && box.enabled && k.cap && k.enamel,"Key "+k.name);
        }
        void Tap(HarbourSwitch key)
        {
            UdonSharpEditorUtility.GetBackingUdonBehaviour(key).Interact();
            Demand(Vector3.Distance(views.switchClick.transform.position,key.transform.position)<.001f,
                "Switch click origin "+key.name);
        }
        void CheckLights(bool on)
        {
            Demand(lamps.All(l=>l.gameObject.activeSelf==on),"Synchronized cabin lights");
            Demand(views.cabinDiffusers.All(m=>(m.GetColor("_EmissionColor").r>.1f)==on),"Diffuser light");
            Demand((views.lowLights.GetColor("_EmissionColor").r>.1f)==on,"Foot light");
            Demand(master.All(k=>k.enamel.sharedMaterial==(on?k.live:k.idle)),"House pilot lights");
        }
        CheckLights(!restore);
        var glass=contacts.Single(q=>q.circuit==20);
        if (restore)
        {
            Demand(views.roofGlass.GetFloat("_Shade")>.998f,"Glass did not settle in rain");
            foreach(var k in master)
                Demand(Quaternion.Angle(k.cap.localRotation,Quaternion.Euler(-k.travel,0,0))<.22f,"Cap travel");
        }
        else Demand(views.roofGlass.GetFloat("_Shade")<.002f,"Clear at entry");
        Tap(glass);
        CheckLights(!restore);
        Demand(views.portWork && views.starWork && views.serviceEnamel,"Missing service lighting");
        {
            foreach(int id in new[]{23,24})
            {
                var key=contacts.Single(k=>k.circuit==id);
                var press=key.transform;
                foreach(float y in new[]{1.09f,1.51f,2.34f})
                foreach(float shift in new[]{-.325f,0f,.33f})
                {
                    var start=press.position+press.forward*1.11f+press.right*shift;
                    start.y=y;
                    Demand(Physics.Raycast(start,(press.position-start).normalized,out var hit,2.15f,~0,QueryTriggerInteraction.Collide)&&hit.collider.gameObject==key.gameObject,"Deck rocker "+id+" from "+start+" touches "+hit.collider);
                }
                var prop=id==23?"_PortWork":"_StarWork";
                Tap(key);CheckLights(!restore);
                Demand(views.portWork.gameObject.activeSelf==(id!=23)&&views.starWork.gameObject.activeSelf==(id!=24),"work light isolation");
                Demand(views.serviceEnamel.GetFloat(prop)<.1f,"Work lamp shade ignored");
                Tap(key);CheckLights(!restore);
                Demand(views.portWork.gameObject.activeSelf&&views.starWork.gameObject.activeSelf&&views.serviceEnamel.GetFloat(prop)>.9f,"restore work lamps");
            }
            Debug.Log("WORK_KEYS_18 task lights local");
        }
        if(views.deckLantern)
        {
            var deck=contacts.Single(k=>k.circuit==21);
            Tap(deck);CheckLights(!restore);
            Demand(!views.deckLantern.gameObject.activeSelf,"Terrace lantern isolation");
            Tap(deck);
            Demand(views.deckLantern.gameObject.activeSelf,"Terrace lantern");
        }
        bool lit=!restore;
        foreach(var plate in master)
        {
            Tap(plate);lit=!lit;CheckLights(lit);
            if(views.deckLantern)Demand(views.deckLantern.gameObject.activeSelf,"Exterior light changed");
        }
        CheckLights(restore);
        Debug.Log("TIDE_ROOMS_OK nine local switches, eight lamps, footlights and independent deck, restoring="+restore);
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
                float runoff=water*Mathf.Clamp01(1f-snow*1.15f)*.16f;
                float gain=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.015f,.92f,drops+runoff));
                float reference=.086f*gain*scale*(1f-.716f*cover);
                Demand(drops>.04f && cover>.9f && wx.rainParticles.particleCount>0 && wx.rainAudio.isPlaying && wx.oceanWavesAudio.isPlaying,"Missing rain or surf"+sample);
                Demand(level>.00005f && level<.034f && Mathf.Abs(level-reference)<.0001f && surf>.012f && surf<.09f,"Cabin attenuation"+sample+" expected="+reference);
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
                }else if(step==18){
                    Demand(Vector3.Distance(player.GetPosition(),mirrors.reefLanding.position)<.65f,"Dive boundary recovery "+player.GetPosition());
                    if(mirrors.reefControls)Demand(!mirrors.reefControls.activeSelf,"Reef controls still visible in lounge");
                    VerifyMode(lounge,null,reef,.42f);
                    player.TeleportTo(new Vector3(4.24f,.80f,-3.83f),Quaternion.identity);
                }else{
                    var bed=GameObject.Find("Berth looking glass").GetComponent<JejuMirrorController>();
                    var deck=GameObject.Find("Terrace looking glass").GetComponent<JejuMirrorController>();
                    var panels=new[]{lounge,reef,bed,deck};
                    Demand(lounge.localReflectionSurfaces.Length==12 &&
                        panels.SelectMany(c=>c.adjustableViews).Count(s=>s.enabled&&s.gameObject.activeInHierarchy)<=1,"Duplicate local reflection");
                    bool onBed=step>=21 && step<=25,onDeck=step>=26 && step<=30;
                    Demand(bed.localMenu.activeSelf==onBed && deck.localMenu.activeSelf==onDeck,"Mirror zone "+step+" "+player.GetPosition());
                    if(step==19){
                        VerifyMode(lounge,lounge.mirrorHQ,reef,.42f);
                        player.TeleportTo(new Vector3(-4.31f,.84f,-4.64f),Quaternion.identity);
                    }else if(step==20){
                        VerifyMode(lounge,lounge.mirrorHQ,reef,.42f);
                        player.TeleportTo(new Vector3(1.83f,3.6f,2.01f),Quaternion.identity);
                    }else if(onBed||onDeck){
                        var current=onBed?bed:deck;
                        int action=onBed?step-21:step-26;
                        var expected=new[]{current.mirrorCutout,current.mirrorHQ,current.mirrorLQ,current.mirrorCutout,null};
                        VerifyMode(current,expected[action],onBed?deck:bed,action==0?1f:.66f);
                        if(action==0){
                            VerifyControlTargets(current);
                            current.opacitySlider.value=.66f;
                            SelectMode(current,"SetMirrorHQ");
                        }else if(action==1)SelectMode(current,"SetMirrorLQ");
                        else if(action==2)SelectMode(current,"SetMirrorCutout");
                        else if(action==3)SelectMode(current,"SetMirrorOff");
                        else player.TeleportTo(onBed?new Vector3(.975f,3.57f,-.31f):new Vector3(.26f,.83f,-3.37f),Quaternion.identity);
                    }else{
                        Demand(!panels.SelectMany(c=>c.adjustableViews).Any(s=>s.enabled&&s.gameObject.activeInHierarchy),"Unexpected mirror behind the seats");
                        Debug.Log("TIDE_LOCAL_VIEWS_OK four panels, front and both side rows, separate upper zones, four modes, slider events, five pointer targets each, independent settings, nearest renderer and boundary return");
                        SessionState.SetInt(Key,0);EditorApplication.ExitPlaymode();EditorApplication.Exit(0);return;
                    }
                }
                started=EditorApplication.timeSinceStartup;SessionState.SetInt(Key,step+1);
            }
        }catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key,0);EditorApplication.Exit(1);}
    }
}
