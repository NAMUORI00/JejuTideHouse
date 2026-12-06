using UnityEditor;
using UnityEngine;

public static partial class TideHouse
{
    // All distant details use a single colour mesh and the island's atmospheric material.
    static void SceneryFace(ReefMesh mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
    {
        int n=mesh.vertices.Count;
        foreach(var p in new[]{a,b,c,d}) mesh.Add(p,tint,Vector2.zero);
        mesh.triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
    }

    static void IslandSettlement(Transform land)
    {
        if(land.Find("Hamlets, coastal fields and transmission line"))return;
        var terrain=land.Find("Basalt littoral, oreum and Hallasan").gameObject;
        var sample=terrain.AddComponent<MeshCollider>();
        try {
            sample.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            Vector3 Ground(float x,float z)
            {
                Vector3 top=land.TransformPoint(V(x,140,z));
                if(!sample.Raycast(new Ray(top,Vector3.down),out var hit,190))
                    throw new System.InvalidOperationException("Missing island ground at "+x+", "+z);
                return land.InverseTransformPoint(hit.point);
            }
            Vector3 At(float x,float depth)=>Ground(x,-ShoreDepth(x)-depth);
            var mesh=new ReefMesh();
            Color Palette(float r,float g,float b)=>new Color(r,g,b,.45f);
            var lime=Palette(.78f,.72f,.55f);var slate=Palette(.17f,.26f,.28f);
            var dark=Palette(.12f,.15f,.15f);var steel=Palette(.31f,.36f,.37f);
            var redTile=Palette(.55f,.25f,.16f);var blueTile=Palette(.19f,.38f,.44f);
            var lamp=new Color(.97f,.58f,.24f,.09f);
            void RodBetween(Vector3 a,Vector3 b,float radius,Color color)=>
                mesh.Tube(new[]{a,b},new[]{radius,radius},color,color,5);
            void Cottage(Vector3 foot,float heading,float width,float depth,float eaves,Color roof,bool lit)
            {
                // Each wall starts at the ground under its own corner; the ridge stays level.
                var turn=Quaternion.Euler(0,heading,0);
                Vector3 Offset(float x,float y,float z)=>foot+turn*V(x,y,z);
                float floor=foot.y;
                for(int i=0;i<4;i++){
                    var p=Offset((i%2-.5f)*width,0,(i/2-.5f)*depth);
                    floor=Mathf.Max(floor,Ground(p.x,p.z).y);
                }
                Vector3 P(float x,float y,float z)=>Offset(x,y+floor-foot.y,z);
                var corners=new[]{P(-width/2,eaves,depth/2),P(width/2,eaves,depth/2),P(width/2,eaves,-depth/2),P(-width/2,eaves,-depth/2)};
                for(int i=0;i<4;i++){
                    var a=corners[i];var b=corners[(i+1)%4];
                    SceneryFace(mesh,Ground(a.x,a.z)-Vector3.up*.28f,Ground(b.x,b.z)-Vector3.up*.28f,b,a,lime);
                }
                float xRoof=width*.5f+.44f,zRoof=depth*.5f+.44f;
                var left=P(-xRoof+.9f,eaves+1.36f,0);var right=P(xRoof-.9f,eaves+1.36f,0);
                var fl=P(-xRoof,eaves,zRoof);var fr=P(xRoof,eaves,zRoof);
                var bl=P(-xRoof,eaves,-zRoof);var br=P(xRoof,eaves,-zRoof);
                SceneryFace(mesh,fl,fr,right,left,roof);SceneryFace(mesh,br,bl,left,right,roof);
                SceneryFace(mesh,bl,fl,left,left,roof);SceneryFace(mesh,fr,br,right,right,roof);
                // A dark plinth, projecting eave and recessed doorway break up the limewashed front.
                float face=depth*.5f+.07f;
                SceneryFace(mesh,P(-width*.5f,.14f,face),P(width*.5f,.14f,face),P(width*.5f,.58f,face),P(-width*.5f,.58f,face),dark);
                float doorX=width*.085f;
                SceneryFace(mesh,P(doorX-.47f,.26f,face),P(doorX+.47f,.26f,face),P(doorX+.47f,2.00f,face),P(doorX-.47f,2.00f,face),Palette(.28f,.24f,.18f));
                for(int i=0;i<3;i++) {
                    if(i==1)continue;
                    float x=(i-1)*width*.29f;float z=depth*.5f+.082f;
                    SceneryFace(mesh,P(x-.58f,1.22f,z),P(x+.58f,1.22f,z),P(x+.58f,2.32f,z),P(x-.58f,2.32f,z),lit?lamp:slate);
                    SceneryFace(mesh,P(x-.62f,1.13f,z+.02f),P(x+.62f,1.13f,z+.02f),P(x+.62f,1.22f,z+.02f),P(x-.62f,1.22f,z+.02f),dark);
                }
            }
            void Pine(Vector3 foot,float height,float bias)
            {
                Color bark=Palette(.25f,.22f,.17f), leaf=Palette(.13f,.29f,.20f);
                Vector3 top=foot+V(-.17f*height,height*.79f,bias*.14f);
                RodBetween(foot-Vector3.up*.20f,top,height*.05f,bark);
                for(int branch=0;branch<3;branch++){
                    float a=bias+branch*2.39f;
                    Vector3 b=Vector3.Lerp(foot,top,.75f)+V(Mathf.Cos(a)*height*.30f,height*.10f+branch*height*.08f,Mathf.Sin(a)*height*.23f);
                    RodBetween(Vector3.Lerp(foot,top,.53f),b,height*.027f,bark);
                    int n=mesh.vertices.Count;
                    for(int level=0;level<3;level++)for(int k=0;k<8;k++){
                        float ang=k*Mathf.PI*.25f+a,rad=height*(level==0?.22f:level==1?.40f:.085f);
                        mesh.Add(b+V(rad*Mathf.Cos(ang),level*height*.11f,rad*Mathf.Sin(ang)*.77f),
                          new Color(leaf.r*(.86f+.12f*level),leaf.g*(.90f+.12f*level),leaf.b,.45f),Vector2.zero);
                    }
                    mesh.Strip(n,n+8,8);mesh.Strip(n+8,n+16,8);
                    for(int k=1;k<7;k++)mesh.triangles.AddRange(new[]{n+16,n+17+k,n+16+k});
                }
            }
            float[] lanes={-161,-77,-22,54,138,216};
            for(int j=0;j<lanes.Length;j++)for(int i=0;i<4;i++){
                float x=lanes[j]+i*8.8f;
                Vector3 p=At(x,66+(j%3)*7f+(i%2)*4.4f);
                Cottage(p,Mathf.Sin(i*2+j)*18,5.9f+.65f*(i%3),4.7f,2.95f+.48f*(j%2),
                    (i+j)%4==0?redTile:(i+j)%4==2?blueTile:slate,(i+2*j)%3!=0);
                var edge=Ground(p.x+4.35f,p.z+1.8f);
                Pine(edge,3.7f+(j+i)%3*.55f,i*2.1f+j);
            }
            // Wind-pruned pine groups on the two headlands frame the open water towards Hallasan.
            foreach(float centre in new[]{-123f,-57f,64f,151f})for(int i=0;i<11;i++){
                float x=centre+Mathf.Sin(i*2.39f)*Mathf.Sqrt(i)*3.8f;
                Pine(At(x,12+Mathf.Cos(i*2.39f)*Mathf.Sqrt(i)*2.8f),4.2f+(i%3)*1.15f,i*.94f);
            }
            // Small, irregular terraced plots with dark stone boundaries; groups leave wooded gullies between them.
            for(int j=0;j<lanes.Length;j++)for(int i=0;i<5;i++){
                float x=lanes[j]-15+(i%3)*12.7f;var site=At(x,85+(j%3)*7+(i/3)*10.5f);
                var tone=(i+j)%4==0?Palette(.68f,.62f,.24f):(i+j)%4==1?Palette(.36f,.51f,.25f):Palette(.48f,.53f,.31f);
                Vector3 Field(float u,float v)=>Ground(site.x+u+.19f*v,site.z+v+.13f*u)+Vector3.up*.14f;
                for(int n=0;n<3;n++) for(int k=0;k<2;k++){
                    float u=n*3.8f,v=k*4.2f;
                    SceneryFace(mesh,Field(u,v),Field(u,v+4.2f),Field(u+3.8f,v+4.2f),Field(u+3.8f,v),tone);
                }
                for(int n=0;n<3;n++)RodBetween(Field(n*3.8f,0),Field((n+1)*3.8f,0),.26f,dark);
                for(int k=0;k<2;k++)RodBetween(Field(0,k*4.2f),Field(0,(k+1)*4.2f),.24f,dark);
            }
            float[] xs={-128,-68,-7,62,122};Vector3[] previous=null;
            for(int i=0;i<xs.Length;i++){
                var p=At(xs[i],139f+12*Mathf.Sin(i));float h=i%2==0?15.8f:17.2f;
                Vector3 Frame(int leg,float t){
                    float r=Mathf.Lerp(2.1f,.44f,t);
                    return p+V((leg==0||leg==3?-1:1)*r,t*h,(leg<2?1:-1)*r);
                }
                for(int k=0;k<4;k++){
                    var end=Frame(k,0f);
                    RodBetween(Ground(end.x,end.z)-Vector3.up*.18f,Frame(k,1),.21f,steel);
                    for(int row=0;row<3;row++){
                        float lo=row/3f,hi=(row+1)/3f;
                        RodBetween(Frame(k,lo),Frame((k+1)%4,hi),.13f,steel);
                        RodBetween(Frame(k,hi),Frame((k+1)%4,lo),.13f,steel);
                    }
                }
                var points=new Vector3[3];
                for(int n=0;n<3;n++){
                    float y=h-n*1.40f;float side=n==1?-1:1;
                    var tip=p+V(0,y,side*(3.15f+n*.38f));
                    RodBetween(p+Vector3.up*y,tip,.23f,steel);
                    RodBetween(p+Vector3.up*(y-1.50f),tip,.15f,steel);
                    points[n]=tip-Vector3.up*.65f;RodBetween(tip,points[n],.15f,slate);
                    if(previous!=null){
                        var span=new Vector3[11];
                        for(int k=0;k<span.Length;k++){float t=k/10f;span[k]=Vector3.Lerp(previous[n],points[n],t)-Vector3.up*(9.6f*t*(1-t));}
                        var thickness=new float[11];for(int k=0;k<11;k++)thickness[k]=.083f;
                        mesh.Tube(span,thickness,dark,dark,4);
                    }
                }
                previous=points;
            }
            WaterShape(land,"Hamlets, coastal fields and transmission line",mesh.Save("Coastal hamlets and grid"),Load<Material>(Root+"Materials/Jeju coastal air.mat"));
        } finally {Object.DestroyImmediate(sample);}
    }

    static void ReefWayfinding(Transform dive)
    {
        if(dive.Find("Shell markers to the boarding ladder"))return;
        var mesh=new ReefMesh();var sand=Color.white;
        // Small pairs of ribbed shells sit along the edge of the gravel at the turns.
        foreach(int bend in new[]{2,4,8,11}){
            Vector2 tangent=(ReefWalk[bend]-ReefWalk[bend-1]).normalized;
            Vector2 bank=ReefWalk[bend]+new Vector2(-tangent.y,tangent.x)*.93f;
            for(int shell=0;shell<2;shell++){
                var c=bank+tangent*(shell*.17f);
                var origin=V(c.x,BedHeight(c.x,c.y)+.018f,c.y);
                for(int rib=-2;rib<=2;rib++){
                    var toe=origin+V(tangent.x-rib*.19f*tangent.y,0,tangent.y+rib*.19f*tangent.x)*(.074f-.005f*Mathf.Abs(rib));
                    mesh.Tube(new[]{origin,(origin+toe)*.5f+Vector3.up*.018f,toe},new[]{.008f,.013f,.008f},new Color(.49f,.40f,.28f),new Color(.67f,.57f,.42f),5);
                }
            }
        }
        // Fixed amber ladder bands remain visible on the return trip.
        for(int sign=-1;sign<=1;sign+=2){
            float z=-2.485f+sign*.255f;
            for(int i=0;i<5;i++) {
                float y=-4.23f+i*.70f;
                mesh.Tube(new[]{V(6.91f,y,z),V(6.91f,y+.27f,z)},new[]{.052f,.052f},sand,sand,10);
            }
        }
        for(int i=0;i<7;i++){
            float y=-4.47f+i*.60f;
            mesh.Tube(new[]{V(6.91f,y,-2.70f),V(6.91f,y,-2.59f)},new[]{.030f,.030f},sand,sand,8);
        }
        // Recessed strips just below the hull identify its fixed underside on the return trip.
        var mint=new Color(.04f,.51f,.47f);
        for(int row=0;row<2;row++)for(int k=0;k<4;k++){
            float x=5.83f-row*2.45f,z=-4.45f+k*1.5f;
            mesh.Tube(new[]{V(x,-.463f,z),V(x,-.463f,z+.64f)},new[]{.035f,.035f},mint,mint,8);
        }
        var enamel=MarineMaterial("Reef route enamel","Subsea");
        enamel.SetFloat("_Guide",1f);EditorUtility.SetDirty(enamel);
        WaterShape(dive,"Shell markers to the boarding ladder",mesh.Save("Reef ladder markers"),enamel);
    }
}

