using UnityEngine;

namespace Club
{
    // Articulated meshes use the rig's local coordinates. All times are scaled game seconds.
    public sealed class DriverPose : MonoBehaviour
    {
        internal sealed class Side
        {
            internal Transform upper,lower,hand,thigh,shin,shoe,knuckles;
            internal Transform pedal;
            internal bool clenched;
            internal readonly Finger[] fingers=new Finger[15];
        }

        internal readonly struct Finger
        {
            internal readonly Transform joint;
            internal readonly Vector3 origin,axis;
            internal readonly Quaternion basis;

            internal Finger(Transform joint,Vector3 origin,Vector3 axis,Quaternion basis)
            {
                this.joint=joint;
                this.origin=origin;
                this.axis=axis;
                this.basis=basis;
            }
        }

        static void Curl(Side arm,int sign,float grip)
        {
            // Finger joints are local to the palm. A closed grip follows it rigidly.
            if(grip==1 && arm.clenched) return;
            arm.clenched=grip==1;
            // Fit each phalanx to the rim and keep the thumb on the driver's side of the spoke.
            arm.knuckles.SetLocalPositionAndRotation(
                new Vector3(sign*.027f,0,.012f)*grip,Quaternion.Euler(0,0,sign*26*grip));
            for(int digit=0;digit<5;digit++)
            {
                var p=arm.fingers[digit*3].origin;
                for(int j=0;j<3;j++)
                {
                    var bone=arm.fingers[digit*3+j];
                    float bend=j==0?51:j==1?112:168;
                    var direction=Quaternion.Euler(0,-sign*bend,0)*Vector3.forward;
                    if(digit==0)
                        direction=new Vector3(-sign*(j==0?.45f:1),j==0?.95f:.24f,j==1?.26f:.52f);
                    var q=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(bone.axis,direction),grip);
                    bone.joint.SetLocalPositionAndRotation(p,q*bone.basis);
                    p+=q*bone.axis;
                }
            }
        }
        internal readonly Side[] limbs=new Side[2];
        internal Transform spine,head;
        internal Transform wheel;
        internal Transform[] eyes;
        internal SkinnedMeshRenderer face;
        internal GameObject headphones;
        internal Transform cloth;
        bool servicing;
        Quaternion serviceEntry;
        internal int style;
        float phase;
        void Gaze(float clock,float pitch,float yaw,float bank,float lookAhead=0)
        {
            float blink=Mathf.Repeat(clock+style*.83f,3.6f);
            float open=Mathf.Clamp01(Mathf.Abs(blink-2.23f)/.085f);
            // Pick up the next apex with the eyes first. Small instrument checks are
            // short, eased and offset by driver so neighbours never move in sync.
            float glance=Mathf.Repeat(clock+style*1.47f,5.9f);
            float check=Mathf.SmoothStep(0,1,Mathf.Clamp01((.24f-Mathf.Abs(glance-3.4f))/.095f));
            float scan=Mathf.Clamp(4*Mathf.Sin(clock*2.35f+style),-1,1);
            for(int i=0;i<eyes.Length;i++)
            {
                eyes[i].localScale=new Vector3(1,.09f+.91f*open,1);
                eyes[i].localRotation=Quaternion.Euler(3.1f+check*8,
                    lookAhead+scan*1.55f+(i==0?1:-1),0);
            }
            if(face) face.SetBlendShapeWeight(0,100*(1-open));
            head.localRotation=Quaternion.Euler(pitch+.86f*Mathf.Sin(clock*3.1f),
                yaw+2.8f*Mathf.Sin(clock*1.7f+style),bank);
        }
        Renderer monitor;
        MaterialPropertyBlock display;
        internal void StopReplay()
        {
            if (monitor) monitor.SetPropertyBlock(null);
            if (wheel) wheel.localRotation=Quaternion.identity;
            foreach(var side in limbs)
                if(side.pedal) side.pedal.localRotation=Quaternion.identity;
        }
        bool seatedOnLoad;
        Vector3 approach;
        Quaternion facing;
        static readonly Vector3 Toe = new Vector3(0,-.06f,.199f);
        internal Vector3 FootContact(int i) => limbs[i].shoe.TransformPoint(Toe);
        static Vector3 Rim(int i) => new Vector3(i==0?-.161f:.161f,0,0);
        internal Vector3 Grip(int i) => wheel.TransformPoint(Rim(i));
        internal static Vector3 Pedal(int i) => new Vector3(i==0?0:.15f,.423f,.66f);
        internal Vector3 PedalContact(int i)
        {
            var pivot=limbs[i].pedal;
            return pivot.TransformPoint(Pedal(i)-pivot.localPosition);
        }

        // Positive road offset on the replay is a right turn (clockwise at the rim).
        static float SteeringAngle(float t) => -21*Mathf.Sin(.74f*t)-5.86f*Mathf.Sin(1.92f*t);

        // Two-bone IK with explicit elbow/knee pole and a stable limit at full extension.
        static Vector3 Bend(Vector3 start,Vector3 end,float a,float b,Vector3 pole)
        {
            var axis=end-start;
            float d=Mathf.Max(.001f,axis.magnitude);
            axis/=d;
            float x=Mathf.Clamp((a*a-b*b+d*d)/(2*d),0,a);
            return start+axis*x+Vector3.ProjectOnPlane(pole,axis).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        }

        static void Bone(Transform part,Vector3 from,Vector3 to,float length)
        {
            part.localPosition=from;
            part.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
            part.localScale=new Vector3(1,(to-from).magnitude/length,1);
        }

        void Solve(int i,Vector3 palm,Quaternion glove,Vector3 ankle,Quaternion trainer,float grip=0,float? fingerCurl=null)
        {
            int sign=i*2-1;
            var limb=limbs[i];
            var shoulder=spine.localPosition+spine.localRotation*new Vector3(.188f*sign,.466f,.025f);
            Curl(limb,sign,fingerCurl??grip);
            var wrist=palm+glove*(limb.knuckles.localPosition+new Vector3(0,0,-.113f));
            var elbowPole=Vector3.Lerp(new Vector3(.17f*sign,-.44f,-1),new Vector3(.44f*sign,-1,-.45f),grip);
            var elbow=Bend(shoulder,wrist,.297f,.264f,elbowPole);
            Bone(limb.upper,elbow,shoulder,.299f);
            Bone(limb.lower,wrist,elbow,.265f);
            limb.hand.SetLocalPositionAndRotation(palm,glove);
            var hip=spine.localPosition+new Vector3(.1098f*sign,0,0);
            var knee=Bend(hip,ankle,.451f+.036f*grip,.43f+.035f*grip,new Vector3(.11f*sign,.5f,1));
            Bone(limb.thigh,knee,hip,.45f);
            Bone(limb.shin,ankle,knee,.425f);
            limb.shoe.SetLocalPositionAndRotation(ankle,trainer);
        }

        internal void Stride(float distance,float glance=0)
        {
            if(servicing) EndService();
            if(headphones.activeSelf) headphones.SetActive(false);
            // Advance the gait in metres. The supporting shoe moves back by exactly
            // the distance travelled. During swing, a cubic returns it to heel strike
            // with matching velocity on both sides of the hand-off.
            float stride=style==0?1.21f:style==1?1.29f:1.16f;
            const float support=.54f;
            phase+=distance/stride;
            float cycle=(phase-.02f)*Mathf.PI*2;
            float swing=Mathf.Cos(cycle);
            float shift=Mathf.Sin(cycle);
            spine.SetLocalPositionAndRotation(new Vector3(.019f*shift,.948f-.052f*swing*swing,0),
                Quaternion.Euler(3+style,-6*swing,1.6f*shift));
            Gaze(phase*stride/VisitorFlow.WalkSpeed,-2,4*swing+24*glance,-shift,7*glance);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float p=Mathf.Repeat(phase+(i==0?.5f:0),1);
                float flight=Mathf.Clamp01((p-support)/(1-support));
                float offset=stride*(support*.5f-p+Mathf.SmoothStep(0,1,flight));
                float lift=Mathf.Sin(Mathf.PI*flight);
                lift*=lift;
                float step=swing*side;
                float pitch=lift*(24-32*flight);
                Solve(i,new Vector3(.231f*side,.771f+.056f*step*step,.081f-.154f*step),
                    Quaternion.Euler(82+step*14,side*7,0),
                    new Vector3(.085f*side,.085f+.118f*lift,offset),Quaternion.Euler(pitch,0,0));
                Curl(limbs[i],side,.21f);
            }
        }

        void EndService()
        {
            servicing=false;
            if(cloth && cloth.gameObject.activeSelf) cloth.gameObject.SetActive(false);
        }

        internal void OnStandby(float seconds)
        {
            EndService();
            float sway=Mathf.Sin(seconds*1.04f);
            float breathe=Mathf.Sin(seconds*1.73f);
            spine.SetLocalPositionAndRotation(new Vector3(.011f*sway,.946f+.003f*breathe,0),
                Quaternion.Euler(3+.52f*breathe,2*sway,-.8f*sway));
            Gaze(seconds,1,7*Mathf.Sin(seconds*.63f),-sway);
            for(int i=0;i<2;i++)
            {
                int sign=2*i-1;
                Solve(i,new Vector3(.234f*sign+.009f*sway,.784f+.004f*breathe,.082f+.014f*sway*sign),
                    Quaternion.Euler(82,sign*7,0),new Vector3(.117f*sign,.085f,.034f*sign),
                    Quaternion.Euler(0,sign*9,0));
                Curl(limbs[i],sign,.23f);
            }
        }

        float arrivalBlend;
        internal void AtReception(float seconds,float acceptedSeconds)
        {
            // Ease out the last stride. A guest restored at the desk has no approach.
            float blend=phase==0?1:Mathf.SmoothStep(0,1,seconds/.36f);
            float move=blend>=1?1:Mathf.InverseLerp(arrivalBlend,1,blend);
            arrivalBlend=blend;
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,acceptedSeconds));
            // Acknowledge the quote once. The chin leads and the hand follows through.
            float nod=Ease(.08f,.40f)-Ease(.40f,.71f);
            float gesture=Ease(.07f,.46f)-Ease(.54f,1.04f);
            float relax=Ease(.48f,1.12f);
            float weight=Mathf.Sin(seconds*.92f+style*2);
            float breathe=Mathf.Sin(seconds*1.72f+style);
            float lean=4.5f+nod*2.5f-2*relax;
            var hips=new Vector3(.025f*weight,.944f+.003f*breathe-.006f*nod,0);
            var shoulders=Quaternion.Euler(lean+.5f*breathe,-5-4*gesture,-1.6f*weight);
            var previousHead=head.localRotation;
            spine.SetLocalPositionAndRotation(Vector3.Lerp(spine.localPosition,hips,move),
                Quaternion.Slerp(spine.localRotation,shoulders,move));
            // Staff stand slightly left of this guest, beyond the edge of the counter.
            Gaze(seconds,-3+13*nod,-12+5*relax,.8f*weight,-3);
            if(move<1) head.localRotation=Quaternion.Slerp(previousHead,head.localRotation,move);

            for(int i=0;i<2;i++)
            {
                int sign=2*i-1;
                var limb=limbs[i];
                float raise=i==1?gesture:0;
                var hand=new Vector3(.239f*sign+.021f*weight,.784f+.005f*breathe,
                    .096f+.014f*weight*sign-.018f*relax);
                // Keep the open hand over the visitor's side of the counter (edge at z=.50).
                var palm=Vector3.Lerp(hand,new Vector3(.186f,1.26f,.307f),raise);
                var glove=Quaternion.Slerp(Quaternion.Euler(80,sign*7,0),Quaternion.Euler(-22,-25,8),raise);
                var ankle=new Vector3(.118f*sign,.085f,.04f*sign);
                var shoe=Quaternion.Euler(0,sign*9,0);
                if(move<1)
                {
                    palm=Vector3.Lerp(limb.hand.localPosition,palm,move);
                    glove=Quaternion.Slerp(limb.hand.localRotation,glove,move);
                    ankle=Vector3.Lerp(limb.shoe.localPosition,ankle,move);
                    shoe=Quaternion.Slerp(limb.shoe.localRotation,shoe,move);
                }
                Solve(i,palm,glove,ankle,shoe,fingerCurl:.23f-.16f*raise);
            }
        }

        // The route owns the feet's world position. Turn in place, reach, make three
        // passes and release the surface before the return walk starts.
        internal void WipeRig(Transform mount,float progress)
        {
            if(!servicing)
            {
                serviceEntry=transform.rotation;
                servicing=true;
            }
            float t=Mathf.Clamp01(progress);
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            var site=mount.InverseTransformPoint(transform.position);
            int side=site.x>0?1:-1;
            // From the forward fallback cell the display blocks the reach to the wheel.
            // Wipe the exposed outer bezel there, keeping both shoulders outside the panel.
            bool bezel=site.z>.375f;
            var aim=new Vector3(0,site.y,bezel?.47f:.046f);
            var heading=mount.rotation*Quaternion.LookRotation(aim-site);
            transform.rotation=Quaternion.Slerp(serviceEntry,heading,Ease(0,.14f));
            float reach=Ease(.09f,.25f)*(1-Ease(.79f,.96f));
            float stroke=Mathf.InverseLerp(.25f,.79f,t);
            float wave=Mathf.Sin(stroke*Mathf.PI*6);
            float pressure=reach*(1-.05f*wave);
            float lean=bezel?.19f*pressure:pressure;
            spine.SetLocalPositionAndRotation(
                new Vector3(-side*.036f*reach,.942f-.081f*lean,-.061f*reach),
                Quaternion.Euler(4+34*lean,-side*10*reach,side*4*lean));
            Gaze(t*4,4+reach*((bezel?29:9)-4*wave),-side*9*reach,side*reach);

            var grip=new Vector3(side*.224f,.912f+.066f*wave,-.061f+.012f*Mathf.Sin(stroke*Mathf.PI*12));
            if(bezel)
            {
                bool curved=mount.Find("D1").gameObject.activeSelf;
                grip=new Vector3(side*(curved?.528f:.403f),1.21f+.112f*wave,curved?.374f:.498f);
            }
            var target=transform.InverseTransformPoint(mount.TransformPoint(grip));
            var press=Quaternion.Inverse(transform.rotation)*mount.rotation*
                Quaternion.LookRotation(Vector3.down,Vector3.back);
            for(int i=0;i<2;i++)
            {
                int sign=2*i-1;
                bool wiping=sign==-side;
                var rest=new Vector3(.235f*sign,.782f,.082f);
                var free=new Vector3(.237f*sign,.856f,.073f);
                var palm=Vector3.Lerp(rest,wiping?target:free,reach);
                if(wiping) palm.y+=.116f*Mathf.Sin(reach*Mathf.PI);
                var glove=Quaternion.Euler(82,sign*7,0);
                if(wiping) glove=Quaternion.Slerp(glove,press,reach);
                Solve(i,palm,glove,new Vector3(.128f*sign,.085f,wiping?.088f:-.092f),
                    Quaternion.Euler(0,sign*8,0));
                Curl(limbs[i],sign,wiping?.23f-.14f*reach:.28f);
                if(!wiping || !cloth) continue;
                bool show=reach>.001f;
                if(cloth.gameObject.activeSelf!=show) cloth.gameObject.SetActive(show);
                cloth.SetLocalPositionAndRotation(palm+glove*new Vector3(-sign*.031f,0,0),
                    glove*Quaternion.Euler(90,0,0));
                cloth.localScale=Vector3.one*Mathf.SmoothStep(0,1,reach*3);
            }
        }

        internal void Board(Transform mount,bool restored)
        {
            seatedOnLoad=restored;
            approach=restored ? mount.position : transform.position;
            facing=restored ? mount.rotation : transform.rotation;
            Drive(mount,0);
        }

        internal void Stand(Transform mount,Vector3 destination,float progress)
        {
            seatedOnLoad=false;
            approach=destination;
            facing=Quaternion.LookRotation(destination-mount.position);
            Drive(mount,.72f*(1-progress));
            StopReplay();
        }

        internal void Drive(Transform mount,float seconds)
        {
            if (!wheel || wheel.parent!=mount)
            {
                wheel=mount.Find("Steering");
                var kit=mount.Find("D1");
                if(!kit.gameObject.activeSelf) kit=mount.Find("S1");
                limbs[0].pedal=kit.Find("Brake");
                limbs[1].pedal=kit.Find("Throttle");
                monitor=ClubRoom.Monitor(mount);
                display ??= new MaterialPropertyBlock();
            }
            display.SetFloat("_Travel",seconds);
            monitor.SetPropertyBlock(display);
            float sit=seatedOnLoad ? 1 : Mathf.SmoothStep(0,1,seconds/.72f);
            if(headphones.activeSelf!=(sit>.83f)) headphones.SetActive(sit>.83f);
            float enter=Mathf.SmoothStep(0,1,seconds/.52f);
            transform.SetPositionAndRotation(Vector3.Lerp(approach,mount.position,enter),
                Quaternion.Slerp(facing,mount.rotation,enter));
            // Use the same clock, bends and braking ramp as ClubPass.shader. The
            // throttle comes back in only after the brake releases at the apex.
            float effort=seatedOnLoad ? 1 : Mathf.SmoothStep(0,1,(seconds-.72f)/.3f);
            float decel=Mathf.Sin(1.48f*seconds);
            float brake=Mathf.SmoothStep(0,1,(decel-.46f)/.48f)*effort;
            float gas=Mathf.SmoothStep(0,1,-decel*1.25f)*effort;
            float turn=SteeringAngle(seconds)*effort;
            var steering=Quaternion.Euler(0,0,turn);
            wheel.localRotation=steering;
            var hub=wheel.localPosition;
            var pelvis=Vector3.Lerp(new Vector3(0,.946f,0),new Vector3(0,.506f,-.404f),sit);
            pelvis.z-=.133f*Mathf.Sin(sit*Mathf.PI);
            pelvis.y+=.007f*Mathf.Sin(seconds*2.73f);
            spine.SetLocalPositionAndRotation(pelvis,
                Quaternion.Euler(Mathf.Lerp(6,-9,sit)+12*Mathf.Sin(sit*Mathf.PI)+Mathf.Sin(seconds*2)*.6f+2*brake,
                    -turn*.081f,turn*.055f));
            float apex=SteeringAngle(seconds+.24f);
            Gaze(seconds,11+style+Mathf.Sin(seconds*1.34f),-turn*.24f,-turn*.084f,-apex*.21f);
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                float travel=i==0?6*brake:13*gas;
                var pivot=limbs[i].pedal;
                var axle=pivot.localPosition;
                var press=Quaternion.Euler(travel,0,0);
                pivot.localRotation=press;
                var contact=axle+press*(Pedal(i)-axle);
                // Counter-pitch the shoe as the pedal rises to keep the heel low.
                var trainer=Quaternion.Euler(-42*sit-.26f*travel,0,0);
                var ankle=Vector3.Lerp(new Vector3(.1f*sign,.085f,0),contact-trainer*Toe,sit);
                var hand=Vector3.Lerp(new Vector3(sign*.243f,.81f,.081f),hub+steering*Rim(i),sit);
                Solve(i,hand,Quaternion.Slerp(Quaternion.Euler(80,0,0),steering,sit),ankle,trainer,sit);
            }
        }
    }
}
