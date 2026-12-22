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
        readonly List<GameObject> stations = new List<GameObject>();
        public readonly Dictionary<Collider, IInteraction> actions = new Dictionary<Collider, IInteraction>();
        const string Dark = "181B22", Frame = "49515C", Wall = "292A32", Accent = "FF5929";

        public ClubRoom(Shader lit, IInteraction computer, IInteraction delivery)
        {
            shader = lit;
            root = new GameObject("Club | 8 x 5 m").transform;
            visitors = root.gameObject.AddComponent<VisitorFlow>();
            Box(root, "Floor", 0,-.1f,0, 8,.2f,5, Rubber);
            Box(root, "Back", 0,1.5f,2.6f, 8,3,.2f, Wall);
            Box(root, "Entry", 0,1.5f,-2.6f, 8,3,.2f, Wall);
            Box(root, "West", -4.1f,1.5f,0, .2f,3,5, Frame);
            Box(root, "East", 4.1f,1.5f,0, .2f,3,5, Frame);
            Box(root, "Ceiling", 0,3.1f,0, 8,.2f,5, Wall);
            Box(root, "Storage", -2.7f,1.5f,.12f, 2.6f,3,.14f, Wall);
            Box(root, "Storage return", -1.47f,1.5f,2.02f, .14f,3,.96f, Wall);
            Box(root, "Delivery pad", -2.72f,.055f,1.33f, 1.22f,.11f,1.18f, Frame);
            Box(root, "Bay accent", -2.72f,.13f,1.33f, 1.22f,.04f,1.18f, Accent);
            Box(root, "Reception", -2.78f,.4f,-.65f, 2.04f,.8f,.68f, Dark);
            Box(root, "Worktop", -2.78f,.84f,-.65f, 2.12f,.08f,.74f, Dark);
            Box(root, "Stand", -2.7f,1,-.62f, .08f,.28f,.08f, Frame);
            Box(root, "Keyboard", -2.7f,.9f,-.89f, .44f,.035f,.17f, Frame);
            var pc = Box(root, "Admin terminal", -2.7f,1.29f,-.65f, .82f,.49f,.07f, Dark);
            Detail(root,"Display",-2.7f,1.29f,-.691f,.76f,.425f,.012f,Dark)
                .GetComponent<Renderer>().sharedMaterial=Panel(true);
            actions.Add(pc.GetComponent<Collider>(), computer);
            parcel = Box(root, "Delivery", -2.72f,.58f,1.33f, 1.04f,.86f,.98f, "C08B50");
            Box(parcel.transform,"Tape", 0,.01f,0, .13f,1,1.01f, "ECD6A7", false);
            actions.Add(parcel.GetComponent<Collider>(), delivery);
            parcel.SetActive(false);
            preview = Rig(true);
            preview.SetActive(false);
            previewParts=preview.GetComponentsInChildren<Renderer>(true);
            FinishRoom();
            display=new GameObject("Showroom | title only");
            display.transform.SetParent(root,false);
            for (int i=0;i<2;i++)
            {
                var demo=Rig(false);
                demo.GetComponent<BoxCollider>().enabled=false;
                demo.transform.SetParent(display.transform,false);
                demo.transform.localPosition=new Vector3(.465f+i*1.89f,0,.483f);
                demo.transform.localRotation=Quaternion.Euler(0,-6,0);
            }
        }

        public void Showcase(bool show)
        {
            display.SetActive(show);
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

        GameObject Rig(bool ghost)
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
            BuildRig(t);
            return rig;
        }

        static void Locate(GameObject obj, Station s) =>
            obj.transform.SetPositionAndRotation(new Vector3(s.x*.25f,0,s.z*.25f),
                Quaternion.Euler(0,90*s.turns,0));

        internal Transform Customer(Vector3 position)
        {
            var person = new GameObject("Visitor").transform;
            person.SetParent(root);
            person.position = position;
            Detail(person,"Jacket",0,1.15f,0,.418f,.665f,.298f,"486268",.126f);
            Round(person,"Neck",0,1.484f,0,.144f,.15f,"C89273",0);
            Detail(person,"Head",0,1.62f,0,.207f,.266f,.224f,"CC9372",.098f);
            Detail(person,"Nose",0,1.592f,.111f,.037f,.056f,.036f,"BB8063",.016f);
            Detail(person,"Mouth",0,1.556f,.103f,.059f,.009f,.014f,"814F41",.004f);
            Detail(person,"Hair",0,1.704f,-.024f,.226f,.168f,.233f,"382D2A",.08f,-12);
            Detail(person,"Hood",0,1.398f,-.111f,.388f,.211f,.231f,"344752",.099f);
            foreach (float side in new [] {-1f,1f})
            {
                Detail(person,"Eye",side*.042f,1.629f,.109f,.026f,.01f,.008f,Dark,.003f);
                Detail(person,"Ear",side*.103f,1.612f,-.002f,.042f,.074f,.056f,"C38B69",.019f);
                Detail(person,"Leg",side*.103f,.654f,0,.179f,.452f,.196f,Dark,.08f);
                Detail(person,"Shin",side*.103f,.285f,0,.149f,.451f,.163f,Dark,.068f);
                Detail(person,"Shoe",side*.103f,.078f,.054f,.151f,.129f,.286f,Leather,.058f);
                Detail(person,"Arm",side*.229f,1.294f,.012f,.137f,.337f,.162f,"344752",.065f);
                Detail(person,"Forearm",side*.237f,1.04f,.023f,.121f,.319f,.137f,"486268",.059f);
                Detail(person,"Hand",side*.237f,.88f,.022f,.089f,.121f,.081f,"C89273",.038f);
            }
            return person;
        }

        public void Refresh(ClubState state)
        {
            HidePreview();
            parcel.SetActive(state.delivery == Delivery.Box);
            foreach (var obj in stations) { obj.SetActive(false); UnityEngine.Object.Destroy(obj); }
            stations.Clear();
            foreach (var spot in state.stations)
            {
                var obj = Rig(false);
                Locate(obj, spot);
                stations.Add(obj);
            }
            visitors.Bind(this,state);
            Physics.SyncTransforms();
        }

        public bool Show(ClubState state, Station spot)
        {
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
            foreach (var mat in palette.Values) UnityEngine.Object.Destroy(mat);
            foreach (var mesh in forms.Values) UnityEngine.Object.Destroy(mesh);
            foreach (var tex in maps) UnityEngine.Object.Destroy(tex);
            if (hoop) UnityEngine.Object.Destroy(hoop);
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
