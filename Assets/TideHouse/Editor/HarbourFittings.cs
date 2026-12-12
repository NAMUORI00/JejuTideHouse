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
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var a=t.gameObject.AddComponent<MeshRenderer>();
        a.sharedMaterial=m;
        a.shadowCastingMode=ShadowCastingMode.Off;
        a.lightProbeUsage=LightProbeUsage.BlendProbes;
        a.reflectionProbeUsage=ReflectionProbeUsage.Simple;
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
        readonly Dictionary<string,Mesh> caps=new Dictionary<string,Mesh>();
        readonly Dictionary<string,Parts> frames=new Dictionary<string,Parts>();
        string section;
        public Shop(Board control) {
            board=control;
            root=Child(null,"Hand fitted switches");
            on=Surface("Lit pilot",1);
            off=Surface("Resting pilot",0);
        }
        public void Room(string room){section=room;frames[room]=new Parts();}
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
            foreach(var f in frames)
                Renderer(Child(root,f.Key+" switch plates"),f.Value.Bake(f.Key+" joinery"),off);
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

        enum Kind { Ceramic,Toffee,Timer,Stair,Reading,Dial,Power,Dim,Leaf,Star,Ceiling }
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
                bool rounded=kind==Kind.Power;
                bool small=kind==Kind.Toffee;
                bool muted=kind==Kind.Timer || kind==Kind.Leaf || kind==Kind.Star;
                float w=rounded?.055f:.062f,h=rounded?.055f:.078f,r=rounded?w*.5f:.008f;
                f.Slab(0,0,-.0063f,w,h,.0094f,r,.0016f,rounded?groove:edge,rounded?7:3);
                f.Slab(0,0,.0022f,w-.002f,h-.002f,.0077f,r-.001f,.003f,rounded||small ? gold : muted?enamel:porcelain,rounded?7:3);
                float z=.01012f;
                Color32 label=muted ? chalk:ink;
                if(rounded){
                    f.Arc(0,0,.0102f,119,421,z,.0022f,label);
                    f.Stroke(0,.014f,0,.001f,z,.00245f,label);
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
            var t=Child(root,"Contact "+id+" "+label);
            t.SetPositionAndRotation(point,face);
            var take=t.gameObject.AddComponent<BoxCollider>();
            take.isTrigger=true;
            take.size=V(sx,sy,.054f);
            take.center=V(0,0,.013f);
            var sw=t.gameObject.AddUdonSharpComponent<HarbourSwitch>();
            sw.room=board;
            sw.circuit=id;
            sw.rotary=style==Kind.Dim||style==Kind.Dial;
            sw.live=on;sw.idle=off;
            sw.isOn=true;
            sw.cap=Child(t,sw.rotary ? "Brass spindle":"Rocker");
            sw.cap.localScale=Vector3.one*size;
            sw.travel=sw.rotary ? 49 : style==Kind.Power ? -10.5f:-8;
            sw.enamel=Renderer(sw.cap,Cap(style),on);
            sw.cap.localRotation=id==19 ? Quaternion.identity :
                sw.rotary ? Quaternion.Euler(0,0,sw.travel) : Quaternion.Euler(sw.travel,0,0);
            var b=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);
            b.DisableInteractive=false;b.proximity=2.65f;
            b.InteractionText=label;
            Dirty(b);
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
        public void Button(int id,string label,Vector3 p,Vector3 dir,float size,Vector3 top=default){
            var face=Frame(dir,top);
            var f=At(p,face,size);
            f.Disc(0,0,-.001f,.038f,.006f,shadow,6);
            f.Disc(0,0,.004f,.0366f,.004f,gold,6,.0015f);
            f.Disc(0,0,.007f,.0329f,.0032f,bakelite,6);
            f.Disc(0,0,.0098f,.0291f,.0012f,shadow,6);
            Key(id,label,p+dir*(.0126f*size),face,size,Kind.Power,.122f,.124f);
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
            Key(19,"밝기 다이얼",p+dir*(.0224f*k),face,k,Kind.Dim,.128f,.153f);
        }
        public void Support(Vector3 p,Vector3 normal,float w,float h,float depth){
            var f=At(p,Frame(normal,Y));
            f.Slab(0,0,-.001f,w,h,depth+.001f,.012f,.0025f,walnut);
            f.Slab(0,0,depth-.001f,w-.008f,h-.008f,.002f,.009f,.0008f,rosewood);
        }
        public void ArmButton(int id,string label,float x){
            // An angled end on the armrest can be read by a standing adult and
            // by someone with eyes below the 0.7 metre seat arm.
            var p=V(x,1.385f,-5.837f);
            var normal=(Y*.58f-Z*.815f).normalized;
            var f=At(p,Frame(-Z,Y));
            f.Slab(0,0,-.011f,.108f,.060f,.032f,.010f,.004f,walnut);
            f.Slab(0,-.006f,.016f,.094f,.053f,.017f,.009f,.003f,rosewood);
            var face=p-Z*.032f+Y*.010f;
            f=At(face,Frame(normal,Y));
            f.Disc(0,0,-.020f,.036f,.022f,gasket,6,.003f);
            Button(id,label,face+normal*.0018f,normal,.838f);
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
                Key(17+i,i==0?"배경 음악":"효과음",p+face*V(x,y,.085f)*size,face,.84f*size,Kind.Dial,.076f*size,.125f*size);
            }
        }
    }
    static void Remove(Transform t) {
        if(!t) return;
        if(t.GetComponentsInChildren<VRC.Udon.UdonBehaviour>(true).Length!=0)
            throw new InvalidOperationException("Unexpected behaviour on "+t.name);
        O.DestroyImmediate(t.gameObject);
    }

    public static void Fit(){
        var s=SceneManager.GetActiveScene();
        if(!s.path.StartsWith(A+"Scenes/")||GameObject.Find("Hand fitted switches"))throw new Exception("Unexpected joinery");
        if(!AssetDatabase.IsValidFolder(A+"Switchgear"))AssetDatabase.CreateFolder(A.TrimEnd('/'),"Switchgear");
        var b=O.FindObjectOfType<Board>();
        var w=new Shop(b);
        var cabinet=GameObject.Find("Tide light panels").transform;
        foreach(var x in cabinet.Cast<Transform>().Where(t=>t.name=="Copper recess"||t.name=="Slate surround"||t.name=="Galley switches"||t.name=="Landing switches").ToArray())Remove(x);
        cabinet.name="Galley opal";
        b.cabinState=new Text[0];
        b.soundReadouts=new Text[0];
        w.Room("Tea room");
        w.Rock(0,"다실 펜던트",V(1.264f,1.933f,2.11f),-Z,1,"Ceiling");
        w.Radio(V(1.348f,1.670f,2.108f),-Z,.977f);
        w.Support(V(3.083f,2.246f,.066f),-X,.114f,.124f,.019f);
        w.Rock(1,"선반 조명",V(3.063f,2.246f,.066f),-X,.742f,"Toffee");
        w.Rock(5,"욕실 조명",V(3.221f,1.882f,3.018f),-X);
        w.Support(V(-3.221f,2.320f,-.529f),X,.302f,.177f,.064f);
        w.Rock(6,"계단 아래 조명",V(-3.156f,2.320f,-.607f),X,.966f,"Stair");
        w.Rock(7,"계단 위 조명",V(-3.156f,2.320f,-.451f),X,.966f,"Ceiling");
        w.Room("Lounge");
        w.ArmButton(2,"왼쪽 독서등",-4.416f);
        w.ArmButton(3,"오른쪽 독서등",4.416f);
        w.Room("Upper cabin");
        w.Rock(4,"침실 벽등",V(.514f,4.416f,4.571f),-Z,.981f,"Reading");
        w.Rock(6,"계단 아래 조명",V(-1.391f,4.705f,1.528f),X,.95f,"Stair");
        w.Rock(7,"계단 위 조명",V(-1.391f,4.705f,1.706f),X,.95f,"Ceiling");
        w.Radio(V(-1.391f,4.455f,1.617f),X);
        w.FinishRoom();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(s);
    }
}
