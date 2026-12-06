using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Core;
using VRC.SDK3.Editor;
using VRC.SDK3.Components;
using VRC.SDKBase.Editor.Api;

public static class TideFirstUpload
{
    const string Folder="Library/TideWorldListing";
    const string Title="Korea Island Tide House";
    const string Description="Spend the night in a floating house off Jeju Island, South Korea. Take a window seat as rain crosses the sea and a lighthouse beam sweeps the coast. When the sky clears, step onto the terrace to see the Milky Way above the fishing boats. A ladder off the deck leads to a quiet reef where moon jellies drift over softly glowing coral.";
    static void State(string s) => File.AppendAllText(Folder+"/status.txt",DateTime.UtcNow.ToString("O")+" "+s+"\n");
    [InitializeOnLoadMethod]
    static void Install() { EditorApplication.update+=RunOnce; }
    static void RunOnce()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(!File.Exists(Folder+"/submit.once"))return;
        EditorApplication.update-=RunOnce;
        File.Move(Folder+"/submit.once",Folder+"/in-progress");
        Submit();
    }
    static async void Submit()
    {
        try {
            State("Starting");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=TideHouse.ScenePath || scene.isDirty)throw new Exception("Active scene differs or has unsaved edits");
            scene=EditorSceneManager.OpenScene(TideHouse.ScenePath);
            var descriptor=UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>();
            var pm=descriptor.GetComponent<PipelineManager>();
            if(descriptor.capacity!=10 || !string.IsNullOrEmpty(pm.blueprintId))throw new Exception("Expected the 10-person unassociated scene");
            var thumb=Path.GetFullPath("Previews/Korea-Island-Tide-House.png");
            if(!File.Exists(thumb))throw new Exception("Missing thumbnail");
            WorldBuilderSessionState.WorldName=Title;WorldBuilderSessionState.WorldDesc=Description;
            WorldBuilderSessionState.WorldCapacity=10;WorldBuilderSessionState.WorldRecommendedCapacity=10;
            WorldBuilderSessionState.WorldThumbPath=thumb;
            EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            var panel=EditorWindow.GetWindow<VRCSdkControlPanel>();
            panel.Show();panel.Focus();VRCSdkControlPanel.InitAccount();
            for(int i=0;i<600&&!APIUser.IsLoggedIn;i++){
                if(i==24)State("Waiting for SDK account sign-in");
                await Task.Delay(500);
            }
            if(!APIUser.IsLoggedIn)throw new Exception("SDK authentication required");
            if(!APIUser.CurrentUser.canPublishWorlds)throw new Exception("Account lacks world upload permission");
            if(!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder))throw new Exception("World builder unavailable");
            var sdk=(VRCSdkControlPanelWorldBuilder)builder;
            if(!sdk.IsValidBuilder(out string issue))throw new Exception(issue);
            string id=null;
            builder.OnSdkBuildStart+=(_,__)=>State("Building signed world bundle");
            builder.OnSdkUploadStart+=(_,__)=>State("Uploading to VRChat");
            builder.OnSdkUploadSuccess+=(_,value)=>{id=value;File.WriteAllText(Folder+"/remote-id.txt",value);State("Server created "+value);};
            State("SDK account ready; starting official upload and ownership check");
            var world=new VRCWorld{Name=Title,Description=Description,Capacity=10,RecommendedCapacity=10,Tags=new List<string>()};
            await builder.BuildAndUpload(world,signature:null,thumbnailPath:thumb);
            if(string.IsNullOrWhiteSpace(id))throw new Exception("Upload returned without a success ID");
            if(pm.blueprintId!=id)throw new Exception("Scene ID differs from uploaded world");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var remote=await VRCApi.GetWorld(id,true);
            if(remote.ID!=id || remote.AuthorId!=APIUser.CurrentUser.id || remote.Name!=Title || remote.Description!=Description || remote.Capacity!=10 || remote.RecommendedCapacity!=10 || string.IsNullOrEmpty(remote.ImageUrl))throw new Exception("Remote listing verification failed");
            State("Verified "+id+" "+remote.ReleaseStatus+" "+remote.RecommendedCapacity+"/"+remote.Capacity+" image present");
        }
        catch(Exception e){State("Stopped: "+e.GetType().Name+" "+e.Message.Split('\n')[0].Split('?')[0]);}
    }
}
