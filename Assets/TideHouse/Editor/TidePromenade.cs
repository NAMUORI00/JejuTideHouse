using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public static partial class TideHouse
{
    [MenuItem("Tide House/Seat the promenade lights and kerb stones")]
    public static void SeatPromenade()
    {
        if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Select the island house scene");
        var island=GameObject.Find(MainlandName).transform;
        Mesh Find(string name)=>island.Find(name).GetComponent<MeshFilter>().sharedMesh;
        var furniture=Find("Gamsu shore lights and rail");
        if(AssetDatabase.GetAssetPath(furniture)!=Root+"Models/Shore lanterns and seawall.asset")
            throw new InvalidOperationException("Original shore lighting mesh required");
        ShoreDistrict.SeatLights(Find("Gamsu coastal road"),Find("Hamdeok wave parapet"),furniture);
    }

    sealed partial class ShoreDistrict
    {
        // Preserve lamp and light-map centres as well as all three draw calls.
        // Both the curb and the wave wall are sampled from the final road mesh.
        public static void SeatLights(Mesh lane,Mesh parapet,Mesh lights)
        {
            var q=new Promenade();
            q.Course(lane,parapet);
            for(int j=0;j<22;j++){
                float x=j*17.65f-186;
                var side=ToSea(x);
                var o=Road(x)+side*3.51f;
                var head=o+up*(4.622f+.18f*Sin(j*5.2f))-side*1.047f;
                var beacon=Source(j);
                if((new Vector2(head.x-beacon.x,head.z-beacon.y)).sqrMagnitude>1e-7f)
                    throw new InvalidOperationException("Source and reflection have parted");
                q.Lamp(o,side,head,j);
            }
            var axis=new Vector3[393];
            for(int i=0;i<axis.Length;i++)axis[i]=Road(193-i);
            int posts=0;
            for(int i=3;i<axis.Length;i+=3){
                if(Abs(axis[i].x+53)<4)continue;
                var curb=axis[i]-IslandDrive.Inland(axis,i)*(IslandDrive.Kerb+.18f);
                q.Post(curb,posts++);
            }
            if(posts!=127||q.body.vertices.Count>60000)
                throw new InvalidOperationException("Check the pier gap and batch size");
            if(q.body.Save("Shore lanterns and seawall")!=lights)
                throw new InvalidOperationException("Changed promenade mesh reference");
            AssetDatabase.SaveAssetIfDirty(lights);
            Debug.Log("TIDE_PROMENADE posts="+posts+" lamp sources=22 wall lights="+q.steps+
                " drains="+q.grates+" triangles="+q.body.triangles.Count/3);
        }
        sealed class Promenade
        {
            public readonly ReefMesh body=new ReefMesh();
            public int steps,grates;
            readonly Color paint=new Color(.132f,.163f,.178f,.45f);
            readonly Color iron=new Color(.055f,.066f,.075f,.45f);
            readonly Color satin=new Color(.345f,.336f,.267f,.45f);
            readonly Color brass=new Color(.497f,.299f,.124f,.45f);
            readonly Color fire=new Color(.819f,.491f,.143f,.45f);
            readonly Color ivory=new Color(.804f,.685f,.469f,.45f);
            readonly Color cold=new Color(.6f,.823f,1,.45f);
            readonly Color clay=new Color(.367f,.047f,.028f,.45f);
            void Vertex(Vector3 p,Color c,float glow)=>body.Add(p,c,new Vector2(-1420,glow));
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float glow){
                int n=body.vertices.Count;
                Vertex(a,color,glow);Vertex(b,color,glow);Vertex(c,color,glow);Vertex(d,color,glow);
                body.triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            // The basis is always right handed, including on the return bends.
            void Block(Vector3 p,Vector3 along,Vector3 sky,float width,float height,float depth,Color c,float glow=0){
                var x=along.normalized*width;
                var z=Vector3.Cross(along,sky).normalized*depth;
                var y=Vector3.Cross(z,x).normalized*height;
                var a=p-(x+y+z)*.5f;
                Quad(a,a+x,a+x+z,a+z,c,glow);
                Quad(a+y,a+y+z,a+y+z+x,a+y+x,c,glow);
                Quad(a,a+y,a+y+x,a+x,c,glow);
                Quad(a+z,a+z+x,a+z+x+y,a+z+y,c,glow);
                Quad(a,a+z,a+z+y,a+y,c,glow);
                Quad(a+x,a+x+y,a+x+z+y,a+x+z,c,glow);
            }
            void Turn(Vector3 p,Vector3 direction,int n,params (float y,float r,Color c,float glow)[] rings){
                var d=direction.normalized;
                var a=Vector3.Cross(d,Abs(d.y)<.9f?up:Vector3.forward).normalized;
                var b=Vector3.Cross(d,a);
                Vector3 Point(int r,int j){
                    float t=2*PI*j/n;
                    return p+d*rings[r].y+(a*Cos(t)+b*Sin(t))*rings[r].r;
                }
                for(int k=0;k<rings.Length;k++){
                    int t=body.vertices.Count;
                    for(int j=0;j<n;j++)Vertex(Point(k,j),rings[k].c,rings[k].glow);
                    if(k==0)continue;
                    for(int j=0;j<n;j++){
                        int u=t+j,v=t+(j+1)%n;
                        body.triangles.AddRange(new[]{u-n,v-n,v,u-n,v,u});
                    }
                }
                int last=rings.Length-1;
                for(int s=0;s<2;s++){
                    int k=s==0?0:last;
                    int t=body.vertices.Count;
                    for(int j=0;j<n;j++)Vertex(Point(k,j),rings[k].c,rings[k].glow);
                    for(int j=1;j<n-1;j++)body.triangles.AddRange(s==1?new[]{t,t+j,t+j+1}:new[]{t,t+j+1,t+j});
                }
            }
            public void Post(Vector3 p,int i){
                var tint=i%13==3?clay:i%5==0?iron:paint;
                Turn(p,up,8,(.063f,.097f,iron,0),(.107f,.097f,iron,0),(.146f,.065f,paint,0),
                    (.162f,.062f,tint,0),(.591f,.061f,tint,0),(.622f,.062f,brass,.014f),
                    (.633f,.064f,ivory,.126f),(.677f,.064f,ivory,.126f),(.689f,.062f,brass,.03f),
                    (.704f,.062f,tint,0),(.752f,.061f,tint,0),(.769f,.048f,satin,0));
            }
            public void Lamp(Vector3 p,Vector3 sea,Vector3 head,int j){
                var along=Vector3.Cross(up,sea).normalized;
                var k=head+sea*1.047f;
                float h=k.y-p.y;
                Turn(p,up,10,(.052f,.189f,iron,0),(.137f,.189f,iron,0),(.174f,.153f,satin,0),
                    (.223f,.145f,paint,0),(.545f,.112f,paint,0),(.583f,.099f,brass,.016f),
                    (.605f,.094f,paint,0),(h-.46f,.059f,paint,0),(h-.435f,.07f,satin,.022f),
                    (h-.366f,.07f,paint,0),(h+.164f,.069f,paint,0),(h+.213f,.035f,brass,0));
                foreach(int sign in new[]{-1,1}){
                    var bolt=p+along*(.142f*sign)+up*.141f;
                    Turn(bolt,up,6,(-.013f,.026f,iron,0),(.042f,.022f,satin,0));
                }
                var top=k+up*.089f;
                Turn(top,-sea,8,(-.033f,.058f,paint,0),(.741f,.043f,paint,0));
                var joint=k-up*.378f;
                var brace=top-sea*.584f-joint;
                Turn(joint,brace,6,(0,.026f,satin,0),(brace.magnitude,.022f,satin,0));
                Block(head+up*.102f,along,up,.378f,.114f,.768f,iron);
                Block(head+up*.172f,along,up,.302f,.051f,.674f,paint);
                Block(head+up*.049f,along,up,.359f,.026f,.723f,satin);
                Block(head,along,up,.296f,.096f,.637f,j%4==1?cold:ivory,1.22f);
                foreach(int k0 in new[]{-1,1}){
                    var rib=head+sea*(k0*.146f);
                    Block(rib,along,up,.311f,.116f,.018f,paint);
                }
            }
            void Drain(Vector3 p,Vector3 tangent,Vector3 normal){
                Block(p+normal*.001f,tangent,normal,.522f,.019f,.191f,iron);
                Block(p+normal*.011f,tangent,normal,.488f,.008f,.162f,new Color(.014f,.018f,.023f,.45f));
                for(int j=-4;j<=4;j++){
                    var bar=p+tangent*(.054f*j)+normal*.017f;
                    Block(bar,tangent,normal,.021f,.010f,.173f,paint);
                }
                grates++;
            }
            void Recess(Vector3 p,Vector3 tangent,Vector3 vertical){
                // The face seen from the promenade is the inland side.
                var face=Vector3.Cross(tangent,vertical).normalized;
                Block(p,tangent,vertical,.364f,.14f,.061f,iron);
                Block(p+face*.032f,tangent,vertical,.294f,.079f,.022f,satin);
                Block(p+face*.045f,tangent,vertical,.247f,.048f,.015f,fire,.573f);
                Block(p+face*.026f+vertical*.064f,tangent,vertical,.373f,.024f,.071f,paint);
                steps++;
            }
            public void Course(Mesh lane,Mesh wall){
                var a=lane.vertices;var b=wall.vertices;
                if(a.Length!=b.Length||a.Length%10!=0||a.Length<4000)throw new InvalidOperationException("Road cross section");
                var track=new Vector2[a.Length];var coping=new Vector2[b.Length];
                float run=0,kerb=0,foot=0,nextDrain=6.95f,nextLamp=4.9f;
                for(int i=0;i<a.Length;i+=10){
                    Vector3 Middle(int index)=>(a[index+4]+a[index+5])*.5f;
                    if(i!=0){
                        run+=Vector3.Distance(Middle(i),Middle(i-10));
                        kerb+=Vector3.Distance(a[i+2],a[i-8]);
                        foot+=Vector3.Distance(b[i+8],b[i-2]);
                    }
                    for(int k=0;k<10;k++){
                        track[i+k]=new Vector2(k<=2?kerb:run,Vector3.Distance(a[i+k],k<=2?a[i+2]:Middle(i)));
                        coping[i+k]=new Vector2(foot,b[i+k].y-Middle(i).y);
                    }
                    if(i==0||Abs(a[i+2].x+53)<5.7f)continue;
                    if(kerb>nextDrain){
                        var side=(a[i+5]-a[i+4]).normalized;
                        var axis=(a[i+4]-a[i-6]).normalized;
                        var normal=Vector3.Cross(side,axis).normalized;
                        if(normal.y<.95f)throw new InvalidOperationException("Drain surface");
                        var p=Vector3.Lerp(a[i+4],a[i-6],.5f)+side*.294f;
                        Drain(p,axis,normal);
                        nextDrain=kerb+17.1f;
                    }
                    if(foot>nextLamp){
                        var axis=(b[i+8]-b[i-2]).normalized;
                        var top=Vector3.Lerp(b[i+8],b[i-2],.5f);
                        var bottom=Vector3.Lerp(b[i+9],b[i-1],.5f);
                        Recess(Vector3.Lerp(bottom,top,.427f),axis,(top-bottom).normalized);
                        nextLamp=foot+14.76f;
                    }
                }
                lane.uv=track;wall.uv=coping;
                EditorUtility.SetDirty(lane);EditorUtility.SetDirty(wall);
                AssetDatabase.SaveAssetIfDirty(lane);AssetDatabase.SaveAssetIfDirty(wall);
            }
        }
    }
}
