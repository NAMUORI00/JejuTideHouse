using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

public static partial class TideHouse
{
    public static void FitWovenRoom()
    {
        if(SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Wrong cabin");
        var cabinRoot=GameObject.Find("01 | House on the water").transform;
        var previous=cabinRoot.Find("House textiles");
        if(previous)Object.DestroyImmediate(previous.gameObject);
        var collection=Group("House textiles",cabinRoot);
        var fabric=Load<Material>(Root+"Materials/Oat linen.mat");
        var loom=new Material(Shader.Find("Tide House/Woven cloth")){name="Handwoven ramie"};
        loom.SetTexture("_MainTex",fabric.mainTexture);
        loom.SetTexture("_ThreadNormal",fabric.GetTexture("_BumpMap"));
        loom=IslandDrive.Save(loom,Root+"Materials/"+loom.name+".mat");
        // Preserve the old cushions and all original interaction volumes in the hierarchy.
        var pads=cabinRoot.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Folded indigo quilt"||r.name.StartsWith("Bed pillow ")).ToArray();
        if(pads.Length!=3 || pads.Any(r=>r.GetComponentInParent<Rigidbody>()))throw new Exception("Check the bedding");
        foreach(var r in pads){r.enabled=false;EditorUtility.SetDirty(r);}
        var bed=new LinenRoom();
        bed.DressBed();
        bed.ThrowPillow(V(-.852f,4.172f,4.105f),.366f,.35f,Vector3.back,.15f,0xBB7750,true);
        bed.ThrowPillow(V(-.624f,4.116f,4.003f),.342f,.255f,Vector3.back,-.19f,0xDDD1AF,false);
        var walnut=Load<Material>(Root+"Materials/Walnut.mat");
        var oakTimber=Load<Material>(Root+"Materials/Cabinet oak.mat");
        var brassLip=Load<Material>(Root+"Materials/Satin brass.mat");
        const float head=1.855f;
        Box(collection,"Bedside rail",V(head,4.111f,4.529f),V(2.084f,.491f,.066f),walnut);
        Box(collection,"Headboard ledge",V(head,4.363f,4.51f),V(2.13f,.044f,.115f),oakTimber);
        for(int k=0;k<18;k++)Box(collection,"Headboard flute",V(head+(k-8.5f)*.113f,4.159f,4.484f),V(.104f,.366f,.037f),oakTimber);
        Box(collection,"Map backing",V(head,4.977f,4.541f),V(1.505f,.654f,.042f),walnut);
        foreach(int side in new[]{-1,1}){
            Box(collection,"Outer frame",V(head+.741f*side,4.977f,4.514f),V(.034f,.656f,.057f),oakTimber);
            Box(collection,"Outer frame",V(head,4.977f+side*.316f,4.514f),V(1.48f,.031f,.057f),oakTimber);
            Box(collection,"Gilded slip",V(head,4.977f+.297f*side,4.503f),V(1.437f,.007f,.019f),brassLip);
        }
        bed.Panel(V(head,4.977f,4.505f),1.448f,.598f);
        bed.Commit(collection,loom,"Moonlit bed");
        var tea=new LinenRoom();
        tea.ThrowPillow(V(-1.489f,1.42f,1.098f),.407f,.416f,Vector3.back,.172f,0xB16944,true);
        tea.ThrowPillow(V(-1.224f,1.344f,1.002f),.426f,.289f,Vector3.back,-.14f,0xE3D6B9,false);
        tea.ThrowPillow(V(.28f,1.402f,1.059f),.414f,.419f,Vector3.back,-.223f,0x527479,true);
        tea.FlatRug(V(-.15f,.7295f,-.17f),3.05f,2.90f,0xCBB494);
        tea.Commit(collection,loom,"Tea house cushions");
        LookoutSet().Commit(collection,loom,"Lookout lounge cloth");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    public static void RestLoungeCushions()
    {
        const string name="Lookout lounge cloth";
        var placed=GameObject.Find(name).GetComponent<MeshFilter>().sharedMesh;
        if(AssetDatabase.GetAssetPath(placed)!=Root+"Models/"+name+".asset")throw new Exception("Lounge cloth layout");
        LookoutSet().Build(name);
    }

    // Face the windows with the seats. Keep the reading end clear on each side.
    static LinenRoom LookoutSet()
    {
        var lounge=new LinenRoom();
        lounge.ThrowPillow(V(-2.986f,1.421f,-5.842f),.447f,.392f,Vector3.back,-.23f,0xCB8658,true);
        lounge.ThrowPillow(V(3.104f,1.42f,-5.843f),.459f,.411f,Vector3.back,.16f,0xDCC89F,true);
        lounge.ThrowPillow(V(4.45f,1.421f,-3.32f),.436f,.412f,Vector3.right,-.22f,0x7A9681,false);
        lounge.ThrowPillow(V(-4.45f,1.42f,-4.812f),.447f,.41f,Vector3.left,.21f,0xE4C695,true);
        lounge.FlatRug(V(0,.7245f,-4.07f),5.48f,1.434f,0xB69D7B);
        return lounge;
    }

    sealed partial class LinenRoom
    {
        readonly List<Vector3> p=new List<Vector3>();
        readonly List<int> index=new List<int>();
        readonly List<Color32> thread=new List<Color32>();
        readonly List<Vector2> uv=new List<Vector2>();
        static readonly Vector3 up=Vector3.up,X=Vector3.right,Z=Vector3.forward;
        public Mesh Build(string key){
            var m=new Mesh{name=key};
            m.SetVertices(p);m.SetUVs(0,uv);m.SetColors(thread);m.SetTriangles(index,0);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return IslandDrive.Save(m,Root+"Models/"+key+".asset");
        }
        public void Commit(Transform root,Material mat,string key){
            IslandDrive.Model(key,root,Build(key),mat);
        }
        void PanelGrid(int nx,int ny,int kind,uint tint,Func<float,float,Vector3> shape,bool reverse=false){
            int start=p.Count;
            Color gamma=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
            var color=gamma.linear;color.a=kind*.125f;
            for(int y=0;y<=ny;y++) for(int x=0;x<=nx;x++){
                float u=x/(float)nx,v=y/(float)ny;
                p.Add(shape(u,v));
                uv.Add(new Vector2(u,v));thread.Add(color);
                if(x==nx||y==ny)continue;
                int i=start+y*(nx+1)+x,j=i+nx+1;
                if(reverse)index.AddRange(new[]{i,j,i+1,i+1,j,j+1});
                else index.AddRange(new[]{i,i+1,j,i+1,j+1,j});
            }
        }
        public void Panel(Vector3 centre,float w,float h){
            PanelGrid(1,1,6,0xFFFFFF,(s,t)=>centre+X*((s-.5f)*w)+up*((t-.5f)*h),true);
        }
        public void FlatRug(Vector3 centre,float w,float d,uint tint){
            PanelGrid(4,3,5,tint,(s,t)=>centre+X*((s-.5f)*w)+Z*((t-.5f)*d),true);
        }
        void Cushion(Vector3 c,Vector3 horizontal,Vector3 vertical,Vector3 N,float w,float h,float thick,uint tint,bool band){
            bool inverse=Vector3.Dot(Vector3.Cross(horizontal,vertical),N)<0;
            foreach(int side in new[]{-1,1}){
                PanelGrid(22,19,band?3:4,tint,(u,v)=>{
                    float a=u*2-1,b=v*2-1;
                    float x=Max(0,1-a*a),y=Max(0,1-b*b);
                    float r=Pow(x*y,.369f);
                    float wave=.054f*Sin(a*12+b*2)*Sin(b*4+a*1.5f);
                    float crease=(1-r)*.094f*(Sin(a*21+b*3.2f)+Sin(b*17-a*2.7f));
                    float round=.99f-.069f*Pow(Abs(a*b),5);
                    float pinch=.138f*Exp(-24*(a*a+(b-.09f)*(b-.09f)));
                    float fold=side*thick*r*(1.14f+wave+crease-pinch);
                    float edge=.021f*Sin(a*4+b)*Abs(b)*Abs(a);
                    return c+horizontal*(.5f*w*a*(round+.089f*y))+vertical*(.5f*h*b*(round+.056f*x))+N*(fold+edge);
                },inverse!=(side<0));
            }
        }
        public void ThrowPillow(Vector3 c,float w,float h,Vector3 face,float angle,uint tint,bool band){
            Vector3 across=Vector3.Cross(up,face);
            var side=across*Cos(angle)+up*Sin(angle);
            var vertical=(up*Cos(angle)-across*Sin(angle)-face*.178f).normalized;
            var normal=Vector3.Cross(side,vertical).normalized;
            Cushion(c,side,vertical,normal,w,h,.108f,tint,band);
        }
        public void DressBed()
        {
            // Two down pillows, with a gentle tilt against the headboard.
            for(int j=0;j<2;j++){
                var skew=Quaternion.Euler(j==0?-12:-15,j==0?-4:4,0);
                Cushion(V(1.409f+j*.896f,4.085f,4.192f),skew*X,skew*Z,skew*up,.782f,.429f,.12f,0xF5E6CD,false);
            }
            DownCover();
        }
    }
}
