using System.Collections.Generic;
using JejuCozyLoft;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;

public static partial class TideHouse
{
    class ReefMesh
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        public readonly List<int> triangles=new List<int>();
        public readonly List<Color> colors=new List<Color>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<Vector2> data=new List<Vector2>();

        public void Add(Vector3 p,Color c,Vector2 tex){vertices.Add(p);colors.Add(c);uv.Add(tex);}
        public void Strip(int a,int b,int count)
        {
            for(int i=0;i<count;i++){
                int n=(i+1)%count;
                triangles.AddRange(new[]{a+i,b+i,a+n,a+n,b+i,b+n});
            }
        }
        public void Tube(Vector3[] points,float[] widths,Color start,Color end,int sides=6)
        {
            int first=vertices.Count;
            var axis=Vector3.Cross((points[1]-points[0]).normalized,Vector3.right);
            if(axis.sqrMagnitude<.02f)axis=Vector3.forward;
            for(int i=0;i<points.Length;i++){
                var dir=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                axis=Vector3.ProjectOnPlane(axis,dir).normalized;
                var other=Vector3.Cross(dir,axis);
                float u=i/(points.Length-1f);
                for(int j=0;j<sides;j++){
                    float a=2*Mathf.PI*j/sides;
                    Add(points[i]+widths[i]*(axis*Mathf.Cos(a)+other*Mathf.Sin(a)),Color.Lerp(start,end,u),new Vector2(0,u));
                }
                if(i>0)Strip(first+(i-1)*sides,first+i*sides,sides);
            }
        }
        public readonly List<Vector2> attachments=new List<Vector2>();
        public void Point(Vector3 center,float radius,float seed,Color tint,float heightOverRoot=-1f)
        {
            int n=vertices.Count;
            foreach(var q in new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)}){
                Add(center,tint,q);data.Add(new Vector2(radius,seed));
                attachments.Add(new Vector2(heightOverRoot,0));
            }
            triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        public Mesh Save(string name,float margin=0)
        {
            var mesh=SaveMesh(name,vertices,triangles);mesh.SetColors(colors);mesh.SetUVs(0,uv);
            if(data.Count>0)mesh.SetUVs(1,data);
            if(attachments.Count>0)mesh.SetUVs(2,attachments);
            var bounds=mesh.bounds;bounds.Expand(margin);mesh.bounds=bounds;
            return mesh;
        }
    }
    static Material MarineMaterial(string name,string shaderName)
    {
        var shader=Shader.Find("Tide House/"+shaderName);
        if(!shader||!shader.isSupported)throw new System.Exception("Missing shader "+shaderName);
        string path=Root+"Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;EditorUtility.SetDirty(m);return m;
    }
    static void WaterShape(Transform parent,string name,Mesh mesh,Material mat)
    {
        Shape(parent,name,mesh,mat);
        var renderer=parent.Find(name).GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    static Mesh MoonJelly()
    {
        var m=new ReefMesh();const int slices=64;
        var pearl=new Color(.40f,.88f,.97f,.18f);
        var lilac=new Color(.77f,.51f,.91f,.88f);
        for(int r=0;r<=13;r++)for(int j=0;j<slices;j++){
            float u=r/13f,a=j*Mathf.PI*2/slices;
            float radial=.33f*Mathf.Sin(.008f+u*1.70f)*(1+.045f*u*u*Mathf.Cos(a*16));
            var p=V(radial*Mathf.Cos(a),.218f*Mathf.Cos(u*1.70f)+.011f*u*u*Mathf.Cos(a*16),radial*Mathf.Sin(a));
            var tint=Color.Lerp(pearl,lilac,.34f*u);tint.a=.12f+.80f*Mathf.Pow(u,6);
            m.Add(p,tint,new Vector2(j/(float)slices,u));
            if(j==slices-1 && r>0)m.Strip((r-1)*slices,r*slices,slices);
        }
        for(int j=0;j<24;j++){
            float a=j*2*Mathf.PI/24;
            var strand=new Vector3[9];var widths=new float[9];
            for(int n=0;n<9;n++){
                float u=n/8f;float rad=.312f+.028f*u*Mathf.Sin(j+u*6)-.036f*u;
                strand[n]=V(rad*Mathf.Cos(a)+.040f*u*Mathf.Sin(6*u+j),-.023f-u*(.31f+.22f*(.5f+.5f*Mathf.Sin(j*3.6f))),rad*Mathf.Sin(a));
                widths[n]=Mathf.Lerp(.006f,.0012f,u);
            }
            m.Tube(strand,widths,new Color(.38f,.83f,.91f,.61f),new Color(.66f,.58f,.93f,.5f),4);
        }
        for(int arm=0;arm<4;arm++){
            float a=arm*Mathf.PI/2;var axis=V(Mathf.Cos(a),0,Mathf.Sin(a));var cross=V(-axis.z,0,axis.x);
            var petal=new Vector3[15];var rad=new float[15];
            for(int n=0;n<15;n++){
                float t=.28f+n/14f*(Mathf.PI*2-.56f);
                petal[n]=axis*(.085f-.052f*Mathf.Cos(t))+cross*(.042f*Mathf.Sin(t))+Vector3.up*.115f;rad[n]=.009f;
            }
            m.Tube(petal,rad,lilac,lilac);
            var oral=new Vector3[12];var sizes=new float[12];
            for(int n=0;n<12;n++){float u=n/11f;oral[n]=axis*(.044f+.062f*Mathf.Sin(u*8))+cross*(.039f*Mathf.Cos(u*7))+Vector3.down*u*.56f;sizes[n]=(.030f+.018f*Mathf.Sin(15*u))*(1-u*.91f);}
            m.Tube(oral,sizes,lilac,pearl);
        }
        return m.Save("Moon jelly bell and oral arms",5.6f);
    }
    // Leave clearance for the bell and the delayed tail, including the
    // strongest current over the 64 second cycle. The high point of the
    // basalt is at (12.12, -1.79, -5.43). Keep its silhouette clear.
    static Vector3[] JellyStations()=>new[]{
        V(10.60f,-2.32f,-4.36f), V(12.40f,-2.39f,-3.51f),
        V(11.02f,-1.77f,-7.30f), V(9.32f,-2.55f,-7.28f),
        V(14.31f,-1.95f,-4.63f), V(14.68f,-2.95f,-8.76f),
        V(9.76f,-1.59f,-5.08f), V(7.85f,-2.06f,2.42f)
    };

    [MenuItem("Tide House/Coast/Clear the jellyfish drift")]
    public static void ClearJellyDrift()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Open the water house");
        var swarm=JellyStations();
        var root=GameObject.Find("05 | Night reef").transform;
        for(int i=0;i<swarm.Length;i++){
            var body=root.Find("Drifting moon jelly "+(i+1));
            if(!body||body.GetComponentInChildren<Collider>(true)||
               !body.Find("Moon jelly").GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_Jelly").Equals(1f))
                throw new System.InvalidOperationException("Check reef rig "+i);
            if((body.localPosition-swarm[i]).sqrMagnitude<1e-9f)continue;
            body.localPosition=swarm[i];
            EditorUtility.SetDirty(body);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        }
    }

    static void ReefGarden(Transform root,Material corals,Material medusae,Material glints)
    {
        var jelly=MoonJelly();
        var swarm=JellyStations();
        for(int i=0;i<swarm.Length;i++){
            var body=In("Drifting moon jelly "+(i+1),swarm[i],71*i,root);
            body.localScale=Vector3.one*(.65f+.13f*(i*3%5));WaterShape(body,"Moon jelly",jelly,medusae);
        }
        var fan=new ReefMesh();var motes=new ReefMesh();
        var rand=new System.Random(781);
        float R()=> (float)rand.NextDouble();
        for(int cl=0;cl<12;cl++){
            float x=cl<3?13.4f+R()*1.4f:3f+19f*Mathf.Cos(cl*2.4f);
            float z=cl<3?-7.1f-R()*1.3f:16.2f*Mathf.Sin(cl*2.4f);
            var foot=V(x,BedHeight(x,z)-.075f,z);
            var axis=Quaternion.Euler(0,R()*180,0)*Vector3.right;
            var cross=Vector3.Cross(axis,Vector3.up);
            float scale=.56f+R()*.69f;
            if(cl%3==1){
                for(int i=0;i<7;i++){
                    var pos=foot+axis*((i%3-1)*.168f+R()*.09f)+cross*((i/3-1)*.158f+R()*.09f);
                    pos.y=BedHeight(pos.x,pos.z)-.035f;float rad=(.106f+.102f*R())*scale;int first=fan.vertices.Count;
                    Color ring=Color.Lerp(new Color(.64f,.41f,.21f,1),new Color(.72f,.44f,.28f,1),R());
                    float phase=R()*6;
                    for(int tier=0;tier<7;tier++){
                        float[] sizes={.30f,.39f,.63f,.94f,1,.68f,.029f};
                        float[] heights={0,.52f,.70f,.89f,1.06f,.85f,.78f};
                        for(int k=0;k<32;k++){
                            float a=2*Mathf.PI*k/32;
                            float fold=Mathf.Sin(a*8+phase);
                            var q=pos+rad*(axis*Mathf.Cos(a)+cross*Mathf.Sin(a))*sizes[tier]*(1+.065f*fold);
                            q.y+=rad*(heights[tier]+(tier>2?.074f*fold:0));
                            Color tint=tier==4?ring:Color.Lerp(new Color(.18f,.13f,.27f,.18f),ring,(tier/8f)*(.71f+.18f*fold));
                            fan.Add(q,tint,new Vector2(k/32f,tier/6f));
                        }
                        if(tier>0)fan.Strip(first+(tier-1)*32,first+tier*32,32);
                    }
                    for(int n=first;n<fan.vertices.Count;n++)fan.data.Add(new Vector2(Mathf.Max(0,fan.vertices[n].y-pos.y),0));
                    motes.Point(pos+Vector3.up*.83f*rad,.054f*scale,R()*60,ring,.83f*rad);
                }
                continue;
            }
            int firstBranch=fan.vertices.Count;
            Color tip=Color.Lerp(new Color(.33f,.58f,.38f,1),new Color(.49f,.52f,.30f,1),R());
            Color baseCol=Color.Lerp(new Color(.12f,.27f,.29f,.10f),tip,.22f);
            for(int branch=-3;branch<=3;branch++){
                float b=branch/3f;var mid=foot+(Vector3.up*(.34f+.12f*R())+axis*b*.23f)*scale;
                var end=foot+(Vector3.up*(.86f-.31f*b*b+.12f*R())+axis*b*.64f+cross*.08f*R())*scale;
                fan.Tube(new[]{foot,mid,end},new[]{.043f*scale,.025f*scale,.008f*scale},baseCol,tip);
                for(int fork=1;fork<=3;fork++){
                    var q=Vector3.Lerp(mid,end,fork*.22f);
                    var f=q+(axis*(.07f+.06f*R())*(fork%2==0?-1:1)+Vector3.up*(.14f+.10f*R())+cross*.045f)*scale;
                    fan.Tube(new[]{q,Vector3.Lerp(q,f,.58f)+axis*.025f,f},new[]{.014f*scale,.008f*scale,.002f},baseCol,tip,5);
                    motes.Point(f,.049f*scale,R()*40,tip,f.y-foot.y);
                }
            }
            for(int n=firstBranch;n<fan.vertices.Count;n++)fan.data.Add(new Vector2(Mathf.Max(0,fan.vertices[n].y-foot.y),0));
        }
        for(int i=0;i<135;i++){
            float x=7.5f+R()*10,z=-13+R()*15;var center=V(x,BedHeight(x,z)+.30f+R()*2.94f,z);
            motes.Point(center,.029f+.049f*R(),R()*60,Color.Lerp(new Color(.15f,.79f,.72f),new Color(.38f,.67f,.62f),R()));
        }
        WaterShape(root,"Sea fan colonies",fan.Save("Gorgonian garden",.95f),corals);
        WaterShape(root,"Suspended plankton",motes.Save("Plankton and luminous polyps",2.6f),glints);
    }
    static float BedHeight(float x,float z)
    {
        float offshore = new Vector2(x-TideLocalViews.DiveCenterX,z/TideLocalViews.DiveAspect).magnitude;
        float shelf = -4.72f+.24f*Mathf.Sin(x*.26f+z*.07f)*Mathf.Cos(z*.31f)+.11f*Mathf.Sin(z*.74f+x*.64f);
        return shelf - Mathf.SmoothStep(0,2.1f,Mathf.InverseLerp(23f,47f,offshore));
    }
    static void NightSeascape(JejuTimeWeatherController wx)
    {
        string atlasPath=Root+"Materials/Galactic dust.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(atlasPath);
        if(importer.maxTextureSize!=4096 || importer.npotScale!=TextureImporterNPOTScale.None || importer.wrapModeV!=TextureWrapMode.Clamp){
            importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapModeU=TextureWrapMode.Repeat;importer.wrapModeV=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
        }
        var guide=Load<Texture2D>(atlasPath);
        wx.skyboxMaterial.SetTexture("_StarryTex",guide);EditorUtility.SetDirty(wx.skyboxMaterial);
        var coral=MarineMaterial("Fluorescent sea fans","Living Reef");
        var jelly=MarineMaterial("Moon jelly tissue","Living Reef");jelly.SetFloat("_Jelly",1);jelly.enableInstancing=true;
        var points=MarineMaterial("Living pinlights","Sea Points");
        wx.submergedSurfaces=new[]{Load<Material>(Root+"Materials/Submerged shell sand.mat"),Load<Material>(Root+"Materials/Kelp canopy.mat"),Load<Material>(Root+"Materials/Silver schooling fish.mat"),Load<Material>(Root+"Materials/Depth haze.mat"),Load<Material>(Root+"Materials/Underwater ceiling.mat")};
        wx.reefGlow=coral;wx.jellyGlow=jelly;wx.planktonGlow=points;
        var motion=systems.GetComponentInChildren<TideMotion>();motion.sky=wx.skyboxMaterial;motion.reefGlow=coral;motion.plankton=points;motion.jellyGlow=jelly;
        UdonSharpEditorUtility.CopyProxyToUdon(motion);
        ReefGarden(Group("05 | Night reef"),coral,jelly,points);
        FishingLights(wx);
    }
}
