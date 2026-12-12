using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using static UnityEngine.Mathf;

public static partial class TideHouse{
    public static void RenewLampBearings(){
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Select the coastal scene");
        var wx=UnityEngine.Object.FindObjectOfType<JejuCozyLoft.JejuTimeWeatherController>();
        if(!wx||!wx.fixedNight||!wx.fleetSea)throw new System.InvalidOperationException("Sea finish required");
        var inlet=ShoreDistrict.Bearings();
        if(wx.fleetSea.GetTexture("_Inlet")!=inlet||inlet.width!=2048||inlet.height!=2)
            throw new System.InvalidOperationException("Unexpected harbour texture");
    }
    sealed partial class ShoreDistrict {
        // Store the real light on either side of a sight line. Texels contain
        // positions, never interpolated positions for fictitious lamps.
        public static Texture2D Bearings()
        {
            var lamps=new List<Vector4>();
            for(int j=0;j<22;j++)lamps.Add(Source(j));
            float Angle(Vector4 p)=>p.x/Sqrt(p.x*p.x+p.y*p.y);
            var ordered=lamps.OrderBy(Angle).ToArray();
            const int width=2048;
            var field=new Texture2D(width,2,TextureFormat.RGBAHalf,false,true){
                name="Inlet bearings",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            int index=1;
            for(int k=0;k<width;k++){
                float heading=(k+.5f)*2/width-1;
                while(index<ordered.Length-1&&Angle(ordered[index])<heading)index++;
                field.SetPixel(k,0,(Color)ordered[index-1]);
                field.SetPixel(k,1,(Color)ordered[index]);
            }
            field.Apply(false,true);
            return IslandDrive.Save(field,Dir+"Inlet bearings.asset");
        }
        static Vector4 Source(int j)
        {
            float x=j*17.65f-186;
            var o=Road(x)+ToSea(x)*2.463f+Vector3.up*(4.622f+.18f*Sin(j*5.2f));
            return new Vector4(o.x,o.z,j%4==1?.946f:.128f,.936f+.128f*Cos(j*19.29f));
        }
        readonly List<Vector3> stars=new List<Vector3>();
        readonly List<Vector4> radii=new List<Vector4>();
        readonly List<Color32> glints=new List<Color32>();
        readonly List<int> quads=new List<int>();
        void Glimmer(Vector3 p,float size,float strength,Color tint){
            int k=stars.Count;
            for(int i=0;i<4;i++){
                stars.Add(p);glints.Add(tint);
                radii.Add(new Vector4(i==0||i==3?-1:1,i<2?-1:1,size,strength));
            }
            quads.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        void Lamps(){
            // A radial lookup keeps the cost of a lamp path independent of the number
            // of poles, with no additional forward lights or camera render targets.
            var bearings=new List<Vector4>();
            for(int j=0;j<22;j++){
                float x=j*17.65f-186;
                var o=Road(x)+ToSea(x)*2.463f+up*(4.622f+.18f*Sin(j*5.2f));
                bool cool=j%4==1;
                float k=.936f+.128f*Cos(j*19.29f);
                Glimmer(o,1.997f,k*.873f,cool?Ink(205,227,242):Ink(255,183,84));
                bearings.Add(Source(j));
            }
            // Existing recessed alley lanterns are encoded as small luminous faces.
            var lanes=island.Find("Seolchon inland roads").GetComponent<MeshFilter>().sharedMesh;
            var v=lanes.vertices;var c=lanes.colors;
            var marks=new List<Vector3>();
            for(int j=0;j<v.Length;j++){
                if(RoundToInt(c[j].r*16)!=VillageSurface.Bulb)continue;
                var p=v[j];
                if(marks.Any(q=>(p-q).sqrMagnitude<1.77f))continue;
                marks.Add(p);Glimmer(p-up*.064f,1.36f,.49f,Ink(255,178,97));
                Spot(p,6.49f,0,.51f,.087f);
            }
            var water=weather.fleetSea;
            if(!water||!water.HasProperty("_Inlet"))throw new System.Exception("Night coast sea required");
            water.SetTexture("_Inlet",Bearings());EditorUtility.SetDirty(water);AssetDatabase.SaveAssetIfDirty(water);
            var pin=new Mesh{name="Town lamplight"};
            pin.SetVertices(stars);pin.SetUVs(0,radii);pin.SetColors(glints);pin.SetTriangles(quads,0);
            var b=pin.bounds;b.Expand(6);pin.bounds=b;
            var mat=IslandDrive.Save(new Material(Shader.Find("Tide House/Inlet haze")){name="Sheltered street lights"},Dir+"Sheltered street lights.mat");
            AddWeather(mat);Put("Town lamplight",pin,mat);
            Debug.Log("ISLAND LIGHTS "+bearings.Count+" shore "+marks.Count+" inland "+(stars.Count/4)+" in one pass");
        }
    }
}
