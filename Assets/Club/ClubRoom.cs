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
        readonly Shader shader;
        readonly GameObject parcel, preview;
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
            Box(root, "East", 4.1f,1.5f,0, .2f,3,5, Frame);
            Box(root, "Ceiling", 0,3.1f,0, 8,.2f,5, Wall);
            Box(root, "Storage", -2.7f,1.5f,.12f, 2.6f,3,.14f, Wall);
            Box(root, "Storage return", -1.47f,1.5f,2.02f, .14f,3,.96f, Wall);
            Box(root, "Delivery pad", -2.72f,.055f,1.33f, 1.22f,.11f,1.18f, Frame);
            Box(root, "Bay accent", -2.72f,.13f,1.33f, 1.22f,.04f,1.18f, Accent);
            Box(root, "Reception", -2.78f,.4f,-.65f, 2.04f,.8f,.68f, Dark);
            Box(root, "Worktop", -2.78f,.84f,-.65f, 2.12f,.08f,.74f, Dark)
                .GetComponent<Renderer>().enabled=false;
            Box(root, "Stand", -2.7f,1,-.62f, .08f,.28f,.08f, Frame);
            DeskHardware();
            var pc = Box(root, "Admin terminal", -2.7f,1.29f,-.65f, .82f,.49f,.07f, Dark);
            pc.GetComponent<Renderer>().enabled=false;
            BuildTerminal();
            actions.Add(pc.GetComponent<Collider>(), computer);
            parcel = Box(root, "Delivery", -2.72f,.58f,1.33f, 1.04f,.86f,.98f, "C08B50");
            Box(parcel.transform,"Tape", 0,.01f,0, .13f,1,1.01f, "ECD6A7", false);
            Detail(parcel.transform,"Freight label",.502f,.103f,-.115f,.009f,.338f,.382f,Enamel);
            for (int j=0;j<17;j++)
                Detail(parcel.transform,"Barcode",.509f,.052f,-.249f+j*.017f,.005f,.145f,j%4==0?.015f:.008f,Dark);
            Detail(parcel.transform,"Express",.509f,.207f,-.115f,.007f,.047f,.323f,Trim);
            foreach(float z in new[]{-.397f,.397f})
                Detail(parcel.transform,"Band",.003f,0,z,1.006f,1.009f,.037f,Rubber);
            actions.Add(parcel.GetComponent<Collider>(), delivery);
            parcel.SetActive(false);
            preview = Rig(true);
            previewParts=preview.GetComponentsInChildren<Renderer>(true);
            preview.SetActive(false);
            FinishRoom();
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
        }

        internal void SyncEquipment(int index)
        {
            Equip(Mount(index),renderedState.stations[index].equipment==Equipment.DirectDrive);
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
                prototype=t;
            }
            Equip(t,direct);
            return rig;
        }

        static void Locate(GameObject obj, Station s) =>
            obj.transform.SetPositionAndRotation(new Vector3(s.x*.25f,0,s.z*.25f),
                Quaternion.Euler(0,90*s.turns,0));

        internal Transform Mount(int index) => stations[index].transform;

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

        public void Refresh(ClubState state)
        {
            HidePreview();
            RefreshWorksite(state);
            parcel.SetActive(state.delivery == Delivery.Box);
            UpdateOffer(state);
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
            }
            visitors.Bind(this,state);
            Physics.SyncTransforms();
        }

        public bool Show(ClubState state, Station spot)
        {
            Equip(preview.transform,state.shipment==ComponentPack.Profile);
            Locate(preview, spot);
            preview.SetActive(true);
            bool valid = state.CanPlace(spot) && !Physics.CheckBox(
                preview.transform.position + Vector3.up*.78f, new Vector3(.51f,.75f,1.01f),
                preview.transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (previewColor != valid)
            {
                previewColor=valid;
                var paint=Paint(valid ? "34DC9F" : "FC574E");
                foreach (var r in previewParts) r.sharedMaterial=paint;
            }
            return valid;
        }

        public void HidePreview() => preview.SetActive(false);
        public void Dispose()
        {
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
            if (daylight) UnityEngine.Object.Destroy(daylight);
            if (hoop) UnityEngine.Object.Destroy(hoop);
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
