using System;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class TideStairCheck
{
    public static void CheckAccess()
    {
        TideCirculation.Run();
        Run();
        var views=Object.FindObjectOfType<TideLocalViews>();
        foreach (var panel in new[]{views.loungeMirror,views.reefMirror})
        {
            int required=LayerMask.GetMask("Default","MirrorReflection","Player");
            var mirror=panel.GetComponent<VRC.SDKBase.VRC_MirrorReflection>();
            if ((mirror.m_ReflectLayers.value & required)!=required || panel.activeSelf || panel.GetComponent<Collider>())
                throw new Exception("Unexpected mirror setup "+panel.transform.parent.name);
        }
        for(int i=0;i<48;i++)
        {
            Quaternion rotation=Quaternion.Euler(0,i*360f/48,0);
            Vector3 outward=rotation*Vector3.forward;
            var walker=new GameObject("Dive limit probe");
            var centre=Vector3.right*TideLocalViews.DiveCenterX;
            var edge=outward*(views.recoveryRadius-1.5f);
            edge.z*=TideLocalViews.DiveAspect;
            outward=edge.normalized;
            walker.transform.position=centre+edge-outward*1.1f+Vector3.down*.90f;
            var controller=walker.AddComponent<CharacterController>();
            controller.radius=.24f;controller.height=1.65f;controller.center=Vector3.up*.825f;
            controller.skinWidth=.025f;controller.minMoveDistance=0f;
            bool hitBoundary=false;
            for(int n=0;n<60 && !hitBoundary;n++)hitBoundary = (controller.Move(outward*.075f) & CollisionFlags.Sides)!=0;
            var pos=walker.transform.position-centre;pos.y=0;pos.z/=TideLocalViews.DiveAspect;
            Object.DestroyImmediate(walker);
            if(!hitBoundary || pos.magnitude>22.55f || pos.magnitude<21.65f)throw new Exception("Open or obstructed reef perimeter at azimuth "+i*7.5f+" radius "+pos.magnitude);
        }
        Debug.Log("TIDE_REEF_LIMIT_OK 48/48 courses including panel joints, both avatar and scenery layers included");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(TideHouse.ScenePath);
        Physics.SyncTransforms();
        int failed=0;
        foreach(float height in new[]{1.65f,1.9f,2.12f})
        foreach(float x in new[]{-2.85f,-2.56f,-2.27f})
        foreach(int direction in new[]{-1,1})
        {
            var walker=new GameObject("Walking clearance probe");
            float startZ=direction<0?2.95f:-2.48f;
            walker.transform.position=new Vector3(x,direction<0?3.52f:.74f,startZ);
            var controller=walker.AddComponent<CharacterController>();
            controller.radius=.24f;controller.height=height;controller.center=Vector3.up*height*.5f;
            controller.skinWidth=.025f;controller.stepOffset=.22f;controller.slopeLimit=45;controller.minMoveDistance=0;
            for(int i=0;i<180;i++)controller.Move(new Vector3(0,-.046f,direction*.036f));
            var pos=walker.transform.position;
            bool landed=direction<0 ? pos.z < -2.28f && Mathf.Abs(pos.y-.705f)<.10f : pos.z>2.65f && Mathf.Abs(pos.y-3.49f)<.10f;
            if(!landed){failed++;Debug.Log("TIDE_STAIR_OBSTRUCTION dir="+direction+" x="+x+" height="+height+" stopped="+pos);}
            Object.DestroyImmediate(walker);
        }
        if(failed>0)throw new Exception("Failed stair traversals: "+failed+"/18");
        Debug.Log("TIDE_STAIR_WALK_OK 18/18");
    }
}
