using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

// Bake the sky in an equal-area projection, so small luminous points and
// filaments use conventional mip filtering even in a mirror. There are no
// particles fixed to the headset and no noise texture updates in Udon.
public static partial class TideHouse
{
    const string RiverAtlas = "Assets/TideHouse/Materials/Indigo current.png";

    static class ColdSky
    {
        const int Size = 2048;
        const float Radius = Size * .481f;
        static readonly Vector3 violet = new Vector3(.272f,.116f,.515f);
        static readonly Vector3 lagoon = new Vector3(.015f,.447f,.474f);
        static readonly Vector3 blue = new Vector3(.036f,.168f,.47f);
        static float Value(int x, int y)
        {
            unchecked {
                uint a = ((uint)x * 2166136261u) ^ ((uint)y * 2246822519u);
                a ^= a>>16; a *= 0x7FEB352Du; a ^= a>>15; a *= 0x846CA68Bu; a ^= a>>16;
                return (a & 0x00ffffff) * (1f/16777216f);
            }
        }
        static float Noise(float x,float y)
        {
            int a=FloorToInt(x), b=FloorToInt(y);
            x-=a; y-=b;
            float u=x*x*x*(x*(x*6f-15f)+10f);
            float v=y*y*y*(y*(y*6f-15f)+10f);
            float p=Value(a,b),q=Value(a,b+1);
            p+=(Value(a+1,b)-p)*u; q+=(Value(a+1,b+1)-q)*u;
            return p+(q-p)*v-.5f;
        }
        static float Dust(float x,float y, int octaves)
        {
            float sum=0, w=.94f;
            for(int j=0;j<octaves;j++){
                sum+=w*Noise(x,y);
                float u=1.724f*x+1.151f*y+87.2f;
                y=-1.151f*x+1.724f*y-32.4f;
                x=u; w*=.578f;
            }
            return sum;
        }
        static float Bell(float x)=>Exp(-x*x);
        static Vector3 Fog(float x,float z,out float weight)
        {
            var q=Max(0,1-x*x-z*z);
            var m=Sqrt(1+q);
            float u=(x*.917f-z*.399f)*m;
            float b=(z*.917f+x*.399f)*m;
            // One broad diagonal river with a second narrow stream beside
            // the dark lane. Shear the wisps before resolving the dust.
            float drift=Dust(5*u+3,6*b,5);
            float v=b+.423f*q-.055f+.068f*Sin(7*u+drift)+.121f*drift;
            float split=.061f*Sin(13*u+4*drift)+.019f*Sin(38*u-6*b);
            float a=Dust(9*u-4*v+drift,17*v-.82f*drift,6);
            float fleck=Dust(44*u+15*v+5*a,71*v-2*drift,4);
            float line=.18f+.46f*Bell(v*2.45f)+.34f*Bell((v+.04f*fleck)*8);
            float ridge=Bell((v+.036f+a*.049f)*7.4f);
            float lane=Bell((v-.041f+split*.51f+a*.049f+fleck*.023f)*29);
            float strand=Bell((v-.139f+split+.045f*fleck)*17.3f);
            float fibre=Max(0,.74f+.71f*a+.39f*fleck);
            float stars=(.61f+.39f*Bell((u-.47f)*2.9f));
            float gap=1-.81f*lane;
            weight=Clamp01(line*gap*(.96f+fleck+.41f*a));
            float hue=.5f+.5f*Sin(6*u+1.5f*drift+4*v);
            var dye=Vector3.Lerp(violet,lagoon,hue);
            var glow=Vector3.Lerp(blue,dye,.65f)*((line-.18f)*fibre*fibre*.53f);
            glow+=dye*((.19f*strand+.12f*ridge)*fibre);
            glow+=new Vector3(.311f,.393f,.476f)*(ridge*Pow(fibre,3)*.27f);
            glow+=new Vector3(.37f,.209f,.23f)*(.33f*strand*stars*stars);
            return glow*(gap*stars);
        }
        static byte Encode(float value)
        {
            float v=Min(1,Max(0,value));
            return (byte)RoundToInt(255*(v<.0031308f?12.92f*v:1.055f*Pow(v,1/2.4f)-.055f));
        }
        internal static Color32[] Plate()
        {
            var scene=new Vector3[Size*Size];
            var mass=new float[Size*Size];
            var px=new Color32[Size*Size];
            Parallel.For(0,Size,new ParallelOptions{MaxDegreeOfParallelism=4},y=>{
                float z=(y+.5f-Size*.5f)/Radius;
                for(int x=0;x<Size;x++){
                    float u=(x+.5f-Size*.5f)/Radius;
                    if(u*u+z*z>1.09f)continue;
                    int idx=y*Size+x;
                    scene[idx]=Fog(u,z,out mass[idx]);
                }
            });
            var rng=new System.Random(89651);
            float Dice()=>(float)rng.NextDouble();
            // Vary size and colour temperature independently. The broadest
            // halos live in the diffuse band, with a quiet foreground.
            for(int s=0;s<25310;s++)
            {
                float u=Dice()*(Size-48)+24, v=Dice()*(Size-48)+24;
                int x0=FloorToInt(u),y0=FloorToInt(v);
                float dust=mass[y0*Size+x0];
                float q=Dice();
                bool large=s<635;
                if(Dice()>.103f+1.31f*dust*dust)continue;
                float size=large?1.41f+1.32f*q:.55f+.55f*q;
                float light=large?.51f+.43f*Dice():.076f+.44f*Pow(Dice(),3);
                var color=Vector3.Lerp(new Vector3(.26f,.64f,.95f),new Vector3(.82f,.98f,1),Dice());
                if(Dice()>.83f)color=new Vector3(1,.702f,.425f);
                if(Dice()>.91f)color=new Vector3(.76f,.47f,.96f);
                int r=large?23:4;
                for(int y=y0-r;y<=y0+r;y++)
                for(int x=x0-r;x<=x0+r;x++){
                    float dx=x-u,dy=y-v;
                    float d=(dx*dx+dy*dy)/(size*size);
                    float amount=Exp(-d);
                    if(large){
                        amount+=.113f*Exp(-d*.065f);
                        if(q>.64f)amount+=.165f*Exp(-d*.09f)*Exp(-Abs(dx*dy)*.34f);
                    }
                    scene[y*Size+x]+=color*(light*amount);
                }
            }
            for(int i=0;i<px.Length;i++){
                var c=scene[i];px[i]=new Color32(Encode(c.x),Encode(c.y),Encode(c.z),255);
            }
            return px;
        }
        public static void Rebuild()
        {
            var texture=new Texture2D(Size,Size,TextureFormat.RGB24,false,true);
            try {
                texture.SetPixels32(Plate());texture.Apply(false,false);
                File.WriteAllBytes(RiverAtlas,texture.EncodeToPNG());
            } finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(RiverAtlas,ImportAssetOptions.ForceSynchronousImport);
            var im=(TextureImporter)AssetImporter.GetAtPath(RiverAtlas);
            im.mipmapEnabled=true;im.mipMapsPreserveCoverage=false;
            im.sRGBTexture=true;im.wrapMode=TextureWrapMode.Clamp;
            im.mipmapFilter=TextureImporterMipFilter.BoxFilter;
            im.filterMode=FilterMode.Trilinear;im.anisoLevel=1;
            im.maxTextureSize=Size;im.alphaSource=TextureImporterAlphaSource.None;
            im.textureCompression=TextureImporterCompression.CompressedHQ;
            var pc=im.GetPlatformTextureSettings("Standalone");
            pc.overridden=true;pc.maxTextureSize=Size;pc.format=TextureImporterFormat.BC7;
            pc.compressionQuality=60;
            im.SetPlatformTextureSettings(pc);
            im.SaveAndReimport();
        }
    }

    public static void FitIndigoCurrent()
    {
        var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/TideHouse/Materials/Underwater ceiling.mat");
        if(!water || !water.HasProperty("_StarWash"))throw new InvalidOperationException("Submerged surface shader required");
        ColdSky.Rebuild();
        var plate=AssetDatabase.LoadAssetAtPath<Texture2D>(RiverAtlas);
        if(!plate || plate.mipmapCount<8)throw new InvalidOperationException("Review water sky mips");
        water.SetTexture("_StarWash",plate);
        EditorUtility.SetDirty(water); AssetDatabase.SaveAssetIfDirty(water);
        Debug.Log("COLD_SKY "+plate.width+" px "+plate.mipmapCount+" levels "+plate.format);
    }
}
