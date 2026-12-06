using UnityEngine;

public static partial class TideHouse
{
    static void ObservationRoom()
    {
        const float halfWidth=5.75f, fore=-7.67f, aft=-2.65f;
        Slab(cabin,"Panoramic lounge floor",-halfWidth,halfWidth,fore,aft,Floor,.075f,timber);
        Window("South picture window",V(0,Floor,fore+.02f),0,halfWidth*2,2.66f,6,.31f);
        foreach(int side in new[]{-1,1}){
            Window("Wraparound window "+side,V(side*(halfWidth-.02f),Floor,(fore+aft)/2),side*-90,aft-fore,2.66f,3,.31f);
            Window("Return light "+side,V(side*4.53f,Floor,aft),180,2.44f,2.66f,1,.65f);
        }
        // Two glazed roof lights share a continuous timber ring and a central zinc spine.
        const float top=3.415f;
        Slab(rafters,"Forward eave",-5.99f,5.99f,-7.90f,-7.25f,top,.16f,lining);
        Slab(rafters,"Rear eave",-5.99f,5.99f,-3.48f,-2.88f,top,.16f,lining);
        foreach(int side in new[]{-1,1}){
            Slab(rafters,"Outer roof",side*5.02f-.98f,side*5.02f+.98f,-7.25f,-3.48f,top,.16f,lining);
            Slab(rafters,"Transom roof",side*4.75f-1.15f,side*4.75f+1.15f,-2.88f,-2.46f,top,.16f,lining);
            Slab(rafters,"Transom closure",side*3.55f-.06f,side*3.55f+.06f,-2.88f,-2.62f,top,.16f,lining);
            Slab(rafters,"Laminated skylight",side*2.20f-1.84f,side*2.20f+1.84f,-7.25f,-3.48f,top-.045f,.030f,glass);
        }
        Slab(rafters,"Central roof spine",-.36f,.36f,-7.25f,-3.48f,top,.16f,lining);
        for(int i=0;i<4;i++){
            float z=-7.28f+i*1.275f;
            Box(rafters,"Glulam rafter",V(0,top-.161f,z),V(11.63f,.19f,.086f),oak);
        }
        foreach(float x in new[]{-5.88f,5.88f})Box(rafters,"Eave flashing",V(x,top-.013f,-5.21f),V(.095f,.19f,5.36f),charcoal);
        Box(rafters,"Front flashing",V(0,top-.013f,-7.86f),V(11.94f,.19f,.10f),charcoal);
    }

    static void WindowSeats()
    {
        foreach(int side in new[]{-1,1}){
            Settee("Window bow "+side,V(side*2.16f,Floor,-5.94f),180,3,moss,.92f);
            Settee("Window beam "+side,V(side*4.55f,Floor,-4.38f),90*side,3,denim,.92f);
            // Low side tables leave the floor between the four sofas open.
            var table=In("Stoneware ledge",V(side*4.43f,Floor,-6.31f),0,decor);
            Bound(table,"Side table clearance",V(0,.235f,0),V(.39f,.47f,.39f));
            Rod(table,"Oak pedestal",V(0,.02f,0),V(0,.44f,0),.065f,oak);
            Rod(table,"Foot",V(0,.012f,0),V(0,.046f,0),.18f,trim);
            Rod(table,"Round tabletop",V(0,.44f,0),V(0,.472f,0),.22f,timber);
            Rod(table,"Hand thrown cup",V(.035f,.472f,0),V(.035f,.55f,0),.043f,tile);
            var lamp=V(side*3.21f,2.85f,-3.54f);
            Rod(decor,"Lounge pendant flex",lamp+Vector3.up*.05f,V(lamp.x,3.34f,lamp.z),.008f,dark);
            Ell(decor,"Reading light opal",lamp,V(.22f,.12f,.22f),amber);
            Ell(decor,"Brushed brass reflector",lamp+Vector3.up*.047f,V(.245f,.075f,.245f),brass);
            Box(decor,"Footwell lamp",V(side*5.64f,Floor+.22f,-4.82f),V(.04f,.074f,.32f),amber);
        }
        Pad("Window lounge runner",V(0,Floor+.004f,-4.07f),5.55f,1.48f,.013f,wool);
    }
}
