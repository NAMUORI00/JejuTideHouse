using System.Linq;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEngine;
using VRC.Udon;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    // A single physical collider on the moving sash handles both faces. The
    // leading stile stays in the opening so the same door can always be closed.
    static void FitClickLeaf(TideSlider door, float width, float height, int direction, bool solidPanel)
    {
        var sash = door.leaf;
        var track = sash.parent;
        var latch = door.transform;
        var oldPlate = latch.Find("Jamb escutcheon");
        if (oldPlate) Object.DestroyImmediate(oldPlate.gameObject);
        foreach (var grip in sash.Cast<Transform>().Where(t => t.name == "Grip").ToArray())
            Object.DestroyImmediate(grip.gameObject);
        var oldCollider = sash.Find("Panel").GetComponent<Collider>();
        if (oldCollider) Object.DestroyImmediate(oldCollider);

        latch.SetParent(sash, false);
        latch.localPosition = Vector3.zero;
        var surface = latch.GetComponent<BoxCollider>();
        if (!surface) surface = latch.gameObject.AddComponent<BoxCollider>();
        surface.center = V(0, height * .5f, 0);
        surface.size = V(width - .012f, height - .018f, .082f);

        const float runnerZ = -.177f;
        const float exposedStile = .17f;
        var head = track.Find("Top track");
        head.localPosition = V(head.localPosition.x, height, runnerZ);
        track.Find("Flush guide").localPosition = V(0,.009f,runnerZ);
        Box(track, "Oak head casing", V(0,height,.005f), V(width+.086f,.113f,.283f),oak);
        Box(track, "Rebated closing jamb", V(-direction*(width*.5f+.021f),height*.5f,-.070f),
            V(.055f,height,.259f),oak);
        Box(track, "Jamb gasket", V(-direction*(width*.5f-.003f),height*.5f,runnerZ),
            V(.011f,height-.035f,.068f),charcoal);
        float pullX = -direction * (width * .5f - .079f);
        Box(sash,"Oak leading stile",V(pullX,height*.5f,0),V(.119f,height-.021f,.086f),oak);
        if (!solidPanel)
        {
            Box(sash,"Oak kick rail",V(0,.154f,0),V(width-.057f,.207f,.067f),oak);
            Box(sash,"Oak waist rail",V(0,.874f,0),V(width-.057f,.071f,.065f),oak);
        }
        foreach (int side in new[]{-1,1})
        {
            Box(sash,"Pull escutcheon",V(pullX,1.07f,side*.049f),V(.048f,.294f,.015f),brass);
            foreach(float y in new[]{.957f,1.183f})
                Rod(sash,"Pull return",V(pullX,y,side*.054f),V(pullX,y,side*.095f),.011f,brass);
            Rod(sash,"Two-sided pull",V(pullX,.952f,side*.095f),V(pullX,1.188f,side*.095f),.014f,brass);
        }
        door.shut = V(0,0,runnerZ);
        door.open = door.shut + Vector3.right * direction * (width - exposedStile);
        door.opened = false;
        sash.localPosition = door.shut;
        UdonSharpEditorUtility.CopyProxyToUdon(door);
        var udon = latch.GetComponent<UdonBehaviour>();
        udon.InteractionText = "문 여닫기";
        udon.proximity = 1.7f;
    }

    static void FitExteriorDoors(JejuTimeWeatherController weather)
    {
        if (!cabin.Find("Aft balcony door"))
        {
            // Retain half the landing window, its wood lining, and its wall light.
            // The other half becomes a flush passage onto the guard-railed aft deck.
            foreach (var bay in new[]{cabin.Find("Stair aft glazing"),
                         rafters.Find("Stair lantern joinery/Stair aft glazing inside")})
            {
                bay.position = V(-2.895f,Upper,3.72f);
                bay.localScale = V(.5f,1,1);
            }
            var landingLight = weather.interiorLights.Single(light=>light.name=="Landing wall light");
            var sconce = rafters.Find("Stair lantern joinery").Cast<Transform>()
                .Where(t=>t.name=="Shielded opal sconce").OrderBy(t=>(t.position-landingLight.transform.position).sqrMagnitude).First();
            var shift = Vector3.right * (-3.025f - sconce.position.x);
            sconce.position += shift;
            landingLight.transform.position += shift;
            Slide("Aft balcony door",V(-1.945f,Upper,3.72f),180,.95f,2.34f,false,1);
        }
        var doors = cabin.GetComponentsInChildren<TideSlider>();
        foreach(var door in doors)
        {
            if (door.transform.parent == door.leaf) continue;
            var panel = door.leaf.Find("Panel");
            FitClickLeaf(door,panel.localScale.x+.03f,panel.localScale.y+.06f,
                door.open.x>0 ? 1 : -1,door.leaf.parent.name=="Washroom pocket door");
        }
        weather.exteriorSliders = doors.Where(d=>d.leaf.parent.name!="Washroom pocket door").ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(weather);
    }
}
