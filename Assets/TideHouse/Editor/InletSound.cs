using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;
using VRC.SDK3.Components;
using O=UnityEngine.Object;

// Refit the scene from the recorded and composed cues. Existing media players
// retain their gain and have no dependency on the local FX bus.
public static class InletSound
{
    const string Assets="Assets/TideHouse/Audio/";
    static AudioClip Cue(string name){
        var item=AssetDatabase.LoadAssetAtPath<AudioClip>(Assets+name+".wav");
        if(!item || item.length<=0)throw new Exception("Audio import "+name);
        return item;
    }
    static void Changed(O item){
        EditorUtility.SetDirty(item);
        if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
    static void Bind(UdonSharp.UdonSharpBehaviour b){
        UdonSharpEditorUtility.CopyProxyToUdon(b);Changed(b);
        Changed(UdonSharpEditorUtility.GetBackingUdonBehaviour(b));
    }
    static AudioSource Source(Transform parent,string name,string item,float volume,bool looping,float reach=0){
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);
        var src=obj.AddComponent<AudioSource>();src.playOnAwake=src.loop=looping;
        src.spatialBlend=reach>0?1:0;
        src.volume=volume;src.dopplerLevel=0;
        if(reach>0){
            src.minDistance=reach>=16?2.61f:.86f;src.maxDistance=reach;
            src.rolloffMode=AudioRolloffMode.Linear;
        }
        if(item!=null)src.clip=Cue(item);
        return src;
    }
    static void Localized(AudioSource s){
        var space=s.GetComponent<VRCSpatialAudioSource>();
        if(!space)space=s.gameObject.AddComponent<VRCSpatialAudioSource>();
        bool point=s.spatialBlend>=.995f;
        space.EnableSpatialization=point;
        s.spatialize=point;
        if(point){
            space.UseAudioSourceVolumeCurve=true;space.Gain=0;
            space.Near=s.minDistance;space.Far=s.maxDistance;
        }
        s.dopplerLevel=0;
        Changed(space);Changed(s);
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/TideHouse/Scenes/JejuTideHouse.unity" || GameObject.Find("Littoral sound"))throw new InvalidOperationException("Scene for sound");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        var group=new GameObject("Littoral sound").transform;
        group.SetParent(wx.transform.parent,false);
        wx.closeWater=Source(group,"At the waterline","HullWash",0,true);
        wx.closeWater.priority=151;
        wx.breezeAudio.clip=Cue("PineWind");
        wx.drizzleDrops.clip=Cue("EaveDrops");
        wx.rainAudio.clip=Cue("GardenRain");
        wx.oceanWavesAudio.clip=Cue("FarSound");
        wx.offshoreRumble.clip=Cue("HeadlandRoll");
        wx.snowWhisper.clip=Cue("SoftFlurries");
        var click=Source(group,"Switch return","LampSwitch",.108f,false);
        foreach(var snack in O.FindObjectsOfType<JejuSnackPickup>(true)){
            snack.openClip=Cue(snack.drink?"PullTab":"TearFoil");
            snack.portionClips=(snack.drink?new[]{"LittleSip","CoolSip","LittleSip","CoolSip"}:new[]{"FinalBite","Snap","Crumb","Crisp"}).Select(Cue).ToArray();
            snack.useClip=snack.portionClips[3];
            snack.sound.volume=snack.drink?.296f:.358f;
            Bind(snack);
        }
        AudioSource music;
        var skip=new List<AudioSource>();
        foreach(var a in O.FindObjectsOfType<AudioSource>(true))if(a.name=="Audio Source")skip.Add(a);
        if(skip.Count!=1)throw new Exception("Video speakers changed "+skip.Count);
        var controls=O.FindObjectOfType<TideLocalViews>();
        music=Source(group,"Piano over the channel","Undertow",0,true);
        controls.environment=wx;controls.cabinMusic=music;controls.switchClick=click;
        var tv=O.FindObjectsOfType<Yamadev.YamaStream.Controller>(true);
        if(tv.Length!=1)throw new Exception("Cabin video controller "+tv.Length);
        controls.videoPlayer=tv[0];
        InstallSwitches(controls);
        wx.deepWater=Source(group,"Under the pontoon","ReefRoom",0,true);
        wx.deepWater.priority=154;
        var plunge=Source(group,"Air and water",null,.398f,false);
        foreach(var d in O.FindObjectsOfType<TideDive>(true)){
            d.transition=plunge;
            d.crossing=Cue(d.destination.position.y < 0?"DiveBubbles":"SurfaceAir");
            Bind(d);
        }
        foreach(var slider in O.FindObjectsOfType<TideSlider>(true)){
            slider.track=Source(slider.transform,"Soft stops",null,.284f,false,6.8f);
            slider.track.pitch=Mathf.Clamp(.75f*1.5f/Mathf.Max(.73f,(slider.open-slider.shut).magnitude),.835f,1.24f);
            slider.openSound=Cue("HatchApart");slider.closingSound=Cue("HatchHome");Bind(slider);
        }
        int trackCount=0;
        var traveller=Source(group,"Canvas runners","WovenTrack",.171f,false,5.6f);
        foreach(var lead in O.FindObjectsOfType<TideCurtain>(true).Where(c=>!c.leader)){
            lead.gliders=traveller;trackCount++;Bind(lead);
        }
        Debug.Log("INLET SLIDERS "+trackCount+" fabric rows, "+O.FindObjectsOfType<TideSlider>(true).Length+" doors");
        if(!music||!music.clip||music.clip.channels!=2||music.clip.length<200||music.clip.loadType!=AudioClipLoadType.CompressedInMemory)
            throw new Exception("Music import");
        music.volume=0;music.loop=music.playOnAwake=true;
        music.spatialBlend=0;music.priority=98;
        Localized(music);
        // Set only the starting level. The video player's own slider remains local.
        var receiver=O.FindObjectsOfType<Yamadev.YamaStream.Controller>(true).Single();
        var data=new SerializedObject(receiver);
        var initial=data.FindProperty("_volume");
        if(initial==null)throw new Exception("Media gain");
        initial.floatValue=Mathf.Min(initial.floatValue,.127f);
        data.ApplyModifiedPropertiesWithoutUndo();
        Bind(receiver);
        var speaker=skip.First(x=>x.name=="Audio Source");
        speaker.volume=Mathf.Min(speaker.volume,.127f);
        Changed(speaker);
        foreach(var bed in new[]{wx.closeWater,wx.breezeAudio,wx.rainAudio,wx.oceanWavesAudio,wx.drizzleDrops,wx.snowWhisper,wx.cricketsAudio,wx.offshoreRumble,wx.thunderSource})
            if(bed)bed.volume=0f;
        var effects=O.FindObjectsOfType<AudioSource>(true).Where(v=>v!=music&&!skip.Contains(v)).OrderBy(v=>v.name).ToArray();
        foreach(var a in effects){
            if(a.clip && !AssetDatabase.GetAssetPath(a.clip).StartsWith(Assets))throw new Exception("Audio routing "+a.name+" "+a.clip.name);
            if(!a.clip && a.playOnAwake)throw new Exception("Blank loop "+a.name);
            Localized(a);
        }
        controls.worldEffects=effects;Bind(controls);
        Bind(wx);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("INLET MUSIC "+music.clip.name+" seconds="+music.clip.length+" effects="+effects.Length+" separate="+skip.Count+" loops="+effects.Count(v=>v.loop));
    }
    static void InstallSwitches(TideLocalViews views){
        var target=UdonSharpEditorUtility.GetBackingUdonBehaviour(views);
        views.soundReadouts=new Text[4];
        int board=0;
        foreach(string id in new[]{"Galley switches","Landing switches"}){
            var p=GameObject.Find(id).GetComponent<RectTransform>();
            var text=p.GetComponentsInChildren<Text>().Single(v=>v.text=="실내 조명");
            text.text="조명과 소리";text.fontSize=62;
            var font=text.font;Changed(text);
            var rows=p.GetComponentsInChildren<Button>();
            if(rows.Length!=8)throw new Exception("Switch bank changed");
            for(int i=0;i<8;i++){
                var row=(RectTransform)rows[i].transform;
                row.sizeDelta=new Vector2(682,100);
                row.anchoredPosition=new Vector2(0,382-114*i);
                Changed(row);
            }
            for(int j=0;j<2;j++){
                string label=j==0?"음악 켬":"효과음 켬";
                var node=new GameObject(j==0?"Piano switch":"Foley switch",typeof(RectTransform),typeof(Image),typeof(Button));
                var rt=(RectTransform)node.transform;
                rt.SetParent(p,false);
                rt.sizeDelta=new Vector2(332,114);rt.anchoredPosition=new Vector2(j==0?-175:175,-539);
                var panel=node.GetComponent<Image>();panel.color=new Color32(48,70,68,255);
                var b=node.GetComponent<Button>();b.targetGraphic=panel;
                b.colors=rows[0].colors;
                b.navigation=new Navigation{mode=Navigation.Mode.None};
                UnityEventTools.AddStringPersistentListener(b.onClick,new UnityAction<string>(target.SendCustomEvent),j==0?"ToggleCabinMusic":"ToggleCabinEffects");
                var title=new GameObject("Local state",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                var tr=title.rectTransform;tr.SetParent(rt,false);
                tr.sizeDelta=new Vector2(322,99);tr.anchoredPosition=Vector2.up*1.5f;
                title.font=font;title.text=label;title.fontSize=51;title.alignment=TextAnchor.MiddleCenter;
                title.color=new Color(1,.806f,.45f);title.raycastTarget=false;title.supportRichText=false;
                views.soundReadouts[2*board+j]=title;
            }
            board++;
        }
    }
}