using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;

public static partial class TideHouse
{
    // When the interior was combined, portions of each settee went into
    // six building-wide joinery meshes. Move all the timber, brass and cloth
    // faces in sofa-local space while leaving nearby walls and lamps fixed.
    static void TurnSettees(Transform[] seats,Vector3[] destinations,Quaternion[] ends)
    {
        var transforms=seats.Select((s,i)=>Matrix4x4.TRS(destinations[i],ends[i],Vector3.one)*s.worldToLocalMatrix).ToArray();
        int[] counts={0,0};
        var fittings=GameObject.Find("Fixed joinery and fittings").transform;
        foreach(var mf in fittings.GetComponentsInChildren<MeshFilter>())
        {
            var name=mf.name;
            if(!new[]{17,18,22,29,82,83}.Any(id=>name.StartsWith("Fittings "+id+" ")))continue;
            var source=mf.sharedMesh;
            var v=source.vertices;var n=source.normals;var t=source.tangents;
            int[] moved=new int[v.Length];
            // Require the whole component to fit the original bounds. The
            // glazed partition has vertices inside one armrest's footprint.
            var link=Enumerable.Range(0,v.Length).ToArray();
            int RootOf(int j){while(link[j]!=j)j=link[j];return j;}
            void Pair(int a,int b){link[RootOf(a)]=RootOf(b);}
            var seen=new Dictionary<Vector3Int,int>();
            for(int j=0;j<v.Length;j++)
            {
                var key=Vector3Int.RoundToInt(v[j]*20000);
                if(seen.TryGetValue(key,out int other))Pair(j,other);else seen.Add(key,j);
            }
            var ix=source.triangles;
            for(int k=0;k<ix.Length;k+=3)
            {
                Pair(ix[k],ix[k+1]);Pair(ix[k+1],ix[k+2]);
            }
            foreach(var part in Enumerable.Range(0,v.Length).GroupBy(RootOf))
            for(int i=0;i<2;i++)
            {
                if(!part.All(j=>{
                    var q=seats[i].InverseTransformPoint(mf.transform.TransformPoint(v[j]));
                    return q.y>.238f && q.y<.944f && Mathf.Abs(q.x)<.852f && Mathf.Abs(q.z)<.406f;
                }))continue;
                foreach(int j in part)
                {
                    var delta=mf.transform.worldToLocalMatrix*transforms[i]*mf.transform.localToWorldMatrix;
                    v[j]=delta.MultiplyPoint3x4(v[j]);
                    n[j]=delta.MultiplyVector(n[j]).normalized;
                    if(t.Length==v.Length)
                    {
                        var axis=delta.MultiplyVector(t[j]).normalized;
                        t[j]=new Vector4(axis.x,axis.y,axis.z,t[j].w);
                    }
                    moved[j]=i+1;counts[i]++;
                }
                break;
            }
            for(int k=0;k<ix.Length;k+=3)
                if(moved[ix[k]]!=moved[ix[k+1]]||moved[ix[k]]!=moved[ix[k+2]])
                    throw new InvalidOperationException("Crossed panel on "+name);
            if(moved.All(i=>i==0))throw new InvalidOperationException("Settee section "+name);
            var mesh=O.Instantiate(source);
            mesh.vertices=v;mesh.normals=n;
            if(t.Length==v.Length)mesh.tangents=t;
            mesh.RecalculateBounds();
            mesh.name="Lookout "+name;
            mf.sharedMesh=IslandDrive.Save(mesh,Supply+mesh.name+".asset");EditorUtility.SetDirty(mf);
        }
        if(counts[0]!=424 || counts[1]!=696)
            throw new InvalidOperationException("Veranda counts "+counts[0]+"/"+counts[1]);
        for(int i=0;i<2;i++)
        {
            seats[i].SetPositionAndRotation(destinations[i],ends[i]);
            EditorUtility.SetDirty(seats[i]);
        }
    }

    [MenuItem("Tide House/Refit/Sea-facing terrace")]
    public static void FitSeaSeats()
    {
        CheckHouse();
        var room=WaterHouse.Find("Tea room");
        var seats=new[]{room.Find("Terrace chaise"),room.Find("Terrace lounge")};
        // A clear centre path leaves the balcony slider, passes between
        // the seats and opens to both sides of the low reading table.
        var feet=new[]{V(-.427f,3.49f,-.382f),V(2.368f,3.49f,-.632f)};
        var face=new[]{Quaternion.Euler(0,169,0),Quaternion.Euler(0,191,0)};
        if(seats[0].forward.z>0)
            TurnSettees(seats,feet,face);
        for(int i=0;i<2;i++)
            if(Vector3.Distance(seats[i].position,feet[i])>.001f || Vector3.Dot(seats[i].forward,Vector3.back)<.97f)
                throw new InvalidOperationException("Terrace pose "+seats[i].position);
        // The lantern, shade, wick switch, cup and postcard stay registered
        // to the tabletop. There are no new sit prompts or network objects.
        Physics.SyncTransforms();
        foreach(var s in seats)
        {
            var c=s.GetComponentInChildren<BoxCollider>();
            if(!c || Mathf.Abs(c.bounds.min.y-3.495f)>.001f)
                throw new InvalidOperationException("Terrace feet");
            foreach(var corner in new[]{new Vector3(-.852f,0,.377f),new Vector3(.852f,0,.377f),
                                       new Vector3(-.852f,0,-.39f),new Vector3(.852f,0,-.39f)})
            {
                var p=s.TransformPoint(corner);
                if(p.x< -1.386f||p.x>3.305f||p.z>.413f)
                    throw new InvalidOperationException("Terrace wall "+p);
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("TIDE_VERANDA_OK two forward settees, centre aisle to tea table");
    }
}
