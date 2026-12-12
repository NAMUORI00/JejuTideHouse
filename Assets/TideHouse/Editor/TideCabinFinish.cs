using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public static class TideCabinFinish
{
        const string Out="Assets/TideHouse/Materials/";
        const int X=224, Y=112, Z=224;
        static readonly Vector3 Origin=new Vector3(-7,.125f,-8.5f);

        static T Save<T>(T value,string id) where T:UnityEngine.Object
        {
            var path=Out+id+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            value.name=id;
            if(!asset) { AssetDatabase.CreateAsset(value,path); return value; }
            EditorUtility.CopySerialized(value,asset);
            UnityEngine.Object.DestroyImmediate(value);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        // Rasterize triangles along their dominant axis. Clip the iteration
        // bounds before the loops since some terrain meshes extend for kilometres.
        static void Stamp(float[] field,Vector3 a,Vector3 b,Vector3 c)
        {
            var ab=b-a; var ac=c-a; var cross=Vector3.Cross(ab,ac);
            int w=Abs(cross.x)>Abs(cross.z)?0:2;
            if(Abs(cross.y)>Abs(cross[w])) w=1;
            if(Abs(cross[w])<.00001f)return;
            int u=(w+1)%3,v=(u+1)%3;
            var dim=new Vector3Int(X,Y,Z);
            var low=Vector3.Min(a,Vector3.Min(b,c));
            var high=Vector3.Max(a,Vector3.Max(b,c));
            if(high[w]<0 || low[w]>=dim[w])return;
            int x0=Max(0,FloorToInt(low[u])),x1=Min(dim[u]-1,FloorToInt(high[u]));
            int y0=Max(0,FloorToInt(low[v])),y1=Min(dim[v]-1,FloorToInt(high[v]));
            float inv=1/cross[w];
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float du=x+.5f-a[u],dv=y+.5f-a[v];
                float s=(du*ac[v]-dv*ac[u])*inv, t=(dv*ab[u]-du*ab[v])*inv;
                if(s<-.0001f||t<-.0001f||s+t>1.0001f)continue;
                int z=FloorToInt(a[w]+s*ab[w]+t*ac[w]);
                if(z<0||z>=dim[w])continue;
                int ix=w==2?x+X*(y+Y*z):w==1?y+X*(z+Y*x):z+X*(x+Y*y);
                field[ix]=1;
            }
        }
        static void Smooth(float[] src,float[] dest,int stride,int n)
        {
            int block=stride*n;
            for(int start=0;start<src.Length;start+=block)
            for(int c=0;c<n;c++){
                int low=c<1?0:stride, high=c==n-1?0:stride;
                int offset=start+c*stride;
                for(int i=offset;i<offset+stride;i++)
                    dest[i]=.25f*(src[i-low]+src[i+high]+2*src[i]);
            }
        }
        static Texture3D Contact(MeshRenderer[] renderers)
        {
            var volume=new Bounds(Origin+new Vector3(7,3.5f,7),new Vector3(14,7,14));
            var field=new float[X*Y*Z];
            var scratch=new float[field.Length];
            foreach(var r in renderers) {
                if(!r.enabled || !r.gameObject.activeInHierarchy || !volume.Intersects(r.bounds)
                   || r.bounds.size.sqrMagnitude<.0064f || r.bounds.size.sqrMagnitude>1100)continue;
                if(r.GetComponentInParent<VRC.SDKBase.VRC_Pickup>() || r.GetComponentInParent<Animator>())continue;
                bool moving=false;
                for(var tr=r.transform;tr;tr=tr.parent){
                    string label=tr.name.ToLowerInvariant();
                    if(label.Contains("pivot")||label.Contains("slider")||label.Contains("latch")||label.Contains("door")
                        ||label.Contains("curtain")||label.Contains("mirror")||label.Contains("pickup")
                        ||label.Contains("sash")||label.Contains("sliding")||label.Contains("foldingdoor")){moving=true;break;}
                }
                if(moving||r.GetComponentInParent<Rigidbody>()||r.GetComponentInParent<TideSlider>())continue;
                var f=r.GetComponent<MeshFilter>(); if(!f||!f.sharedMesh)continue;
                var mesh=f.sharedMesh; var verts=mesh.vertices;
                var matrix=r.localToWorldMatrix;
                for(int k=0;k<verts.Length;k++)verts[k]=(matrix.MultiplyPoint3x4(verts[k])-Origin)*16;
                var mats=r.sharedMaterials;
                for(int j=0;j<Min(mats.Length,mesh.subMeshCount);j++){
                    if(!mats[j] || mats[j].renderQueue>2450 || mesh.GetTopology(j)!=MeshTopology.Triangles)continue;
                    var ix=mesh.GetTriangles(j);
                    for(int i=0;i<ix.Length;i+=3)Stamp(field,verts[ix[i]],verts[ix[i+1]],verts[ix[i+2]]);
                }
            }
            for(int i=0;i<2;i++){
                Smooth(field,scratch,1,X);Smooth(scratch,field,X,Y);Smooth(field,scratch,X*Y,Z);
                var tmp=field;field=scratch;scratch=tmp;
            }
            var map=new Texture3D(X,Y,Z,TextureFormat.R8,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var bytes=new byte[field.Length];
            for(int i=0;i<field.Length;i++)bytes[i]=(byte)RoundToInt(255*field[i]);
            map.SetPixelData(bytes,0);map.Apply(false);
            return Save(map,"Cabin light field");
        }
        static Texture2D FinishMap()
        {
            const int n=512;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2};
            var channels=new Color32[n*n];
            float Fold(float x,float y){
                float u=x+.21f*Sin(2*y+x)+.082f*Sin(y*4-3*x);
                float v=y+.14f*Cos(2*x+3*y)+.052f*Cos(7*x-y);
                float f=Sin(5*v+2*u)*.14f+Sin(9*v-u)*.095f+Sin(16*v+u*3)*.035f;
                return f*(.69f+.30f*Cos(x*2-y))+.084f*Sin(4*u+2*v)+.075f*Sin(7*u-3*v);
            }
            const float step=2*PI/n;
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=i*step,y=j*step;
                float warp=y+.061f*Sin(2*x+y)+.017f*Sin(5*x+2*y)+.01f*Cos(7*x-5*y);
                float line=.14f*Sin(17*warp+Sin(x+4*y))+.10f*Cos(33*warp+x)+.05f*Sin(68*warp-x*2)+.08f*Cos(5*y-x);
                float fold=Fold(x,y);
                channels[j*n+i]=new Color(.5f+line,.5f+fold,.5f+6*(fold-Fold(x+step,y)),.5f+6*(fold-Fold(x,y+step)));
            }
            tex.SetPixels32(channels);tex.Apply(true);
            return Save(tex,"Cabin woven grain");
        }

        public static void Fit()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=TideHouse.ScenePath)throw new Exception("Open Tide House");
            var shader=Shader.Find("Tide House/Interior finish");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Cabin shader");
            var inside=GameObject.Find("01 | House on the water");
            var renderers=inside.GetComponentsInChildren<MeshRenderer>(true);
            var field=Contact(renderers);
            var pattern=FinishMap();
            var woven=AssetDatabase.LoadAssetAtPath<Material>(Out+"Handwoven ramie.mat");
            if(woven){
                woven.SetTexture("_ContactField",field);woven.SetTexture("_TouchMap",pattern);
                EditorUtility.SetDirty(woven);AssetDatabase.SaveAssetIfDirty(woven);
            }
            var originals=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m && m.shader.name=="Standard" && m.renderQueue==2000 && !m.IsKeywordEnabled("_EMISSION")).Distinct();
            var cabinetSet=new HashSet<string>{"Cabinet oak","Pale cedar","Walnut","Oiled larch","Celadon siding","Mineral composite"};
            var seats=new HashSet<string>{"Seaweed linen","Oat linen","Indigo wool","Flax voile"};
            var finishes=new Dictionary<Material,Material>();
            foreach(var source in originals){
                var id=source.name;
                bool fabric=seats.Contains(id);
                if(!fabric&&!cabinetSet.Contains(id)) continue;
                var copy=new Material(source){name="Cabin - "+id};
                copy.shader=shader;
                copy.shaderKeywords=new[]{"_NORMALMAP","_METALLICGLOSSMAP","_OCCLUSIONMAP"}
                    .Where(k=>copy.GetTexture(k=="_NORMALMAP"?"_BumpMap":k=="_METALLICGLOSSMAP"?"_MetallicGlossMap":"_OcclusionMap")).ToArray();
                copy.SetTexture("_ContactField",field);copy.SetTexture("_TouchMap",pattern);
                copy.SetFloat("_Woven",fabric?1:0);
                var tone=fabric?new Vector4(1.35f,1.41f,1.39f,.08f):new Vector4(1.058f,1.124f,1.16f,.124f);
                if(id=="Indigo wool")tone=new Vector4(1.52f,1.92f,2.14f,.052f);
                if(id=="Seaweed linen")tone=new Vector4(1.14f,1.65f,1.81f,.05f);
                if(id=="Flax voile")tone=new Vector4(.96f,1.00f,1.07f,.028f);
                copy.SetVector("_Balance",tone);
                copy.SetVector("_Settings",fabric?new Vector4(.89f,.956f,.219f,.115f):new Vector4(.83f,.583f,.39f,.021f));
                copy.SetVector("_Finish",fabric?new Vector4(.255f,.39f,.014f,.029f):new Vector4(.21f,.097f,0,0));
                finishes[source]=IslandDrive.Save(copy,Out+copy.name+".mat");
            }
            int total=0;
            foreach(var r in renderers){
                if(r.GetComponentInParent<Rigidbody>()||r.GetComponentInParent<VRC.SDKBase.VRC_Pickup>())continue;
                var m=r.sharedMaterials;
                bool changed=false;
                for(int n=0;n<m.Length;n++)if(m[n]&&finishes.TryGetValue(m[n],out var improved)){
                    m[n]=improved;changed=true;
                }
                if(changed){
                    r.sharedMaterials=m;
                    EditorUtility.SetDirty(r);
                    if(PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    total++;
                }
            }
            Debug.Log("CABIN CONTACT materials="+finishes.Count+" renderers="+total);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        }
}
