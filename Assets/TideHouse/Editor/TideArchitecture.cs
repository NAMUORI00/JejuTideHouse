using UnityEngine;
using UdonSharpEditor;

public static partial class TideHouse
{
    const float Floor=.705f, Upper=3.49f, StairOpeningFront=-1.96f;
    static Material charcoal, oak, putty, denim, tile, satin;
    static Transform[] rotors;
    static Transform In(string n,Vector3 p,float angle=0,Transform parent=null)
    {
        var t=Group(n,parent?parent:cabin);t.localPosition=p;t.localRotation=Quaternion.Euler(0,angle,0);return t;
    }
    static void Slab(Transform parent,string n,float x0,float x1,float z0,float z1,float top,float deep,Material m,bool col=true)
        =>Box(parent,n,V((x0+x1)/2,top-deep/2,(z0+z1)/2),V(x1-x0,deep,z1-z0),m,col);
    // Wall segments run along their local X axis. South-facing faces look toward -Z.
    static Transform Wall(string n,Vector3 p,float yaw,float w,float h,Material outside,bool lightInterior=true)
    {
        var t=In(n,p,yaw);Box(t,"Structure",V(0,h/2,0),V(w,h,.12f),outside,true);
        if(lightInterior)Box(t,"Interior lining",V(0,h/2,.069f),V(w-.016f,h-.016f,.02f),lining);
        int boards=Mathf.CeilToInt(w/.16f);
        for(int i=0;i<boards;i++)Box(t,"Rainscreen joint",V(-w/2+(i+.5f)*w/boards,h/2,-.068f),V(.014f,h,.02f),trim);
        return t;
    }
    static void Window(string n, Vector3 p,float yaw,float width,float height,int bays,float sill=.49f)
    {
        var t=In(n,p,yaw);
        if(sill>.01f)Box(t,"Insulated apron",V(0,sill/2,0),V(width,sill,.12f),exposed,true);
        Box(t,"Oiled sill",V(0,sill+.027f,0),V(width+.015f,.054f,.16f),timber);
        Box(t,"Header",V(0,height-.055f,0),V(width,.11f,.135f),charcoal);
        for(int i=0;i<=bays;i++)Box(t,"Slim mullion",V(-width/2+i*width/bays,(sill+height)/2,0),V(i==0||i==bays?.070f:.043f,height-sill,.09f),charcoal);
        Box(t,"Insulated glazing",V(0,(height+sill)/2,0),V(width-.07f,height-sill-.08f,.022f),glass,true);
    }
    static void Rail(Transform t,Vector3 a,Vector3 b,bool protect=true)
    {
        float length=(b-a).magnitude;int count=Mathf.CeilToInt(length/1.63f);
        for(int j=0;j<=count;j++){Vector3 q=Vector3.Lerp(a,b,(float)j/count);Rod(t,"Rail upright",q,q+Vector3.up*.94f,.022f,charcoal);}
        for(int line=1;line<=4;line++){float y=line==4?.94f:line*.225f;Rod(t,"Marine rail",a+Vector3.up*y,b+Vector3.up*y,line==4?.028f:.007f,line==4?oak:satin);}
        if(protect){Vector3 d=b-a;var col=Bound(t,"Guard",.5f*(a+b)+Vector3.up*.46f,V(.05f,.92f,length));col.transform.localRotation=Quaternion.LookRotation(d);}
    }
    static void Slide(string n,Vector3 p,float yaw,float width,float height,bool opaque,int slideDirection)
    {
        var track=In(n,p,yaw);Box(track,"Top track",V(width*slideDirection*.45f,height,0),V(width*1.93f,.085f,.108f),charcoal);
        Box(track,"Flush guide",V(0,.009f,0),V(width,.018f,.085f),satin);
        var leaf=Group("Moving sash",track);
        Box(leaf,"Panel",V(0,height/2,0),V(width-.03f,height-.06f,.045f),opaque?oak:glass);
        foreach(float sign in new[]{-1,1})Box(leaf,"Stile",V(sign*(width/2-.029f),height/2,0),V(.058f,height-.02f,.078f),charcoal);
        foreach(float y in new[]{.064f,height-.06f})Box(leaf,"Rail",V(0,y,0),V(width,.096f,.079f),charcoal);
        var button=Group("Door latch",leaf);
        var ctl=button.gameObject.AddUdonSharpComponent<TideSlider>();
        ctl.leaf=leaf;
        FitClickLeaf(ctl,width,height,slideDirection,opaque);
    }
    static void NewHouse()
    {
        charcoal=Finish("Charcoal aluminium","36464A",.37f,null,.37f);oak=Finish("Cabinet oak","C4A584",.29f,"deck_wood");
        putty=Finish("Mineral composite","D6D1BF",.29f);denim=Finish("Indigo wool","566B79",.13f,"woven_fabric");
        tile=Finish("Sea glass ceramic","9CB6AD",.46f);satin=Finish("Brushed alloy","ACB3AE",.46f,null,.67f);
        var baseHull=In("Welded pontoon",V(0,-.45f,-1.50f));Shape(baseHull,"Hull",Rounded("New displacement hull",13.64f,14.65f,.95f,.67f,.23f),hull);
        var belt=In("Perimeter rub rail",V(0,.405f,-1.50f));Shape(belt,"Rail",Rounded("New rub rail",13.71f,14.72f,.12f,.67f,.03f),charcoal);
        var boarding=In("Larch deck",V(0,.52f,-1.50f));Shape(boarding,"Outer deck",Rounded("Full veranda",13.64f,14.65f,.14f,.67f,.026f),deck);
        Bound(cabin,"Veranda footing",V(0,.59f,-1.50f),V(13.42f,.14f,14.40f));
        Slab(cabin,"Oak ground floor",-3.32f,3.32f,-2.65f,4.67f,Floor,.075f,timber);
        ObservationRoom();
        Window("Port living light",V(-3.30f,Floor,-1.71f),90,1.85f,2.66f,1,.62f);
        Wall("Stair enclosure",V(-3.30f,Floor,.45f),90,2.46f,2.66f,exposed);
        Window("Stair ribbon",V(-3.30f,Floor,2.51f),90,1.65f,2.66f,1,1.41f);
        Wall("Library side",V(-3.30f,Floor,4.0f),90,1.33f,2.66f,exposed);
        Window("Starboard corner",V(3.30f,Floor,-2.34f),-90,.62f,2.66f,1,.4f);
        Slide("Sliding veranda entry",V(3.30f,Floor,-1.34f),-90,1.35f,2.60f,false,1);
        Window("Kitchen ribbon",V(3.30f,Floor,.74f),-90,2.81f,2.66f,2,.99f);
        Wall("Weatherboard service wall",V(3.30f,Floor,3.41f),-90,2.52f,2.66f,exposed);
        Window("Library window",V(-1.72f,Floor,4.65f),180,3.20f,2.66f,2,.88f);
        Wall("Aft bulkhead",V(1.60f,Floor,4.65f),180,3.44f,2.66f,exposed);
        // Continuous upper floor except for an opening directly over the staircase.
        Slab(cabin,"Gallery deck", -1.87f,3.50f,-2.88f,4.88f,Upper,.16f,deck);
        Slab(cabin,"Stair landing",-3.49f,-1.87f,2.30f,4.88f,Upper,.16f,deck);
        Slab(cabin,"Forward edge over stair",-3.49f,-1.87f,-2.88f,StairOpeningFront,Upper,.16f,deck);
        foreach(float x in new[]{-3.40f,3.40f})Box(rafters,"Dark edge flashing",V(x,Upper-.102f,.97f),V(.15f,.21f,7.91f),charcoal);
        foreach(float z in new[]{-2.85f,4.84f})Box(rafters,"Deck fascia",V(0,Upper-.102f,z),V(6.91f,.21f,.12f),charcoal);
        for(int i=0;i<8;i++){float z=-2.42f+i*.94f;float left=z<StairOpeningFront || z>2.29f?-3.27f:-1.87f;
            Box(rafters,"Exposed oak joist",V((left+3.28f)/2,Upper-.205f,z),V(3.28f-left,.10f,.083f),oak);}
        Stairs();
        foreach(float x in new[]{-6.64f,6.64f}){
            if(x>0){Rail(cabin,V(x,.66f,-8.62f),V(x,.66f,-2.86f));Rail(cabin,V(x,.66f,-1.95f),V(x,.66f,5.65f));}
            else Rail(cabin,V(x,.66f,-8.62f),V(x,.66f,5.65f));
            foreach(float z in FenderStations(x>0)){
                Ell(cabin,"Rubber fender",V(Mathf.Sign(x)*6.922f,.14f,z),V(.19f,.66f,.22f),dark);
                Rod(cabin,"Fender pendant",V(x,.72f,z+.06f),V(Mathf.Sign(x)*6.806f,.697f,z+.017f),.010f,brass);}}
        Rail(cabin,V(-6.64f,.66f,-8.62f),V(6.64f,.66f,-8.62f));Rail(cabin,V(-6.64f,.66f,5.65f),V(6.64f,.66f,5.65f));
        UpperHouse();
    }
    static void Stairs()
    {
        const float from=-1.84f, run=4.14f;const int count=17;
        for(int i=0;i<count;i++){
            float rise=(Upper-Floor)*(i+1)/count;
            Slab(cabin,"Oak tread",-3.18f,-1.94f,from+i*run/count,from+(i+1)*run/count+.005f,Floor+rise,.052f,oak,false);
            Box(cabin,"Closed riser",V(-2.56f,Floor+rise-(Upper-Floor)/count*.5f,from+i*run/count+.014f),V(1.21f,(Upper-Floor)/count,.035f),lining);}
        Vector3 a=V(-2.56f,Floor-.015f,from-.13f),b=V(-2.56f,Upper-.015f,2.30f);
        var ramp=Bound(cabin,"Continuous stair walking surface",(a+b)/2-Vector3.up*.041f,V(1.24f,.09f,Vector3.Distance(a,b)));
        ramp.transform.localRotation=Quaternion.LookRotation(b-a);
        foreach(float x in new[]{-3.18f,-1.94f}){
            Vector3 low=V(x,Floor+.98f,from),high=V(x,Upper+.98f,2.30f);
            Rod(cabin,"Stair handrail",low,high,.026f,oak);
            for(int j=0;j<6;j++){var q=Vector3.Lerp(low,high,j/5f);Rod(cabin,"Baluster",q-Vector3.up*.96f,q,.015f,charcoal);}
            for(int step=0;step<count;step++){
                float u=(step+.5f)/count;
                Bound(cabin,"Stair side",V(x,Mathf.Lerp(Floor,Upper,u)+.45f,from+u*run),V(.04f,.90f,run/count));}}
    }
    static void UpperHouse()
    {
        Window("Upper ocean glass",V(-.29f,Upper,1.04f),0,2.37f,2.36f,2,.32f);
        Slide("Terrace slider",V(1.59f,Upper,1.02f),0,1.37f,2.31f,false,-1);
        Wall("Upper wind cheek",V(2.78f,Upper,1.04f),0,1.01f,2.36f,exposed);
        Window("Upper east glass",V(3.30f,Upper,2.07f),-90,2.07f,2.36f,2,.49f);
        Wall("Bed alcove",V(3.30f,Upper,3.89f),-90,1.57f,2.36f,exposed);
        Wall("Headboard wall",V(.91f,Upper,4.65f),180,4.80f,2.36f,exposed);
        Wall("Port return",V(-1.47f,Upper,1.60f),90,1.11f,2.36f,exposed);
        Wall("Upper door header",V(-1.47f,Upper+2.08f,2.87f),90,1.43f,.28f,exposed);
        Wall("Upper aft return",V(-1.47f,Upper,4.12f),90,1.07f,2.36f,exposed);
        Slab(rafters,"Upper cedar soffit",-1.74f,3.59f,.76f,4.94f,Upper+2.42f,.08f,lining);
        Slab(rafters,"Folded zinc canopy",-1.78f,3.63f,.72f,4.98f,Upper+2.52f,.12f,zinc);
        for(int j=0;j<13;j++){float x=-1.69f+j*.433f;Rod(rafters,"Roof seam",V(x,6.012f,.76f),V(x,6.012f,4.94f),.015f,charcoal);}
        foreach(float z in new[]{.70f,4.98f})Box(rafters,"Folded fascia",V(.92f,Upper+2.415f,z),V(5.43f,.23f,.08f),charcoal);
        foreach(float x in new[]{-1.76f,3.61f})Box(rafters,"Folded fascia",V(x,Upper+2.415f,2.85f),V(.08f,.23f,4.32f),charcoal);
        // Exterior safety rails surround the terrace and the open stairwell.
        Rail(cabin,V(-3.38f,Upper,-2.77f),V(3.39f,Upper,-2.77f));
        Rail(cabin,V(3.39f,Upper,-2.77f),V(3.39f,Upper,.99f));
        Rail(cabin,V(-3.38f,Upper,-2.77f),V(-3.38f,Upper,4.73f));
        Rail(cabin,V(-3.38f,Upper,4.73f),V(-1.45f,Upper,4.73f));
        StairOpeningRails();
    }
    static void StairOpeningRails()
    {
        var rails=Group("Stair opening rails",cabin);
        Rail(rails,V(-1.85f,Upper,StairOpeningFront),V(-1.85f,Upper,2.29f));
        Rail(rails,V(-3.38f,Upper,StairOpeningFront),V(-1.86f,Upper,StairOpeningFront));
    }
}
