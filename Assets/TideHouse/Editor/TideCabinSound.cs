using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;
using O=UnityEngine.Object;

public static partial class TideHouse
{
    public static void FitCabinSound()
    {
        CheckHouse();
        var shore=GameObject.Find("Littoral sound").transform;
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        var listener=O.FindObjectOfType<TideLocalViews>();
        if(wx.cricketsAudio!=null || !wx.fixedNight || wx.cabinRooms.Length!=4 || !listener.cabinMusic)
            throw new InvalidOperationException("Check weather and room volumes");
        var pump=GameObject.Find("Heat pump cabinet").GetComponent<BoxCollider>().bounds;
        var fender=O.FindObjectsOfType<MeshRenderer>().Single(m=>m.name=="Fender pendant"&&m.bounds.center.x>6&&m.bounds.center.z>3.6f);
        AudioSource Point(string label,string file,Vector3 position,float near,float far)
        {
            var target=shore.Find(label);
            var obj=target?target.gameObject:new GameObject(label);
            obj.transform.SetParent(shore,false);obj.transform.position=position;
            var src=obj.GetComponent<AudioSource>();
            if(!src)src=obj.AddComponent<AudioSource>();
            src.clip=Load<AudioClip>(Root+"Audio/"+file+".wav");
            if(!src.clip || src.clip.channels!=1)throw new Exception(label+" must be mono");
            src.rolloffMode=AudioRolloffMode.Linear;
            src.minDistance=near;src.maxDistance=far;src.dopplerLevel=0;
            src.volume=0;src.playOnAwake=src.loop=true;src.spatialBlend=1;src.spatialize=true;
            src.priority=208;
            var space=obj.GetComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            if(!space)space=obj.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            space.EnableSpatialization=true;space.UseAudioSourceVolumeCurve=true;
            space.Gain=0;space.Near=near;space.Far=far;
            EditorUtility.SetDirty(space);EditorUtility.SetDirty(src);
            return src;
        }
        wx.pumpBreath=Point("Quiet heat exchanger","IntakeAir",pump.center-Vector3.right*pump.extents.x,.42f,2.83f);
        wx.lineAndFloat=Point("Starboard swell","LineAndFloat",fender.bounds.center-Vector3.up*.29f,.58f,3.92f);
        listener.worldEffects=listener.worldEffects.Concat(new[]{wx.pumpBreath,wx.lineAndFloat}).Distinct().ToArray();
        foreach(var proxy in new UdonSharp.UdonSharpBehaviour[]{listener,wx}){
            UdonSharpEditorUtility.CopyProxyToUdon(proxy);
            EditorUtility.SetDirty(proxy);
            EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy));
        }
        foreach(var s in new[]{listener.cabinMusic,wx.rainAudio,wx.breezeAudio,wx.closeWater,wx.oceanWavesAudio,
            wx.deepWater,wx.pumpBreath,wx.lineAndFloat})
        {
            if(!s || !s.clip || !s.loop || !s.playOnAwake || (s!=listener.cabinMusic&&!listener.worldEffects.Contains(s)))
                throw new Exception("Missing audio loop");
            Debug.Log("SOUND_TIDE "+s.name+" "+s.clip.name+" "+s.clip.samples+" samples at "+s.clip.frequency+
                      " Hz, loop "+s.loop+" awake "+s.playOnAwake+" spatial "+s.spatialBlend);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
