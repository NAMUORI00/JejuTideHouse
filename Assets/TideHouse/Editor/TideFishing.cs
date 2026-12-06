using UnityEngine;
using JejuCozyLoft;
using UdonSharpEditor;

public static partial class TideHouse
{
    static readonly Vector3 MiddleFishingGround=V(-18,0,-124);
    static Mesh LonglinerHull()
    {
        var m=new ReefMesh();
        float[] stations={-4.8f,-4.05f,-1.62f,.72f,2.93f,4.98f};
        float[] beam={.84f,1.14f,1.33f,1.31f,1.07f,.046f};
        for(int i=0;i<stations.Length;i++){
            float b=beam[i],z=stations[i],rise=i==5?.58f:i==0?.10f:0;
            foreach(var p in new[]{V(-b,.90f+rise,z),V(-b*.86f,.03f,z),V(0,-.42f,z),V(b*.86f,.03f,z),V(b,.90f+rise,z)})
                m.Add(p,Color.white,Vector2.zero);
            if(i>0)m.Strip((i-1)*5,i*5,5);
        }
        for(int k=1;k<4;k++){m.triangles.AddRange(new[]{0,k+1,k,25,25+k,25+k+1});}
        return m.Save("Coastal line boat hull");
    }
    static void FishingLights(JejuTimeWeatherController weather)
    {
        var fleet=Group("06 | Offshore fishing fleet");
        var boatHull=LonglinerHull();
        var white=Finish("Fleet chalk topsides","BDC1AC",.30f);
        var bridge=Finish("Wheelhouse glazing","394D52",.38f);
        var warm=Finish("Tungsten fishing lamps","F6E1B5",.24f);
        var cool=Finish("LED fishing lamps","D0E3DF",.25f);
        warm.EnableKeyword("_EMISSION");cool.EnableKeyword("_EMISSION");
        var halo=MarineMaterial("Distant fishing lamp aureoles","Sea Points");halo.SetFloat("_Fleet",1);
        weather.fishingLampWarmMaterial=warm;weather.fishingLampCoolMaterial=cool;weather.boatReflectMaterial=halo;weather.fleetSea=sea;
        var motion=systems.GetComponentInChildren<TideMotion>();motion.fleetLights=halo;UdonSharpEditorUtility.CopyProxyToUdon(motion);
        Vector3[] grounds={V(-76,0,-96),MiddleFishingGround,V(45,0,-106),V(112,0,-42),V(-126,0,-39)};
        float[] headings={71,106,63,-34,18};
        weather.nightFleetBasePositions=grounds;weather.nightFleetBoats=new Transform[grounds.Length];
        for(int i=0;i<grounds.Length;i++){
            var vessel=In("Coastal fishing ground "+(i+1),grounds[i],headings[i],fleet);
            weather.nightFleetBoats[i]=vessel;Shape(vessel,"Flared bow",boatHull,white);
            Box(vessel,"Pilothouse",V(0,1.57f,-2.34f),V(1.89f,1.36f,1.98f),white);
            Box(vessel,"Bridge windows",V(0,1.79f,-2.33f),V(1.92f,.45f,2f),bridge);
            Box(vessel,"Coachroof",V(0,2.29f,-2.34f),V(2.13f,.14f,2.21f),trim);
            Rod(vessel,"Mast",V(0,.91f,-.67f),V(0,4.13f,-.67f),.059f,ivory);
            Rod(vessel,"Lamp gantry",V(-2.68f,2.68f,-.67f),V(2.68f,2.68f,-.67f),.064f,trim);
            Rod(vessel,"Forestay",V(0,3.94f,-.67f),V(0,1.25f,4.05f),.024f,satin);
            var points=new ReefMesh();bool tungsten=i%3!=1;
            for(int side=-1;side<=1;side+=2){
                Rod(vessel,"Lamp boom",V(side*1.50f,2.64f,-.67f),V(side*1.50f,2.64f,3.73f),.043f,trim);
                Rod(vessel,"Boom stanchion",V(side*1.08f,1.01f,3.12f),V(side*1.50f,2.64f,3.12f),.041f,trim);
                for(int j=0;j<5;j++){
                var where=V(side*1.50f,2.48f,-.54f+j*1.02f);
                Ell(vessel,"Squid lamp",where,V(.23f,.31f,.23f),tungsten?warm:cool);
                points.Point(where,.99f+i*.06f,i*2+j*.86f,tungsten?new Color(.93f,.64f,.29f):new Color(.56f,.82f,1));
            }
            }
            points.Point(V(0,3.98f,-.67f),.70f,13+i,new Color(.83f,.22f,.08f));
            WaterShape(vessel,"Distant shimmer",points.Save("Fishing lamp group "+i,3),halo);
        }
    }
}
