using System;
using System.Collections.Generic;
using JejuCozyLoft;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using VRC.Udon;

public static partial class TideHouse
{
    static void Seascape()
    {
        var verts=new List<Vector3>{Vector3.zero};var triangles=new List<int>();const int sectors=120;
        for(int ring=0;ring<92;ring++)
        {
            float radius=ring<50?(ring+1)*.43f:21.5f*Mathf.Pow(1.112f,ring-49);
            for(int i=0;i<sectors;i++){
                float a=i*Mathf.PI*2/sectors;verts.Add(V(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a)));}
            for(int i=0;i<sectors;i++){
                int a=1+ring*sectors+i,b=1+ring*sectors+(i+1)%sectors;
                if(ring==0)triangles.AddRange(new[]{0,b,a});
                else triangles.AddRange(new[]{a-sectors,b-sectors,a,b-sectors,b,a});}
        }
        Shape(ocean,"Sea surface",SaveMesh("Swell field",verts,triangles),sea);
        ocean.Find("Sea surface").GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Island("Yeohwa reef",V(-39,-.30f,-99),V(16.5f,5.6f,8),.30f);
        Island("Outer skerry",V(-66,-.28f,-113),V(8.5f,2.45f,5),4.6f);
        Island("Northern headland",V(-113,-.80f,153),V(28,6.15f,12),2.3f);
        OuterRocks(ocean);
        buoy=Group("Channel marker",ocean);buoy.localPosition=V(4.8f,0,-22);
        Ell(buoy,"Flotation chamber",V(0,.16f,0),V(.93f,.63f,.93f),red);
        Rod(buoy,"Painted collar",V(0,.31f,0),V(0,.50f,0),.405f,ivory);
        Rod(buoy,"Top plate",V(0,.5f,0),V(0,.57f,0),.40f,red);
        for(int n=0;n<4;n++){float a=n*Mathf.PI/2;
            Rod(buoy,"Tower brace",V(.29f*Mathf.Cos(a),.565f,.29f*Mathf.Sin(a)),V(.106f*Mathf.Cos(a),1.48f,.106f*Mathf.Sin(a)),.029f,red);}
        Rod(buoy,"Light gallery",V(0,1.44f,0),V(0,1.50f,0),.19f,red);
        Rod(buoy,"Navigation light",V(0,1.5f,0),V(0,1.72f,0),.107f,lens);
        Rod(buoy,"Lantern hood",V(0,1.72f,0),V(0,1.75f,0),.14f,red);
        // Motion is wired after the fish schools and buoy have both been created.
    }
    static void Island(string name,Vector3 p,Vector3 size,float seed)
    {
        var root=Group(name,ocean);root.localPosition=p;
        const int n=58;var vs=new List<Vector3>();var tr=new List<int>();
        for(int r=0;r<=7;r++)for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;float t=1f-r/7.1f;
            float shore=1+.13f*Mathf.Sin(a*3+seed)+.065f*Mathf.Sin(a*9-seed);
            float x=t*Mathf.Cos(a)*shore,z=t*Mathf.Sin(a)*shore;
            float h=(1-t*t)*(1+.30f*Mathf.Sin(x*5+seed)+.13f*Mathf.Sin(z*5+x*8));
            vs.Add(V(x*size.x,h*size.y-.37f+(r>0?.13f*Mathf.Sin(a*8+r+seed):0),z*size.z));
            if(r==0)continue;int v=r*n+i,w=r*n+(i+1)%n;
            tr.AddRange(new[]{v,w,v-n,w,w-n,v-n});}
        for(int i=1;i<n-1;i++)tr.AddRange(new[]{7*n,7*n+i+1,7*n+i});
        var mesh=SaveMesh(name,vs,tr);int split=n*6*2;mesh.subMeshCount=2;mesh.SetTriangles(tr.GetRange(0,split),0);mesh.SetTriangles(tr.GetRange(split,tr.Count-split),1);
        Shape(root,"Basalt and sea grass",mesh,basalt);root.Find("Basalt and sea grass").GetComponent<Renderer>().sharedMaterials=new[]{basalt,grass};
        for(int i=0;i<9;i++){float a=(i*2.40f+seed);
            var rock=Prop("CC0_GardenBoulder_A",V(size.x*Mathf.Cos(a)*.93f,-.14f,size.z*Mathf.Sin(a)*.92f),i*47,1,root);
            rock.localScale=V(3.5f+i%3,1.1f+i%2,1.8f);}
    }
    static Light Lamp(string name,Vector3 p,float range,Color c)
    {
        var t=Group(name,systems);t.position=p;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.intensity=.85f;l.shadows=LightShadows.None;return l;
    }
    static AudioSource Sound(string name,bool loop)
    {
        var t=Group(name,systems);var s=t.gameObject.AddComponent<AudioSource>();
        s.clip=Load<AudioClip>(Old+"Audio/ambient_"+name+".wav");s.loop=loop;s.playOnAwake=loop;s.volume=0;s.spatialBlend=0;return s;
    }
    static ParticleSystem Precipitation(bool snow,BoxCollider shelter)
    {
        var t=Group(snow?"Snow beyond the windows":"Rain beyond the windows",systems);
        t.localPosition=V(0,7.5f,0);var ps=t.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.playOnAwake=false;main.startLifetime=snow?6.5f:1.38f;main.maxParticles=snow?2300:1600;main.startSize=snow?.034f:.052f;
        main.startColor=snow?new Color(.92f,.97f,1,.89f):new Color(.77f,.87f,.96f,.53f);main.startSpeed=0;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var v=ps.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.y=snow?-1.6f:-7.8f;v.x=snow?.30f:-.45f;v.z=.08f;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=V(19,.15f,25);
        var em=ps.emission;em.rateOverTime=snow?280:720;
        var trigger=ps.trigger;trigger.enabled=true;trigger.inside=ParticleSystemOverlapAction.Kill;trigger.enter=ParticleSystemOverlapAction.Kill;trigger.SetCollider(0,shelter);
        var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Load<Material>(Old+"Materials/"+(snow?"ParticleSnow":"ParticleRain")+".mat");
        if(!snow){r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=1.85f;r.velocityScale=.035f;}
        else{var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=2;sheet.numTilesY=2;sheet.frameOverTime=0;sheet.startFrame=new ParticleSystem.MinMaxCurve(0f,.99f);}
        return ps;
    }
    public static void SetNightDefaults(JejuTimeWeatherController wx)
    {
        wx.fixedNight = true;
        wx.globalTimeMode = true;
        wx.manualGameHour = JejuTimeWeatherController.NightHour;
        wx.weatherOverride = 0;

        // Match the clear-night sky during loading, before the first network weather sample.
        var moon = wx.sunLightComfort;
        moon.transform.rotation = Quaternion.Euler(34f, 4f, 0f);
        moon.color = new Color(.58f, .72f, .96f);
        moon.intensity = .187f;
        RenderSettings.ambientLight = new Color(.11f, .14f, .21f) * .85f;
        RenderSettings.fogColor = new Color(.08f, .12f, .20f);
        foreach (var lamp in wx.interiorLights) if (lamp) lamp.intensity = 1.1424f;

        var sky = wx.skyboxMaterial;
        sky.SetVector("_SunDir", -moon.transform.forward);
        sky.SetColor("_SunColor", moon.color);
        sky.SetColor("_ZenithColor", new Color(.03f, .05f, .14f) * .85f);
        sky.SetColor("_HorizonColor", new Color(.10f, .16f, .30f) * .85f);
        sky.SetColor("_GroundColor", new Color(.04f, .05f, .08f) * .85f);
        sky.SetFloat("_SunsetWeight", 0f);
        sky.SetFloat("_NightWeight", 1f);
        sky.SetFloat("_StarIntensity", 1f);
        EditorUtility.SetDirty(sky);

        void Night(Material material)
        {
            if (!material) return;
            if (material.HasProperty("_Night")) material.SetFloat("_Night", 1f);
            if (material.HasProperty("_CoastSun")) material.SetVector("_CoastSun", -moon.transform.forward);
            EditorUtility.SetDirty(material);
        }
        Night(wx.reefGlow); Night(wx.planktonGlow); Night(wx.jellyGlow); Night(wx.summitMaterial);
        foreach (var material in wx.villageSurfaces) Night(material);
        foreach (var material in wx.outdoorWeatherMaterials) Night(material);
        foreach (var material in wx.submergedSurfaces) Night(material);
    }

    static void Atmosphere()
    {
        var wx=Group("Shared marine weather",systems).gameObject.AddUdonSharpComponent<JejuTimeWeatherController>();
        var sun=Group("Moving sun and moon",systems).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(27,24,0);
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;sun.intensity=.9f;RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.52f,.54f,.58f);RenderSettings.fogMode=FogMode.ExponentialSquared;
        wx.skyboxMaterial=Load<Material>(Old+"Materials/JejuProceduralSky.mat");RenderSettings.skybox=wx.skyboxMaterial;
        wx.sunLightComfort=sun;wx.interiorLights=new[]{Lamp("Pendant light",V(-.68f,2.47f,.18f),5.6f,new Color(1,.78f,.54f)),Lamp("Shelf lantern",V(2.14f,2.51f,.69f),5f,new Color(1,.82f,.61f)),Lamp("Upper reading light",V(.54f,5.03f,3.32f),5.9f,new Color(1,.78f,.53f)),Lamp("Port reading light",V(-3.21f,2.72f,-3.54f),4.2f,new Color(1,.78f,.58f)),Lamp("Starboard reading light",V(3.21f,2.72f,-3.54f),4.2f,new Color(1,.78f,.58f)),Lamp("Washroom lamp",V(2.53f,2.60f,3.29f),2.85f,new Color(1,.85f,.67f))};
        wx.windTurbineRotors=rotors;
        wx.districtWarmGlass=Load<Material>(Old+"GuestFixtures/DistrictWarmGlass.mat");wx.districtQuietGlass=Load<Material>(Old+"GuestFixtures/DistrictQuietGlass.mat");
        var motion=Group("Swell",systems).gameObject.AddUdonSharpComponent<TideMotion>();motion.seascape=ocean;motion.buoy=buoy;motion.schoolA=schoolA;motion.schoolB=schoolB;UdonSharpEditorUtility.CopyProxyToUdon(motion);
        wx.outdoorWeatherMaterials=new[]{sea,deck,glass,Load<Material>(Root+"Materials/Underwater ceiling.mat")};wx.marineLens=lens;wx.duskDiffuser=amber;
        MainlandWeather(wx);
        var shelter=Bound(systems,"Dry cabin volume",V(0,1.99f,1.00f),V(6.75f,3.14f,7.44f));shelter.isTrigger=true;shelter.gameObject.layer=2;
        wx.rainParticles=Precipitation(false,shelter);wx.snowParticles=Precipitation(true,shelter);
        var salon=Bound(systems,"Dry observation room",V(0,2.06f,-5.12f),V(11.65f,3.1f,5.12f));
        salon.isTrigger=true;salon.gameObject.layer=2;
        var upstairs=Bound(systems,"Dry upper room",V(.91f,4.76f,2.86f),V(4.96f,2.59f,3.78f));upstairs.isTrigger=true;upstairs.gameObject.layer=2;
        foreach(var particles in new[]{wx.rainParticles,wx.snowParticles}){var module=particles.trigger;module.SetCollider(1,upstairs);module.SetCollider(2,salon);}
        FitCoastalWeather(wx,ocean);
        wx.oceanWavesAudio=Sound("ocean_waves_distant",true);wx.breezeAudio=Sound("jeju_breeze",true);wx.rainAudio=Sound("rain",true);wx.snowWhisper=Sound("windblown_snow",true);wx.drizzleDrops=Sound("fine_drizzle",true);wx.offshoreRumble=Sound("offshore_rumble",false);wx.thunderSource=wx.offshoreRumble;
        NightSeascape(wx);
        CoastalTerns(ocean,wx);
        SetNightDefaults(wx);UdonSharpEditorUtility.CopyProxyToUdon(wx);
        InstallGuestAmenities(wx);
    }
}
