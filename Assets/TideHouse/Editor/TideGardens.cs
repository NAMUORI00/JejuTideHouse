using System.Collections.Generic;
using UnityEngine;

public static partial class TideHouse
{
    // Pebble lane from the ladder, through the eelgrass to the arch and back round the lee.
    static readonly Vector2[] ReefWalk = {
        new Vector2(7.48f,-2.49f), new Vector2(8.25f,-2.5f), new Vector2(10f,1.25f),
        new Vector2(13.25f,1.5f), new Vector2(17.5f,-3.75f), new Vector2(20.5f,-3.75f),
        new Vector2(24.5f,-3.75f), new Vector2(20.5f,-3.75f), new Vector2(18f,-7f),
        new Vector2(18f,-7.5f), new Vector2(15.25f,-9.75f), new Vector2(10.75f,-9.25f),
        new Vector2(8.25f,-8f), new Vector2(8.75f,-6f), new Vector2(8.25f,-2.5f),
        new Vector2(7.48f,-2.49f),
    };
    static bool InReefWalk(float x,float z)
    {
        var p=new Vector2(x,z);
        for (int i=1;i<ReefWalk.Length;i++)
        {
            var start=ReefWalk[i-1]; var leg=ReefWalk[i]-start;
            var closest=start+leg*Mathf.Clamp01(Vector2.Dot(p-start,leg)/leg.sqrMagnitude);
            if ((p-closest).sqrMagnitude < 1.05f*1.05f) return true;
        }
        return false;
    }

    // Each habitat is baked once and culled as a single renderer. UV1 stores the
    // holdfast and the flexibility of each vertex for the shared current shader.
    sealed class TidalGarden
    {
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<int> triangles=new List<int>();
        readonly List<Color32> pigments=new List<Color32>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Vector4> attachment=new List<Vector4>();
        readonly System.Random random;
        readonly MeshCollider floor;
        Vector3 foot;
        Vector3 surfaceNormal;
        int species;
        public TidalGarden(MeshCollider bottom,int seed){floor=bottom;random=new System.Random(seed);}
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        Vector3 Rad(float a)=>V(Mathf.Cos(a),0,Mathf.Sin(a));
        int Vertex(Vector3 pos,Color color,float u,float v,float sway)
        {
            points.Add(pos);pigments.Add(color);uv.Add(new Vector2(u,v));
            attachment.Add(new Vector4(foot.x,foot.z,sway,species));
            return points.Count-1;
        }
        void Quad(int a,int b,int c,int d){triangles.AddRange(new[]{a,c,b,b,c,d});}
        bool Settle(float x,float z,int form)
        {
            // A continuous open forecourt at the ladder and an unobstructed band by the hull.
            if ((x>5.8f && x<9.6f && z>-3.65f && z<-.95f) || (Mathf.Abs(x)<6.85f && Mathf.Abs(z)<6.15f)) return false;
            if(InReefWalk(x,z))return false;
            if(!floor.Raycast(new Ray(V(x,1,z),Vector3.down),out var hit,8f) || hit.normal.y<.37f) return false;
            surfaceNormal=hit.normal;foot=hit.point-Vector3.up*.025f;species=form;return true;
        }
        void Ribbon(Vector3 origin,Vector3 outward,float height,float spread,float width,Color baseColor,Color tip,bool lobed)
        {
            int first=points.Count,steps=lobed?9:4,columns=lobed?3:2;
            float tilt=Range(-.36f,.36f),phase=Range(0,6.28f);
            var side=Vector3.Cross(Vector3.up,outward);
            for(int j=0;j<=steps;j++)
            {
                float u=j/(float)steps;
                float lobe=lobed ? .84f+.16f*Mathf.Cos(phase+u*27f) : 1f;
                float breadth=Mathf.Max(.004f,width*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),lobed?.66f:.43f)*lobe);
                var center=origin+outward*(spread*u*u)+side*(tilt*height*u*u)+Vector3.up*(height*(u-.27f*u*u*u));
                var twist=(side+outward*(.30f*Mathf.Sin(phase+u*4f))).normalized;
                var color=Color.Lerp(baseColor,tip,.08f+.92f*u);
                for(int col=0;col<columns;col++)
                {
                    int k=lobed?col-1:2*col-1;
                    var v=center+twist*(breadth*k)+outward*((k==0?.12f:-.07f)*breadth);
                    v.y+=lobed?Mathf.Sin(u*25f+phase+k)*breadth*.21f:0;
                    Vertex(v,color,k,u,Mathf.Max(0,v.y-foot.y));
                }
                if(j==0)continue;
                int q=first+j*columns;
                for(int k=0;k<columns-1;k++)Quad(q-columns+k,q-columns+k+1,q+k,q+k+1);
            }
        }
        void Grass(float size)
        {
            var low=new Color(.045f,.16f,.105f);
            var light=Color.Lerp(new Color(.15f,.38f,.23f),new Color(.36f,.48f,.24f),Range(0,1));
            float yaw=Range(0,6.28f);
            for(int i=0;i<7;i++)
            {
                var radial=Rad(yaw+i*2.40f);
                Ribbon(foot+radial*.035f,radial,Range(.36f,.93f)*size,Range(.18f,.55f)*size,.025f*size,low,light,false);
            }
        }
        // The flattened central blade and its paired pinnae share a short, flexible stipe.
        void KelpBlade(Vector3 root, Vector3 dir, float length, Color dark, Color edge)
        {
            var side = Vector3.Cross(Vector3.up,dir);
            float bend = Range(-.34f,.34f), phase = Range(0,6.28f);
            float rise=Range(.58f,1.04f),drop=Range(.084f,.34f);
            // A current pulls the ribbons in one direction. Some grow nearly upright.
            float lean=.11f+.57f*Mathf.Abs(Mathf.Sin(foot.x*.61f+foot.z*.39f+phase*.31f));
            float widthScale=.6f+.44f*Mathf.Cos(phase)*Mathf.Cos(phase);
            Vector3 Spine(float u) => root+length*(dir*(.079f*u+lean*u*u)+
                side*(bend*u*u+.084f*u*Mathf.Sin(phase+u*6.7f))+
                Vector3.up*(rise*u+.047f*Mathf.Sin(8.51f*u)*u-drop*u*u*u));
            void Lamina(Vector3 a,Vector3 b,Vector3 c,Vector3 across,float width,int rows)
            {

                int start=points.Count;
                for(int j=0;j<=rows;j++)
                {
                    float v=j/(float)rows, inv=1-v;
                    var mid=inv*inv*a+2*inv*v*b+v*v*c;
                    float breadth=width*(.035f+Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*v)),.63f));
                    for(int k=-1;k<=1;k++)
                    {
                        var tangent=((b-a)*inv+(c-b)*v).normalized;
                        var transverse=Vector3.Cross(tangent,across);
                        float roll=.56f*Mathf.Sin(phase+4.6f*v);
                        var wave=across*Mathf.Cos(roll)+transverse*Mathf.Sin(roll);
                        var pos=mid+wave*(k*breadth*(.91f+.09f*Mathf.Cos(v*15+phase+k)));
                        pos.y+=breadth*(k==0?.23f:.18f*Mathf.Sin(phase+v*13+k));
                        Vertex(pos,Color.Lerp(dark,edge,.19f+.59f*v+.12f*Mathf.Abs(k)),k,v,Mathf.Max(0,pos.y-foot.y));
                    }
                    if(j==0)continue;
                    int q=start+j*3;
                    Quad(q-3,q-2,q,q+1);Quad(q-2,q-1,q+1,q+2);
                }
            }
            Lamina(root,2*Spine(.5f)-.5f*(root+Spine(1)),Spine(1),side,.067f*widthScale*length,10);
            for(int j=0;j<4;j++)
            for(int k=-1;k<=1;k+=2)
            {
                float u=.18f+j*.171f+Range(-.024f,.024f);
                var start=Spine(u);
                float reach=length*(.105f+.122f*Mathf.Sin(Mathf.PI*u))*Range(.82f,1.13f);
                var tip=start+side*(.72f*reach*k)+dir*(.78f*reach)+Vector3.up*(reach*(.84f-.65f*u));
                var mid=Vector3.Lerp(start,tip,.51f)+Vector3.up*(.33f*reach);
                Lamina(start,mid,tip,(dir-side*(k*.28f)).normalized,.155f*reach*widthScale,4);
            }
        }

        public void RimKelp(float startSector,float endSector)
        {
            // Patches straddle the upper lip with weathered, bare rock between colonies.
            for(int patch=0;patch<5;patch++)
            {
                float center=Mathf.Lerp(startSector,endSector,(patch+.42f)/5f)+Range(-.09f,.09f);
                int plants=5+patch%3;
                for(int j=0;j<plants;j++)
                {
                    var p=ReefRimPoint(center+Range(-.21f,.21f));
                    var radial=V(p.x-TideLocalViews.DiveCenterX,0,p.z).normalized;
                    p+=radial*Range(.39f,1.83f);
                    if(!Settle(p.x,p.z,3))continue;
                    float size=Mathf.Min(Range(.72f,1.29f),(-.49f-foot.y)/1.13f);
                    if(size>.30f)BladeKelp(size);
                }
            }
        }


        void BladeKelp(float size)
        {
            // Keep the longest tips below the lower trough of a surface wave.
            size=Mathf.Min(size,Mathf.Max(.035f,(-.38f-foot.y)*.646f));
            var baseColor=new Color(.053f,.094f,.047f);
            var tip=Color.Lerp(new Color(.103f,.37f,.227f),new Color(.37f,.244f,.054f),Range(0,1));
            float yaw=Range(0,6.28f);
            var axis=Rad(yaw);
            var fork=foot+Vector3.up*.34f*size+axis*.17f*size;
            int baseIndex=points.Count;
            for(int j=0;j<3;j++)
            {
                float u=j*.5f;var q=Vector3.Lerp(foot,fork,u);
                for(int k=0;k<5;k++)Vertex(q+Rad(k*1.256637f)*(.016f-.006f*u)*size,baseColor,0,u,u*.44f*size);
                if(j==0)continue;
                for(int k=0;k<5;k++){int a=baseIndex+(j-1)*5+k,b=baseIndex+(j-1)*5+(k+1)%5;Quad(a,b,a+5,b+5);}
            }
            for(int k=0;k<3;k++)
            {
                var radial=Rad(yaw+k*2.14f+Range(-.25f,.25f));
                KelpBlade(k==0?Vector3.Lerp(foot,fork,.72f):fork,radial,Range(.84f,1.19f)*size,baseColor,tip);
            }
        }
        void Fan(float size)
        {
            var axis=Rad(Range(0,Mathf.PI));
            var across=Vector3.Cross(axis,Vector3.up);
            var rust=Color.Lerp(new Color(.58f,.17f,.13f),new Color(.51f,.20f,.38f),Range(0,1));
            var edge=Color.Lerp(new Color(.97f,.49f,.21f),new Color(.83f,.52f,.68f),Range(0,1));
            const int rays=11,steps=5;
            var nodes=new Vector3[rays,steps+1];
            for(int i=0;i<rays;i++)
            {
                float theta=Mathf.Lerp(-1.16f,1.16f,i/(rays-1f)),freq=Range(3,6);
                for(int j=0;j<=steps;j++){
                    float u=j/(float)steps;
                    nodes[i,j]=foot+size*(axis*(Mathf.Sin(theta)*(.84f*u+.05f*u*Mathf.Sin(freq*u+i)))+
                        Vector3.up*(.13f+u*(.32f+.64f*Mathf.Cos(theta)))+across*(.095f*Mathf.Sin(theta*3+freq*u)*u));
                }
            }
            void Branch(Vector3 a,Vector3 b,float thick,Color ca,Color cb)
            {
                var d=(b-a).normalized;var side=Vector3.Cross(across,d).normalized*thick;
                float h0=Mathf.Max(0,a.y-foot.y),h1=Mathf.Max(0,b.y-foot.y);
                int k=Vertex(a-side,ca,-1,0,h0*.46f);
                Vertex(a+side,ca,1,0,h0*.46f);Vertex(b-side*.83f,cb,-1,1,h1*.46f);Vertex(b+side*.83f,cb,1,1,h1*.46f);
                Quad(k,k+1,k+2,k+3);
            }
            Branch(foot,foot+Vector3.up*.14f*size,.033f*size,rust,rust);
            for(int i=0;i<rays;i++)
            for(int j=1;j<=steps;j++){
                float u=j/(float)steps;
                var ca=Color.Lerp(rust,edge,u*.60f);var cb=Color.Lerp(rust,edge,u*u);
                Branch(nodes[i,j-1],nodes[i,j],(.020f-.010f*u)*size,ca,cb);
                if(i>0 && j>1 && (i+j)%5!=0)
                    Branch(nodes[i-1,j],Vector3.Lerp(nodes[i,j-1],nodes[i,j],.56f),.0085f*size,ca,cb);
            }
        }
        void Cups(float size)
        {
            const int sides=9;
            float yaw=Range(0,6.28f);
            var ochre=Color.Lerp(new Color(.82f,.29f,.10f),new Color(.95f,.65f,.25f),Range(0,1));
            for(int tube=0;tube<5;tube++)
            {
                var dir=Rad(yaw+tube*2.4f);
                var root=foot+dir*(size*.15f*Mathf.Sqrt(tube));float h=Range(.30f,.62f)*size,r=Range(.068f,.125f)*size;
                if(!floor.Raycast(new Ray(V(root.x,1,root.z),Vector3.down),out var hit,8f))continue;
                root.y=hit.point.y-.029f;
                int first=points.Count;
                for(int row=0;row<5;row++)
                for(int j=0;j<sides;j++)
                {
                    float a=j*2*Mathf.PI/sides;
                    float u=row==0?0:row==1?.57f:row==2?1:row==3?.94f:.43f;
                    float radius=row==0?.69f:row==1?.95f:row==2?1.03f:row==3?.76f:.39f;
                    var pos=root+dir*(u*u*h*.27f)+Rad(a)*(r*radius*(1+.09f*Mathf.Sin(3*a+tube)));
                    pos.y+=h*u+.025f*size*Mathf.Sin(2*a+tube)*u;
                    var c=row==0?ochre*.40f:row==3?Color.Lerp(ochre,Color.white,.19f):row==4?ochre*.13f:ochre;
                    Vertex(pos,c,j/(float)sides,u,0);
                    if(row>0){int a0=first+(row-1)*sides+j,b0=first+(row-1)*sides+(j+1)%sides;Quad(a0,b0,a0+sides,b0+sides);}
                }
            }
        }
        void Star(float radius)
        {
            float yaw=Range(0,6.28f);
            var warm=new Color(.89f,.38f,.16f);
            Vector3 Surface(Vector3 p,float h)
            {
                if(floor.Raycast(new Ray(V(p.x,1,p.z),Vector3.down),out var hit,8f))p.y=hit.point.y;
                return p+Vector3.up*h;
            }
            int mid=Vertex(Surface(foot,.057f),warm,0,0,0);
            for(int arm=0;arm<5;arm++){
                var d=Rad(yaw+arm*1.256637f);var side=Vector3.Cross(d,Vector3.up);
                var tip=foot+d*radius+side*(radius*.13f);
                int a=Vertex(Surface(foot+d*radius*.27f+side*radius*.17f,.012f),warm*.64f,-1,0,0);
                int b=Vertex(Surface(foot+d*radius*.42f,.047f),warm,0,.45f,0);
                int c=Vertex(Surface(foot+d*radius*.27f-side*radius*.17f,.012f),warm*.64f,1,0,0);
                int e=Vertex(Surface(tip,.012f),warm*.83f,.1f,1,0);
                triangles.AddRange(new[]{mid,a,b,mid,b,c,a,e,b,b,e,c,mid,a,mid+3+((arm+1)%5)*4});
            }
        }

        void Rosette(float size)
        {
            // Overlapping, scalloped plates grow out of a common holdfast. The older
            // plates are wide and shaded, the smaller upper rims catch the light.
            var up=Vector3.Slerp(Vector3.up,surfaceNormal,.50f);
            var east=Vector3.Cross(up,Vector3.forward).normalized;var north=Vector3.Cross(up,east);
            var pigment=Color.Lerp(new Color(.35f,.17f,.12f),new Color(.52f,.28f,.17f),Range(0,1));
            float phase=Range(0,6.28f);
            for(int leaf=0;leaf<7;leaf++){
                float a=phase+leaf*2.40f;var d=east*Mathf.Cos(a)+north*Mathf.Sin(a);
                var side=Vector3.Cross(up,d);float scale=size*(.45f-.027f*leaf);
                var root=foot+up*(.04f+.047f*size*leaf);
                int first=points.Count;const int spokes=13,layers=4;
                for(int row=0;row<layers;row++)
                for(int k=0;k<spokes;k++){
                    float u=row/(layers-1f),angle=Mathf.Lerp(-1.24f,1.24f,k/(spokes-1f));
                    float radius=.032f+u*scale*(1+.060f*Mathf.Cos(6*angle+a));
                    var pos=root+radius*(d*Mathf.Cos(angle)+side*Mathf.Sin(angle))+
                        up*scale*(.22f*u+.18f*u*u+.070f*Mathf.Sin(4*angle+a)*u*u);
                    var col=Color.Lerp(pigment*.48f,pigment,u);
                    if(row==layers-1)col=Color.Lerp(pigment,new Color(.69f,.47f,.29f),.52f);
                    Vertex(pos,col,k/(spokes-1f),u,0);
                    if(row>0&&k>0){int n=first+row*spokes+k;Quad(n-spokes-1,n-spokes,n-1,n);}
                }
            }
        }
        public void RockGarden(float x,float z,float size)
        {
            if(Settle(x,z,7))Rosette(size);
        }

        public void Thicket(float x,float z,float length,float width,float yaw,int count,float height,bool tall)
        {
            var along=Rad(yaw*Mathf.Deg2Rad);var cross=Vector3.Cross(along,Vector3.up);
            for(int i=0;i<count;i++)
            {
                float a=Range(0,6.28f),r=Mathf.Sqrt(Range(0,1));
                var p=V(x,0,z)+along*(length*r*Mathf.Cos(a))+cross*(width*r*Mathf.Sin(a));
                int form=tall?3:2;
                if(!Settle(p.x,p.z,form))continue;
                float size=height*Range(.58f,1.17f);
                // Reserve the midwater passages above the brows of the two shoal ledges.
                if((foot.x>8 && foot.x<19 && foot.z<1 && foot.z>-15) ||
                    (foot.x<0 && foot.x>-11 && foot.z<0 && foot.z>-16))
                    size=Mathf.Min(size,Mathf.Max(0,(-3.65f-foot.y)*.69f));
                if(size<.18f)continue;
                if(tall)BladeKelp(size);else Grass(size);
            }
        }
        public void Colony(float x,float z,float radius,int count,float height,int form)
        {
            for(int i=0;i<count;i++){
                float a=Range(0,6.28f),r=radius*Mathf.Sqrt(Range(0,1));
                if(!Settle(x+r*Mathf.Cos(a),z+r*Mathf.Sin(a),form))continue;
                float size=height*Range(.58f,1.12f);
                if(form==4)Fan(size);else if(form==5)Cups(size);else if(form==7)Rosette(size);else Star(.29f*size);
            }
        }
        public void Save(Transform parent,string title,Material material)
        {
            if(points.Count==0)return;
            var mesh=SaveMesh("Tidal habitat "+title,points,triangles);
            mesh.SetColors(pigments);mesh.SetUVs(0,uv);mesh.SetUVs(1,attachment);
            var bounds=mesh.bounds;bounds.Expand(1.6f);mesh.bounds=bounds;
            WaterShape(parent,title,mesh,material);
        }
    }

    static void GrowTidalGardens(MeshCollider ground,Material material)
    {
        material.SetTexture("_KelpBlade",Load<Texture2D>(Root+"Materials/Jeju kelp blade.png"));
        UnityEditor.EditorUtility.SetDirty(material);
        Physics.SyncTransforms();
        var current=GameObject.Find("06 | Tidal gardens");
        var root=Group(current?"Garden mesh refresh":"06 | Tidal gardens");
        var shore=new TidalGarden(ground,410);
        shore.Thicket(10.8f,.30f,3.15f,.84f,35,38,.66f,false);
        shore.Thicket(9.25f,-6.65f,2.4f,.83f,-64,34,.63f,false);
        shore.Thicket(14.7f,-2.15f,3.70f,.97f,-29,39,.72f,false);
        shore.Thicket(16.8f,-4.78f,2.17f,.86f,66,17,.62f,true);
        shore.Colony(11.65f,-4.90f,1.38f,7,.68f,7);
        shore.Save(root,"Ladder garden",material);

        void Grove(string name,int seed,float x,float z,float yaw,float height)
        {
            var field=new TidalGarden(ground,seed);
            field.Thicket(x,z,4.05f,1.58f,yaw,17,height,true);
            var edge=new Vector2(-Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
            field.Thicket(x+edge.x*1.6f,z+edge.y*1.6f,4.6f,1.5f,yaw,28,.83f,false);
            if(seed==412 || seed==416)
                field.Colony(x+edge.x*2.6f,z+edge.y*2.6f,1.9f,8,.82f,seed==412?7:4);
            var direction=Mathf.Atan2((x-TideLocalViews.DiveCenterX)/ReefRadius,z/(ReefRadius*TideLocalViews.DiveAspect));
            float sector=Mathf.Repeat(direction/(2*Mathf.PI),1)*ReefSegments;
            field.RimKelp(sector-1.34f,sector+1.34f);
            if(seed==411)field.Thicket(37.8f,-2.7f,4.1f,.88f,71,14,.93f,true);
            if(seed==415)field.Thicket(-28.9f,-7.9f,3.5f,1.1f,-51,11,.96f,true);
            field.Save(root,name,material);
        }
        Grove("Eastern canopy",411,19.4f,-9.5f,59,1.92f);
        Grove("Ochre reef",412,16.1f,4.3f,27,1.65f);
        Grove("Southern channel",413,8.1f,-15.6f,-28,1.84f);
        Grove("Northern meadow",414,10.7f,13.8f,-7,1.59f);
        Grove("West kelp",415,-12.8f,6.9f,82,1.83f);
        Grove("Outer channel",416,-11.1f,-11.9f,37,1.71f);
        Grove("Northwest shelf",417,-5.9f,15.8f,-11,1.53f);
        var lee=new TidalGarden(ground,418);
        lee.Thicket(1.3f,-10.5f,3.6f,1.1f,49,31,.86f,false);
        lee.Colony(-1.41f,-6.04f,1.6f,7,.65f,5);
        lee.Save(root,"Western ledge",material);
        if(current){
            // The unmodified fish, component references and culling groups stay in place.
            foreach(Transform item in root){
                var old=current.transform.Find(item.name);
                if(!old || old.GetComponent<MeshFilter>().sharedMesh!=item.GetComponent<MeshFilter>().sharedMesh)
                    throw new System.Exception("Unexpected habitat: "+item.name);
            }
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }else ReefFish(root);
    }

    static void ReefFish(Transform root)
    {
        var school=FishGroup("Blue green reef school",11,1.93f);
        var positions=school.vertices;var scales=school.colors;
        var centers=new List<Vector4>();school.GetUVs(1,centers);
        var routes=new List<Vector2>(positions.Length);
        for(int i=0;i<positions.Length;i++)
        {
            Vector3 center=centers[i];
            var body=positions[i]-center;
            positions[i]=center+Vector3.Scale(body,V(1.02f,1.58f,1.24f));
            // Retain the dark eye and fin topology of the original horse mackerel mesh.
            Color c=scales[i];
            if(c.r>.09f)
            {
                float stripe=Mathf.SmoothStep(.55f,1f,.5f+.5f*Mathf.Cos(body.x*66f));
                var tint=Color.Lerp(new Color(.075f,.41f,.39f),new Color(.58f,.79f,.60f),Mathf.Clamp01(.5f-body.y*11));
                if(body.x<-.116f)tint=Color.Lerp(tint,new Color(.76f,.65f,.24f),.69f);
                scales[i]=new Color(tint.r*stripe,tint.g*stripe,tint.b*stripe,c.a);
            }
            routes.Add(Vector2.right);
        }
        school.vertices=positions;school.colors=scales;school.SetUVs(2,routes);
        school.RecalculateNormals();school.RecalculateBounds();
        var bounds=school.bounds;bounds.Expand(new Vector3(6.0f,1.8f,6.0f));school.bounds=bounds;
        var mat=Load<Material>(Root+"Materials/Silver schooling fish.mat");
        void Residents(string name,Vector3 anchor,float yaw)
        {
            WaterShape(root,name,school,mat);
            var schoolRoot=root.Find(name);schoolRoot.localPosition=anchor;schoolRoot.localRotation=Quaternion.Euler(0,yaw,0);
        }
        Residents("Reef fish by the arch",V(17.6f,-1.08f,-9.8f),24f);
        Residents("Reef fish by the eelgrass",V(13.6f,-1.57f,1.4f),-31f);
        Residents("Southern reef fish",V(7.8f,-1.58f,-13.9f),56f);
        Residents("Western reef fish",V(-23.5f,-2.35f,-5f),-28f);
        Residents("Northern reef fish",V(-4f,-2.05f,24f),17f);
    }
}

