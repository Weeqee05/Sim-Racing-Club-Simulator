using System.Collections.Generic;
using UnityEngine;

namespace Club
{
    // One arrival at a time. Occupied stations can run concurrently.
    public sealed class VisitorFlow : MonoBehaviour
    {
        internal static readonly Vector3 Entry = new Vector3(-1.1f,0,-2.27f);
        static readonly Vector3 Vestibule = new Vector3(-1.1f,0,-3.78f);
        // The alley behind the brick return hides creation and retirement through clear glazing.
        static readonly Vector3 Alley = new Vector3(.31f,0,-3.78f);
        // Return along the existing shopfront, inside the bike rack. The corner
        // of the building hides retirement. No additional pedestrian is spawned.
        static readonly Vector3 Corner = new Vector3(-10.48f,0,-3.78f);
        readonly Queue<Vector3> arrivalPath=new();
        static readonly Vector3 Desk = new Vector3(-2.05f,0,-1.52f);
        static readonly Vector3 Aisle = new Vector3(-1f,0,-1.75f);
        readonly Dictionary<int,Transform> customers = new Dictionary<int,Transform>();
        readonly Dictionary<int,Queue<Vector3>> routes = new Dictionary<int,Queue<Vector3>>();
        readonly List<int> departure = new List<int>();
        sealed class ExitWalk
        {
            internal DriverPose actor;
            internal Transform rig;
            internal Queue<Vector3> path;
            internal float rise;
        }
        readonly List<ExitWalk> leaving=new List<ExitWalk>();
        ClubRoom room;
        ClubState state;
        Transform arriving, manager;
        float delay, feedback, deskTime, acceptedTime;
        internal int DecisionLeft => state!=null && state.deskDecisionElapsed>0 && state.ReadyForOffer(state.DeskOfferPrice)
            ? Mathf.CeilToInt(ClubState.DecisionSeconds-state.deskDecisionElapsed) : 0;
        int arrivalDay;
        GuestRequest missed;
        internal bool Approaching => arriving;
        internal bool Waiting => arriving && arrivalPath.Count==0 && !state.closed && arrivalDay==state.Day;

        // The guest shares the aisle with the player. Use a sight test rather than
        // adding a collider which could block movement or equipment placement.
        internal bool AimingAtGuest(Transform eye,RaycastHit obstacle)
        {
            if(!Waiting) return false;
            var delta=arriving.position-eye.position;
            if(delta.x*delta.x+delta.z*delta.z>2.2f*2.2f) return false;
            float depth=Vector3.Dot(new Vector3(delta.x,0,delta.z),
                new Vector3(eye.forward.x,0,eye.forward.z).normalized);
            if(depth<.35f) return false;
            float distance=depth/Mathf.Max(.01f,new Vector2(eye.forward.x,eye.forward.z).magnitude);
            if(obstacle.collider && obstacle.distance<distance-.12f) return false;
            var offset=eye.position+distance*eye.forward-arriving.position;
            return offset.y>=.96f && offset.y<=1.8f &&
                offset.x*offset.x+offset.z*offset.z<.205f*.205f;
        }
        // Movement is transient. Reload restarts an unfinished job from the workshop,
        // while the shift contract and completed services live in ClubState.
        static readonly Vector3 Workshop = new Vector3(-1.82f,0,1.94f);
        static readonly Vector3 WorkshopDoor = new Vector3(-1.82f,0,1);
        DriverPose attendant;
        Queue<Vector3> servicePath, returnPath;
        int assigned=-1;
        float workTime, idleTime, retry;
        internal int AssignedRig => assigned;
        internal bool Servicing => assigned>=0 && servicePath.Count==0;
        internal bool Returning => assigned<0 && servicePath!=null;
        internal bool Blocked { get; private set; }
        internal int ManualRig { get; set; } = -1;

        void ResetService()
        {
            if(attendant)
            {
                attendant.gameObject.SetActive(false);
                Destroy(attendant.gameObject);
            }
            attendant=null;
            servicePath=returnPath=null;
            assigned=-1;
            workTime=idleTime=retry=0;
            Blocked=false;
        }

        void UpdateService(float dt)
        {
            if(!state.AttendantHired)
            {
                if(attendant) ResetService();
                return;
            }
            if(!attendant)
            {
                attendant=room.Attendant(Workshop).GetComponent<DriverPose>();
                attendant.transform.rotation=Quaternion.LookRotation(Vector3.back);
                attendant.OnStandby(0);
            }
            if(servicePath==null)
            {
                var actor=attendant.transform;
                actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(Vector3.back),dt*220);
                attendant.OnStandby(idleTime+=dt);
                if((retry-=dt)>0) return;
                retry=.4f;
                Blocked=false;
                for(int i=0;i<state.stations.Count;i++)
                {
                    if(!state.stations[i].NeedsCleaning || i==ManualRig || !Vacated(room.Mount(i))) continue;
                    if(!Route(i,out var path,true)) { Blocked=true; continue; }
                    assigned=i;
                    servicePath=path;
                    // Protect both legs from furniture being placed in the aisle.
                    returnPath=new Queue<Vector3>(new Stack<Vector3>(path));
                    returnPath.Enqueue(Workshop);
                    workTime=0;
                    Blocked=false;
                    break;
                }
                return;
            }
            if(servicePath.Count>0 && !Follow(attendant.transform,servicePath,dt)) return;
            if(assigned<0)
            {
                servicePath=null;
                idleTime=retry=0;
                return;
            }
            if(state.stations[assigned].NeedsCleaning && !state.IsBusy(assigned))
            {
                workTime+=dt;
                attendant.WipeRig(room.Mount(assigned),Mathf.Clamp01(workTime/4f));
                if(workTime<4f) return;
                state.ServiceRig(assigned);
            }
            assigned=-1;
            servicePath=returnPath;
            returnPath=null;
        }
        internal bool Vacated(Transform mount)
        {
            foreach(var exit in leaving)
                if(exit.rig==mount && (exit.rise<1 ||
                    Vector3.Distance(exit.actor.transform.position,mount.position)<.85f)) return false;
            return true;
        }
        internal GuestRequest? LastMiss => feedback>0 ? missed : null;

        public void Bind(ClubRoom club, ClubState model)
        {
            room = club;
            if (state == model) return;
            // Follow the controller, not the camera as it moves toward the terminal.
            manager=Camera.main ? Camera.main.transform.parent : null;
            ResetService();
            ManualRig=-1;
            state = model;
            room.SlideEntrance(false,1);
            arrivalPath.Clear();
            if (arriving) Destroy(arriving.gameObject);
            arriving=null;
            foreach (var t in customers.Values) Destroy(t.gameObject);
            foreach(var exit in leaving) Destroy(exit.actor.gameObject);
            leaving.Clear();
            customers.Clear();
            routes.Clear();
            departure.Clear();
            delay = 1;
            feedback=0;
            int ordinal=state.paidVisits-state.visits.Count;
            foreach (var visit in state.visits)
            {
                int index = visit.station;
                if(visit.appearance<0) visit.appearance=ordinal%3;
                ordinal++;
                var actor = room.Customer(Desk,visit.appearance);
                customers.Add(index, actor);
                if (visit.stage == VisitStage.Walking && Route(index, out var path))
                    routes.Add(index, path);
                else Sit(index,true);
            }
            deskTime=0;
            // A loaded agreement is already acknowledged. Do not repeat the gesture.
            acceptedTime=state.AgreedDeskPrice>0 ? 5 : -1;
            if(state.waitingAtDesk)
            {
                arriving=room.Customer(Desk,state.NextAppearance);
                arriving.name="Waiting visitor";
                arriving.rotation=Quaternion.identity;
                arrivalDay=state.Day;
                arriving.GetComponent<DriverPose>().AtReception(0,acceptedTime);
            }
        }

        public void SetVisible(bool visible)
        {
            room?.ShowStreet(visible);
            if(attendant) attendant.gameObject.SetActive(visible);
            foreach(var exit in leaving) exit.actor.gameObject.SetActive(visible);
            if (arriving) arriving.gameObject.SetActive(visible);
            foreach (var actor in customers.Values) actor.gameObject.SetActive(visible);
        }

        void Update() => Tick(Time.deltaTime);

        // One unpaid arrival can get a head start near the end of a full session.
        // Keep legacy saves on the original cadence. Leave the doorway clear if
        // reloading just before a driver stands up.
        bool DueAtDesk(bool ready)
        {
            if(state.pace!=ClubPace.Standard) return ready;
            float next=float.PositiveInfinity;
            foreach(var visit in state.visits)
                if(visit.stage==VisitStage.Driving) next=Mathf.Min(next,visit.remaining);
            return next>=5 && (ready || next<=25);
        }

        bool ThresholdClear(DriverPose self=null)
        {
            foreach(var exit in leaving)
            {
                if(exit.actor==self) continue;
                // Unpaid departures head back to the very same spawn point.
                if(!exit.rig) return false;
                var p=exit.actor.transform.position;
                if(p.z>-3.65f || Mathf.Abs(p.x-Entry.x)<.48f) return false;
            }
            return true;
        }

        bool AffordableSeatReady(GuestRequest request)
        {
            for(int i=0;i<state.stations.Count;i++)
                if(state.Available(i) && request.Accepts(state.AdmissionRate(i),state.IsDirect(i)))
                    return true;
            return false;
        }

        void LeaveUnpaid(string reason)
        {
            var back=new Queue<Vector3>();
            if(arriving.position.z>Entry.z) back.Enqueue(Entry);
            if(arriving.position.z>Vestibule.z) back.Enqueue(Vestibule);
            back.Enqueue(Alley);
            state.waitingAtDesk=false;
            state.ClearDeskOffer();
            arriving.name=reason;
            leaving.Add(new ExitWalk {actor=arriving.GetComponent<DriverPose>(),rise=1,path=back});
            arrivalPath.Clear();
            arriving=null;
        }

        internal void Tick(float dt)
        {
            if (dt <= 0 || state == null) return;
            room.TickStreet(dt);
            if(feedback>0) feedback-=dt;
            // An unpaid guest can be on either side of the sliding door at closing.
            // Return them to the pavement without charging or recording a price rejection.
            if(arriving && (state.closed || state.Day!=arrivalDay || state.stations.Count==0))
                LeaveUnpaid("Leaving at closing time");
            bool sensor=arriving && arriving.position.z<-1.88f && arriving.position.x<Entry.x+.38f;
            foreach(var exit in leaving)
            {
                var p=exit.actor.transform.position;
                if(p.z<-1.65f && p.z>-3.47f && Mathf.Abs(p.x-Entry.x)<.86f) sensor=true;
            }
            if(manager)
            {
                var p=manager.position;
                // Approach from either side. Keep the leaf clear during a turn on the mat.
                if(Mathf.Abs(p.x-Entry.x)<.92f && Mathf.Abs(p.z+2.434f)<1.38f) sensor=true;
            }
            room.SlideEntrance(sensor,dt);
            UpdateExits(dt);
            state.Advance(dt);
            UpdateService(dt);
            foreach (var pair in customers)
            {
                int index = pair.Key;
                if (!state.IsBusy(index))
                {
                    var driver=pair.Value.GetComponent<DriverPose>();
                    driver.StopReplay();
                    if(state.CoffeeInstalled) room.PlaceDrink(index,false);
                    room.SyncEquipment(index);
                    if (Route(index,out var exitPath))
                    {
                        var reverse=new Queue<Vector3>(new Stack<Vector3>(exitPath));
                        reverse.Enqueue(Entry);
                        reverse.Enqueue(Vestibule);
                        // Leave shoulder room at the brick return and the bike rack.
                        reverse.Enqueue(new Vector3(-3.46f,0,-4.12f));
                        reverse.Enqueue(new Vector3(-4.74f,0,-4.12f));
                        reverse.Enqueue(Corner);
                        pair.Value.name="Departing visitor";
                        leaving.Add(new ExitWalk {actor=driver,rig=room.Mount(index),path=reverse});
                    }
                    else Destroy(pair.Value.gameObject);
                    departure.Add(index);
                }
                else if (routes.TryGetValue(index,out var path))
                {
                    if (Follow(pair.Value,path,dt)) Sit(index);
                }
                else
                {
                    var visitor=pair.Value.GetComponent<DriverPose>();
                    foreach (var visit in state.visits)
                    {
                        if (visit.station!=index) continue;
                        float elapsed=state.RideSeconds-visit.remaining;
                        visitor.Drive(room.Mount(index),elapsed);
                        if(state.stations[index].telemetry) room.AnimateTimingDisplay(room.Mount(index),elapsed,true);
                        break;
                    }
                }
            }
            foreach (var key in departure) customers.Remove(key);
            if (departure.Count != 0)
            {
                // The elapsed interval belonged to the old session, not the next arrival.
                departure.Clear();
                delay = state.DepartureDelaySeconds;
                return;
            }

            if(state.closed) return;
            bool ready=state.HasAvailableRig();
            if (!arriving)
            {
                if(!ready && (state.pace!=ClubPace.Standard || state.visits.Count==0)) return;
                if((delay-=dt)>0 || !DueAtDesk(ready) || !ThresholdClear()) return;
                arriving=room.Customer(Alley,state.NextAppearance);
                arrivalDay=state.Day;
                deskTime=0;
                acceptedTime=-1;
                arriving.rotation=Quaternion.LookRotation(Vector3.left);
                arrivalPath.Enqueue(Vestibule);
                arrivalPath.Enqueue(Entry);
                arrivalPath.Enqueue(Desk);
                return;
            }
            if (!Follow(arriving,arrivalPath,dt,entering:true)) return;
            // Wait beside the counter, not in the shared aisle. A finished ride
            // frees the model immediately, before the outgoing actor has stood up.
            state.waitingAtDesk=true;
            var request=state.NextGuest;
            bool hold=(delay-=dt)>0 || !ready || !ThresholdClear();
            if(state.AgreedDeskPrice>0)
            {
                if(acceptedTime<0) acceptedTime=0;
                acceptedTime+=dt;
                // An unrelated vacant rig must not turn away an agreed guest.
                hold|=acceptedTime<1.25f || !AffordableSeatReady(request);
            }
            else if(state.pace==ClubPace.Standard && state.DeskOfferPrice>0)
            {
                // A free D1 cannot start the clock for someone waiting for an S1.
                if(!hold && state.ReadyForOffer(request.budget)) state.deskDecisionElapsed+=dt;
                hold=state.deskDecisionElapsed<ClubState.DecisionSeconds;
                if(!hold) state.deskDecisionElapsed=0;
            }
            else
            {
                state.deskDecisionElapsed=0;
                // A price rejection means no installed seat fits. In a mixed club
                // keep the queue when a suitable seat just needs time or cleaning.
                if(!hold && state.pace==ClubPace.Standard && state.CanServeNext(state.StandardPrice,state.PremiumPrice))
                    hold=!AffordableSeatReady(request);
            }
            if(hold)
            {
                if(deskTime==0) arriving.name="Waiting visitor";
                arriving.rotation=Quaternion.RotateTowards(arriving.rotation,Quaternion.identity,dt*190);
                arriving.GetComponent<DriverPose>().AtReception(deskTime+=dt,acceptedTime);
                return;
            }
            bool mismatch=false;
            // Class preference comes first. Within each class, try affordable
            // timing screens before plain rigs, still requiring a clear route.
            for (int pass=0;pass<5;pass++)
            for (int i=0; i<state.stations.Count; i++)
            {
                bool direct=state.IsDirect(i);
                // Keep the desk as an affordable fallback when no suitable cockpit is free.
                int priority=ClubState.RigPriority(request,state.IsBudgetRig(i),direct,state.WantsTelemetry(i,request));
                if (priority!=pass || !state.Available(i) || !Route(i,out var route)) continue;
                if (!request.Accepts(state.AdmissionRate(i),direct)) { mismatch=true; continue; }
                if (!state.TryCheckIn(i)) continue;
                if(deskTime>0) arriving.name="Visitor";
                customers.Add(i,arriving);
                routes.Add(i,route);
                arriving = null;
                delay = state.AdmissionDelaySeconds;
                return;
            }
            if(mismatch)
            {
                if(request.needsDirect) state.missingDirect++;
                else state.overBudget++;
                missed=request;
                feedback=4;
                LeaveUnpaid("Unserved visitor");
                delay=5;
            }
            else
            {
                // No path is a layout issue, not a price rejection. Release the
                // desk for another approach without consuming the demand entry.
                LeaveUnpaid("Blocked visitor");
                delay=state.AdmissionDelaySeconds;
            }
        }

        void UpdateExits(float dt)
        {
            for(int i=leaving.Count-1;i>=0;i--)
            {
                var guest=leaving[i];
                // At closing the queue yields to the last driver before returning
                // through the same narrow doorway in the driver's wake.
                if(!guest.rig && guest.actor.transform.position==Desk && !ThresholdClear(guest.actor)) continue;
                if (guest.rise<1)
                {
                    guest.rise=Mathf.Min(1,guest.rise+dt/.81f);
                    guest.actor.Stand(guest.rig,guest.path.Peek(),guest.rise);
                    continue;
                }
                if (!Follow(guest.actor.transform,guest.path,dt)) continue;
                Destroy(guest.actor.gameObject);
                leaving.RemoveAt(i);
            }
        }

        // An active route was planned before the manager unpacked the next station.
        // Reserve its remaining 25 cm steps, including the reverse trip after a session.
        internal bool UsesFootprint(Station spot)
        {
            bool Within(Vector3 p) => Mathf.Abs(p.x-spot.x*.25f) < spot.HalfWidth*.25f+.23f &&
                                      Mathf.Abs(p.z-spot.z*.25f) < spot.HalfDepth*.25f+.23f;
            bool Crosses(Vector3 p,Queue<Vector3> path)
            {
                if (Within(p)) return true;
                foreach (var step in path)
                    if (Within(step)) return true;
                return false;
            }

            if(attendant && servicePath!=null && (Crosses(attendant.transform.position,servicePath) ||
                (returnPath!=null && Crosses(attendant.transform.position,returnPath)))) return true;
            foreach (var pair in routes)
                if (Crosses(customers[pair.Key].position,pair.Value)) return true;
            foreach (var exit in leaving)
                if (Crosses(exit.actor.transform.position,exit.path)) return true;
            return false;
        }

        internal const float WalkSpeed=1.48f;

        // Preserve the exact, collision-checked path. Look ahead around a turn but spend
        // any time left at a waypoint on the next leg instead of pausing at every tile.
        static bool Follow(Transform actor,Queue<Vector3> path,float dt,bool entering=false)
        {
            float travelled=0;
            while(path.Count>0 && dt>0)
            {
                var direction=path.Peek()-actor.position;
                float gap=direction.magnitude;
                if(gap<.0001f) { path.Dequeue(); continue; }
                var heading=direction/gap;
                if(gap<.22f && path.Count>1)
                {
                    var iter=path.GetEnumerator();
                    iter.MoveNext();
                    var corner=iter.Current;
                    iter.MoveNext();
                    var onward=(iter.Current-corner).normalized;
                    heading=Vector3.Slerp(heading,onward,.5f*(1-gap/.22f));
                }
                float speed=WalkSpeed*Mathf.Lerp(.18f,1,Mathf.Clamp01(Vector3.Dot(actor.forward,heading)));
                float interval=Mathf.Min(dt,1f/30f);
                float advance=Mathf.Min(gap,speed*interval);
                float elapsed=advance/speed;
                actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(heading),elapsed*415);
                actor.position=Vector3.MoveTowards(actor.position,path.Peek(),advance);
                travelled+=advance;
                dt-=elapsed;
                if(advance>=gap) path.Dequeue();
            }
            if(travelled>0)
            {
                float glance=0;
                if(entering)
                {
                    // Find the doorway before turning off the pavement, then look
                    // across to reception as the shoulders clear the moving pane.
                    var p=actor.position;
                    float through=Mathf.SmoothStep(0,1,(p.z-Vestibule.z)/(Entry.z-Vestibule.z));
                    var aim=Vector3.Lerp(Entry,Desk,through)-p;
                    glance=Vector3.Dot(actor.right,Vector3.ClampMagnitude(aim/.72f,1));
                }
                actor.GetComponent<DriverPose>().Stride(travelled,glance);
            }
            return path.Count==0;
        }

        void Sit(int index,bool restored=false)
        {
            routes.Remove(index);
            state.Seat(index);
            if(state.CoffeeInstalled)
                room.PlaceDrink(index,state.visits.Exists(v=>v.station==index && v.coffeePaid>0));
            customers[index].GetComponent<DriverPose>().Board(room.Mount(index),restored);
        }

        // Shortest walk on the same 25 cm grid used by the placement tool.
        bool Route(int index,out Queue<Vector3> path,bool service=false)
        {
            path = new Queue<Vector3>();
            Station target = state.stations[index];
            int eastEdge=state.Expanded ? 31 : 15;
            var start = new Vector2Int(-4,service?4:-7);
            var open = new Queue<Vector2Int>();
            var prev = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            open.Enqueue(start);
            var steps = new [] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
            Vector2Int? alternate=null;
            while (open.Count > 0)
            {
                var p = open.Dequeue();
                int dx = Mathf.Abs(p.x-target.x)-target.HalfWidth;
                int dz = Mathf.Abs(p.y-target.z)-target.HalfDepth;
                // A technician needs a clear side approach next to the steering wheel.
                bool reach=(dx==1 && dz<=0) || (dz==1 && dx<=0);
                if(service && reach)
                {
                    var local=room.Mount(index).InverseTransformPoint(new Vector3(p.x*.25f,0,p.y*.25f));
                    reach=Mathf.Abs(Mathf.Abs(local.x)-.75f)<.01f && local.z>=-.01f && local.z<=.51f;
                    if(reach && Mathf.Abs(local.z-.25f)>.01f)
                    {
                        alternate??=p;
                        reach=false;
                    }
                }
                if(reach) { alternate=p; break; }
                foreach (var step in steps)
                {
                    var q = p + step;
                    if (q.x < -4 || q.x > eastEdge || q.y < -7 || q.y > 9 || prev.ContainsKey(q)) continue;
                    var site = state.worksite;
                    if (state.Building && Mathf.Abs(q.x-site.x) <= site.HalfWidth &&
                        Mathf.Abs(q.y-site.z) <= site.HalfDepth) continue;
                    if (state.stations.Exists(s => Mathf.Abs(q.x-s.x) <= s.HalfWidth &&
                        Mathf.Abs(q.y-s.z) <= s.HalfDepth)) continue;
                    prev[q]=p;
                    open.Enqueue(q);
                }
            }
            if(!alternate.HasValue) return false;
            var reverse = new Stack<Vector3>();
            for(var p=alternate.Value;p!=start;p=prev[p]) reverse.Push(new Vector3(p.x*.25f,0,p.y*.25f));
            if(service) path.Enqueue(WorkshopDoor);
            path.Enqueue(service ? new Vector3(-1,0,1) : Aisle);
            while(reverse.Count>0) path.Enqueue(reverse.Pop());
            return true;
        }
    }
}
