using System.Collections.Generic;
using UnityEngine;

namespace Club
{
    // One arrival at a time. Occupied stations can run concurrently.
    public sealed class VisitorFlow : MonoBehaviour
    {
        internal static readonly Vector3 Entry = new Vector3(-1.1f,0,-2.27f);
        static readonly Vector3 Desk = new Vector3(-2.05f,0,-1.52f);
        static readonly Vector3 Aisle = new Vector3(-1f,0,-1.75f);
        readonly Dictionary<int,Transform> customers = new Dictionary<int,Transform>();
        readonly Dictionary<int,Queue<Vector3>> routes = new Dictionary<int,Queue<Vector3>>();
        readonly List<int> departure = new List<int>();
        ClubRoom room;
        ClubState state;
        Transform arriving;
        float delay;

        public void Bind(ClubRoom club, ClubState model)
        {
            room = club;
            if (state == model) return;
            state = model;
            if (arriving) Destroy(arriving.gameObject);
            foreach (var t in customers.Values) Destroy(t.gameObject);
            customers.Clear();
            routes.Clear();
            departure.Clear();
            delay = 2;
            foreach (var visit in state.visits)
            {
                int index = visit.station;
                var actor = room.Customer(Desk);
                customers.Add(index, actor);
                if (visit.stage == VisitStage.Walking && Route(index, out var path))
                    routes.Add(index, path);
                else Sit(index);
            }
        }

        public void SetVisible(bool visible)
        {
            if (arriving) arriving.gameObject.SetActive(visible);
            foreach (var actor in customers.Values) actor.gameObject.SetActive(visible);
        }

        void Update() => Tick(Time.deltaTime);

        internal void Tick(float dt)
        {
            if (dt <= 0 || state == null) return;
            state.Advance(dt);
            foreach (var pair in customers)
            {
                int index = pair.Key;
                if (!state.IsBusy(index))
                {
                    Destroy(pair.Value.gameObject);
                    departure.Add(index);
                }
                else if (routes.TryGetValue(index,out var path) && Walk(pair.Value,path.Peek(),dt))
                {
                    path.Dequeue();
                    if (path.Count == 0) Sit(index);
                }
            }
            foreach (var key in departure) customers.Remove(key);
            if (departure.Count != 0)
            {
                // The elapsed interval belonged to the old session, not the next arrival.
                departure.Clear();
                delay = 3;
                return;
            }

            if (state.stations.Count == state.visits.Count || (delay -= dt) > 0) return;
            if (!arriving) arriving = room.Customer(Entry);
            if (!Walk(arriving,Desk,dt)) return;
            for (int i=0; i<state.stations.Count; i++)
            {
                if (state.IsBusy(i) || !Route(i,out var route) || !state.TryCheckIn(i)) continue;
                customers.Add(i,arriving);
                routes.Add(i,route);
                arriving = null;
                delay = 7;
                return;
            }
            delay = 2;
        }

        static bool Walk(Transform actor, Vector3 goal, float dt)
        {
            Vector3 delta = goal - actor.position;
            if (delta.sqrMagnitude > .00001f) actor.rotation = Quaternion.LookRotation(delta);
            actor.position = Vector3.MoveTowards(actor.position,goal,1.6f*dt);
            return actor.position == goal;
        }

        void Sit(int index)
        {
            routes.Remove(index);
            state.Seat(index);
            Station spot = state.stations[index];
            Quaternion rotation = Quaternion.Euler(0,90*spot.turns,0);
            var actor = customers[index];
            actor.SetPositionAndRotation(new Vector3(spot.x*.25f,0,spot.z*.25f)
                + rotation * new Vector3(0,-.29f,-.43f),rotation);
            foreach (Transform part in actor)
            {
                float side=Mathf.Sign(part.localPosition.x);
                switch (part.name)
                {
                    case "Leg":
                        Pose(part,side*.105f,.811f,.216f,-85);
                        break;
                    case "Shin":
                        Pose(part,side*.105f,.706f,.61f,-64);
                        break;
                    case "Shoe":
                        Pose(part,side*.105f,.618f,.842f,-18);
                        break;
                    case "Arm":
                        Pose(part,side*.227f,1.263f,.069f,-27);
                        break;
                    case "Forearm":
                        Pose(part,side*.193f,1.159f,.246f,-107);
                        part.localRotation*=Quaternion.Euler(0,0,-side*12);
                        break;
                    case "Hand":
                        Pose(part,side*.154f,1.213f,.378f,0);
                        break;
                }
            }
        }

        static void Pose(Transform part,float x,float y,float z,float pitch)
        {
            part.localPosition=new Vector3(x,y,z);
            part.localRotation=Quaternion.Euler(pitch,0,0);
        }

        // Shortest walk on the same 25 cm grid used by the placement tool.
        bool Route(int index,out Queue<Vector3> path)
        {
            path = new Queue<Vector3>();
            Station target = state.stations[index];
            var start = new Vector2Int(-4,-7);
            var open = new Queue<Vector2Int>();
            var prev = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            open.Enqueue(start);
            var steps = new [] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
            while (open.Count > 0)
            {
                var p = open.Dequeue();
                int dx = Mathf.Abs(p.x-target.x)-target.HalfWidth;
                int dz = Mathf.Abs(p.y-target.z)-target.HalfDepth;
                if ((dx == 1 && dz <= 0) || (dz == 1 && dx <= 0))
                {
                    var reverse = new Stack<Vector3>();
                    for (; p != start; p = prev[p]) reverse.Push(new Vector3(p.x*.25f,0,p.y*.25f));
                    path.Enqueue(Aisle);
                    while (reverse.Count > 0) path.Enqueue(reverse.Pop());
                    return true;
                }
                foreach (var step in steps)
                {
                    var q = p + step;
                    if (q.x < -4 || q.x > 15 || q.y < -7 || q.y > 9 || prev.ContainsKey(q)) continue;
                    if (state.stations.Exists(s => Mathf.Abs(q.x-s.x) <= s.HalfWidth &&
                        Mathf.Abs(q.y-s.z) <= s.HalfDepth)) continue;
                    prev[q]=p;
                    open.Enqueue(q);
                }
            }
            return false;
        }
    }
}
