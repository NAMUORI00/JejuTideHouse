using System.Linq;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEngine;

public static partial class TideHouse
{
    // The stair is an enclosed lantern over the deck. The door to the upper room
    // and the separate terrace slider remain the only breaks in its inner wall.
    static void FitCabinInterior(JejuTimeWeatherController weather)
    {
        if (rafters.Find("Stair lantern joinery")) return;
        var joinery = Group("Stair lantern joinery", rafters);
        var lightList = weather.interiorLights.ToList();
        var candle = new Color(1f, .74f, .47f);
        void Glow(string label, Vector3 p, float reach)
        {
            var lamp = Lamp(label, p, reach, candle);
            lamp.intensity = weather.interiorLights[0].intensity;
            lightList.Add(lamp);
        }

        // The jambs are on the inner face of the aluminium profiles, like the
        // timber lining of the cabin. The raised opaque section replaces glass.
        void LineBay(string name, float sill, float h = 2.39f)
        {
            var wall = cabin.Find(name);
            var boards = Group(name + " inside", joinery);
            boards.SetPositionAndRotation(wall.position, wall.rotation);
            float width = wall.Find("Header").localScale.x;
            // The window groups face into the stairwell in local +Z.
            var apron = wall.Find("Insulated apron");
            apron.localPosition = V(0, sill / 2, 0);
            apron.localScale = V(width, sill, .12f);
            var cap = wall.Find("Oiled sill");
            cap.localPosition = V(0, sill + .028f, .028f);
            cap.localScale = V(width, .056f, .207f);
            var pane = wall.Find("Insulated glazing");
            pane.localPosition = V(0, (sill+h)*.5f, 0);
            pane.localScale = V(width-.07f, h-sill-.08f, .022f);
            Box(boards, "Cedar window lining", V(0,sill*.5f,.068f), V(width-.065f,sill-.018f,.022f), lining);
            Box(boards, "Oak window head", V(0,h-.076f,.063f), V(width,.152f,.085f), oak);
            foreach (Transform bar in wall)
            {
                if (bar.name != "Slim mullion") continue;
                float x = bar.localPosition.x;
                float section = bar.localScale.x;
                bar.localPosition = V(x,(sill+h)*.5f,0);
                bar.localScale = V(section,h-sill,.09f);
                Box(boards,"Oak glazing bead",V(x,(sill+h)*.5f,.058f),
                    V(section+.012f,h-sill-.010f,.038f),oak);
            }
        }
        LineBay("Port living light", .62f, 2.66f);
        LineBay("Stair outer glazing", .68f);
        LineBay("Stair terrace glazing", .62f);
        LineBay("Stair forward glazing", .70f);
        LineBay("Stair aft glazing", .86f);

        // Continuous cedar soffits leave a long, 1.16 m wide roof light.
        float ceiling = Upper+2.394f;
        Box(joinery,"West cedar soffit", V(-3.273f,ceiling-.046f,.85f), V(.374f,.092f,5.76f),lining);
        Box(joinery,"East cedar soffit", V(-1.713f,ceiling-.046f,.85f), V(.426f,.092f,5.76f),lining);
        foreach(float z in new[]{-1.852f,3.555f})
            Box(joinery,"Cedar end soffit",V(-2.506f,ceiling-.046f,z),V(1.16f,.092f,.354f),lining);
        foreach(float z in new[]{-.59f,.86f,2.31f})
            Box(joinery,"Skylight cross rail",V(-2.48f,ceiling-.080f,z),V(1.88f,.14f,.105f),oak);
        foreach(float x in new[]{-3.073f,-1.941f})
            Box(joinery,"Skylight rebate",V(x,ceiling-.061f,.85f),V(.041f,.073f,5.44f),trim);

        // Fit the outer stringer against the wall, outside the walking line.
        var low = V(-3.201f,Floor+.22f,-1.84f);
        var high = V(-3.201f,Upper+.22f,2.30f);
        var cheek = Box(joinery,"Stair oak stringer", (low+high)*.5f, V(.083f,.38f,(high-low).magnitude), oak);
        cheek.transform.localRotation = Quaternion.LookRotation(high-low);
        var moulding = Box(joinery,"Stringer top moulding", (low+high)*.5f+Vector3.up*.206f,
            V(.108f,.042f,(high-low).magnitude),timber);
        moulding.transform.localRotation=cheek.transform.localRotation;
        var underside=Box(joinery,"Cedar underside of flight",
            V(-2.56f,(Floor+Upper)*.5f-.065f,.23f),V(1.22f,.084f,(high-low).magnitude),lining);
        underside.transform.localRotation=cheek.transform.localRotation;
        var innerSkirt=Box(joinery,"Oak skirt below open handrail",
            V(-1.937f,(Floor+Upper)*.5f+.025f,.23f),V(.062f,.222f,(high-low).magnitude),oak);
        innerSkirt.transform.localRotation=cheek.transform.localRotation;

        // Low-profile opal sconces attach to the lower wall and to the solid
        // wainscot at the landing. The upper fixture throws light onto the timber.
        void Sconce(Vector3 mount, float yaw)
        {
            var baseplate=In("Shielded opal sconce",mount,yaw,joinery);
            Box(baseplate,"Oak pattress",Vector3.zero,V(.177f,.294f,.043f),oak);
            Box(baseplate,"Brass backplate",V(0,0,.033f),V(.147f,.243f,.032f),brass);
            Box(baseplate,"Opal diffuser",V(0,0,.058f),V(.121f,.172f,.043f),amber);
            foreach(float y in new[]{-.091f,.092f})
                Box(baseplate,"Folded shade lip",V(0,y,.062f),V(.146f,.024f,.061f),brass);
        }
        var lowerMount=V(-3.215f,2.66f,-.27f);
        Sconce(lowerMount,90);
        Glow("Stair wall light",lowerMount+V(.31f,0,0),3.65f);
        var upperMount=V(-2.57f,Upper+.64f,3.626f);
        Sconce(upperMount,180);
        Glow("Landing wall light",upperMount+V(0,.12f,-.31f),3.75f);

        // Bring the reading lights above the sofas to their new ceiling drops.
        const float readingZ=-4.73f;
        foreach(Transform item in decor)
            if(item.name=="Lounge pendant flex" || item.name=="Reading light opal" || item.name=="Brushed brass reflector")
            {
                var pos=item.localPosition;
                item.localPosition=V(pos.x,pos.y,readingZ);
            }
        foreach(var lamp in weather.interiorLights)
        {
            if(lamp.name=="Port reading light" || lamp.name=="Starboard reading light")
            {
                var pos=lamp.transform.position;
                lamp.transform.position=V(pos.x,pos.y,readingZ);
                lamp.color=new Color(1f,.77f,.53f);
                lamp.range=5.65f;
            }
            else if(lamp.name=="Shelf lantern" || lamp.name=="Pendant light")
                lamp.color=new Color(1f,.78f,.56f);
            else if(lamp.name=="Upper reading light")
            {
                var headboardMount=V(.57f,Upper+1.42f,4.554f);
                Sconce(headboardMount,180);
                lamp.transform.position=headboardMount+V(0,0,-.30f);
                lamp.color=new Color(1f,.78f,.56f);
            }
        }
        weather.interiorLights=lightList.ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(weather);
    }
}