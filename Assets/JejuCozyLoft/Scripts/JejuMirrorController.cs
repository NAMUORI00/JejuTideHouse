using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls the 1F full-length mirror by toggling pre-configured VRCMirror variants
    /// (Off / LQ / HQ / Cutout Transparent).
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuMirrorController : UdonSharpBehaviour
    {
        public GameObject mirrorLQ;
        public GameObject mirrorHQ;
        public GameObject mirrorCutout;
        public Text[] mirrorStatusLabels;
        public bool startEnabledLQ = true;

        public JejuMirrorController otherMirror, thirdMirror, atticPeer;
        public JejuMirrorController sharedTVMirror;
        public GameObject carpetMirror;
        public GameObject tvWideLQ, tvWideHQ, tvWideTransparent;
        public Text tvWideStatus;
        public bool defaultFullLength;
        public GameObject bedMirror;
        public Text bedMirrorLabel;
        public void ToggleBedMirror(){
            if(bedMirror==null)return;
            if(bedMirror.activeSelf){SetMirrorOff();return;}
            SelectView(bedMirror,ko?"침대 천장 거울":"Bed ceiling mirror");
            if(bedMirrorLabel!=null)bedMirrorLabel.text=BedLabel(true);
        }
        public GameObject vanityMirror;
        public JejuMirrorController vanityOwner;
        public override void OnPlayerTriggerEnter(VRC.SDKBase.VRCPlayerApi player){
            if(vanityOwner!=null && player!=null && player.isLocal)vanityOwner.SetVanity();
        }
        public override void OnPlayerTriggerExit(VRC.SDKBase.VRCPlayerApi player){
            if(vanityOwner!=null && player!=null && player.isLocal)vanityOwner.LeaveVanity();
        }
        public void SetVanity(){SelectView(vanityMirror,ko?"욕실 거울":"Bath mirror");}
        public void LeaveVanity(){if(vanityMirror!=null && vanityMirror.activeSelf)SetMirrorOff();}
        public override void OnPlayerRespawn(VRC.SDKBase.VRCPlayerApi player){if(player!=null && player.isLocal)LeaveVanity();}
        public Renderer wovenRug;
        public GameObject televisionFeed;
        public GameObject televisionScreen;
        public Renderer videoSurface;
        public GameObject videoPixelMask;
        public GameObject videoControls;
        public void ShowVideo()
        {
            if ((televisionFeed != null && televisionFeed.activeSelf) || HasWideView()) SetMirrorOff();
        }

        private void Start()
        {
            ko = IsKorean(VRC.SDKBase.VRCPlayerApi.GetCurrentLanguage());
            if (startWithAvatarCutout) preferredMode = 3;
            if(proximityMenu)MarkLens(preferredMode);
            RestoreDefaultIfIdle();
            ApplyMirrorOpacity();
            RedrawLabels();
        }

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            RedrawLabels();
        }

        // Repaints this controller's own labels from the views that are on now, the chosen
        // mode and the slider. Start calls it too, so an early call before Start is harmless.
        private void RedrawLabels()
        {
            if (proximityMenu) SelectPhysicalMode(preferredMode);
            else UpdateLabels(ActiveViewLabel());
            if (tvWideStatus != null) tvWideStatus.text = WideLabel(ActiveWideMode());
            if (bedMirrorLabel != null) bedMirrorLabel.text = BedLabel(bedMirror != null && bedMirror.activeSelf);
            if (opacitySlider != null) SetLocalOpacity(opacitySlider.value);
        }
        private int ActiveWideMode()
        {
            return (tvWideLQ != null && tvWideLQ.activeSelf) ? 1 : (tvWideHQ != null && tvWideHQ.activeSelf) ? 2
                : (tvWideTransparent != null && tvWideTransparent.activeSelf) ? 3 : 0;
        }
        private string ActiveViewLabel()
        {
            if (bedMirror != null && bedMirror.activeSelf) return ko ? "침대 천장 거울" : "Bed ceiling mirror";
            if (carpetMirror != null && carpetMirror.activeSelf) return ko ? "카펫 · 바닥 거울" : "Rug · Floor mirror";
            if (televisionFeed != null && televisionFeed.activeSelf) return ko ? "TV · 전신 카메라" : "TV · Full-body camera";
            if (HasWideView()) return WideLabel(ActiveWideMode());
            if (!defaultFullLength)
            {
                int mode = (mirrorLQ != null && mirrorLQ.activeSelf) ? 1 : (mirrorHQ != null && mirrorHQ.activeSelf) ? 2
                    : (mirrorCutout != null && mirrorCutout.activeSelf) ? 3 : 0;
                // A mirror paired with the TV mirror carries the TV mirror's text (see SelectTVMirror).
                if (mode != 0) return sharedTVMirror != null ? WideLabel(mode) : MirrorLabel(mode);
            }
            if (vanityMirror != null && vanityMirror.activeSelf) return ko ? "욕실 거울" : "Bath mirror";
            return MirrorLabel(0);
        }
        // Modes: 0 off, 1 LQ, 2 HQ, 3 avatar cutout (the MarkLens order).
        private string MirrorLabel(int mode)
        {
            return mode == 1 ? (ko ? "거울 · 기본" : "Mirror · Basic") : mode == 2 ? (ko ? "거울 · 고화질" : "Mirror · HQ")
                : mode == 3 ? (ko ? "거울 · 아바타" : "Mirror · Avatar") : (ko ? "거울 · 꺼짐" : "Mirror · Off");
        }
        private string WideLabel(int mode)
        {
            return mode == 1 ? (ko ? "TV 앞 거울 · LQ" : "TV mirror · LQ") : mode == 2 ? (ko ? "TV 앞 거울 · HQ" : "TV mirror · HQ")
                : mode == 3 ? (ko ? "TV 앞 거울 · 아바타" : "TV mirror · Avatar") : (ko ? "TV 앞 거울 · 꺼짐" : "TV mirror · Off");
        }
        private string BedLabel(bool on)
        {
            return on ? (ko ? "천장 거울 · 켜짐" : "Ceiling mirror · On") : (ko ? "천장 거울 · 꺼짐" : "Ceiling mirror · Off");
        }
        public bool HasActiveView()
        {
            return (mirrorLQ != null && mirrorLQ.activeSelf) || (mirrorHQ != null && mirrorHQ.activeSelf)
                || (mirrorCutout != null && mirrorCutout.activeSelf) || (carpetMirror != null && carpetMirror.activeSelf)
                || (televisionFeed != null && televisionFeed.activeSelf) || HasWideView() || (bedMirror!=null && bedMirror.activeSelf) || (vanityMirror!=null && vanityMirror.activeSelf);
        }
        public bool HasWideView()
        {
            return (tvWideLQ != null && tvWideLQ.activeSelf) || (tvWideHQ != null && tvWideHQ.activeSelf)
                || (tvWideTransparent != null && tvWideTransparent.activeSelf);
        }
        // Visible selection is independent of visibility culling. These four
        // small indicators change only when the local visitor selects a mode.
        public Image[] lensPilots;
        public void MarkLens(int choice)
        {
            if (lensPilots == null || lensPilots.Length != 4) return;
            for (int k=0;k<4;k++)
                if (lensPilots[k]!=null) lensPilots[k].enabled = k==choice;
        }
        public Slider opacitySlider;
        public Text opacityReadout;
        public Renderer[] adjustableViews;
        public bool proximityMenu;
        public bool separateWallMenus;
        // The main controller gates rendering locally. Menu objects retain their chosen mode
        // while another eligible mirror is closer, including the linked living-room and attic pair.
        public Renderer[] localReflectionSurfaces;
        private Renderer renderedMirror;
        private float nextMirrorChoice;
        private void LateUpdate()
        {
            if (localReflectionSurfaces == null || localReflectionSurfaces.Length == 0 ||
                Time.unscaledTime < nextMirrorChoice) return;
            nextMirrorChoice = Time.unscaledTime + .09f;
            var player = VRC.SDKBase.Networking.LocalPlayer;
            if (!VRC.SDKBase.Utilities.IsValid(player)) return;
            var head = player.GetTrackingData(VRC.SDKBase.VRCPlayerApi.TrackingDataType.Head).position;
            Renderer nearest = null;
            float closest = float.MaxValue;
            for (int i = 0; i < localReflectionSurfaces.Length; i++)
            {
                var surface = localReflectionSurfaces[i];
                if (!surface.gameObject.activeInHierarchy) continue;
                var box = surface.bounds;
                if (Vector3.Dot(head - box.center, surface.transform.forward) > .01f) continue;
                float distance = (head - box.ClosestPoint(head)).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                nearest = surface;
            }
            if (nearest == renderedMirror) return;
            if (renderedMirror != null) renderedMirror.enabled = false;
            renderedMirror = nearest;
            if (nearest != null) nearest.enabled = true;
        }
        public bool startWithAvatarCutout;
        private int preferredMode = 2;
        private bool inRange;
        private void SelectPhysicalMode(int mode)
        {
            preferredMode = mode;
            MarkLens(mode);
            UpdateLabels(mode==0?(ko?"꺼짐":"Off"):mode==1?(ko?"가볍게":"Lite"):mode==2?(ko?"전체":"Full"):(ko?"아바타":"Avatar"));
            UpdatePhysicalMirror();
        }
        // Cabin panoramas need the full seat width and separate floors.
        // A head-only radius misses small sitters and clips the other side
        // of the upper doorway. Feet and the front of the plane gate each zone.
        public Bounds[] seating;
        public GameObject localMenu;
        private bool InSeat(VRC.SDKBase.VRCPlayerApi player,Vector3 head)
        {
            if(Vector3.Dot(head-mirrorHQ.transform.position,mirrorHQ.transform.forward)>.034f)return false;
            Vector3 pos=player.GetPosition();
            for(int k=0;k<seating.Length;k++)
            {
                Bounds area=seating[k];
                if(inRange) area.Expand(new Vector3(.32f,.08f,.28f));
                if(area.Contains(pos))return true;
            }
            return false;
        }
        private void UpdatePhysicalMirror()
        {
            var player = VRC.SDKBase.Networking.LocalPlayer;
            if (!VRC.SDKBase.Utilities.IsValid(player) || mirrorHQ == null) return;
            var head = player.GetTrackingData(VRC.SDKBase.VRCPlayerApi.TrackingDataType.Head).position;
            if(seating!=null && seating.Length>0)
            {
                inRange=InSeat(player,head);
                if(localMenu!=null && localMenu.activeSelf!=inRange)localMenu.SetActive(inRange);
            }
            else
            {
                // Measure from the usable face so the ends of a panorama remain interactive.
                var plane = mirrorHQ.transform;
                var local = plane.InverseTransformPoint(head);
                var closest = plane.TransformPoint(new Vector3(Mathf.Clamp(local.x,-.5f,.5f), Mathf.Clamp(local.y,-.5f,.5f),0));
                var delta = head - closest;
                float distance = inRange ? 2.30f : 2f;
                inRange = delta.sqrMagnitude < distance*distance && Vector3.Dot(delta, -mirrorHQ.transform.forward) > -.05f;
            }
            if (mirrorLQ.activeSelf != (inRange && preferredMode==1)) mirrorLQ.SetActive(inRange && preferredMode==1);
            if (mirrorHQ.activeSelf != (inRange && preferredMode==2)) mirrorHQ.SetActive(inRange && preferredMode==2);
            if (mirrorCutout.activeSelf != (inRange && preferredMode==3)) mirrorCutout.SetActive(inRange && preferredMode==3);
        }
        private float nextRangeCheck;
        private void Update()
        {
            if ((!proximityMenu && (!defaultFullLength || separateWallMenus)) || Time.unscaledTime < nextRangeCheck) return;
            nextRangeCheck = Time.unscaledTime + .22f;
            if (proximityMenu) { UpdatePhysicalMirror(); return; }
            RestoreDefaultIfIdle();
        }
        public void RestoreDefaultIfIdle()
        {
            if (separateWallMenus || !defaultFullLength || mirrorHQ == null) return;
            if (mirrorLQ != null && mirrorLQ.activeSelf) mirrorLQ.SetActive(false);
            var player = VRC.SDKBase.Networking.LocalPlayer;
            if (!VRC.SDKBase.Utilities.IsValid(player)) return;
            Vector3 eyes = player.GetTrackingData(VRC.SDKBase.VRCPlayerApi.TrackingDataType.Head).position;
            Vector3 delta = eyes - mirrorHQ.transform.position;
            float range = mirrorHQ.activeSelf ? 2.30f : 2.0f;
            bool visible = delta.sqrMagnitude <= range * range;
            if (visible != mirrorHQ.activeSelf) mirrorHQ.SetActive(visible);
        }
        public void ApplyMirrorOpacity()
        {
            if (opacitySlider == null || adjustableViews == null) return;
            float alpha = opacitySlider.value;
            SetLocalOpacity(alpha);
            if (sharedTVMirror != null) sharedTVMirror.SetLocalOpacity(alpha);
        }
        public void SetLocalOpacity(float alpha)
        {
            if (opacitySlider != null) opacitySlider.SetValueWithoutNotify(alpha);
            if (adjustableViews == null) return;
            for (int i = 0; i < adjustableViews.Length; i++)
                if (adjustableViews[i] != null) adjustableViews[i].material.SetFloat("_MirrorOpacity", alpha);
            if (opacityReadout != null) opacityReadout.text = (ko ? "불투명도  " : "Opacity  ") + Mathf.RoundToInt(100f * alpha) + "%";
        }

        public void SetMirrorOff()
        {
            if (proximityMenu) { SelectPhysicalMode(0); return; }
            SuspendViews();
            RestoreDefaultIfIdle();
            if(otherMirror!=null)otherMirror.RestoreDefaultIfIdle();
            if(thirdMirror!=null)thirdMirror.RestoreDefaultIfIdle();
        }
        public void SuspendViews()
        {
            MarkLens(0);
            bool linkedViewActive = defaultFullLength ? HasWideView() :
                ((mirrorLQ != null && mirrorLQ.activeSelf) || (mirrorHQ != null && mirrorHQ.activeSelf) ||
                 (mirrorCutout != null && mirrorCutout.activeSelf));
            if (sharedTVMirror != null && linkedViewActive) sharedTVMirror.ClearLinkedMirror();
            if(bedMirror!=null)bedMirror.SetActive(false);
            if(bedMirrorLabel!=null)bedMirrorLabel.text=BedLabel(false);
            if(!separateWallMenus && vanityMirror!=null)vanityMirror.SetActive(false);
            if(tvWideLQ!=null)tvWideLQ.SetActive(false);
            if(tvWideHQ!=null)tvWideHQ.SetActive(false);
            if(tvWideTransparent!=null)tvWideTransparent.SetActive(false);
            if(tvWideStatus!=null)tvWideStatus.text=WideLabel(0);
            if (!separateWallMenus && mirrorLQ != null) mirrorLQ.SetActive(false);
            if (!defaultFullLength && mirrorHQ != null) mirrorHQ.SetActive(false);
            if (!separateWallMenus && mirrorCutout != null) mirrorCutout.SetActive(false);
            if (carpetMirror != null) carpetMirror.SetActive(false);
            if (wovenRug != null) wovenRug.enabled = true;
            if (televisionFeed != null) televisionFeed.SetActive(false);
            if (televisionScreen != null) televisionScreen.SetActive(false);
            if (videoSurface != null) videoSurface.enabled = true;
            if (videoPixelMask != null) videoPixelMask.SetActive(true);
            if (videoControls != null) videoControls.SetActive(true);
            UpdateLabels(MirrorLabel(0));
        }
        private void SelectView(GameObject view, string label)
        {
            if (atticPeer != null) atticPeer.SuspendViews();
            if (otherMirror != null) otherMirror.SuspendViews(); if (thirdMirror != null) thirdMirror.SuspendViews();
            SuspendViews();
            if (view == null) { RestoreDefaultIfIdle(); return; }
            view.SetActive(true);
            if (defaultFullLength)
                MarkLens(view==tvWideHQ ? 2 : view==tvWideLQ ? 1 : view==tvWideTransparent ? 3 : 0);
            else
                MarkLens(view==mirrorHQ ? 2 : view==mirrorLQ ? 1 : view==mirrorCutout ? 3 : 0);
            UpdateLabels(label);
        }
        public void ClearLinkedMirror()
        {
            MarkLens(0);
            if (defaultFullLength)
            {
                tvWideLQ.SetActive(false); tvWideHQ.SetActive(false); tvWideTransparent.SetActive(false);
                UpdateLabels(MirrorLabel(0));
                if(tvWideStatus!=null)tvWideStatus.text=WideLabel(0);
            }
            else
            {
                mirrorLQ.SetActive(false); mirrorHQ.SetActive(false); mirrorCutout.SetActive(false);
                if (videoControls != null) videoControls.SetActive(true);
                UpdateLabels(MirrorLabel(0));
            }
        }
        public void SetMirrorLQ() { if(proximityMenu){SelectPhysicalMode(1);return;} if(sharedTVMirror!=null && !defaultFullLength)sharedTVMirror.SetTVWideLQ(); else SelectView(mirrorLQ,MirrorLabel(1)); }
        public void SetMirrorHQ() { if(proximityMenu){SelectPhysicalMode(2);return;} if(sharedTVMirror!=null && !defaultFullLength)sharedTVMirror.SetTVWideHQ(); else SelectView(mirrorHQ,MirrorLabel(2)); }
        public void SetMirrorCutout() { if(proximityMenu){SelectPhysicalMode(3);return;} if(sharedTVMirror!=null && !defaultFullLength)sharedTVMirror.SetTVWideTransparent(); else SelectView(mirrorCutout,MirrorLabel(3)); }
        private void SelectTVMirror(GameObject view,string label)
        {
            SelectView(view,label);
            if(tvWideStatus!=null)tvWideStatus.text=label;
            if(sharedTVMirror!=null && view!=null){
                var companion=view==tvWideLQ?sharedTVMirror.mirrorLQ:view==tvWideHQ?sharedTVMirror.mirrorHQ:sharedTVMirror.mirrorCutout;
                companion.SetActive(true);sharedTVMirror.UpdateLabels(label);
                sharedTVMirror.MarkLens(view==tvWideLQ?1:view==tvWideHQ?2:3);
                if (sharedTVMirror.videoControls != null) sharedTVMirror.videoControls.SetActive(false);
            }
        }
        public void SetTVWideLQ(){ SelectTVMirror(tvWideLQ,WideLabel(1)); }
        public void SetTVWideHQ(){ SelectTVMirror(tvWideHQ,WideLabel(2)); }
        public void SetTVWideTransparent(){ SelectTVMirror(tvWideTransparent,WideLabel(3)); }
        public void SetTVWideOff(){ if(HasWideView())SetMirrorOff(); }
        public void SetCarpet()
        {
            SelectView(carpetMirror, ko ? "카펫 · 바닥 거울" : "Rug · Floor mirror");
            if (wovenRug != null) wovenRug.enabled = false;
        }
        public void SetTV()
        {
            SelectView(televisionFeed, ko ? "TV · 전신 카메라" : "TV · Full-body camera");
            if (televisionScreen != null) televisionScreen.SetActive(true);
            if (videoSurface != null) videoSurface.enabled = false;
            if (videoPixelMask != null) videoPixelMask.SetActive(false);
            if (videoControls != null) videoControls.SetActive(false);
        }
        public void UpdateLabels(string txt)
        {
            if (mirrorStatusLabels == null) return;
            for (int i = 0; i < mirrorStatusLabels.Length; i++)
            {
                if (mirrorStatusLabels[i] != null)
                {
                    mirrorStatusLabels[i].text = txt;
                }
            }
        }
    }
}
