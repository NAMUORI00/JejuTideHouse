using System.Collections.Generic;
using System.Linq;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using VRC.Udon;
using Object = UnityEngine.Object;

public static partial class TideHouse
{
    // A single woven mesh is shared by every bay. Separate vertices and
    // opposing normals on the reverse let the fabric read from the deck, too.
    static Mesh CurtainWeave()
    {
        const int slices=56;
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var triangles=new List<int>();
        for(int face=0;face<2;face++)
        {
            int offset=vertices.Count;
            for(int j=0;j<=slices;j++)
            {
                float x=(float)j/slices;
                float fold=Mathf.Cos(14*Mathf.PI*x);
                float hem=.003f*(1-fold);
                vertices.Add(V(x,hem,fold)); vertices.Add(V(x,1,fold));
                uv.Add(new Vector2(x*2,hem*2)); uv.Add(new Vector2(x*2,2));
                if(j==0)continue;
                int a=offset+2*j-2;
                if(face==0)triangles.AddRange(new[]{a,a+2,a+1,a+2,a+3,a+1});
                else triangles.AddRange(new[]{a,a+1,a+2,a+2,a+1,a+3});
            }
        }
        var mesh=SaveMesh("Travelling linen",vertices,triangles);
        mesh.SetUVs(0,uv);
        mesh.RecalculateTangents();
        return mesh;
    }

    static Transform LinenPanel(Transform parent, Mesh mesh, Material material, Vector3 origin,
        float width,float height,float depth,bool fromRight=false)
    {
        var cloth=Group("Pleated linen",parent);
        cloth.localPosition=origin;
        if(fromRight)cloth.localRotation=Quaternion.Euler(0,180,0);
        cloth.localScale=V(width,height,depth);
        cloth.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        cloth.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        return cloth;
    }

    static void CurtainBinding(Transform control,Transform cloth,float width,float stacked,string prompt,float proximity)
    {
        var curtain=control.gameObject.AddUdonSharpComponent<TideCurtain>();
        curtain.cloth=cloth; curtain.spreadWidth=width; curtain.stackWidth=stacked;
        cloth.localScale=V(stacked,cloth.localScale.y,cloth.localScale.z);
        curtain.pose=TideCurtain.Gathered;
        UdonSharpEditorUtility.CopyProxyToUdon(curtain);
        var udon=control.GetComponent<UdonBehaviour>();
        udon.InteractionText=prompt; udon.proximity=proximity;
    }

    // A wall-mounted control for surfaces out of reach or already used as a door.
    static Transform ShadeSwitch(Transform parent,Vector3 position,float yaw,bool ceiling)
    {
        var plate=In(ceiling?"Roof shade switch":"Door shade switch",position,yaw,parent);
        Box(plate,"Oak backplate",Vector3.zero,V(.104f,.147f,.023f),oak);
        Box(plate,"Bronze rocker",V(0,.001f,.016f),V(.076f,.105f,.018f),brass);
        if(ceiling)
        {
            Rod(plate,"Roof mark",V(-.024f,.004f,.028f),V(0,.021f,.028f),.003f,trim);
            Rod(plate,"Roof mark",V(0,.021f,.028f),V(.024f,.004f,.028f),.003f,trim);
        }
        for(int i=0;i<3;i++)
        {
            Vector3 top=ceiling?V(-.019f,-.006f-i*.009f,.027f):V(-.018f+i*.018f,.023f,.027f);
            Rod(plate,"Woven shade mark",top,top+(ceiling?Vector3.right*.038f:Vector3.down*.046f),.0027f,trim);
        }
        var hit=plate.gameObject.AddComponent<BoxCollider>();
        hit.center=V(0,0,.013f);hit.size=V(.123f,.158f,.049f);
        return plate;
    }

    static void WindowDrapes(Transform bay,Mesh mesh,Material fabric)
    {
        var pane=bay.Find("Insulated glazing");
        var frame=Group("Curtain track",bay);
        float top=pane.localPosition.y+pane.localScale.y*.5f+.019f;
        float bottom=pane.localPosition.y-pane.localScale.y*.5f-.015f;
        // The shortened aft sidelight has a scaled frame. Derive all bay widths
        // in local coordinates and retain a consistent gather in world metres.
        float sx=bay.lossyScale.x;
        var bars=bay.Cast<Transform>().Where(t=>t.name=="Slim mullion").OrderBy(t=>t.localPosition.x).ToArray();
        float first=bars[0].localPosition.x, last=bars[bars.Length-1].localPosition.x;
        Box(frame,"Recessed head track",V((first+last)*.5f,top+.003f,.062f),V(last-first-.037f,.039f,.057f),oak);
        foreach(var bar in bars)
            Box(frame,"Ceiling clip",V(bar.localPosition.x,top+.012f,.042f),V(.031f/sx,.028f,.064f),brass);
        for(int i=0;i<bars.Length-1;i++)
        {
            float left=bars[i].localPosition.x+.014f;
            float right=bars[i+1].localPosition.x-.014f;
            bool fromRight=i%2==1 || bay.name=="Return light -1";
            if(bay.name=="Wraparound window 1")fromRight=i==bars.Length-2;
            if(bay.name=="Wraparound window -1")fromRight=i!=0;
            float width=right-left;
            var cloth=LinenPanel(frame,mesh,fabric,V(fromRight?right:left,bottom,.056f),width,top-bottom,.011f,fromRight);
            var touch=cloth.gameObject.AddComponent<BoxCollider>();
            touch.center=V(.5f,.5f,0);touch.size=V(1,1,2.6f);
            CurtainBinding(cloth,cloth,width,Mathf.Clamp(width*sx*.09f,.083f,.155f)/sx,"커튼 여닫기",3.45f);
        }
    }

    static void DoorDrape(TideSlider door,Mesh mesh,Material fabric)
    {
        var sash=door.leaf; var pane=sash.Find("Panel");
        float width=pane.localScale.x-.022f;
        float top=pane.localScale.y+.008f;
        int side=door.open.x>door.shut.x?1:-1;
        var cloth=LinenPanel(sash,mesh,fabric,V(side*width*.5f,.144f,.028f),width,top-.144f,.0034f,side>0);
        var track=sash.parent;
        var jamb=track.Find("Rebated closing jamb");
        // The aft closing jamb meets the bedroom wall. Use its fixed sidelight mullion instead.
        float switchX=track.name=="Aft balcony door"?-jamb.localPosition.x:jamb.localPosition.x;
        var control=ShadeSwitch(track,V(switchX,1.43f,.073f),0,false);
        CurtainBinding(control,cloth,width,.094f,"문 커튼",2.1f);
    }

    static void CeilingShade(Transform fittings,Transform roof,Mesh mesh,Material clothMaterial,Material roofGlass,
        float x0,float x1,float z0,float z1,float y,Vector3 switchAt,float switchYaw)
    {
        roof.GetComponent<Renderer>().sharedMaterial=roofGlass;
        var rails=Group("Tensioned roof shade",fittings);
        var bed=Group("Shade runners",rails);
        bed.localPosition=V(x0,y,z1);
        bed.localRotation=Quaternion.LookRotation(Vector3.down,Vector3.right);
        float length=z1-z0, width=x1-x0;
        var panel=LinenPanel(bed,mesh,clothMaterial,Vector3.zero,length,width,.012f);
        Box(bed,"Oak cassette",V(.047f,width/2,-.002f),V(.096f,width+.035f,.062f),oak);
        foreach(float edge in new[]{0f,width})
            Box(bed,"Recessed bronze runner",V(length*.5f,edge,-.003f),V(length,.019f,.033f),brass);
        var switchPlate=ShadeSwitch(rails,switchAt,switchYaw,true);
        CurtainBinding(switchPlate,panel,length,.105f,"천창 커튼",2.85f);
    }

    // The labels describe the view from inside each room, facing the sea.
    static string CurtainDirection(TideCurtain curtain)
    {
        if (curtain.name == "Roof shade switch")
            return curtain.cloth.position.y < Upper ? "거실 천창" : null;
        string opening = curtain.transform == curtain.cloth
            ? curtain.cloth.parent.parent.name : curtain.transform.parent.name;
        switch (opening)
        {
            case "South picture window": return "거실 정면";
            case "Wraparound window 1":
            case "Starboard corner":
            case "Sliding veranda entry": return "거실 왼쪽";
            case "Wraparound window -1":
            case "Port living light": return "거실 오른쪽";
            case "Return light -1":
            case "Return light 1": return "거실 뒤쪽";
            case "Upper ocean glass":
            case "Terrace slider": return "2층 방 정면";
            case "Upper east glass": return "2층 방 왼쪽";
            default: return null;
        }
    }

    static float PrivacyWidth(TideCurtain curtain)
    {
        // Account for the opaque frame beyond the cloth edge so the slit shows glass.
        const float visibleGap = .028f;
        if (curtain.name == "Door shade switch")
        {
            var stile = curtain.cloth.parent.Find("Oak leading stile");
            return Mathf.Abs(curtain.cloth.localPosition.x - stile.localPosition.x)
                - stile.localScale.x * .5f - visibleGap;
        }
        if (curtain.name == "Roof shade switch")
            return curtain.spreadWidth - .025f - visibleGap; // overlap with the soffit

        var cloth = curtain.cloth;
        var bay = cloth.parent.parent;
        float scale = Mathf.Abs(bay.lossyScale.x);
        float direction = Vector3.Dot(cloth.right, bay.right) > 0 ? 1 : -1;
        float clothEnd = cloth.localPosition.x + direction * curtain.spreadWidth;
        var mullion = bay.Cast<Transform>().Where(t => t.name == "Slim mullion")
            .OrderBy(t => Mathf.Abs(t.localPosition.x - clothEnd)).First();
        float edge = Mathf.Abs(mullion.localPosition.x - cloth.localPosition.x) - mullion.localScale.x * .5f;
        return edge - (visibleGap + .006f) / scale;
    }

    static void ConfigureCurtainDirections()
    {
        var curtains = cabin.GetComponentsInChildren<TideCurtain>();
        foreach (var group in curtains.GroupBy(CurtainDirection))
        {
            string label = group.Key;
            var first = group.First();
            bool gathered = label != null && label.StartsWith("거실");
            foreach (var panel in group)
            {
                bool shared = label != null;
                panel.leader = shared && panel != first ? first : null;
                panel.companions = shared && panel == first ? group.Skip(1).ToArray() : new TideCurtain[0];
                panel.privacyWidth = Mathf.Clamp(PrivacyWidth(panel), panel.stackWidth, panel.spreadWidth);
                panel.pose = gathered ? TideCurtain.Gathered : TideCurtain.Privacy;
                var scale = panel.cloth.localScale;
                scale.x = gathered ? panel.stackWidth : panel.privacyWidth;
                panel.cloth.localScale = scale;
                UdonSharpEditorUtility.CopyProxyToUdon(panel);
                if (shared) panel.GetComponent<UdonBehaviour>().InteractionText = label + " 커튼";
            }
        }
    }

    static void FitWindowCurtains(JejuTimeWeatherController weather)
    {
        InstallWindowCurtains(weather);
        ConfigureCurtainDirections();
    }

    static void InstallWindowCurtains(JejuTimeWeatherController weather)
    {
        if(rafters.Find("Skylight shades"))return;
        foreach(var old in decor.Cast<Transform>().Where(t=>t.name=="Bedroom linen" || t.name=="Brass rod" || t.name=="Wall bracket").ToArray())
            Object.DestroyImmediate(old.gameObject);

        var fabric=Load<Material>(Root+"Materials/Flax voile.mat");
        var sage=Load<Material>(Root+"Materials/Seaweed linen.mat");
        var weave=CurtainWeave();
        foreach(var bay in cabin.Cast<Transform>().Where(t=>t.Find("Insulated glazing")))
            WindowDrapes(bay,weave,bay.name=="Upper east glass"?sage:fabric);
        foreach(var door in weather.exteriorSliders)DoorDrape(door,weave,fabric);

        string path=Root+"Materials/Smoked roof glass.mat";
        var roofGlass=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!roofGlass){roofGlass=new Material(glass);AssetDatabase.CreateAsset(roofGlass,path);}
        roofGlass.SetFloat("_RoofFilm",1);
        EditorUtility.SetDirty(roofGlass);
        if(!weather.outdoorWeatherMaterials.Contains(roofGlass))
            weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Concat(new[]{roofGlass}).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(weather);
        var fittings=Group("Skylight shades",rafters);
        foreach(var roof in rafters.Cast<Transform>().Where(t=>t.name=="Laminated skylight").ToArray())
        {
            float x=roof.localPosition.x;
            CeilingShade(fittings,roof,weave,fabric,roofGlass,x-1.85f,x+1.85f,-7.27f,-3.46f,3.316f,
                V(Mathf.Sign(x)*5.65f,Floor+1.31f,-5.995f),-90*Mathf.Sign(x));
        }
        CeilingShade(fittings,rafters.Find("Stair roof glazing"),weave,fabric,roofGlass,
            -3.103f,-1.907f,-1.694f,3.399f,Upper+2.332f,V(-2.724f,Upper+.68f,3.629f),180);
    }
}
