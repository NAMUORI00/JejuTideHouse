using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using UdonSharp;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

// Hand-sized enamel storm lamp. One local circuit and a single bounded light
// pool keep the night view dark. All metalwork is batched by finish in edit mode.
public static class TideDeckLamp
{
    const string Path="Assets/TideHouse/Materials/";
    sealed class Turned
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<int> triangles=new List<int>();
        readonly List<Vector2> tex=new List<Vector2>();
        void Vertex(Vector3 p,float x,float y){vertices.Add(p);tex.Add(new Vector2(x,y));}
        void Tri(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
        public void Spin(Vector3 centre,Vector3 axis,int steps,float flutes,params float[] rz)
        {
            int first=vertices.Count;
            var up=Quaternion.FromToRotation(Vector3.up,axis);
            for(int ring=0;ring<rz.Length/2;ring++){
                float radius=rz[ring*2],y=rz[ring*2+1];
                for(int j=0;j<steps;j++){
                    float a=j*(PI*2/steps),r=radius+flutes*Cos(a*(steps/2));
                    Vertex(centre+up*new Vector3(Cos(a)*r,y,Sin(a)*r),j/(float)steps,y);
                }
                if(ring==0)continue;
                for(int j=0;j<steps;j++){
                    int a=first+(ring-1)*steps+j,b=first+(ring-1)*steps+(j+1)%steps;
                    Tri(a,a+steps,b);Tri(b,a+steps,b+steps);
                }
            }
            for(int end=0;end<2;end++){
                int ring=end==0?0:rz.Length/2-1;
                int n=vertices.Count;
                Vertex(centre+axis*rz[ring*2+1],.5f,.5f);
                for(int j=0;j<steps;j++){
                    float a=j*(PI*2/steps),r=rz[ring*2]+flutes*Cos(a*(steps/2));
                    Vertex(centre+up*new Vector3(Cos(a)*r,rz[ring*2+1],Sin(a)*r),0,0);
                    int b=n+1+j,c=n+1+(j+1)%steps;
                    if(end==0)Tri(n,b,c);else Tri(n,c,b);
                }
            }
        }
        public void Wire(float radius,params Vector3[] path){
            const int sides=7;
            var dir=Vector3.forward;
            for(int j=0;j<path.Length;j++){
                var up=(path[Min(path.Length-1,j+1)]-path[Max(0,j-1)]).normalized;
                dir=Vector3.ProjectOnPlane(dir,up);
                if(dir.sqrMagnitude<.001f)dir=Vector3.Cross(up,Vector3.right);
                dir.Normalize();
                var right=Vector3.Cross(dir,up);
                int first=vertices.Count;
                for(int n=0;n<sides;n++){
                    float a=2*PI*n/sides;
                    var v=dir*Cos(a)+right*Sin(a);
                    Vertex(path[j]+v*radius,n/(float)sides,j);
                    if(j==0)continue;
                    int a0=first+n,b0=first+(n+1)%sides;
                    Tri(a0-sides,a0,b0-sides);Tri(b0-sides,a0,b0);
                }
            }
        }
        public Mesh Mesh(string label)
        {
            var m=new Mesh{name=label};
            m.SetVertices(vertices);m.SetUVs(0,tex);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.RecalculateBounds();
            return IslandDrive.Save(m,Path+label+".asset");
        }
    }

    static GameObject Node(Transform parent,string label,Vector3 offset){
        var go=new GameObject(label);go.transform.SetParent(parent,false);
        go.transform.localPosition=offset;return go;
    }
    static Material Finish(string label,Color tint,float metal,float gloss){
        var m=new Material(Shader.Find("Standard")){name=label,color=tint};
        m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",gloss);
        return IslandDrive.Save(m,Path+label+".mat");
    }
    static MeshRenderer Fit(GameObject go,Turned piece,string label,Material finish){
        go.AddComponent<MeshFilter>().sharedMesh=piece.Mesh(label);
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=finish;
        r.shadowCastingMode=ShadowCastingMode.Off;return r;
    }
    static Material Frost(Material proto,string label,Color emission){
        var m=new Material(proto){name=label};m.SetColor("_EmissionColor",emission);
        return IslandDrive.Save(m,Path+label+".mat");
    }
    public static void Fit()
    {
        var sc=SceneManager.GetActiveScene();
        if(sc.path!=TideHouse.ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Select the expected cabin");
        var room=O.FindObjectsOfType<TideLocalViews>(true).Single();
        if(room.deckLantern && room.fittings.Count(k=>k&&k.circuit==21)==1)return;
        if(room.fittings.Length!=18||room.fittings.Any(k=>!k||k.circuit==21)||room.deckLantern)
            throw new InvalidOperationException("Changed cabin contacts");
        var table=O.FindObjectsOfType<MeshRenderer>().Single(r=>r.name=="CC0_Veranda_TeaTable"&&r.bounds.center.y>3);
        var b=table.bounds;
        var home=new Vector3(1.082f,b.max.y,-1.736f);
        if(Abs(b.max.y-3.85984f)>.0002f||b.max.x-home.x<.11f||home.z-b.min.z<.111f)
            throw new InvalidOperationException("Tea table moved");
        if(GameObject.Find("Veranda reading lantern"))throw new Exception("Existing lamp");
        var frame=new GameObject("Veranda reading lantern").transform;
        frame.position=home;frame.rotation=Quaternion.Euler(0,-16,0);
        var shell=new Turned();var wire=new Turned();var lens=new Turned();var knob=new Turned();
        Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        var origin=Vector3.zero;var up=Vector3.up;
        shell.Spin(origin,up,36,0,
            .072f,-.00063f, .081f,.003f, .083f,.009f, .083f,.013f, .079f,.016f,
            .077f,.039f, .069f,.053f, .059f,.061f, .062f,.066f, .062f,.071f, .056f,.075f);
        // Crimped brass rims sit outside the enamel body.
        wire.Spin(origin,up,36,0,.082f,.012f,.084f,.014f,.083f,.017f,.078f,.019f);
        wire.Spin(origin,up,36,0,.060f,.069f,.064f,.071f,.064f,.075f,.055f,.079f);
        lens.Spin(origin,up,48,.00062f,.048f,.076f,.054f,.083f,.056f,.098f,.051f,.131f,
            .044f,.172f,.044f,.184f,.046f,.189f);
        shell.Spin(origin,up,36,0,.047f,.186f,.067f,.192f,.068f,.198f,.064f,.204f,
            .044f,.218f,.034f,.219f,.034f,.237f,.027f,.244f);
        wire.Spin(origin,up,36,0,.066f,.191f,.069f,.193f,.069f,.196f,.067f,.197f);
        wire.Spin(origin,up,24,0,.031f,.239f,.041f,.244f,.041f,.249f,.026f,.252f);
        shell.Spin(origin,up,24,0,.024f,.251f,.018f,.256f,.009f,.258f);
        for(int f=-1;f<=1;f+=2){
            var mount=P(.076f*f,.184f,0);
            shell.Wire(.007f,P(.061f*f,.044f,0),P(.073f*f,.057f,0),P(.079f*f,.081f,0),
                P(.079f*f,.173f,0),P(.077f*f,.199f,0),P(.069f*f,.213f,0),P(.037f*f,.224f,0));
            wire.Spin(mount,Vector3.right*f,16,0,.01f,-.002f,.011f,.008f,.009f,.014f,.005f,.016f);
            for(int face=-1;face<=1;face+=2){
                // The crossed stays sit on different saddles at the widest part of the globe.
                float z=face*(f>0?.0601f:.0647f);
                wire.Wire(.00184f,P(.067f*f,.065f,0),P(.045f*f,.092f,z*.702f),P(0,.139f,z),
                    P(-.05f*f,.177f,z*.63f),P(-.076f*f,.184f,0));
            }
        }
        // The folded handle rests against the back so it cannot cut the horizon.
        var bail=new List<Vector3>{P(-.086f,.184f,0),P(-.088f,.205f,-.046f)};
        for(int j=0;j<=16;j++){
            float t=PI*j/16;
            bail.Add(P(-.087f*Cos(t),.205f+.029f*Sin(t),-.052f-.062f*Sin(t)));
        }
        bail.Add(P(.088f,.205f,-.046f));bail.Add(P(.086f,.184f,0));wire.Wire(.00246f,bail.ToArray());
        var socket=P(0,.035f,.069f);
        wire.Spin(socket,Vector3.forward,20,0,.019f,-.004f,.018f,.011f,.015f,.015f);
        knob.Spin(origin,Vector3.forward,32,.00115f,.012f,.014f,.014f,.018f,.014f,.03f,.011f,.033f);
        knob.Wire(.0018f,P(0,.001f,.0336f),P(0,.011f,.0336f));

        var navy=Finish("Pressed sea enamel",new Color(.137f,.262f,.247f),.22f,.419f);
        var brass=Finish("Burnished wick collar",new Color(.73f,.474f,.229f),.42f,.41f);
        var glass=room.cabinDiffusers[4];
        var on=Frost(glass,"Honey globe",new Color(.537f,.286f,.099f));
        var off=Frost(glass,"Pearl globe",Color.black);
        Fit(Node(frame,"Pressed body",origin),shell,"Nightstand enamel",navy);
        Fit(Node(frame,"Rolled rims and bail",origin),wire,"Nightstand brass",brass);
        var shade=Fit(Node(frame,"Fluted globe",origin),lens,"Nightstand lens",on);
        var key=Node(frame,"Wick control",socket);
        var shaft=Node(key.transform,"Fluted thumbwheel",origin);
        Fit(shaft,knob,"Nightstand dial",brass);
        var pool=Node(frame,"Tea light pool",P(0,.154f,0)).AddComponent<Light>();
        pool.type=LightType.Point;pool.range=.845f;pool.intensity=.674f;
        pool.color=new Color(1f,.678f,.346f);
        pool.shadows=LightShadows.None;pool.renderMode=LightRenderMode.Auto;
        pool.lightmapBakeType=LightmapBakeType.Realtime;
        pool.cullingMask=(1<<table.gameObject.layer)|(1<<0);
        var hit=key.AddComponent<BoxCollider>();hit.isTrigger=true;
        hit.center=P(0,.073f,-.054f);hit.size=P(.171f,.221f,.188f);
        var sw=key.AddUdonSharpComponent<HarbourSwitch>();
        sw.room=room;sw.circuit=21;sw.rotary=true;sw.cap=shaft.transform;
        sw.enamel=shade;sw.live=on;sw.idle=off;sw.isOn=true;sw.travel=54;
        sw.cap.localRotation=Quaternion.Euler(0,0,sw.travel);
        room.deckLantern=pool;
        room.fittings=room.fittings.Concat(new[]{sw}).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(sw);UdonSharpEditorUtility.CopyProxyToUdon(room);
        var target=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);
        target.DisableInteractive=false;target.proximity=2.51f;target.InteractionText="찻상 등";
        foreach(var obj in new O[]{sw,room,target,UdonSharpEditorUtility.GetBackingUdonBehaviour(room),pool,frame})
            EditorUtility.SetDirty(obj);
        EditorSceneManager.MarkSceneDirty(sc);
    }
}
