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

    public sealed class ClubRoom
    {
        readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        readonly Transform root;
        readonly VisitorFlow visitors;
        readonly Shader shader;
        readonly GameObject parcel, preview;
        readonly List<GameObject> stations = new List<GameObject>();
        public readonly Dictionary<Collider, IInteraction> actions = new Dictionary<Collider, IInteraction>();
        const string Dark = "222F3D", Frame = "415464", Wall = "D5DDD8", Accent = "FF6539", Cyan = "36CECC";

        public ClubRoom(Shader lit, IInteraction computer, IInteraction delivery)
        {
            shader = lit;
            root = new GameObject("Club | 8 x 5 m").transform;
            visitors = root.gameObject.AddComponent<VisitorFlow>();
            Box(root, "Floor", 0,-.1f,0, 8,.2f,5, "697681");
            Box(root, "Hall", 1.5f,.001f,.25f, 4.5f,.002f,3.5f, "53636C", false);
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
            Box(root, "Worktop", -2.78f,.84f,-.65f, 2.12f,.08f,.74f, "BC906E");
            Box(root, "Stand", -2.7f,1,-.62f, .08f,.28f,.08f, Frame);
            Box(root, "Keyboard", -2.7f,.9f,-.89f, .44f,.035f,.17f, Frame);
            var pc = Box(root, "Admin terminal", -2.7f,1.29f,-.65f, .82f,.49f,.07f, Dark);
            Box(root, "Display", -2.7f,1.29f,-.691f, .76f,.425f,.012f, Cyan, false);
            actions.Add(pc.GetComponent<Collider>(), computer);
            parcel = Box(root, "Delivery", -2.72f,.58f,1.33f, 1.04f,.86f,.98f, "C08B50");
            Box(parcel.transform,"Tape", 0,.01f,0, .13f,1,1.01f, "ECD6A7", false);
            actions.Add(parcel.GetComponent<Collider>(), delivery);
            parcel.SetActive(false);
            preview = Rig(true);
            preview.SetActive(false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.62f,.68f,.74f);
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
                if (light.type == LightType.Directional) light.intensity = .45f;
            foreach (float x in new [] { -2.55f, .25f, 2.7f })
            {
                var lamp = new GameObject("Ceiling light").AddComponent<Light>();
                lamp.transform.SetParent(root);
                lamp.transform.position = new Vector3(x,2.72f,0);
                lamp.type = LightType.Point;
                lamp.range = 5;
                lamp.intensity = 3.5f;
                Box(root, "Fixture", x,2.96f,0, .4f,.06f,2.4f, "F8FAFF", false);
            }
        }

        Material Paint(string hex)
        {
            if (palette.TryGetValue(hex, out var material)) return material;
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            material = new Material(shader) { color = color, name = hex };
            material.SetFloat("_Smoothness", .22f);
            palette.Add(hex, material);
            return material;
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
            Box(t,"Base",0,.1f,0, .85f,.16f,1.9f,Frame,false);
            Box(t,"Seat",0,.4f,-.46f,.59f,.26f,.65f,Dark,false);
            Box(t,"Backrest",0,.83f,-.76f,.57f,.86f,.15f,Dark,false).transform.localRotation = Quaternion.Euler(-10,0,0);
            Box(t,"Headrest",0,1.23f,-.84f,.37f,.22f,.16f,Accent,false);
            Box(t,"Pedals",0,.29f,.65f,.45f,.07f,.28f,Dark,false).transform.localRotation = Quaternion.Euler(-24,0,0);
            Box(t,"Column",0,.54f,.34f,.12f,.82f,.12f,Frame,false);
            Box(t,"Wheel base",0,.88f,.18f,.25f,.16f,.38f,Dark,false);
            for (int i=0; i<12; i++)
            {
                float a = i * Mathf.PI / 6;
                Box(t,"Rim",.17f*Mathf.Sin(a),.88f+.17f*Mathf.Cos(a),-.035f,
                    .098f,.04f,.04f,i==0?Accent:Dark,false).transform.localRotation = Quaternion.Euler(0,0,-30*i);
            }
            Box(t,"Monitor stand",0,.68f,.62f,.08f,1,.08f,Frame,false);
            Box(t,"Monitor",0,1.24f,.62f,.94f,.5f,.06f,Dark,false);
            Box(t,"Screen",0,1.24f,.585f,.88f,.44f,.01f,Cyan,false);
            Box(t,"PC",.32f,.45f,.73f,.22f,.52f,.38f,Dark,false);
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
            Box(person,"Jacket",0,1.15f,0,.43f,.65f,.28f,"398988",false);
            Box(person,"Head",0,1.62f,0,.28f,.31f,.28f,"C89273",false);
            Box(person,"Hair",0,1.77f,-.02f,.30f,.10f,.30f,Dark,false);
            foreach (float side in new [] {-1f,1f})
            {
                Box(person,"Leg",side*.11f,.435f,0,.17f,.84f,.19f,Dark,false);
                Box(person,"Arm",side*.258f,1.15f,0,.105f,.58f,.15f,"245B65",false);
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
            foreach (var r in preview.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = Paint(valid ? "34DC9F" : "FC574E");
            return valid;
        }

        public void HidePreview() => preview.SetActive(false);
        public void Dispose()
        {
            foreach (var mat in palette.Values) UnityEngine.Object.Destroy(mat);
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
