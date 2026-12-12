using UnityEngine;
using UnityEditor;
using System;

public static partial class TideHouse
{
    // A periodic field of travelling waves refracted onto a horizontal receiver.
    // The density of the projected samples, not an outline of the waves, is the
    // light distribution. Four sub-samples per axis keep the result smooth in VR.
    static Texture2D RefractedTiles()
    {
        const string path=Root+"Materials/Refracted wave field.asset";
        const int n=384, fine=n*4;
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(tex && tex.width==n && tex.name=="Refracted wave field")return tex;
        float[] Track(int seed,float gain)
        {
            int[] east={3,1,-4,5,5,-3,7,9,-1,7,-9,13,14,-6,4,17,-18,11,20,25};
            int[] north={1,4,3,0,-3,6,3,-5,9,8,3,6,-1,13,15,-6,1,16,13,-11};
            var random=new System.Random(seed);
            var times=new float[east.Length][];
            var ux=new float[east.Length];
            var uy=new float[east.Length];
            for(int k=0;k<east.Length;k++){
                float freq=Mathf.Sqrt(east[k]*east[k]+north[k]*north[k]);
                float mag=gain*n/(6.2831853f*freq)*Mathf.Lerp(1f,.38f,Mathf.InverseLerp(8,27,freq));
                float phase=(float)random.NextDouble()*6.2831853f;
                ux[k]=mag*east[k]/freq;uy[k]=mag*north[k]/freq;
                times[k]=new float[fine];
                for(int j=0;j<fine;j++)times[k][j]=Mathf.Cos(6.2831853f*j/fine+phase);
            }
            var index=new int[east.Length];
            var energy=new float[n*n];
            for(int y=0;y<fine;y++){
                for(int k=0;k<index.Length;k++)index[k]=((y*north[k])%fine+fine)%fine;
                for(int x=0;x<fine;x++){
                    float u=x*.25f,v=y*.25f;
                    for(int k=0;k<index.Length;k++){
                        float c=times[k][index[k]];
                        u+=c*ux[k];v+=c*uy[k];
                        int tick=index[k]+east[k];
                        index[k]=tick<0?tick+fine:tick>=fine?tick-fine:tick;
                    }
                    int xo=Mathf.FloorToInt(u),yo=Mathf.FloorToInt(v);
                    float fu=u-xo,fv=v-yo;
                    xo=(xo+n)%n;yo=(yo+n)%n;
                    int xn=(xo+1)%n,yn=(yo+1)%n;
                    energy[yo*n+xo]+=(1-fu)*(1-fv);
                    energy[yo*n+xn]+=fu*(1-fv);
                    energy[yn*n+xo]+=(1-fu)*fv;
                    energy[yn*n+xn]+=fu*fv;
                }
            }
            var outflow=new float[n*n];
            for(int i=0;i<outflow.Length;i++){
                float e=energy[i]/16f;
                outflow[i]=1f-Mathf.Exp(-.38f*Mathf.Max(0,e-.53f));
            }
            return outflow;
        }
        float[] a=Track(264,.31f), b=Track(114,.356f);
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(a[i],b[i],0,1);
        if(!tex){
            tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
            AssetDatabase.CreateAsset(tex,path);
        }
        tex.name="Refracted wave field";
        tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;
        tex.anisoLevel=3;tex.SetPixels32(pixels);tex.Apply(true,false);
        EditorUtility.SetDirty(tex);
        return tex;
    }
}
