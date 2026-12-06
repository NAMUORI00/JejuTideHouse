using UnityEngine;
using UdonSharpEditor;
using JejuCozyLoft;
using System.Linq;

public static partial class TideHouse
{
    static void InstallCabinShelter(JejuTimeWeatherController wx)
    {
        // Glaze only the open stairwell. The terrace remains open outside its slider.
        Window("Stair outer glazing",V(-3.37f,Upper,.85f),90,5.72f,2.39f,4,.09f);
        Window("Stair forward glazing",V(-2.42f,Upper,-2.01f),0,1.90f,2.39f,1,.09f);
        Window("Stair terrace glazing",V(-1.47f,Upper,-.485f),-90,3.05f,2.39f,2,.09f);
        Window("Stair aft glazing",V(-2.42f,Upper,3.72f),180,1.90f,2.39f,1,.09f);
        Slab(rafters,"Stair roof glazing",-3.46f,-1.50f,-2.09f,3.79f,Upper+2.42f,.052f,glass);
        foreach(float x in new[]{-3.41f,-1.48f})
            Box(rafters,"Stair roof flashing",V(x,Upper+2.42f,.85f),V(.10f,.094f,5.88f),charcoal);
        foreach(float z in new[]{-2.04f,-.59f,.86f,2.31f,3.75f})
            Box(rafters,"Stair glazing cap",V(-2.45f,Upper+2.42f,z),V(1.96f,.074f,.056f),charcoal);
        var stair=Bound(systems,"Dry stair landing",V(-2.405f,Upper+1.18f,.855f),V(1.95f,2.52f,5.83f));
        stair.isTrigger=true;stair.gameObject.layer=2;
        var rooms=new[]{systems.Find("Dry cabin volume").GetComponent<BoxCollider>(),systems.Find("Dry observation room").GetComponent<BoxCollider>(),systems.Find("Dry upper room").GetComponent<BoxCollider>(),stair};
        // A small overlap at wall joints stops fast wind-driven particles leaking between volumes.
        rooms[0].transform.position=V(0,2.02f,1.00f);rooms[0].size=V(6.68f,2.86f,7.45f);
        rooms[1].transform.position=V(0,2.02f,-5.16f);rooms[1].size=V(11.55f,2.86f,5.10f);
        rooms[2].transform.position=V(.915f,4.68f,2.845f);rooms[2].size=V(4.86f,2.55f,3.73f);
        foreach(var ps in new[]{wx.rainParticles,wx.snowParticles,wx.driftSnow}){
            if(!ps)continue;
            var trigger=ps.trigger;trigger.enabled=true;
            trigger.inside=ParticleSystemOverlapAction.Kill;trigger.enter=ParticleSystemOverlapAction.Kill;
            for(int i=0;i<rooms.Length;i++)trigger.SetCollider(i,rooms[i]);
        }
        wx.cabinRooms=rooms;
        wx.exteriorSliders=cabin.GetComponentsInChildren<TideSlider>().Where(s=>s.leaf.parent.name=="Sliding veranda entry" || s.leaf.parent.name=="Terrace slider").ToArray();
        foreach(var door in wx.exteriorSliders){
            door.opened=false;door.leaf.localPosition=door.shut;UdonSharpEditorUtility.CopyProxyToUdon(door);
        }
    }
}