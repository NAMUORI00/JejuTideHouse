using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UdonSharpEditor;
using VRC.Udon;
public static partial class TideHouse
{
    static Transform schoolA,schoolB;
    static Mesh Weed()
    {
        var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();
        for(int blade=0;blade<8;blade++){
            float a=blade*2.39996f;
            var radial=V(Mathf.Cos(a),0,Mathf.Sin(a));var side=V(-radial.z,0,radial.x);
            float height=.62f+.31f*(.5f+.5f*Mathf.Sin(5.21f*blade+.7f));
            int first=v.Count;
            for(int j=0;j<=14;j++){
                float u=j/14f;
                float bend=.045f+.27f*u*u+.065f*Mathf.Sin(3.9f*u+a)*u;
                var spine=radial*bend+Vector3.up*(u*height-.10f*u*u*u)+side*(.075f*Mathf.Sin(4.3f*u+a)*u);
                float twist=.49f*Mathf.Sin(a+4*u);
                var across=side*Mathf.Cos(twist)+radial*Mathf.Sin(twist);
                float width=(.008f+.069f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),.88f))*(.79f+.22f*Mathf.Sin(a+u*12));
                if(j==14)width=.002f;
                for(int col=-1;col<=1;col++){
                    var p=spine+across*(col*width);
                    p+=radial*((col==0?.011f:-.007f)*Mathf.Sin(u*Mathf.PI));
                    v.Add(p);uv.Add(new Vector2(col,u));
                }
                if(j==0)continue;
                for(int col=0;col<2;col++){
                    int k=first+j*3+col;
                    tri.AddRange(new[]{k-3,k-2,k,k-2,k+1,k});
                }
            }
        }
        var mesh=SaveMesh("Laminaria fronds",v,tri);mesh.SetUVs(0,uv);
        var bounds=mesh.bounds;bounds.Expand(1.6f);mesh.bounds=bounds;return mesh;
    }
    static Mesh FishGroup(string name,int count,float seed)
    {
        var v=new List<Vector3>();var tr=new List<int>();var colors=new List<Color>();
        var individual=new List<Vector4>();var bodyAxis=new List<Vector2>();
        float[] sections={-.150f,-.127f,-.083f,-.028f,.032f,.089f,.132f,.158f};
        float[] radii={.008f,.013f,.030f,.050f,.054f,.041f,.024f,.005f};
        const int sides=10;
        var dorsum=new Color(.12f,.29f,.31f,1);var silver=new Color(.49f,.60f,.55f,1);
        var belly=new Color(.66f,.70f,.62f,1);var fin=new Color(.27f,.38f,.35f,.1f);
        for(int i=0;i<count;i++){
            float radius=Mathf.Sqrt(i)*.33f,angle=i*2.4f+seed;
            var center=V(Mathf.Cos(angle)*radius,Mathf.Sin(angle*3.4f)*.33f,Mathf.Sin(angle)*radius);
            var yaw=Quaternion.Euler(0,13f*Mathf.Sin(angle),4f*Mathf.Cos(angle));
            float scale=.84f+.18f*Mathf.Sin(angle*2.71f);
            var signature=new Vector4(center.x,center.y,center.z,Mathf.Repeat(angle,2*Mathf.PI));
            void Point(Vector3 pt,Color color,float flank=2f){
                v.Add(center+yaw*(pt*scale));colors.Add(color);
                individual.Add(signature);bodyAxis.Add(new Vector2(pt.x,flank));
            }
            int start=v.Count;
            for(int ring=0;ring<sections.Length;ring++)for(int j=0;j<sides;j++){
                float phi=2*Mathf.PI*j/sides,up=Mathf.Cos(phi),side=Mathf.Sin(phi);
                var color=up>0?Color.Lerp(silver,dorsum,up):Color.Lerp(silver,belly,-up);
                color.a=Mathf.Clamp01((sections[ring]+.18f)/.20f);
                Point(V(sections[ring],radii[ring]*up,radii[ring]*.65f*side),color,up);
                if(ring==0)continue;int n=start+ring*sides+j,next=start+ring*sides+(j+1)%sides;
                tr.AddRange(new[]{n-sides,next-sides,n,n,next-sides,next});}
            void Fin(Vector3 a,Vector3 b,Vector3 c){int i0=v.Count;Point(a,fin);Point(b,fin);Point(c,fin);tr.AddRange(new[]{i0,i0+1,i0+2});}
            Fin(V(-.148f,.008f,0),V(-.215f,.055f,0),V(-.187f,0,0));
            Fin(V(-.148f,-.008f,0),V(-.187f,0,0),V(-.215f,-.052f,0));
            Fin(V(-.146f,.009f,0),V(-.19f,0,0),V(-.146f,-.009f,0));
            Fin(V(-.069f,.031f,0),V(-.05f,.066f,0),V(-.008f,.049f,0));
            for(int sign=-1;sign<=1;sign+=2){int eye=v.Count;var color=new Color(.044f,.082f,.077f,1);
                for(int j=0;j<6;j++){float phi=j*Mathf.PI/3;
                    Point(V(.104f+.0064f*Mathf.Cos(phi),.009f+.0064f*Mathf.Sin(phi),sign*.0258f),color);}
                for(int j=1;j<5;j++)tr.AddRange(new[]{eye,eye+j,eye+j+1});}
        }
        var mesh=SaveMesh(name,v,tr);mesh.SetColors(colors);
        mesh.SetUVs(0,bodyAxis);mesh.SetUVs(1,individual);
        var bounds=mesh.bounds;bounds.Expand(.68f);mesh.bounds=bounds;return mesh;
    }
    static void DiveButton(string n,Vector3 pos,Vector3 target,float yaw)
    {
        var t=In(n,pos);var sign=Box(t,"Enamel ladder plate",Vector3.zero,V(.13f,.19f,.105f),brass);
        var col=t.gameObject.AddComponent<BoxCollider>();col.size=V(.36f,.40f,.29f);var dest=In(n+" landing",target,yaw);
        var interact=t.gameObject.AddUdonSharpComponent<TideDive>();interact.destination=dest;UdonSharpEditorUtility.CopyProxyToUdon(interact);
        t.GetComponent<UdonBehaviour>().InteractionText=n;t.GetComponent<UdonBehaviour>().proximity=1.65f;
    }
    static Mesh WaterColumn()
    {
        var bank=new List<Vector3>();var sides=new List<int>();
        for(int j=0;j<72;j++){float a=j*Mathf.PI/36;var q=V(84*Mathf.Cos(a),0,84*Mathf.Sin(a));bank.Add(q+Vector3.down*11);bank.Add(q+Vector3.up*.45f);
            int u=j*2,b=((j+1)%72)*2;sides.AddRange(new[]{u,u+1,b,b,u+1,b+1});}
        return SaveMesh("Water column",bank,sides);
    }
    static void Reef()
    {
        // The ladder and walking bottom stay in the same comfortable frame as the hull.
        var dive=Group("04 | Basalt shallows");var sand=Finish("Submerged shell sand","97AA96",.11f);
        var algae=Finish("Kelp canopy","507B60",.26f);var fish=Finish("Silver schooling fish","9CBDC1",.46f,null,.32f);
        var subsea=Shader.Find("Tide House/Subsea");
        sand.shader=subsea;sand.SetColor("_Tint",new Color(.40f,.58f,.50f));fish.shader=subsea;fish.SetColor("_Tint",Color.white);fish.SetFloat("_Fish",1);
        algae.shader=subsea;algae.enableInstancing=true;algae.SetFloat("_Kelp",1);algae.SetColor("_Tint",new Color(.17f,.39f,.28f));
        var haze=Finish("Depth haze","317F80");haze.shader=subsea;haze.SetFloat("_Backdrop",1);
        Shape(dive,"Water column beyond the reef",WaterColumn(),haze);
        dive.Find("Water column beyond the reef").GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        DressSeabed(sand);
        var bottom=TidalShelf();Shape(dive,"Submerged sand",bottom,sand);dive.Find("Submerged sand").gameObject.AddComponent<MeshCollider>().sharedMesh=bottom;
        var weed=Weed();
        for(int i=0;i<100;i++){
            float a=i*2.4f,r=3.8f+Mathf.Sqrt(i)*1.49f;float x=3+r*Mathf.Cos(a),z=-2+r*Mathf.Sin(a);
            if(Mathf.Abs(x-7.45f)<1.9f && Mathf.Abs(z+2.4f)<2.0f)continue;
            var k=In("Kelp bed",V(x,BedHeight(x,z)-.016f,z),i*53,dive);k.localScale=Vector3.one*(.63f+(i%6)*.17f);Shape(k,"Sea oak",weed,algae);
            if(i%2==0){var stone=Prop("CC0_GardenBoulder_A",V(x+.48f,BedHeight(x,z)-.22f,z+.24f),i*79,1,dive);stone.GetComponent<MeshRenderer>().sharedMaterial=sand;stone.localScale=V(1.8f+i%3,.75f+i%4*.31f,1.4f+i%4*.39f);}}
        schoolA=In("Silver school",V(12.97f,-2.49f,-8.33f),0,dive);Shape(schoolA,"Horse mackerel",FishGroup("Coastal school",24,2),fish);
        schoolB=In("Outer school",V(-3.1f,-2.12f,-7.5f),0,dive);Shape(schoolB,"Small shoal",FishGroup("Small school",16,4.5f),fish);
        // Backface-only companion to the displaced water makes its underside visible when submerged.
        var under=new Material(Shader.Find("Tide House/Submerged surface"));
        string path=Root+"Materials/Underwater ceiling.mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!existing)AssetDatabase.CreateAsset(under,path);else{Object.DestroyImmediate(under);under=existing;}
        var water=ocean.Find("Sea surface").GetComponent<MeshFilter>().sharedMesh;Shape(ocean,"Sea surface from below",water,under);
        ocean.Find("Sea surface from below").GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int n=0;n<2;n++){float z=-2.74f+n*.51f;
            Rod(dive,"Boarding ladder",V(6.91f,-4.64f,z),V(6.91f,1.50f,z),.037f,satin);
            Rod(dive,"Gooseneck rail",V(6.91f,1.50f,z),V(6.62f,1.50f,z),.037f,satin);
            Rod(dive,"Deck socket",V(6.62f,.66f,z),V(6.62f,1.50f,z),.037f,satin);}
        for(int i=0;i<17;i++){float y=-4.47f+i*.30f;Rod(dive,"Textured ladder tread",V(6.91f,y,-2.74f),V(6.91f,y,-2.23f),.026f,dark);}
        DiveButton("바닷속으로",V(6.62f,1.28f,-2.23f),V(7.48f,BedHeight(7.48f,-2.49f)+.10f,-2.49f),90);
        ReefWayfinding(dive);
        GrowTidalGardens(dive.Find("Submerged sand").GetComponent<MeshCollider>(),algae);
        DiveButton("데크로",V(6.91f,-3.48f,-2.23f),V(6.06f,.71f,-2.49f),-90);
    }
    static void Horizon()
    {
        rotors=new Transform[3];
        for(int i=0;i<3;i++){
            var farm=In("Offshore turbine "+(i+1),TurbineSite(i),CoastWindYaw,ocean);
            farm.localScale=Vector3.one*TurbineScale(i);
            Prop("OffshoreTower",Vector3.zero,0,1,farm);
            rotors[i]=In("Rotor bearing",V(0,25.30f,0),0,farm);
            Prop("OffshoreRotor",Vector3.zero,0,1,rotors[i]);}
        BuildMainland(ocean);
    }
}
