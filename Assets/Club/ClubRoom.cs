using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public interface IInteraction
    {
        string Prompt(bool english);
        void Use();
    }

    public sealed partial class ClubRoom
    {
        readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        readonly Transform root;
        readonly VisitorFlow visitors;
        internal VisitorFlow Service => visitors;
        internal bool Approaching => visitors.Approaching;
        internal GuestRequest? LastMiss => visitors.LastMiss;
        readonly Shader shader;
        readonly GameObject parcel, preview;
        readonly Collider counter, worktop;
        internal bool AtCoffeeBay(RaycastHit hit) => (hit.collider==counter || hit.collider==worktop) && hit.point.x< -3.1f;
        readonly Transform footprint;
        readonly Renderer guide;
        readonly IInteraction assembly;
        GameObject worksite;
        ComponentPack visibleStage;
        readonly List<GameObject> stations = new List<GameObject>();
        public readonly Dictionary<Collider, IInteraction> actions = new Dictionary<Collider, IInteraction>();
        const string Dark = "181B22", Frame = "49515C", Wall = "292A32", Accent = "FF5929";

        public ClubRoom(Shader lit, IInteraction computer, IInteraction delivery, IInteraction assembly)
        {
            this.assembly=assembly;
            shader = lit;
            root = new GameObject("Club | 8 x 5 m").transform;
            visitors = root.gameObject.AddComponent<VisitorFlow>();
            Box(root, "Floor", 0,-.1f,0, 8,.2f,5, Rubber);
            Box(root, "Back", 0,1.5f,2.6f, 8,3,.2f, Wall);
            Box(root, "West", -4.1f,1.5f,0, .2f,3,5, Frame);
            eastWall=Box(root, "East", 4.1f,1.5f,0, .2f,3,5, Frame).transform;
            Box(root, "Ceiling", 0,3.1f,0, 8,.2f,5, Wall);
            Box(root, "Storage", -2.7f,1.5f,.12f, 2.6f,3,.14f, Wall);
            Box(root, "Storage return", -1.47f,1.5f,2.02f, .14f,3,.96f, Wall);
            Box(root, "Delivery pad", -2.72f,.055f,1.33f, 1.22f,.11f,1.18f, Frame);
            Box(root, "Bay deck", -2.72f,.13f,1.33f, 1.22f,.04f,1.18f, Rubber);
            foreach (float z in new[]{.766f,1.894f})
                Detail(root,"Edge marking",-2.72f,.151f,z,1.208f,.002f,.029f,Trim);
            foreach (float x in new[]{-3.305f,-2.135f})
                Detail(root,"Edge marking",x,.151f,1.33f,.028f,.002f,1.102f,Trim);
            counter=Box(root, "Reception", -2.78f,.4f,-.65f, 2.04f,.8f,.68f, Dark).GetComponent<Collider>();
            worktop=Box(root, "Worktop", -2.78f,.84f,-.65f, 2.12f,.08f,.74f, Dark).GetComponent<Collider>();
            worktop.GetComponent<Renderer>().enabled=false;
            Box(root, "Stand", -2.7f,1,-.62f, .08f,.28f,.08f, Frame);
            DeskHardware();
            var pc = Box(root, "Admin terminal", -2.7f,1.29f,-.65f, .82f,.49f,.07f, Dark);
            pc.GetComponent<Renderer>().enabled=false;
            BuildTerminal();
            actions.Add(pc.GetComponent<Collider>(), computer);
            parcel = ShippingCarton();
            actions.Add(parcel.GetComponent<Collider>(), delivery);
            parcel.SetActive(false);
            preview = Rig(true);
            footprint=Group(root,"Footprint",Vector3.zero);
            guide=BuildGuide();
            footprint.gameObject.SetActive(false);
            preview.SetActive(false);
            FinishRoom();
            FloorContacts();
            StudioReflections();
            display=new GameObject("Showroom | title only");
            display.transform.SetParent(root,false);
            var demo=Rig(false,true);
            prototype=demo.transform;
            demo.GetComponent<BoxCollider>().enabled=false;
            prototype.SetParent(display.transform,false);
            prototype.localPosition=new Vector3(.7f,0,.62f);
            prototype.localRotation=Quaternion.Euler(0,-6,0);
            presenter=Customer(prototype.position,0).GetComponent<DriverPose>();
            presenter.name="Showroom driver";
            presenter.transform.SetParent(display.transform,true);
            presenter.Board(prototype,true);
        }

        public void Showcase(bool show)
        {
            SetAnnex(!show && renderedState!=null && renderedState.Expanded);
            if (!show) presenter.StopReplay();
            display.SetActive(show);
            if (worksite) worksite.SetActive(!show);
            foreach (var rig in stations) rig.SetActive(!show);
            visitors.enabled=!show;
            visitors.SetVisible(!show);
        }

        GameObject Box(Transform parent, string name, float x, float y, float z,
            float w, float h, float d, string hex, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = new Vector3(x,y,z);
            box.transform.localScale = new Vector3(w,h,d);
            box.GetComponent<Renderer>().sharedMaterial = Paint(hex);
            box.GetComponent<Collider>().enabled = solid;
            return box;
        }

        Transform prototype;
        readonly DriverPose presenter;

        // Keep the same mount, steering wheel and contact points while changing hardware.
        static void Equip(Transform mount,bool direct)
        {
            mount.Find("S1").gameObject.SetActive(!direct);
            mount.Find("D1").gameObject.SetActive(direct);
            var steering=mount.Find("Steering");
            if(!steering) return; // unfinished chassis
            steering.Find("Round rim").gameObject.SetActive(!direct);
            steering.Find("GT rim").gameObject.SetActive(direct);
        }

        internal void SyncEquipment(int index)
        {
            bool direct=renderedState.IsDirect(index);
            Equip(Mount(index),direct);
            if(renderedState.stations[index].telemetry)
            {
                SetTimingDisplay(Mount(index),true,direct);
                AnimateTimingDisplay(Mount(index),0,false);
            }
        }

        internal static Renderer Monitor(Transform mount)
        {
            bool direct=mount.Find("D1").gameObject.activeSelf;
            return mount.Find(direct ? "D1/D1 Dusk" : "S1/S1 Dusk").GetComponent<Renderer>();
        }

        public void AnimateShowroom(float t)
        {
            presenter.Drive(prototype,t);
        }

        GameObject Rig(bool ghost,bool direct=false)
        {
            var rig = new GameObject(ghost ? "Preview" : "Station");
            var t = rig.transform;
            t.SetParent(root);
            if (!ghost)
            {
                var body = rig.AddComponent<BoxCollider>();
                body.center = new Vector3(0,.72f,0);
                body.size = new Vector3(1,1.44f,2);
            }
            if (prototype)
            {
                var wheel=prototype.Find("Steering");
                Object.Instantiate(wheel,t,false).name="Steering";
                foreach (Transform part in prototype)
                {
                    if (part==wheel || (!part.gameObject.activeSelf && part.name!="S1" && part.name!="D1")) continue;
                    Object.Instantiate(part,t,false).name=part.name;
                }
            }
            else
            {
                BuildRig(t);
                RigContacts(t);
                prototype=t;
            }
            Equip(t,direct);
            return rig;
        }

        static void Locate(GameObject obj, Station s) =>
            obj.transform.SetPositionAndRotation(new Vector3(s.x*.25f,0,s.z*.25f),
                Quaternion.Euler(0,90*s.turns,0));

        internal Transform Mount(int index) => stations[index].transform;

        internal int HitRig(Collider hit) => stations.IndexOf(hit.gameObject);
        internal bool Vacated(int index) => visitors.Vacated(Mount(index));

        ClubState renderedState;

        void RefreshWorksite(ClubState state)
        {
            if (visibleStage!=state.fitted)
            {
                if (worksite)
                {
                    actions.Remove(worksite.GetComponent<Collider>());
                    worksite.SetActive(false);
                    UnityEngine.Object.Destroy(worksite);
                    worksite=null;
                }
                visibleStage=state.fitted;
                if (state.Building)
                {
                    worksite=Group(root,"Worksite",Vector3.zero).gameObject;
                    BuildRig(worksite.transform,visibleStage);
                    RigContacts(worksite.transform);
                    var shape=worksite.AddComponent<BoxCollider>();
                    shape.center=new Vector3(0,.63f,0);
                    shape.size=new Vector3(1,1.26f,2);
                }
            }
            if (!worksite) return;
            Locate(worksite,state.worksite);
            var collider=worksite.GetComponent<Collider>();
            if (state.delivery==Delivery.Kit) actions[collider]=assembly;
            else actions.Remove(collider);
        }

        // Receiving a carton must not restart active visitors or the cleaner.
        internal void RefreshShipment(ClubState state)
        {
            // Unpacking parts also makes the unfinished frame interactable.
            RefreshWorksite(state);
            parcel.SetActive(state.delivery==Delivery.Box);
            if(parcel.activeSelf) SetShipment(state);
            UpdateOffer(state);
            Physics.SyncTransforms();
        }

        public void Refresh(ClubState state)
        {
            HidePreview();
            SetAnnex(state.Expanded);
            RefreshShipment(state);
            // Placement only appends stations. Preserve the wheel and its driver on delivery updates.
            if (state!=renderedState)
            {
                foreach (var obj in stations) { obj.SetActive(false); UnityEngine.Object.Destroy(obj); }
                stations.Clear();
                renderedState=state;
            }
            while (stations.Count<state.stations.Count)
            {
                var obj=Rig(false,state.stations[stations.Count].equipment==Equipment.DirectDrive);
                Monitor(obj.transform).SetPropertyBlock(null);
                Locate(obj,state.stations[stations.Count]);
                stations.Add(obj);
                if(state.CoffeeInstalled) FitCupHolder(stations.Count-1);
                if(state.stations[stations.Count-1].telemetry) SyncEquipment(stations.Count-1);
            }
            visitors.Bind(this,state);
            Physics.SyncTransforms();
        }

        Renderer BuildGuide()
        {
            // One batched floor marking, independent of the rig materials and collisions.
            const string tint="51DFBE";
            for(int side=-1;side<=1;side+=2)
            {
                Detail(footprint,"Side",side*.497f,.023f,0,.018f,.004f,2,tint);
                Detail(footprint,"End",0,.023f,side*.99f,.99f,.004f,.021f,tint);
                foreach(int end in new[]{-1,1})
                {
                    Detail(footprint,"Corner",.492f*side,.024f,.899f*end,.034f,.005f,.206f,tint);
                    Detail(footprint,"Toe",.415f*side,.024f,.983f*end,.165f,.005f,.034f,tint);
                }
                // Chevrons outside the mat point toward the display.
                for(int i=0;i<2;i++)
                    Detail(footprint,"Direction",side*.09f,.014f,1.102f+.093f*i,.199f,.005f,.033f,
                        tint,0,0,0,side*25);
            }
            Batch(footprint,"Layout");
            var line=footprint.GetComponentInChildren<MeshRenderer>();
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            foreach(string color in new[]{tint,"FF5947"})
            {
                var ink=Paint(color);
                ink.EnableKeyword("_EMISSION");
                ink.SetColor("_EmissionColor",Tint(color).linear*1.05f);
            }
            return line;
        }

        internal enum Fit { Clear, Outside, Occupied, Blocked, Passage }

        internal Fit Show(ClubState state, Station spot)
        {
            var position=new Vector3(spot.x*.25f,0,spot.z*.25f);
            var rotation=Quaternion.Euler(0,90*spot.turns,0);
            footprint.SetPositionAndRotation(position,rotation);
            footprint.gameObject.SetActive(true);
            var fit=!state.FitsHall(spot) ? Fit.Outside : !state.CanPlace(spot) ? Fit.Occupied :
                Physics.CheckBox(position+Vector3.up*.78f,new Vector3(.51f,.75f,1.01f),
                    rotation,Physics.AllLayers,QueryTriggerInteraction.Ignore) ? Fit.Blocked : Fit.Clear;
            if (fit==Fit.Clear && visitors.UsesFootprint(spot)) fit=Fit.Passage;
            bool valid=fit==Fit.Clear;
            var color=Paint(valid ? "51DFBE" : "FF5947");
            if (guide.sharedMaterial!=color) guide.sharedMaterial=color;
            // Keep the actual tier and finish visible. A rejected rig should not engulf the player.
            if (valid)
            {
                Equip(preview.transform,state.shipment==ComponentPack.Profile);
                preview.transform.SetPositionAndRotation(position,rotation);
            }
            preview.SetActive(valid);
            return fit;
        }

        public void HidePreview()
        {
            preview.SetActive(false);
            footprint.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            DisposePanel(waybill,waybillSettings);
            DisposePanel(legends,keySettings);
            DisposePanel(terminal,deskSettings);
            DisposePanel(instruments,replaySettings);
            foreach (var mat in palette.Values) UnityEngine.Object.Destroy(mat);
            foreach (var mesh in models.Values) UnityEngine.Object.Destroy(mesh);
            foreach (var mesh in forms.Values) UnityEngine.Object.Destroy(mesh);
            if (grade)
            {
                foreach (var component in grade.components) UnityEngine.Object.Destroy(component);
                UnityEngine.Object.Destroy(grade);
            }
            if (hoop) UnityEngine.Object.Destroy(hoop);
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
