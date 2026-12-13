using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UdonSharp;
using UdonSharpEditor;
using VRC.SDK3.Components;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Board=TideLocalViews;

// In metres. Each socket is measured against the existing furniture. The
// housing is baked per room. Only the cap and a stationary hit target are live.
public static class HarbourFittings
{
    const string A="Assets/TideHouse/";
    const string Folder=A+"Switchgear/";
    static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Transform Child(Transform parent,string name) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    static void Dirty(O item) {
        EditorUtility.SetDirty(item);
        if(PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
    static void CopyUdon(UdonSharpBehaviour obj) {
        UdonSharpEditorUtility.CopyProxyToUdon(obj);
        Dirty(obj);
        Dirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(obj));
    }
    static MeshRenderer Renderer(Transform t,Mesh mesh,Material m) {
        var f=t.GetComponent<MeshFilter>();if(!f)f=t.gameObject.AddComponent<MeshFilter>();
        f.sharedMesh=mesh;Dirty(f);
        var a=t.GetComponent<MeshRenderer>();if(!a)a=t.gameObject.AddComponent<MeshRenderer>();
        a.sharedMaterial=m;
        a.shadowCastingMode=ShadowCastingMode.Off;
        a.lightProbeUsage=LightProbeUsage.BlendProbes;
        a.reflectionProbeUsage=ReflectionProbeUsage.Simple;
        a.allowOcclusionWhenDynamic=false;Dirty(a);
        return a;
    }
    static Material Surface(string name,float pilot) {
        var source=AssetDatabase.LoadAssetAtPath<Shader>(A+"Shaders/JoineryControls.shader");
        if(!source || ShaderUtil.ShaderHasError(source))throw new Exception("Enamel shader");
        var path=Folder+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
        mat.shader=source;
        mat.SetFloat("_Pilot",pilot);
        Dirty(mat);return mat;
    }
    static Color32 Finish(int rgb,byte type=0) {
        Color32 c=new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
        c.a=type;return c;
    }
    static readonly Color32
        shadow=Finish(0x312922), bakelite=Finish(0x383335),
        gasket=Finish(0x51483c), amber=Finish(0x965323,3), brass=Finish(0xbc8d55,2),
        gold=Finish(0xd6b077,2), fluted=Finish(0x956740,2), groove=Finish(0x674f3b,2),
        ash=Finish(0xa6754f,1), walnut=Finish(0x734934,1), rosewood=Finish(0x563628,1),
        porcelain=Finish(0xf3e7cf), edge=Finish(0xc5b89f), enamel=Finish(0x48605b),
        ink=Finish(0x69513a,5), flax=Finish(0xc4a67f,4), chalk=Finish(0xece1c4,5);

    sealed class Parts
    {
        readonly List<Vector3> p=new List<Vector3>(), n=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> c=new List<Color32>();
        readonly List<int> tri=new List<int>();
        public Quaternion rot=Quaternion.identity;
        public Vector3 org;
        public float scale=1;
        int Pt(Vector3 a,Vector3 normal,Color32 tint){
            p.Add(org+rot*(a*scale));
            uv.Add(new Vector2(a.x+a.z*.39f,a.y+a.z*.52f)*scale);
            n.Add(rot*normal);c.Add(tint);return p.Count-1;
        }
        void Tri(int i,int j,int k){tri.Add(i);tri.Add(j);tri.Add(k);}
        void Quad(int i,int j,int k,int l){Tri(i,j,k);Tri(k,l,i);}
        // Round-over in plan, two tangencies on the front edge. Positive local Z
        // points out of the wall. For the viewer, right is therefore minus X.
        public void Slab(float x,float y,float z,float w,float h,float depth,float r,float bevel,Color32 tint,int arc=3,float angle=0) {
            r=Min(Min(w,h)*.5f,r);
            bevel=Clamp(bevel,0,Min(r*.96f,depth*.75f));
            Vector3 center=V(x,y,z);var spin=Quaternion.AngleAxis(angle,Z);
            bool round=Abs(w-h)<.000001f && Abs(w*.5f-r)<.000001f;
            int m=round?arc:arc+1, count=4*m;
            int top=Pt(center+Z*depth,Z,tint),bottom=Pt(center,-Z,tint);
            int stride=bevel>0?5:4;
            int first=p.Count;
            for(int i=0;i<count;i++){
                int quadrant=i/m;
                float a=(quadrant+(i%m)/(float)arc)*PI*.5f;
                Vector3 dir=spin*V(Cos(a),Sin(a),0);
                var turn=spin*V((quadrant==0||quadrant==3?1:-1)*(w*.5f-r),(quadrant<2?1:-1)*(h*.5f-r),0);
                var rim=center+turn+dir*r;
                Pt(rim,-Z,tint);
                Pt(rim,dir,tint);
                Pt(rim+Z*(depth-bevel),dir,tint);
                if(bevel>0)Pt(rim+Z*(depth-bevel*.293f)-dir*(bevel*.293f),(Z+dir).normalized,tint);
                Pt(rim+Z*depth-dir*bevel,Z,tint);
            }
            for(int i=0;i<count;i++){
                int l=first+i*stride,b=first+((i+1)%count)*stride;
                Tri(bottom,b,l);
                for(int k=1;k<(bevel>0?4:2);k++)Quad(l+k,b+k,b+k+1,l+k+1);
                Tri(top,l+stride-1,b+stride-1);
            }
        }
        public void Disc(float x,float y,float z,float r,float d,Color32 mat,int pieces=5,float bevel=.0008f){
            Slab(x,y,z,2*r,2*r,d,r,bevel,mat,pieces);
        }
        // The legends are geometry in the cap. No canvas, glyph font or projector.
        public void Stroke(float x1,float y1,float x2,float y2,float z,float width,Color32 col){
            Vector3 a=V(x1,y1,z),b=V(x2,y2,z);
            var d=Vector3.Cross(Z,(b-a).normalized)*(width*.5f);
            Quad(Pt(a-d,Z,col),Pt(b-d,Z,col),Pt(b+d,Z,col),Pt(a+d,Z,col));
        }
        public void Arc(float x,float y,float r,float a0,float a1,float z,float width,Color32 col,int seg=18){
            for(int i=0;i<seg;i++){
                float a=Lerp(a0,a1,i/(float)seg)*Deg2Rad,b=Lerp(a0,a1,(i+1f)/seg)*Deg2Rad;
                Stroke(x+r*Cos(a),y+r*Sin(a),x+r*Cos(b),y+r*Sin(b),z,width,col);
            }
        }
        public Mesh Bake(string name){
            var path=Folder+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh=!mesh;
            if(fresh)mesh=new Mesh(){name=name};
            else mesh.Clear(false);
            mesh.indexFormat=p.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(c);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            mesh.RecalculateBounds();
            if(fresh)AssetDatabase.CreateAsset(mesh,path);
            Dirty(mesh);return mesh;
        }
    }
    sealed class Shop
    {
        public readonly Transform root;
        public readonly Board board;
        readonly Material on,off;
        readonly List<HarbourSwitch> pieces=new List<HarbourSwitch>();
        readonly HarbourSwitch[] reuse;
        readonly Dictionary<string,Mesh> caps=new Dictionary<string,Mesh>();
        readonly Dictionary<string,Parts> frames=new Dictionary<string,Parts>();
        string section;
        public Shop(Board control) {
            board=control;
            var placed=GameObject.Find("Hand fitted switches");
            root=placed?placed.transform:Child(null,"Hand fitted switches");
            // The portable reading lamp is fixed to the tea table, outside this bank.
            reuse=placed&&board.fittings!=null?board.fittings.Where(k=>!k||k.circuit!=21).ToArray():null;
            if(placed&&(!board||reuse==null||reuse.Length==0||reuse.Any(k=>!k||k.transform.parent!=root||k.room!=board)))
                throw new Exception("Existing joinery is incomplete");
            on=Surface("Lit pilot",1);
            off=Surface("Resting pilot",0);
        }
        public void Room(string room){section=room;if(!frames.ContainsKey(room))frames[room]=new Parts();}
        Parts At(Vector3 point,Quaternion face,float size=1) {
            var f=frames[section];
            f.org=point;f.rot=face;f.scale=size;
            return f;
        }
        static Quaternion Frame(Vector3 dir,Vector3 top){
            return Quaternion.LookRotation(dir,top==Vector3.zero ? (Abs(dir.y)>.85f ? Z : Y) : top);
        }
        static void Screw(Parts f,float x,float y,float z,int turn=1){
            f.Disc(x,y,z,.00395f,.00075f,groove,3);
            f.Disc(x,y,z+.00065f,.00344f,.00123f,gold,3);
            f.Stroke(x-.0024f,y-.0011f*turn,x+.0024f,y+.0011f*turn,z+.0020f,.00086f,shadow);
        }
        public void FinishRoom(){
            if(reuse!=null&&reuse.Any(item=>!pieces.Contains(item)))throw new Exception("Unclaimed rocker");
            foreach(var f in frames){
                var name=f.Key+" switch plates";var trim=root.Find(name);
                Renderer(trim?trim:Child(root,name),f.Value.Bake(f.Key+" joinery"),off);
            }
            if(board.fittings!=null)
                pieces.AddRange(board.fittings.Where(k=>k&&k.circuit==21));
            board.fittings=pieces.ToArray();
            var src=board.switchClick;
            if(!src || !board.worldEffects.Contains(src))throw new Exception("Click channel");
            src.spatialBlend=1;src.spatialize=true;src.dopplerLevel=0;
            src.rolloffMode=AudioRolloffMode.Linear;
            src.minDistance=1.35f;src.maxDistance=4.3f;
            var space=src.GetComponent<VRCSpatialAudioSource>();
            if(!space)space=src.gameObject.AddComponent<VRCSpatialAudioSource>();
            space.EnableSpatialization=true;space.UseAudioSourceVolumeCurve=true;space.Gain=0;
            space.Near=src.minDistance;space.Far=src.maxDistance;
            Dirty(src);Dirty(space);
            CopyUdon(board);
            foreach(var sw in pieces)CopyUdon(sw);
            Debug.Log("HARDWARE SAVED "+pieces.Count+" keys, "+frames.Count+" groups, "+caps.Count+" cap patterns");
        }

        enum Kind { Ceramic,Toffee,Timer,Stair,Reading,Dial,Power,Dim,Leaf,Star,Ceiling,Landing,Wall,Mirror,Vanity,FootRight,FootLeft,Down,Porch,All,Task,Glazing }
        Mesh Cap(Kind kind){
            string name="Key "+kind;
            if(caps.TryGetValue(name,out var old))return old;
            var f=new Parts();
            if(kind==Kind.Dial || kind==Kind.Dim){
                f.Disc(0,0,-.003f,.028f,.010f,groove,8);
                f.Disc(0,0,.004f,.0265f,.025f,brass,8,.002f);
                for(int i=0;i<28;i++){
                    float a=(i/28f)*PI*2;
                    f.Disc(.0262f*Cos(a),.0262f*Sin(a),.005f,.00118f,.019f,fluted,1,.00032f);
                }
                f.Disc(0,0,.0284f,.0235f,.002f,gold,8);
                f.Disc(0,0,.0301f,.0199f,.002f,kind==Kind.Dim ? porcelain:enamel,7);
                f.Slab(0,.0133f,.032f,.0037f,.011f,.00055f,.0012f,.00022f,kind==Kind.Dim?ink:chalk);
                f.Disc(0,.0218f,.03035f,.00161f,.0006f,amber,3);
            }
            else {
                bool rounded=kind==Kind.Power||kind==Kind.Task;
                bool small=kind==Kind.Toffee;
                bool muted=kind==Kind.All || kind==Kind.Timer || kind==Kind.Leaf || kind==Kind.Star || kind==Kind.Down || kind==Kind.Mirror;
                float w=rounded?.055f:.062f,h=rounded?.055f:.078f,r=rounded?w*.5f:.008f;
                f.Slab(0,0,-.0063f,w,h,.0094f,r,.0016f,rounded?groove:edge,rounded?7:3);
                f.Slab(0,0,.0022f,w-.002f,h-.002f,.0077f,r-.001f,.003f,rounded||small ? gold : muted?enamel:porcelain,rounded?7:3);
                float z=.01012f;
                Color32 label=muted ? chalk:ink;
                if(kind==Kind.Glazing){
                    // Slanted roof pane with a sliding shadow and a crescent.
                    f.Stroke(-.017f,-.011f,.007f,-.011f,z,.0022f,label);
                    f.Stroke(-.009f,.009f,.015f,.009f,z,.0022f,label);
                    f.Stroke(-.017f,-.011f,-.009f,.009f,z,.0022f,label);
                    f.Stroke(.007f,-.011f,.015f,.009f,z,.0022f,label);
                    f.Stroke(-.005f,-.010f,.003f,.008f,z,.0019f,label);
                    for(int k=0;k<3;k++)
                        f.Stroke(.0005f+.00245f*k,-.007f,.0065f+.00245f*k,.005f,z,.00142f,label);
                    f.Stroke(-.013f,.016f,-.009f,.016f,z,.0013f,label);
                    f.Stroke(-.011f,.014f,-.011f,.018f,z,.0013f,label);
                } else if(kind==Kind.Task){
                    f.Stroke(-.01f,.009f,.010f,.009f,z,.0024f,label);
                    f.Stroke(-.01f,.009f,-.014f,-.002f,z,.0024f,label);
                    f.Stroke(.01f,.009f,.014f,-.002f,z,.0024f,label);
                    f.Stroke(-.014f,-.002f,.014f,-.002f,z,.0024f,label);
                    for(int j=-1;j<=1;j++)f.Stroke(.0055f*j,-.006f,.008f*j,-.011f,z,.0023f,label);
                } else if(rounded){
                    f.Arc(0,0,.0102f,119,421,z,.0022f,label);
                    f.Stroke(0,.014f,0,.001f,z,.00245f,label);
                } else if(kind==Kind.All){
                    // Three lamps under one roof. Independent lamps retain
                    // their own pictograms even when under the same cover.
                    f.Stroke(-.017f,.001f,0,.0125f,z,.0026f,label);
                    f.Stroke(0,.0125f,.017f,.001f,z,.0026f,label);
                    for(int j=-1;j<=1;j++){
                        f.Stroke(j*.0104f,.003f,j*.0104f,-.005f,z,.0018f,label);
                        f.Disc(j*.0104f,-.008f,z,.0036f,.00053f,label,4,.00012f);
                    }
                    f.Stroke(-.014f,-.0154f,.014f,-.0154f,z,.002f,label);
                } else if(kind==Kind.Stair){
                    for(int i=0;i<3;i++){
                        float x=.014f-i*.009f,y=-.012f+i*.007f;
                        f.Stroke(x,y,x-.010f,y,z,.0023f,label);
                        f.Stroke(x-.009f,y-.001f,x-.009f,y+.008f,z,.0023f,label);
                    }
                } else if(kind==Kind.Timer){
                    f.Arc(.009f,-.002f,.005f,0,360,z,.0018f,label,12);
                    for(int i=0;i<8;i++){
                        float a=i*PI*.25f;
                        f.Stroke(.009f+.0073f*Cos(a),-.002f+.0073f*Sin(a),.009f+.0102f*Cos(a),-.002f+.0102f*Sin(a),z,.00176f,label);
                    }
                    f.Arc(-.010f,-.002f,.009f,46,314,z,.002f,label);
                    f.Arc(-.0045f,-.002f,.0064f,94,266,z,.0017f,label,12);
                } else if(kind==Kind.FootLeft||kind==Kind.FootRight){
                    // The ticks are the two pools of light beneath the shoe cabinet.
                    bool left=kind==Kind.FootLeft;
                    f.Stroke(-.013f,.008f,.013f,.008f,z,.0022f,label);
                    f.Stroke(0,.008f,0,-.004f,z,.0016f,label);
                    foreach(float j in new[]{-.013f,.013f}){
                        f.Stroke(j,.008f,j,-.004f,z,.0021f,label);
                        f.Stroke(j,-.004f,0,-.004f,z,.002f,label);
                    }
                    float spot=left?.0066f:-.0066f;
                    for(int k=-1;k<2;k++)f.Stroke(spot+.0022f*k,-.007f,spot+.0048f*k,-.012f,z,.0018f,label);
                } else if(kind==Kind.Wall || kind==Kind.Landing){
                    f.Stroke(.012f,.013f,.012f,-.014f,z,.0021f,label);
                    f.Stroke(.012f,-.002f,.005f,-.002f,z,.003f,label);
                    f.Slab(-.001f,-.002f,z-.00005f,.011f,.017f,.00029f,.002f,.00008f,label);
                    if(kind==Kind.Landing)f.Stroke(-.014f,-.014f,.01f,-.014f,z,.002f,label);
                    else f.Stroke(-.013f,-.006f,-.009f,-.003f,z,.0019f,label);
                } else if(kind==Kind.Mirror || kind==Kind.Vanity){
                    float top=kind==Kind.Vanity?.006f:.012f;
                    foreach(int j in new[]{-1,1}){
                        f.Stroke(j*.008f,-.013f,j*.008f,top,z,.002f,label);
                        f.Stroke(-.008f,j<0?-.013f:top,.008f,j<0?-.013f:top,z,.002f,label);
                    }
                    f.Stroke(-.003f,-.001f,.002f,.004f,z,.0016f,label);
                    f.Stroke(-.002f,-.006f,.004f,0,z,.0016f,label);
                    if(kind==Kind.Vanity)f.Stroke(-.012f,.0115f,.012f,.0115f,z,.0028f,label);
                    else foreach(int j in new[]{-1,1})f.Stroke(.012f*j,-.008f,.012f*j,.008f,z,.0014f,label);
                } else if(kind==Kind.Down){
                    f.Stroke(-.014f,.008f,.014f,.008f,z,.0023f,label);
                    f.Stroke(-.01f,.004f,.010f,.004f,z,.002f,label);
                    for(int j=-1;j<=1;j++)f.Stroke(.006f*j,0,.011f*j,-.010f,z,.0021f,label);
                } else if(kind==Kind.Porch){
                    f.Stroke(-.014f,.003f,0,.013f,z,.0022f,label);
                    f.Stroke(0,.013f,.014f,.003f,z,.0022f,label);
                    f.Stroke(0,.012f,0,.002f,z,.002f,label);
                    f.Arc(0,-.005f,.0065f,0,360,z,.0021f,label,14);
                } else if(kind==Kind.Ceiling || kind==Kind.Reading){
                    f.Stroke(0,.011f,0,.003f,z,.002f,label);
                    f.Arc(0,-.006f,.0107f,0,180,z,.002f,label,12);
                    f.Stroke(-.011f,-.006f,.011f,-.006f,z,.002f,label);
                    f.Arc(0,-.006f,.0043f,185,355,z,.002f,label,10);
                } else if(kind==Kind.Star){
                    f.Stroke(0,.009f,0,-.015f,z,.002f,label);
                    f.Stroke(-.012f,-.003f,.012f,-.003f,z,.002f,label);
                    f.Stroke(-.007f,.004f,.007f,-.01f,z,.0018f,label);
                    f.Stroke(-.007f,-.01f,.007f,.004f,z,.0018f,label);
                } else {
                    f.Arc(0,-.006f,.0058f,0,360,z,.0018f,label,13);
                    f.Stroke(0,.0045f,0,.0126f,z,.0022f,label);
                }
                float hLed=rounded?.018f:.0245f;
                f.Slab(0,hLed,z,.016f,.0048f,.00063f,.0021f,.00022f,gasket,2);
                f.Slab(0,hLed,z+.00051f,.012f,.0029f,.00053f,.00125f,.0002f,amber,2);
            }
            return caps[name]=f.Bake(name);
        }
        void Key(int id,string label,Vector3 point,Quaternion face,float size,Kind style,float sx=.128f,float sy=.151f){
            string name="Contact "+id+" "+label;
            var old=reuse==null?null:reuse.Where(item=>item.circuit==id&&!pieces.Contains(item))
                .OrderBy(item=>(item.transform.position-point).sqrMagnitude).FirstOrDefault();
            if(old && old.circuit!=id)throw new Exception("Circuit order "+id);
            var t=old?old.transform:Child(root,name);
            t.name=name;
            t.SetPositionAndRotation(point,face);
            var take=old?t.GetComponent<BoxCollider>():t.gameObject.AddComponent<BoxCollider>();
            take.isTrigger=true;
            // Thin stationary hit faces prevent neighbouring contacts winning
            // a diagonal ray along a staircase. Each front follows its cap.
            float front=(style==Kind.Dial||style==Kind.Dim?.036f:.014f)*size;
            take.size=V(sx,sy,front+.005f);
            take.center=V(0,0,(front-.005f)*.5f);
            var sw=old?old:t.gameObject.AddUdonSharpComponent<HarbourSwitch>();
            sw.room=board;
            sw.circuit=id;
            sw.rotary=style==Kind.Dim||style==Kind.Dial;
            sw.live=on;sw.idle=off;
            sw.isOn=true;
            if(!old)sw.cap=Child(t,sw.rotary ? "Brass spindle":"Rocker");
            sw.cap.localScale=Vector3.one*size;
            sw.travel=sw.rotary ? 49 : style==Kind.Power ? -10.5f:-8;
            sw.enamel=Renderer(sw.cap,Cap(style),on);
            sw.cap.localRotation=id==19 ? Quaternion.identity :
                sw.rotary ? Quaternion.Euler(0,0,sw.travel) : Quaternion.Euler(sw.travel,0,0);
            var b=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);
            b.DisableInteractive=false;b.proximity=2.65f;
            b.InteractionText=label;
            Dirty(b);Dirty(t);Dirty(t.gameObject);Dirty(sw.cap);Dirty(take);
            pieces.Add(sw);
        }
        // The cast frame is separate from the rocker. The pivot sits halfway up
        // the switch. The trim and indicator follow the wall, not the player.
        public void Rock(int id,string label,Vector3 p,Vector3 dir,float size=1f,string pattern="Ceramic",Vector3 top=default,float width=.130f,float height=.159f){
            var face=Frame(dir,top);
            var f=At(p,face,size);
            var style=(Kind)Enum.Parse(typeof(Kind),pattern);
            f.Slab(0,0,-.001f,.102f,.141f,.007f,.012f,.002f,shadow);
            f.Slab(0,0,.004f,.101f,.139f,.007f,.011f,.002f,style==Kind.Timer?ash:walnut);
            f.Slab(0,0,.0105f,.093f,.131f,.0025f,.009f,.001f,brass);
            f.Slab(0,0,.0126f,.090f,.128f,.004f,.008f,.0016f,style==Kind.Toffee?enamel:edge);
            f.Slab(0,0,.0164f,.070f,.087f,.0022f,.010f,.00078f,gasket);
            f.Slab(0,0,.0183f,.065f,.082f,.0013f,.009f,.00044f,shadow);
            Screw(f,0,.053f,.01655f);Screw(f,0,-.053f,.01655f,-1);
            Key(id,label,p+dir*(.0228f*size),face,size,style,width,height);
        }
        public void Button(int id,string label,Vector3 p,Vector3 dir,float size,Vector3 top=default,bool taskLight=false){
            var face=Frame(dir,top);
            var f=At(p,face,size);
            f.Disc(0,0,-.001f,.038f,.006f,shadow,6);
            f.Disc(0,0,.004f,.0366f,.004f,gold,6,.0015f);
            f.Disc(0,0,.007f,.0329f,.0032f,bakelite,6);
            f.Disc(0,0,.0098f,.0291f,.0012f,shadow,6);
            Key(id,label,p+dir*(.0126f*size),face,size,taskLight?Kind.Task:Kind.Power,Clamp(.117f*size,.075f,.118f),Clamp(.117f*size,.075f,.118f));
        }
        public void Dimmer(Vector3 p,Vector3 dir,float k=1){
            var face=Frame(dir,Y);var f=At(p,face,k);
            f.Slab(0,0,-.001f,.108f,.141f,.008f,.012f,.002f,shadow);
            f.Slab(0,0,.006f,.108f,.141f,.006f,.012f,.002f,walnut);
            f.Slab(0,0,.011f,.100f,.132f,.005f,.008f,.0016f,brass);
            f.Slab(0,0,.0155f,.095f,.127f,.002f,.007f,.0007f,enamel);
            f.Disc(0,0,.017f,.0315f,.003f,groove,8);
            for(int i=-3;i<=3;i++){
                float a=i*38*Deg2Rad;
                f.Stroke(-Sin(a)*.034f,Cos(a)*.034f,-Sin(a)*.041f,Cos(a)*.041f,.0178f,i==0?.0042f:.002f,chalk);
            }
            f.Arc(-.021f,-.033f,.0055f,0,360,.0177f,.0021f,chalk,12);
            f.Arc(.021f,-.033f,.0024f,0,360,.0177f,.0018f,chalk,10);
            Screw(f,0,.053f,.0175f);Screw(f,0,-.053f,.0175f,-1);
            Key(19,"실내등 밝기",p+dir*(.0224f*k),face,k,Kind.Dim,.128f,.153f);
        }
        public void Support(Vector3 p,Vector3 normal,float w,float h,float depth){
            var f=At(p,Frame(normal,Y));
            f.Slab(0,0,-.001f,w,h,depth+.001f,.012f,.0025f,walnut);
            f.Slab(0,0,depth-.001f,w-.008f,h-.008f,.002f,.009f,.0008f,rosewood);
        }
        // A single cover sits flat against the substrate. The operating area
        // of each rocker stays inside its own cell, including next to a dial.
        Vector3 gang;Quaternion axes;
        float gx,gy;
        readonly List<Vector4> cells=new List<Vector4>();
        public void Gang(Vector3 p,Vector3 outward,float width,float height){
            gang=p;axes=Frame(outward,Y);gx=width*.5f;gy=height*.5f;
            cells.Clear();
            var f=At(gang,axes);
            f.Slab(0,0,-.001f,width,height,.008f,.011f,.002f,shadow);
            f.Slab(0,0,.0055f,width-.001f,height-.001f,.006f,.011f,.002f,walnut);
            f.Slab(0,0,.011f,width-.007f,height-.007f,.003f,.009f,.001f,brass);
            f.Slab(0,0,.0135f,width-.010f,height-.010f,.0038f,.008f,.00125f,edge);
            foreach(int s in new[]{-1,1})
                Screw(f,s*(gx-.0115f),s*(gy-.0115f),.0173f,s);
        }
        public void Leaf(int id,string label,float x,float y,string mark="All",float size=.86f){
            var style=(Kind)Enum.Parse(typeof(Kind),mark);
            bool dial=style==Kind.Dim;
            float halfX=(dial?.043f:.035f)*size;
            float halfY=(dial?.043f:.044f)*size;
            if(Abs(x)+halfX>gx-.006f||Abs(y)+halfY>gy-.006f)
                throw new Exception("Cap wider than its plate "+label);
            foreach(var other in cells){
                if(Abs(x-other.x)<other.z+halfX+.004f&&Abs(y-other.y)<other.w+halfY+.004f)
                    throw new Exception("Touch faces overlap "+label);
            }
            cells.Add(new Vector4(x,y,halfX,halfY));
            var basePoint=gang+axes*V(x,y,.01685f);
            var f=At(basePoint,axes,size);
            if(dial){
                f.Disc(0,0,0,.033f,.0038f,bakelite,7);
                for(int i=-3;i<=3;i++){
                    float a=i*38*Deg2Rad;
                    f.Stroke(-Sin(a)*.034f,Cos(a)*.034f,-Sin(a)*.041f,Cos(a)*.041f,.0017f,i==0?.0038f:.002f,ink);
                }
                f.Arc(-.021f,-.033f,.005f,0,360,.0017f,.0019f,ink,11);
                f.Arc(.021f,-.033f,.0024f,0,360,.0017f,.0018f,ink,10);
            }else{
                f.Slab(0,0,0,.070f,.088f,.0031f,.011f,.0008f,gasket);
                f.Slab(0,0,.0028f,.064f,.082f,.0012f,.009f,.0004f,shadow);
            }
            // The relief is scaled with its shell, not the room's transform.
            Key(id,label,basePoint+axes*V(0,0,.00625f)*size,axes,size,style,
                Min(.085f,2*halfX+.011f),Min(.095f,2*halfY+.008f));
        }
        public void StairSet(Vector3 p,Vector3 n){
            Gang(p,n,.258f,.119f);
            Leaf(24,"계단 조명 전체",0,0);
            Leaf(6,"계단 벽등",.082f,0,"Stair");
            Leaf(7,"층계참 벽등",-.082f,0,"Landing");
        }
        public void Slim(int id,string label,Vector3 p,Vector3 n){
            var face=Frame(n,Y);var f=At(p,face);
            f.Slab(0,0,-.0005f,.043f,.088f,.0092f,.006f,.0014f,walnut);
            f.Slab(0,0,.008f,.041f,.084f,.002f,.005f,.0004f,brass);
            f.Slab(0,0,.0095f,.040f,.082f,.0024f,.004f,.0006f,enamel);
            f.Slab(0,0,.011f,.035f,.045f,.001f,.004f,.0004f,gasket);
            Screw(f,0,.031f,.012f);Screw(f,0,-.031f,.012f,-1);
            Key(id,label,p+n*.0145f,face,.494f,Kind.All,.067f,.102f);
        }

        public void KettleBase(Vector3 p){
            var f=At(p,Frame(Y,X));
            f.Disc(0,0,-.0005f,.093f,.010f,bakelite,8,.0016f);
            f.Disc(0,0,.0068f,.0933f,.0016f,brass,8,.0004f);
            f.Disc(0,0,.0094f,.089f,.0027f,gasket,8,.0006f);
        }
        public void SkylightTrim(int side){
            // The moving cloth starts at |x| = 5.663. A fixed cord chase
            // bridges the lower apron and the soffit, room side of the track.
            var f=At(V(5.640f*side,0,-5.9967f),Frame(-X*side,Y));
            f.Slab(0,.966f,-.031f,.064f,.074f,.062f,.005f,.0016f,bakelite);
            f.Slab(0,2.104f,0,.055f,2.286f,.026f,.004f,.0014f,bakelite);
            f.Slab(0,2.104f,.023f,.049f,2.286f,.00315f,.003f,.0008f,walnut);
            f.Slab(0,3.242f,-.004f,.063f,.027f,.035f,.004f,.001f,bakelite);
            f.Slab(0,.999f,.0295f,.056f,.002f,.0018f,.0005f,.0005f,brass);
            f.Slab(0,3.232f,.0295f,.055f,.002f,.0018f,.0005f,.0005f,brass);
            Screw(f,0,.966f,.031f,side);
            Screw(f,0,3.244f,.031f,-side);
        }
        public void ArmButton(int id,string label,float x){
            // The solid oak has a 64 mm top. The 42 mm bezel leaves an
            // 11 mm wood margin on both sides. Reach it from the end seat.
            Button(id,label,V(x,1.402f,-5.805f),Y,.552f,x<0?X:-X);
        }
        public void ShelfRadio(Vector3 p,Vector3 dir,float k,bool ledge=false){
            // Felt feet transfer the weight to a board, never to the dial shafts.
            var face=Frame(dir,Y);
            var f=At(p,face,k);
            f.Slab(0,-.1055f,-.025f,.421f,.017f,.152f,.006f,.001f,walnut);
            f.Slab(0,-.104f,.126f,.420f,.013f,.003f,.004f,.0007f,ash);
            for(int j=-1;j<=1;j+=2){
                foreach(float at in new[]{.017f,.058f}){
                    f.Slab(.151f*j,-.087f,at-.009f,.039f,.0204f,.018f,.004f,.0009f,gasket);
                }
                if(ledge)continue;
                f.Slab(j*.134f,-.141f,-.022f,.024f,.095f,.026f,.004f,.001f,rosewood);
                f.Slab(j*.134f,-.1138f,-.007f,.022f,.0166f,.093f,.002f,.001f,gold);
                f.Slab(j*.134f,-.143f,.001f,.022f,.071f,.004f,.003f,.0009f,brass);
                Screw(f,j*.134f,-.161f,.0051f,j);
            }
            Radio(p,dir,k);
        }
        public void Radio(Vector3 p,Vector3 dir,float size=1) {
            var face=Frame(dir,Y);var f=At(p,face,size);
            // A shallow two-channel receiver with a louvred linen grille. Two
            // detented audio knobs light independently, even when the TV ducks.
            f.Slab(0,0,-.002f,.372f,.139f,.038f,.017f,.005f,rosewood);
            f.Slab(0,0,.009f,.386f,.154f,.064f,.020f,.006f,walnut);
            f.Slab(0,0,.0726f,.368f,.139f,.0027f,.015f,.0012f,brass);
            f.Slab(0,0,.0749f,.361f,.132f,.0028f,.012f,.0012f,bakelite);
            f.Slab(.081f,0,.0773f,.187f,.119f,.002f,.011f,.0007f,flax);
            for(int i=0;i<12;i++){
                f.Slab(.162f-.0149f*i,0,.0785f,.0065f,.119f,.0056f,.0028f,.0013f,i%3==0?walnut:ash,2);
            }
            f.Slab(-.096f,0,.0773f,.160f,.120f,.003f,.009f,.001f,enamel);
            f.Slab(-.096f,.037f,.0801f,.147f,.025f,.0018f,.004f,.00075f,groove);
            f.Slab(-.096f,.037f,.0818f,.142f,.021f,.001f,.003f,.00045f,shadow);
            for(int i=0;i<=30;i++){
                float x=-.031f-i*.00434f;
                f.Stroke(x,.041f,x,i%5==0?.031f:.0365f,.0831f,i%5==0?.0016f:.00075f,i%5==0?chalk:brass);
            }
            f.Stroke(-.086f,.028f,-.086f,.046f,.08324f,.0021f,Finish(0xd9784e));
            for(int i=0;i<2;i++){
                float x=i==0?-.057f:-.135f,y=-.014f,z=.08055f;
                f.Disc(x,y,.08016f,.031f,.0028f,groove,7);
                f.Disc(x,y,.08286f,.0294f,.0017f,gold,7);
                for(int j=-1;j<=1;j+=2)
                    f.Stroke(x+j*.024f,y+.021f,x+j*.027f,y+.024f,z,.0018f,j<0?gold:chalk);
                if(i==0){
                    f.Disc(x+.0026f,-.051f,z,.0031f,.0004f,chalk,3);
                    f.Stroke(x,-.051f,x,-.041f,z,.0021f,chalk);
                    f.Stroke(x,-.042f,x-.005f,-.044f,z,.0022f,chalk);
                } else {
                    for(int bar=-2;bar<=2;bar++){
                        float h=bar==0?.0051f:(Abs(bar)==2?.00185f:.0035f);
                        f.Stroke(x+.0036f*bar,-.049f-h,x+.0036f*bar,-.049f+h,z,.0018f,chalk);
                    }
                }
                Key(17+i,i==0?"라디오 음악":"주변 소리와 효과음",p+face*V(x,y,.085f)*size,face,.84f*size,Kind.Dial,.076f*size,.125f*size);
            }
        }
    }
    static void Remove(Transform t) {
        if(!t) return;
        if(t.GetComponentsInChildren<VRC.Udon.UdonBehaviour>(true).Length!=0)
            throw new InvalidOperationException("Unexpected behaviour on "+t.name);
        O.DestroyImmediate(t.gameObject);
    }

    // Reuse the installed Udon contacts. Leave room between the radio,
    // ledger and chart, and remove the unused roller shade chases.
    public static void RewireCabin()
    {
        var b=O.FindObjectOfType<Board>();
        var former=b.fittings;
        var discard=former.Where(k=>k.circuit==6 || k.circuit==7).ToArray();
        b.fittings=former.Except(discard).ToArray();
        foreach(var k in discard)O.DestroyImmediate(k.gameObject);
        foreach(var k in b.fittings)
        {
            if (k.circuit==0) k.circuit=20;
            else if ((k.circuit>=1 && k.circuit<=5) || k.circuit==23 || k.circuit==24) k.circuit=22;
        }
        var w=new Shop(b);
        const string all="1·2층 실내등";
        w.Room("Tea room");
        w.KettleBase(V(2.856f,1.607f,.703f));
        w.Gang(V(1.264f,1.811f,2.110f),-Z,.103f,.201f);
        w.Leaf(22,all,0,.046f);
        w.Leaf(20,"천창 선팅",0,-.046f,"Glazing");
        w.ShelfRadio(V(1.342f,1.557f,2.091f),-Z,.927f);
        w.Button(22,all,V(2.60f,1.5795f,-.432f),-X,.518f,default,true);
        w.Rock(22,all,V(1.060f,1.803f,2.315f),-X,.80f,"All");
        w.Support(V(-3.221f,2.292f,-.529f),X,.128f,.156f,.064f);
        w.Rock(22,all,V(-3.157f,2.292f,-.529f),X,.905f,"All");
        w.Room("Lounge");
        w.ArmButton(22,all,-4.648f);
        w.ArmButton(22,all,4.648f);
        w.Slim(22,all,V(3.2405f,1.730f,-2.036f),-X);
        w.Room("Upper cabin");
        w.Rock(22,all,V(.514f,4.505f,4.571f),-Z,.898f,"All");
        w.Rock(22,all,V(-1.391f,4.615f,1.617f),X,.905f,"All");
        w.ShelfRadio(V(-1.377f,4.393f,1.617f),X,.912f);
        w.FinishRoom();
        var pane=b.fittings.Single(k=>k.circuit==20);
        pane.isOn=false;
        pane.enamel.sharedMaterial=pane.idle;
        pane.cap.localRotation=Quaternion.Euler(-pane.travel,0,0);
        Dirty(pane.enamel);Dirty(pane.cap);CopyUdon(pane);
        if(b.fittings.Count(k=>k.circuit==22)!=9)throw new Exception("Indoor toggles");
        CopyUdon(b);
    }

    public static void Fit(){
        var s=SceneManager.GetActiveScene();
        if(!s.path.StartsWith(A+"Scenes/"))throw new Exception("Unexpected joinery");
        if(!AssetDatabase.IsValidFolder(A+"Switchgear"))AssetDatabase.CreateFolder(A.TrimEnd('/'),"Switchgear");
        var b=O.FindObjectOfType<Board>();
        var w=new Shop(b);
        // Keep the hob clear and the shelf lamp reachable from the galley aisle.
        // Move the oak coaster with the ceramic planter. It is a single box
        // batched into the fitted cabinet mesh, so keep the original mesh intact.
        TideHouse.RestLoungeCushions();
        var galley=GameObject.Find("01 | House on the water/Tea room").transform;
        var pot=galley.Find("CC0_Mirror_Plant");
        var kettle=galley.Find("Indigo galley/CC0_Kitchen_Kettle");
        var place=V(2.84f,1.630f,-.25f);
        if((pot.position-place).sqrMagnitude>.000003f||
            (kettle.position-V(2.98f,1.630f,-.12f)).sqrMagnitude>.000003f)throw new Exception("Galley placement");
        var move=V(3.085f,1.627f,.913f)-place;
        foreach(var prop in new[]{pot,galley.Find("Plant cachepot"),galley.Find("Foliage stem")}){
            prop.position+=move;Dirty(prop);
        }
        var filter=GameObject.Find("Fixed joinery and fittings/Fittings 21 Cabin - Cabinet oak").GetComponent<MeshFilter>();
        var trayPath=Folder+"Galley shelf and mat.asset";
        var tray=AssetDatabase.LoadAssetAtPath<Mesh>(trayPath);
        if(!tray){tray=O.Instantiate(filter.sharedMesh);AssetDatabase.CreateAsset(tray,trayPath);}
        else EditorUtility.CopySerialized(filter.sharedMesh,tray);
        var trayVertices=tray.vertices;int shifted=0;
        for(int i=0;i<trayVertices.Length;i++){
            var q=filter.transform.TransformPoint(trayVertices[i]);
            var d=q-(place-Y*.01f);
            if(Abs(d.x)>.121f||Abs(d.y)>.011f||Abs(d.z)>.111f)continue;
            trayVertices[i]=filter.transform.InverseTransformPoint(q+move);shifted++;
        }
        if(shifted!=24)throw new Exception("Coaster vertices "+shifted);
        tray.name="Galley shelf and mat";tray.vertices=trayVertices;tray.RecalculateBounds();
        filter.sharedMesh=tray;Dirty(tray);Dirty(filter);
        kettle.position=V(2.856f,1.619f,.703f);Dirty(kettle);
        var former=GameObject.Find("Tide light panels");
        if(former){
        var cabinet=former.transform;
        foreach(var x in cabinet.Cast<Transform>().Where(t=>t.name=="Copper recess"||t.name=="Slate surround"||t.name=="Galley switches"||t.name=="Landing switches").ToArray())Remove(x);
        cabinet.name="Galley opal";
        }else if(!GameObject.Find("Galley opal"))throw new Exception("Galley trim");
        // The switch is above the free end of the counter. Neither the
        // fingertip nor the cabinet light overhangs an induction zone.
        var lampRoot=GameObject.Find("Galley opal").transform;
        foreach(var part in new[]{"Cupboard lamp foot","Brass ring","Cupboard opal","Lantern finial"}){
            var t=lampRoot.Find(part);
            if(!t||Abs(t.position.z+.234f)>.00025f)throw new Exception("Shelf trim "+part);
            t.position-=Z*.192f;Dirty(t);
        }
        if(b.cabinLamps[1].name!="Shelf lantern"||b.cabinLamps[5].name!="Washroom lamp")throw new Exception("Light order");
        b.cabinLamps[1].transform.position=V(2.919f,2.422f,-.409f);
        b.cabinLamps[5].transform.position=V(2.57f,2.604f,2.67f);
        Dirty(b.cabinLamps[1].transform);Dirty(b.cabinLamps[5].transform);
        b.cabinState=new Text[0];
        b.soundReadouts=new Text[0];

        w.Room("Tea room");
        w.KettleBase(kettle.position-Y*.012f);
        // 103 mm plate in a 140 mm clear bay between two battens.
        w.Gang(V(1.264f,1.811f,2.110f),-Z,.103f,.201f);
        w.Leaf(22,"다실·주방 조명 전체",0,.046f);
        w.Leaf(0,"다실 펜던트",0,-.046f,"Ceiling");
        w.ShelfRadio(V(1.342f,1.557f,2.091f),-Z,.927f);
        // Quartz edge is 55 mm high. A recessed 39 mm switch leaves the
        // cabinet doors clear and sits outside both induction circles.
        w.Button(1,"주방 선반등",V(2.60f,1.5795f,-.432f),-X,.518f,default,true);
        w.Rock(5,"욕실 벽등",V(1.060f,1.803f,2.315f),-X,.80f,"Wall");
        w.Support(V(-3.221f,2.320f,-.529f),X,.294f,.156f,.064f);
        w.StairSet(V(-3.157f,2.320f,-.529f),X);
        w.Room("Lounge");
        w.ArmButton(2,"창가 독서등",-4.648f);
        w.ArmButton(3,"창가 독서등",4.648f);
        // The fixed oak jamb is 55 mm wide. Both controls sit away from the
        // sliding sash. The slimmer master key is below the shade rocker.
        w.Slim(23,"창가 독서등 전체",V(3.2405f,1.730f,-2.036f),-X);
        w.Room("Upper cabin");
        w.Rock(4,"침실 벽등",V(.514f,4.505f,4.571f),-Z,.898f,"Wall");
        w.StairSet(V(-1.391f,4.615f,1.617f),X);
        w.ShelfRadio(V(-1.377f,4.393f,1.617f),X,.912f);

        var blinds=O.FindObjectsOfType<TideCurtain>().Where(c=>c.name=="Roof shade switch"||c.name=="Door shade switch").ToArray();
        if(blinds.Length!=3 && blinds.Length!=6)throw new Exception("Window furniture "+blinds.Length);
        foreach(var blind in blinds){
            var tr=blind.transform;var q=tr.position;
            float width=.094f,height=.13f,body=1;
            if(tr.name=="Roof shade switch"){
                if(Abs(q.x)>4){
                    // The mullion is just 43 mm wide. Place the control on an
                    // insulated channel, in front of the sliding fabric.
                    int side=q.x<0?-1:1;
                    width=.041f;height=.088f;body=.8f;
                    w.Room("Lounge");
                    w.SkylightTrim(side);
                    tr.position=V((5.614f-.01125f*body)*side,1.782f,-5.9967f);
                }else{
                    tr.position=V(-2.756f,4.218f,3.62975f);
                }
            } else if(q.y<3){
                width=.041f;height=.090f;body=.8f;
                tr.position=V(3.2405f-.01125f*body,1.895f,-2.036f);
            }else if(q.z<2){
                tr.position=V(2.421f,4.581f,1.13025f);
            }else{
                // Both upper controls are on the apron below the window.
                tr.position=V(-2.565f,4.218f,3.62975f);
            }
            tr.localScale=V(width/.104f,height/.147f,body);
            var hit=tr.GetComponent<BoxCollider>();
            hit.size=V(Max(.071f,width+.014f)/tr.localScale.x,(height+.016f)/tr.localScale.y,.048f/body);
            Dirty(tr);Dirty(hit);
        }
        w.FinishRoom();
        RewireCabin();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(s);
    }
}
