using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharpEditor;
using VRC.SDKBase;
using JejuCozyLoft;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CabinAudioCheck
{
    const string Key="AcousticCheck";
    static double started;
    static CabinAudioCheck(){EditorApplication.update+=Check;}
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run CabinAudioCheck in a batch editor");
        EditorSceneManager.OpenScene(TideHouse.ScenePath);SessionState.SetInt(Key,1);
        SessionState.SetFloat(Key+"Deadline",(float)EditorApplication.timeSinceStartup+185);
        EditorApplication.EnterPlaymode();
    }
    static void Demand(bool ok,string message){if(!ok)throw new Exception(message);}

    static float sheltered,atSkylight,inside;
    static void Check(){
        int step=SessionState.GetInt(Key,0);
        if(step==0)return;
        try{
            Demand(EditorApplication.timeSinceStartup<SessionState.GetFloat(Key+"Deadline",0),"Audio time out "+step);
            if(!EditorApplication.isPlaying || Networking.LocalPlayer==null || Time.timeSinceLevelLoad<3.2f || Time.timeSinceLevelLoad-started<2.13f)return;
            var v=Object.FindObjectOfType<TideLocalViews>(true);
            var ctrl=UdonSharpEditorUtility.GetBackingUdonBehaviour(v);
            var wx=Object.FindObjectOfType<JejuTimeWeatherController>(true);
            var net=UdonSharpEditorUtility.GetBackingUdonBehaviour(wx);
            var player=Networking.LocalPlayer;var ear=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            float cover=(float)net.GetProgramVariable("cabinCover");
            float depth=(float)net.GetProgramVariable("submergedListener");
            var m=v.cabinMusic;
            var all=new[]{wx.pumpBreath,wx.lineAndFloat,wx.closeWater,wx.breezeAudio,wx.rainAudio,wx.oceanWavesAudio,wx.drizzleDrops,wx.snowWhisper,wx.deepWater,m};
            Demand(all.All(a=>a!=null && a.loop && a.playOnAwake && a.isPlaying && a.clip.loadState==AudioDataLoadState.Loaded),"Audio not running "+string.Join(",",all.Where(s=>!s||!s.isPlaying).Select(s=>s?s.name:"missing")));
            Demand(all.All(a=>a.volume<=.146f),"hot audio "+string.Join(",",all.Where(s=>s.volume>.146f).Select(s=>s.name)));
            Demand(!wx.cricketsAudio && !Object.FindObjectsOfType<AudioSource>(true).Any(s=>s.clip && s.clip.name.Contains("GrassSong")),"meadow");
            Debug.Log($"ACOUSTIC sample {step} head {ear} cover {cover:F3} depth {depth:F3} wind {wx.breezeAudio.volume:F4} pump {wx.pumpBreath.volume:F4} line {wx.lineAndFloat.volume:F4} wash {wx.closeWater.volume:F4} deep {wx.deepWater.volume:F4} music {m.volume:F4} sample {m.timeSamples} rain {wx.rainAudio.volume:F4}");
            if(step==1){
                Demand(cover>.92f && depth<.02f && m.clip.name=="Undertow" && m.volume>0 && !m.mute,"room");
                foreach(var c in new[]{wx.pumpBreath,wx.lineAndFloat}){
                    Demand(c.spatialBlend==1 && c.spatialize && c.maxDistance<4.1f && c.clip.channels==1 && v.worldEffects.Contains(c),"point "+c.name);
                }
                ctrl.SendCustomEvent("ToggleCabinEffects");
                Demand(wx.closeWater.mute && wx.pumpBreath.mute && wx.lineAndFloat.mute && !m.mute,"mute FX");
                ctrl.SendCustomEvent("ToggleCabinEffects");
                ctrl.SendCustomEvent("ToggleCabinMusic");
                Demand(!wx.closeWater.mute && !wx.pumpBreath.mute && !wx.lineAndFloat.mute && m.mute,"mute BGM");
                ctrl.SendCustomEvent("ToggleCabinMusic");
                m.timeSamples=m.clip.samples-20800;
                sheltered=wx.breezeAudio.volume;inside=wx.closeWater.volume;
                player.TeleportTo(new Vector3(-4.594f,.736f,2.466f),Quaternion.identity);
            }else if(step==2){
                Demand(m.timeSamples<m.clip.frequency*7 && m.timeSamples>0 && !m.mute,"music loop");
                Demand(cover<.06f && wx.breezeAudio.volume>sheltered*4 && wx.pumpBreath.volume>.004f && wx.closeWater.volume>inside*2,"west cabin wall");
                player.TeleportTo(new Vector3(.958f,3.552f,-.901f),Quaternion.identity);
            }else if(step==3){
                Demand(cover<.08f,"terrace cover");
                atSkylight=wx.closeWater.volume;
                player.TeleportTo(new Vector3(.18f,3.573f,2.61f),Quaternion.identity);
            }else if(step==4){
                Demand(cover>.95f && wx.closeWater.volume<atSkylight*.48f && wx.pumpBreath.volume<.002f,"sleeping room");
                player.TeleportTo(new Vector3(5.745f,.736f,4.03f),Quaternion.identity);
            }else if(step==5){
                Demand(cover<.05f && wx.lineAndFloat.volume>.009f && wx.closeWater.volume>atSkylight*2.1f,"starboard");
                var ladder=Object.FindObjectsOfType<TideDive>().Single(x=>x.name=="바닷속으로");
                UdonSharpEditorUtility.GetBackingUdonBehaviour(ladder).Interact();
            }else if(step==6){
                Demand(depth>.96f && wx.deepWater.volume>.021f && wx.closeWater.volume<.006f && wx.pumpBreath.volume<.001f,"Dive");
                Debug.Log("ACOUSTIC_OK stereo loops, BGM wrap, FX mute, cabin, west plant, terrace, bedroom, line and dive");
                SessionState.SetInt(Key,0);EditorApplication.ExitPlaymode();EditorApplication.Exit(0);return;
            }
            started=Time.timeSinceLevelLoad;SessionState.SetInt(Key,step+1);
        }catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key,0);EditorApplication.Exit(1);}
    }
}
