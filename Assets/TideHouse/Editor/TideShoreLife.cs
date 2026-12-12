using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;

public static partial class TideHouse
{
    // Use the existing near and far villages. Place a smaller version of the loft's
    // waterfront in front of them, with breaks in the windbreaks facing the floating house.
    [MenuItem("Tide House/Fit seasonal Samyang shore")]
    public static void FitSharedCoast()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)return;
        var land=GameObject.Find(MainlandName).transform;
        if(land.Find("Gamsu coastal road"))return;
        var weather=Object.FindObjectOfType<JejuTimeWeatherController>();
        float Depth(float x)=>11.53f+.68f*Mathf.Sin(x*.092f);
        Vector3 Road(float x)=>V(x,3.28f+.084f*Mathf.Sin(x*.089f),-ShoreDepth(x)-Depth(x));
        var axis=Enumerable.Range(0,393).Select(i=>Road(193-i)).ToArray();
        var compact=Load<Mesh>(Root+"Editor/Samyang compact.asset");
        IslandDrive.Build(weather,land,Root+"Materials/",compact,axis,true);
        for(int i=0;i<weather.eastTrace.Length;i++)weather.eastTrace[i]=land.TransformPoint(weather.eastTrace[i]);
        for(int i=0;i<weather.westTrace.Length;i++)weather.westTrace[i]=land.TransformPoint(weather.westTrace[i]);
        var lots=land.GetComponentsInChildren<MeshFilter>();
        // Each existing rock or tree crown has three rings of eight vertices.
        // Keep the original rocks. Thin the windbreaks along the road and around the lamps.
        var windbreak=land.Find("Lava shelves and coastal windbreaks").GetComponent<MeshFilter>();
        var forest=Object.Instantiate(windbreak.sharedMesh);
        var v=forest.vertices;
        var keep=new bool[v.Length/24];
        for(int i=0;i<keep.Length;i++)
        {
            int k=i*24;
            Vector3 c=Vector3.zero;
            for(int j=0;j<8;j++)c+=v[k+j]/8;
            float d=-c.z-ShoreDepth(c.x);
            float width=0;
            for(int j=0;j<24;j++)width=Mathf.Max(width,Vector2.Distance(new Vector2(c.x,c.z),new Vector2(v[k+j].x,v[k+j].z)));
            bool rock=d<4.5f;
            keep[i]=rock || Mathf.Abs(c.x)>209 || d>Depth(c.x)+5+width;
            if(!keep[i]||rock)continue;
            // Taller wind-pruned silhouettes alternate with spreading broadleaf groups.
            float h=.76f+.49f*Mathf.PerlinNoise(c.x*.053f,c.z*.061f);
            if(i%4==1)h*=1.31f;
            for(int j=0;j<24;j++)
            {
                var q=v[k+j]-c;
                float tip=j>=16 ? (i%4==1?.27f:.82f) : 1f;
                v[k+j]=c+V(q.x*tip+q.y*.088f,q.y*h,q.z*tip);
            }
        }
        var tri=forest.triangles;
        forest.vertices=v;
        forest.triangles=Enumerable.Range(0,tri.Length/3).Where(i=>keep[tri[3*i]/24])
            .SelectMany(i=>new[]{tri[3*i],tri[3*i+1],tri[3*i+2]}).ToArray();
        forest.RecalculateNormals();forest.RecalculateBounds();
        windbreak.sharedMesh=IslandDrive.Save(forest,Root+"Materials/Coast windbreak gaps.asset");
        EditorUtility.SetDirty(windbreak);
        var grove=new IslandOrchard(true);
        var shore=new ReefMesh();
        Color metal=new Color(.26f,.28f,.27f,.45f),basalt=new Color(.132f,.154f,.16f,.45f);
        Color beacon=new Color(.96f,.82f,.51f,.08f);
        void Rod(Vector3 a,Vector3 b,float r,Color tint)=>shore.Tube(new[]{a,b},new[]{r,r},tint,tint,5);
        for(int i=0;i<22;i++)
        {
            float x=i*17.65f-186;
            Vector3 a=Road(x);
            Vector3 tangent=(Road(x+1)-Road(x-1)).normalized;
            var side=Vector3.Cross(tangent,Vector3.up).normalized;
            var lamp=a+side*3.51f;
            var arm=lamp+Vector3.up*(4.7f+.18f*Mathf.Sin(i*5.2f));
            Rod(lamp,arm,.066f,metal);Rod(arm,arm-side*1.08f,.055f,metal);
            Rod(arm-side*.71f,arm-side*1.39f,.155f,beacon);
            for(int j=0;j<2;j++)
            {
                if(j==1 && i%3==0)continue;
                float tx=x+(j==0?4.45f:10.7f)+.92f*Mathf.Sin(i*2.1f);
                Vector3 tree=LandPoint(tx,Depth(tx)+5.24f+j*2.2f+.82f*Mathf.Cos(i*.68f));
                if(!InsideVillage(tree,lots))
                    grove.Tree(tree-Vector3.up*.26f,5.2f+((i*3+j)%5)*.48f,(i+j)%3);
            }
        }
        for(int i=1;i<axis.Length;i++)
        {
            float x=axis[i].x;
            if(Mathf.Abs(x+53)<4)continue;
            if(i%3==0){
                var curb=axis[i]-IslandDrive.Inland(axis,i)*(IslandDrive.Kerb+.18f);
                Rod(curb,curb+Vector3.up*.73f,.058f,metal);
                Rod(curb+Vector3.up*.63f,curb+Vector3.up*.69f,.062f,beacon);
            }
        }
        grove.Finish(weather,land,Root+"Materials/");
        weather.seasonalHills=Load<Material>(Root+"Materials/Jeju coastal air.mat");
        WaterShape(land,"Gamsu shore lights and rail",shore.Save("Shore lanterns and seawall"),weather.seasonalHills);
        AssetDatabase.SaveAssetIfDirty(land.Find("Gamsu shore lights and rail").GetComponent<MeshFilter>().sharedMesh);
        UdonSharpEditorUtility.CopyProxyToUdon(weather);
        EditorUtility.SetDirty(weather);
        EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(weather));
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
