using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;

using UdonSharpEditor;
using JejuCozyLoft;
using System;
using static UnityEngine.Mathf;

public static partial class TideHouse
{
    // Keep the old navigation pivot, the island roads and their occupants in the same moving frame.
    public static void FitLightStation()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new Exception("Harbour scene expected");
        var water=GameObject.Find("02 | Open sea").transform;
        var mainland=water.Find("Jeju mainland");
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var lighthouse=water.Find("Island lighthouse");
        if(!wx.fixedNight||wx.marineBeam.parent!=lighthouse||lighthouse.localPosition!=V(-39,4.82f,-99))
            throw new Exception("Check marine marker and navigation settings first");
        if(water.Find("Yeohwa light station"))return;
        var old=new HashSet<string>{"Harbour arm","Breakwater coping","Quayside lamppost","Shielded harbour lamp",
            "Harbour lamp hood","Port entrance beacon","Beacon gallery","Harbour optic","Beacon cap"};
        var parts=mainland.Cast<Transform>().Where(t=>old.Contains(t.name)).ToList();
        if(parts.Count!=20)throw new Exception("Unexpected existing jetty "+parts.Count);
        parts.Add(lighthouse);
        foreach(var tr in parts){
            var r=tr.GetComponent<MeshRenderer>();
            if(!r||tr.GetComponent<Rigidbody>())throw new Exception("Do not change a moving boat");
            r.enabled=false;EditorUtility.SetDirty(r);
        }
        var sculpt=new PilotStation();
        sculpt.Make(water,wx);
        EditorSceneManager.MarkSceneDirty(scene);
    }
    // Reuse the trimmed pier, tower, stairs and railing. The original hulls
    // and their two-piece ropes have the three old mooring origins in UV0.
    [MenuItem("Tide House/Finish the inshore moorings")]
    public static void FinishInshore(){
        if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Select the island house scene");
        var berth=GameObject.Find("Gamsu breakwater and skiffs").GetComponent<MeshFilter>();
        var lights=GameObject.Find("Confined harbour lamps").GetComponent<MeshFilter>();
        var key=Root+"Models/Inshore pilot craft.asset";
        if(AssetDatabase.GetAssetPath(berth.sharedMesh)==key)return;
        var pier=berth.sharedMesh;
        if(!pier.name.Contains("_cj_")||pier.subMeshCount!=1||pier.vertexCount!=21094)
            throw new InvalidOperationException("Install the fitted harbour first");
        berth.sharedMesh=new PilotStation().Relieve(pier,lights.sharedMesh,key);
        EditorUtility.SetDirty(berth);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
    sealed class PilotStation {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> anchors=new List<Vector2>(),types=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        Vector3 origin;Quaternion turn;float afloat;
        const int Salt=0xe3dfc9,White=0xede9d5,Navy=0x203747,Gunmetal=0x38454b,Ocher=0xd29a49;
        const int Black=0x242526,Accent=0xd05628,Steel=0x9aafb0,Glass=0x243943,Buoy=0xf08138;
        void Vertex(Vector3 p,int hex,float shade,int type){
            vertices.Add(origin+turn*p);
            anchors.Add(new Vector2(origin.x,origin.z));types.Add(new Vector2(type,afloat));
            colors.Add(new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)Mathf.RoundToInt(255*shade)));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint,float shade=1,int type=0){
            int n=vertices.Count;
            Vertex(a,tint,shade,type);Vertex(b,tint,shade,type);Vertex(c,tint,shade,type);Vertex(d,tint,shade,type);
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        void Box(Vector3 p,float length,float height,float width,int color,float shade=1,int type=0){
            var a=p+V(-length,-height,-width)*.5f;
            var x=Vector3.right*length;var y=Vector3.up*height;var z=Vector3.forward*width;
            Face(a,a+x,a+x+z,a+z,color,shade*.57f,type);Face(a+y,a+x+y,a+x+y+z,a+y+z,color,shade,type);
            Face(a,a+y,a+y+x,a+x,color,shade*.87f,type);Face(a+z,a+y+z,a+y+x+z,a+x+z,color,shade*.91f,type);
            Face(a,a+y,a+y+z,a+z,color,shade*.8f,type);Face(a+x,a+x+y,a+x+y+z,a+x+z,color,shade*.96f,type);
        }
        void Rod(Vector3 a,Vector3 b,float radius,int color,int n=5,float cap=1,int type=0){
            var v=(b-a).normalized;
            var side=Vector3.Cross(Mathf.Abs(v.y)<.89f?Vector3.up:Vector3.forward,v).normalized*radius;
            var cross=Vector3.Cross(v,side);
            Vector3 D(float t)=>Mathf.Cos(t)*side+Mathf.Sin(t)*cross;
            for(int i=0;i<n;i++){
                var d=D(6.283185f*i/n);var e=D(6.283185f*(i+1)/n);
                Face(a+d,a+e,b+cap*e,b+cap*d,color,1,type);
            }
        }
        void Fender(Vector3 p,float radius,int tint,bool horizontal=false){
            Vector3 D(float a)=>V(Mathf.Cos(a),horizontal?0:Mathf.Sin(a),horizontal?Mathf.Sin(a):0);
            var v=horizontal?Vector3.up:Vector3.forward;
            for(int j=0;j<12;j++){
                Vector3 d=D(j*Mathf.PI/6)*radius,e=D((j+1)*Mathf.PI/6)*radius;
                var w=v*radius*.31f;
                Face(p+d-w,p+e-w,p+e+w,p+d+w,tint,.92f);
                Face(p+d+w,p+e+w,p+e*.51f+w,p+d*.51f+w,tint);
                Face(p+d-w,p+e-w,p+e*.51f-w,p+d*.51f-w,tint);
                Face(p+d*.51f-w,p+e*.51f-w,p+e*.51f+w,p+d*.51f+w,tint,.62f);
            }
        }
        const int Flax=0xb39666, Tar=0x483e34;
        static readonly Vector3 U=Vector3.up;
        void Disk(Vector3 a,Vector3 b,float radius,int tint,int n=8,float top=1){
            Rod(a,b,radius,tint,n,top);
            var v=(b-a).normalized;
            var side=Vector3.Cross(Mathf.Abs(v.y)<.89f?U:Vector3.forward,v).normalized*radius*top;
            Vector3 P(int k){float h=k*6.283185f/n;return b+Mathf.Cos(h)*side+Mathf.Sin(h)*Vector3.Cross(v,side);}
            for(int j=0;j<n;j+=2){
                Face(P(j),P(j+1),P(j+2),b,tint);
                if(n==4)Face(P(j)-b+a,P(j+1)-b+a,P(j+2)-b+a,a,tint);
            }
        }
        // A single ring at each bend also closes the outside of a curved line.
        void Cable(Vector3[] p,float radius,int tint,bool loop=false,bool fixedEnd=false){
            int count=p.Length;
            const int sides=6;
            int start=vertices.Count;
            Vector3 axis=Vector3.zero;
            for(int j=0;j<count;j++){
                var d=(p[loop?(j+1)%count:Mathf.Min(j+1,count-1)]-p[loop?(j+count-1)%count:Mathf.Max(j-1,0)]).normalized;
                if(j==0)axis=Mathf.Abs(d.y)<.9f?U:Vector3.right;
                axis=Vector3.ProjectOnPlane(axis,d).normalized;
                var other=Vector3.Cross(d,axis);
                for(int k=0;k<sides;k++){
                    float a=6.283185f*k/sides;
                    var q=p[j]+radius*(axis*Mathf.Cos(a)+other*Mathf.Sin(a));
                    Vertex(q,tint,1,0);
                    if(fixedEnd)types[types.Count-1]=new Vector2(0,1-j/(count-1f));
                }
            }
            for(int j=0;j<(loop?count:count-1);j++){
                int t=start+j*sides,u=start+((j+1)%count)*sides;
                for(int k=0;k<sides;k++){
                    int f=(k+1)%sides;
                    indices.AddRange(new[]{t+k,t+f,u+f,t+k,u+f,u+k});
                }
            }
        }
        void Loop(Vector3 p,float r,float thickness,int tint,bool hoop=false){
            const int count=24;
            var points=new Vector3[count];
            for(int j=0;j<count;j++){
                float a=j*6.283185f/count;
                points[j]=p+V(Mathf.Cos(a)*r,hoop?Mathf.Sin(a)*r:0,hoop?0:Mathf.Sin(a)*r);
            }
            Cable(points,thickness,tint,true);
        }
        // The water end follows the same swell and pitch as its hull. The last
        // section is tied to the quay. Damp the displacement along the warp.
        void Warp(Vector3 start,Vector3 end,float sag,int tint,bool fixedEnd=true){
            var points=new Vector3[13];
            for(int j=0;j<=12;j++){
                float t=j/12f;
                points[j]=Vector3.Lerp(start,end,t)-U*(4*sag*t*(1-t));
            }
            Cable(points,.0184f,tint,false,fixedEnd);
        }
        void Fitting(int id,float x0,int paint){
            // Aft ladders, rain lips, squeegees and navigation lamps on the cabin.
            foreach(int side in new[]{-1,1}){
                Box(V(x0,1.491f,side*.524f),1.16f,.032f,.099f,paint);
                Box(V(x0,1.077f,side*.502f),1.18f,.041f,.054f,Steel,.82f);
                Box(V(x0-.36f,.856f,.504f*side),.248f,.148f,.021f,Navy);
                for(int k=-1;k<2;k++)Box(V(x0-.36f,.851f+k*.043f,.522f*side),.222f,.012f,.027f,Steel);
                Box(V(x0+.14f,.856f,side*.506f),.056f,.151f,.057f,Gunmetal);
                Rod(V(x0+.141f,.872f,side*.533f),V(x0+.283f,.872f,side*.533f),.013f,Steel,6);
                var pivot=V(x0+.614f,1.062f,side*.296f);
                Disk(pivot-Vector3.right*.025f,pivot+Vector3.right*.002f,.026f,Gunmetal);
                var blade=pivot+V(.002f,.222f,-side*.073f);
                Rod(pivot,blade,.009f,Black);
                Rod(blade+V(0,-.127f,side*.044f),blade+V(0,.127f,-side*.044f),.012f,Black,4);
                var step=V(-1.72f,.352f,side*.26f);
                Disk(step,step+U*.067f,.0815f,Gunmetal);
            }
            for(int j=0;j<4;j++){
                float ht=1.698f+.023f*j;
                var p=V(x0+.397f,ht,-.21f);
                if(j==0)Box(p-U*.048f,.247f,.068f,.213f,paint);
                Disk(p-U*.018f,p,.105f-j*.009f,White,10);
            }
            var mast=V(x0-.19f,1.616f,0);
            Disk(mast,mast+U*.059f,.083f,Gunmetal);
            Rod(mast+V(0,.317f,0),mast+V(0,.461f,.29f),.0125f,Steel);
            Rod(mast+V(0,.317f,0),mast+V(0,.461f,-.29f),.0125f,Steel);
            var pad=V(x0+.228f-.19f,1.616f,-.046f);
            Disk(pad,pad+U*.082f,.036f,Gunmetal);
            // Coil on the tote, not a painted solid cylinder.
            for(int layer=0;layer<2;layer++)for(int k=0;k<3;k++)
                Loop(V(-1.21f,.652f+.025f*layer,-.24f),.061f+.032f*k,.0158f,layer==0?0xb09257:0xd9bb87);
            Rod(V(-1.27f,.679f,-.336f),V(-1.51f,.655f,-.39f),.013f,Flax);
        }
        void Hull(int paint,int accent,int id){
            float[] length={-1.89f,-1.58f,-1.01f,-.2f,.81f,1.39f,1.88f,2.18f};
            float[] widths={.47f,.59f,.66f,.70f,.684f,.56f,.265f,.02f};
            float[] sheer={.63f,.567f,.545f,.534f,.567f,.63f,.734f,.87f};
            Vector3 Point(int i,int side,int band){
                float x=length[i],z=side*widths[i],h=sheer[i];
                if(band==0)return V(x*.84f,-.445f,z*.34f);
                if(band==1)return V(x*.93f,-.028f,z*.82f);
                if(band==2)return V(x*.945f,.079f,z*.871f);
                if(band==3)return V(x*.972f,h-.225f,z*.955f);
                if(band==4)return V(x*.983f,h-.123f,z*.992f);
                if(band==5)return V(x,h,z);
                if(band==6)return V(x*.965f,h-.017f,z*.852f);
                return V(x*.949f,.365f,z*.83f);
            }
            int[] tints={0x58342d,0xb64732,Salt,paint,Navy,accent,0x819390};
            for(int i=0;i<7;i++){
                foreach(int side in new[]{-1,1}){
                    for(int k=0;k<7;k++)Face(Point(i,side,k),Point(i+1,side,k),Point(i+1,side,k+1),Point(i,side,k+1),tints[k],k>5?.86f:1f);
                    if(i>4){
                        Rod(Point(i,side,5),Point(i,side,5)+Vector3.up*.22f,.013f,Steel);
                        Rod(Point(i,side,5)+Vector3.up*.22f,Point(i+1,side,5)+Vector3.up*.22f,.014f,Steel);
                    }
                }
                Face(Point(i,-1,7),Point(i,1,7),Point(i+1,1,7),Point(i+1,-1,7),0x58766e,.79f);
                Face(Point(i,-1,0),Point(i,1,0),Point(i+1,1,0),Point(i+1,-1,0),0x382828);
            }
            foreach(int idx in new[]{0,7})for(int band=0;band<7;band++)Face(Point(idx,1,band),Point(idx,-1,band),Point(idx,-1,band+1),Point(idx,1,band+1),tints[band]);
            float x0=.19f-.11f*id;
            Box(V(x0,.696f,0),1.31f,.675f,.977f,Salt);
            Box(V(x0,.537f,0),1.365f,.099f,1.002f,paint);
            Box(V(x0,1.28f,0),1.17f,.525f,.935f,Salt);
            Box(V(x0,1.567f,0),1.46f,.083f,1.18f,paint);
            Box(V(x0,1.516f,0),1.42f,.032f,1.134f,Navy);
            Box(V(x0,1.615f,0),1.28f,.044f,1.07f,0xa5bcc0,.9f);
            foreach(int side in new[]{-1,1}){
                for(int j=0;j<3;j++){
                    float x=x0+(j-1)*.362f;
                    Box(V(x,1.286f,.472f*side),.338f,.354f,.016f,Gunmetal);
                    Box(V(x,1.288f,.486f*side),.304f,.315f,.022f,Glass,.82f,1);
                    Box(V(x0+side*.592f,1.27f,(j-1)*.293f),.028f,.345f,.258f,Glass,.67f,1);
                }
                Box(V(x0,.898f,.498f*side),.85f,.056f,.027f,paint);
                Box(V(x0+.833f,.73f,.45f*side),.24f,.32f,.054f,White);
                Rod(V(x0+.63f,.71f,side*.488f),V(x0+.66f,1.53f,side*.52f),.019f,Steel);
                Rod(V(x0-.56f,1.61f,side*.33f),V(x0-.56f,1.776f,side*.33f),.033f,Steel);
                Box(V(x0-.56f,1.785f,side*.33f),.084f,.067f,.069f,side>0?0xd05b40:0x43bd93,1,2);
                foreach(float x in new[]{-1.19f,.78f}){
                    float z=x>0?.725f:.68f;
                    var hanger=V(x,x>0?.57f:.557f,side*(x>0?.667f:.631f));
                    Disk(hanger-U*.053f,hanger+U*.032f,.034f,Steel);
                    var knot=V(x,.468f,side*(z+.046f));
                    Cable(new[]{hanger+U*.014f,knot,V(x,.398f,side*(z+.054f)),V(x,.386f,side*(z+.026f)),V(x,.381f,side*(z-.024f))},.014f,Flax);
                    Fender(V(x,.308f,side*z),.155f,Black);
                }
            }
            // Rear storage, fish totes, wheelhouse, coil, work lights and aerials.
            Box(V(-1.28f,.482f,-.057f),.67f,.213f,.887f,0x31697a);
            Box(V(-1.28f,.611f,-.057f),.72f,.056f,.89f,0x628581);
            Box(V(-1.34f,.744f,.15f),.37f,.205f,.297f,accent);
            Box(V(-1.34f,.849f,.15f),.41f,.038f,.33f,Ocher);
            Box(V(-1.342f,.873f,.15f),.343f,.013f,.26f,0x6b4426);
            Fitting(id,x0,paint);
            Box(V(1.42f,.565f,0),.48f,.285f,.6f,paint);
            Box(V(1.42f,.745f,0),.483f,.085f,.604f,Salt);
            var pole=V(x0-.19f,1.61f,0);
            float ht=1.05f+.058f*id;
            Rod(pole,pole+Vector3.up*ht,.038f,Steel,6,.54f);
            Rod(pole+V(0,.456f,-.51f),pole+V(0,.456f,.51f),.025f,Salt);
            Rod(pole+V(.228f,0,-.046f),pole+V(.357f,1.31f,-.079f),.014f,Gunmetal,4,.6f);
            Rod(pole+V(0,.63f,0),V(-1.8f,.58f,.4f),.009f,0x827e6e,3);
            Box(pole+V(0,ht,0),.097f,.139f,.099f,0xffd486,1,2);
            Box(pole+V(0,ht+.094f,0),.139f,.035f,.128f,Gunmetal);
            for(int j=-1;j<=1;j++){
                var a=V(-1.73f,.36f,.26f*j);
                Rod(a,a+Vector3.up*.82f,.045f,0x447c82);
                Disk(a+Vector3.up*.64f,a+Vector3.up*.92f,.099f,j==0?Buoy:White,8,.56f);
            }
            Disk(V(.53f,1.608f,.015f),V(.53f,1.765f,.015f),.09f,White,10,.72f);
        }
        static Vector3 Along=>(Tip-Elbow).normalized;
        static Vector3 ToBasin=>Vector3.Cross(U,Along);
        static float PostDistance(int j)=>(j*2+2.5f)*(Tip-Elbow).magnitude/8;
        static Vector3 Chock(int index,int side)=>Elbow+Along*(PostDistance(index)+side*.572f)+ToBasin*1.979f+U*1.601f;
        void Tie(Vector3 cleat,int post,int side){
            Disk(cleat-U*.068f,cleat+U*.023f,.034f,Gunmetal);
            Rod(cleat-Vector3.right*.106f,cleat+Vector3.right*.106f,.022f,Steel,6);
            Loop(cleat-U*.021f,.044f,.0135f,Flax);
            Warp(cleat+Vector3.forward*.041f-U*.019f,Quaternion.Inverse(turn)*(Chock(post,side)-origin),.135f,Flax);
        }
        void DockGear(){
            origin=Elbow;turn=Quaternion.FromToRotation(Vector3.right,Along);afloat=0;
            for(int k=0;k<8;k++){
                float x=(k+.5f)*(Tip-Elbow).magnitude/8;
                Vector3 eye=V(x,1.504f,-1.83f);
                Disk(eye-U*.03f,eye+U*.032f,.071f,Gunmetal);
                var lip=V(x,1.543f,-2.146f);
                Disk(eye+U*.011f,lip,.029f,Steel,6);
                var joint=V(x,1.247f,-2.131f);
                Rod(lip,joint,.022f,Flax,6);
                Disk(joint-U*.022f,joint+U*.049f,.038f,Gunmetal);
                foreach(int side in new[]{-1,1}){
                    var over=V(x+side*.154f,1.128f,-2.133f);
                    var throat=V(x+side*.086f,.986f,-2.128f);
                    Cable(new[]{joint,over,throat,throat+Vector3.forward*.159f,joint+Vector3.forward*.111f},.017f,Flax);
                }
            }
            for(int j=0;j<3;j++){
                float x=PostDistance(j);
                Vector3 post=V(x,1.4835f,-1.32f);
                Disk(post-U*.011f,post+U*.037f,.2f,Ash,10,.94f);
                for(int k=0;k<4;k++){
                    float a=(k+.5f)*1.57079633f;
                    var bolt=post+V(.164f*Sin(a),.027f,.164f*Cos(a));
                    Disk(bolt,bolt+U*.029f,.02f,Steel,6);
                }
                foreach(int side in new[]{-1,1}){
                    var center=Quaternion.Inverse(turn)*(Chock(j,side)-origin);
                    var plate=center+V(0,-.105f,.094f);
                    Box(plate,.182f,.051f,.144f,Gunmetal);
                    Loop(center,.055f,.016f,0x8b775e,true);
                    foreach(int sign in new[]{-1,1}){
                        var from=plate+V(.061f*sign,.022f,0);
                        Rod(from,center+V(.047f*sign,-.029f,0),.018f,Steel);
                    }
                    var line=new Vector3[31];line[0]=center;
                    for(int k=0;k<30;k++){
                        float theta=(.93f-.2617994f*k)*side;
                        float y=(side==1?.168f:.112f)-.001667f*k;
                        line[k+1]=post+V(.142f*Sin(theta),y,-.142f*Cos(theta));
                    }
                    Cable(line,.0176f,Flax);
                }
            }
        }
        void PrepareFleet(){
            DockGear();
            for(int j=0;j<3;j++){
                int i=(j+1)%3;
                origin=Elbow+Along*(5.36f+4.89f*j)+ToBasin*(3.508f+.283f*j);
                turn=Quaternion.FromToRotation(Vector3.right,Along)*Quaternion.Euler(0,-1+j*3,0);
                afloat=1;
                Hull(new[]{0x285471,0x307975,0x2d5c81}[i],new[]{0xbd7445,0xdbc7a4,0xd9a046}[i],i);
                Tie(V(1.866f,.777f,.237f),j,1);
                Tie(V(-1.557f,.611f,.542f),j,-1);
            }
            afloat=0;
        }
        public Mesh Relieve(Mesh pier,Mesh lamps,string key){
            var v=pier.vertices;
            var ink=pier.colors32;
            var originUV=pier.uv;
            var kind=pier.uv2;
            var order=pier.triangles;
            var remap=new Dictionary<int,int>();
            var old=new Vector2[3];
            int[] lifted=new int[3];
            for(int j=0;j<3;j++){
                var boat=Elbow+Along*(5.36f+4.89f*j)+ToBasin*(3.41f+.29f*j);
                old[j]=new Vector2(boat.x,boat.z);
            }
            int Map(int k){
                if(remap.TryGetValue(k,out var q))return q;
                int t=vertices.Count;
                vertices.Add(v[k]);colors.Add(ink[k]);anchors.Add(originUV[k]);types.Add(kind[k]);
                remap.Add(k,t);return t;
            }
            for(int n=0;n<order.Length;n+=3){
                var tag=originUV[order[n]];
                int j=Array.FindIndex(old,q=>(q-tag).sqrMagnitude<.0001f);
                if(j>=0){
                    if((originUV[order[n+1]]-tag).sqrMagnitude>.0001f||(originUV[order[n+2]]-tag).sqrMagnitude>.0001f)
                        throw new InvalidOperationException("Mixed anchors");
                    lifted[j]++;
                    continue;
                }
                if(kind[order[n]].y>.0001f)throw new InvalidOperationException("Moving shore fragment");
                indices.Add(Map(order[n]));indices.Add(Map(order[n+1]));indices.Add(Map(order[n+2]));
            }
            if(lifted.Any(k=>k<1100||k>2200))throw new InvalidOperationException("Boat counts "+string.Join(",",lifted));
            PrepareFleet();
            if(vertices.Count>60000)throw new InvalidOperationException("Harbour vertex budget");
            var craft=new Mesh{name="Pilot craft"+pier.name.Substring(pier.name.LastIndexOf("_cj_",StringComparison.Ordinal))};
            craft.SetVertices(vertices);craft.SetTriangles(indices,0);craft.SetColors(colors);
            craft.SetUVs(0,anchors);craft.SetUVs(1,types);
            craft.RecalculateBounds();var bounds=craft.bounds;bounds.Expand(1.07f);craft.bounds=bounds;
            // A flare stays on the true lamp centre for either eye and either bank.
            var p=lamps.vertices;var reach=lamps.uv3;
            if(p.Length!=28||reach.Length!=28)throw new InvalidOperationException("Signal group");
            for(int i=8;i<p.Length;i++){
                int j=i/4-3;
                p[i]=j<0?Tip+U*6.074f:Vector3.Lerp(Start,Elbow,j/3f)+V(-1.24f,4.274f,.328f);
                reach[i].y=j<0?.432f:.284f;
            }
            var box=lamps.bounds;
            lamps.vertices=p;lamps.uv3=reach;lamps.bounds=box;
            EditorUtility.SetDirty(lamps);AssetDatabase.SaveAssetIfDirty(lamps);
            Debug.Log("TIDE_RIG old triangles="+string.Join(",",lifted)+" triangles="+indices.Count/3+" vertices="+vertices.Count);
            return IslandDrive.Save(craft,key);
        }
        readonly System.Random random=new System.Random(1787);
        readonly ReefMesh highlights=new ReefMesh();
        static readonly Vector3 Station=V(-39,0,-99),Start=V(-53,0,-184.4744f),Elbow=Start+V(4,0,15),Tip=Elbow+V(18,0,5);
        const int Pearl=0xf0ecdc, Red=0xad3425, Ash=0x474645;
        const int Stone=3, Lacquer=4, Breeze=5, Lens=6;
        float R(float a,float b)=>Lerp(a,b,(float)random.NextDouble());
        Vector3 At(float a,float r,float y)=>V(Cos(a)*r,y,Sin(a)*r);
        void Band(Vector3 core,float y0,float y1,float radius,float top,int hex,int type=0,int sides=24,bool closed=false)
        {
            for(int j=0;j<sides;j++){
                float a=2*PI*j/sides,b=2*PI*(j+1)/sides;
                Vector3 p=core+At(a,radius,y0),q=core+At(b,radius,y0),u=core+At(a,top,y1),v=core+At(b,top,y1);
                Face(p,u,v,q,hex,1,type);
                if(closed)Face(u,core+Vector3.up*y1,core+Vector3.up*y1,v,hex,.96f,type);
            }
        }
        void Cage(float bottom,float radius,float height,int count,int hex)
        {
            for(int j=0;j<count;j++){
                float a=2*PI*j/count,b=2*PI*(j+1)/count;
                Vector3 foot=At(a,radius,bottom);
                Rod(foot,foot+Vector3.up*height,.032f,hex,5);
                foreach(float h in new[]{.45f,1})Rod(At(a,radius,bottom+h*height),At(b,radius,bottom+h*height),.026f,hex,5);
            }
        }
        // Eroded column groups rather than single smooth pebbles. Group crests follow
        // a common, shallow tilt while the outer columns step down into the foam.
        void Block(Vector3 p,float rx,float rz,float top,float bevel,int code)
        {
            int n=6+random.Next(4);
            float phase=R(0,1),rake=R(-.11f,.05f),skew=R(-.14f,.08f);
            var toe=new Vector3[n];var shoulder=new Vector3[n];var crown=new Vector3[n];
            Vector3 slide=V(R(-.21f,.16f)*rx,0,R(-.13f,.09f)*rz);
            for(int j=0;j<n;j++){
                var a=2*PI*j/n+phase+R(-.09f,.09f);
                var d=V(Cos(a)*rx,0,Sin(a)*rz)*R(.85f,1.12f);
                float h=top+rake*d.x+skew*d.z+R(-.055f,.075f)*bevel;
                toe[j]=p+d*R(1.08f,1.29f)-Vector3.up*1.47f;
                shoulder[j]=p+slide+d+Vector3.up*(h-bevel*R(.11f,.43f));
                crown[j]=p+slide+d*R(.59f,.85f)+Vector3.up*h;
            }
            for(int j=0;j<n;j++){
                int k=(j+1)%n;
                Face(toe[j],toe[k],shoulder[k],shoulder[j],code,R(.56f,.88f),Stone);
                Face(shoulder[j],shoulder[k],crown[k],crown[j],code,R(.77f,1),Stone);
                var c=p+slide+Vector3.up*(top+bevel*.055f);
                Face(crown[j],crown[k],c,c,code,R(.91f,1),Stone);
            }
        }
        void Outcrop()
        {
            var shades=new[]{0x56514e,0x62625f,0x4c4946,0x69625b,0x686560,0x49494b};
            int Tone()=>shades[random.Next(shades.Length)];
            Block(Vector3.zero,4.25f,3.81f,4.20f,.72f,0x5f5b55);
            for(int j=0;j<19;j++){
                float a=2*PI*j/19+.1f;
                var p=V(5.47f*Cos(a),0,4.1f*Sin(a));
                float h=Min(4.28f,3.30f+.71f*Sin(3*a+.7f)+R(-.5f,.49f));
                Block(p,R(1.64f,2.47f),R(1.17f,2.43f),h,1,Tone());
            }
            for(int j=0;j<57;j++){
                float a=j*2.399963f;float t=R(0,1);
                float wedge=1+.27f*Cos(3*a-.4f);
                var p=V((6.29f+t*4.23f*wedge)*Cos(a),0,(5.26f+t*3.53f)*Sin(a));
                Block(p,R(.78f,2.04f),R(.76f,1.62f),2.07f-.99f*t+R(-.66f,.48f),1,Tone());
            }
            for(int j=0;j<47;j++){
                float x=j*.71f-16.6f,z=Sin(x*.68f)*1.35f+R(-.57f,1.27f);
                Block(V(x,0,z),R(.55f,1.45f),R(.51f,1.48f),R(.12f,1.16f),.76f,Tone());
            }
            // Dark wedge running out towards the small tidal channel.
            for(int j=0;j<32;j++){
                float a=j*2.399963f;
                Block(V(Cos(a)*R(8,13),0,Sin(a)*R(7.21f,9.65f)),R(.47f,1.16f),R(.53f,1.15f),R(.07f,.68f),.62f,Tone());
            }
        }
        void SetDome(float depth){
            int n=highlights.attachments.Count;
            for(int j=n-4;j<n;j++)highlights.attachments[j]=new Vector2(-1,depth);
        }
        void LightStation()
        {
            origin=Station;turn=Quaternion.identity;afloat=0;
            Outcrop();
            var foot=Vector3.zero;
            Band(foot,3.25f,4.71f,3.35f,2.97f,0x9d9486,Breeze,24,true);
            Band(foot,4.69f,4.84f,3.07f,3.04f,0xafa99c,Breeze,24,true);
            Band(foot,4.84f,5.38f,1.95f,1.70f,0xb8b5a9,Breeze);
            Band(foot,5.38f,5.55f,1.73f,1.7f,Ash,Lacquer);
            Band(foot,5.55f,11.91f,1.70f,1.221f,Pearl,Lacquer);
            Band(foot,11.91f,13.81f,1.221f,1.078f,Red,Lacquer);
            Band(foot,13.81f,15.34f,1.078f,.978f,Pearl,Lacquer);
            Band(foot,15.34f,15.75f,.978f,1.56f,0x999488,Lacquer);
            Band(foot,15.75f,15.87f,1.61f,1.61f,Navy);
            Band(foot,15.87f,16.04f,1.67f,1.67f,White,Lacquer,24,true);
            Cage(4.84f,2.86f,.82f,18,Gunmetal);
            Cage(16.04f,1.58f,.88f,16,Gunmetal);
            Band(foot,16.04f,16.26f,.99f,.99f,Red,Lacquer,20,true);
            Band(foot,16.26f,17.04f,.61f,.59f,0xffdb91,Lens);
            for(int j=0;j<10;j++){
                float a=j*PI/5;
                Rod(At(a,.852f,16.2f),At(a,.852f,17.14f),.057f,Gunmetal,5);
            }
            Band(foot,17.04f,17.16f,1.17f,1.17f,0x7d2920,Lacquer,24,true);
            Band(foot,17.16f,17.69f,1.17f,.32f,Red,Lacquer,24,true);
            Band(foot,17.69f,17.89f,.24f,.21f,Red,Lacquer,12,true);
            Rod(V(0,17.89f,0),V(0,18.56f,0),.027f,Steel,6);
            highlights.Point(Station+V(0,16.645f,.71f),3.86f,7,new Color(.63f,.44f,.245f));
            highlights.Point(Station+V(0,16.645f,.79f),1.28f,7,new Color(1,.73f,.42f));
            Box(V(0,5.82f,1.66f),1,2.14f,.14f,0x868683);
            Box(V(0,5.82f,1.75f),.794f,1.97f,.07f,Navy);
            for(int j=0;j<6;j++)Box(V(0,6.09f+j*.067f,1.80f),.59f,.034f,.07f,0x516066);
            Box(V(0,6.98f,1.84f),1.24f,.093f,.65f,Navy);
            Box(V(0,6.85f,2.02f),.36f,.087f,.089f,0xffc071,1,2);
            for(int j=0;j<4;j++){
                float y=8.016f+1.93f*j,z=1.675f-.075f*(y-5.38f);
                turn=Quaternion.Euler(0,new[]{23f,109f,210f,312f}[j],0);
                Box(V(0,y,z),.417f,.96f,.132f,0x52585c);
                Box(V(0,y,z+.081f),.295f,.815f,.075f,0x203138);
                Box(V(0,y-.516f,z+.115f),.465f,.085f,.17f,0xb0ac9e);
            }
            turn=Quaternion.identity;
        }

        void QuayLine(Vector3 a,Vector3 b,bool berth)
        {
            var axis=b-a; float extent=axis.magnitude;
            origin=(a+b)*.5f;turn=Quaternion.FromToRotation(Vector3.right,axis.normalized);
            // The inside of the seaward arm is -Z in the local pier frame.
            Box(V(0,-.147f,0),extent+.027f,2.71f,3.80f,0x7d7875,1,Breeze);
            int spans=Mathf.CeilToInt(extent/2.46f);
            for(int j=0;j<spans;j++){
                float x=extent*((j+.5f)/spans-.5f),len=extent/spans;
                Box(V(x,1.323f,0),len-.017f,.321f,3.93f,0xbcb9ab,R(.92f,1),Breeze);
                if(berth){
                    Box(V(x,1.642f,1.774f),len-.015f,.329f,.323f,0xaea99c,1,Breeze);
                    for(int k=0;k<3;k++)Box(V(x+len*(k-1)/3,1.396f,-1.981f),len*.328f,.131f,.055f,
                        (j*3+k)%2==0?0xd39d42:Black);
                    Fender(V(x,.847f,-2.007f),.369f,Black);
                    Rod(V(x,.918f,-2.097f),V(x,1.541f,-1.81f),.028f,Gunmetal);
                    if(j%2==0){
                        Band(V(x,0,-1.32f),1.481f,1.72f,.133f,.105f,Gunmetal,0,8,true);
                        Band(V(x,0,-1.32f),1.72f,1.78f,.167f,.173f,Ash,0,8,true);
                    }
                    for(int k=0;k<2;k++){
                        Block(V(x+len*(k-.48f)*.53f,0,R(2.31f,2.92f)),R(.64f,.98f),R(.61f,1.05f),R(.23f,1.21f),.81f,0x6a6962);
                    }
                } else{
                    Box(V(x,1.58f,1.74f),len-.023f,.198f,.321f,0xc2bcab,1,Breeze);
                    for(int k=0;k<3;k++)Block(V(x+(k-1)*len*.345f,0,R(2.24f,2.88f)),R(.65f,1.09f),R(.66f,1.11f),R(.31f,1.35f),.6f,0x61605a);
                }
            }
        }
        void Quay()
        {
            origin=Vector3.zero;turn=Quaternion.identity;
            QuayLine(Start,Elbow,false);QuayLine(Elbow,Tip,true);
            origin=Elbow;turn=Quaternion.FromToRotation(Vector3.right,(Tip-Elbow).normalized);
            Band(Vector3.zero,.014f,1.479f,2.706f,2.576f,0xa6a095,Breeze,17,true);
            Band(V(0,0,.1f),1.479f,1.48f,1.91f,1.91f,0xadaca2,Breeze,17,true);
            origin=Tip;
            turn=Quaternion.identity;
            Band(Vector3.zero,-.94f,1.503f,2.34f,2.141f,0x9d978d,Breeze,20,true);
            Band(Vector3.zero,1.501f,1.78f,1.26f,1.15f,Navy,Lacquer);
            Band(Vector3.zero,1.78f,2.01f,1.15f,1,0xa8452c,Lacquer);
            Band(Vector3.zero,2.01f,5.11f,1,.657f,0xd84d38,Lacquer);
            Band(Vector3.zero,5.11f,5.49f,.66f,.985f,0x953628,Lacquer);
            Band(Vector3.zero,5.49f,5.78f,1.01f,1.01f,0xce4431,Lacquer,20,true);
            Cage(5.77f,.955f,.54f,10,0x7a241c);
            Band(Vector3.zero,5.78f,6.30f,.405f,.405f,0xff3924,2);
            Band(Vector3.zero,6.30f,6.67f,.65f,.071f,0xd13f2d,Lacquer);
            Box(V(0,2.756f,.89f),.54f,1.49f,.22f,0x431d1a);
            highlights.Point(Tip+V(0,6.074f,0),2.97f,2,new Color(1,.083f,.018f));
            SetDome(.432f);
            for(int j=0;j<4;j++){
                origin=Vector3.Lerp(Start,Elbow,j/3f)+V(-1.24f,0,.328f);
                Band(Vector3.zero,1.42f,1.83f,.214f,.16f,0x4b5156,0,8,true);
                Rod(V(0,1.8f,0),V(0,4.014f,0),.086f,0x637072,7,.82f);
                Band(Vector3.zero,3.997f,4.08f,.23f,.32f,Gunmetal,0,10,true);
                Band(Vector3.zero,4.08f,4.44f,.24f,.267f,0xfbbc7a,2,10);
                Band(Vector3.zero,4.44f,4.55f,.392f,.11f,Gunmetal,0,10,true);
                highlights.Point(origin+V(0,4.274f,0),2.09f,j+1,new Color(.92f,.516f,.215f));
                SetDome(.284f);
            }
            // Carry a narrow landing over the wave cap. Both halves have equal risers
            // and leave the full seawall intact on either side, even on a sloping street.
            origin=V(-53.08f,0,-184.86f);
            turn=Quaternion.LookRotation(V(.462f,0,.887f));
            Box(V(0,4.269f,0),1.764f,.109f,1.15f,0xb3aea3,1,Breeze);
            for(int pass=0;pass<2;pass++){
                int sign=pass==0?1:-1,count=pass==0?15:5;
                float ground=pass==0?1.474f:3.438f;
                float rise=(4.32f-ground)/count;
                for(int j=0;j<count;j++){
                    float depth=(.571f+.291f*(j+.5f))*sign;
                    float h=4.32f-(j+1)*rise;
                    Box(V(0,.5f*(ground-.11f+h),depth),1.714f,h-ground+.11f,.295f,0x9d968b,1,Breeze);
                    Box(V(0,h-.024f,depth),1.77f,.059f,.302f,0xbebcb3,.98f,Breeze);
                }
                foreach(int hand in new[]{-1,1}){
                    float x=.817f*hand;
                    var start=V(x,4.32f,.57f*sign);
                    var end=V(x,ground,(.576f+.291f*count)*sign);
                    Rod(start+Vector3.up*.87f,end+Vector3.up*.87f,.041f,Steel,6);
                    Rod(start+Vector3.up*.46f,end+Vector3.up*.46f,.028f,Gunmetal,6);
                    for(int j=0;j<=count;j+=5){
                        var where=Vector3.Lerp(start,end,j/(float)count);
                        Rod(where-Vector3.up*.25f,where+Vector3.up*.87f,.034f,Gunmetal);
                    }
                    if(pass==0){
                        Rod(V(x,5.19f,-.58f),V(x,5.19f,.58f),.04f,Steel);
                        Rod(V(x,4.78f,-.58f),V(x,4.78f,.58f),.027f,Gunmetal);
                    }
                }
            }
            PrepareFleet();
        }

        // All five ships use a single launch mesh. The old weather clock and the two
        // night-fishing lamp materials continue driving the lights and their reflections.
        void Launches(Material mat,JejuTimeWeatherController wx)
        {
            if(wx.nightFleetBoats==null||wx.nightFleetBoats.Length!=5)throw new Exception("Check the five boats");
            origin=Vector3.zero;turn=Quaternion.identity;afloat=0;
            float[] length={-4.84f,-4.36f,-3.92f,-2.1f,-.68f,.73f,2.61f,3.61f,4.34f,4.82f,5.09f};
            float[] beam={.943f,1.176f,1.238f,1.305f,1.35f,1.332f,1.19f,.997f,.667f,.295f,.049f};
            float[] deck={1.042f,.976f,.956f,.929f,.919f,.931f,.994f,1.056f,1.24f,1.411f,1.537f};
            int[] colorsByBand={0x673d32,0xa03726,0x235167,0xede8d4,0x3b8382,0x173846,0xcfc9b6};
            Vector3 Chine(int j,int side,int tier){
                float x=side*beam[j],z=length[j],h=deck[j];
                if(tier==0)return V(x*.42f,-.53f,z*.88f);
                if(tier==1)return V(x*.801f,-.13f,z*.926f);
                if(tier==2)return V(x*.901f,.15f,z*.946f);
                if(tier==3)return V(x*.927f,.261f,z*.97f);
                if(tier==4)return V(x*.985f,h-.23f,z*.998f);
                if(tier==5)return V(x*1.005f,h-.11f,z);
                if(tier==6)return V(x,h,z);
                return V(x*.921f,h-.046f,z*.966f);
            }
            for(int j=0;j<length.Length-1;j++){
                foreach(int side in new[]{-1,1}){
                    for(int k=0;k<7;k++)Face(Chine(j,side,k),Chine(j+1,side,k),Chine(j+1,side,k+1),Chine(j,side,k+1),colorsByBand[k]);
                    if(j>5){
                        var p=Chine(j,side,6);var q=Chine(j+1,side,6);
                        Rod(p,p+Vector3.up*.32f,.028f,Steel);
                        Rod(p+Vector3.up*.32f,q+Vector3.up*.32f,.028f,Steel);
                    }
                }
                Face(Chine(j,1,7),Chine(j+1,1,7),Chine(j+1,-1,7),Chine(j,-1,7),0x447a77);
                Face(Chine(j,1,0),Chine(j+1,1,0),Chine(j+1,-1,0),Chine(j,-1,0),0x6d443f);
            }
            foreach(int j in new[]{0,length.Length-1})
                for(int k=0;k<7;k++)Face(Chine(j,1,k),Chine(j,1,k+1),Chine(j,-1,k+1),Chine(j,-1,k),colorsByBand[k]);
            Box(V(0,1.19f,-2.34f),1.94f,.76f,2.10f,White);
            Box(V(0,1.343f,-2.34f),1.97f,.11f,2.128f,0x15777c);
            Box(V(0,1.874f,-2.34f),1.806f,.71f,1.938f,White);
            Box(V(0,2.256f,-2.34f),2.21f,.162f,2.26f,Navy);
            Box(V(0,2.366f,-2.34f),2.26f,.081f,2.32f,White);
            Box(V(0,2.532f,-2.78f),.736f,.293f,.596f,0xabc6c9);
            for(int j=-1;j<=1;j++)foreach(int side in new[]{-1,1}){
                Box(V(side*.912f,1.876f,-2.34f+j*.603f),.054f,.427f,.514f,Navy);
                Box(V(side*.941f,1.876f,-2.34f+j*.603f),.032f,.367f,.452f,Glass,.78f,1);
                Box(V(j*.583f,1.876f,-2.34f+side*.979f),.515f,.419f,.035f,Glass,.69f,1);
            }
            foreach(int side in new[]{-1,1}){
                Box(V(side*.943f,2.48f,-1.42f),.21f,.17f,.23f,side<0?0xac3a25:0x62a684,1,2);
                Rod(V(side*.68f,2.39f,-2.836f),V(side*.73f,3.329f,-3.07f),.029f,Gunmetal);
                Rod(V(side*1.5f,2.67f,-.703f),V(side*1.5f,2.67f,3.74f),.051f,0x694d3b);
                Rod(V(side*1.089f,.947f,3.181f),V(side*1.5f,2.689f,3.18f),.051f,Gunmetal);
                Rod(V(0,3.54f,-.66f),V(side*1.50f,2.681f,2.98f),.016f,Steel);
                Box(V(side*.71f,1.062f,.61f),.741f,.226f,.943f,0x529686);
                Box(V(side*.71f,1.211f,.61f),.785f,.08f,.995f,0xe0d29f);
                for(int j=0;j<3;j++){
                    float z=-2.8f+j*2.344f;
                    Rod(V(side*1.313f,.864f,z),V(side*1.313f,.558f,z),.133f,j==2?Buoy:Salt,6,.79f);
                }
            }
            Rod(V(0,.918f,-.67f),V(0,4.12f,-.67f),.081f,Salt,8,.47f);
            Rod(V(-2.681f,2.67f,-.67f),V(2.681f,2.67f,-.67f),.067f,0x654236,6);
            Rod(V(0,3.88f,-.67f),V(0,1.338f,4.273f),.021f,Steel);
            Box(V(0,4.057f,-.67f),.173f,.167f,.171f,0xea613a,1,2);
            Box(V(0,1.33f,-4.22f),1.39f,.59f,.759f,0x246175);
            Box(V(0,1.673f,-4.22f),1.47f,.092f,.83f,0xd8d3bc);
            var craft=new Mesh{name="Inshore jigging boats"};
            int shell=indices.Count;
            foreach(int side in new[]{-1,1})for(int j=0;j<5;j++){
                var pt=V(side*1.5f,2.477f,-.54f+j*1.02f);
                Band(pt,-.144f,-.081f,.038f,.125f,Salt,0,6);
                Band(pt,-.081f,.09f,.125f,.124f,Salt,0,6);
                Band(pt,.09f,.161f,.124f,.051f,Salt,0,6);
            }
            craft.SetVertices(vertices);craft.SetColors(colors);craft.SetUVs(0,anchors);craft.SetUVs(1,types);
            craft.subMeshCount=2;craft.SetTriangles(indices.GetRange(0,shell),0);
            craft.SetTriangles(indices.GetRange(shell,indices.Count-shell),1);
            craft.RecalculateNormals();craft.RecalculateBounds();craft.RecalculateTangents();
            craft=IslandDrive.Save(craft,Root+"Models/"+craft.name+".asset");
            var oldWarm=wx.fishingLampWarmMaterial;var oldCool=wx.fishingLampCoolMaterial;
            Material Domes(string key,Color c){
                var m=new Material(Shader.Find("Tide House/Glass fishing lights")){name=key};
                m.SetColor("_EmissionColor",c);
                return IslandDrive.Save(m,Root+"Materials/"+key+".mat");
            }
            wx.fishingLampWarmMaterial=Domes("Amber fishing light",new Color(2.7f,2.01f,1.48f));
            wx.fishingLampCoolMaterial=Domes("Pearl fishing light",new Color(1.92f,2.21f,2.72f));
            foreach(var tr in wx.nightFleetBoats){
                if(!tr)throw new Exception("Fleet reference");
                var old=tr.GetComponentsInChildren<MeshRenderer>(true).Where(v=>v.name!="Distant shimmer").ToArray();
                var lights=old.Where(r=>r.name=="Squid lamp").ToArray();
                if(lights.Length!=10||lights.Any(r=>!r.sharedMaterial))throw new Exception("Check squid lamp assignments");
                var paint=lights.First().sharedMaterial;
                if(paint!=oldWarm&&paint!=oldCool)throw new Exception("Lights off circuit");
                paint=paint==oldWarm?wx.fishingLampWarmMaterial:wx.fishingLampCoolMaterial;
                foreach(var r in old){r.enabled=false;EditorUtility.SetDirty(r);}
                var renderer=IslandDrive.Model("Working decks",tr,craft,mat).GetComponent<MeshRenderer>();
                renderer.sharedMaterials=new[]{mat,paint};
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            Debug.Log("NIGHT FLEET 5 boats, 50 lamps, "+indices.Count/3+" triangles per vessel");
        }

        public void Make(Transform parent,JejuTimeWeatherController wx)
        {
            var surface=new Material(Shader.Find("Tide House/Maritime finishes")){name="Ivory and basalt"};
            surface.SetTexture("_Lava",Load<Material>(Old+"Materials/Inland_Basalt.mat").GetTexture("_MainTex"));
            surface.SetTexture("_Masonry",Load<Material>(Old+"Materials/Mat_ConcreteTTP.mat").GetTexture("_MainTex"));
            if(!surface.GetTexture("_Lava"))throw new Exception("Missing lava texture");
            var mat=IslandDrive.Save(surface,Root+"Materials/Ivory and basalt.mat");
            void Piece(string key)
            {
                var m=new Mesh{name=key};
                if(vertices.Count>65534)throw new Exception("Split jetty mesh");
                m.SetVertices(vertices);m.SetTriangles(indices,0);m.SetColors(colors);m.SetUVs(0,anchors);m.SetUVs(1,types);
                m.RecalculateBounds();var b=m.bounds;b.Expand(1);m.bounds=b;
                IslandDrive.Model(key,parent,IslandDrive.Save(m,Root+"Models/"+key+".asset"),mat)
                    .GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                Debug.Log("ON STATION "+key+" "+vertices.Count+" vertices "+indices.Count/3+" triangles");
                vertices.Clear();indices.Clear();colors.Clear();anchors.Clear();types.Clear();
            }
            LightStation();Piece("Yeohwa light station");
            Quay();Piece("Gamsu breakwater and skiffs");
            Launches(mat,wx);
            var sparkle=new Mesh{name="Confined harbour lamps"};
            sparkle.SetVertices(highlights.vertices);sparkle.SetTriangles(highlights.triangles,0);
            sparkle.SetUVs(0,highlights.uv);sparkle.SetUVs(1,highlights.data);sparkle.SetUVs(2,highlights.attachments);
            sparkle.SetColors(highlights.colors);
            sparkle.RecalculateBounds();var b=sparkle.bounds;b.Expand(8);sparkle.bounds=b;
            var shine=IslandDrive.Model(sparkle.name,parent,IslandDrive.Save(sparkle,Root+"Models/"+sparkle.name+".asset"),
                Object.FindObjectOfType<TideMotion>().fleetLights);
            shine.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(mat).Distinct().ToArray();
            wx.villageSurfaces=wx.villageSurfaces.Append(mat).Distinct().ToArray();
            wx.marineLens=mat;
            UdonSharpEditorUtility.CopyProxyToUdon(wx);
            EditorUtility.SetDirty(wx);
        }
    }
}
