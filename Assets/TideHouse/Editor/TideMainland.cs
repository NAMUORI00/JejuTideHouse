using System.Collections.Generic;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coastal profile based on the offshore Jocheon and Hangyeong photographs in
// Jeju's Public Design Promotion Plan, pp. 12–13. Distances are compressed for VR.
public static partial class TideHouse
{
    const string MainlandName = "Jeju mainland";
    const float CoastSpan = 720f;
    static float Bell(float x) => Mathf.Exp(-x*x);
    static float Relief(float x,float d) => Mathf.PerlinNoise(x*.031f+34.8f,d*.039f+9.1f)-.5f;
    static float ShoreDepth(float x)
    {
        float reach=Mathf.Abs(x)/CoastSpan;
        return 172f+164f*reach*reach+24f*Bell((x+30)/62)
            -33f*Bell((x+122)/56)-23f*Bell((x-158)/51)
            +5.9f*Mathf.Sin(x*.041f)+2.8f*Mathf.Sin(x*.136f);
    }
    static float MainlandHeight(float x,float d)
    {
        float margin=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.86f,1,Mathf.Abs(x)/CoastSpan));
        float terrain=Mathf.SmoothStep(-1.8f,2.9f,Mathf.InverseLerp(-4,8,d));
        float upland=Mathf.SmoothStep(0,1,Mathf.InverseLerp(32,90,d));
        float peakX=x+35f+.13f*(d-242f);
        float profile=Mathf.Sqrt(Mathf.Pow(peakX/236f,2)+Mathf.Pow((d-246f)/134f,2));
        float summit=Bell(Mathf.Max(0,Mathf.Abs(peakX+5)-7)/28)*Bell((d-245)/36);
        float massif=71f*Mathf.Exp(-1.58f*Mathf.Pow(profile,1.10f))
            +summit*(8f+2.5f*Mathf.Sin(peakX*.13f));
        float gully=peakX+.46f*(d-242f)+8*Mathf.Sin(d*.053f);
        float spurs=Bell((d-155)/85)*(7.3f*Bell((gully+53)/15)-5.4f*Bell((gully+8)/14)
            +5.9f*Bell((gully-36)/17)+5f*Relief(x*.57f,d*.59f));
        float ridges=12f*Bell((x+170)/44)*Bell((d-66)/30)
            +10f*Bell((x-121)/47)*Bell((d-80)/31)
            +17f*Bell((x+330)/67)*Bell((d-84)/35)
            +17f*Bell((x-286)/76)*Bell((d-93)/46);
        float foothills=9f+5f*Mathf.Sin(.012f*x+.014f*d)+2.0f*Mathf.Sin(.033f*x-.021f*d);
        terrain+=upland*(massif+ridges+foothills+spurs+4*Relief(x,d))+.39f*Relief(x,d);
        return Mathf.Lerp(-2.1f,terrain,margin);
    }
    static Vector3 LandPoint(float x,float inland)
        => V(x,MainlandHeight(x,inland),-ShoreDepth(x)-inland);

    static void BuildMainland(Transform water)
    {
        var land=Group(MainlandName,water);
        var finish=MarineMaterial("Jeju coastal air","Mainland");
        finish.SetTexture("_Forest",Load<Texture2D>(Old+"Textures/hallasan_forest.png"));
        finish.SetTexture("_ShoreGrain",Load<Material>(Old+"Materials/Inland_Basalt.mat").GetTexture("_MainTex"));
        var terrain=new ReefMesh();
        float[] rows={-5,0,2,5,9,16,25,36,47,58,70,84,100,118,140,162,182,202,218,231,242,251,261,275,292,316,350,400,459};
        const int columns=289;
        for(int r=0;r<rows.Length;r++)
        {
            for(int c=0;c<columns;c++)
            {
                float x=Mathf.Lerp(-CoastSpan,CoastSpan,c/(columns-1f));
                float d=rows[r];
                var point=LandPoint(x,d);
                float patch=Mathf.PerlinNoise(x*.021f+32,d*.041f+25);
                Color low=Color.Lerp(new Color(.16f,.22f,.17f),new Color(.36f,.39f,.24f),patch);
                Color basaltColor=Color.Lerp(new Color(.15f,.17f,.18f),new Color(.30f,.30f,.26f),patch);
                Color color=Color.Lerp(basaltColor,low,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,13,d)));
                float forest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(32,106,d));
                color=Color.Lerp(color,Color.Lerp(new Color(.19f,.26f,.24f),new Color(.30f,.35f,.29f),patch),forest);
                terrain.Add(point,color,new Vector2(d,point.y));
                if(c==0 || r==0)continue;
                int i=r*columns+c;
                terrain.triangles.AddRange(new[]{i-columns-1,i-columns,i,i-columns-1,i,i-1});
            }
        }
        WaterShape(land,"Basalt littoral, oreum and Hallasan",terrain.Save("Jeju mainland relief"),finish);
        VillageAt(land,-93,1.00f,-6,19);
        VillageAt(land,9,.68f,153,26);
        VillageAt(land,114,.86f,-12,28);
        VillageAt(land,-226,.68f,171,19);
        VillageAt(land,254,.62f,6,24);
        CoastalCover(land,finish);
        Harbor(land);
        IslandSettlement(land);
    }
    static void VillageAt(Transform land,float x,float scale,float heading,float d)
    {
        // The source mesh contains several homes. Sink the foundations into the
        // low coastal terrace and stagger the groups behind its windbreaks.
        float depth=ShoreDepth(x)+d;
        for(float offset=-34f*scale;offset<=34f*scale;offset+=2)
            depth=Mathf.Max(depth,ShoreDepth(x+offset)+9+18f*scale);
        var pos=V(x,2.58f,-depth);
        var row=Prop("WestInlandHomes",pos,heading,scale,land);
        row.name="Jeju Cozy Loft coastal homes";
    }
    static void CoastalCover(Transform land,Material finish)
    {
        var cover=new ReefMesh();
        var lots=land.GetComponentsInChildren<MeshFilter>();
        var rng=new System.Random(2187);
        float Next()=> (float)rng.NextDouble();
        // Low lava shelves break the waterline. Small groups of evergreen crowns
        // screen parts of the houses, leaving openings onto the inlets.
        for(int i=0;i<1210;i++)
        {
            bool rock=i<310;
            bool windbreak=i>=800;
            float x=Mathf.Lerp(windbreak?-210:-484,windbreak?196:484,Next());
            float d=rock?Mathf.Lerp(-3,4,Next()):windbreak?Mathf.Lerp(6,18,Next()):Mathf.Lerp(8,71,Next());
            if(!rock && Mathf.PerlinNoise(x*.045f+9,d*.041f+12)<(windbreak?.45f:.40f))continue;
            var p=LandPoint(x,d);
            if(!rock && InsideVillage(p,lots))continue;
            float radius=rock?1f+3.7f*Next():2.0f+4.2f*Next();
            float h=rock?.50f+1.2f*Next():1.7f+(windbreak?3.9f:4.6f)*Next();
            Color tint=rock?Color.Lerp(new Color(.13f,.15f,.16f),new Color(.25f,.26f,.24f),Next())
                :Color.Lerp(new Color(.12f,.18f,.16f),new Color(.23f,.29f,.19f),Next());
            int start=cover.vertices.Count;
            float spin=Next()*6.28f;
            for(int ring=0;ring<3;ring++)for(int j=0;j<8;j++)
            {
                float a=j*Mathf.PI*.25f+spin;
                float width=(ring==0?.78f:ring==1?1f:.37f)*radius*(.86f+.28f*Next());
                var q=p+V(Mathf.Cos(a)*width+(ring==2?.17f*radius:0),
                    ring==0?-.60f:ring==1?h*(.40f+.15f*Next()):h*(.90f+.13f*Next()),
                    Mathf.Sin(a)*width*.74f);
                cover.Add(q,tint*(ring==0?.78f:ring==2?1.09f:1f),new Vector2(d,q.y));
            }
            for(int j=0;j<8;j++)
            {
                int k=(j+1)%8;
                for(int ring=0;ring<2;ring++)
                {
                    int a=start+ring*8;
                    cover.triangles.AddRange(new[]{a+j,a+j+8,a+k,a+k,a+j+8,a+k+8});
                }
                if(j>=1 && j<=6)cover.triangles.AddRange(new[]{start+16,start+16+j+1,start+16+j});
            }
        }
        WaterShape(land,"Lava shelves and coastal windbreaks",cover.Save("Jeju coastal windbreaks"),finish);
    }
    static bool InsideVillage(Vector3 point,MeshFilter[] lots)
    {
        foreach(var lot in lots)
        {
            if(lot.name!="Jeju Cozy Loft coastal homes")continue;
            var local=lot.transform.InverseTransformPoint(point);
            var bounds=lot.sharedMesh.bounds;
            if(Mathf.Abs(local.x-bounds.center.x)<bounds.extents.x+2 && Mathf.Abs(local.z-bounds.center.z)<bounds.extents.z+2)return true;
        }
        return false;
    }
    static void Harbor(Transform land)
    {
        var stone=Load<Material>(Old+"Materials/Inland_Basalt.mat");
        var concrete=Load<Material>(Old+"Materials/Mat_ConcreteTTP.mat");
        var start=LandPoint(-53,5);
        var elbow=start+V(4,0,15);
        var tip=elbow+V(18,0,5);
        void Wall(Vector3 a,Vector3 b)
        {
            var direction=b-a;
            var part=Box(land,"Harbour arm",(a+b)*.5f,V(3.8f,2.65f,direction.magnitude+.16f),stone);
            part.transform.localPosition=V(part.transform.localPosition.x,-.06f,part.transform.localPosition.z);
            part.transform.localRotation=Quaternion.LookRotation(direction.normalized);
            var coping=Box(land,"Breakwater coping",part.transform.localPosition+Vector3.up*1.40f,V(3.45f,.28f,direction.magnitude+.16f),concrete);
            coping.transform.localRotation=part.transform.localRotation;
        }
        Wall(start,elbow);Wall(elbow,tip);
        var lightGlass=Finish("Quayside lamp glass","F2D2A4",.18f);
        lightGlass.EnableKeyword("_EMISSION");
        for(int i=0;i<4;i++)
        {
            var lamp=Vector3.Lerp(start,elbow,i/3f);
            lamp.y=1.52f;
            Rod(land,"Quayside lamppost",lamp,lamp+Vector3.up*2.55f,.11f,stone);
            Rod(land,"Shielded harbour lamp",lamp+Vector3.up*2.52f,lamp+Vector3.up*2.96f,.28f,lightGlass);
            Rod(land,"Harbour lamp hood",lamp+Vector3.up*2.94f,lamp+Vector3.up*3.04f,.38f,stone);
        }
        var foot=V(tip.x,1.47f,tip.z);
        var paint=Load<Material>(Root+"Materials/Buoy vermilion.mat");
        Rod(land,"Port entrance beacon",foot,foot+Vector3.up*4.1f,.76f,paint);
        Rod(land,"Beacon gallery",foot+Vector3.up*4.06f,foot+Vector3.up*4.33f,.95f,paint);
        Rod(land,"Harbour optic",foot+Vector3.up*4.32f,foot+Vector3.up*4.89f,.41f,Load<Material>(Root+"Materials/Marine optic.mat"));
        Rod(land,"Beacon cap",foot+Vector3.up*4.86f,foot+Vector3.up*5.03f,.52f,paint);
    }

    // Both rooms look out along local -Z, from opposite shores. The
    // mainland machines look along +Z there, hence -Z on the water.
    const float CoastWindYaw=180f;
    static float TurbineScale(int i)=>.74f+i*.075f;
    static Vector3 TurbineSite(int i)
    {
        // The tower is 1.25 m behind the rotor origin. Rotate around its
        // seabed footing, rather than shifting the base when turning the hub.
        var tower=V(0,0,-1.25f*TurbineScale(i));
        var foot=V(37+i*24,-.60f,-113-i*8)+Quaternion.Euler(0,-8+i*11,0)*tower;
        return foot-Quaternion.Euler(0,CoastWindYaw,0)*tower;
    }
    static void FaceMainlandWind(Transform water)
    {
        for(int i=0;i<3;i++){
            var farm=water.Find("Offshore turbine "+(i+1));
            if(!farm || !farm.Find("OffshoreTower") || !farm.Find("Rotor bearing/OffshoreRotor") ||
               (farm.localScale-Vector3.one*TurbineScale(i)).sqrMagnitude>.000001f)
                throw new System.Exception("Check the offshore tower and hub");
            farm.localPosition=TurbineSite(i);
            farm.localRotation=Quaternion.Euler(0,CoastWindYaw,0);
            EditorUtility.SetDirty(farm);
        }
    }

    [MenuItem("Tide House/Coast/Face the shared offshore wind")]
    public static void AlignCoastWind()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new System.Exception("Expected Tide House");
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        if(!wx || !wx.fixedNight || wx.windTurbineRotors.Length!=3)throw new System.Exception("Check the offshore climate");
        FaceMainlandWind(GameObject.Find("02 | Open sea").transform);
        foreach(var bearing in wx.windTurbineRotors)
            if(!bearing || Vector3.Dot(bearing.forward,Vector3.back)<.99999f)throw new System.Exception("Rotor axes disagree");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static void OuterRocks(Transform water)
    {
        var reef=water.Find("Yeohwa reef");
        reef.localPosition=V(-86,-.31f,-119);
        reef.localScale=V(1,.46f,.83f);
        water.Find("Outer skerry").localScale=V(1,.61f,1);
    }

    static void MainlandWeather(JejuTimeWeatherController wx)
    {
        var coast=Load<Material>(Root+"Materials/Jeju coastal air.mat");
        wx.summitMaterial=coast;
        var surfaces=new List<Material>(wx.outdoorWeatherMaterials);
        if(!surfaces.Contains(coast))surfaces.Add(coast);
        wx.outdoorWeatherMaterials=surfaces.ToArray();
        var village=new List<Material>(wx.villageSurfaces??new Material[0]);
        foreach(var material in new[]{Load<Material>(Old+"GuestFixtures/DistrictLimeRender.mat"),wx.districtWarmGlass,wx.districtQuietGlass})
            if(!village.Contains(material))village.Add(material);
        wx.villageSurfaces=village.ToArray();
        wx.districtRoadLamp=Load<Material>(Root+"Materials/Quayside lamp glass.mat");
    }

    [MenuItem("Tide House/Update mainland coast")]
    public static void UpdateMainland()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)scene=EditorSceneManager.OpenScene(ScenePath);
        var water=GameObject.Find("02 | Open sea").transform;
        for(int i=water.childCount-1;i>=0;i--)
        {
            var child=water.GetChild(i);
            if(child.name==MainlandName || child.name=="Town shore" || child.name=="WestInlandHomes" || child.name=="Distant cape")
                Object.DestroyImmediate(child.gameObject);
        }
        FaceMainlandWind(water);
        OuterRocks(water);
        BuildMainland(water);
        FitSharedCoast();
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        wx.nightFleetBoats[1].position=MiddleFishingGround;
        wx.nightFleetBasePositions[1]=MiddleFishingGround;
        MainlandWeather(wx);
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        EditorUtility.SetDirty(wx);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Could not save mainland scene");
        Debug.Log("TIDE_MAINLAND_SAVED");
    }
}
