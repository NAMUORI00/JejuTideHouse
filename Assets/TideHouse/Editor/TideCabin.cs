using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using VRC.SDK3.Components;
using VRC.Udon;

public static partial class TideHouse
{
    static Mesh Rounded(string name,float width,float depth,float height,float rounding,float bevel)
    {
        var vs=new List<Vector3>();var ts=new List<int>();const int side=28;
        for(int ring=0;ring<4;ring++)
        {
            float inset=(ring==0 || ring==3)?bevel:0;
            float y=ring==0?0:ring==1?bevel:ring==2?height-bevel:height;
            for(int corner=0;corner<4;corner++)
            for(int j=0;j<7;j++)
            {
                float a=(90*corner+15*j)*Mathf.Deg2Rad;
                float x=(corner==0 || corner==3?1:-1)*(width/2-rounding)+(rounding-inset)*Mathf.Cos(a);
                float z=(corner<2?1:-1)*(depth/2-rounding)+(rounding-inset)*Mathf.Sin(a);
                vs.Add(V(x,y,z));
            }
        }
        for(int k=0;k<3;k++)for(int i=0;i<side;i++){
            int a=k*side+i,b=k*side+(i+1)%side;ts.AddRange(new[]{a,a+side,b,b,a+side,b+side});}
        for(int i=1;i<side-1;i++){ts.AddRange(new[]{side*3,side*3+i+1,side*3+i,0,i,i+1});}
        var mesh=SaveMesh(name,vs,ts);var uv=new List<Vector2>();
        foreach(var v in vs)uv.Add(new Vector2(v.x/width+.5f,v.z/depth+.5f));mesh.SetUVs(0,uv);return mesh;
    }
    static void Pad(string name,Vector3 foot,float w,float d,float h,Material mat,float yaw=0)
    {
        var t=Group(name,decor);t.localPosition=foot;t.localRotation=Quaternion.Euler(0,yaw,0);
        Shape(t,name,Rounded(name,w,d,h,Mathf.Min(.09f,d*.44f),Mathf.Min(h*.28f,.045f)),mat);
    }
}
