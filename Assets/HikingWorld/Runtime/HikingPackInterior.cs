using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    /// <summary>Spatial packing view: original-object mesh previews, local ray picking and retained placement.</summary>
    public sealed class HikingPackInterior : MonoBehaviour
    {
        HikingBackpack pack;
        MountainPlayer player;
        GameObject tray;
        readonly List<GameObject> previews=new List<GameObject>();
        readonly Dictionary<HikingInteractable,Vector2> positions=new Dictionary<HikingInteractable,Vector2>();
        readonly Dictionary<HikingInteractable,float> rotations=new Dictionary<HikingInteractable,float>();
        readonly List<Mesh> baked=new List<Mesh>();
        int selected=-1;
        bool dragging;
        Vector2 down;
        float lastClick;
        TextMesh caption;
        Material lining;
        Mesh liningMesh;
        Texture2D weave;
        Material seamMaterial;
        HikingEquipmentFeedback feedback;
        static readonly Key[] SlotKeys={ Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9 };
        Renderer mouth;
        Vector2[] occupied=System.Array.Empty<Vector2>();
        bool xrPressed;
        bool directGripping;
        bool xrGripWasHeld;
        UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor rightInteractor;
        float nextInteractorSearch;
        void FindRightInteractor(Vector3 position)
        {
            if(Time.unscaledTime<nextInteractorSearch) return;
            nextInteractorSearch=Time.unscaledTime+1;
            rightInteractor=null; float best=.3f;
            foreach(var candidate in player.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(false))
            {
                if(!candidate.isActiveAndEnabled || candidate.hasSelection || candidate.interactionManager==null) continue;
                if(candidate.handedness!=UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Right) continue;
                float distance=Vector3.Distance(position,candidate.transform.position);
                if(distance<best) { best=distance; rightInteractor=candidate; }
            }
        }
        public bool TrySelect(int index)
        {
            if(index<0 || index>=previews.Count) return false;
            selected=index; return true;
        }
        public bool TryDirectGrip(Vector3 worldPosition)
        {
            if(tray==null) return false;
            Vector3 local=tray.transform.InverseTransformPoint(worldPosition);
            int nearest=-1; float best=.075f;
            for(int i=0;i<previews.Count;i++)
            {
                float distance=Vector3.Distance(local,previews[i].transform.localPosition+Vector3.up*.025f);
                if(distance<best) { best=distance; nearest=i; }
            }
            if(!TrySelect(nearest)) return false;
            dragOffset=occupied[selected]-new Vector2(local.x,local.z);
            directGripping=true; feedback?.Play(); return true;
        }
        public bool MoveDirectGrip(Vector3 worldPosition)
        {
            if(!directGripping || tray==null) return false;
            Vector3 local=tray.transform.InverseTransformPoint(worldPosition);
            if(local.y>.16f && player.XRActive && rightInteractor!=null)
            {
                int index=selected;
                EndDirectGrip();
                return pack.RetrieveToHand(index,rightInteractor);
            }
            if(Mathf.Abs(local.y)>.22f) { EndDirectGrip(); return false; }
            return TryMove(selected,new Vector2(local.x,local.z)+dragOffset);
        }
        public void EndDirectGrip() { if(directGripping) SaveLayout(); directGripping=false; }
        bool blocked;
        readonly TextMesh[] actionLabels=new TextMesh[5];
        HikingInteractable lastTapped;
        Vector2 dragOffset;
        string lastCaption;
        int captionSelection=-2,captionCount=-1;
        bool captionBlocked,captionXR;
        void UpdateCaption(string value)
        {
            if(value==lastCaption) return;
            caption.text=value; lastCaption=value;
        }
        readonly string[] actions={ "AMBIL", "PUTAR", "SIMPAN", "RAPIKAN", "TUTUP" };
        public int PreviewCount => previews.Count;
        public Vector2 PositionAt(int index) => occupied[index];
        public Vector3 WorldPositionAt(int index) => tray.transform.TransformPoint(new Vector3(occupied[index].x,.025f,occupied[index].y));
        public void Show(HikingBackpack owner,MountainPlayer viewer)
        {
            pack=owner; player=viewer;
            if(feedback==null) feedback=gameObject.AddComponent<HikingEquipmentFeedback>();
            feedback.Play(.9f);
            var equipment=pack.GetComponent<HikingAnimatedEquipment>();
            if(equipment!=null && equipment.model!=null)
                foreach(var renderer in equipment.model.GetComponentsInChildren<Renderer>(true))
                    if(renderer.name=="Collar") { mouth=renderer; break; }
            if(tray==null)
            {
                tray=new GameObject("Open pack interior");
                lining=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                lining.color=Color.white; lining.SetFloat("_Smoothness",.08f);
                lining.SetFloat("_Cull",0);
                weave=HikingPackLining.Weave(); lining.SetTexture("_BaseMap",weave);
                liningMesh=HikingPackLining.Build();
                var floor=new GameObject("Continuous woven canvas lining",typeof(MeshFilter),typeof(MeshRenderer));
                floor.transform.SetParent(tray.transform,false);
                floor.GetComponent<MeshFilter>().sharedMesh=liningMesh;
                floor.GetComponent<Renderer>().sharedMaterial=lining;
                seamMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                seamMaterial.color=new Color(.44f,.40f,.26f); seamMaterial.SetFloat("_Smoothness",0);
                var seam=new GameObject("Stitched canvas mouth",typeof(LineRenderer)).GetComponent<LineRenderer>();
                seam.transform.SetParent(tray.transform,false); seam.useWorldSpace=false;
                seam.sharedMaterial=seamMaterial; seam.widthMultiplier=.002f; seam.loop=true; seam.positionCount=64;
                for(int i=0;i<64;i++)
                {
                    float angle=i*Mathf.PI*2/64,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                    seam.SetPosition(i,new Vector3(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.48f)*.266f,.046f,
                        Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.48f)*.187f));
                }
                caption=new GameObject("Packing instructions",typeof(TextMesh)).GetComponent<TextMesh>();
                caption.transform.SetParent(tray.transform,false); caption.transform.localPosition=new Vector3(0,.07f,-.22f);
                caption.transform.localRotation=Quaternion.Euler(90,0,0)*Quaternion.Euler(0,0,180);
                caption.font=PixelFantasySkin.Font; caption.GetComponent<Renderer>().sharedMaterial=caption.font.material;
                caption.fontSize=64; caption.characterSize=.0025f; caption.anchor=TextAnchor.MiddleCenter;
                caption.color=new Color(.96f,.92f,.80f);
                for(int i=0;i<actions.Length;i++)
                {
                    var control=new GameObject("Pack action · "+actions[i],typeof(TextMesh)).GetComponent<TextMesh>();
                    control.transform.SetParent(tray.transform,false);
                    control.transform.localPosition=new Vector3(-.208f+i*.104f,.07f,.225f);
                    control.transform.localRotation=Quaternion.Euler(90,0,0)*Quaternion.Euler(0,0,180);
                    control.font=PixelFantasySkin.Font; control.GetComponent<Renderer>().sharedMaterial=control.font.material;
                    control.fontSize=64; control.characterSize=.003f; control.anchor=TextAnchor.MiddleCenter; control.color=caption.color;
                    control.text=actions[i]; actionLabels[i]=control;
                }
            }
            // The imported bag already supplies its cavity and rim. Keep the
            // packing coordinates and item interaction, not a second floating bag.
            foreach(Transform child in tray.transform)
                if(child.name=="Continuous woven canvas lining" || child.name=="Stitched canvas mouth" ||
                    child.name=="Packing instructions" || child.name.StartsWith("Pack action ·"))
                    child.gameObject.SetActive(false);
            tray.SetActive(true); Rebuild();
        }
        public void Hide() { EndDirectGrip(); SaveLayout(); feedback?.Play(.8f); if(tray!=null) tray.SetActive(false); dragging=false; selected=-1; xrPressed=false; xrGripWasHeld=false; }
        void SaveLayout()
        {
            if(pack==null) return;
            for(int i=0;i<pack.Count;i++)
            {
                var item=pack.StoredItem(i);
                if(item!=null && positions.TryGetValue(item,out var point))
                    HikingPackingLayout.Save(item,point,rotations.TryGetValue(item,out var angle)?angle:0);
            }
            PlayerPrefs.Save();
        }
        public void Rebuild()
        {
            foreach(var preview in previews) if(preview!=null) { preview.SetActive(false); Destroy(preview); }
            previews.Clear(); foreach(var mesh in baked) Destroy(mesh); baked.Clear();
            if(tray==null) return;
            selected=-1; dragging=false; lastTapped=null; blocked=false;
            occupied=new Vector2[pack.Count];
            for(int i=0;i<occupied.Length;i++) occupied[i]=new Vector2(100,100);
            for(int i=0;i<pack.Count;i++)
            {
                var item=pack.StoredItem(i); if(item==null) continue;
                var root=new GameObject("Packed · "+item.description); root.transform.SetParent(tray.transform,false);
                if(!positions.ContainsKey(item))
                {
                    if(HikingPackingLayout.Load(item,out var stored,out var angleStored))
                    { positions[item]=stored; rotations[item]=angleStored; }
                    else positions[item]=new Vector2((i%4-1.5f)*.12f,(i/4-1)*.105f);
                }
                if(!HikingPackingLayout.Fits(positions[item],i,occupied))
                    for(int slot=0;slot<HikingBackpack.SlotCount;slot++)
                    {
                        var candidate=new Vector2((slot%4-1.5f)*.12f,(slot/4-1)*.105f);
                        if(HikingPackingLayout.Fits(candidate,i,occupied)) { positions[item]=candidate; break; }
                    }
                occupied[i]=positions[item];
                var p=positions[item]; root.transform.localPosition=new Vector3(p.x,0,p.y);
                if(rotations.TryGetValue(item,out var angle)) root.transform.localRotation=Quaternion.Euler(0,angle,0);
                var visual=new GameObject("Item geometry"); visual.transform.SetParent(root.transform,false);
                var bounds=new Bounds(); bool found=false;
                foreach(var renderer in item.GetComponentsInChildren<Renderer>(true))
                {
                    if(!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                    Mesh mesh=null;
                    if(renderer is SkinnedMeshRenderer skin) { mesh=new Mesh(); skin.BakeMesh(mesh); baked.Add(mesh); }
                    else { var filter=renderer.GetComponent<MeshFilter>(); if(filter!=null) mesh=filter.sharedMesh; }
                    if(mesh==null) continue;
                    var part=new GameObject(renderer.name,typeof(MeshFilter),typeof(MeshRenderer));
                    part.transform.SetParent(visual.transform,false);
                    part.transform.localPosition=item.transform.InverseTransformPoint(renderer.transform.position);
                    part.transform.localRotation=Quaternion.Inverse(item.transform.rotation)*renderer.transform.rotation;
                    part.transform.localScale=renderer.transform.lossyScale;
                    part.GetComponent<MeshFilter>().sharedMesh=mesh;
                    part.GetComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
                    part.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    for(int v=0;v<8;v++)
                    {
                        var b=mesh.bounds; var corner=b.center+Vector3.Scale(b.extents,new Vector3((v&1)==0?-1:1,(v&2)==0?-1:1,(v&4)==0?-1:1));
                        var point=visual.transform.InverseTransformPoint(part.transform.TransformPoint(corner));
                        if(!found) { bounds=new Bounds(point,Vector3.zero); found=true; } else bounds.Encapsulate(point);
                    }
                }
                float scale=.095f/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
                visual.transform.localScale=Vector3.one*scale;
                visual.transform.localPosition=-bounds.center*scale+Vector3.up*.025f;
                previews.Add(root);
            }
        }
        void LateUpdate()
        {
            if(tray==null || !tray.activeSelf || player==null) return;
            var eye=player.ActiveCamera.transform;
            // No camera rotation or artificial XR hand tracking; this is the pack inspection workspace.
            tray.transform.SetPositionAndRotation(mouth!=null ? mouth.bounds.center-pack.transform.up*.035f : pack.transform.position+pack.transform.up*.20f,pack.transform.rotation);
            float cavityScale=mouth!=null ? Mathf.Clamp(Mathf.Max(mouth.bounds.size.x,mouth.bounds.size.z)/.54f,.2f,.85f) : .45f;
            tray.transform.localScale=Vector3.one*cavityScale;
            if(captionSelection!=selected || captionCount!=pack.Count || captionBlocked!=blocked || captionXR!=player.XRActive)
            {
                captionSelection=selected; captionCount=pack.Count; captionBlocked=blocked; captionXR=player.XRActive;
                string instructions=player.XRActive?"Grip: tata · angkat keluar: ambil":"Seret: tata · roda: putar · F: ambil";
                string idle=player.XRActive?"Grip dekat barang · trigger: pilih kontrol":"1–9: simpan slot · G: simpan dekat · I: tutup";
                UpdateCaption(blocked?"RUANG TIDAK CUKUP\nGeser ke ruang kosong atau pilih RAPIKAN":selected>=0 && pack.StoredItem(selected)!=null ? pack.StoredItem(selected).description+"\n"+instructions : "RANSEL  ·  "+pack.Count+" / "+pack.capacity+"\n"+idle);
            }
            caption.color=blocked ? new Color(1,.64f,.36f) : new Color(.96f,.92f,.80f);
            for(int i=0;i<actionLabels.Length;i++)
                actionLabels[i].color=i<2 && selected<0 ? new Color(.55f,.58f,.53f) : new Color(.96f,.92f,.80f);
            var mouse=Mouse.current; var touch=Touchscreen.current;
            bool touching=touch!=null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame);
            Vector2 screen=touching?touch.primaryTouch.position.ReadValue():mouse!=null?mouse.position.ReadValue():Vector2.zero;
            bool press=touching?touch.primaryTouch.press.wasPressedThisFrame:mouse!=null && mouse.leftButton.wasPressedThisFrame;
            bool release=touching?touch.primaryTouch.press.wasReleasedThisFrame:mouse!=null && mouse.leftButton.wasReleasedThisFrame;
            Ray ray=player.ActiveCamera.ScreenPointToRay(screen);
            if(player.XRActive)
            {
                var controller=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
                var origin=eye.parent;
                if(origin==null || !controller.isValid || !controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracked) || !tracked || !controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out var positionXR) ||
                    !controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation,out var rotationXR)) { EndDirectGrip(); dragging=false; xrPressed=false; xrGripWasHeld=false; return; }
                Vector3 handPosition=origin.TransformPoint(positionXR);
                FindRightInteractor(handPosition);
                controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton,out bool gripHeld);
                if(gripHeld && !xrGripWasHeld) TryDirectGrip(handPosition);
                if(!gripHeld && xrGripWasHeld) EndDirectGrip();
                xrGripWasHeld=gripHeld;
                if(directGripping) { MoveDirectGrip(handPosition); return; }
                ray=new Ray(origin.TransformPoint(positionXR),origin.rotation*rotationXR*Vector3.forward);
                controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out bool held);
                press=held&&!xrPressed; release=!held&&xrPressed; xrPressed=held;
                screen=player.ActiveCamera.WorldToScreenPoint(ray.GetPoint(.7f));
            }
            var controlsPlane=new Plane(tray.transform.up,tray.transform.TransformPoint(new Vector3(0,.07f,0)));
            if(actionLabels[0]!=null && actionLabels[0].gameObject.activeInHierarchy && press && controlsPlane.Raycast(ray,out float controlDistance) && controlDistance<3)
            {
                var controlHit=tray.transform.InverseTransformPoint(ray.GetPoint(controlDistance));
                if(controlHit.z>.19f && controlHit.z<.26f && Mathf.Abs(controlHit.x)<.26f && !Occluded(ray,controlDistance))
                {
                    ActivateAction(Mathf.FloorToInt((controlHit.x+.26f)/.104f));
                    dragging=false; return;
                }
            }
            var plane=new Plane(tray.transform.up,tray.transform.position);
            if(plane.Raycast(ray,out float distance) && distance<3 && !Occluded(ray,distance))
            {
                var hit=tray.transform.InverseTransformPoint(ray.GetPoint(distance));
                Vector2 position=new Vector2(hit.x,hit.z);
                if(press)
                {
                    selected=-1; float best=.065f;
                    for(int i=0;i<previews.Count;i++)
                    { var p=previews[i].transform.localPosition; float d=Vector2.Distance(position,new Vector2(p.x,p.z)); if(d<best) { best=d; selected=i; } }
                    dragging=selected>=0; down=screen; blocked=false;
                    if(dragging) dragOffset=occupied[selected]-position;
                }
                if(dragging && selected>=0 && selected<previews.Count)
                {
                    position+=dragOffset;
                    TryMove(selected,position);
                }
                if(release && dragging && Vector2.Distance(down,screen)<12)
                { var clicked=pack.StoredItem(selected); bool twice=clicked!=null && lastTapped==clicked && Time.unscaledTime-lastClick<.35f;
                  lastTapped=clicked; lastClick=Time.unscaledTime; if(twice) { ActivateAction(0); lastTapped=null; } }
            }
            if(release) { dragging=false; SaveLayout(); }
            if(!player.XRActive && mouse!=null && selected>=0 && selected<previews.Count && mouse.scroll.ReadValue().y!=0)
            {
                var item=pack.StoredItem(selected);
                if(item!=null)
                {
                    float angle=(rotations.TryGetValue(item,out var old)?old:0)+mouse.scroll.ReadValue().y*.15f;
                    rotations[item]=angle; previews[selected].transform.localRotation=Quaternion.Euler(0,angle,0);
                }
            }
            var keyboard=player.XRActive?null:Keyboard.current;
            if(keyboard!=null && keyboard.fKey.wasPressedThisFrame && selected>=0) { pack.Retrieve(selected); selected=-1; }
            if(keyboard!=null && keyboard.gKey.wasPressedThisFrame) pack.StoreNearest();
            if(keyboard!=null)
            {
                var hotbar=player.GetComponent<HikingHotbar>();
                for(int i=0;hotbar!=null && i<SlotKeys.Length;i++)
                    if(keyboard[SlotKeys[i]].wasPressedThisFrame && hotbar.Get(i)!=null) { pack.StoreFromHotbar(hotbar.Get(i)); selected=-1; break; }
            }
        }
        public bool TryMove(int index,Vector2 position)
        {
            if(index<0 || index>=previews.Count || !HikingPackingLayout.Fits(position,index,occupied)) { blocked=true; return false; }
            var item=pack.StoredItem(index); if(item==null) return false;
            blocked=false; occupied[index]=position; positions[item]=position;
            previews[index].transform.localPosition=new Vector3(position.x,0,position.y); return true;
        }
        bool Occluded(Ray ray,float distance)
        {
            if(!Physics.Raycast(ray,out var hit,distance,~0,QueryTriggerInteraction.Ignore)) return false;
            return !hit.transform.IsChildOf(pack.transform) && !hit.transform.IsChildOf(player.transform);
        }
        public void ActivateAction(int action)
        {
            feedback?.Play(action==0?1.1f:1);
            if(action==0 && selected>=0) { pack.Retrieve(selected); selected=-1; }
            else if(action==1 && selected>=0 && selected<previews.Count)
            {
                var item=pack.StoredItem(selected); if(item==null) return;
                float angle=(rotations.TryGetValue(item,out var current)?current:0)+45;
                rotations[item]=angle; previews[selected].transform.localRotation=Quaternion.Euler(0,angle,0); SaveLayout();
            }
            else if(action==2) pack.StoreNearest();
            else if(action==3)
            {
                for(int i=0;i<pack.Count;i++) { var item=pack.StoredItem(i); if(item!=null) { positions[item]=new Vector2((i%4-1.5f)*.12f,(i/4-1)*.105f); rotations[item]=0; } }
                Rebuild(); SaveLayout();
            }
            else if(action==4) pack.Close();
        }
        void OnDestroy() { if(tray!=null) Destroy(tray); if(lining!=null) Destroy(lining); if(seamMaterial!=null) Destroy(seamMaterial); if(liningMesh!=null) Destroy(liningMesh); if(weave!=null) Destroy(weave); foreach(var mesh in baked) Destroy(mesh); }
    }
}
