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

    // No synced variables. Both panels address the same eight local switches.
    public Light[] cabinLamps;
    public Material[] cabinDiffusers;
    public Text[] cabinState;

    private void Start()
    {
        if(cabinLamps != null)
            for(int n=0; n<cabinLamps.Length; n++)
                if(cabinLamps[n] != null) ShowLamp(n, cabinLamps[n].gameObject.activeSelf);
        _CheckPosition();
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
        lamp.SetActive(on);
        ShowLamp(index,on);
    }

    private void ShowLamp(int index, bool lit)
    {
        if(cabinDiffusers != null && cabinDiffusers.Length > index && cabinDiffusers[index] != null)
            cabinDiffusers[index].SetColor("_EmissionColor", lit ? new Color(.50f,.276f,.095f,1) : Color.black);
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
