using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class TideCurtain : UdonSharpBehaviour
{
    public const byte Gathered = 0;
    public const byte Closed = 1;
    public const byte Privacy = 2;

    public Transform cloth;
    public AudioSource gliders;
    public float spreadWidth;
    public float stackWidth;
    public float privacyWidth;

    // Any panel can be pressed. Only the leading panel owns the synced position.
    public TideCurtain leader;
    public TideCurtain[] companions;
    [UdonSynced] public byte pose;
    private bool travelling;

    private void Start()
    {
        if (!Utilities.IsValid(leader)) PositionPanels(true);
    }

    public override void Interact()
    {
        TideCurtain controller = Utilities.IsValid(leader) ? leader : this;
        var runners=controller.gliders;
        if(runners!=null && !runners.isPlaying){
            runners.transform.position=cloth!=null?cloth.position:transform.position;
            runners.pitch=.97f+.013f*Mathf.Repeat(Mathf.Abs(runners.transform.position.x),4f);
            runners.Play();
        }
        if (Networking.IsOwner(controller.gameObject)) controller.ToggleDirection();
        else controller.SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ToggleDirection));
    }

    [NetworkCallable]
    public void ToggleDirection()
    {
        if (Utilities.IsValid(leader) || !Networking.IsOwner(gameObject)) return;
        pose = pose == Gathered ? Closed : Gathered;
        RequestSerialization();
        BeginTravel();
    }

    public override void OnDeserialization()
    {
        if (!Utilities.IsValid(leader)) BeginTravel();
    }

    private void BeginTravel()
    {
        if (travelling) return;
        travelling = true;
        AdvanceCurtain();
    }

    public void AdvanceCurtain()
    {
        if (!travelling) return;
        travelling = PositionPanels(false);
        if (travelling) SendCustomEventDelayedFrames(nameof(AdvanceCurtain), 1);
    }

    private bool PositionPanels(bool snap)
    {
        bool moving = PositionOne(this, snap);
        if (companions != null)
            foreach (var panel in companions)
                moving |= PositionOne(panel, snap);
        return moving;
    }

    private bool PositionOne(TideCurtain panel, bool snap)
    {
        float target = panel.stackWidth;
        if (pose == Closed) target = panel.spreadWidth;
        if (pose == Privacy) target = panel.privacyWidth;
        Vector3 scale = panel.cloth.localScale;
        float step = (panel.spreadWidth - panel.stackWidth) * Time.deltaTime / .85f;
        scale.x = snap ? target : Mathf.MoveTowards(scale.x, target, step);
        panel.cloth.localScale = scale;
        return scale.x != target;
    }
}
