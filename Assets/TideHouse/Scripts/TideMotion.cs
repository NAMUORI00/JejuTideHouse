using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideMotion : UdonSharpBehaviour
{
    public Transform seascape, buoy;
    public Transform schoolA,schoolB;
    public Material sky, reefGlow, plankton, jellyGlow, fleetLights;
    private Vector3 buoyRest,restA,restB;
    private Transform[] drifters;
    private Material fishMaterial;
    private void Start()
    {
        BindReef();
    }

    private void BindReef()
    {
        buoyRest = buoy.localPosition;
        restA = schoolA.localPosition;
        restB = schoolB.localPosition;
        fishMaterial = schoolA.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        var garden = GameObject.Find("05 | Night reef");
        if (garden != null)
        {
            drifters = new Transform[8];
            for (int i = 0; i < drifters.Length; i++)
                drifters[i] = garden.transform.Find("Drifting moon jelly " + (i + 1));
        }
    }

    // Closed streamlines keep the far-side return continuous even when a diver turns around.
    private void Drift(double time)
    {
        if (drifters == null) return;
        for (int i = 0; i < drifters.Length; i++)
        {
            if (drifters[i] == null) continue;
            double period = 184.0 + i * 7.0;
            float angle = (float)(time % period / period) * (2 * Mathf.PI) + i * 2.39996f;
            float lane = (i % 3) * .57f;
            float x = 14.4f + lane + (2.6f + lane) * Mathf.Cos(angle) + .52f * Mathf.Sin(2 * angle);
            float z = -5.3f + (9.8f + lane) * Mathf.Sin(angle);
            float y = -1.86f - (i % 4) * .17f + .23f * Mathf.Sin(2 * angle + i);
            // The incoming current lifts over the eastern ledge before rejoining the deeper channel.
            float crest = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.2f,1.45f,Mathf.Abs(z+5.72f)))
                        * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.8f,1.45f,Mathf.Abs(x-12.1f)));
            y = Mathf.Lerp(y, Mathf.Max(y,-1.18f), crest);
            drifters[i].localPosition = new Vector3(x,y,z);
        }
    }
    private float Wave(double seconds, double period) { return Mathf.Sin((float)(seconds % period / period) * Mathf.PI * 2f); }
    private void Shoal(Transform group,Vector3 rest,double time,double period)
    {
        float phase=(float)((time%period)/period)*Mathf.PI*2f;
        bool east = group == schoolA;
        Vector3 forward = east ? new Vector3(.80f,0,-.60f) : new Vector3(-.72f,0,-.694f);
        Vector3 across = new Vector3(-forward.z,0,forward.x);
        Vector3 origin = rest + (east ? new Vector3(2.22f,-.53f,.08f) : new Vector3(-1.80f,-.75f,-1.26f));
        float sweep = east ? 5.25f : 4.65f;
        float arc = phase + .09f * Mathf.Sin(2*phase);
        float ripple = 2*arc+.35f;
        group.localPosition = origin + across * (sweep*Mathf.Sin(arc)) + forward * (.94f*Mathf.Cos(arc)+.24f*Mathf.Sin(ripple))
            + Vector3.up*(.17f*Mathf.Sin(ripple));
        Vector3 tangent = across*(sweep*Mathf.Cos(arc)) + forward*(-.94f*Mathf.Sin(arc)+.48f*Mathf.Cos(ripple));
        float climb = Mathf.Atan2(.34f*Mathf.Cos(ripple),tangent.magnitude)*Mathf.Rad2Deg;
        float yaw = -Mathf.Atan2(tangent.z,tangent.x)*Mathf.Rad2Deg;
        group.localRotation = Quaternion.Euler(0,yaw,0)*Quaternion.Euler(5f*Mathf.Sin(ripple),0,climb);
    }
    private void Update()
    {
        double time = Networking.GetServerTimeInSeconds();
        float phase=(float)((time%96.0+96.0)%96.0);
        sky.SetFloat("_MarinePhase",phase);fleetLights.SetFloat("_MarinePhase",phase);
        reefGlow.SetFloat("_MarinePhase",phase);plankton.SetFloat("_MarinePhase",phase);jellyGlow.SetFloat("_MarinePhase",phase);
        Shoal(schoolA,restA,time,46.0);Shoal(schoolB,restB,time+8.5,55.0);
        Drift(time);
        var player = Networking.LocalPlayer;
        if (Utilities.IsValid(player))
        {
            Vector3 head = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            var focus = new Vector4(head.x,head.y,head.z,1);
            fishMaterial.SetVector("_DiverHead",focus);
            jellyGlow.SetVector("_DiverHead",focus);
        }
        // Everything outside is expressed in the cabin's moving reference frame.
        seascape.localPosition = new Vector3(.95f*Wave(time,93), .085f*Wave(time,8.4)+.035f*Wave(time,13), .76f*Wave(time,76));
        buoy.localPosition = buoyRest + Vector3.up*(.13f*Wave(time,5.7));
        buoy.localRotation = Quaternion.Euler(3.8f*Wave(time,6.2),0,3.1f*Wave(time,7.4));
    }
}
