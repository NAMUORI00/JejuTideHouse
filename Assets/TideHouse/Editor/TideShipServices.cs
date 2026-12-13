using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

public static partial class TideHouse
{
    // Two shallow service bays. +Z faces the viewer in the local plane, Y=0
    // is finished deck level. Each bay is a single indexed draw with no
    // per-bolt scene objects, realtime lights or per-frame Udon work.
    sealed class ServiceBay
    {
        const float tau=2*PI;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Color32 Col(int hex,int type=1)
        {
            Color c=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            c=c.linear;c.a=type*.125f;return c;
        }
        static readonly Color32 skin=Col(0xD4D2C3), shade=Col(0x989d91), lid=Col(0xe1dfd1),
            zinc=Col(0x879595,2),satin=Col(0xbfc6ba,2),clip=Col(0x596562,2),
            rubber=Col(0x2c3030,4), coil=Col(0x3c4546,5), deep=Col(0x1a2224,4),
            green=Col(0x496869),aqua=Col(0x6e938e),rust=Col(0xb45d3f),
            silk=Col(0xc39e78,3), brass=Col(0xd19d59,2), ready=Col(0xaadaad,7),
            reading=Col(0xf3c788,7);
        readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        readonly List<Color32> c=new List<Color32>();
        readonly List<int> ix=new List<int>();
        readonly Transform root;
        public ServiceBay(Transform owner,bool west)
        {
            root=Group(west?"Port - sea air pump":"Starboard - shore service",owner);
            root.SetPositionAndRotation(west?V(-3.38f,.66f,1.69f):V(3.38f,.66f,4.66f),Quaternion.Euler(0,west?-90:90,0));
        }
        int Add(Vector3 q,Vector3 normal,Color32 tint)
        {
            v.Add(q);n.Add(normal);c.Add(tint);return v.Count-1;
        }
        void Face(int a,int b,int d,int e)
        {
            if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[d]-v[a]),n[a])<0)(b,e)=(e,b);
            ix.Add(a);ix.Add(b);ix.Add(d);ix.Add(a);ix.Add(d);ix.Add(e);
        }
        void Cap(int[] ring,Vector3 center,Vector3 normal,Color32 tint)
        {
            int mid=Add(center,normal,tint);
            foreach(var k in ring)Add(v[k],normal,tint);
            bool reverse=Vector3.Dot(Vector3.Cross(v[mid+1]-center,v[mid+2]-center),normal)<0;
            for(int j=0;j<ring.Length;j++)
            {
                int a=mid+1+j,b=mid+1+(j+1)%ring.Length;
                ix.Add(mid);ix.Add(reverse?b:a);ix.Add(reverse?a:b);
            }
        }
        void BoxAt(Vector3 p,Vector3 size,Color32 tint,float fillet=0)
        {
            var r=size*.5f;
            float round=Min(fillet,Min(r.x,r.y)*.86f);
            var pts=new List<Vector3>();
            for(int k=0;k<4;k++)
            {
                Vector3 corner=V(k==0||k==3?r.x-round:round-r.x,k<2?r.y-round:round-r.y,0);
                int count=round>0?3:1;
                for(int j=0;j<count;j++)
                {
                    float a=(k+j*.5f)*tau*.25f;
                    pts.Add(corner+V(Cos(a),Sin(a),0)*round);
                }
            }
            int[] a0=new int[pts.Count],a1=new int[pts.Count];
            for(int j=0;j<pts.Count;j++)
            {
                Vector3 m=pts[j],z=pts[(j+1)%pts.Count],h=Vector3.Cross(z-m,Z).normalized;
                int k=a0[j]=Add(p+m-Z*r.z,h,tint);
                Add(p+z-Z*r.z,h,tint);
                Add(p+z+Z*r.z,h,tint);
                a1[j]=Add(p+m+Z*r.z,h,tint);
                Face(k,k+1,k+2,k+3);
            }
            Cap(a0,p-Z*r.z,-Z,tint);
            Cap(a1,p+Z*r.z,Z,tint);
        }
        void B(float x,float y,float z,float dx,float dy,float dz,Color32 tint,float fillet=0)
            =>BoxAt(V(x,y,z),V(dx,dy,dz),tint,fillet);
        // Parallel transport rings through elbows. Curved conduit, hand pulls
        // and the spiral line share one continuous surface up to the ferrules.
        void Tube(IList<Vector3> trail,float rad,Color32 tint,int sides=8,bool caps=true)
        {
            int[] prev=null;
            Vector3 u=Z;
            for(int i=0;i<trail.Count;i++)
            {
                var b=trail[Min(i+1,trail.Count-1)]-trail[Max(i-1,0)];
                var tangent=b.normalized;
                if(Abs(Vector3.Dot(u,tangent))>.967f)u=Y;
                u=Vector3.ProjectOnPlane(u,tangent).normalized;
                var h=Vector3.Cross(tangent,u);
                var ring=new int[sides];
                for(int k=0;k<sides;k++)
                {
                    var a=tau*k/sides;
                    var normal=u*Cos(a)+h*Sin(a);
                    ring[k]=Add(trail[i]+normal*rad,normal,tint);
                }
                if(prev!=null)for(int k=0;k<sides;k++)
                {
                    int j=(k+1)%sides;
                    Face(prev[k],prev[j],ring[j],ring[k]);
                }
                if(caps&&i==0)Cap(ring,trail[i],-tangent,tint);
                if(caps&&i==trail.Count-1)Cap(ring,trail[i],tangent,tint);
                prev=ring;
            }
        }
        void Pipe(Vector3 a,Vector3 b,float r,Color32 col,int sides=8,bool caps=true)
            =>Tube(new[]{a,b},r,col,sides,caps);
        void Disc(Vector3 p,float radius,float depth,Color32 col,int count=12)
            =>Pipe(p-Z*(depth*.5f),p+Z*(depth*.5f),radius,col,count);
        void Loop(Vector3 p,float r,float width,Color32 tint,int count=36)
        {
            List<Vector3> q=new List<Vector3>();
            for(int i=0;i<=count;i++)
            {
                float theta=tau*i/count;
                q.Add(p+V(Cos(theta),Sin(theta),0)*r);
            }
            Tube(q,width,tint,6,false);
        }
        void Pull(Vector3 p,float half,Color32 col)
        {
            Tube(new[]{p-X*half,p-X*half+Z*.043f,p-X*(half-.013f)+Z*.056f,
                p+X*(half-.013f)+Z*.056f,p+X*half+Z*.043f,p+X*half},.009f,col);
        }
        void WorkLight(float x)
        {
            B(x,1.747f,.027f,.249f,.143f,.066f,green,.018f);
            B(x,1.747f,.093f,.279f,.1f,.093f,rubber,.013f);
            B(x,1.737f,.154f,.22f,.042f,.05f,reading,.013f);
            B(x,1.795f,.124f,.31f,.029f,.185f,green,.012f);
            for(int j=-2;j<=2;j++)B(x+.048f*j,1.742f,.181f,.005f,.061f,.006f,clip);
            Pipe(V(x,1.812f,.041f),V(x,2.033f,.041f),.014f,zinc);
            B(x,2.017f,.022f,.078f,.083f,.068f,clip,.018f);
            B(x,1.941f,.024f,.052f,.018f,.065f,satin);
        }
        void Hit(string label,Vector3 center,Vector3 size)=>Bound(root,label,center,size);
        public void Pump()
        {
            // Louvered seawater-resistant cabinet on bolted isolation skids.
            foreach(float x in new[]{.473f,1.178f})
            {
                B(x,.038f,.347f,.126f,.08f,.612f,clip,.012f);
                B(x,.086f,.345f,.102f,.024f,.49f,rubber);
                B(x,.115f,.344f,.13f,.036f,.518f,zinc,.007f);
                foreach(float z in new[]{.077f,.62f})
                    Pipe(V(x,.078f,z),V(x,.091f,z),.018f,satin,6);
            }
            B(.812f,.539f,.334f,1.072f,.807f,.417f,skin,.036f);
            B(.812f,.927f,.337f,1.086f,.052f,.426f,lid,.017f);
            B(.812f,.158f,.338f,1.081f,.048f,.424f,shade,.013f);
            B(1.072f,.537f,.544f,.008f,.724f,.004f,shade);
            B(1.21f,.69f,.547f,.182f,.047f,.008f,green,.008f);
            B(1.176f,.69f,.552f,.083f,.009f,.004f,brass);
            Disc(V(1.264f,.69f,.554f),.008f,.005f,ready);
            for(int j=0;j<9;j++)
                B(1.203f,.245f+.028f*j,.545f,.177f,.009f,.006f,clip,.004f);
            for(int j=0;j<12;j++)
                B(.274f,.266f+.048f*j,.324f,.005f,.018f,.274f,clip);
            foreach(float y in new[]{.211f,.859f})
                foreach(float x in new[]{.342f,1.012f,1.11f,1.312f})
                    Disc(V(x,y,.547f),.008f,.009f,zinc,6);
            var motor=V(.68f,.531f,.552f);
            Disc(motor,.321f,.016f,deep,48);
            Disc(motor+Z*.011f,.283f,.012f,coil,48);
            Loop(motor+Z*.018f,.307f,.012f,shade,48);
            for(int k=0;k<8;k++)
            {
                float a=tau*(k+.5f)/8;
                var dir=X*Cos(a)+Y*Sin(a);
                Pipe(motor+dir*.048f+Z*.037f,motor+dir*.314f+Z*.033f,.005f,clip,6,false);
            }
            for(int k=0;k<8;k++)Loop(motor+Z*.043f,.068f+.032f*k,.0038f,zinc,36);
            Disc(motor+Z*.04f,.065f,.02f,clip,24);
            Disc(motor+Z*.051f,.046f,.013f,satin,20);
            Disc(motor+Z*.061f,.012f,.007f,clip,6);
            Hit("Heat pump cabinet",V(.81f,.48f,.334f),V(1.104f,.96f,.55f));

            // A weatherproof disconnect and two insulated returns turn back
            // into the cladding. No exposed ends or pipes across the window.
            B(1.719f,.83f,.036f,.24f,.28f,.106f,clip,.018f);
            B(1.719f,.83f,.101f,.221f,.243f,.056f,skin,.012f);
            Disc(V(1.72f,.836f,.137f),.063f,.034f,green,18);
            B(1.717f,.836f,.159f,.021f,.079f,.016f,brass,.008f);
            for(int i=0;i<2;i++)
            {
                float x=1.471f+i*.084f,y=.407f-i*.118f,z=.26f+i*.087f;
                Tube(new[]{V(1.336f,y,z),V(x-.041f,y,z),V(x,y+.032f,z),V(x,y+.064f,z-.016f),
                    V(x,.693f,.094f),V(x,.718f,.065f),V(x,.718f,.002f)},.026f,lid,12);
                Disc(V(x,.718f,.019f),.047f,.05f,rubber);
                Pipe(V(1.353f,y,z),V(1.407f,y,z),.035f,brass,8);
            }
            Tube(new[]{V(1.713f,.708f,.066f),V(1.713f,.322f,.066f),V(1.691f,.248f,.081f),
                V(1.58f,.203f,.133f),V(1.34f,.203f,.17f)},.014f,rubber);
            B(1.713f,.503f,.038f,.073f,.02f,.095f,zinc);
            // Water treatment / strainer compartment with a protected pipe
            // pair, drain, filter canisters and a service head above it.
            B(2.372f,.08f,.226f,.791f,.166f,.47f,clip,.025f);
            B(2.37f,.366f,.218f,.804f,.501f,.418f,green,.026f);
            B(2.37f,.372f,.441f,.731f,.416f,.031f,aqua,.018f);
            B(2.37f,.632f,.253f,.848f,.052f,.465f,shade,.009f);
            Pull(V(2.37f,.503f,.454f),.096f,satin);
            for(int i=0;i<5;i++)B(2.37f,.229f+.033f*i,.457f,.44f,.01f,.008f,clip,.005f);
            B(2.378f,1.036f,.074f,.696f,.483f,.179f,clip,.022f);
            B(2.378f,1.262f,.181f,.723f,.069f,.325f,shade,.014f);
            Pipe(V(2.01f,1.128f,.207f),V(2.749f,1.128f,.207f),.037f,zinc,12);
            for(int j=0;j<2;j++)
            {
                float x=2.242f+j*.259f;
                Pipe(V(x,.761f,.234f),V(x,1.068f,.234f),.089f,lid,16);
                Pipe(V(x,1.049f,.234f),V(x,1.138f,.234f),.102f,green,16);
                Pipe(V(x,.747f,.234f),V(x,.783f,.234f),.08f,zinc,16);
                Pipe(V(x,.708f,.234f),V(x,.75f,.234f),.023f,brass);
                Pipe(V(x,.615f,.234f),V(x,.709f,.234f),.015f,clip);
            }
            foreach(float x in new[]{2.028f,2.713f})
            {
                Pipe(V(x,.635f,.203f),V(x,1.132f,.203f),.028f,brass,12);
                Pipe(V(x,.699f,.203f),V(x,.749f,.203f),.042f,zinc);
                Disc(V(x,1.133f,.258f),.043f,.1f,brass);
                B(x,1.133f,.309f,.096f,.026f,.018f,rust,.007f);
            }
            Hit("Water service cabinet",V(2.37f,.651f,.259f),V(.853f,1.302f,.539f));
            WorkLight(1.94f);
        }
        public void Utility()
        {
            // The white lifebuoy is a fixed landmark to starboard. Leave its
            // projection and a clear hand width on either side unobstructed.
            B(.893f,.061f,.277f,1.451f,.126f,.534f,clip,.011f);
            B(.894f,.313f,.284f,1.482f,.436f,.537f,green,.033f);
            B(.894f,.511f,.285f,1.494f,.031f,.542f,rubber,.014f);
            B(.894f,.555f,.288f,1.515f,.063f,.572f,aqua,.026f);
            for(int k=0;k<6;k++)B(.894f,.59f,.058f+.09f*k,1.425f,.011f,.085f,shade,.005f);
            foreach(float x in new[]{.359f,1.427f})
            {
                B(x,.475f,.569f,.108f,.143f,.033f,clip,.013f);
                B(x,.497f,.588f,.066f,.073f,.017f,satin,.011f);
                Disc(V(x,.444f,.59f),.017f,.013f,brass);
            }
            Pull(V(.898f,.378f,.55f),.137f,satin);
            Hit("Hawser locker",V(.895f,.298f,.311f),V(1.535f,.596f,.608f));
            // Shore power and washdown inlets recessed behind raised lips.
            B(.596f,1.083f,.045f,.694f,.72f,.108f,zinc,.031f);
            B(.596f,1.083f,.114f,.676f,.704f,.061f,skin,.021f);
            B(.596f,1.088f,.15f,.621f,.655f,.018f,green,.017f);
            B(.596f,1.439f,.119f,.736f,.042f,.261f,shade,.014f);
            B(.596f,1.269f,.165f,.507f,.161f,.027f,rubber,.016f);
            B(.537f,1.265f,.182f,.314f,.102f,.011f,clip,.014f);
            for(int i=0;i<5;i++)
            {
                float x=.42f+.056f*i;
                B(x,1.265f,.203f,.033f,.062f,.038f,i==0?rust:skin,.006f);
                B(x,1.317f,.18f,.025f,.009f,.009f,i==1?ready:shade);
            }
            Disc(V(.773f,1.26f,.191f),.051f,.042f,zinc,18);
            Disc(V(.773f,1.26f,.211f),.043f,.012f,skin,18);
            Pipe(V(.773f,1.26f,.22f),V(.794f,1.283f,.22f),.0035f,deep,6);
            for(int k=0;k<2;k++)
            {
                float x=.459f+.268f*k;
                Disc(V(x,.975f,.193f),.104f,.081f,rubber,24);
                Disc(V(x,.975f,.238f),.094f,.061f,k==0?rust:zinc,24);
                Disc(V(x,.975f,.269f),.067f,.015f,k==0?skin:green,24);
                B(x,1.067f,.255f,.104f,.031f,.054f,satin,.012f);
                B(x,.889f,.266f,.061f,.034f,.045f,brass,.012f);
                Pipe(V(x,.722f,.074f),V(x,.584f,.074f),.026f,zinc,10);
            }
            // Cleat, fairlead and neatly coiled towing line. Physical diameter
            // and spacing are constant so adjacent turns cannot intersect.
            B(1.361f,1.286f,.029f,.464f,.11f,.084f,green,.02f);
            foreach(float x in new[]{1.238f,1.494f})
            {
                Disc(V(x,1.286f,.118f),.032f,.193f,satin);
                Disc(V(x,1.286f,.216f),.044f,.026f,brass);
                Disc(V(x,1.286f,.238f),.018f,.021f,clip,6);
            }
            var bundle=new List<Vector3>();
            for(int i=0;i<=200;i++)
            {
                float t=i/200f,a=t*tau*5-.39f;
                float d=.149f+t*.111f;
                bundle.Add(V(1.366f+d*Cos(a),1.11f+d*1.151f*Sin(a),.155f+.008f*Sin(a*3)));
            }
            Tube(bundle,.0091f,silk,8);
            Pipe(bundle[0],bundle[0]-Y*.061f,.012f,rust,8);
            Tube(new[]{bundle.Last(),V(1.624f,.939f,.175f),V(1.605f,.779f,.186f),V(1.594f,.729f,.171f)},.0092f,silk);
            Pipe(V(1.598f,.751f,.178f),V(1.591f,.719f,.168f),.012f,rust);
            foreach(int sign in new[]{-1,1})
                B(1.366f+.214f*sign,1.109f,.155f,.104f,.045f,.039f,green,.007f);
            WorkLight(.756f);
        }
        public HarbourSwitch Contact(TideLocalViews board,Material mat,bool west)
        {
            int circuit=west?23:24;
            string title=west?"실외기 작업등":"계류함 작업등";
            // Springs and finger targets match the house's existing wall keys.
            float x=west?1.687f:.125f,y=west?1.185f:1.088f;
            B(x,y,.014f,.129f,.166f,.062f,green,.016f);
            B(x,y,.05f,.115f,.154f,.012f,satin,.013f);
            B(x,y,.056f,.1f,.139f,.008f,clip,.011f);
            B(x,y,.061f,.076f,.094f,.006f,rubber,.008f);
            foreach(int sign in new[]{-1,1})Disc(V(x,y+sign*.055f,.061f),.004f,.004f,zinc,6);
            var source=board.fittings.Where(k=>k.circuit==22&&!k.rotary)
                .OrderByDescending(k=>k.cap.localScale.x).First();
            var p=Group(title,root);p.localPosition=V(x,y,.07f);
            var target=p.gameObject.AddComponent<BoxCollider>();
            target.size=V(.143f,.172f,.031f);
            target.center=V(0,0,.009f);target.isTrigger=true;
            var sw=p.gameObject.AddUdonSharpComponent<HarbourSwitch>();
            sw.room=board;sw.circuit=circuit;sw.rotary=false;sw.isOn=true;
            sw.cap=Group("Sealed rocker",p);sw.travel=source.travel;
            sw.cap.localRotation=Quaternion.Euler(sw.travel,0,0);
            var mf=sw.cap.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh=source.enamel.GetComponent<MeshFilter>().sharedMesh;
            sw.live=source.live;sw.idle=source.idle;
            sw.enamel=sw.cap.gameObject.AddComponent<MeshRenderer>();
            sw.enamel.sharedMaterial=sw.live;
            var b=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);
            b.DisableInteractive=false;b.proximity=2.65f;b.InteractionText=title;
            UdonSharpEditorUtility.CopyProxyToUdon(sw);
            EditorUtility.SetDirty(b);
            var lamp=Group(title+" / Downlight",root);
            lamp.localPosition=V(west?1.94f:.756f,1.68f,.265f);
            var bulb=lamp.gameObject.AddComponent<Light>();
            bulb.type=LightType.Point;bulb.shadows=LightShadows.None;
            bulb.renderMode=LightRenderMode.Auto;
            bulb.color=new Color(1,.751f,.503f);bulb.intensity=.87f;bulb.range=1.94f;
            bulb.cullingMask=1<<root.gameObject.layer;
            if(west)board.portWork=bulb;else board.starWork=bulb;
            board.serviceEnamel=mat;
            return sw;
        }
        public void Commit(string id,Material material)
        {
            var data=new Mesh{name=id};
            if(v.Count>65534)data.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            data.SetVertices(v);data.SetNormals(n);data.SetColors(c);data.SetTriangles(ix,0);
            data.RecalculateBounds();
            var mesh=IslandDrive.Save(data,Supply+id+".asset");
            var go=IslandDrive.Model(id,root,mesh,material);
            float span=0;
            foreach(var p in v)
            {
                if(p.y<-.01f||p.z<-.055f||p.z>.69f)throw new Exception("Check mounting face "+p);
                span=Max(span,p.z);
            }
            Debug.Log("BAY "+id+" verts="+v.Count+" triangles="+ix.Count/3+" clear="+(6.62f-3.38f-span));
        }
    }

    public static void FitShipServices()
    {
        CheckHouse();
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions{IsEditorBuild=true});
        const string service="Ventilation and shore power";
        if(GameObject.Find(service))return;
        var work=Group(service,WaterHouse);
        var shader=Shader.Find("Tide House/Marine fittings");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Check deck paint");
        const string key="Deck service enamel";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Supply+key+".mat");
        if(!mat){mat=new Material(shader){name=key};AssetDatabase.CreateAsset(mat,Supply+key+".mat");}
        var board=O.FindObjectOfType<TideLocalViews>();
        var port=new ServiceBay(work,true);port.Pump();
        var stb=new ServiceBay(work,false);stb.Utility();
        board.fittings=board.fittings.Concat(new[]{port.Contact(board,mat,true),stb.Contact(board,mat,false)}).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(board);
        EditorUtility.SetDirty(board);
        port.Commit("Salt air and filter bank",mat);
        stb.Commit("Coiled line and sockets",mat);
        var wx=O.FindObjectOfType<JejuCozyLoft.JejuTimeWeatherController>();
        if(!wx.outdoorWeatherMaterials.Contains(mat))
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{mat}).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        EditorUtility.SetDirty(wx);
        Physics.SyncTransforms();
        int points=0;
        foreach(int side in new[]{-1,1})for(int j=0;j<=20;j++)for(int l=0;l<=7;l++)
        {
            var q=V(side*(4.38f+l*.204f),.961f,2.07f+j*.125f);
            if(Physics.CheckCapsule(q,q+Vector3.up*1.32f,.259f,~0,QueryTriggerInteraction.Ignore))
                throw new Exception("Check outer deck clearance "+q);
            points++;
        }
        Debug.Log("WORKDECK_CLEAR "+points);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
