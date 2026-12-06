using UdonSharp;
using UnityEngine;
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

    private void Start()
    {
        _CheckPosition();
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
