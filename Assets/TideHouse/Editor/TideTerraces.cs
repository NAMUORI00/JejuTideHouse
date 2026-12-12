using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

public static partial class TideHouse{
    public static void FitTideTerraces(){
        var s=SceneManager.GetActiveScene();
        if(s.path!=ScenePath)throw new Exception("Open Jeju Tide House");
        var land=GameObject.Find(MainlandName).transform;
        if(land.Find("Gamsu terraces"))return;
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(!wx.fixedNight||!wx.coastalRoad||!wx.seasonalHills)throw new Exception("Expected night island");
        var relief=land.Find("Basalt littoral, oreum and Hallasan");
        var sample=relief.gameObject.AddComponent<MeshCollider>();
        try{
            sample.sharedMesh=relief.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            new ShoreDistrict(wx,land,sample).Make();
            UdonSharpEditorUtility.CopyProxyToUdon(wx);
            EditorUtility.SetDirty(wx);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
            EditorSceneManager.MarkSceneDirty(s);
        } finally{O.DestroyImmediate(sample);}
    }

    sealed partial class ShoreDistrict{
        const string Dir=Root+"Materials/";
        readonly JejuTimeWeatherController weather;
        readonly Transform island;
        readonly MeshCollider relief;
        readonly System.Random rand=new System.Random(2928441);
        float Roll(float a=0,float b=1)=>Lerp(a,b,(float)rand.NextDouble());
        static Vector3 up=>Vector3.up;
        static Vector2 Map(Vector3 p)=>new Vector2(p.x,p.z);
        static Vector3 DirX(float rad)=>V(Cos(rad),0,Sin(rad));
        Vector3 On(Vector3 p){
            if(!relief.Raycast(new Ray(island.TransformPoint(V(p.x,140,p.z)),Vector3.down),out var hit,192))
                throw new Exception("Island ground not found "+p);
            return island.InverseTransformPoint(hit.point);
        }
        public ShoreDistrict(JejuTimeWeatherController wx,Transform land,MeshCollider ray){
            weather=wx;island=land;relief=ray;
        }
        void AddWeather(Material finish){
            weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Append(finish).Distinct().ToArray();
        }
        Transform Put(string title,Mesh m,Material finish){
            m.name=title;
            var node=IslandDrive.Model(title,island,IslandDrive.Save(m,Dir+title+".asset"),finish);
            var r=node.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return node;
        }
        void Retire(Transform old){
            var r=old.GetComponent<MeshRenderer>();
            if(!r||!r.enabled)throw new Exception("Check "+old.name);
            r.enabled=false;EditorUtility.SetDirty(r);PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }

        sealed class Site{
            public readonly Vector3 center,x,z;
            public readonly float w,d;
            public Site(float east,float north,float degrees,float halfWidth,float halfDepth){
                center=V(east,0,north);x=DirX(degrees*Deg2Rad);z=Vector3.Cross(x,up);w=halfWidth;d=halfDepth;
            }
            public float Boundary(Vector3 q){
                return Max(Abs(Vector3.Dot(q-center,x))-w-.56f,Abs(Vector3.Dot(q-center,z)-.47f)-d-1.04f);
            }
            public Vector3 Point(float l,float h,float f)=>center+x*l+z*f+up*h;
        }

        static readonly Site[] plan={
            // Next group follows the curve of the bay.
            new Site(-237.75f,-211.44f,-8f,2.73f,2.11f),
            new Site(-228.4f,-208.66f,-13f,3.17f,2.26f),
            new Site(-205.47f,-215.55f,13f,3.01f,2.22f),
            new Site(-214.9f,-220.0f,10f,3.19f,2.43f),
            new Site(-224.93f,-222.6f,-1f,2.7f,2.15f),
            new Site(-234f,-222.97f,15f,2.81f,2.21f),
            new Site(-243.7f,-225f,7f,3.17f,2.25f),
            // Next group follows the curve of the bay.
            new Site(-75.9f,-209.19f,-10f,3.31f,2.42f),
            new Site(-88.4f,-202.5f,-9f,3.55f,2.61f),
            new Site(-122.8f,-192.5f,10f,3.15f,2.48f),
            new Site(-108.9f,-192.14f,8f,3.86f,2.87f),
            new Site(-94.8f,-191.94f,-4f,3.06f,2.27f),
            new Site(-81f,-193.38f,8f,3.27f,2.38f),
            new Site(-66.2f,-198.6f,7f,3.76f,2.89f),
            // Next group follows the curve of the bay.
            new Site(-4.92f,-218.98f,9f,2.87f,2.28f),
            new Site(4.52f,-214.9f,5f,3.22f,2.48f),
            new Site(29.74f,-214.23f,26f,3.29f,2.19f),
            new Site(21.14f,-218.34f,18f,3.18f,2.47f),
            new Site(12.51f,-225.8f,17f,2.74f,2.25f),
            new Site(3.49f,-227.56f,13f,3.11f,2.13f),
            new Site(-8.12f,-228.31f,11f,3.28f,2.51f),
            // Next group follows the curve of the bay.
            new Site(129.96f,-191.72f,-6f,3.34f,2.16f),
            new Site(117.74f,-193.45f,-10f,3.71f,2.74f),
            new Site(87.72f,-189.5f,20f,3.16f,2.41f),
            new Site(99.41f,-187.36f,13f,3.59f,2.64f),
            new Site(112.11f,-184.08f,2f,2.96f,2.33f),
            new Site(123.46f,-181.83f,24f,3.1f,2.53f),
            new Site(135.78f,-177.56f,13f,3.46f,2.63f),
            // Next group follows the curve of the bay.
            new Site(263.52f,-217.0f,-17f,2.72f,2.26f),
            new Site(254.98f,-217.1f,-19f,3.1f,2.36f),
            new Site(236.97f,-202.1f,6f,2.76f,2.19f),
            new Site(245.82f,-203.19f,-4f,3.16f,2.35f),
            new Site(254.96f,-204.15f,-12f,2.84f,2.18f),
            new Site(263.53f,-205.71f,7f,2.67f,2.01f),
            new Site(272.45f,-205.62f,-4f,3.19f,2.38f),
        };

        // Six surface families share one draw. One material for all 35 homes, with
        // window transmittance, stone variation and eave shelter authored per face.
        sealed class Shell{
            public readonly List<Vector3> p=new List<Vector3>();
            readonly List<Vector4> a=new List<Vector4>();
            readonly List<Vector3> n=new List<Vector3>();
            readonly List<Color32> c=new List<Color32>();
            readonly List<int> t=new List<int>();
            public void Quad(Vector3 v0,Vector3 v1,Vector3 v2,Vector3 v3,Color color,int mode=0,float gain=0){
                int i=p.Count;
                Vector3 nr=Vector3.Cross(v1-v0,v3-v0).normalized;
                p.Add(v0);p.Add(v1);p.Add(v2);p.Add(v3);
                for(int j=0;j<4;j++){
                    n.Add(nr);c.Add(color);a.Add(new Vector4(j==1||j==2?1:0,j>1?1:0,mode,gain));
                }
                t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            public void Solid(Vector3 o,Vector3 x,Vector3 y,Vector3 z,Color tint,int kind=0,float paint=0){
                Vector3 a=o-x-z,b=o+x-z,c=o+x+z,d=o-x+z;
                Quad(d,c,c+y,d+y,tint,kind,paint);Quad(b,a,a+y,b+y,tint,kind,paint);
                Quad(c,b,b+y,c+y,tint,kind,paint);Quad(a,d,d+y,a+y,tint,kind,paint);
                Quad(d+y,c+y,b+y,a+y,tint,kind,paint);
            }
            public Mesh Bake(){
                var mesh=new Mesh{indexFormat=p.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(p);mesh.SetColors(c);mesh.SetNormals(n);mesh.SetUVs(0,a);mesh.SetTriangles(t,0);mesh.RecalculateBounds();
                return mesh;
            }
        }
        readonly Shell town=new Shell();
        static Color Ink(byte r,byte g,byte b)=>new Color32(r,g,b,255);
        static readonly Color mortar=Ink(114,117,104),jet=Ink(30,42,46),lintel=Ink(82,59,39),steel=Ink(67,82,87);
        static readonly Color[] paint={Ink(200,194,162),Ink(179,188,173),Ink(228,202,163),Ink(171,158,130),Ink(158,176,171),Ink(175,145,123),Ink(191,183,171)};
        static readonly Color[] tiles={Ink(48,85,92),Ink(58,68,82),Ink(141,73,50),Ink(55,107,137),Ink(90,108,96),Ink(83,87,83)};
        int dwellings,rooms,glowing;
        float minEmbed=100,maxRise;
        void Home(Site site,int id){
            float w=site.w,d=site.d;
            Vector3 T(float x,float z)=>site.Point(x,0,z);
            float grade=-10,low=100;
            for(int i=0;i<=4;i++)for(int j=0;j<=4;j++){
                float h=On(T((w+.16f)*(.5f*i-1),(d+.16f)*(.5f*j-1))).y;
                grade=Max(grade,h);low=Min(h,low);
            }
            float pad=grade+.103f+Roll(.013f,.093f);
            float rise=pad-low;
            maxRise=Max(maxRise,rise);
            if(rise>2.12f)throw new Exception("Retaining wall needs review "+id);
            float floor=low-.49f;
            Vector3 P(float x,float y,float z)=>site.Point(x,pad+y,z);
            void Block(float x,float bottom,float z,float width,float height,float depth,Color col,int kind=0,float gain=0){
                town.Solid(P(x,bottom,z),site.x*width*.5f,up*height,site.z*depth*.5f,col,kind,gain);
            }
            int key=(id*29+13)%37;
            var finish=paint[(id*3+id/5)%paint.Length];
            var roof=tiles[(key+id/7)%tiles.Length];
            var stone=Color.Lerp(Ink(51,60,62),Ink(97,93,78),Roll());
            var wood=Color.Lerp(lintel,Ink(115,74,33),Roll());
            float height=Roll(2.78f,3.47f);
            Block(0,floor-pad,0,2*w+.23f,pad-floor+.061f,2*d+.23f,stone,1);
            minEmbed=Min(minEmbed,low-floor);
            Block(0,.05f,0,2*w,height-.05f,2*d,finish,2,key%5);
            Block(0,.042f,0,2*w+.21f,.124f,2*d+.21f,mortar);
            Block(0,height-.145f,0,2*w+.206f,.172f,2*d+.293f,wood);
            // Deep eaves give the plaster a soft edge. Mix flat concrete, hipped
            // corrugated and tiled roofs with the small water tanks of coastal homes.
            float W=w+.436f,D=d+.474f;
            if(key%4==0||key%7==2){
                Block(0,height,0,2*W,.218f,2*D,mortar,3,.2f);
                for(int side=-1;side<=1;side+=2){
                    Block(0,height+.218f,side*(d+.12f),2*w+.47f,.264f,.165f,finish,3,.41f);
                    Block(side*(w+.11f),height+.217f,0,.163f,.259f,2*d+.1f,finish,3,.37f);
                }
                Block(-w*.48f,height+.22f,-.12f,1.84f,1.26f,1.62f,finish,2);
                Block(-w*.48f,height+1.48f,-.12f,2.09f,.136f,1.87f,roof,3,.7f);
                Block(-w*.48f,height+.24f,.712f,.74f,1.16f,.042f,steel);
                Block(w*.38f,height+.22f,-.48f,1.72f,.40f,.99f,steel,3,.35f);
                Block(w*.38f,height+.617f,-.48f,1.84f,.065f,1.07f,jet);
            }else{
                float ridge=height+Roll(.943f,1.61f);
                float hip=(key%3==1?.26f:.72f)*d;
                float x0=-W+hip,x1=W-hip;
                Block(0,height,0,W*2,.143f,D*2,roof,3,.48f);
                float rim=height+.14f;
                town.Quad(P(-W,rim,D),P(W,rim,D),P(x1,ridge,0),P(x0,ridge,0),roof,3,1);
                town.Quad(P(W,rim,-D),P(-W,rim,-D),P(x0,ridge,0),P(x1,ridge,0),roof,3,1);
                town.Quad(P(W,rim,D),P(W,rim,-D),P(x1,ridge,0),P(x1,ridge,0),roof,3,.9f);
                town.Quad(P(-W,rim,-D),P(-W,rim,D),P(x0,ridge,0),P(x0,ridge,0),roof,3,.9f);
                Block(0,ridge-.052f,0,x1-x0+.21f,.148f,.199f,roof);
                if(key%3==0){
                    Block(w*.57f,ridge-.52f,-.8f,.375f,1.02f,.49f,stone,1);
                    Block(w*.57f,ridge+.49f,-.8f,.52f,.107f,.62f,mortar);
                }
            }
            // Window light is per household, then per room. No extra realtime lights.
            int who=key%9;
            void Window(float x,float z,float y,float half,float h,Vector3 across,Vector3 outwards,bool face){
                rooms++;
                bool lit=Roll()<(who==0?.06f:who<3?.29f:face?.78f:.51f);
                float exposure=lit?Roll(.179f,.893f):0;
                if(lit)glowing++;
                Color linen=lit?Color.Lerp(Ink(255,135,58),Ink(241,205,154),Roll()):Ink(66,96,113);
                var o=P(x,y,z);
                void Layer(float lo,float hi,float b,float t,float depth,Color c,int type,float power=0){
                    Vector3 Q(float a,float e)=>o+across*a+up*e+outwards*depth;
                    town.Quad(Q(lo,b),Q(hi,b),Q(hi,t),Q(lo,t),c,type,power);
                }
                Layer(-half-.095f,half+.095f,-.114f,h+.095f,.025f,jet,0);
                Layer(-half,half,0,h,.048f,linen,4,exposure);
                int leaves=half>.724f?3:2;
                for(int i=1;i<leaves;i++){
                    float u=Lerp(-half,half,(float)i/leaves);
                    Layer(u-.036f,u+.036f,0,h,.074f,steel,0);
                }
                Layer(-half-.147f,half+.147f,-.154f,-.047f,.124f,mortar,0);
                if((key+rooms)%3==0)Layer(-half,half,h*.778f,h*.804f,.082f,jet,0);
                if(lit)Spot(o+outwards*.86f,2.21f,.0f,exposure*.42f,.0f);
            }
            for(int j=-1;j<=1;j+=2){
                Window(j*w*.612f,d,Roll(.79f,1.02f),w*Roll(.196f,.257f),Roll(1.05f,1.41f),site.x,site.z,true);
                Window(j*w,d*.22f,1.01f,.72f,1.14f,-j*site.z,j*site.x,false);
            }
            float entry=Roll(-.14f,.14f);
            float front=d+.09f;
            Block(entry,.08f,front,1.124f,2.26f,.17f,wood);
            Block(entry,.137f,front+.104f,.928f,2.073f,.052f,who%2==0?steel:lintel);
            Block(entry,.982f,front+.154f,.691f,1.148f,.034f,jet);
            Block(entry+.374f,.83f,front+.173f,.063f,.562f,.063f,mortar);
            Block(entry,2.43f,d+.584f,1.876f,.138f,1.20f,roof,3,.9f);
            if(id%3!=0){
                Block(entry,2.283f,d+.361f,.57f,.132f,.166f,Ink(255,178,84),5,.71f);
                Spot(P(entry,0,d+1.026f),2.93f,0,.67f,0);
                Glimmer(P(entry,2.34f,d+.461f),1.167f,.38f,Ink(255,164,81));
            }
            // Compact threshold and a turn along the facade for large height differences.
            float sign=key%2==0?1:-1;
            int steps=Clamp(CeilToInt((pad+.148f-On(T(entry,d+1.19f)).y)/.204f),2,10);
            float span=Min(steps*.287f,w-.75f);
            float end=On(T(entry+sign*span,d+.956f)).y-pad-.023f;
            for(int k=0;k<steps;k++){
                float x=entry+sign*(k==0?0:(k+.5f)*span/steps+.36f);
                float W0=k==0?1.116f:span/steps+.043f;
                float top=Lerp(.16f,end,(float)k/steps);
                float baseY=Min(top-.085f,On(T(x,d+.859f)).y-pad-.63f);
                Block(x,baseY,d+.838f,W0,top-baseY,1.258f,Color.Lerp(stone,mortar,.28f+k*.04f),1);
            }
            if(steps>4)Block(entry-sign*.531f,floor-pad,d+.865f,.115f,1.034f+pad-floor,.906f,stone,1);
            // Iron gutter and a short boundary return do not extend into the kerb.
            Block(-w+.10f,.061f,d+.111f,.079f,height-.05f,.083f,steel);
            float wallX=-sign*(w-.11f);
            Vector3 post=On(T(wallX,d+1.06f));
            Block(wallX,post.y-pad-.24f,d+1.06f,.56f,1.09f,.51f,stone,1);
            Block(wallX,post.y-pad+.843f,d+1.06f,.67f,.127f,.61f,mortar);
            Spot(site.center,Max(w,d)*1.96f,.96f,0,0);
            doors.Add(On(T(entry+sign*(span*.823f+.357f),d+2.115f))+up*.092f);
            dwellings++;
        }


        // A linear, mipmapped light and ground contact field. X=-288..288 Z=-275..-131.
        const int W0=1024,H0=256;
        const float Scale=W0/576f;
        readonly Color[] texels=new Color[W0*H0];
        void Spot(Vector3 center,float radius,float shade,float warm,float cool){
            float u=(center.x+288)*Scale-.5f,v=(center.z+275)*Scale-.5f;
            float r=Max(1.31f,radius*Scale);
            for(int y=Max(0,FloorToInt(v-r));y<Min(H0,CeilToInt(v+r)+1);y++)
                for(int x=Max(0,FloorToInt(u-r));x<Min(W0,CeilToInt(u+r)+1);x++){
                    float fall=Max(0,1-((x-u)*(x-u)+(y-v)*(y-v))/(r*r));fall*=fall;
                    int index=y*W0+x;
                    var c=texels[index];
                    c.r=Max(c.r,fall*shade);c.g=Clamp01(c.g+fall*warm);c.b=Clamp01(c.b+fall*cool);
                    texels[index]=c;
                }
        }
        static float RoadDepth(float x)=>11.53f+.68f*Sin(x*.092f);
        static Vector3 Road(float x)=>V(x,3.28f+.084f*Sin(x*.089f),-ShoreDepth(x)-RoadDepth(x));
        static Vector3 ToSea(float x)=>Vector3.Cross(Road(x+1)-Road(x-1),Vector3.up).normalized;
        void SaveField(){
            for(int i=0;i<22;i++){
                float x=i*17.65f-186;
                var c=Road(x)+ToSea(x)*2.37f;
                Spot(c,7.68f,0,i%4==1?.22f:.65f,i%4==1?.76f:.32f);
                Spot(c,3.68f,0,.26f,.14f);
            }
            var map=new Texture2D(W0,H0,TextureFormat.RGBA32,true,true){name="Inlet light",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            map.SetPixels(texels);map.Apply(true,true);
            map=IslandDrive.Save(map,Dir+"Inlet light.asset");
            foreach(var mat in new[]{weather.seasonalHills,weather.coastalRoad}){
                if(!mat.HasProperty("_VillageLight"))throw new Exception("Missing ground field "+mat.name);
                mat.SetTexture("_VillageLight",map);EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);
            }
        }
        public void Make(){
            var before=island.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Jeju Cozy Loft coastal homes").ToArray();
            if(before.Length!=5)throw new Exception("Coast houses drifted");
            Earthwork();
            for(int k=0;k<plan.Length;k++)Home(plan[k],k);
            if(dwellings!=35||rooms!=140||minEmbed<.33f)throw new Exception("Missing houses or footings");
            var finish=IslandDrive.Save(new Material(Shader.Find("Tide House/Gamsu terraces")){name="Doorstep light"},Dir+"Doorstep light.mat");
            AddWeather(finish);
            var shell=town.Bake();Put("Gamsu terraces",shell,finish);
            foreach(var r in before)Retire(r.transform);
            GamsuCoachwork.Fit(weather);
            Gateways(finish);
            Groves();
            Lamps();
            SaveField();
            Debug.Log("TERRACES homes="+dwellings+" windows="+rooms+" lit="+glowing+" min embed="+minEmbed+" max rise="+maxRise+" vertices="+town.p.Count);
        }
    }
}

