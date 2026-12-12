using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideLocalViews : UdonSharpBehaviour
{
    public GameObject loungeMirror;
    public GameObject reefMirror;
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
        if (switchClick!=null) switchClick.transform.position=point;

        if (number>=0 && number<8) { SwitchLamp(number); return; }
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
        if(cabinLamps != null)
            for(int n=0; n<cabinLamps.Length; n++)
                if(cabinLamps[n] != null) ShowLamp(n, cabinLamps[n].gameObject.activeSelf);
        ApplyAudio();
        _CheckPosition();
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
            readout.text=(isMusic ? "음악 " : "효과음 ")+(isMusic && cinema && musicOn ? "대기" : lit ? "켬" : "끔");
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
    public void ToggleTeaLight()     { SwitchLamp(0); }
    public void ToggleShelfLight()   { SwitchLamp(1); }
    public void TogglePortLight()    { SwitchLamp(2); }
    public void ToggleRightLight()   { SwitchLamp(3); }
    public void ToggleBedLight()     { SwitchLamp(4); }
    public void ToggleWashLight()    { SwitchLamp(5); }
    public void ToggleStairLight()   { SwitchLamp(6); }
    public void ToggleLandingLight() { SwitchLamp(7); }

    private void SwitchLamp(int index)
    {
        if(cabinLamps == null || cabinLamps.Length <= index || cabinLamps[index] == null) return;
        // Weather drives Light.enabled and intensity. Give the local switch
        // independent control of the lamp object so weather cannot reset it.
        GameObject lamp = cabinLamps[index].gameObject;
        bool on = !lamp.activeSelf;
        if(switchClick!=null && !switchClick.mute)switchClick.Play();
        lamp.SetActive(on);
        ShowLamp(index,on);
    }

    private void ShowLamp(int index, bool lit)
    {
        if(cabinDiffusers != null && cabinDiffusers.Length > index && cabinDiffusers[index] != null)
            cabinDiffusers[index].SetColor("_EmissionColor", lit ? new Color(.50f,.276f,.095f,1) : Color.black);
        Seat(index,lit,0);
        if(cabinState == null) return;
        for(int n = index; n < cabinState.Length; n += 8)
        {
            if(cabinState[n] == null) continue;
            cabinState[n].text = lit ? "켬" : "끔";
            cabinState[n].color = lit ? new Color(1,.806f,.45f) : new Color(.73f,.81f,.84f);
        }
    }

    public void _CheckPosition()
    {
        VRCPlayerApi player = Networking.LocalPlayer;
        if (Utilities.IsValid(player))
        {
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
