using System.Collections.Generic;
using JejuCozyLoft;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class TideHouse
{
    public static void CoastalTerns(Transform coast, JejuTimeWeatherController weather)
    {
        var feather=MarineMaterial("Coastal terns","Coastal terns");
        var surfaces=new List<Material>(weather.outdoorWeatherMaterials);
        if(!surfaces.Contains(feather))surfaces.Add(feather);
        weather.outdoorWeatherMaterials=surfaces.ToArray();
        if(coast.Find("Terns over the bay"))return;
        var positions=new List<Vector3>();
        var triangles=new List<int>();
        var colour=new List<Color>();
        var motion=new List<Vector2>();
        Color pearl=new Color(.84f,.86f,.82f), mantle=new Color(.51f,.58f,.60f);
        Color charcoal=new Color(.12f,.16f,.20f), bill=new Color(.58f,.35f,.23f);
        for(int bird=0;bird<4;bird++)
        {
            int Point(float x,float y,float z,Color tint)
            {
                positions.Add(V(x,y,z));colour.Add(tint);motion.Add(new Vector2(bird,Mathf.Clamp01((Mathf.Abs(x)-.07f)/.59f)));
                return positions.Count-1;
            }
            void Face(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            int neck=Point(0,.07f,.15f,pearl), head=Point(0,.082f,.23f,charcoal);
            int beak=Point(0,.054f,.34f,bill), tail=Point(0,.045f,-.18f,mantle), belly=Point(0,-.04f,.02f,pearl);
            for(int side=-1;side<=1;side+=2)
            {
                int chest=Point(side*.070f,.019f,.07f,pearl), cheek=Point(side*.044f,.045f,.19f,pearl);
                int hip=Point(side*.042f,.017f,-.15f,mantle), fork=Point(side*.096f,.048f,-.32f,pearl);
                Face(neck,chest,tail);Face(chest,hip,tail);Face(belly,hip,chest);Face(belly,chest,cheek);
                Face(neck,cheek,head);Face(head,cheek,beak);Face(hip,fork,tail);
                int wrist=Point(side*.31f,.100f,.105f,mantle), elbow=Point(side*.25f,.069f,-.084f,pearl);
                int outer=Point(side*.50f,.093f,.019f,mantle), primary=Point(side*.63f,.062f,-.106f,charcoal);
                int innerTip=Point(side*.52f,.082f,-.091f,charcoal);
                Face(chest,wrist,elbow);Face(chest,elbow,hip);Face(wrist,outer,elbow);
                Face(outer,innerTip,elbow);Face(outer,primary,innerTip);
            }
        }
        var mesh=SaveMesh("Bay tern flock",positions,triangles);
        mesh.SetColors(colour);mesh.SetUVs(0,motion);
        mesh.bounds=new Bounds(V(-5,8,-45),V(145,30,72));
        EditorUtility.SetDirty(mesh);
        Shape(coast,"Terns over the bay",mesh,feather);
        var rr=coast.Find("Terns over the bay").GetComponent<MeshRenderer>();
        rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=false;
    }
}
