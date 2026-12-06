using System;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using VRC.SDK3.Components;
using Object=UnityEngine.Object;

public static class TideCirculation
{
    static readonly System.Collections.Generic.Dictionary<string,string> obstructions = new System.Collections.Generic.Dictionary<string,string>();
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Clear(string name,Vector3 feet)
    {
        const float radius=.235f;
        var hits=Physics.OverlapCapsule(feet+Vector3.up*(radius+.070f),feet+Vector3.up*1.53f,radius,~0,QueryTriggerInteraction.Ignore)
            .Where(c=>!c.name.Contains("stair walking surface")).ToArray();
        foreach(var h in hits){string key=name+" "+h.name+"/"+h.transform.parent?.name;if(!obstructions.ContainsKey(key))obstructions.Add(key,feet.ToString());}
    }
    static void Route(string name,params Vector3[] points)
    {
        Clear(name,points[0]);
        for(int i=1;i<points.Length;i++){
            int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(points[i-1],points[i])/.12f));
            for(int n=1;n<=count;n++)Clear(name,Vector3.Lerp(points[i-1],points[i],(float)n/count));}
        Debug.Log("TIDE_ROUTE_SAMPLED "+name);
    }
    public static void Run()
    {
        obstructions.Clear();EditorSceneManager.OpenScene(TideHouse.ScenePath);foreach(var slider in Object.FindObjectsOfType<TideSlider>())slider.leaf.localPosition=slider.open;
        Physics.SyncTransforms();
        float lo=.705f,up=3.49f;
        Route("Kitchen to the veranda",P(1.85f,lo,1.17f),P(1.85f,lo,-1.31f),P(3.91f,lo,-1.31f),P(5.99f,lo,-1.33f),P(6.10f,lo,-2.48f));
        Route("Seating to the study",P(1.83f,lo,.15f),P(1.66f,lo,1.58f),P(.60f,lo,1.91f),P(.56f,lo,3.52f),P(-.61f,lo,3.50f));
        Route("Washroom",P(.55f,lo,3.15f),P(2.35f,lo,3.15f));
        Route("Approach to stairs",P(-1.62f,lo,-1.61f),P(-1.64f,lo,-2.30f),P(-2.55f,lo,-2.30f),P(-2.55f,lo,-2.08f));
        Route("Stair flight",P(-2.56f,lo,-1.97f),P(-2.56f,up,2.33f),P(-2.54f,up,2.93f),P(-.91f,up,2.93f));
        Route("Upper room to terrace",P(-.91f,up,2.93f),P(.39f,up,2.31f),P(1.56f,up,1.78f),P(1.56f,up,.53f),P(.60f,up,-.43f));
        Route("Gallery entrance and central aisle",P(1.83f,lo,-1.25f),P(.07f,lo,-2.88f),P(.07f,lo,-7.02f));
        for(int side=-1;side<=1;side+=2)
            Route("Perimeter aisle "+side,P(0,lo,-4.75f),P(side*3.91f,lo,-4.75f),P(side*3.91f,lo,-6.94f),P(side*5.25f,lo,-6.94f),P(side*5.25f,lo,-3.02f));
        var windowSeats=Object.FindObjectsOfType<Transform>().Where(t=>t.name=="Cushion" && t.parent.name.StartsWith("Window ")).ToArray();
        if(windowSeats.Length!=12)throw new Exception("Missing window cushions");
        foreach(var seat in windowSeats){
            var eye=seat.position+Vector3.up*.77f;
            if(!Physics.Raycast(eye,seat.forward,out var hit,4f,~0,QueryTriggerInteraction.Ignore) || hit.collider.name!="Insulated glazing")
                throw new Exception("Obscured window view "+seat.parent.name);
        }
        foreach(var spawn in Object.FindObjectOfType<VRCSceneDescriptor>().spawns){Clear(spawn.name,spawn.position); if(!Physics.Raycast(spawn.position,Vector3.down,.16f,~0,QueryTriggerInteraction.Ignore))throw new Exception("No floor under "+spawn.name);}
        if(Object.FindObjectsOfType<VRCStation>(true).Length!=0)throw new Exception("Unexpected sit station");
        if(obstructions.Count>0)throw new Exception(string.Join("\n",obstructions.Select(x=>x.Key+" at "+x.Value)));
        Debug.Log("TIDE_CIRCULATION_OK checked 12 indoor window views and both storeys with a 47 cm capsule.");
    }
}
