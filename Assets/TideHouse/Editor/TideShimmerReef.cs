using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

// A close school follows the shelf beside the dive ladder. Longer fins and
// markings are parameterised on a closed body, never on a camera-facing card.
public static partial class TideHouse
{
    sealed class PaintedReef
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> body=new List<Vector2>(),route=new List<Vector2>();
        readonly List<Vector4> pivot=new List<Vector4>();
        readonly List<Color> uv=new List<Color>();
        readonly List<int> faces=new List<int>();
        readonly bool ledge;
        Vector3 anchor,scale;
        Vector4 state;
        Quaternion bank;
        float variety;
        const int N=14;
        static readonly float[] xs={-.15f,-.129f,-.097f,-.065f,-.024f,.01f,.044f,.081f,.106f,.128f,.151f,.162f};
        static readonly float[] depth={.006f,.014f,.024f,.037f,.045f,.052f,.051f,.043f,.033f,.023f,.011f,.0034f};
        static readonly float[] height={.008f,.013f,.027f,.044f,.062f,.069f,.067f,.058f,.046f,.031f,.014f,.003f};

        internal PaintedReef(bool near){ledge=near;}
        void Point(Vector3 p,float up,float part,float x,float y,float gain=1)
        {
            vertices.Add(anchor+bank*Vector3.Scale(p,scale));
            pivot.Add(state);
            body.Add(new Vector2(p.x,up));
            route.Add(new Vector2(ledge?2:1,variety));
            uv.Add(new Color(x,y,gain,part*.125f));
        }
        void Quad(int a,int b,int c,int d)
        {
            faces.Add(a);faces.Add(b);faces.Add(c);
            faces.Add(c);faces.Add(b);faces.Add(d);
        }
        void Skin()
        {
            int first=vertices.Count;
            for(int j=0;j<xs.Length;j++){
                float x=xs[j];
                for(int k=0;k<N;k++){
                    float phi=2*PI*k/N,up=Cos(phi),side=Sin(phi);
                    float y=height[j]*up-.005f*Exp(-Pow((x-.135f)*25,2));
                    var p=V(x,y,depth[j]*side*(1-.035f*up));
                    Point(p,up,0,(x+.15f)/.312f,.5f+.5f*up);
                    if(j==0)continue;
                    int a=first+j*N+k,b=first+j*N+(k+1)%N;
                    Quad(a-N,b-N,a,b);
                }
            }
            int end=vertices.Count-N;
            for(int j=2;j<N;j++){
                faces.Add(first);faces.Add(first+j);faces.Add(first+j-1);
                faces.Add(end);faces.Add(end+j-1);faces.Add(end+j);
            }
        }
        void Fin(int steps,int lobes,Func<float,Vector3> root,Func<float,Vector3> tip,Vector3 fold,float part)
        {
            int begin=vertices.Count;
            for(int i=0;i<=steps;i++){
                float s=(float)i/steps;
                Vector3 a=root(s),b=tip(s);
                for(int j=0;j<=lobes;j++){
                    float f=(float)j/lobes;
                    var p=Vector3.Lerp(a,b,f)+fold*(Sin(PI*f)*Sin(PI*s));
                    Point(p,Clamp(p.y*13,-1,1),part,s,f,.64f+.36f*Cos(PI*i));
                    if(j==0 || i==0)continue;
                    int n=begin+i*(lobes+1)+j;
                    Quad(n-lobes-2,n-1,n-lobes-1,n);
                }
            }
        }
        void Fans()
        {
            float banner=variety==2?1.57f:variety==3?.62f:.97f;
            // Forked tail, anterior dorsal and swept anal fins.
            Fin(14,3,u=>V(-.131f,.021f*(2*u-1),0),
                u=>V(-.208f-.044f*Pow(Abs(2*u-1),1.66f),(.066f+.008f*Sin(PI*u))*(2*u-1),.011f*Sin(PI*u)),
                V(-.007f,0,.006f),1);
            Fin(16,3,u=>V(.081f-.180f*u,.046f+.009f*Sin(u*PI)-.028f*u*u,0),
                u=>V(.073f-.187f*u-.032f*Sin(PI*u)*u,.047f+.039f*Sin(u*PI)+.031f*banner*Exp(-103*Pow(u-.34f,2))-.024f*u,.004f),
                V(.009f,.011f,-.015f),2);
            Fin(9,2,u=>V(.016f-.093f*u,-.042f+.028f*u,0),
                u=>V(.013f-.112f*u-.038f*Sin(PI*u)*u,-.054f-.041f*Sin(PI*u)+.026f*u,-.005f),
                V(-.009f,0,.01f),2);
            for(int side=-1;side<=1;side+=2){
                int s=side;
                Fin(9,3,u=>V(.071f-.008f*u,.012f-.023f*u,.042f*s),
                    u=>V(-.012f-.029f*Sin(u*PI),.011f-.065f*u,(.072f+.023f*Sin(PI*u))*s),
                    V(.013f,.01f,.019f*s),3);
                Fin(5,2,u=>V(.063f-.027f*u,-.053f,.015f*s),
                    u=>V(.025f-.053f*u,-.067f-.034f*Sin(PI*u)+.002f*u,.029f*s),V(0,.003f,.01f*s),2);
                // An oval at the gill cover curves into the head, with a
                // convex iris and a tiny catchlight painted by the shader.
                int start=vertices.Count;
                const int slices=12;
                for(int j=0;j<3;j++)
                for(int k=0;k<slices;k++){
                    float a=k*2*PI/slices,r=j==0?.018f:j==1?.70f:1;
                    float x=Cos(a)*r,y=Sin(a)*r;
                    Point(V(.106f+.011f*x,.012f+.012f*y,(.035f-.006f*x-.0047f*y-.0035f*r*r)*s),
                        .24f,4,.5f+.5f*x,.5f+.5f*y);
                    int t=start+j*slices+k,n=start+j*slices+(k+1)%slices;
                    if(j>0)Quad(t-slices,n-slices,t,n);
                    if(j==0 && k>1){faces.Add(start);faces.Add(t-1);faces.Add(t);}
                }
            }
        }
        internal Mesh Shoal(string label)
        {
            // Stagger individuals in depth to keep clear water between
            // silhouettes throughout the turn. Forward is local +X.
            var local=new[]{
                V(0.986f,0.124f,0.185f),V(0.554f,-0.236f,-0.357f),V(0.491f,0.22f,0.689f),
                V(-0.225f,0.22f,-0.664f),V(-0.193f,-0.198f,0.003f),V(-1.07f,0.22f,-0.141f),
                V(-0.663f,-0.002f,0.355f),V(-1.047f,-0.236f,-0.327f),V(0.747f,-0.236f,0.582f),
                V(0.537f,0.033f,-0.76f),V(0.083f,-0.067f,0.78f)};
            for(int i=0;i<(ledge?7:local.Length);i++){
                float phase=Repeat(i*2.39996f+1.302f,2*PI);
                anchor=local[i]*(ledge?1.18f:1);
                state=new Vector4(anchor.x,anchor.y,anchor.z,phase);
                bank=Quaternion.Euler(9*Cos(phase),6*Sin(phase),4*Cos(phase*3));
                variety=i==0||i==4||i==6?1:i==1||i==5?2:3;
                scale=V(1,variety==1?.89f:variety==2?1.13f:.985f,1)*
                    ((ledge?1.32f:1.05f)*(.893f+.14f*Sin(phase*1.78f)));
                Skin();Fans();
            }
            var mesh=SaveMesh(label,vertices,faces);
            mesh.SetColors(uv);mesh.SetUVs(0,body);mesh.SetUVs(1,pivot);mesh.SetUVs(2,route);
            // Account for the turning radius, dart and the maximum surge.
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(ledge?6.52f:7.65f,1.68f,ledge?5.76f:6.58f));
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }

    public static void FitShimmerReef()
    {
        var blue=new PaintedReef(false).Shoal("Banner chromis");
        var luminous=new PaintedReef(true).Shoal("Lantern wrasse");
        var first=GameObject.Find("Reef fish by the arch");
        if(!first)throw new InvalidOperationException("Reef anchors unavailable");
        var root=first.transform.parent;
        first.transform.localPosition=V(17.18f,-1.08f,-9.8f);
        EditorUtility.SetDirty(first.transform);
        var material=first.GetComponent<MeshRenderer>().sharedMaterial;
        int count=0;
        foreach(Transform t in root){
            var renderer=t.GetComponent<MeshRenderer>();
            if(!renderer || renderer.sharedMaterial!=material)continue;
            var f=t.GetComponent<MeshFilter>();
            if(!f || (f.sharedMesh.name!="Blue green reef school" && f.sharedMesh.name!="Banner chromis"))continue;
            f.sharedMesh=blue;EditorUtility.SetDirty(f);count++;
        }
        if(count!=5)throw new InvalidOperationException("Check schools "+count);
        void Lane(string name, Vector3 pos,float heading)
        {
            if(!root.Find(name))WaterShape(root,name,luminous,material);
            var shoal=root.Find(name);
            shoal.localPosition=pos;
            shoal.localRotation=Quaternion.Euler(0,heading,0);
        }
        Lane("Light above the ledge",V(10.961f,-.961f,-3.482f),78);
        Lane("Fans in the strait",V(13.86f,-1.995f,-7.951f),136);
        Debug.Log("LANTERN_FISH "+count+" reef shoals, two passages, "+
            (blue.triangles.Length*count+luminous.triangles.Length*2)/3+" triangles");
    }
}
