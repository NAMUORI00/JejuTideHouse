using JejuCozyLoft;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class TideHouse
{
    static Material WeatherBankMaterial(string name,bool shower)
    {
        string path=Root+"Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) {
            mat=new Material(Load<Shader>(Old+"Shaders/WeatherBank.shader"));
            mat.SetFloat("_Shaft",shower?1:0);
            AssetDatabase.CreateAsset(mat,path);
        }
        return mat;
    }

    static void BankLayer(Transform bank,Material material,Vector3 centre,float width,float height,float yaw)
    {
        var sheet=GameObject.CreatePrimitive(PrimitiveType.Quad);
        sheet.name="Weather layer";
        Object.DestroyImmediate(sheet.GetComponent<Collider>());
        sheet.transform.SetParent(bank,false);
        sheet.transform.localPosition=centre;
        sheet.transform.localRotation=Quaternion.Euler(0,yaw,0);
        sheet.transform.localScale=V(width,height,1);
        var renderer=sheet.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    public static void FitCoastalWeather(JejuTimeWeatherController wx,Transform seaParent)
    {
        if(wx.harborBankRoot && wx.hillBankRoot && wx.showerBankRoot && wx.driftSnow)return;
        var bankRoot=Group("Coastal weather fronts",seaParent);
        var fog=Group("Harbour fog",bankRoot);
        wx.harborBankRoot=fog.gameObject;
        wx.harborMist=WeatherBankMaterial("Sea fog",false);
        BankLayer(fog,wx.harborMist,V(-23,3,-85),260,14,-6);
        BankLayer(fog,wx.harborMist,V(42,5,-134),360,23,7);
        BankLayer(fog,wx.harborMist,V(-47,7,-167),465,29,-4);

        var clouds=Group("Low cloud on the slopes",bankRoot);
        wx.hillBankRoot=clouds.gameObject;
        wx.hillCloud=WeatherBankMaterial("Foothill stratus",false);
        BankLayer(clouds,wx.hillCloud,V(-50,25,-251),440,33,-8);
        BankLayer(clouds,wx.hillCloud,V(82,37,-294),345,30,6);

        var showers=Group("Sunlit shower over the coast",bankRoot);
        wx.showerBankRoot=showers.gameObject;
        wx.showerShaft=WeatherBankMaterial("Passing shower",true);
        BankLayer(showers,wx.showerShaft,V(32,24,-137),109,60,-9);
        BankLayer(showers,wx.showerShaft,V(49,30,-161),93,75,6);
        foreach(var bank in new[]{fog,clouds,showers})bank.gameObject.SetActive(false);

        // Reuse the world snow atlas and its three dry-room exclusion volumes.
        var powder=Object.Instantiate(wx.snowParticles,wx.snowParticles.transform.parent);
        powder.name="Snow blowing across the deck";
        powder.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        powder.transform.localPosition=V(-4,1.50f,-6.8f);
        var main=powder.main;main.startLifetime=2.4f;main.startSize=new ParticleSystem.MinMaxCurve(.018f,.051f);main.maxParticles=200;
        var shape=powder.shape;shape.scale=V(14,.80f,10);
        var velocity=powder.velocityOverLifetime;velocity.x=4.4f;velocity.y=-.23f;velocity.z=.35f;
        var emission=powder.emission;emission.rateOverTime=0;
        wx.driftSnow=powder;
    }
}
