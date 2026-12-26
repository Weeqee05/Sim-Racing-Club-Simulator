using UnityEngine;

namespace Club
{
    // Articulated meshes use the rig's local coordinates. All times are scaled game seconds.
    public sealed class DriverPose : MonoBehaviour
    {
        internal sealed class Side
        {
            internal Transform upper,lower,hand,thigh,shin,shoe,knuckles;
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
        }
        bool seatedOnLoad;
        Vector3 approach;
        Quaternion facing;
        static readonly Vector3 Toe = new Vector3(0,-.06f,.199f);
        internal Vector3 FootContact(int i) => limbs[i].shoe.TransformPoint(Toe);
        internal Vector3 Grip(int i) => wheel.TransformPoint(new Vector3(i==0?-.161f:.161f,0,0));
        internal static Vector3 Pedal(int i) => new Vector3(i==0?0:.15f,.423f,.66f);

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

        void Solve(int i,Vector3 palm,Quaternion glove,Vector3 ankle,Quaternion trainer,float grip=0)
        {
            int sign=i*2-1;
            var limb=limbs[i];
            var shoulder=spine.localPosition+spine.localRotation*new Vector3(.188f*sign,.466f,.025f);
            Curl(limb,sign,grip);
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

        internal void Stride(float distance)
        {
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
            Gaze(phase*stride/VisitorFlow.WalkSpeed,-2,4*swing,-shift);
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
            float turn=17*Mathf.Sin(seconds*1.69f)+6*Mathf.Sin(seconds*3.17f);
            wheel.localRotation=Quaternion.Euler(0,0,turn*sit);
            var pelvis=Vector3.Lerp(new Vector3(0,.946f,0),new Vector3(0,.506f,-.404f),sit);
            pelvis.z-=.133f*Mathf.Sin(sit*Mathf.PI);
            pelvis.y+=.007f*Mathf.Sin(seconds*2.73f);
            spine.SetLocalPositionAndRotation(pelvis,
                Quaternion.Euler(Mathf.Lerp(6,-9,sit)+12*Mathf.Sin(sit*Mathf.PI)+Mathf.Sin(seconds*2)*.6f,
                    -turn*.081f,turn*.055f));
            float apex=17*Mathf.Sin((seconds+.24f)*1.69f)+6*Mathf.Sin((seconds+.24f)*3.17f);
            Gaze(seconds,11+style+Mathf.Sin(seconds*1.34f),-turn*.24f,-turn*.084f,-apex*.21f);
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                var trainer=Quaternion.Euler(-42*sit,0,0);
                var ankle=Vector3.Lerp(new Vector3(.1f*sign,.085f,0),Pedal(i)-trainer*Toe,sit);
                var hand=Vector3.Lerp(new Vector3(sign*.243f,.81f,.081f),
                    wheel.localPosition+wheel.localRotation*new Vector3(sign*.161f,0,0),sit);
                Solve(i,hand,Quaternion.Slerp(Quaternion.Euler(80,0,0),wheel.localRotation,sit),ankle,trainer,sit);
            }
        }
    }
}
