using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

public static partial class TideHouse
{
    // The upper hamlets lie outside the play space. Keep both the existing
    // village and woodland renderers, with no extra lights or per-frame work.
    public static void FitSlopeHomes()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Select the shore scene");
        var land=GameObject.Find(MainlandName).transform;
        var houses=land.Find("Hill hamlets and black pines").GetComponent<MeshFilter>();
        var pines=land.Find("Salt wind pines").GetComponent<MeshFilter>();
        if(houses.sharedMesh.name=="Stepped farmhouses"&&pines.sharedMesh.name=="Ridge windbreaks")return;
        var terrain=land.Find("Basalt littoral, oreum and Hallasan").gameObject;
        var probe=terrain.AddComponent<MeshCollider>();
        try{
            probe.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            float Height(float x,float z){
                var ray=new Ray(land.TransformPoint(V(x,138,z)),Vector3.down);
                if(!probe.Raycast(ray,out var hit,190))throw new Exception("Outside island survey");
                return land.InverseTransformPoint(hit.point).y;
            }
            var terraces=new HillCottages(Height);
            var art=terraces.Make(houses.sharedMesh);
            var grove=terraces.Windbreak(pines.sharedMesh);
            houses.sharedMesh=IslandDrive.Save(art,Root+"Materials/Stepped farmhouses.asset");
            pines.sharedMesh=IslandDrive.Save(grove,Root+"Materials/Ridge windbreaks.asset");
            EditorUtility.SetDirty(houses);
            EditorUtility.SetDirty(pines);
            EditorSceneManager.MarkSceneDirty(scene);
        }finally{O.DestroyImmediate(probe);}
    }

    sealed class HillCottages
    {
        readonly Func<float,float,float> height;
        readonly ReefMesh mesh=new ReefMesh();
        readonly List<Vector4> lanesUV=new List<Vector4>();
        readonly List<Site> sites=new List<Site>();
        public HillCottages(Func<float,float,float> height){this.height=height;}
        sealed class Site
        {
            public int id,steps,face;
            public float w,d,h,entry,baseY,rise,tread,ridge;
            public Quaternion bearing;
            public Vector3 centre;
            public bool Split=>entry< -1;
            public Vector3 P(float x,float y,float z)=>centre+bearing*V(face*x,y,z);
            public Vector3 Inverse(Vector3 p)=>Quaternion.Inverse(bearing)*(p-centre);
            public float Left,Right;
        }
        static Color Tint(float r,float g,float b)=>new Color(r,g,b,.45f);
        static readonly Color Basalt=new Color(.316f,.328f,.295f,.272f),Timber=Tint(.303f,.203f,.126f),
            Cedar=Tint(.484f,.31f,.174f),Graphite=Tint(.108f,.144f,.142f),
            Sill=Tint(.465f,.47f,.424f),BlueGlass=new Color(.133f,.204f,.268f,.397f);
        static Color Glow(float tone,float watts)=>new Color(.981f,.712f+.167f*tone,.496f+.204f*tone,watts);
        static Color Shade(Color color,float k)=>new Color(color.r*k,color.g*k,color.b*k,color.a);

        // Align a long wall to the local contour first. On steep parcels the
        // protected front door is on a lower storey with a full-height lintel.
        // The final tread meets measured grade and no step exceeds 180 mm.
        Site Choose(int j,int i,float x,float z)
        {
            int index=j*4+i;
            float w=2.72f+.137f*((i+j)%3),d=1.94f+.062f*((3*i+j)%4);
            var s=new Site{id=index,w=w,d=d,h=2.76f+.104f*((i*7+j)%4),ridge=.69f+.127f*((i+2*j)%4)};
            float stairX=-w+1.59f,front=d+1.156f;
            Site best=null;
            float score=float.PositiveInfinity;
            float Floor(float a,float b){var p=s.P(a,0,b);return height(p.x,p.z);}
            float nominal=Sin(i*2+j)*13f;
            for(int shift=-3;shift<=9;shift++){
                s.centre=V(x,0,z-shift*.86f);
                for(int angle=-21;angle<=21;angle+=6){
                    s.bearing=Quaternion.Euler(0,angle,0);
                    s.face=1;
                    float left=x,right=x;
                    float highest=-100,lowest=200,upper=-100,lower=200;
                    for(int a=0;a<=6;a++){
                        float t=Lerp(-w,w,a/6f);
                        for(int b=0;b<=3;b++){
                            float y=Floor(t,Lerp(-d,d,b/3f));
                            highest=Max(highest,y);lowest=Min(lowest,y);
                            if(b==3){upper=Max(upper,y);lower=Min(lower,y);}
                        }
                    }
                    if(highest-lowest>6.45f||upper-lower>3.43f)continue;
                    for(int f=-1;f<=1;f+=2){
                        s.face=f;
                        float door=-w+.87f;
                        float lip=Max(Floor(door-.638f,d),Floor(door+.63f,d),Floor(door,d+.5f));
                        // Two distinct choices prevent an accidental half-height doorway.
                        bool cellar=highest-lip>2.18f;
                        float level=Max(highest+.24f,lip+(cellar?2.91f:.25f));
                        float entry=level-(cellar?2.64f:0);
                        if(entry-lip>2.34f)continue;
                        float toe=-500,run=.297f;
                        int steps=1;
                        for(;steps<=14;steps++){
                            float tx=stairX+steps*run;
                            float a=Floor(tx,d+.14f),b=Floor(tx,front-.09f);
                            toe=Max(a,b)+.041f;
                            float extra=Min(.948f,w-.019f-tx);
                            if(extra>.16f){
                                float next=tx+extra;
                                toe=Max(toe,Max(Floor(next,d+.132f),Floor(next,front-.113f))+.016f);
                            }
                            if(entry-toe<=steps*.18f+.0001f)break;
                        }
                        if(steps>14||entry-toe<.072f)continue;
                        float end=stairX+steps*run;
                        if(end>w-.048f)continue;
                        float riser=(entry-toe)/steps;
                        if(riser<.069f||riser>.1801f)continue;
                        float separation=0;
                        for(int a=-1;a<=1;a+=2){
                            foreach(float t in new[]{-d-.35f,d+.41f,front+.049f}){
                                float u=s.P(a*(w+(t>front?.034f:.369f)),0,t).x;
                                left=Min(left,u);right=Max(right,u);
                            }
                        }
                        if(left<x-4.253f||right>x+4.253f)continue;
                        for(int a=0;a<steps;a++){
                            float tx=stairX+(a+.48f)*run;
                            float y=entry-a*riser;
                            separation=Max(separation,Max(Floor(tx,d+.116f),Floor(tx,front-.076f))-y);
                        }
                        if(separation>.047f)continue;
                        float cost=(upper-lower)*.89f+(highest-lowest)*.41f+(level-highest)*.36f+
                            (level-lower)*.243f+Abs(angle-nominal)*.009f+Abs(shift)*.134f+steps*.062f+
                            Abs(door*.041f)*((index%2==0)==(f==1)?0:1)+Abs(riser-.162f)*2.25f;
                        if(cost>=score)continue;
                        score=cost;
                        best=new Site{id=index,w=w,d=d,h=s.h,ridge=s.ridge,bearing=s.bearing,face=f,
                            centre=s.centre+Vector3.up*level,entry=entry-level,baseY=lowest-level-.68f,steps=steps,
                            rise=riser,tread=run,Left=left,Right=right};
                    }
                }
            }
            if(best==null)throw new InvalidOperationException("No safe hillside entrance "+index);
            if(sites.Count>0 && sites.Last().Right+.206f>best.Left)throw new InvalidOperationException("Adjoining plots "+index);
            return best;
        }
        void Build(Site s)
        {
            int id=s.id;
            float w=s.w,d=s.d,h=s.h;
            float q=.5f+.5f*Sin(id*6.87f+.853f);
            var lime=Color.Lerp(Tint(.728f,.735f,.695f),Tint(.89f,.782f,.626f),q);
            var plaster=id%5==2?Tint(.645f,.732f,.722f):lime;
            var roof=new[]{Tint(.496f,.236f,.153f),Tint(.178f,.243f,.254f),Tint(.187f,.363f,.452f),
                Tint(.168f,.28f,.261f),Tint(.353f,.291f,.269f)}[(id*3+id/4)%5];
            roof.a=.355f;
            Vector3 P(float x,float y,float z)=>s.P(x,y,z);
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 e,Color tint){
                if(s.face<0)SceneryFace(mesh,a,e,c,b,tint);
                else SceneryFace(mesh,a,b,c,e,tint);
            }
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Color tint){
                int n=mesh.vertices.Count;
                mesh.Add(a,tint,Vector2.zero);mesh.Add(s.face>0?b:c,tint,Vector2.zero);
                mesh.Add(s.face>0?c:b,tint,Vector2.zero);
                mesh.triangles.AddRange(new[]{n,n+1,n+2});
            }
            void Rod(Vector3 a,Vector3 b,float radius,Color tint)=>
                mesh.Tube(new[]{a,b},new[]{radius,radius},tint,tint,5);
            // Each band meets the next at a shared edge. No doubled ceilings.
            void Band(float x0,float x1,float z0,float z1,float y0,float y1,Color tint){
                var a=P(x0,y0,z1);var b=P(x1,y0,z1);var c=P(x1,y0,z0);var e=P(x0,y0,z0);
                var dy=Vector3.up*(y1-y0);
                Quad(a,b,b+dy,a+dy,tint);Quad(b,c,c+dy,b+dy,Shade(tint,.91f));
                Quad(c,e,e+dy,c+dy,tint);Quad(e,a,a+dy,e+dy,Shade(tint,.95f));
            }
            void Plank(float x0,float x1,float z0,float z1,float y,float thick,Color tint){
                Band(x0,x1,z0,z1,y-thick,y,Shade(tint,.83f));
                Quad(P(x0,y,z1),P(x1,y,z1),P(x1,y,z0),P(x0,y,z0),tint);
                float e=y-thick;
                Quad(P(x0,e,z0),P(x1,e,z0),P(x1,e,z1),P(x0,e,z1),Shade(tint,.74f));
            }
            void Panel(float x0,float x1,float y0,float y1,float gap,Color tint)=>
                Quad(P(x0,y0,d+gap),P(x1,y0,d+gap),P(x1,y1,d+gap),P(x0,y1,d+gap),tint);
            void Wall(float a,float b,Color tint)=>Band(-w,w,-d,d,a,b,tint);
            Wall(s.baseY,-.24f,Basalt);
            Wall(-.24f,-.14f,Sill);Wall(-.14f,.123f,Graphite);
            Wall(.123f,h-.242f,plaster);Wall(h-.242f,h,Shade(plaster,.637f));
            float front=d+.051f;
            for(int f=-1;f<=1;f+=2){
                float x=f*w;
                Rod(P(x,-.12f,d),P(x,h,d),.069f,Timber);
                Rod(P(x,.03f,-d),P(x,h,-d),.068f,Timber);
                float half=.623f+.197f*q;
                void Side(float z0,float z1,float y0,float y1,float gap,Color tint){
                    var a=P(x+f*gap,y0,z0);var b=P(x+f*gap,y0,z1);var dy=Vector3.up*(y1-y0);
                    if(f>0)Quad(b,a,a+dy,b+dy,tint);else Quad(a,b,b+dy,a+dy,tint);
                }
                Side(-half,half,.934f,2.12f,.029f,Graphite);
                Side(-half+.096f,half-.096f,1.025f,2.038f,.067f,(id+f+5)%5==0?Glow(q,.058f):BlueGlass);
                Side(-.037f,.037f,1.011f,2.054f,.097f,Timber);
            }
            // A solid soffit and folded drip edge close the old slit between
            // rendered wall and roof. A ridge cap terminates both hip ends.
            float e=w+.319f,r=d+.317f,k=e-.83f-.391f*q;
            Plank(-e,e,-r,r,h+.125f,.125f,Shade(Timber,.687f));
            var fl=P(-e,h+.125f,r);var fr=P(e,h+.125f,r);
            var bl=P(-e,h+.125f,-r);var br=P(e,h+.125f,-r);
            var a0=P(-k,h+s.ridge,0);var b0=P(k,h+s.ridge,0);
            Quad(fl,fr,b0,a0,roof);Quad(br,bl,a0,b0,Shade(roof,.921f));
            Triangle(bl,fl,a0,Shade(roof,.82f));Triangle(fr,br,b0,Shade(roof,1.051f));
            Rod(a0,b0,.105f,Shade(roof,1.12f));
            foreach(var pair in new[]{(fl,a0),(fr,b0),(bl,a0),(br,b0)})Rod(pair.Item1,pair.Item2,.052f,Shade(roof,.68f));
            Rod(fl,fr,.056f,Graphite);
            if(id%4!=1){
                float x=w-.178f;
                Rod(P(x,s.baseY+.32f,front),P(x,h-.17f,front),.055f,Graphite);
                Rod(P(x,h-.17f,front),P(x,h+.128f,r),.058f,Graphite);
            }

            void Window(float x,float size,int panes,bool lit,int variant){
                float left=x-size*.5f,right=x+size*.5f,low=.77f+.116f*q,top=2.176f+.08f*Sin(variant*.93f);
                Panel(left-.094f,right+.094f,low-.094f,top+.092f,.036f,Graphite);
                Panel(left-.071f,right+.071f,low-.071f,top+.068f,.065f,Timber);
                for(int n=0;n<panes;n++){
                    float x0=Lerp(left,right,n/(float)panes)+.019f;
                    float x1=Lerp(left,right,(n+1f)/panes)-.019f;
                    float t=Cos(variant*4.4f+.927f*n);
                    var tint=lit?Glow(.61f*q+.352f,.064f+.028f*q+.011f*t):Shade(BlueGlass,.83f+.17f*t);
                    Panel(x0,x1,low,top,.101f,tint);
                    if(lit&&((variant+n)%3!=0)){
                        Panel(x0,x0+.13f,low,top,.124f,Glow(.645f,.043f+.017f*q));
                        Panel(x1-.09f,x1,low,top,.124f,Glow(.67f,.049f+.016f*q));
                    }
                }
                if(variant%3!=1)Panel(left,right,top-.354f,top-.312f,.137f,Graphite);
                Plank(left-.144f,right+.144f,d-.014f,d+.245f,low-.07f,.084f,Sill);
                if(variant%4==1){
                    Plank(left-.149f,right+.149f,d-.021f,d+.46f,top+.231f,.079f,Cedar);
                    for(int f=-1;f<=1;f+=2)
                        Rod(P(x+f*(size*.5f+.12f),top-.114f,d+.03f),P(x+f*(size*.5f+.12f),top+.168f,d+.394f),.042f,Timber);
                }
            }
            bool awake=(id*5+id/4)%7!=0;
            Window(s.Split?w*.423f:.721f,s.Split?1.849f:2.382f,3,awake&&id%4!=1,id);
            if(s.Split)Window(-w*.442f,1.529f,2,awake&&id%4!=2,id+5);
            else{
                if(id%3!=1)for(int f=-1;f<=1;f+=2){
                    float x=.72f+f*1.527f;
                    // Two vertical battens carry the angled shutter boards.
                    for(int right=-1;right<=1;right+=2){
                        float bx=x+.127f*right;
                        Plank(bx-.036f,bx+.036f,d-.025f,d+.063f,2.197f,1.428f,Graphite);
                    }
                    for(int n=0;n<8;n++){
                        float y=2.158f-.17f*n;
                        Plank(x-.179f,x+.179f,d+.046f,d+.135f,y,.138f,Shade(Cedar,.635f+.133f*Sin(.712f*id+n*.661f)));
                    }
                }
                if(id%2==0){
                    // A narrow, supported sill trough just under the window.
                    Plank(-.177f,1.484f,d+.019f,d+.286f,.568f,.183f,Timber);
                    for(int j=0;j<3;j++){
                        float x=.073f+j*.582f;
                        Rod(P(x,.224f,d+.015f),P(x,.406f,d+.243f),.041f,Graphite);
                    }
                    for(int j=0;j<19;j++){
                        float x=-.105f+j*.084f;
                        var bud=P(x,.56f,d+.131f);
                        float size=.156f+.047f*Sin(2.871f*j);
                        var leaf=Tint(.151f,.327f+.049f*Sin(j),.19f);
                        Triangle(bud-Vector3.right*.085f*s.face,bud+Vector3.right*.069f*s.face,
                            P(x+.109f*Cos(j),.56f+size,d+.221f),leaf);
                    }
                }
            }
            float centre=-w+.87f,y0=s.entry;
            if(s.Split){
                float a=.221f,b=w-.529f;
                float y=y0+1.664f;
                Panel(a,b,y-.163f,y+.288f,.043f,Graphite);
                for(int n=0;n<3;n++)Panel(Lerp(a,b,n/3f)+.059f,Lerp(a,b,(n+1f)/3f)-.048f,y-.093f,y+.19f,.094f,
                    id%3==1?Glow(.285f,.042f):BlueGlass);
            }
            Panel(centre-.586f,centre+.586f,y0,y0+2.177f,.055f,Graphite);
            Panel(centre-.494f,centre+.494f,y0+.044f,y0+2.073f,.089f,Timber);
            for(int n=0;n<6;n++){
                float x=centre-.471f+n*.158f;
                Panel(x,x+.126f,y0+.082f,y0+2.047f,.111f,Shade(Cedar,.751f+.154f*Sin(n*1.101f)));
            }
            Panel(centre-.361f,centre+.361f,y0+1.164f,y0+1.912f,.148f,Graphite);
            Panel(centre-.303f,centre+.303f,y0+1.213f,y0+1.871f,.184f,awake?Glow(.57f,.051f):BlueGlass);
            Rod(P(centre+.392f,y0+.845f,d+.165f),P(centre+.392f,y0+1.172f,d+.165f),.039f,Sill);
            Plank(centre-.776f,centre+.79f,d-.018f,d+.983f,y0+2.355f,.102f,roof);
            for(int f=-1;f<=1;f+=2)
                Rod(P(centre+f*.675f,y0+1.882f,d+.017f),P(centre+f*.675f,y0+2.272f,d+.721f),.043f,Cedar);
            Plank(centre-.199f,centre+.199f,d+.38f,d+.656f,y0+2.261f,.056f,Graphite);
            Plank(centre-.151f,centre+.151f,d+.399f,d+.627f,y0+2.216f,.154f,Glow(.64f,awake?.111f:.069f));
            Plank(centre-.174f,centre+.174f,d+.385f,d+.642f,y0+2.067f,.024f,Timber);
            if(id%3!=0)for(int f=-1;f<=1;f+=2)
                Rod(P(centre+f*.153f,y0+2.061f,d+.627f),P(centre+f*.153f,y0+2.219f,d+.627f),.012f,Graphite);

            // Continuous stone landing, risers, cheek wall and handrails.
            // The sloping terrain closes the foot of the final step.
            float x0=centre+.72f,x1=x0+s.steps*s.tread;
            float z0=d-.009f,z1=d+1.156f;
            float bottom=s.baseY-1.65f,landing=-w+.048f;
            void Flag(float a,float b,float y,float next,int n){
                var p=P(a,y,z1);var q0=P(b,y,z1);
                Quad(p,q0,P(b,y,d-.013f),P(a,y,d-.013f),n%2==0?Sill:Shade(Sill,.949f));
                Quad(P(a,bottom,z1),P(b,bottom,z1),q0,p,Shade(Basalt,.91f+.079f*Sin(n*.792f)));
                if(y>next+.001f)Quad(P(b,next,z1),P(b,next,z0),P(b,y,z0),q0,Basalt);
            }
            Quad(P(landing,bottom,z0),P(landing,bottom,z1),P(landing,y0,z1),P(landing,y0,z0),Basalt);
            Flag(landing,x0,y0,y0,0);
            for(int n=0;n<s.steps;n++){
                float x=x0+n*s.tread;
                float y=y0-n*s.rise;
                Flag(x,x+s.tread,y,n==s.steps-1?bottom:y-s.rise,n+1);
            }
            if(s.steps>2||s.Split){
                float z=z1-.054f;
                Vector3 Knob(float u)=>P(Lerp(x0,x1,u),y0+.964f-u*(s.steps-1)*s.rise,z);
                var first=P(landing+.067f,y0+.964f,z);
                Rod(first,Knob(0),.046f,Timber);Rod(Knob(0),Knob(1),.051f,Cedar);
                Rod(first-Vector3.up*.963f,first,.043f,Graphite);
                Rod(first,P(landing+.067f,y0+.964f,d),.047f,Timber);
                int bays=CeilToInt((x1-x0)/1.149f);
                for(int j=0;j<=bays;j++){
                    float u=j/(float)bays;
                    var top=Knob(u);
                    Rod(top-Vector3.up*1.127f,top,.036f,Graphite);
                }
            }
            // Pour a short toe pad down to grade on the downhill side too.
            float apron=Min(.948f,w-.019f-x1);
            if(apron>.156f){
                float toe=y0-s.steps*s.rise;
                float heel=Max(bottom+.21f,toe-2.341f);
                float far=x1+apron;
                Quad(P(x1,toe,z1),P(far,toe,z1),P(far,toe,z0),P(x1,toe,z0),Sill);
                Quad(P(x1,heel,z1),P(far,heel,z1),P(far,toe,z1),P(x1,toe,z1),Basalt);
                Quad(P(far,heel,z1),P(far,heel,z0),P(far,toe,z0),P(far,toe,z1),Basalt);
            }
            // Per-vertex coordinates relative to the lantern stay metric at
            // every bearing. The profile marker separates houses from terrain.
            for(int n=lanesUV.Count;n<mesh.vertices.Count;n++){
                var p=s.Inverse(mesh.vertices[n]);
                lanesUV.Add(new Vector4(awake?-3001:-3003,p.x*s.face-centre,p.y-y0-2.134f,p.z-d-.516f));
            }
        }
        public Mesh Make(Mesh old)
        {
            // Keep the cultivated fields and transmission line after the last
            // legacy pine. Refuse to trim if the source was edited or re-packed.
            const int first=33404;
            const int start=31762*3;
            var t=old.triangles;
            if(old.vertexCount!=37572||old.subMeshCount!=1||t.Length!=35966*3||
                t.Skip(start).Min()!=first||t.Take(start).Max()>=first)
                throw new InvalidOperationException("Changed rural district mesh");
            float[] lanes={-161,-77,-22,54,138,216};
            for(int j=0;j<lanes.Length;j++)for(int i=0;i<4;i++){
                float x=lanes[j]+i*8.8f;
                float z=-ShoreDepth(x)-(68.5f+j%3*7f+i%2*4.4f+1.73f*Sin(j*1.82f+i*3.7f));
                var s=Choose(j,i,x,z);
                sites.Add(s);
                Build(s);
            }
            int offset=mesh.vertices.Count;
            mesh.vertices.AddRange(old.vertices.Skip(first));mesh.uv.AddRange(old.uv.Skip(first));
            mesh.colors.AddRange(old.colors.Skip(first));
            lanesUV.AddRange(old.uv.Skip(first).Select(v=>new Vector4(v.x,v.y,0,0)));
            mesh.triangles.AddRange(t.Skip(start).Select(index=>index-first+offset));
            if(mesh.vertices.Count>=65000||mesh.uv.Count!=mesh.vertices.Count||mesh.colors.Count!=mesh.vertices.Count)
                throw new InvalidOperationException("Budget or channel "+mesh.vertices.Count);
            var art=new Mesh{name="Stepped farmhouses"};
            art.SetVertices(mesh.vertices);art.SetColors(mesh.colors);art.SetUVs(0,lanesUV);
            art.SetTriangles(mesh.triangles,0);art.RecalculateNormals();
            var normals=art.normals;
            Array.Copy(old.normals,first,normals,offset,old.vertexCount-first);
            art.normals=normals;
            art.RecalculateBounds();
            float gap=sites.Skip(1).Select((b,i)=>b.Left-sites[i].Right).Min();
            Debug.Log("DB_TERRACES houses="+sites.Count+" split="+sites.Count(s=>s.Split)+
                " riseMax="+sites.Max(s=>s.rise).ToString("F3")+" tread="+sites.Min(s=>s.tread)+
                " plotGap="+gap.ToString("F2")+" art="+art.vertexCount+" faces="+mesh.triangles.Count/3);
            return art;
        }

        public Mesh Windbreak(Mesh old)
        {
            var points=new List<Vector3>();var colors=new List<Color>();
            var uv=new List<Vector2>();var axes=new List<Vector2>();var triangles=new List<int>();
            var roots=new List<Vector3>();
            bool Clear(Vector3 p,float reach){
                foreach(var s in sites){
                    var c=s.Inverse(p);
                    if(Abs(c.x)<s.w+.44f+reach&&c.z> -s.d-.46f-reach&&c.z<s.d+1.26f+reach)return false;
                }
                return true;
            }
            void Pair(){
                int a=points.Count;
                triangles.AddRange(new[]{a,a+1,a+2,a,a+2,a+3});
            }
            var v=old.vertices;var paint=old.colors;var atlas=old.uv;var axis=old.uv2;
            if(old.vertexCount!=13080||axis.Length!=v.Length||paint.Length!=v.Length||
                old.triangles.Length!=6540*3||atlas.Length!=v.Length)throw new Exception("Changed windbreak atlas");
            int trimmed=0,planted=0;
            for(int b=0;b<v.Length;b+=8){
                var root=(v[b]+v[b+1])*.5f;
                float spread=(v[b]-v[b+1]).magnitude*.5f;
                if(!Clear(root,spread)){trimmed++;continue;}
                roots.Add(root);
                for(int n=0;n<8;n++){
                    if(n%4==0)Pair();
                    int i=b+n;
                    points.Add(v[i]);colors.Add(paint[i]);uv.Add(atlas[i]);axes.Add(axis[i]);
                }
            }
            void Sprig(Vector3 p,float h,float seed,bool pine){
                float w=h*(pine?1.038f:1.24f);
                if(!Clear(p,w*.58f)||roots.Exists(q=>(q-p).sqrMagnitude<Max(1.31f,w*w*.12f)))return;
                roots.Add(p);planted++;
                var foot=p-Vector3.up*Min(.249f,h*.155f);
                var top=foot+V(-.106f*h,h,h*.055f*Sin(seed));
                var tint=new Color(.46f+.232f*Sin(seed),.546f+.262f*Cos(seed),pine?.732f:.162f,.53f+.273f*Cos(seed*3.811f));
                for(int j=0;j<2;j++){
                    float angle=seed+j*PI*.5f;
                    var dir=V(Cos(angle),0,Sin(angle));
                    var dx=dir*(w*(j==0?.5f:.396f));
                    var bias=Vector3.up*(h*.053f*Sin(seed));
                    Pair();
                    points.Add(foot-dx);points.Add(foot+dx);points.Add(top+dx+bias);points.Add(top-dx-bias);
                    for(int k=0;k<4;k++){
                        colors.Add(tint);axes.Add(new Vector2(dir.x,dir.z));
                        uv.Add(new Vector2((pine?.004f:.504f)+(k==1||k==2?.492f:0),k>=2?.998f:.002f));
                    }
                }
            }
            foreach(var s in sites)for(int k=0;k<13;k++){
                float seed=2.399f*k+.975f*s.id;
                bool pine=k%5==0;
                float worldX=s.centre.x+Sin(seed)*(pine?6.11f:4.911f);
                float worldZ=s.centre.z+(pine?-4.476f:4.633f)+Cos(seed)*2.987f;
                var p=V(worldX,height(worldX,worldZ),worldZ);
                Sprig(p,pine?4.255f+1.071f*Cos(seed):1.557f+.528f*Sin(seed),seed,pine);
            }
            var grove=new Mesh{name="Ridge windbreaks"};
            grove.SetVertices(points);grove.SetColors(colors);grove.SetUVs(0,uv);grove.SetUVs(1,axes);
            grove.SetTriangles(triangles,0);grove.RecalculateBounds();
            var bounds=grove.bounds;bounds.Expand(.4f);grove.bounds=bounds;
            Debug.Log("DB_RIDGE_GARDEN relocated="+trimmed+" new="+planted+" trees="+roots.Count);
            return grove;
        }
    }
}
