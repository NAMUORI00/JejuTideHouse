using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class TideHouse
{
    public static void FitTeaTray(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new Exception("Wrong galley");
        var host=GameObject.Find("01 | House on the water").transform;
        var existing=host.Find("A tray for three");
        if(existing)Object.DestroyImmediate(existing.gameObject);
        var parts=host.GetComponentsInChildren<MeshRenderer>(true);
        var table=parts.Single(r=>r.name=="CC0_Veranda_TeaTable"&&r.bounds.max.y<2);
        var old=parts.Where(r=>r.name=="Tea cup"||r.name=="Celadon saucer"||r.name=="Oolong").ToArray();
        if(old.Length!=9||old.Any(r=>r.GetComponentInParent<Rigidbody>()))throw new Exception("Unexpected tableware");
        foreach(var item in old){item.enabled=false;EditorUtility.SetDirty(item);}
        var glaze=new Material(Shader.Find("Tide House/Celadon")){name="Sea glass and citrus"};
        glaze.SetTexture("_Grain",Load<Texture2D>(Root+"Materials/Cabin woven grain.asset"));
        glaze.SetTexture("_ContactField",Load<Texture3D>(Root+"Materials/Cabin light field.asset"));
        glaze.SetVector("_TeaSeat",new Vector4(-.28f,table.bounds.max.y,-.34f,1));
        var mesh=new TeaService().Arrange();
        var tr=IslandDrive.Model("A tray for three",host,IslandDrive.Save(mesh,Root+"Models/Tea service.asset"),
            IslandDrive.Save(glaze,Root+"Materials/Sea glass and citrus.mat"));
        tr.localPosition=V(-.28f,table.bounds.max.y,-.34f);
        if(tr.GetComponent<Renderer>().bounds.max.y>1.515f)throw new Exception("Misaligned citrus");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    sealed class TeaService
    {
        readonly List<Vector3> verts=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> col=new List<Color32>();
        readonly List<int> tri=new List<int>();
        static readonly Vector3 Y=Vector3.up,X=Vector3.right,Z=Vector3.forward;
        const uint Glaze=0xA8C4B5,Ink=0x426164,Brass=0xCDA363,Mahogany=0x6E432C;
        void Surface(int across,int along,uint rgb,int kind,Func<float,float,Vector3> point,bool reverse=false){
            int start=verts.Count;
            Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);c=c.linear;c.a=kind*.125f;
            for(int j=0;j<=along;j++)for(int i=0;i<=across;i++){
                float u=(float)i/across,v=(float)j/along;
                verts.Add(point(u,v));uv.Add(new Vector2(u,v));col.Add(c);
                if(i==across||j==along)continue;
                int a=start+j*(across+1)+i,b=a+1,d=a+across+1;
                if(reverse)tri.AddRange(new[]{a,b,d,b,d+1,d});
                else tri.AddRange(new[]{a,d,b,b,d,d+1});
            }
        }
        void Turn(Vector3 c,uint color,int type,int n,params (float radius,float elevation)[] curve){
            Surface(n,curve.Length-1,color,type,(u,v)=>{
                var pt=curve[RoundToInt(v*(curve.Length-1))];
                float a=u*2*PI;
                float r=pt.radius;
                if(type==1)r*=1+.008f*Sin(3*a+.18f)+.003f*Cos(6*a);
                return c+V(r*Cos(a),pt.elevation,r*Sin(a));
            });
        }
        void Block(Vector3 c,float w,float h,float d,uint color,int kind=5){
            Vector3 a=X*w*.5f,b=Y*h*.5f,t=Z*d*.5f;
            void Side(Vector3 x,Vector3 z, Vector3 normal){
                Surface(1,1,color,kind,(u,v)=>c+normal+x*(2*u-1)+z*(2*v-1),Vector3.Dot(Vector3.Cross(x,z),normal)>0);
            }
            Side(a,t,b);Side(a,t,-b);Side(t,b,a);Side(t,b,-a);Side(a,b,t);Side(a,b,-t);
        }
        void Cup(Vector3 c,int id){
            uint shade=id==1?0xE1D5B7u:Glaze;
            Turn(c,Ink,1,32,(.0001f,0),(.042f,.0002f),(.066f,.008f),(.069f,.014f),(.066f,.015f),(.062f,.013f),(.042f,.006f),(.0001f,.005f));
            Turn(c,Brass,4,32,(.0681f,.0123f),(.0692f,.0131f),(.0691f,.0141f),(.067f,.0147f));
            c.y+=.0051f;
            Turn(c,shade,1,34,(.0001f,0),(.024f,.0001f),(.025f,.004f),(.023f,.008f),(.032f,.014f),
                (.039f,.022f),(.044f,.032f),(.046f,.043f),(.0474f,.056f),(.0486f,.063f),
                (.0472f,.0645f),(.0444f,.064f),(.044f,.061f),(.041f,.044f),(.038f,.031f),(.026f,.019f),(.0001f,.016f));
            Turn(c,Ink,1,34,(.0466f,.0491f),(.0473f,.0511f),(.04735f,.0521f));
            Turn(c,Brass,4,34,(.0486f,.0621f),(.04865f,.063f),(.0475f,.0645f),(.046f,.0647f));
            Turn(c,0x844626,2,32,(.0438f,.055f),(.042f,.0536f),(.037f,.053f),(.000012f,.053f));
        }
        void Mandarin(Vector3 p,float radius,int id){
            Vector3 c=p+Y*(radius*.79f);
            Surface(28,15,id==1?0xE89924u:0xEF7D19u,3,(u,v)=>{
                float a=u*PI*2,t=(v-.5f)*PI;
                float crease=Cos(a*10+id);
                float r=radius*Cos(t)*(1+.013f*crease+.017f*Cos(3*a));
                float h=radius*Sin(t)*(.87f-.063f*Pow(Abs(Sin(t)),11));
                return c+V(r*Cos(a),h,r*Sin(a));
            });
            var top=c+Y*(radius*.811f);
            Surface(20,3,0x7B813D,6,(u,v)=>{
                float a=u*2*PI,r=(1-v)*radius*(.22f+.07f*Cos(a*5));
                return top+V(r*Cos(a),.0035f*v,r*Sin(a));
            });
            var root=top+.001f*Y;
            Turn(root,0x796536,5,8,(.0023f,0),(.0018f,.006f),(.00002f,.0061f));
            var dx=id==1?V(.031f,-.013f,-.041f):V(-.042f,-.012f,.035f);
            var cross=Vector3.Cross(Y,dx).normalized;
            Surface(6,9,id==0?0x507136u:0x54783Eu,6,(u,v)=>{
                float q=2*u-1;
                return root+dx*v+cross*.017f*Sin(PI*v)*q+Y*(.011f*Sin(PI*v)+.0049f*Abs(q)*Sin(PI*v)+.003f);
            });
        }
        public Mesh Arrange(){
            // A low slatted tray clear of the kettle handle and the pickup collider.
            Block(V(0,.006f,.234f),.641f,.0118f,.203f,Mahogany);
            for(int j=0;j<10;j++)Block(V(0,.0141f,.234f+(j-4.5f)*.0173f),.599f,.0075f,.0155f,0xAA7850);
            foreach(int side in new[]{-1,1}){
                Block(V(side*.313f,.016f,.234f),.014f,.022f,.199f,Mahogany);
                Block(V(0,.012f,.234f+side*.095f),.641f,.016f,.012f,Mahogany);
                Block(V(side*.313f,.0275f,.234f),.006f,.002f,.174f,Brass,4);
            }
            for(int j=0;j<3;j++)Cup(V((j-1)*.202f,.0181f,.234f),j);
            var fruit=V(.190f,.0003f,-.034f);
            Turn(fruit,0xB1C6BC,1,40,(.0001f,0),(.073f,.0001f),(.074f,.007f),(.101f,.015f),(.119f,.032f),
                (.12f,.037f),(.114f,.037f),(.101f,.024f),(.073f,.014f),(.0001f,.012f));
            Turn(fruit,Ink,1,40,(.118f,.03f),(.1196f,.032f),(.1205f,.034f));
            Mandarin(fruit+V(-.048f,.014f,.009f),.048f,0);
            Mandarin(fruit+V(.046f,.015f,.020f),.045f,1);
            Mandarin(fruit+V(.008f,.017f,-.058f),.037f,2);
            // Thin woven trivet under the kettle. Its feet stay at their authored height.
            Turn(V(-.16f,.0008f,-.08f),0xB18D61,5,42,(.136f,0),(.135f,.002f),(.002f,.002f));
            var mesh=new Mesh{name="Celadon and citrus"};
            mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetColors(col);mesh.SetTriangles(tri,0);
            mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
            return mesh;
        }
    }
}

