using System.Collections.Generic;
using UnityEngine;

public static partial class TideHouse
{
    static void Settee(string name,Vector3 foot,float yaw,int places,Material fabric,float spacing=.77f)
    {
        float w=places*spacing+.14f;var t=In(name,foot,yaw,decor);
        Box(t,"Recessed plinth",V(0,.175f,0),V(w-.12f,.34f,.65f),trim,true);
        Box(t,"Oak apron",V(0,.326f,0),V(w,.15f,.74f),oak);
        for(int i=0;i<places;i++){
            float x=(i-(places-1)*.5f)*spacing;var footPad=Group("Cushion",t);footPad.localPosition=V(x,.397f,.018f);
            Shape(footPad,"Boxed seat",Rounded("Settee cushion "+spacing,spacing-.021f,.68f,.112f,.066f,.03f),fabric);
            var back=Group("Upholstered back",t);back.localPosition=V(x,.49f,-.249f);back.localRotation=Quaternion.Euler(-9,0,0);
            Shape(back,"Back bolster",Rounded("Cushioned back "+spacing,spacing-.023f,.159f,.43f,.065f,.029f),fabric);
        }
        for(int i=0;i<2;i++){
            float x=(i==0?-1:1)*(w/2-.025f);
            for(int j=0;j<2;j++)Rod(t,"Arm standard",V(x,.33f,-.23f+j*.48f),V(x,.666f,-.23f+j*.48f),.020f,brass);
            Box(t,"Oak arm",V(x,.674f,.008f),V(.064f,.046f,.59f),oak);}
    }
    static void Dish(Transform parent,string name,Vector3 p,float r,float depth,Material m)
    {
        // A revolved concave bowl has a rim and an actual depressed interior.
        var vs=new List<Vector3>();var triangles=new List<int>();
        var radii=new[]{.01f,.49f,.87f,1f,.97f,.82f,.43f,.01f};
        var heights=new[]{-.97f,-.95f,-.51f,0,.05f,-.42f,-.79f,-.8f};
        for(int k=0;k<radii.Length;k++)for(int j=0;j<48;j++){
            float a=j*Mathf.PI*2/48;vs.Add(V(Mathf.Cos(a)*r*radii[k],heights[k]*depth,Mathf.Sin(a)*r*radii[k]));
            if(k==0)continue;int n=k*48+j,nn=k*48+(j+1)%48;triangles.AddRange(new[]{n-48,n,nn-48,nn-48,n,nn});}
        var t=In(name,p,0,parent);Shape(t,name,SaveMesh(name,vs,triangles),m);
    }
    static void Faucet(Transform t,Vector3 pos,float scale)
    {
        Vector3[] points={V(0,0,0),V(0,.21f,0),V(0,.255f,-.025f),V(0,.268f,-.072f),V(0,.257f,-.133f),V(0,.213f,-.147f)};
        for(int i=1;i<points.Length;i++)Rod(t,"Bent tap",pos+scale*points[i-1],pos+scale*points[i],.013f*scale,satin);
        Rod(t,"Mixer lever",pos+V(.018f,.065f,0)*scale,pos+V(.083f,.114f,0)*scale,.009f*scale,brass);
    }
    static void Galley()
    {
        var t=In("Indigo galley",V(3.10f,Floor,.76f),90,decor);
        Box(t,"Cabinet carcass",V(0,.415f,-.11f),V(2.66f,.77f,.64f),denim,true);
        for(int i=0;i<4;i++){float x=-.99f+i*.66f;
            Box(t,"Flush door",V(x,.47f,-.446f),V(.642f,.63f,.035f),i==3?satin:oak);
            Rod(t,"Recess pull",V(x-.145f,.688f,-.47f),V(x+.145f,.688f,-.47f),.011f,dark);}
        // Four pieces of composite make a real sink aperture in the worktop.
        float h=.902f;
        Slab(t,"Quartz left",-1.38f,-.84f,-.50f,.226f,h,.055f,putty);
        Slab(t,"Quartz right",-.33f,1.38f,-.50f,.226f,h,.055f,putty);
        Slab(t,"Sink rear",-.84f,-.33f,.112f,.226f,h,.055f,putty);
        Slab(t,"Sink front",-.84f,-.33f,-.50f,-.389f,h,.055f,putty);
        var sink=In("Steel sink",V(-.585f,h-.052f,-.14f),0,t);
        Slab(sink,"Sink bottom",-.246f,.246f,-.239f,.242f,-.116f,.02f,satin,false);
        foreach(float sign in new[]{-1,1}){
            Box(sink,"Basin side",V(sign*.244f,-.035f,0),V(.018f,.168f,.51f),satin);
            Box(sink,"Basin end",V(0,-.035f,sign*.245f),V(.49f,.168f,.018f),satin);}
        Rod(sink,"Drain",V(0,-.116f,0),V(0,-.112f,0),.039f,dark);
        Faucet(t,V(-.6f,h,.152f),1);
        Box(t,"Induction glass",V(.695f,h+.011f,-.12f),V(.72f,.020f,.47f),charcoal);
        foreach(float x in new[]{.52f,.89f})for(int j=0;j<28;j++){float a=j*2*Mathf.PI/28,b=(j+1)*2*Mathf.PI/28;
            Rod(t,"Induction engraving",V(x+.13f*Mathf.Cos(a),h+.023f,-.12f+.13f*Mathf.Sin(a)),V(x+.13f*Mathf.Cos(b),h+.023f,-.12f+.13f*Mathf.Sin(b)),.0022f,satin);}
        Box(t,"Breadboard",V(-1.08f,h+.014f,-.125f),V(.30f,.028f,.41f),timber);
        Prop("CC0_Kitchen_Kettle",V(.88f,h+.023f,-.12f),-35,.83f,t);
        Box(t,"Cup shelf",V(.37f,1.58f,.095f),V(1.82f,.054f,.23f),oak);
        for(int i=0;i<3;i++){var q=V(-.31f+.25f*i,1.608f,.07f);Rod(t,"Stacked stoneware",q,q+Vector3.up*(.11f+i*.015f),.060f,i==1?tile:ivory);}
        foreach(float x in new[]{-.41f,1.11f})Box(t,"Shelf mullion",V(x,1.72f,.194f),V(.033f,1.63f,.054f),charcoal);
        foreach(float x in new[]{-.41f,1.11f})Rod(t,"Shelf support",V(x,1.39f,.204f),V(x,1.57f,-.005f),.012f,brass);
    }
    static void Rooms()
    {
        Pad("Lounge rug",V(-.15f,Floor+.004f,-.17f),3.14f,2.98f,.018f,wool);
        Settee("Horizon sofa",V(-.57f,Floor,1.01f),180,3,moss);
        WindowSeats();
        var table=Prop("CC0_Veranda_TeaTable",V(-.28f,Floor+.024f,-.34f),0,1.83f);
        float top=table.GetComponentInChildren<Renderer>().bounds.max.y;
        Bound(decor,"Tea table top",V(-.28f,top-.032f,-.34f),V(.91f,.065f,.91f));
        Prop("CC0_Kitchen_Kettle",V(-.44f,top,-.42f),-25,.86f);
        for(int i=0;i<3;i++){float x=-.49f+i*.21f;var q=V(x,top+.006f,-.10f);
            Rod(decor,"Celadon saucer",q,q+Vector3.up*.012f,.068f,tile);
            Rod(decor,"Tea cup",q+Vector3.up*.013f,q+Vector3.up*.087f,.044f,ivory);
            Rod(decor,"Oolong",q+Vector3.up*.087f,q+Vector3.up*.088f,.037f,trim);}
        Galley();
        Wall("Bath fore wall",V(2.19f,Floor,2.17f),0,2.16f,2.64f,exposed);
        Wall("Bath aft jamb",V(1.12f,Floor,4.15f),90,.99f,2.63f,exposed);
        Wall("Bath fore jamb",V(1.12f,Floor,2.39f),90,.45f,2.63f,exposed);
        Slide("Washroom pocket door",V(1.12f,Floor,3.12f),90,1.02f,2.12f,true,-1);
        Wall("Bath privacy header",V(1.12f,Floor+2.13f,3.12f),90,1.05f,.51f,exposed);
        Slab(decor,"Mineral wet room floor",1.19f,3.23f,2.24f,4.54f,Floor+.019f,.016f,tile);
        Prop("TevyCeramic",V(2.70f,Floor+.020f,4.18f),0,.96f);
        Bound(decor,"Porcelain footprint",V(2.70f,Floor+.24f,4.18f),V(.38f,.48f,.60f));
        var vanity=In("Vanity",V(2.35f,Floor,2.44f),180,decor);
        Box(vanity,"Vanity base",V(0,.41f,0),V(1.0f,.77f,.39f),oak,true);
        Slab(vanity,"Vanity top",-.54f,.54f,-.245f,.21f,.824f,.045f,putty);
        Dish(vanity,"Glazed washbowl",V(0,.98f,-.04f),.201f,.15f,ivory);
        Faucet(vanity,V(.016f,.83f,.146f),.97f);
        Box(vanity,"Medicine cabinet",V(0,1.55f,.144f),V(.70f,.56f,.10f),trim);
        Box(vanity,"Brushed mirror glass",V(0,1.55f,.085f),V(.674f,.537f,.015f),satin);
        Rod(decor,"Shower rail",V(3.14f,Floor+.89f,3.45f),V(3.14f,Floor+1.95f,3.45f),.013f,satin);
        Rod(decor,"Shower arm",V(3.14f,Floor+1.92f,3.45f),V(2.92f,Floor+1.92f,3.45f),.013f,satin);
        Ell(decor,"Shower rose",V(2.92f,Floor+1.89f,3.45f),V(.20f,.041f,.20f),satin);
        Box(decor,"Drain grille",V(2.90f,Floor+.024f,3.44f),V(.31f,.008f,.074f),charcoal);
        Box(decor,"Writing desk",V(-1.83f,Floor+.75f,4.26f),V(2.38f,.076f,.61f),oak,true);
        foreach(float x in new[]{-2.93f,-.74f})Box(decor,"Trestle",V(x,Floor+.35f,4.26f),V(.089f,.69f,.50f),charcoal,true);
        Prop("CC0_Desk_Books",V(-2.66f,Floor+.80f,4.29f),82,.85f);
        Prop("CC0_Desk_Vase",V(-.89f,Floor+.80f,4.36f),13,1.20f);
        Settee("Writing seat",V(-1.57f,Floor,3.48f),0,1,wool);
        var chart=Finish("Printed hydrographic chart","FFF9EE",.12f);chart.mainTexture=Load<Texture2D>(Root+"Materials/Outer reefs.png");
        Box(decor,"Chart oak frame",V(2.22f,2.55f,2.076f),V(1.43f,.89f,.063f),oak);
        Part(decor,"Local reef soundings",PrimitiveType.Quad,V(2.22f,2.55f,2.040f),V(1.35f,.81f,1),chart);
        Prop("CC0_Mirror_Plant",V(2.84f,1.63f,-.25f),-30,.65f);
        var pot=V(2.84f,1.63f,-.25f);Rod(decor,"Plant cachepot",pot,pot+Vector3.up*.13f,.095f,tile);Rod(decor,"Foliage stem",pot+Vector3.up*.126f,pot+Vector3.up*.29f,.006f,trim);
        Box(decor,"Plant coaster",pot-Vector3.up*.010f,V(.24f,.02f,.22f),oak);
        // Local pendant above the lounge and soft shelf lamps in the sleeping bay.
        foreach(var p in new[]{V(-.68f,2.64f,.18f),V(.34f,2.81f,.22f)}){
            Rod(decor,"Woven cord",p+Vector3.up*.102f,V(p.x,Upper-.166f,p.z),.007f,dark);
            Ell(decor,"Opal shade",p,V(.27f,.214f,.27f),amber);Rod(decor,"Brass cap",p+Vector3.up*.078f,p+Vector3.up*.126f,.043f,brass);}
        Slab(decor,"Berth plinth",.88f,2.83f,2.52f,4.56f,Upper+.31f,.31f,oak);
        Pad("Linen double mattress",V(1.855f,Upper+.31f,3.54f),1.92f,2.012f,.175f,wool);
        Pad("Folded indigo quilt",V(1.855f,Upper+.485f,3.25f),1.94f,1.42f,.099f,denim);
        for(int i=0;i<2;i++)Pad("Bed pillow "+i,V(1.40f+i*.91f,Upper+.484f,4.27f),.75f,.40f,.128f,wool);
        Settee("Upper lookout",V(-.36f,Upper,4.03f),180,2,moss);
        Settee("Terrace chaise",V(-.75f,Upper,-1.96f),28,2,wool);
        Settee("Terrace lounge",V(2.34f,Upper,-.96f),-55,2,denim);
        Prop("CC0_Veranda_TeaTable",V(.86f,Upper,-1.59f),12,1.2f);
        Prop("Prop_HandLantern",V(-1.05f,Upper+.11f,1.49f),31,1.13f);
        Slab(decor,"Lantern pedestal",-1.28f,-.84f,1.32f,1.68f,Upper+.11f,.11f,oak);
    }
}
