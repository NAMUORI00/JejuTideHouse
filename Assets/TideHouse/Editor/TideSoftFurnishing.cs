using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public static partial class TideHouse
{
    // Shared vertex colours carry the dye in linear space. All folds, ties
    // and rounded hems are baked into the three existing textile meshes.
    sealed partial class LinenRoom
    {
        // Continuous bias binding with a stable frame at bends and corners.
        void Binding(Func<float,Vector3> at,int steps,Vector3 normal,float radius,uint color,int rings=6)
        {
            PanelGrid(steps,rings,4,color,(s,t)=>{
                Vector3 a=(at(Min(1,s+.34f/steps))-at(Max(0,s-.34f/steps))).normalized;
                Vector3 b=Vector3.Cross(normal,a).normalized;
                Vector3 n=Vector3.Cross(a,b);
                return at(s)+radius*(b*Cos(2*PI*t)+n*Sin(2*PI*t));
            },true);
        }

        // The top is quilted in six by five pockets, pulled in at the tack
        // lines. Bend the perimeter over the mattress before adding the welt.
        void DownCover()
        {
            float Puff(float a,float b)
            {
                float u=a+.0038f*Sin(b*14+a*7);
                float v=b+.0067f*Cos(a*11+b*4.3f);
                float bay=Abs(Sin(PI*6*u)*Sin(PI*5*v));
                float tuck=Pow(1-bay,8);
                return .059f*Pow(bay,.536f)-.010f*tuck;
            }
            Vector3 Face(float u,float v)
            {
                float x=(u-.5f)*2.113f;
                float z=2.481f+v*1.538f+.008f*Sin(x*9);
                float edge=Pow(Abs(2*v-1),9);
                float across=Clamp01((Abs(x)-.823f)/.23f);
                float foot=Clamp01((2.67f-z)/.196f);
                float drop=.197f*across*across+.17f*foot*foot;
                float arch=.012f*Cos((x-.29f)*6+z)+.007f*Sin(17*x+3*z)+.004f*Cos(32*x-2.32f*z);
                float puff=Puff(u,v)*(1-.75f*edge)*(1-.60f*across);
                return V(1.855f+x-.032f*edge*x,4.103f+arch-drop+puff-.019f*edge,z);
            }
            const int nx=60,ny=45;
            PanelGrid(nx,ny,1,0xBFC3AD,Face,true);
            for(int edge=0;edge<4;edge++)
            {
                int id=edge;
                Vector3 Border(float s)=>id<2?Face(s,id):Face(id-2,s);
                int count=id<2?nx:ny;
                PanelGrid(count,4,4,0xA4A591,(s,t)=>{
                    var q=Border(s);
                    return q+V((1.855f-q.x)*(.063f*t-.019f*Sin(t*PI)),-.096f*t,
                                (3.25f-q.z)*(.086f*t-.025f*Sin(t*PI)));
                },id==1||id==2);
                Binding(s=>Border(s),count,up,.0052f,0xE1C8A3);
            }
            // A turned-back sheet. The inner edge settles over the last row
            // of quilt tacks. Use a smaller wavelength at the turned seam.
            Vector3 Cuff(float s,float t)
            {
                float u=.004f+.992f*s;
                float v=.822f+.177f*t+.002f*Cos(s*21);
                var q=Face(u,v);
                q.y+=.037f-.51f*Puff(u,v)+.041f*Sin(PI*t);
                return q;
            }
            PanelGrid(60,13,4,0xF1DAB9,Cuff,true);
            PanelGrid(60,3,4,0xD4BB99,(s,t)=>Cuff(s,0)+V(0,-.047f*t,.007f*t));
            PanelGrid(60,3,4,0xEFDABD,(s,t)=>Cuff(s,1)+V(0,-.041f*t,.008f*t),true);
            Binding(s=>Cuff(s,0),60,up,.0071f,0xDAC199);
            // Woven throw, set slightly askew across the foot. Its weight
            // flattens the loft while retaining the underlying pleats.
            Vector3 Runner(float s,float t){
                float x=(s-.5f)*2.106f;
                float v=.142f+t*.297f-.046f*x+.007f*Sin(11*x+t);
                var q=Face(s,v);
                float curl=Pow(Abs(s*2-1),9);
                float ridge=.013f*Cos(31*s+t*3)+.007f*Sin(66*s+2*t);
                q.y+=.064f-.54f*Puff(s,v)+ridge+.005f*Sin(t*12+x);
                q.x+=Sign(x)*.017f*curl;
                return q;
            }
            PanelGrid(60,18,2,0xC87A51,Runner,true);
            foreach(int side in new[]{0,1}){
                int id=side;
                PanelGrid(60,3,4,0xAF6139,(s,t)=>Runner(s,id)-up*t*.077f,id==1);
                Binding(s=>Runner(s,id),60,up,.0065f,0xCB865D);
                var outward=X*(id*2-1);
                Vector3 End(float s,float t)=>Runner(id,t)+outward*(.014f*Sin(s*2.19f))-
                    up*((.148f+.011f*Cos(t*22))*s);
                PanelGrid(5,18,4,0xBF7149,End,id==1);
                Tassels(t=>End(1,t),outward,.082f,21,0xE9BC86);
            }
        }

        void Tassels(Func<float,Vector3> start,Vector3 normal,float size,int count,uint tint)
        {
            for(int i=0;i<count;i++)
            {
                float f=(i+.5f)/count;
                var point=start(f);
                var tangent=(start(f+.006f)-start(f-.006f)).normalized;
                float l=size*(1+.113f*Cos(2*i)+.068f*Sin(i*9));
                foreach(int k in new[]{-1,1})
                {
                    Vector3 Tail(float s)=>point+normal*(s*.006f+.0033f*Sin(i*3+5*s))+
                        tangent*(k*(.0029f+.0027f*s*s)+.005f*s*Sin(i*1.3f+s))-
                        up*(s*l+.0041f*k*s);
                    Binding(Tail,3,normal,.00345f,tint,4);
                }
            }
        }

        // Physical cloth coordinates, not a camera-space effect. Follows the
        // cushion, curls around its radius and hangs clear of the plinth.
        public void Afghan(Vector3 lip,Vector3 face,float width,float depth,float drop,float skew,uint tint)
        {
            Vector3 across=Vector3.Cross(up,face);
            Vector3 Cut(float u,float v)
            {
                float x=(u-.5f)*width;
                float start=depth-.034f;
                float s=v*(start+.071f+drop)-start;
                float t=Clamp01(s/.071f)*.5f*PI;
                float clothEdge=Pow(Abs(u*2-1),10);
                float sway=1.5f*v+.27f*Sin(v*6.27f);
                float wave=.009f*Cos(23*u-sway)+.008f*Cos(39*u+2*sway)+.019f*Pow(.5f+.5f*Sin(12*u+sway),3);
                float roll=.019f+.92f*wave+(.009f-wave*.66f)*clothEdge;
                float offset=Min(0,s)+(.041f+roll)*Sin(t)-.034f;
                float down=Max(0,s-.071f);
                float h=(.034f+roll)*Cos(t)-.034f-down;
                float tuck=Pow(1-v,7);
                float tail=Pow(v,7);
                h+=tuck*(.006f+.007f*Sin(u*5))+.009f*tail*Sin(u*13.4f+2)+skew*x*.52f*tail;
                return lip+across*(x+skew*(v-.5f)+.008f*Sin(8*v+u))+face*(offset+
                              .038f*down+.012f*Sin(u*13)*tuck)+up*h;
            }
            PanelGrid(34,22,7,tint,Cut,true);
            foreach(int side in new[]{0,1}){
                int k=side;
                Binding(s=>Cut(k,s),22,across,.006f,tint);
                Binding(s=>Cut(s,k),34,k==0?up:face,.008f,tint);
                PanelGrid(34,3,4,tint,(s,t)=>Cut(s,k)-(k==0?up:face)*(.023f*t),k==0);
                PanelGrid(22,2,4,tint,(s,t)=>{
                    float curl=SmoothStep(0,1,Clamp01((s-.43f)/.139f));
                    return Cut(k,s)-Vector3.Slerp(up,face,curl)*(.023f*t);
                },k==0);
            }
            Tassels(u=>Cut(u,1),face,.084f,26,0xE5CEAD);
        }

        // Thick binding, very low pile. Fits between the seat bases, aisle
        // and the table feet, so its edge does not rise through a foot.
        public void HearthRug(Vector3 centre,float width,float depth,uint color)
        {
            Vector3 Edge(float u,float v)
            {
                float a=u*2-1,b=v*2-1;
                float round=Pow(Abs(a*b),11);
                return centre+X*(a*(width*.5f-.04f*round))+Z*(b*(depth*.5f-.04f*round));
            }
            PanelGrid(22,14,5,color,Edge,true);
            for(int i=0;i<4;i++)
            {
                int k=i;
                Vector3 Side(float s)=>k<2?Edge(s,k):Edge(k-2,s);
                Binding(Side,k<2?22:14,up,.0054f,0xB69060);
                PanelGrid(k<2?22:14,1,4,0x8D674C,(s,t)=>Side(s)-up*.013f*t,k==1||k==2);
            }
        }

        public void VerandaDressing(Transform room)
        {
            var l=room.Find("Terrace chaise");
            var r=room.Find("Terrace lounge");
            if(!l||!r||l.forward.z>-.97f||r.forward.z>-.97f)
                throw new Exception("Turn terrace chairs to face the sea first");
            ThrowPillow(l.TransformPoint(.48f,.718f,.016f),.404f,.417f,l.forward,-.147f,0xC57149,true);
            ThrowPillow(l.TransformPoint(.224f,.638f,.148f),.443f,.257f,l.forward,.083f,0xF0E1BF,false);
            ThrowPillow(r.TransformPoint(-.483f,.706f,.008f),.451f,.397f,r.forward,.17f,0xDAAC69,true);
            Afghan(r.TransformPoint(-.277f,.509f,.358f),r.forward,.636f,.434f,.289f,.083f,0xE3CDA7);
            HearthRug(V(.867f,3.501f,-1.63f),2.995f,1.291f,0xCFA982);
        }
    }

    static void WarmYarn(string label,Vector4 dye)
    {
        var mat=SupplyMat("Cabin - "+label);
        if(!mat.HasProperty("_Balance"))throw new Exception("Missing room finish "+label);
        mat.SetVector("_Balance",dye);
        EditorUtility.SetDirty(mat);
    }

    public static void FitDownAndWool()
    {
        CheckHouse();
        var bed=new LinenRoom();
        bed.DressBed();
        bed.ThrowPillow(V(-.852f,4.183f,4.105f),.378f,.368f,Vector3.back,.15f,0xBC7448,true);
        bed.ThrowPillow(V(-.624f,4.126f,3.977f),.356f,.259f,Vector3.back,-.19f,0xEAD7B8,false);
        bed.Panel(V(1.855f,4.977f,4.505f),1.448f,.598f);
        bed.HearthRug(V(1.83f,3.502f,1.927f),2.157f,.863f,0xD4B791);
        bed.VerandaDressing(WaterHouse.Find("Tea room"));
        var lounge=LookoutSet();
        lounge.Afghan(V(-3.019f,1.214f,-6.298f),Vector3.back,.653f,.453f,.284f,-.081f,0xD3B283);
        lounge.Afghan(V(4.908f,1.214f,-4.39f),Vector3.right,.608f,.41f,.236f,.041f,0xCB8A5F);
        var tea=new LinenRoom();
        tea.ThrowPillow(V(-1.461f,1.424f,1.098f),.422f,.416f,Vector3.back,.172f,0xBC6B45,true);
        tea.ThrowPillow(V(-1.212f,1.362f,.936f),.415f,.306f,Vector3.back,-.14f,0xEEE2C9,false);
        tea.ThrowPillow(V(.28f,1.417f,1.059f),.41f,.419f,Vector3.back,-.223f,0x72897C,true);
        tea.FlatRug(V(-.15f,.7295f,-.17f),3.05f,2.90f,0xD2AE8B);
        void Cover(string name,LinenRoom cloth)
        {
            var filter=GameObject.Find(name).GetComponent<MeshFilter>();
            if(AssetDatabase.GetAssetPath(filter.sharedMesh)!=Root+"Models/"+name+".asset")
                throw new Exception("Wrong cover "+name);
            var mesh=cloth.Build(name);
            if(mesh.vertexCount>40000 || mesh.bounds.max.y>5.4f)throw new Exception("Unexpected cloth envelope "+name);
            Debug.Log("SOFT_LOOM "+name+" verts "+mesh.vertexCount+" triangles "+mesh.triangles.Length/3);
        }
        Cover("Moonlit bed",bed);
        Cover("Lookout lounge cloth",lounge);
        Cover("Tea house cushions",tea);
        WarmYarn("Oat linen",new Vector4(1.64f,1.47f,1.21f,.072f));
        WarmYarn("Indigo wool",new Vector4(2.04f,2.085f,1.977f,.046f));
        WarmYarn("Seaweed linen",new Vector4(1.622f,1.859f,1.727f,.048f));
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
