using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
public static partial class TideHouse{
    sealed partial class ShoreDistrict{
        // A small spatial index keeps trunks and shrubs off the pavement, retaining
        // walls, roof outlines, car lanes and the walking route to the jetty.
        sealed class Clearances{
            readonly Dictionary<Vector2Int,List<Vector3>> cells=new Dictionary<Vector2Int,List<Vector3>>();
            static Vector2Int Key(Vector2 v)=>new Vector2Int(FloorToInt(v.x/8),FloorToInt(v.y/8));
            public void Mark(Vector3 q,float r){
                var k=Key(Map(q));q.y=r;
                if(!cells.TryGetValue(k,out var box))cells.Add(k,box=new List<Vector3>());
                box.Add(q);
            }
            public bool Fits(Vector3 p,float radius){
                var xz=Map(p);var index=Key(xz);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    if(cells.TryGetValue(index+new Vector2Int(i,j),out var others))
                        foreach(var q in others){
                            float size=q.y+radius;
                            if((Map(q)-xz).sqrMagnitude<size*size)return false;
                        }
                }
                return true;
            }
            public void Reserve(MeshFilter f){
                var mesh=f.sharedMesh;
                var v=mesh.vertices;var t=mesh.triangles;
                for(int k=0;k<t.Length;k+=3){
                    var a=v[t[k]];var b=v[t[k+1]];var c=v[t[k+2]];
                    int u=Max(1,CeilToInt((Map(b)-Map(a)).magnitude/.69f));
                    int v0=Max(1,CeilToInt((Map(c)-Map(a)).magnitude/.69f));
                    int count=Max(u,v0);
                    for(int i=0;i<=count;i++)for(int j=0;j<=count-i;j++){
                        Mark(a+((b-a)*i+(c-a)*j)/count,.438f);
                    }
                }
            }
        }
        // Remove only the old crown sets. Retain every boulder, crop terrace,
        // upland cottage and pylon. The original meshes are left on disk.
        void ClearTrees(Transform node,bool low){
            var f=node.GetComponent<MeshFilter>();
            var src=f.sharedMesh;var v=src.vertices;var n=src.normals;
            var t=src.triangles;var c=src.colors;var uv=src.uv;
            var keep=new List<int>();
            var remap=new Dictionary<int,int>();
            var vn=new List<Vector3>();var nn=new List<Vector3>();
            var cn=new List<Color>();var un=new List<Vector2>();
            var samples=new List<Vector3>();
            if(low){
                if(v.Length%24!=0)throw new Exception("Check volcanic shore");
                for(int i=0;i<v.Length;i+=24){
                    var q=Vector3.zero;
                    for(int j=i;j<i+8;j++)q+=v[j]*.125f;
                    samples.Add(q);
                }
            }
            for(int i=0;i<t.Length;i+=3){
                Vector3 p=low?samples[t[i]/24]:(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;
                float inland=-p.z-ShoreDepth(p.x);
                if(low?inland>=4.5f:inland<37)continue;
                for(int j=i;j<=i+2;j++){
                    int k=t[j];
                    if(!remap.TryGetValue(k,out int id)){
                        id=vn.Count;remap.Add(k,id);vn.Add(v[k]);nn.Add(n[k]);cn.Add(c[k]);un.Add(uv[k]);
                    }
                    keep.Add(id);
                }
            }
            if(low?keep.Count<23000:t.Length-keep.Count!=12320*3)throw new Exception("Rock and pine boundary moved: "+node.name+" "+keep.Count);
            var m=new Mesh{name=low?"Lava shelves":"Fields and upper terraces"};
            if(vn.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(vn);m.SetTriangles(keep,0);m.SetNormals(nn);m.SetColors(cn);m.SetUVs(0,un);
            f.sharedMesh=IslandDrive.Save(m,Dir+m.name+".asset");EditorUtility.SetDirty(f);
        }
        readonly Clearances landUse=new Clearances();
        readonly Clearances trees=new Clearances();
        readonly List<Vector3> crowns=new List<Vector3>();
        readonly List<int> sprigs=new List<int>();
        readonly List<Vector2> atlas=new List<Vector2>();
        readonly List<Vector2> crossAxis=new List<Vector2>();
        readonly List<Color32> pigments=new List<Color32>();
        int pines,bushes,camellia,buds;
        bool Free(Vector3 p,float width,float gap){
            if(Abs(p.x+53)<6f+width&&-p.z-ShoreDepth(p.x)<31)return false;
            foreach(var site in plan)if(site.Boundary(p)<width)return false;
            return landUse.Fits(p,width*.64f)&&trees.Fits(p,gap);
        }
        void Plant(Vector3 p,float h,bool shrub,bool pine){
            float width=h*(shrub?Roll(1.38f,2.11f):pine?Roll(.961f,1.37f):Roll(.88f,1.32f));
            float wind=PerlinNoise(p.x*.043f+58,p.z*.047f+62);
            float region=PerlinNoise(p.x*.075f+25,p.z*.076f+3);
            float side=width*.417f*h/(h+.58f);
            if(!Free(p,side,shrub?.335f:h*.167f))return;
            if(shrub)bushes++;else if(pine)pines++;else camellia++;
            trees.Mark(p,shrub?.32f:h*.143f);
            Vector3 q=On(p);
            Spot(q,Max(1.36f,width*.82f),shrub?.36f:.82f,0,0);
            var tint=new Color(.49f*region+.51f*Roll(),.44f*wind+.56f*Roll(),shrub?.162f:Roll(.49f,.96f),Roll());
            float u0=pine?.004f:.504f;
            var foot=q-up*Min(.353f,.119f*h);
            var drift=DirX(-.347f+.68f*(wind-.485f)+Roll(-.357f,.377f))*h*(.04f+.184f*wind);
            var top=foot+up*h+drift;
            var dir=DirX(Roll(.03f,PI));
            for(int j=0;j<2;j++){
                var axis=j==0?dir:Vector3.Cross(dir,up);
                var dx=axis*width*(j==0?.5f:.39f);
                int k=crowns.Count;
                float bend=Roll(-.107f,.108f)*h;
                crowns.Add(foot-dx);crowns.Add(foot+dx);crowns.Add(top+dx+up*bend);crowns.Add(top-dx-up*bend);
                for(int l=0;l<4;l++){
                    atlas.Add(new Vector2(u0+(l==1||l==2?.492f:0),l>=2?.998f:.002f));
                    pigments.Add(tint);crossAxis.Add(Map(axis));
                }
                sprigs.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
        }


        void Groves(){
            ClearTrees(island.Find("Lava shelves and coastal windbreaks"),true);
            ClearTrees(island.Find("Hill hamlets and black pines"),false);
            landUse.Reserve(island.Find("Gamsu coastal road").GetComponent<MeshFilter>());
            landUse.Reserve(island.Find("Seolchon inland roads").GetComponent<MeshFilter>());
            var orchard=new IslandOrchard(true){coastalSprays=true};
            // Loose rows along the inner kerb, with room for the fishing quay and
            // individual sightlines to the coastal settlement through the crowns.
            for(int i=0;i<22;i++){
                float x=-186+i*17.65f;
                var lamp=Road(x)+ToSea(x)*3.51f;
                landUse.Mark(lamp,1.25f);
                for(int j=0;j<4;j++){
                    float tx=x+(j==0?4.58f:j==1?11.48f:Roll(-2.5f,7.25f))+Roll(-1.46f,1.46f);
                    float gap=j<2?Roll(5.63f,8.93f):Roll(11.72f,31.8f);
                    var p=Road(tx)-ToSea(tx)*gap;
                    float h=Roll(4.18f,7.59f);
                    int species=(i+(j==0?0:j+1))%3;
                    if(!Free(p,h*.457f,h*.432f))continue;
                    var ground=On(p);
                    orchard.Tree(ground-up*.22f,h,species);buds++;
                    trees.Mark(ground,h*.422f);Spot(ground,h*.73f,.762f,0,0);
                }
            }
            for(int i=0;i<317;i++){
                float x=Roll(-415,410);
                float d=Roll(13,77);
                if(Abs(x)<230&&(d<20||d>63))continue;
                float field=PerlinNoise(x*.046f+109,d*.067f-18f);
                int count=Clamp((int)(field*29)-5,1,24);
                for(int j=0;j<count;j++){
                    float a=j*2.399963f+Roll(-.47f,.47f);
                    float xx=x+Sin(a)*Sqrt(j)*Roll(2.114f,4.752f),depth=d+Cos(a)*Sqrt(j)*Roll(1.84f,3.5f);
                    if(depth<12||(depth>61&&Abs(xx)<253))continue;
                    bool pine=Roll()<(depth>47?.61f:.442f);
                    Plant(LandPoint(xx,depth),Roll(3.3f,8.27f)*(pine?1.17f:1f),false,pine);
                }
            }
            foreach(float x0 in new[]{-129f,-109f,-58f,-28f,58f,147f,176f}){
                for(int i=0;i<33;i++){
                    float x=x0+Roll(-9.72f,9.72f);
                    var q=Road(x)-ToSea(x)*Roll(6.331f,16.26f);
                    Plant(q,Roll(3.7f,7.7f),false,true);
                }
            }
            for(int i=0;i<1016;i++){
                float x=Roll(-248,257);
                float d=Roll(16,56);
                var q=LandPoint(x,d);
                Plant(q,Roll(.79f,2.61f),true,false);
            }
            var m=new Mesh{name="Salt wind pines"};
            if(crowns.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(crowns);m.SetColors(pigments);m.SetUVs(0,atlas);m.SetUVs(1,crossAxis);m.SetTriangles(sprigs,0);
            var b=m.bounds;b.Expand(.4f);m.bounds=b;
            var finish=new Material(Shader.Find("Jeju/Maritime woodland")){name="Northern pines"};
            finish.mainTexture=Load<Texture2D>(Dir+"jeju_evergreen_atlas.png");
            if(!finish.mainTexture||pines<110||buds<13)throw new Exception("Missing shade, pines="+pines+" crown="+buds);
            finish=IslandDrive.Save(finish,Dir+"Northern pines.mat");weather.islandWoodland=finish;AddWeather(finish);
            Put("Salt wind pines",m,finish);
            var row=island.Find("Cherry, ginkgo and maple");
            var f=row.GetComponent<MeshFilter>();var r=row.GetComponent<MeshRenderer>();
            var seasonal=new Material(Shader.Find("Jeju/Seasonal Branches")){name="Spring streets"};
            seasonal.mainTexture=Load<Texture2D>(Dir+"jeju_tree_leaves_alpha.png");
            if(!seasonal.mainTexture)throw new Exception("Leaf alpha atlas missing");
            seasonal.SetFloat("_Distant",0);
            seasonal.SetVector("_Canopy",new Vector4(.24f,1,0,0));
            r.sharedMaterial=weather.seasonalCrown=IslandDrive.Save(seasonal,Dir+"Spring streets.mat");
            f.sharedMesh=IslandDrive.Save(orchard.CanopyMesh(),Dir+"Crown sprays.asset");
            EditorUtility.SetDirty(f);EditorUtility.SetDirty(r);
            Debug.Log("WINDBREAK cherry ginkgo maple="+buds+" pines="+pines+" evergreen="+camellia+" scrub="+bushes);
        }
    }
}
