using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class TideSlider : UdonSharpBehaviour
{
    public Transform leaf;
    public AudioSource track;
    public AudioClip openSound, closingSound;
    public Vector3 shut, open;
    [UdonSynced] public bool opened;
    private void Start(){leaf.localPosition=opened?open:shut;}
    public override void Interact()
    {
        if(!Networking.IsOwner(gameObject))Networking.SetOwner(Networking.LocalPlayer,gameObject);
        opened=!opened;RequestSerialization();
        if(track!=null){
            track.Stop();
            var slide=opened?openSound:closingSound;
            if(slide!=null)track.PlayOneShot(slide,.672f);
        }
    }
    private void Update(){leaf.localPosition=Vector3.MoveTowards(leaf.localPosition,opened?open:shut,Time.deltaTime*1.5f);}
}
