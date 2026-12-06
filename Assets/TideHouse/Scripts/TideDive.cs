using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideDive : UdonSharpBehaviour
{
    public Transform destination;
    public override void Interact()
    {
        var player=Networking.LocalPlayer;
        if(Utilities.IsValid(player)&&destination)player.TeleportTo(destination.position,destination.rotation);
    }
}
