using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
public static partial class TideHouse{
    sealed partial class ShoreDistrict{
        readonly List<Vector3> doors=new List<Vector3>();
        readonly List<Vector3> shoulders=new List<Vector3>();
        readonly Shell ways=new Shell();
        bool ClearLine(Vector3 a,Vector3 b){
            var run=b-a;
            foreach(var site in plan){
                float near=0,far=1;
                var q=a-site.center-site.z*.46f;
                bool Cross(Vector3 axis,float width){
                    float start=Vector3.Dot(q,axis),d=Vector3.Dot(run,axis);
                    if(Abs(d)<.0001f)return Abs(start)<=width;
                    float t=(-width-start)/d,u=(width-start)/d;
                    near=Max(near,Min(t,u));far=Min(far,Max(t,u));
                    return far>=near;
                }
                if(Cross(site.x,site.w+.638f)&&Cross(site.z,site.d+1.383f))return false;
            }
            return true;
        }
        // Visibility graph around each local group of seven footprints. Connect
        // gates to actual kerb vertices and reuse shorter, shared approach lanes.
        List<Vector3> Link(int id){
            var site=plan[id];
            var p=doors[id];
            var nodes=new List<Vector3>{p};
            foreach(var h in plan){
                if(Vector2.Distance(Map(p),Map(h.center))>34)continue;
                foreach(int j in new[]{-1,1})foreach(int k in new[]{-1,1}){
                    var q=h.Point(j*(h.w+.899f),0,.46f+k*(h.d+1.73f));
                    if(plan.All(t=>t.Boundary(q)>.439f))
                        nodes.Add(On(q)+up*.152f);
                }
            }
            int n=nodes.Count;
            foreach(var e in exits)if(Vector2.Distance(Map(e),Map(p))<52f)nodes.Add(e);
            var done=new bool[nodes.Count];
            float Score(Vector3 a,Vector3 b){
                float dy=Abs(a.y-b.y);
                return Vector2.Distance(Map(a),Map(b))+1.15f*dy+.72f;
            }
            var dist=Enumerable.Repeat(100000f,nodes.Count).ToArray();
            var via=Enumerable.Repeat(-1,nodes.Count).ToArray();
            dist[0]=0;
            for(int k=0;k<nodes.Count;k++){
                int best=-1;
                for(int j=0;j<nodes.Count;j++)
                    if(!done[j]&&dist[j]<90000&&(best<0||dist[j]<dist[best]))best=j;
                if(best<0)break;
                if(best>=n){
                    var path=new List<Vector3>();
                    while(best>=0){path.Add(nodes[best]);best=via[best];}
                    path.Reverse();return path;
                }
                done[best]=true;
                for(int j=1;j<nodes.Count;j++){
                    if(done[j])continue;
                    float score=dist[best]+Score(nodes[best],nodes[j]);
                    if(score>=dist[j]||!ClearLine(nodes[best],nodes[j]))continue;
                    via[j]=best;dist[j]=score;
                }
            }
            throw new Exception("No lane to door "+id+" at "+p);
        }
        int linkCount,stepsDown;
        float linksLength;
        void Setts(int id,List<Vector3> path){
            var site=plan[id];
            var axis=site.z;
            var light=Color.Lerp(Ink(123,130,119),Ink(173,153,125),(id*19%11)/11f);
            var rock=Color.Lerp(Ink(44,55,58),Ink(79,74,69),(id*29%13)/13f);
            float half=.578f+.079f*(id%4);
            // Fit the last course below the lowest tread so the doorstep cannot float.
            var at=path[0];var landing=at-axis*.954f;
            landing.y=On(landing).y+.086f;
            path.Insert(0,landing);
            var samples=new List<Vector3>{landing};
            for(int k=1;k<path.Count;k++){
                var p=path[k-1];var q=path[k];
                float ds=Vector2.Distance(Map(p),Map(q));if(ds<.091f)continue;
                linksLength+=ds;
                int n=Max(1,CeilToInt(ds/1.13f));
                var f=Vector3.ProjectOnPlane(q-p,up).normalized;
                var r=Vector3.Cross(up,f);
                for(int j=1;j<=n;j++){
                    float t=j/(float)n;
                    var mid=Vector3.Lerp(p,q,t);
                    float ground=Max(On(mid).y,On(mid+r*half).y,On(mid-r*half).y);
                    float raised=Max(Lerp(p.y,q.y,t)-.49f,ground+.13f);
                    float endFade=1-SmoothStep(0,1,InverseLerp(.0f,.34f,t));
                    float startFade=SmoothStep(0,1,InverseLerp(.48f,1,t));
                    mid.y=Max(raised,mid.y*Min(1,endFade+startFade));
                    if(j==n)mid.y=q.y+.016f;
                    samples.Add(mid);
                    shoulders.Add(mid);
                    if(k>=2&&j<n-1&&j>=2)exits.Add(mid);
                }
            }
            linkCount++;
            // Muted mineral pavers, shallow stone margins, and short basalt returns.
            Vector3 lastLeft=landing-site.x*half,lastRight=landing+site.x*half;
            int side=id%2==0?1:-1;
            for(int k=1;k<samples.Count;k++){
                var p=samples[k-1];var q=samples[k];
                var t0=Vector3.ProjectOnPlane(q-p,up).normalized;
                var t1=k<samples.Count-1?Vector3.ProjectOnPlane(samples[k+1]-q,up).normalized:t0;
                var f=(t0+t1).normalized;
                if(f.sqrMagnitude<.2f)f=t0;
                var r=Vector3.Cross(up,f)*half*Min(1.247f,1f/Max(.5f,Vector3.Dot(t0,f)));
                var left=q-r;var right=q+r;
                float ds=Vector2.Distance(Map(q),Map(p));
                float camber=Abs(p.y-q.y)/Max(.0001f,ds);
                int count=camber>.23f&&ds>.36f?Clamp(CeilToInt(Abs(q.y-p.y)/.192f),2,11):1;
                if(count>1)stepsDown+=count;
                for(int j=0;j<count;j++){
                    float a=j/(float)count,b=(j+1f)/count;
                    var l0=Vector3.Lerp(lastLeft,left,a);var r0=Vector3.Lerp(lastRight,right,a);
                    var l1=Vector3.Lerp(lastLeft,left,b);var r1=Vector3.Lerp(lastRight,right,b);
                    var x=l1;var y=r1;
                    if(count>1){
                        x.y=l0.y;y.y=r0.y;
                        ways.Quad(x,y,r1,l1,rock,1);
                    }
                    ways.Quad(l0,x,y,r0,light,6,j);
                    var drop=up*Max(.419f,Abs(q.y-p.y)+.31f);
                    ways.Quad(l0-drop,x-drop,x,l0,rock,1);
                    ways.Quad(y-drop,r0-drop,r0,y,rock,1);
                }
                if(k>=3&&k<=samples.Count-3&&k<=8&&ds>.56f){
                    var a=side>0?lastLeft:lastRight;
                    var b=side>0?left:right;
                    var off=Vector3.Cross(up,t0)*(-side*.206f);
                    if(!plan.Any(s=>s.Boundary(a+off)<.37f||s.Boundary(b+off)<.37f)){
                        float h=.42f+.079f*((id+k/5)%4);
                        var foot=(a+b)*.5f+off;
                        float top=Max(a.y,b.y)+h;
                        foot.y=Min(On(foot).y,Min(a.y,b.y))-.31f;
                        var along=Vector3.ProjectOnPlane(b-a,up)*.517f;
                        ways.Solid(foot,along,up*(top-foot.y),Vector3.Cross(t0,up)*.161f,rock,1);
                        foot.y=top;
                        ways.Solid(foot,along,up*.076f,Vector3.Cross(t0,up)*.193f,mortar);
                        shoulders.Add(foot);
                    }
                }
                lastLeft=left;lastRight=right;
            }
        }
        void Gateways(Material finish){
            var order=Enumerable.Range(0,plan.Length).OrderBy(i=>exits.Min(v=>Vector3.Distance(v,doors[i])));
            foreach(int i in order)Setts(i,Link(i));
            foreach(var q in shoulders)landUse.Mark(q,.71f);
            Put("Garden lanes",ways.Bake(),finish);
            Debug.Log("DOORS connected="+linkCount+" length="+linksLength+" stair treads="+stepsDown);
        }
    }
}
