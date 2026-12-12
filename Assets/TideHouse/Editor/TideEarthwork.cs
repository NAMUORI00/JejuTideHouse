using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
public static partial class TideHouse{
    sealed partial class ShoreDistrict{
        // Separate the road grade from the slope of the oreum. The old cross
        // sections simply sampled mountain height on both sides of the road.
        sealed class Contour{
            public Vector3[] line,beach,ridge;
            public int beachAt,ridgeAt;
            public bool high;
            public float Half=>high?2.37f:1.48f;
            public float Back=>high?1.45f:1.12f;
            public float Front=>high?1.21f:1.11f;
            public Vector3 Side(int i)=>IslandDrive.Inland(line,i);
            public Vector3 Edge(int i,float x)=>line[i]+x*Side(i)+up*(x*(high?-.018f:.014f));
        }
        sealed class Span{
            public Vector3 a,b;
            public Vector2 start,run;
            public float inv,edge;
            public Span(Vector3 p,Vector3 q,float width){
                a=p;b=q;start=Map(p);run=Map(q)-Map(p);inv=1/Max(.0001f,run.sqrMagnitude);edge=width;
            }
            public float Distance(Vector2 p,out float y){
                float t=Clamp01(Vector2.Dot(p-start,run)*inv);
                y=Lerp(a.y,b.y,t);
                return (p-(start+run*t)).magnitude-edge;
            }
        }
        readonly List<Contour> lanes=new List<Contour>();
        readonly Dictionary<Vector2Int,List<Span>> cuts=new Dictionary<Vector2Int,List<Span>>();
        static Vector2Int Tile(Vector3 p)=>new Vector2Int(FloorToInt(p.x/16),FloorToInt(p.z/16));
        static float Ridge(float x)=>55.35f+1.67f*Sin(x*.10f)+6.05f*Bell((x+89)/11);
        Contour Design(List<Vector3> guides,bool high,float grade){
            var lane=new Contour{high=high,line=guides.ToArray()};
            var p=lane.line;int n=p.Length;
            // Fair the survey with a short symmetric kernel, hold the two tie-ins
            // and fit a bounded vertical curve. The walk to the beach is steeper.
            for(int pass=0;pass<(high?9:5);pass++){
                var last=(Vector3[])p.Clone();
                for(int k=1;k<n-1;k++)p[k]=(last[k-1]+last[k]*2+last[k+1])*.25f;
            }
            for(int pass=0;pass<216;pass++){
                for(int j=1;j<n;j++){
                    int i=pass%2==0?j:n-j;
                    float run=Vector2.Distance(Map(p[i-1]),Map(p[i]));
                    float dy=p[i].y-p[i-1].y;
                    float error=dy-Clamp(dy,-run*grade,run*grade);
                    if(!high&&i==1)p[i].y-=error;
                    else if(!high&&i==n-1)p[i-1].y+=error;
                    else{p[i-1].y+=.5f*error;p[i].y-=.5f*error;}
                }
            }
            for(int i=1;i<n;i++){
                var span=new Span(p[i-1],p[i],lane.Half+Max(lane.Back,lane.Front));
                var cell=Tile(p[i]);
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++){
                    var k=cell+new Vector2Int(a,b);
                    if(!cuts.TryGetValue(k,out var bucket))cuts.Add(k,bucket=new List<Span>());
                    bucket.Add(span);
                }
            }
            lanes.Add(lane);return lane;
        }
        void DrawContours(){
            var p=new List<Vector3>();
            for(int x=-243;x<=267;x+=2){
                var q=On(V(x,0,-ShoreDepth(x)-Ridge(x)));
                q.y-=.38f;
                // Shallow saddles at the heads of the six sea lanes. This keeps
                // grades manageable without crossing through neighbouring lots.
                foreach(float crest in new[]{-171f,-138f,-47f,47f,75f,167f})
                    q.y=Min(q.y,7.88f+.087f*Max(0,Abs(x-crest)-3.65f));
                p.Add(q);
            }
            var high=Design(p,true,.101f);
            var curb=island.Find("Gamsu coastal road").GetComponent<MeshFilter>().sharedMesh.vertices;
            var beach=Enumerable.Range(0,curb.Length/10).Select(i=>curb[i*10+8]).ToArray();
            var ridge=Enumerable.Range(0,high.line.Length).Select(i=>high.Edge(i,high.Half+high.Front)+up*.1f).ToArray();
            foreach(float origin in new[]{-169f,-136f,-45f,46f,73f,165f}){
                int startAt=Enumerable.Range(0,beach.Length).OrderBy(k=>Abs(beach[k].x-origin)).First();
                var start=beach[startAt];
                float xEnd=origin+Sign(origin)*1.89f;
                int j=Enumerable.Range(1,high.line.Length-2).OrderBy(k=>Abs(high.Edge(k,high.Half+high.Front).x-xEnd)).First();
                var finish=ridge[j]+up*.013f;
                p.Clear();p.Add(start+up*.013f);
                float chord=Vector2.Distance(Map(start),Map(finish));
                int count=Max(22,CeilToInt(chord/1.443f));
                for(int k=1;k<count;k++){
                    float u=k/(float)count;
                    var q=Vector3.Lerp(start,finish,u);
                    q.x+=Sign(origin)*3.42f*Sin(u*PI);
                    float slope=u-.134f*Sin(2*PI*u)/(2*PI);
                    q.y=Lerp(start.y+.013f,finish.y,slope);
                    p.Add(q);
                }
                p.Add(finish);var ramp=Design(p,false,.148f);
                ramp.beach=beach;ramp.ridge=ridge;ramp.beachAt=startAt;ramp.ridgeAt=j;
            }
        }
        float Offset(Vector3 p,bool borderOnly){
            if(!cuts.TryGetValue(Tile(p),out var region))return 0;
            float y=p.y;Vector2 pt=Map(p);
            foreach(var seg in region){
                float d=seg.Distance(pt,out float h);
                if(borderOnly){
                    if(d<3.9f&&p.y>h-1.44f)return 1;
                    continue;
                }
                if(d>3.75f||p.y<h-.372f)continue;
                float k=SmoothStep(0,1,InverseLerp(.81f,3.75f,d));
                y=Min(y,Lerp(h-.372f,p.y,k));
            }
            return borderOnly?0:y-p.y;
        }

        // Preserve exact samples outside the work area. Subdivide only relief
        // triangles touched by a cut, with shared heights along the old contour.
        void CutRelief(){
            var mf=relief.GetComponent<MeshFilter>();
            var src=mf.sharedMesh;var pos=src.vertices;var old=src.triangles;
            var palette=src.colors;var profile=src.uv;
            var v=new List<Vector3>(pos);var rgb=new List<Color>(palette);var uv=new List<Vector2>(profile);
            var tris=new List<int>();
            var split=new bool[old.Length/3];
            var touching=new HashSet<int>();
            for(int i=0;i<old.Length;i+=3){
                var a=pos[old[i]];var b=pos[old[i+1]];var c=pos[old[i+2]];
                if(Max(a.z,b.z,c.z)<-310||Min(a.z,b.z,c.z)>-120||Min(a.x,b.x,c.x)>283||Max(a.x,b.x,c.x)<-263)continue;
                bool near=false;
                for(int r=0;r<=4&&!near;r++)for(int s=0;s<=4-r&&!near;s++){
                    near=Offset(a+((b-a)*r+(c-a)*s)/4f,true)>.5f;
                }
                if(!near)continue;
                split[i/3]=true;
                touching.Add(old[i]);touching.Add(old[i+1]);touching.Add(old[i+2]);
            }
            for(int i=0;i<v.Count;i++){
                var q=v[i];q.y+=Offset(q,false);v[i]=q;
                var s=uv[i];s.y=q.y;uv[i]=s;
            }
            // Keep a single vertex at each old/shared edge so the interpolated
            // terrain remains continuous across the new retaining walls.
            var cache=new Dictionary<Vector3Int,int>();
            int Sample(int a,int b,int c,int n,int j,int k){
                if(j==0&&k==0)return a;if(j==n)return b;if(k==n)return c;
                int r=n-j-k;
                bool rim=j==0||k==0||r==0;
                Vector3Int key=default;
                if(rim){
                    int l=j==0?a:r==0?b:a,h=j==0?c:r==0?c:b,step=j==0||r==0?k:j;
                    key=l<h?new Vector3Int(l,h,step):new Vector3Int(h,l,n-step);
                    if(cache.TryGetValue(key,out int saved))return saved;
                }
                var q=(pos[a]*r+pos[b]*j+pos[c]*k)/n;
                q.y+=Offset(q,false);
                int id=v.Count;
                v.Add(q);rgb.Add((palette[a]*r+palette[b]*j+palette[c]*k)/n);
                var chart=(profile[a]*r+profile[b]*j+profile[c]*k)/n;chart.y=q.y;uv.Add(chart);
                if(rim)cache.Add(key,id);
                return id;
            }
            const int res=6;
            var grid=new int[res+1,res+1];
            for(int i=0;i<old.Length;i+=3){
                int a=old[i],b=old[i+1],c=old[i+2];
                if(!split[i/3]&&!touching.Contains(a)&&!touching.Contains(b)&&!touching.Contains(c)){
                    tris.Add(a);tris.Add(b);tris.Add(c);continue;
                }
                if(!split[i/3]){
                    // Stitch the refined diagonal to its original neighbours.
                    int center=Sample(a,b,c,3,1,1);
                    int[] order={a,b,c,a,b};
                    for(int l=0;l<3;l++){
                        int last=order[l];
                        for(int j=1;j<=res;j++){
                            int id=Sample(order[l],order[l+1],order[l+2],res,j,0);
                            tris.Add(last);tris.Add(id);tris.Add(center);last=id;
                        }
                    }
                    continue;
                }
                for(int r=0;r<=res;r++)for(int s=0;s<=res-r;s++)grid[r,s]=Sample(a,b,c,res,r,s);
                for(int r=0;r<res;r++)for(int s=0;s<res-r;s++){
                    tris.Add(grid[r,s]);tris.Add(grid[r+1,s]);tris.Add(grid[r,s+1]);
                    if(s<res-r-1){tris.Add(grid[r+1,s]);tris.Add(grid[r+1,s+1]);tris.Add(grid[r,s+1]);}
                }
            }
            var m=new Mesh{name="Contoured island grade"};
            if(v.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetTriangles(tris,0);m.SetUVs(0,uv);m.SetColors(rgb);m.RecalculateNormals();
            relief.sharedMesh=null;
            mf.sharedMesh=IslandDrive.Save(m,Dir+m.name+".asset");EditorUtility.SetDirty(mf);
            relief.sharedMesh=mf.sharedMesh;Physics.SyncTransforms();
            Debug.Log("TERRAIN CUT "+split.Count(z=>z)+" faces worked, net "+((tris.Count-old.Length)/3));
        }

        // Interpolate along the measured kerb, not along a chord perpendicular
        // to the branch. Keep a small lap on the far side of the joint.
        static Vector3 Seam(Vector3[] path,int at,float span,Vector3 normal){
            int side=span<0?-1:1;
            float distance=Abs(span);int index=at;
            while(true){
                var a=path[index];var b=path[index+side];
                float width=Vector2.Distance(Map(a),Map(b));
                if(distance<=width)return Vector3.Lerp(a,b,distance/width)+normal*.132f+up*.013f;
                distance-=width;index+=side;
            }
        }
        static Vector3 OnRamp(Contour lane,int j,float d){
            Vector3 q=lane.Edge(j,d);
            if(lane.high)return q;
            int k=lane.line.Length-1;
            bool atShore=j<k/2;
            int near=atShore?0:k;
            float reach=Vector2.Distance(Map(lane.line[j]),Map(lane.line[near]));
            if(reach>6.419f)return q;
            var end=atShore?lane.beach:lane.ridge;
            int at=atShore?lane.beachAt:lane.ridgeAt;
            var normal=IslandDrive.Inland(end,at);
            var link=Seam(end,at,atShore?-d:d,-normal);
            return q+(link-lane.Edge(near,d))*(1-SmoothStep(0,1,reach/6.419f));
        }
        readonly List<Vector3> exits=new List<Vector3>();
        void LayRoads(){
            var surface=new VillageSurface();
            float maxSlope=0,highGrade=0,sideGrade=0,lowClear=100;
            int surfaces=0,cutsHit=0;
            foreach(var lane in lanes){
                float span=lane.Half;
                float odometer=0;
                Vector3[] prev=null;
                for(int j=0;j<lane.line.Length;j++){
                    var curb=new[]{OnRamp(lane,j,-span-lane.Back),OnRamp(lane,j,-span),OnRamp(lane,j,span),OnRamp(lane,j,span+lane.Front)};
                    if(lane.high||Min(j,lane.line.Length-1-j)>6)maxSlope=Max(maxSlope,Abs(curb[1].y-curb[2].y)/(2*span));
                    float height=lane.high?.1f:Lerp(.006f,.089f,SmoothStep(0,1,Min(j,lane.line.Length-1-j)*.51f));
                    bool mouth=lane.high&&lanes.Any(t=>!t.high&&Vector2.Distance(Map(curb[3]),Map(t.line[t.line.Length-1]))<3.62f);
                    if(lane.high&&!mouth)exits.Add(curb[3]+up*height);
                    if(!lane.high&&j>2&&j<lane.line.Length-3){
                        exits.Add(curb[0]+up*height);exits.Add(curb[3]+up*height);
                    }
                    if(j>0){
                        float ds=Vector2.Distance(Map(lane.line[j]),Map(lane.line[j-1]));
                        float grade=Abs(lane.line[j].y-lane.line[j-1].y)/Max(ds,.001f);
                        if(lane.high)highGrade=Max(highGrade,grade);else sideGrade=Max(sideGrade,grade);
                        float end=odometer+ds;
                        surface.Strip(prev[1],prev[2],curb[1],curb[2],lane.high?VillageSurface.Main:VillageSurface.Lane,odometer,end,-span,span);
                        for(int i=0;i<2;i++){
                            int k=1+i,edge=3*i;
                            float width=i==0?lane.Back:lane.Front;
                            var raise=up*height;
                            var a=prev[edge]+raise;var b=curb[edge]+raise;
                            var type=lane.high?VillageSurface.Town:VillageSurface.Alley;
                            surface.Curb(prev[k]+raise,a,curb[k]+raise,b,odometer,end,width,type);
                            // Buttress the seaward side, with a short fence where there
                            // is a significant drop. The rear wall returns into the hill.
                            var qa=On(a);var qb=On(b);
                            float front=Min(qa.y,qb.y)-.67f;
                            var lo=a;lo.y=front;var hi=b;hi.y=front;
                            var outward=(a-prev[k]).normalized;
                            if(a.y>front+.67f||b.y>front+.67f){
                                var step=outward*.017f;
                                surface.Quad(a+step,b+step,hi+step,lo+step,VillageSurface.Rock,odometer,end,0,4,.923f+.116f*Sin(j*.20f));
                            }
                            bool railing=lane.high&&i==1&&!mouth&&a.y-qa.y>1.24f;
                            if(railing){
                                var offset=outward*.08f;
                                surface.Block(a+offset-up*.27f,b-a,.122f,.157f,1.12f,VillageSurface.Metal);
                                foreach(float h in new[]{.45f,.79f}){
                                    var s=a+offset+up*h;var t=b+offset+up*h;
                                    surface.Quad(s,t,t+up*.091f,s+up*.091f,VillageSurface.Metal,odometer,end,0,.098f);
                                }
                                if(j%3==0)surface.Block(lo+offset,b-a,.35f,.32f,a.y-lo.y+.043f,VillageSurface.Rock);
                            }
                        }
                        for(int u=0;u<3;u++)for(int k=0;k<9;k++){
                            float across=k/8f;
                            var q=Vector3.Lerp(Vector3.Lerp(prev[1],prev[2],across),Vector3.Lerp(curb[1],curb[2],across),u/3f);
                            float g=q.y-On(q).y;
                            lowClear=Min(lowClear,g);surfaces++;
                            if(g<.021f)cutsHit++;
                        }
                        odometer=end;
                    }
                    if(!mouth&&((lane.high&&j%11==6)||(!lane.high&&j%10==5&&j<lane.line.Length-3)))surface.Lamp(curb[3]+up*height,-lane.Side(j),4.27f);
                    prev=curb;
                }
            }
            var f=island.Find("Seolchon inland roads").GetComponent<MeshFilter>();
            string name="Seolchon ridge and alleys";
            var m=surface.Make(name,surface.lamps);
            f.sharedMesh=IslandDrive.Save(m,Dir+name+".asset");EditorUtility.SetDirty(f);
            var edgeRows=island.Find("Gamsu coastal road").GetComponent<MeshFilter>().sharedMesh.vertices;
            for(int j=8;j<edgeRows.Length;j+=10)exits.Add(edgeRows[j]);
            Debug.Log("CONTOURS crossfall="+maxSlope+" grade="+highGrade+" side="+sideGrade+" pavement samples="+surfaces+" min clear="+lowClear+" outcrops="+cutsHit);
            if(maxSlope>.02f||cutsHit>0)throw new Exception("Check road bench");
        }
        void Earthwork(){
            DrawContours();CutRelief();LayRoads();
        }
    }
}
