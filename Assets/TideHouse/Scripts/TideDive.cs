using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideDive : UdonSharpBehaviour
{
    public Transform destination;
    public AudioSource transition;
    public AudioClip crossing;
    public override void Interact()
    {
        var player=Networking.LocalPlayer;
        if(Utilities.IsValid(player)&&destination){
            if(transition!=null && crossing!=null){transition.Stop();transition.PlayOneShot(crossing,.432f);}
            player.TeleportTo(destination.position,destination.rotation);
        }
    }
}
