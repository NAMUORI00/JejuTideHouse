using UdonSharp;
using VRC.Udon.Common;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideLocalViews : UdonSharpBehaviour
{
    public GameObject loungeMirror;
    public GameObject reefMirror;
    // A small marker remains on the stem. Only the local visitor near the
    // underwater mirror opens the panel. This does not switch their mirror mode.
    public GameObject reefControls;
    private void RefreshReefPanel(Vector3 head)
    {
        if(reefControls==null)return;
        Vector3 delta=head-reefControls.transform.position;
        delta.y*=.53f;
        float radius=reefControls.activeSelf ? 2.12f : 1.63f;
        bool shown=head.y<-.28f && delta.sqrMagnitude<radius*radius && delta.z>-.12f;
        if(reefControls.activeSelf!=shown)reefControls.SetActive(shown);
    }
    public Transform reefLanding;
    public float recoveryRadius;

    public const float DiveCenterX = 4f;
    public const float DiveAspect = .8f;
    private Vector3 lastSafeFoot;
    private bool hasSafeFoot;

    public override void OnPlayerJoined(VRCPlayerApi player)
    {
        if (player.isLocal) player.SetJumpImpulse(3.55f);
    }

    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (player.isLocal) player.SetJumpImpulse(3.55f);
    }


    [Header("Local switches and dials")]
    public HarbourSwitch[] fittings;

    public Light deckLantern;
    public Light portWork;
    public Light starWork;
    public Material serviceEnamel;
    private void SetServiceLight(int id,bool lit)
    {
        Light lamp=id==23 ? portWork : starWork;
        if(lamp==null)return;
        lamp.gameObject.SetActive(lit);
        if(serviceEnamel!=null) serviceEnamel.SetFloat(id==23 ? "_PortWork" : "_StarWork",lit ? 1f : 0f);
        Seat(id,lit,0);
    }
    public Material roofGlass;
    public Material lowLights;
    public Color lowColour;
    private bool shaded;
    private float tint;
    private bool adjusting;

    // All indoor plates use a single visitor-local circuit, including the
    // hidden pool of light, visible glass and pilot marks on both floors.
    private void SetHouse(bool on)
    {
        if(cabinLamps==null)return;
        for(int i=0;i<cabinLamps.Length;i++)
        {
            if(cabinLamps[i]!=null) cabinLamps[i].gameObject.SetActive(on);
            ShowLamp(i,on);
        }
        if(lowLights!=null) lowLights.SetColor("_EmissionColor",on?lowColour:Color.black);
        Seat(22,on,0);
    }

    private void ToggleHouse()
    {
        if(cabinLamps==null || cabinLamps.Length==0 || cabinLamps[0]==null)return;
        if(switchClick!=null && !switchClick.mute)switchClick.Play();
        SetHouse(!cabinLamps[0].gameObject.activeSelf);
    }

    private void RoofKey()
    {
        if(roofGlass==null)return;
        shaded=!shaded;
        Seat(20,shaded,0);
        if(switchClick!=null && !switchClick.mute)switchClick.Play();
        if(!adjusting)
        {
            adjusting=true;
            _ChangeSkylight();
        }
    }

    // The same coating is used on both lounge panes and above the stair.
    // Reverse in place on a second press. Do no work once the glass settles.
    public void _ChangeSkylight()
    {
        if(!adjusting || roofGlass==null)return;
        float target=shaded ? 1f : 0f;
        tint=Mathf.MoveTowards(tint,target,Time.unscaledDeltaTime*.84f);
        roofGlass.SetFloat("_Shade",tint*tint*(3f-2f*tint));
        if(tint==target){adjusting=false;return;}
        SendCustomEventDelayedFrames(nameof(_ChangeSkylight),1);
    }

    // A deliberate squeeze beside the face works on a VR controller.
    // No passive touch, hand polling, extra pickup, or distant grab.
    private float lastGrip=-1f, lastPoint=-1f;
    private bool byHand;
    private HarbourSwitch NearKey(Vector3 point,Vector3 eye,bool fingertip)
    {
        if (fittings==null) return null;
        float best=100f;
        HarbourSwitch result=null;
        for (int j=0;j<fittings.Length;j++){
            HarbourSwitch key=fittings[j];
            if (key==null) continue;
            Transform frame=key.transform;
            Vector3 face=frame.position;
            if ((point-face).sqrMagnitude>.029f || Vector3.Dot(eye-face,frame.forward)<.008f) continue;
            Vector3 p=frame.InverseTransformPoint(point);
            float depth=p.z-(key.rotary?.029f:.009f)*key.cap.localScale.x;
            if (depth<-.014f || depth>(fingertip?.042f:.106f)) continue;
            float reach=Mathf.Clamp((key.rotary?.038f:.043f)*key.cap.localScale.x,.024f,.045f);
            float v=p.x*p.x+p.y*p.y*(key.rotary ? 1f:.78f);
            if (v>reach*reach) continue;
            float cost=v+depth*depth*.25f;
            if (cost>=best || !key.GetComponent<BoxCollider>().enabled) continue;
            best=cost; result=key;
        }
        return result;
    }
    public override void InputGrab(bool pressed, UdonInputEventArgs args)
    {
        if (!pressed || Time.unscaledTime-lastPoint<.16f || Time.unscaledTime-lastGrip<.16f) return;
        VRCPlayerApi me=Networking.LocalPlayer;
        if (!Utilities.IsValid(me) || !me.IsUserInVR()) return;
        bool left=args.handType==HandType.LEFT;
        if (Utilities.IsValid(me.GetPickupInHand(left?VRC_Pickup.PickupHand.Left:VRC_Pickup.PickupHand.Right))) return;
        Vector3 hand=me.GetTrackingData(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand).position;
        Vector3 eye=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 tip=me.GetBonePosition(left?HumanBodyBones.LeftIndexDistal:HumanBodyBones.RightIndexDistal);
        HarbourSwitch hit=null;
        if(tip!=Vector3.zero && (tip-hand).sqrMagnitude<.0484f)
            hit=NearKey(tip,eye,true);
        if (hit==null) hit=NearKey(hand,eye,false);
        if (hit==null) return;
        lastGrip=Time.unscaledTime;
        byHand=true;
        hit.Interact();
        byHand=false;
    }

    private void Seat(int circuit, bool lit, int step)
    {
        if (fittings == null) return;
        for (int i=0; i<fittings.Length; ++i)
        {
            HarbourSwitch f=fittings[i];
            if (f!=null && f.circuit==circuit) f.SetPosition(lit,step);
        }
    }

    public void TurnFitting(int number, Vector3 point)
    {
        if (!byHand && Time.unscaledTime-lastGrip<.16f) return;
        lastPoint=Time.unscaledTime;
        if (switchClick!=null) switchClick.transform.position=point;
        if (number==21 && deckLantern!=null)
        {
            bool on=!deckLantern.gameObject.activeSelf;
            deckLantern.gameObject.SetActive(on);
            Seat(21,on,0);
            if (switchClick!=null && !switchClick.mute) switchClick.Play();
            return;
        }
        if (number==20) { RoofKey(); return; }
        if (number==23 || number==24)
        {
            Light work=number==23 ? portWork : starWork;
            if(work==null)return;
            SetServiceLight(number,!work.gameObject.activeSelf);
            if(switchClick!=null && !switchClick.mute)switchClick.Play();
            return;
        }
        if (number>=22) { ToggleHouse(); return; }

        if (number>=0 && number<8) { ToggleHouse(); return; }
        if (number==17) ToggleCabinMusic();
        else if (number==18) ToggleCabinEffects();
        else return;
        if (switchClick!=null && !switchClick.mute) switchClick.Play();
    }

    // The same local lamp can have keys on more than one floor.
    public Light[] cabinLamps;
    public Material[] cabinDiffusers;
    public Text[] cabinState;

    private void Start()
    {
        ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
        SetHouse(true);
        Seat(20,false,0);
        if(roofGlass!=null)roofGlass.SetFloat("_Shade",0f);
        if (deckLantern!=null) Seat(21,deckLantern.gameObject.activeSelf,0);
        if(portWork!=null)SetServiceLight(23,portWork.gameObject.activeSelf);
        if(starWork!=null)SetServiceLight(24,starWork.gameObject.activeSelf);
        ApplyAudio();
        _CheckPosition();
    }

    // Korean when the player's VRChat display language is Korean, English otherwise.
    private bool ko;
    private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

    public override void OnLanguageChanged(string language)
    {
        ko = IsKorean(language);
        // Repaint for the current state: the house circuit follows lamp 0 (as in ToggleHouse).
        if(cabinLamps!=null && cabinLamps.Length>0 && cabinLamps[0]!=null) SetHouse(cabinLamps[0].gameObject.activeSelf);
        ApplyAudio();
    }

    public AudioSource cabinMusic, switchClick;
    public AudioSource[] worldEffects;
    public Text[] soundReadouts;
    public Yamadev.YamaStream.Controller videoPlayer;
    public JejuCozyLoft.JejuTimeWeatherController environment;
    private bool musicOn=true,effectsOn=true,cinema;
    private float lastMix,nextMix,level;
    public void ToggleCabinMusic()
    {
        musicOn=!musicOn;
        ApplyAudio();
    }
    public void ToggleCabinEffects()
    {
        effectsOn=!effectsOn;
        ApplyAudio();
    }
    private void ApplyAudio()
    {
        if(worldEffects!=null)
            for(int i=0;i<worldEffects.Length;i++)if(worldEffects[i]!=null)worldEffects[i].mute=!effectsOn;
        if(cabinMusic!=null){
            cabinMusic.mute=!musicOn || cinema;
            if(cabinMusic.mute){level=0;cabinMusic.volume=0;}
        }
        Seat(17,musicOn,0);
        Seat(18,effectsOn,0);
        if(soundReadouts==null) return;
        for(int i=0;i<soundReadouts.Length;i++){
            var readout=soundReadouts[i];if(readout==null)continue;
            bool isMusic=i%2==0;
            bool lit=(isMusic ? musicOn && !cinema : effectsOn);
            readout.text=(isMusic ? (ko ? "음악 " : "Music ") : (ko ? "효과음 " : "Effects "))+(isMusic && cinema && musicOn ? (ko ? "대기" : "paused") : lit ? (ko ? "켬" : "on") : (ko ? "끔" : "off"));
            readout.color=lit ? new Color(1,.806f,.45f) : new Color(.73f,.81f,.84f);
        }
    }
    private void Update()
    {
        float now=Time.unscaledTime;
        if(cabinMusic==null || now<nextMix)return;
        float dt=Mathf.Clamp(now-lastMix,.004f,.175f);
        nextMix=now+.039f;lastMix=now;
        bool ready=videoPlayer!=null && videoPlayer.VideoPlayerHandle!=null;
        bool silent=ready && (videoPlayer.IsLoading || (videoPlayer.IsPlaying && !videoPlayer.Paused && !videoPlayer.Stopped));
        if(cinema!=silent){cinema=silent;ApplyAudio();}
        float target=cabinMusic.mute?0f:.059f;
        if(environment!=null)target*=environment.musicSpace;
        level=Mathf.Lerp(level,target,1f-Mathf.Exp(-dt*(target>level?1.09f:2.65f)));
        if(Mathf.Abs(level-target)<.0003f)level=target;
        cabinMusic.volume=level;
    }
    public void ToggleTeaLight()     { ToggleHouse(); }
    public void ToggleShelfLight()   { ToggleHouse(); }
    public void TogglePortLight()    { ToggleHouse(); }
    public void ToggleRightLight()   { ToggleHouse(); }
    public void ToggleBedLight()     { ToggleHouse(); }
    public void ToggleWashLight()    { ToggleHouse(); }
    public void ToggleStairLight()   { ToggleHouse(); }
    public void ToggleLandingLight() { ToggleHouse(); }

    private void ShowLamp(int index, bool lit)
    {
        if(cabinDiffusers != null && cabinDiffusers.Length > index && cabinDiffusers[index] != null)
            cabinDiffusers[index].SetColor("_EmissionColor", lit ? new Color(.50f,.276f,.095f,1) : Color.black);
        if(cabinState == null) return;
        for(int n = index; n < cabinState.Length; n += 8)
        {
            if(cabinState[n] == null) continue;
            cabinState[n].text = lit ? (ko ? "켬" : "On") : (ko ? "끔" : "Off");
            cabinState[n].color = lit ? new Color(1,.806f,.45f) : new Color(.73f,.81f,.84f);
        }
    }

    public void _CheckPosition()
    {
        VRCPlayerApi player = Networking.LocalPlayer;
        if (Utilities.IsValid(player))
        {
            RefreshReefPanel(player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position);
            Vector3 feet = player.GetPosition();
            float east = feet.x - DiveCenterX;
            float north = feet.z / DiveAspect;
            float radiusSquared = east * east + north * north;
            float inner = recoveryRadius - 2.25f;
            if (feet.y < -.65f && feet.y > -6f && radiusSquared < inner * inner && player.IsPlayerGrounded())
            {
                lastSafeFoot = feet;
                hasSafeFoot = true;
            }
            if (feet.y < 0.65f && (radiusSquared > recoveryRadius * recoveryRadius || feet.y < -6.6f))
            {
                player.SetVelocity(Vector3.zero);
                if (hasSafeFoot && feet.y >= -6.6f)
                    player.TeleportTo(lastSafeFoot + Vector3.up * .06f, player.GetRotation());
                else
                    player.TeleportTo(reefLanding.position, reefLanding.rotation);
            }
        }
        SendCustomEventDelayedSeconds(nameof(_CheckPosition), 0.3f);
    }
}
