using System.Collections.Generic;
using UnityEngine;
public static partial class TideHouse
{
    static void Fittings()
    {
        var vs=new List<Vector3>();var tris=new List<int>();var white=new List<int>();var rust=new List<int>();
        for(int i=0;i<48;i++)for(int j=0;j<10;j++){
            float a=i*2*Mathf.PI/48,b=j*2*Mathf.PI/10,r=.228f+.053f*Mathf.Cos(b);
            vs.Add(V(.053f*Mathf.Sin(b),r*Mathf.Cos(a),r*Mathf.Sin(a)));
            int t=i*10+j,u=((i+1)%48)*10+j,v=i*10+(j+1)%10,w=((i+1)%48)*10+(j+1)%10;
            var ids=new[]{t,u,v,v,u,w};tris.AddRange(ids);((i+2)%12<4?white:rust).AddRange(ids);}
        var ring=SaveMesh("Life ring",vs,tris);ring.subMeshCount=2;ring.SetTriangles(rust,0);ring.SetTriangles(white,1);
        var hook=In("Marine rescue ring",V(3.424f,1.96f,2.49f));Shape(hook,"Canvas life ring",ring,red);
        hook.GetChild(0).GetComponent<Renderer>().sharedMaterials=new[]{red,ivory};
        Rod(hook,"Hanger",V(-.123f,.235f,0),V(.04f,.235f,0),.016f,brass);
        foreach(float side in new[]{-1,1}){
            var q=V(side*6.08f,.663f,-8.17f);
            Rod(cabin,"Mooring cleat foot",q,q+Vector3.up*.06f,.069f,dark);
            Rod(cabin,"Mooring cleat",q+V(0,.082f,-.115f),q+V(0,.082f,.115f),.023f,brass);}
        foreach(var q in new[]{V(2.84f,5.21f,4.50f),V(-.64f,5.09f,4.50f),V(-1.73f,2.47f,4.49f),V(2.57f,2.67f,2.36f)}){
            Rod(decor,"Wall sconce plate",q+Vector3.forward*.050f,q+Vector3.forward*.10f,.070f,brass);
            Ell(decor,"Opal wall light",q,V(.16f,.178f,.15f),amber);}
    }
}
