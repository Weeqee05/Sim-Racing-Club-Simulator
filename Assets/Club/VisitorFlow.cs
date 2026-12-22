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
                else Sit(index,true);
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
                    room.Mount(index).Find("Steering").localRotation=Quaternion.identity;
                    Destroy(pair.Value.gameObject);
                    departure.Add(index);
                }
                else if (routes.TryGetValue(index,out var path))
                {
                    if (!Walk(pair.Value,path.Peek(),dt)) continue;
                    path.Dequeue();
                    if (path.Count == 0) Sit(index);
                }
                else
                {
                    var visitor=pair.Value.GetComponent<DriverPose>();
                    foreach (var visit in state.visits)
                    {
                        if (visit.station!=index) continue;
                        visitor.Drive(room.Mount(index),ClubState.SessionLength-visit.remaining);
                        break;
                    }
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
            if (delta.sqrMagnitude > .00001f) actor.rotation = Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(delta),dt*570);
            var next=Vector3.MoveTowards(actor.position,goal,1.6f*dt);
            actor.GetComponent<DriverPose>().Stride(Vector3.Distance(actor.position,next));
            actor.position=next;
            return actor.position == goal;
        }

        void Sit(int index,bool restored=false)
        {
            routes.Remove(index);
            state.Seat(index);
            customers[index].GetComponent<DriverPose>().Board(room.Mount(index),restored);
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
