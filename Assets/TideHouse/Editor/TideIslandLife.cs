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

    public static void FitHillsideVillas()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)throw new System.Exception("Coast scene expected");
        var land=GameObject.Find(MainlandName).transform;
        var past=land.Find("Hamlets, coastal fields and transmission line");
        if(!past||land.Find("Hill hamlets and black pines"))return;
        IslandSettlement(land,true);
        if(!land.Find("Hill hamlets and black pines"))throw new System.Exception("Check upper houses");
        var r=past.GetComponent<MeshRenderer>();r.enabled=false;EditorUtility.SetDirty(r);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(land.gameObject.scene);
    }
    static void IslandSettlement(Transform land,bool restore=false)
    {
        if(!restore&&land.Find("Hamlets, coastal fields and transmission line"))return;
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
            
            void RodBetween(Vector3 a,Vector3 b,float radius,Color color)=>
                mesh.Tube(new[]{a,b},new[]{radius,radius},color,color,5);
            int dwellingIndex=-1;
            var yardList=new System.Collections.Generic.List<Vector3>();
            void Cottage(Vector3 foot,float heading,float width,float depth,float eaves,Color roof,bool lit)
            {
                // Fix the line of the eaves independently of the terrain at each corner.
                int index=++dwellingIndex;
                float h0=Mathf.Sin(index*7.121f);
                float h1=Mathf.Sin(index*13.83f+.5f);
                var turn=Quaternion.Euler(0,heading,0);
                Vector3 Offset(float x,float y,float z)=>foot+turn*V(x,y,z);
                float floor=foot.y;
                var cornerGround=new Vector3[4];
                float w=width*.5f,d=depth*.5f;
                for(int i=0;i<4;i++){
                    var p=Offset((i==0||i==3)?-w:w,0,i<2?d:-d);
                    cornerGround[i]=Ground(p.x,p.z);
                    floor=Mathf.Max(floor,cornerGround[i].y);
                }
                yardList.Add(foot);
                Vector3 P(float x,float y,float z)=>Offset(x,y+floor-foot.y,z);
                var plaster=Color.Lerp(lime,Palette(.45f,.57f,.56f),.26f+.23f*h1);
                var timber=Palette(.186f,.147f,.107f);
                var join=Palette(.084f,.116f,.128f);
                var stone=Palette(.185f,.205f,.191f);
                var eaveShade=Palette(plaster.r*.53f,plaster.g*.54f,plaster.b*.58f);
                Vector3 C(int j,float y)=>P((j==0||j==3)?-w:w,y,j<2?d:-d);
                for(int i=0;i<4;i++){
                    int b=(i+1)%4;
                    SceneryFace(mesh,cornerGround[i]-Vector3.up*.56f,cornerGround[b]-Vector3.up*.56f,C(b,.17f),C(i,.17f),stone);
                    SceneryFace(mesh,C(i,.17f),C(b,.17f),C(b,.43f),C(i,.43f),timber);
                    SceneryFace(mesh,C(i,.43f),C(b,.43f),C(b,eaves-.37f),C(i,eaves-.37f),plaster);
                    SceneryFace(mesh,C(i,eaves-.37f),C(b,eaves-.37f),C(b,eaves),C(i,eaves),eaveShade);
                    RodBetween(C(i,.16f),C(i,eaves),.086f,dark);
                }
                float xRoof=w+.46f,zRoof=d+.50f;
                float peak=eaves+1.09f+.28f*h0;
                var left=P(-xRoof+.89f,peak,0);var right=P(xRoof-.89f,peak,0);
                var fl=P(-xRoof,eaves,zRoof);var fr=P(xRoof,eaves,zRoof);
                var bl=P(-xRoof,eaves,-zRoof);var br=P(xRoof,eaves,-zRoof);
                SceneryFace(mesh,fl,fr,right,left,roof);SceneryFace(mesh,br,bl,left,right,roof);
                SceneryFace(mesh,bl,fl,left,left,roof);SceneryFace(mesh,fr,br,right,right,roof);
                RodBetween(fl,fr,.084f,dark);RodBetween(left,right,.14f,roof);
                RodBetween(bl,fl,.088f,dark);RodBetween(fr,br,.088f,dark);
                RodBetween(left,fl,.061f,dark);RodBetween(right,fr,.061f,dark);
                void Panel(float x0,float x1,float y0,float y1,float gap,Color c){
                    SceneryFace(mesh,P(x0,y0,d+gap),P(x1,y0,d+gap),P(x1,y1,d+gap),P(x0,y1,d+gap),c);
                }
                float entrance=.238f*h1;
                Panel(entrance-.58f,entrance+.58f,.15f,2.29f,.039f,join);
                Panel(entrance-.466f,entrance+.466f,.21f,2.21f,.078f,timber);
                Panel(entrance-.34f,entrance+.34f,1.29f,1.93f,.109f,Palette(.112f,.16f,.17f));
                Panel(entrance-.73f,entrance+.73f,2.29f,2.49f,.167f,dark);
                SceneryFace(mesh,P(entrance-.75f,2.31f,d+.7f),P(entrance+.75f,2.31f,d+.7f),
                    P(entrance+.75f,2.48f,d),P(entrance-.75f,2.48f,d),roof);
                if(index%5==1||index%7==0)Panel(entrance-.248f,entrance+.248f,2.12f,2.29f,.181f,
                    new Color(.91f,.55f,.27f,.108f));
                // Vary the occupied room, lamp warmth and mullion layout for each household.
                for(int side=-1;side<=1;side+=2){
                    float x=side*w*.589f+.073f*h1;
                    int seed=index*7+side*3+5;
                    float radius=side*(index%2==0?1:-1)>0?.887f:.653f;
                    float sill=(index+side)%3==0?.81f:1.065f+.092f*h1;
                    float head=2.27f+.183f*h0;
                    Panel(x-radius-.093f,x+radius+.093f,sill-.092f,head+.091f,.062f,join);
                    bool occupied=(lit&&(seed%4!=0))||(!lit&&seed%5==1);
                    int panels=radius>.7f?3:2;
                    float strength=.046f+.013f*(seed%7);
                    for(int j=0;j<panels;j++){
                        float a=x-radius+2*radius*j/panels,b=a+2*radius/panels;
                        float fade=(j==0||j==panels-1)?.91f:1;
                        Color glass=occupied?new Color(.956f,.752f+.111f*h0,.56f+.15f*h1,strength*fade):Palette(.058f,.11f,.132f);
                        Panel(a+.043f,b-.043f,sill,head,.095f,glass);
                        if(j==0&&occupied)Panel(a+.045f,a+.184f,sill,head,.11f,new Color(.76f,.60f,.38f,strength*.61f));
                    }
                    Panel(x-radius-.067f,x+radius+.067f,sill-.126f,sill-.034f,.14f,timber);
                    if(index%4==1)Panel(x-radius,x+radius,head-.254f,head-.192f,.135f,timber);
                }
                if(index%3==0){
                    float x=(index%2==0?1:-1)*w*.51f;
                    RodBetween(P(x,peak-.48f,-.52f),P(x,peak+.77f,-.52f),.21f,stone);
                    RodBetween(P(x,peak+.74f,-.52f),P(x,peak+.86f,-.52f),.294f,dark);
                }

                // A gallery establishes a level threshold on the downhill side.
                // Stone piers, rail posts and steps carry it all the way down to grade.
                float front=d+1.254f;
                Color cap=Palette(.39f,.342f,.256f);
                SceneryFace(mesh,P(-w,.169f,d),P(w,.169f,d),P(w,.169f,front),P(-w,.169f,front),cap);
                Panel(-w,w,-.059f,.178f,1.254f,timber);
                for(int j=0;j<=6;j++){
                    float x=(2*j/6f-1)*w;
                    if(j==3)continue;
                    var tenon=P(x,.14f,front);
                    var grade=Ground(tenon.x,tenon.z);
                    RodBetween(grade-.20f*Vector3.up,tenon,.145f,stone);
                    RodBetween(tenon,P(x,.99f,front),.039f,dark);
                }
                for(int j=-1;j<=1;j+=2){
                    RodBetween(P(j*w,.985f,front),P(j*w*.333f,.985f,front),.042f,timber);
                    RodBetween(P(j*w,.58f,front),P(j*w*.333f,.58f,front),.029f,timber);
                    RodBetween(P(j*w,.985f,front),P(j*w,.985f,d),.038f,timber);
                    RodBetween(P(j*w,.176f,d),P(j*w,.176f,front),.094f,timber);
                }
                var steps=P(entrance,.18f,front);
                var landing=Ground(steps.x,steps.z);
                float drop=Mathf.Max(.345f,steps.y-landing.y+.164f);
                // Turn along the wall to get enough run on the steeper slopes.
                float headingSign=index%2==0?1:-1;
                float span=Mathf.Min(w-.42f,drop*1.12f);
                int stairCount=Mathf.Max(2,Mathf.CeilToInt(drop/.231f));
                for(int j=0;j<stairCount;j++){
                    float x0=entrance+headingSign*span*j/stairCount;
                    float x1=entrance+headingSign*span*(j+1)/stairCount;
                    float y=.181f-drop*j/stairCount;
                    float z0=front-.016f,z1=front+.873f;
                    var a=P(x0,y,z0);var b=P(x0,y,z1);
                    var c=P(x1,y,z1);var e=P(x1,y,z0);
                    SceneryFace(mesh,a,b,c,e,cap);
                    SceneryFace(mesh,a,e,c,b,cap);
                    var lowB=Ground(b.x,b.z)-Vector3.up*.145f;
                    var lowC=Ground(c.x,c.z)-Vector3.up*.145f;
                    if(headingSign>0)SceneryFace(mesh,lowB,lowC,c,b,stone);
                    else SceneryFace(mesh,lowC,lowB,b,c,stone);
                    RodBetween(b,c,.041f,timber);
                    RodBetween(b,c-Vector3.up*(drop/stairCount),.058f,dark);
                }
                Panel(entrance-.58f,entrance+.58f,-.146f,.155f,1.268f,stone);
                var rail0=P(entrance,.94f,front+.87f);var rail1=P(entrance+headingSign*span,.97f-drop,front+.87f);
                RodBetween(rail0,rail1,.04f,timber);
                RodBetween(rail0,rail0-Vector3.up*.836f,.05f,timber);
                RodBetween(rail1,rail1-Vector3.up*.85f,.05f,timber);

                // Volcanic garden walls curve down to the slope and leave a gap at the door.
                Vector3 Garden(float x,float z){
                    var p=P(x,0,z);
                    return Ground(p.x,p.z);
                }
                for(int j=-1;j<=1;j+=2){
                    var a=Garden(entrance+j*.789f,d+2.65f);
                    for(int k=0;k<5;k++){
                        var b=Garden(Mathf.Lerp(entrance+j*.789f,(w+.12f)*j,(k+1)*.2f),d+2.69f+.092f*Mathf.Sin(k+index));
                        RodBetween(a+Vector3.up*.29f,b+Vector3.up*.29f,.357f,stone);
                        RodBetween(a+Vector3.up*.61f,b+Vector3.up*.61f,.198f,dark);
                        a=b;
                    }
                }
            }


            void Pine(Vector3 foot,float height,float bias)
            {
                // Avoid planting the crown inside the beside-the-road room.
                if(yardList.Exists(v=>Mathf.Abs(v.x-foot.x)<4.01f&&Mathf.Abs(v.z-foot.z)<3.28f))return;
                Color bark=Palette(.18f,.143f,.116f);
                float seed=foot.x*.77f+bias*.96f;
                var lean=V(-.11f-.082f*Mathf.Sin(seed),.94f,.078f*Mathf.Sin(seed*2))*height;
                var top=foot+lean;
                var crook=foot+lean*.46f+V(.073f,0,.024f)*height;
                RodBetween(foot-Vector3.up*.23f,crook,height*.037f,bark);
                RodBetween(crook,top,height*.021f,bark);
                for(int branch=0;branch<6;branch++){
                    float t=(branch+.45f)/6f,a=seed+branch*2.398f;
                    var stem=Vector3.Lerp(crook,top,t);
                    var reach=(.327f-.209f*t)*height;
                    var tip=stem+V((Mathf.Cos(a)-.38f)*reach,height*(.115f+.07f*t),Mathf.Sin(a)*reach);
                    RodBetween(stem,tip,height*.013f,bark);
                    int n=mesh.vertices.Count;
                    float width=height*(.296f+.044f*Mathf.Sin(seed+t*5)-.074f*t);
                    float hue=.116f+.028f*Mathf.Sin(seed*3.04f+a);
                    for(int j=0;j<3;j++)for(int k=0;k<7;k++){
                        float theta=k*2*Mathf.PI/7+a;
                        float irregular=1+.22f*Mathf.Sin(theta*4+a)+.097f*Mathf.Cos(theta*9-a);
                        float radius=width*(j==0?.63f:j==1?1:.36f)*irregular;
                        float rise=height*((j-1)*.088f+.027f*Mathf.Cos(theta*3+a));
                        var p=tip+V(radius*Mathf.Cos(theta)-.025f*j*height,rise,radius*Mathf.Sin(theta)*.77f);
                        float light=.71f+j*.152f+.083f*Mathf.Sin(seed+k);
                        mesh.Add(p,Palette(hue*.64f*light,(hue+.102f)*light,(hue+.017f)*light),Vector2.zero);
                    }
                    mesh.Strip(n,n+7,7);mesh.Strip(n+7,n+14,7);
                    for(int k=1;k<6;k++)mesh.triangles.AddRange(new[]{n+14,n+15+k,n+14+k,n,n+k,n+1+k});
                }
            }

            float[] lanes={-161,-77,-22,54,138,216};
            for(int j=0;j<lanes.Length;j++)for(int i=0;i<4;i++){
                float x=lanes[j]+i*8.8f;
                Vector3 p=At(x,68.5f+(j%3)*7f+(i%2)*4.4f+1.73f*Mathf.Sin(j*1.82f+i*3.7f));
                Cottage(p,Mathf.Sin(i*2+j)*18,5.9f+.65f*(i%3),4.7f,2.95f+.48f*(j%2),
                    (i+j)%4==0?redTile:(i+j)%4==2?blueTile:slate,(i+2*j)%3!=0);
                var edge=Ground(p.x+3.82f,p.z+4.08f);
                Pine(edge,3.7f+(j+i)%3*.55f,i*2.1f+j);
            }
            // Wind-pruned pine groups on the two headlands frame the open water towards Hallasan.
            foreach(float centre in new[]{-123f,-57f,64f,151f})for(int i=0;i<11;i++){
                float x=centre+Mathf.Sin(i*2.39f)*Mathf.Sqrt(i)*3.8f;
                var q=At(x,16+Mathf.Cos(i*2.39f)*Mathf.Sqrt(i)*1.85f);
                if(q.x< -49&&q.x> -57)continue;
                Pine(q,4.2f+(i%3)*1.15f,i*.94f);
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
            if(mesh.vertices.Count>=65535)throw new System.Exception("Check crest budget "+mesh.vertices.Count);
            Debug.Log("UPLAND HOMES "+yardList.Count+" mesh vertices "+mesh.vertices.Count);
            WaterShape(land,restore?"Hill hamlets and black pines":"Hamlets, coastal fields and transmission line",
                mesh.Save(restore?"Hill hamlets and black pines":"Coastal hamlets and grid"),Load<Material>(Root+"Materials/Jeju coastal air.mat"));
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

