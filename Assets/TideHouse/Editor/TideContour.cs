using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static partial class TideHouse
{
    // Keep the lower settlement and its windows intact. Delineate the skyline
    // with the same inland span, fitted to the actual slope behind the fields.
    public static void FitGridOnRidge()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)
            throw new InvalidOperationException("Expected the coast");
        var island=GameObject.Find(MainlandName).transform;
        var house=island.Find("Hill hamlets and black pines").GetComponent<MeshFilter>();
        var old=house.sharedMesh;
        const string name="Hamlets below the north ridge";
        if(old.name==name)return;
        var verts=old.vertices;var shade=old.colors;var tex=old.uv;var t=old.triangles;
        var mesh=new ReefMesh();
        var index=new Dictionary<int,int>();
        int pulled=0;
        for(int i=0;i<t.Length;i+=3){
            var v=verts[t[i]];float d=-v.z-ShoreDepth(v.x);
            if(d>118){pulled++;continue;}
            for(int k=0;k<3;k++){
                int key=t[i+k];
                if(!index.TryGetValue(key,out int id)){
                    id=mesh.vertices.Count;index.Add(key,id);mesh.Add(verts[key],shade[key],tex[key]);
                }
                mesh.triangles.Add(id);
            }
        }
        if(pulled!=2810)throw new InvalidOperationException("Check shorelines "+pulled);
        var terrain=island.Find("Basalt littoral, oreum and Hallasan");
        var ground=terrain.gameObject.AddComponent<MeshCollider>();
        try{
            ground.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();
            Vector3 Below(Vector3 q){
                var p=island.TransformPoint(new Vector3(q.x,145,q.z));
                if(!ground.Raycast(new Ray(p,Vector3.down),out var hit,205))throw new Exception("Island contact");
                return island.InverseTransformPoint(hit.point);
            }
            var xs=new[]{-128,-68,-7,62,122};
            var foot=new Vector3[5];
            var h=new float[5];
            var steel=new Color(.296f,.334f,.369f,.45f);var lead=new Color(.253f,.308f,.36f,.45f);
            var ceramic=new Color(.43f,.469f,.502f,.45f);
            void Bar(Vector3 a,Vector3 b,float r,Color paint)=>mesh.Tube(new[]{a,b},new[]{r,r},paint,paint,4);
            Vector3 Knee(int k,int arm)=>foot[k]+new Vector3(0,h[k]-.867f*arm,(arm==1?-1:1)*(1.99f+arm*.22f));
            Vector3 Line(int station,int arm,float a)=>Vector3.Lerp(Knee(station,arm),Knee(station+1,arm),a)
                - Vector3.up*(.428f+6.25f*a*(1-a));
            for(int i=0;i<5;i++){
                int x=xs[i];foot[i]=Below(new Vector3(x,0,-ShoreDepth(x)-139-12*Mathf.Sin(i)));
                h[i]=(i%2==0?9.52f:10.4f);
            }
            float clearance=100;
            for(int i=0;i<4;i++){
                float bottom=1000;
                for(int j=0;j<3;j++)for(int k=0;k<=111;k++){
                    Vector3 q=Line(i,j,k/111f);
                    bottom=Mathf.Min(bottom,q.y-Below(q).y);
                }
                if(bottom<2.23f){h[i]+=2.23f-bottom;h[i+1]+=2.23f-bottom;}
            }
            for(int i=0;i<5;i++){
                var p=foot[i];
                Vector3 Frame(int k,float a){
                    var w=Mathf.Lerp(1.225f,.26f,a);
                    var at=p+new Vector3((k==0||k==3?-1:1)*w,a*h[i],(k<2?1:-1)*w);
                    return a==0?Below(at)-Vector3.up*.115f:at;
                }
                for(int k=0;k<4;k++){
                    Bar(Frame(k,0),Frame(k,1),.090f,steel);
                    for(int row=0;row<3;row++){
                        float lo=row/3f,hi=(row+1)/3f;
                        Bar(Frame(k,lo),Frame((k+1)%4,hi),.052f,steel);
                        Bar(Frame(k,hi),Frame((k+1)%4,lo),.052f,steel);
                    }
                }
                for(int arm=0;arm<3;arm++){
                    Vector3 tip=Knee(i,arm),baseArm=p+Vector3.up*(tip.y-p.y);
                    Bar(baseArm,tip,.096f,steel);Bar(baseArm-Vector3.up*.81f,tip,.071f,steel);
                    Bar(tip,tip-.428f*Vector3.up,.063f,ceramic);
                    if(i>=4)continue;
                    var points=new Vector3[13];var sizes=new float[13];
                    for(int k=0;k<=12;k++){points[k]=Line(i,arm,k/12f);sizes[k]=.0335f;}
                    for(int k=0;k<12;k++)for(int a=0;a<16;a++){
                        var q=Vector3.Lerp(points[k],points[k+1],a/16f);
                        clearance=Mathf.Min(clearance,q.y-Below(q).y);
                    }
                    mesh.Tube(points,sizes,lead,lead,3);
                }
            }
            Debug.Log("RIDGE GRID heights="+string.Join(", ",h.Select(n=>n.ToString("F2")))+" free="+clearance);
            if(clearance<2.01f||h.Max()>14.6f)throw new Exception("Check field span");
            var art=new Mesh{name=name};
            art.SetVertices(mesh.vertices);art.SetTriangles(mesh.triangles,0);art.SetColors(mesh.colors);
            art.SetUVs(0,mesh.uv);art.RecalculateNormals();art.RecalculateBounds();
            var normals=art.normals;var prior=old.normals;
            foreach(var pair in index)normals[pair.Value]=prior[pair.Key];
            art.normals=normals;
            house.sharedMesh=IslandDrive.Save(art,Root+"Materials/"+name+".asset");
            EditorUtility.SetDirty(house);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(house.gameObject.scene);
        }finally{UnityEngine.Object.DestroyImmediate(ground);}
    }
}
