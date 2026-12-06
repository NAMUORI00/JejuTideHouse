using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDK3.Components;
using JejuCozyLoft;

public static class TideReview
{
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    public static void Run()
    {
        EditorSceneManager.OpenScene(TideHouse.ScenePath);
        var world=UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>();
        var wx=UnityEngine.Object.FindObjectOfType<JejuTimeWeatherController>();
        var camera=Camera.main;
        if(!world || !wx || !camera || !wx.oceanWavesAudio.clip || !wx.rainParticles || !wx.snowParticles)throw new Exception("Scene references");
        if(world.capacity!=10)throw new Exception("Unexpected player capacity");
        if(Physics.Raycast(world.spawns[0].position+Vector3.up*.14f,Vector3.down,out var hit,.4f,~0,QueryTriggerInteraction.Ignore)==false)throw new Exception("No spawn footing");
        if(UnityEngine.Object.FindObjectsOfType<VRCStation>(true).Length!=0 || UnityEngine.Object.FindObjectsOfType<JejuPlayerRosterController>().Length!=1)throw new Exception("Seat interaction or missing guest book");
        var method=wx.GetType().GetMethod("EvaluateCycleAndApply",BindingFlags.NonPublic|BindingFlags.Instance);
        var folder=Path.GetFullPath("Previews");Directory.CreateDirectory(folder);
        void Weather(int mode)
        {
            if(!wx.fixedNight)throw new Exception("Expected a night-only scene");
            wx.weatherOverride=mode;
            for(int n=0;n<18;n++)method.Invoke(wx,new object[]{11348.0+n,4f,false});
            foreach(var ps in new[]{wx.rainParticles,wx.snowParticles})
                ps.Simulate(ps.emission.rateOverTime.constant>.01f?5.1f:0,false,true,true);
            Debug.Log("TIDE_NIGHT_WEATHER preset="+mode+" rain="+wx.rainParticles.particleCount+" snow="+wx.snowParticles.particleCount+" rain audio="+wx.rainAudio.volume+" sea audio="+wx.oceanWavesAudio.volume);
        }
        void Shot(string name,Vector3 pos,Vector3 aim,float fov,int width=1440,int height=900,string destination=null)
        {
            camera.transform.position=pos;camera.transform.LookAt(aim);camera.fieldOfView=fov;camera.allowHDR=true;

            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            var prev=RenderTexture.active;camera.targetTexture=rt;camera.aspect=(float)width/height;camera.Render();
            RenderTexture.active=rt;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(destination??folder,name+".jpg"),texture.EncodeToJPG(93));
            camera.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(texture);
        }
        Weather(1);
        var mainland=GameObject.Find("02 | Open sea/Jeju mainland");
        if(!mainland || !wx.summitMaterial || !wx.outdoorWeatherMaterials.Contains(wx.summitMaterial) ||
            mainland.GetComponentsInChildren<MeshFilter>().Count(f=>f.name=="Jeju Cozy Loft coastal homes")!=5)
            throw new Exception("Missing mainland or village weather binding");
        Shot("16-shore-from-the-window",P(-2.50f,1.90f,-5.88f),P(-3.21f,2.24f,-14f),58);
        Shot("01-open-water",P(16.40f,7.93f,-20.80f),P(.1f,2.1f,-1.93f),42);
        Weather(1);
        Shot("02-evening-tea",P(-1.99f,1.98f,-5.86f),P(-1.1f,2.0f,-10f),73);
        Weather(2);
        Shot("03-rain-watch",P(-4.16f,1.98f,-4.51f),P(-10.0f,1.95f,-8.1f),72);
        Weather(3);
        Shot("04-first-snow",P(15.3f,6.3f,-21.3f),P(.22f,2.11f,-2f),42);
        Weather(1);
        Shot("05-tea-room",P(-1.70f,2.32f,-2.05f),P(1.09f,1.84f,.95f),74);
        Weather(1);
        Shot("06-upper-room",P(-1.28f,4.99f,2.65f),P(1.63f,4.19f,3.72f),74);
        Shot("07-roof-terrace",P(1.50f,4.98f,.65f),P(-.06f,4.38f,-4.8f),70);
        Shot("08-galley",P(.91f,2.17f,-1.37f),P(2.79f,1.75f,.80f),68);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.0055f,.017f,.032f);RenderSettings.fogDensity=.026f;Camera.main.backgroundColor=RenderSettings.fogColor;
        Shot("09-below-the-hull",P(7.48f,-3.17f,-2.33f),P(11.55f,-3.0f,-4.90f),76);
        RenderSettings.fog=false;
        Weather(1);
        Shot("10-observation-lounge",P(2.42f,2.68f,-1.31f),P(-.29f,1.57f,-5.95f),83);
        Weather(1);
        Shot("17-harbour-after-dark",P(.84f,5.05f,-1.12f),P(-.52f,5.29f,-10f),56);
        if(wx.nightFleetBoats.Length!=5 || wx.nightFleetBoats.Any(b=>!b.gameObject.activeSelf) || wx.reefGlow.GetFloat("_Night")<.9f)
            throw new Exception("Clear night atmosphere or fishing fleet");
        var swell=UnityEngine.Object.FindObjectOfType<TideMotion>();
        foreach(var m in new[]{swell.sky,swell.reefGlow,swell.plankton,swell.jellyGlow,swell.fleetLights})m.SetFloat("_MarinePhase",36.93f);
        Shot("11-galactic-window",P(-1.72f,1.91f,-5.99f),P(-1.56f,3.0f,-12.75f),75);
        Shot("12-meteor-shower",P(.38f,5.09f,-1.22f),P(.21f,8.10f,-8.41f),80);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.026f;RenderSettings.fogColor=new Color(.0055f,.017f,.032f);
        Shot("13-midnight-reef",P(7.55f,-2.91f,-2.40f),P(11.68f,-2.99f,-5.78f),76);
        // Keep the live scene shaders and time sequence in both motion previews.
        string frames=Path.GetFullPath("Library/TidePreviewFrames");Directory.CreateDirectory(frames);
        for(int frame=0;frame<60;frame++){
            float clock=35.90f+frame/12f;
            foreach(var m in new[]{swell.sky,swell.reefGlow,swell.plankton,swell.jellyGlow,swell.fleetLights})m.SetFloat("_MarinePhase",clock);
            RenderSettings.fog=false;
            Shot("sky-"+frame.ToString("D3"),P(.38f,5.09f,-1.22f),P(.21f,8.10f,-8.41f),80,800,500,frames);
            RenderSettings.fog=true;
            Shot("reef-"+frame.ToString("D3"),P(7.55f,-2.91f,-2.40f),P(11.68f,-2.99f,-5.78f),76,800,500,frames);
        }
        RenderSettings.fog=false;Weather(2);
        if(wx.nightFleetBoats.Any(b=>b.gameObject.activeSelf) || wx.fleetSea.GetFloat("_FleetGlow")>.001f)
            throw new Exception("Fishing lights in rain");
        Weather(3);
        if(wx.nightFleetBoats.Any(b=>b.gameObject.activeSelf))throw new Exception("Fishing fleet in snow");
        Debug.Log("TIDE_NIGHT_WEATHER_OK fleet and sea reflections follow clear and wet conditions");
        foreach(var shader in new[]{wx.skyboxMaterial.shader,wx.fleetSea.shader,wx.reefGlow.shader,wx.planktonGlow.shader})
            if(UnityEditor.ShaderUtil.ShaderHasError(shader))throw new Exception("Shader compilation: "+shader.name);
        Debug.Log("TIDE_PREVIEWS_OK "+folder);
    }
}
