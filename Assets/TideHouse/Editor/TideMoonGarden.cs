using System;
using System.Collections.Generic;
using System.Linq;
using JejuCozyLoft;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.Udon;
using Object=UnityEngine.Object;

public static partial class TideHouse
{
    const string ShelfName="13 | Moon garden";
    sealed class MoonGarden
    {
        readonly ReefMesh coral=new ReefMesh(), motes=new ReefMesh(), fittings=new ReefMesh();
        readonly System.Random rng=new System.Random(6208);
        readonly List<Vector3> sites=new List<Vector3>();
        readonly MeshCollider shelf;
        readonly Transform roots;
        readonly Texture2D waves;
        readonly JejuTimeWeatherController weather;
        float Uniform(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        public MoonGarden(Transform root,JejuTimeWeatherController wx,Texture2D light)
        {
            roots=root;weather=wx;waves=light;
            shelf=GameObject.Find("Submerged sand").GetComponent<MeshCollider>();
        }
        Material Tool(string label,int kind)
        {
            var material=MarineMaterial(label,"Submerged bronze");
            material.SetFloat("_Kind",kind);material.SetTexture("_Wash",waves);
            return material;
        }
        public void Metalwork()
        {
            var patina=Tool("Tinned keel",0);
            GameObject.Find("Welded pontoon").transform.Find("Hull").GetComponent<MeshRenderer>().sharedMaterial=patina;
            var silver=Tool("Grip sleeves",1);
            foreach(var mesh in GameObject.Find("04 | Basalt shallows").GetComponentsInChildren<MeshRenderer>(true))
                if(mesh.name=="Boarding ladder"||mesh.name=="Textured ladder tread")mesh.sharedMaterial=silver;
            Color gold=new Color(.34f,.16f,.044f), nickel=new Color(.016f,.058f,.07f);
            foreach(var door in Object.FindObjectsOfType<TideDive>(true)){
                bool below=door.transform.position.y<0;
                var centre=below?V(6.91f,-3.425f,-2.23f):V(6.672f,1.495f,-2.23f);
                door.transform.position=centre;
                var side=below?Vector3.right:Vector3.left;
                var finger=below?Vector3.up:Vector3.down;
                // This replaces only the visible rectangular placeholder. Keep the
                // original interaction, one-shot audio and local landing references.
                door.transform.Find("Enamel ladder plate").gameObject.SetActive(false);
                var col=door.GetComponent<BoxCollider>();
                col.center=side*.04f;col.size=V(.154f,.224f,.225f);
                door.GetComponent<UdonBehaviour>().proximity=2.68f;
                var cap=centre+side*.090f;
                var front=cap+side*.006f;
                fittings.Tube(new[]{centre-side*.04f,centre,centre+side*.076f,cap},
                    new[]{.067f,.094f,.094f,.082f},nickel,gold,24);
                fittings.Tube(new[]{cap,front,front+side*.001f},new[]{.082f,.074f,.0001f},nickel,nickel,24);
                Color pearl=below?new Color(.31f,.80f,.69f):new Color(.81f,.64f,.29f);
                var tip=front+side*.007f;
                fittings.Tube(new[]{tip+Vector3.forward*.039f-finger*.011f,tip+finger*.026f,tip-Vector3.forward*.039f-finger*.011f},
                    new[]{.007f,.008f,.007f},pearl,pearl,10);
                fittings.Tube(new[]{tip-finger*.043f,tip+finger*.022f},new[]{.006f,.006f},pearl,pearl,9);
                void Band(float radius,float thickness,Color tint){
                    Vector3[] p=new Vector3[33];float[] t=new float[33];
                    for(int j=0;j<p.Length;j++){
                        p[j]=tip-side*.005f+V(0,Mathf.Sin(j*Mathf.PI/16),Mathf.Cos(j*Mathf.PI/16))*radius;
                        t[j]=thickness;
                    }
                    fittings.Tube(p,t,tint,tint,6);
                }
                Band(.07f,.0041f,pearl*.78f);
                Band(.085f,.006f,gold);
            }
            for(int j=-1;j<2;j+=2){
                float z=-2.485f+.255f*j;
                fittings.Tube(new[]{V(6.60f,-.78f,z),V(6.91f,-.78f,z)},new[]{.062f,.053f},nickel,gold,12);
                for(int step=0;step<8;step++){
                    float h=-4.49f+.30f*step;
                    fittings.Tube(new[]{V(6.91f,h,z),V(6.91f,h+.045f,z)},new[]{.045f,.045f},nickel,gold,12);
                }
            }
        }
        public void Controls(TideLocalViews views)
        {
            var station=views.reefMirror.transform.parent.GetComponent<JejuMirrorController>();
            if(!station||!station.opacitySlider)throw new Exception("Missing local mirror controls");
            var panel=station.opacitySlider.transform.parent;
            var basePos=panel.position;
            if(basePos.y>=-.5f)throw new Exception("Wrong control height");
            views.reefControls=panel.gameObject;
            views.reefControls.SetActive(false);
            UdonSharpEditorUtility.CopyProxyToUdon(views);
            var pivot=basePos-Vector3.forward*.061f;
            float y=BedHeight(pivot.x,pivot.z);
            if(shelf.Raycast(new Ray(pivot+Vector3.up*1.7f,Vector3.down),out var foot,6))y=foot.point.y;
            Color film=new Color(.011f,.029f,.043f), brass=new Color(.038f,.053f,.069f);
            // A folding inspection panel, held on a post. Leave a small oval of
            // sea glass in sight so the mirror can be found without an open menu.
            Vector3 basePoint=V(pivot.x,y-.06f,pivot.z);
            fittings.Tube(new[]{basePoint,basePoint+Vector3.up*.112f,basePoint+Vector3.up*.175f,pivot},
                new[]{.087f,.071f,.014f,.014f},film,brass,12);
            fittings.Tube(new[]{pivot-Vector3.right*.064f,pivot+Vector3.right*.064f},new[]{.015f,.015f},brass,brass,12);
            Vector3[] rim=new Vector3[29];float[] wire=new float[29];
            for(int k=0;k<rim.Length;k++){
                float a=k*Mathf.PI/14;
                rim[k]=pivot+V(.052f*Mathf.Cos(a),.064f*Mathf.Sin(a),.019f);wire[k]=.0065f;
            }
            fittings.Tube(rim,wire,new Color(.076f,.215f,.197f),new Color(.084f,.196f,.201f),6);
            WaterShape(roots,"Diver fittings",fittings.Save("Diver fittings"),Tool("Beach glass and bronze",3));
        }
        void Colony(float x,float z,float h,float yaw,int phase)
        {
            if(InReefWalk(x,z))return;
            if(!shelf.Raycast(new Ray(V(x,1,z),Vector3.down),out var hit,8)||hit.normal.y<.34f)return;
            var start=hit.point-hit.normal*.044f;
            float irregular=.5f+.5f*Mathf.Sin(phase*.87f+x*1.98f+z*.41f);
            h=Mathf.Min(h*(.71f+.49f*irregular),-.60f-start.y);
            if(h<.26f)return;
            sites.Add(start);
            float angle=Mathf.Deg2Rad*yaw;
            var east=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var back=Vector3.Cross(east,Vector3.up);
            var up=(Vector3.Lerp(Vector3.up,hit.normal,.41f)+east*(irregular-.5f)*.62f+back*.072f).normalized;
            int first=coral.vertices.Count;
            Color wine=new Color(.16f,.038f,.07f,.084f);
            Color rose=new Color(.89f,.211f,.139f,.56f);
            Color ice=new Color(.088f,.51f,.56f,.58f);
            Color violet=new Color(.516f,.217f,.725f,.59f);
            Color glow=Color.Lerp(phase%3==0?rose:phase%3==1?ice:violet,new Color(.32f,.153f,.29f,.42f),.39f*irregular);
            // Branchlets thicken at the holdfast, which is tucked into a group of rosettes.
            for(int z0=0;z0<4;z0++){
                float aa=1.57f*z0+x;
                var off=(Mathf.Sin(aa)*east+Mathf.Cos(aa)*back)*Uniform(.059f,.113f)*h;
                coral.Tube(new[]{start+off,start+off*.72f+up*h*.081f,start+up*h*.097f},
                    new[]{.039f*h,.033f*h,.016f*h},wine,Color.Lerp(wine,glow,.25f),6);
            }
            var crown=start+up*h*.092f;
            coral.Tube(new[]{start,crown},new[]{.031f*h,.019f*h},wine,Color.Lerp(wine,glow,.18f),8);
            var tipColour=Color.Lerp(glow,new Color(.62f,.84f,.76f,.61f),.29f);
            int stems=2+phase%3;
            for(int j=-stems;j<stems+1;j++){
                float k=j/(float)stems;
                float reach=Uniform(.56f,1.05f)*(1-.49f*k*k);
                float twist=Uniform(-.126f,.126f);
                Vector3 At(float q)=>crown+h*(up*(q*reach)+east*((.29f+.33f*irregular)*k*q*(1.72f-.72f*q)+twist*q*q+.034f*q*Mathf.Sin(7.3f*q+j))+
                    back*(.057f*Mathf.Sin(q*4.1f+phase*.43f+j)*q+.071f*k*q));
                var a0=At(0);var a1=At(.21f);var a2=At(.46f);var a3=At(.74f);var a4=At(1);
                coral.Tube(new[]{a0,a1,a2,a3,a4},new[]{.015f*h,.011f*h,.008f*h,.0058f*h,.002f*h},Color.Lerp(wine,glow,.2f),glow,5);
                for(int arm=0;arm<6;arm++){
                    float u=.15f+.131f*arm+Uniform(-.045f,.045f);
                    float sign=(arm+j+30)%2==1?1:-1;
                    var begin=At(u);
                    float size=h*Uniform(.53f,.96f);
                    var half=begin+size*(sign*.067f*east+.063f*up+back*Uniform(-.03f,.03f));
                    var bud=half+size*(sign*Uniform(.03f,.07f)*east+up*Uniform(.065f,.139f)+back*Uniform(-.022f,.022f));
                    coral.Tube(new[]{begin,half,bud},new[]{.0071f*h,.0055f*h,.0027f*h},Color.Lerp(wine,glow,u),tipColour,5);
                    if((arm+j+phase)%3==0){
                        var fork=Vector3.Lerp(half,bud,.86f)-east*sign*size*.075f;
                        coral.Tube(new[]{half,fork},new[]{.0038f*h,.0017f*h},glow,tipColour,4);
                    }
                    if(Uniform(0,1)<.31f)motes.Point(bud,Uniform(.047f,.087f)*Mathf.Sqrt(h),Uniform(.2f,17f),tipColour*.68f,Mathf.Max(0,bud.y-start.y));
                }
            }
            for(int j=first;j<coral.vertices.Count;j++)coral.data.Add(new Vector2(Mathf.Max(0,coral.vertices[j].y-start.y),0));
        }
        public void Garden()
        {
            // Leave the marked loop, the mirror approach and the ladder apron open.
            Colony(10.28f,-3.08f,.67f,68,0); Colony(10.78f,-3.58f,.54f,38,2);
            Colony(12.64f,-2.90f,1.09f,23,1);Colony(12.03f,-2.62f,.54f,47,0);
            Colony(10.77f,-.03f,.78f,97,2); Colony(11.6f,-.20f,.48f,89,1);
            Colony(11.33f,-5.64f,.97f,64,1);Colony(10.08f,-6.4f,.53f,72,0);
            Colony(15.11f,.54f,.77f,157,0);Colony(16.24f,-4.38f,1.05f,112,2);
            Colony(18.64f,-5.46f,1.06f,57,1);Colony(19.80f,-5.52f,.69f,43,0);
            Colony(16.93f,-10.39f,.72f,18,0);Colony(13.11f,-7.67f,.51f,152,2);
            Colony(6.38f,-7.53f,.70f,49,1);Colony(4.87f,-10.11f,1.01f,36,0);
            if(sites.Count<8||coral.vertices.Count>=63000)throw new Exception("Fan distribution "+sites.Count);
            var lower=new TidalGarden(shelf,665);
            for(int i=0;i<sites.Count;i++){
                var s=sites[i];
                lower.Thicket(s.x,s.z,.54f,.29f,i*47,8,.27f,false);
                if(i%2==0)lower.Colony(s.x,s.z,.27f,3,.33f,5);
                if(i%3==0)lower.RockGarden(s.x+.16f,s.z-.085f,.37f);
            }
            lower.Save(roots,"Sheltered understory",Load<Material>(Root+"Materials/Kelp canopy.mat"));
            WaterShape(roots,"Blue hour coral",coral.Save("Moon garden fans",.92f),weather.reefGlow);
            for(int cloud=0;cloud<11;cloud++){
                float cx=Uniform(7.3f,19f),cz=Uniform(-12f,5.8f);
                for(int j=0;j<28;j++){
                    float x=cx+Uniform(-2.75f,2.75f),z=cz+Uniform(-2.68f,2.68f);
                    float depth=Uniform(-3.89f,-.61f);
                    if(Mathf.Abs(x-7.48f)<1.95f&&Mathf.Abs(z+2.49f)<1.84f)continue;
                    if(!shelf.Raycast(new Ray(V(x,1,z),Vector3.down),out var bed,8)||bed.point.y>depth-.27f)continue;
                    var c=Color.Lerp(new Color(.114f,.394f,.43f),new Color(.14f,.19f,.49f),Uniform(0,.91f));
                    if(j%8==0)c=new Color(.42f,.21f,.107f);
                    motes.Point(V(x,depth,z),Uniform(.047f,.133f),Uniform(0,23f),c);
                }
            }
            WaterShape(roots,"Lights on the current",motes.Save("Blue hour motes",2.77f),weather.planktonGlow);
            Debug.Log("PEARL_GARDEN fans="+sites.Count+" polypAndMotes="+motes.vertices.Count/4+" triangles="+(coral.triangles.Count+motes.triangles.Count+fittings.triangles.Count)/3);
        }
    }
    public static void RefreshNightGarden()
    {
        if(SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open the furnished house first");
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var views=Object.FindObjectOfType<TideLocalViews>();
        if(!views||!wx||!wx.fixedNight)throw new Exception("Missing cabin");
        var old=GameObject.Find(ShelfName);
        if(old)Object.DestroyImmediate(old);
        var art=Group(ShelfName);
        var texture=RefractedTiles();
        foreach(var surface in wx.submergedSurfaces)if(surface.HasProperty("_Wash")){
            surface.SetTexture("_Wash",texture);EditorUtility.SetDirty(surface);
        }
        Physics.SyncTransforms();
        GrowTidalGardens(GameObject.Find("Submerged sand").GetComponent<MeshCollider>(),Load<Material>(Root+"Materials/Kelp canopy.mat"));
        var garden=new MoonGarden(art,wx,texture);
        garden.Metalwork();
        garden.Controls(views);
        garden.Garden();
        SeatBoardingHardware();
        Physics.SyncTransforms();
        if(art.GetComponentsInChildren<Collider>(true).Length>0)throw new Exception("Reef detail must not block travel");
        foreach(var renderer in art.GetComponentsInChildren<MeshRenderer>(true))
            if(!renderer.sharedMaterial || !renderer.sharedMaterial.shader || ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader))
                throw new Exception("Reef surface: "+renderer.name);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
