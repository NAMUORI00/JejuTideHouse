using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public static partial class TideHouse
{
    const string GearName="Ladder shoes and fender eyes";

    // Work from the rail posts on each side, including the split span at the
    // ladder. A pendant starts 60 mm aft of the centreline of each fender.
    static float[] FenderStations(bool starboard){
        float Port(int index)=>Lerp(-8.62f,5.65f,index/9f)-.06f;
        float Aft(int index)=>Lerp(-1.95f,5.65f,index/5f)-.06f;
        return starboard?new[]{Lerp(-8.62f,-2.86f,.75f)-.06f,Aft(3),Aft(4)}:
                         new[]{Port(4),Port(7),Port(8)};
    }

    sealed class BoardingHardware
    {
        readonly ReefMesh metal=new ReefMesh();
        readonly Color bronze=new Color(.227f,.123f,.051f);
        readonly Color nickel=new Color(.103f,.134f,.141f);
        readonly Color iron=new Color(.021f,.037f,.039f);
        readonly Color flax=new Color(.297f,.262f,.163f);
        readonly Color rubber=new Color(.012f,.021f,.024f);
        static Vector3 U=>Vector3.up;
        static Vector3 X=>Vector3.right;
        static Vector3 Z=>Vector3.forward;

        // Turned fittings close into the pipe that carries them. No cap
        // spans a tube, and the fillets have a true change of radius.
        void Turn(Vector3 a,Vector3 b,float inner,float outer,Color c,int rings=12){
            var d=(b-a).normalized;
            var f=Min((outer-inner)*.35f,(b-a).magnitude*.22f);
            var step=d*Max(.0006f,f);
            metal.Tube(new[]{a,a+step*.35f,a+step,b-step,b-step*.35f,b},
                new[]{inner,outer-f,outer,outer,outer-f,inner},c,c*.92f,rings);
        }
        void Bolt(Vector3 p,float r,float h,int count=6){
            metal.Tube(new[]{p-U*.003f,p+U*(h*.7f),p+U*h,p+U*(h+.0004f)},
                new[]{r,r,r*.86f,.0001f},nickel,bronze,count);
        }
        void Shoe(Vector3 p,float pipe,float flange){
            Turn(p-U*.008f,p+U*.023f,pipe*.89f,flange,iron,18);
            Turn(p+U*.014f,p+U*.061f,pipe*.92f,pipe+.012f,nickel,16);
            for(int j=0;j<4;j++){
                float angle=(j+.5f)*PI*.5f;
                var arm=(Cos(angle)*X+Sin(angle)*Z)*(flange-.014f);
                Bolt(p+arm+.020f*U,.0074f,.006f);
            }
        }
        public void Fender(float side,float z){
            var basePoint=V(6.64f*side,.66f,z+.06f);
            Turn(basePoint-U*.006f,basePoint+U*.019f,.018f,.054f,iron);
            Turn(basePoint+U*.028f,basePoint+U*.079f,.020f,.033f,bronze);
            // A deck fairlead keeps the line above the timber and outboard of
            // the black rub rail. A straight drop intersects both.
            var end=V(6.922f*side,.46f,z);
            var eye=V(6.806f*side,.697f,z+.017f);
            Turn(eye-.05f*U,eye-.009f*U,.008f,.034f,iron);
            Turn(eye-X*.021f,eye+X*.021f,.008f,.023f,bronze);
            var line=new[]{eye,V(side*6.846f,.691f,z+.009f),V(side*6.873f,.671f,z+.004f),
                V(side*6.895f,.635f,z),V(side*6.923f,.533f,z),end};
            metal.Tube(line,new[]{.010f,.011f,.011f,.011f,.011f,.011f},flax,flax*.72f,9);
            Turn(end+U*.069f,end+U*.018f,.009f,.0164f,bronze,9);
            Turn(end-U*.041f,end+U*.023f,.007f,.047f,iron,14);
            Turn(end-U*.036f,end-U*.006f,.043f,.051f,bronze,14);
        }
        public void Ladder(){
            foreach(float z in new[]{-2.74f,-2.23f}){
                Shoe(V(6.62f,.66f,z),.037f,.083f);
                // The upper dive control has its own enamel disc at -2.23.
                // Keep the brackets below its collider and out of the gap.
                var bend=V(6.91f,1.50f,z);
                Turn(bend-.176f*U,bend-.091f*U,.034f,.045f,nickel);
                Turn(bend-.153f*U,bend-.126f*U,.043f,.048f,bronze);
                Turn(bend-.118f*X,bend-.066f*X,.034f,.044f,nickel);
                metal.Tube(new[]{bend-.053f*U,bend-.032f*U,bend,bend+.02f*U,bend+.034f*U,bend+.04f*U},
                     new[]{.035f,.041f,.042f,.037f,.026f,.0002f},nickel,iron,16);
                if(z<-2.5f){
                    var socket=V(6.62f,1.50f,z);
                    metal.Tube(new[]{socket-U*.053f,socket-U*.03f,socket,socket+U*.019f,socket+U*.034f,socket+U*.041f},
                       new[]{.035f,.042f,.043f,.038f,.027f,.0002f},nickel,iron,16);
                }
                var anchor=V(6.91f,.19f,z);
                var dock=V(6.811f,.19f,z);
                Turn(dock-.058f*X,dock+.024f*X,.017f,.072f,iron);
                metal.Tube(new[]{dock,anchor},new[]{.031f,.023f},nickel,nickel,12);
                Turn(anchor-U*.043f,anchor+U*.043f,.033f,.045f,nickel);
                Turn(dock+X*.02f,dock+X*.044f,.026f,.037f,bronze);
                foreach(float y in new[]{.33f,.03f,-.27f,-.57f,-.87f,-1.17f,-1.47f,-1.77f})
                    Turn(V(6.91f,y-.041f,z),V(6.91f,y+.041f,z),.035f,.042f,iron);
            }
            for(int n=0;n<17;n++){
                var centre=V(6.91f,.33f-n*.30f,-2.485f);
                // Preserve the seven original amber wayfinding strips at
                // the port ends of alternate rungs below the waves.
                bool marked=n>=4 && n%2==0;
                Turn(centre-Z*(marked ? .098f : .176f),centre+Z*.176f,.024f,.033f,rubber);
                for(int i=marked ? -1 : -3;i<=3;i++){
                    var band=centre+i*Z*.044f;
                    Turn(band-Z*.006f,band+Z*.006f,.031f,.036f,iron,10);
                }
                foreach(int side in new[]{-1,1}){
                    if(marked&&side<0)continue;
                    var edge=centre+side*.195f*Z;
                    Turn(edge-Z*.013f,edge+Z*.013f,.024f,.031f,n%3==0?flax:bronze,10);
                }
            }
        }
        public void Cleats(){
            foreach(int side in new[]{-1,1}){
                var basePoint=V(6.08f*side,.66f,-8.17f);
                Turn(basePoint-U*.009f,basePoint+U*.022f,.059f,.096f,iron,20);
                for(int k=0;k<4;k++)Bolt(basePoint+.020f*U+.08f*(X*Cos(k*PI*.5f)+Z*Sin(k*PI*.5f)),.008f,.009f);
                foreach(int horn in new[]{-1,1}){
                    var tip=basePoint+.085f*U+Z*horn*.092f;
                    Turn(tip-Z*.008f,tip+Z*.008f,.020f,.025f,bronze);
                }
            }
        }
        public void Save(){
            var parent=GameObject.Find(ShelfName).transform;
            var reference=parent.Find("Diver fittings").GetComponent<Renderer>().sharedMaterial;
            var material=MarineMaterial("Patinated sockets","Submerged bronze");
            material.SetTexture("_Wash",reference.GetTexture("_Wash"));
            material.SetFloat("_Kind",4);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            var mesh=metal.Save(GearName);
            AssetDatabase.SaveAssetIfDirty(mesh);
            WaterShape(parent,GearName,mesh,material);
            var model=parent.Find(GearName);
            if((model.TransformPoint(Vector3.one)-Vector3.one).sqrMagnitude>1e-8f)
                throw new InvalidOperationException("Expected fittings in world space");
        }
    }

    static void FenderCheck(Transform rail){
        var mounts=rail.GetComponentsInChildren<MeshRenderer>(true).Where(o=>o.name=="Rubber fender").ToArray();
        if(mounts.Length!=6)throw new InvalidOperationException("Fender count");
        foreach(var m in mounts){
            var b=m.bounds;
            if(b.center.x>0 && b.max.z>-3.31f && b.min.z<-1.49f)throw new InvalidOperationException("Ladder clearance");
            float x=Sign(b.center.x);
            if(Abs(b.center.x)<6.92f)throw new InvalidOperationException("Fender in hull");
            if(!FenderStations(x>0).Any(z=>Abs(b.center.z-z)<.001f))throw new InvalidOperationException("Unseated fender");
        }
    }
    [MenuItem("Tide House/Coast/Seat boarding hardware")]
    public static void SeatBoardingHardware(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Open the water house");
        var rail=GameObject.Find("01 | House on the water").transform;
        if(GameObject.Find(GearName)){FenderCheck(rail);return;}
        var all=rail.GetComponentsInChildren<MeshRenderer>(true);
        var hardware=new BoardingHardware();
        foreach(float side in new[]{-1f,1f}){
            var target=FenderStations(side>0);
            foreach(string name in new[]{"Rubber fender","Fender pendant"}){
                var pieces=all.Where(f=>f.name==name&&Sign(f.bounds.center.x)==side).OrderBy(f=>f.bounds.center.z).ToArray();
                if(pieces.Length!=3)throw new InvalidOperationException(name);
                for(int j=0;j<pieces.Length;j++){
                    var piece=pieces[j];
                    if(piece.GetComponent<Collider>()||piece.transform.childCount!=0)throw new InvalidOperationException("Expected decorative fender");
                    float z=target[j];
                    if(name=="Rubber fender"){
                        piece.transform.position=V(6.922f*side,.14f,z);
                    }else{
                        Vector3 a=V(side*6.64f,.72f,z+.06f),b=V(side*6.806f,.697f,z+.017f);
                        piece.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a));
                        piece.transform.localScale=V(.02f,(b-a).magnitude*.5f,.02f);
                    }
                    EditorUtility.SetDirty(piece.transform);
                }
            }
            foreach(float z in target)hardware.Fender(side,z);
        }
        FenderCheck(rail);
        hardware.Ladder();hardware.Cleats();hardware.Save();
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
