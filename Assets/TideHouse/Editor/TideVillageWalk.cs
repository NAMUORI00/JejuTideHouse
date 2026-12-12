using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;

public static partial class TideHouse
{
    [MenuItem("Tide House/Fit inland village paths")]
    public static void FitInlandStreets(){
        var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath)return;
        var land=GameObject.Find(MainlandName).transform;
        if(land.Find("Seolchon inland roads"))return;
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var surface=new VillageSurface();
        string dir=Root+"Materials/";
        var mat=VillageSurface.Palette(wx,dir);
        var terrain=land.Find("Basalt littoral, oreum and Hallasan").gameObject;
        var sample=terrain.AddComponent<MeshCollider>();
        var routes=new List<Vector3>();
        try{
            sample.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();
            Vector3 On(float x,float z){
                if(!sample.Raycast(new Ray(land.TransformPoint(V(x,140,z)),Vector3.down),out var hit,190))
                    throw new System.Exception("Island grade missing");
                return land.InverseTransformPoint(hit.point)+Vector3.up*.175f;
            }
            float Hill(float x)=>55.35f+1.67f*Mathf.Sin(x*.10f)+6.05f*Bell((x+89)/11);
            // Keep the five house groups on their existing terraces. Climb between them.
            var coast=land.Find("Gamsu coastal road").GetComponent<MeshFilter>().sharedMesh.vertices;
            void Street(List<Vector3> p,bool village){
                float s=0;var axis=p.ToArray();
                Vector3[] prev=null;
                for(int i=0;i<p.Count;i++){
                    var side=IslandDrive.Inland(axis,i);
                    float half=village?2.37f:1.48f;
                    var edge=new Vector3[4];
                    int j=0;
                    foreach(float d in new[]{-half-1.45f,-half,half,half+1.21f}){
                        var a=p[i]+side*d;
                        edge[j++]=On(a.x,a.z);
                    }
                    routes.Add(p[i]);
                    if(!village&&i==0)for(int r=0;r<4;r++)edge[r].y=p[0].y;
                    if(i>0){
                        float e=s+Vector3.Distance(p[i-1],p[i]);
                        surface.Strip(prev[1],prev[2],edge[1],edge[2],village?VillageSurface.Main:VillageSurface.Lane,s,e,-half,half);
                        for(int k=1;k<=2;k++){
                            int b=k==1?0:3;
                            var up=Vector3.up*.091f;
                            surface.Curb(prev[k]+up,prev[b]+up,edge[k]+up,edge[b]+up,s,e,1.4f,village?VillageSurface.Town:VillageSurface.Alley);
                        }
                        s=e;
                    }
                    if((village&&i%11==6)||(!village&&i%10==5))
                        surface.Lamp(edge[3],-side,4.27f);
                    prev=edge;
                }
            }
            var main=new List<Vector3>();
            for(int x=-243;x<=267;x+=2)main.Add(On(x,-ShoreDepth(x)-Hill(x)));
            Street(main,true);
            foreach(float origin in new[]{-169f,-136f,-45f,46f,73f,165f}){
                var mouth=Enumerable.Range(0,coast.Length/10).Select(k=>coast[k*10+8]).OrderBy(q=>Mathf.Abs(q.x-origin)).First();
                var branch=new List<Vector3>{mouth};
                for(int i=1;i<=24;i++){
                    float u=i/24f;
                    float x=mouth.x+(origin<0?-1:1)*(3.6f*Mathf.Sin(u*3.14f)+1.68f*u);
                    float depth=Mathf.Lerp(-mouth.z-ShoreDepth(mouth.x),Hill(x)-3.37f,u);
                    branch.Add(On(x,-ShoreDepth(x)-depth));
                }
                Street(branch,false);
            }
            // Leave the road shoulder clear at the western bend.
            var homes=land.GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Jeju Cozy Loft coastal homes"&&Mathf.Abs(f.transform.localPosition.x+93)<1);
            var building=Object.Instantiate(homes.sharedMesh);
            var verts=building.vertices;
            var offset=homes.transform.InverseTransformVector(land.TransformVector(Vector3.back*8.6f));
            for(int i=0;i<verts.Length;i++){
                var q=land.InverseTransformPoint(homes.transform.TransformPoint(verts[i]));
                if(q.x> -71.15f)verts[i]+=offset;
            }
            building.vertices=verts;building.RecalculateBounds();
            homes.sharedMesh=IslandDrive.Save(building,dir+"Sheltered shore cottage.asset");
            EditorUtility.SetDirty(homes);PrefabUtility.RecordPrefabInstancePropertyModifications(homes);
            void Passage(float x,float end){
                var start=Hill(x)-3.67f;
                int count=Mathf.CeilToInt((start-end)/1.25f);
                Vector3 a=default,b=default;
                for(int i=0;i<=count;i++){
                    float u=(float)i/count;
                    float z=-ShoreDepth(x)-Mathf.Lerp(start,end,u);
                    var c=On(x-.92f,z);var d=On(x+.92f,z);
                    if(i==0){c.y+=.091f;d.y+=.091f;}
                    if(i>0){
                        surface.Strip(a,b,c,d,VillageSurface.Alley,i-1,i,0,1.84f);
                        surface.Block((a+c)*.5f-Vector3.up*.235f-Vector3.right*.135f,c-a,Vector3.Distance(a,c)+.04f,.29f,.74f,VillageSurface.Rock);
                    }
                    a=c;b=d;
                }
            }
            Passage(-205,46.6f);Passage(-122,44.6f);Passage(-109,45.2f);Passage(-77,40.6f);
            Passage(-5,49.1f);Passage(22,34.65f);Passage(30,34.6f);Passage(118,48.5f);Passage(129,46.3f);
            Passage(255,34.5f);
            // The tree crowns are grouped by the 24-vertex rings used by CoastalCover.
            var forest=land.Find("Lava shelves and coastal windbreaks").GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(forest.sharedMesh);var v=mesh.vertices;var keep=new bool[v.Length/24];
            for(int n=0;n<keep.Length;n++){
                var c=Vector3.zero;for(int j=0;j<8;j++)c+=v[24*n+j]/8;
                keep[n]=!routes.Any(p=>Mathf.Abs(c.x-p.x)<4.35f&&Mathf.Abs(c.z-p.z)<4.45f);
            }
            var tri=mesh.triangles;
            mesh.triangles=Enumerable.Range(0,tri.Length/3).Where(i=>keep[tri[i*3]/24]).SelectMany(i=>new[]{tri[i*3],tri[i*3+1],tri[i*3+2]}).ToArray();
            forest.sharedMesh=IslandDrive.Save(mesh,dir+"Inland woodland verges.asset");EditorUtility.SetDirty(forest);
            surface.Build("Seolchon inland roads",dir,land,mat,surface.lamps);
            Debug.Log("INLAND streets "+routes.Count+" spans, "+surface.lamps.Count+" lanterns");
            UdonSharpEditorUtility.CopyProxyToUdon(wx);EditorUtility.SetDirty(wx);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
            EditorSceneManager.MarkSceneDirty(scene);
        }finally{Object.DestroyImmediate(sample);}
    }
}
