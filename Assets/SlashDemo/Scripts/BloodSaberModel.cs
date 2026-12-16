using UnityEngine;
using static UnityEngine.Mathf;
using static SlashDemo.CultivatorGeometry;
using Joint = SlashDemo.CultivatorGeometry.Joint;

namespace SlashDemo
{
    public sealed class BloodSaberModel : CultivatorRig
    {
        public enum Action { Idle, Cut, Sweep, Plant, Cast, Frenzy, Dagger }
        public Vector3 Tip => Bone(Joint.RightHand).TransformPoint(BloodSaberGeometry.Point*Unit);
        internal Vector3 EdgePoint(float t) => Bone(Joint.RightHand).TransformPoint(BloodSaberGeometry.Edge(t));
        // A phase change can interrupt any attack, including a moving foot or a twisting cape.
        struct JointPose
        {
            public Vector3 position,scale;
            public Quaternion rotation;
        }
        readonly JointPose[] interrupted=new JointPose[(int)Joint.RightCuff];
        public void CaptureTransition()
        {
            for(int i=0;i<interrupted.Length;i++)
            {
                var joint=Bone((Joint)i);
                interrupted[i]=new JointPose{position=joint.localPosition,rotation=joint.localRotation,scale=joint.localScale};
            }
        }
        void BlendTransition(float t)
        {
            for(int i=0;i<interrupted.Length;i++)
            {
                var joint=Bone((Joint)i);
                var old=interrupted[i];
                joint.SetLocalPositionAndRotation(Vector3.Lerp(old.position,joint.localPosition,t),
                    Quaternion.Slerp(old.rotation,joint.localRotation,t));
                joint.localScale=Vector3.Lerp(old.scale,joint.localScale,t);
            }
        }
        public BloodSaberModel(Transform parent, ObliqueView view)
            : base(parent,view,new BloodSaberGeometry().Build,
                Resources.Load<Texture2D>("SlashDemo/Cultivators/BloodSaberCultivator-Front-v3"),
                "Blood Saber 360",1,"Pauldron","Saber") => Reset();

        public void Reset()
        {
            ResetMotion();
            Pose(Action.Idle);
        }
        public void Advance(float dt,Vector2 travel,bool chasing)
        {
            AdvanceMotion(dt,travel,chasing);
            if(chasing) Pose(Action.Idle);
        }
        public void SetFrenzy(bool active) => material.SetFloat("_Frenzy",active?1:0);
        void Leg(bool right,Vector3 hip,float stance,float spread)
        {
            int s=right?1:-1;
            // Lift only on the forward swing. During contact travel cancels the root motion.
            float cycle=Repeat(gait/(2*PI)+(right?0:.5f),1);
            float lift=Max(0,-Sin(cycle*2*PI))*stride;
            float z=cycle<.5f?1-4*cycle:2*SmoothStep(0,1,cycle*2-1)-1;
            // Move the feet into a staggered stance during the draw. Keep them planted
            // through contact and follow-through, independently of the moving pelvis.
            float plant=SmoothStep(0,1,InverseLerp(right?.14f:0,right?.92f:.54f,stance));
            float rise=4*plant*(1-plant);
            Vector3 ankle=new(s*(110+spread*plant*39),71+95*lift+spread*rise*(right?46:18),
                z*stride*(1.38f/(4*Unit))+s*plant*spread*(right?132:84));
            Vector3 start=hip+new Vector3(s*78,0,0);
            Vector3 knee=Hinge(start,ankle,new Vector3((.16f-.12f*plant)*s,0,1),391,354);
            Segment(right?Joint.RightThigh:Joint.LeftThigh,start,knee,394);
            Segment(right?Joint.RightShin:Joint.LeftShin,knee,ankle,354);
            Place(right?Joint.RightFoot:Joint.LeftFoot,ankle,Quaternion.Euler(12*lift+6*rise,9*s+plant*spread*(right?-6:-18),0));
        }
        // Let the shoulder glide under the cloth near full reach, before stretching the sleeve.
        static Vector3 Shoulder(Vector3 joint,Vector3 hand,float hold)
        {
            Vector3 delta=hand-joint;
            return joint+delta.normalized*(hold*Clamp(delta.magnitude-431,0,38));
        }
        void Arm(bool right,Vector3 shoulder,Vector3 palm,float extension)
        {
            float sign=right?1:-1;
            var pole=new Vector3(sign*.68f,-1,-.64f);
            var elbow=Hinge(shoulder,palm,pole,203,231);
            if(extension>0)
            {
                // Keep the elbows on the outside as the two hands pass across the torso.
                var line=palm-shoulder;
                float d=Max(1,line.magnitude);
                float along=Clamp((d*d+203*203-231*231)/(2*d),0,d*.5f);
                var outwards=Vector3.ProjectOnPlane(new Vector3(sign*1.12f,-1,-.36f),line).normalized;
                float radius=Sqrt(Max(0,203*203-along*along));
                // Round off the last part of the extension to avoid a straight-elbow snap.
                radius=Lerp(radius,39, SmoothStep(0,1,InverseLerp(400,431,d)));
                elbow=Vector3.Lerp(elbow,shoulder+line*(along/d)+outwards*radius,extension);
            }
            Segment(right?Joint.RightArm:Joint.LeftArm,shoulder,elbow,202);
            Segment(right?Joint.RightForearm:Joint.LeftForearm,elbow,palm,228);
        }

        // All attack inputs come from the encounter's existing windup and recovery clocks.
        // For sweeps the value is a world ground heading, for cuts it is an elevation.
        public void Pose(Action action,float hold=0,float value=0,float follow=0,bool transition=false)
        {
            Orient();
            float step=Cos(gait)*stride, breath=Sin(2.8f*time);
            float blend=transition?hold:1;
            if(transition) hold=1;
            float yaw=0,bend=0,pitch=0,roll=0,spread=1,lag=0,flare=0;
            Vector3 shift=default;
            Vector3 carry=new(240,741-37*Abs(step),76-step*90);
            Vector3 free=new(-234,724-37*Abs(step),43+step*122);
            // Saber local +X points to the spine. The glowing edge runs along -X.
            Vector3 grip=carry,left=free,axis=new(.38f,-.86f,.39f),spine=Vector3.right;
            Quaternion rest=Quaternion.FromToRotation(Vector3.down,axis.normalized);
            bool both=false;
            switch(action)
            {
                case Action.Sweep:
                {
                    axis=Root.InverseTransformDirection(DemoArt.Direction(value));
                    float side=axis.x;
                    float through=Clamp01(axis.z);
                    float travel=InverseLerp(.96f,-.96f,side);
                    // The shoulders lead the sweep; the cloak catches up after the turn.
                    yaw=Atan2(side,axis.z)*Rad2Deg*.56f-12*through;
                    roll=side*7-3*through;
                    bend=.42f+.34f*through+.17f*travel;
                    pitch=4+12*through+6*travel;
                    shift=new Vector3(49*side,0,-44+111*through+64*travel);
                    grip=new Vector3(12+314*side,1052-81*travel-42*through,165+306*through);
                    spine=Vector3.Cross(Vector3.up,axis);
                    flare=16*through+8*travel;
                    lag=27*through+18*travel;
                    both=true;
                    break;
                }
                case Action.Cut:
                {
                    float drive=InverseLerp(49,-37,value);
                    float rise=Sin(PI*hold);
                    float angle=value*Deg2Rad;
                    axis=new Vector3(0,Sin(angle),Cos(angle));
                    grip=new Vector3(17+68*rise,1145+axis.y*293,127+axis.z*245+96*drive);
                    yaw=Lerp(21,-17,drive);
                    bend=.14f+.72f*drive+.13f*follow;
                    pitch=Lerp(-9,23,drive)+4*follow;
                    roll=5-10*drive;
                    shift=new Vector3(21-36*drive,0,-47+150*drive);
                    lag=21*drive; flare=23*drive;
                    spine=Vector3.up; both=true;
                    break;
                }
                case Action.Cast:
                {
                    float angle=(Lerp(32,-46,SmoothStep(0,1,value))-11*follow)*Deg2Rad;
                    axis=new Vector3(0,Sin(angle),Cos(angle));
                    yaw=Lerp(29,-19,value); roll=5-8*value;
                    bend=.42f+.15f*value+.16f*follow;
                    pitch=-3+18*value-4*follow;
                    shift=new Vector3(35-60*value,0,-37+114*value-32*follow);
                    grip=new Vector3(133-128*value,Lerp(1120,958,value)-45*follow,222+281*value-34*follow);
                    lag=24*value; flare=18*value;
                    spine=Vector3.up; both=true;
                    break;
                }
                case Action.Plant:
                    axis=Vector3.down;
                    spine=Vector3.forward;
                    grip=new Vector3(8,Lerp(1240,-BloodSaberGeometry.Point.y,value),336+140*value);
                    bend=.16f+1.22f*value+.12f*follow;
                    pitch=-5+38*value+3*follow;
                    shift=new Vector3(0,0,-28+32*value);
                    spread=.94f; flare=16*value;
                    both=true;
                    break;
                case Action.Frenzy:
                    grip=new Vector3(273,1366,213);
                    axis=new Vector3(.39f,.87f,.31f);
                    left=new Vector3(-322,985,166);
                    yaw=-17; pitch=-12; roll=5; spread=.73f;
                    bend=.21f+.34f*(1-hold); flare=11;
                    shift=new Vector3(-31,0,-33);
                    break;
                case Action.Dagger:
                    left=new Vector3(-126+62*value,Lerp(1080,1110,value)-51*follow,Lerp(155,511,value)-57*follow);
                    grip=new Vector3(306,824,42-141*value);
                    axis=new Vector3(.51f,-.79f,-.32f);
                    yaw=Lerp(-19,26,value); pitch=2+14*value; roll=6*value;
                    bend=.33f+.17f*value; spread=.76f;
                    shift=new Vector3(-27*value,0,-30+106*value);
                    lag=-23*value; flare=14*value;
                    break;
            }
            bend*=hold;
            yaw*=hold; pitch*=hold; roll*=hold;
            float dip=37*Abs(step)+bend*144;
            Vector3 hip=new Vector3(13*step,Height-690-dip,0)+shift*hold;
            Quaternion turn=Quaternion.Euler(pitch+stride*6,yaw+step*7,roll+step*2);
            Vector3 chest=hip+Vector3.up*(4*breath+107);
            Vector3 origin=chest+turn*Vector3.up*583;
            Place(Joint.Chest,origin,turn);
            Quaternion pelvis=Quaternion.Euler(0,yaw*.42f,roll*.28f);
            Place(Joint.Hips,hip+pelvis*Vector3.up*690,pelvis);
            Quaternion nod=Quaternion.Euler(pitch*.55f-4+breath,step*2+yaw*.22f,roll*.38f);
            Vector3 neck=origin+turn*new Vector3(0,-215,14);
            Place(Joint.Head,neck+nod*Vector3.up*215,nod);
            Quaternion hem=Quaternion.Euler(6*wind,yaw*.32f+twist+step*6,2*Sin(time*3)+3*step);
            float stepOut=SmoothStep(0,1,InverseLerp(.14f,.92f,hold))*spread;
            float kneeClearance=Min(330,227*bend+244*stride+stepOut*Max(0,95-.65f*shift.z));
            if(action==Action.Plant) kneeClearance=Min(kneeClearance,288);
            Bone(Joint.Hem).localScale=new Vector3(1+kneeClearance*.0009f+.14f*stepOut,1,1);
            Place(Joint.Hem,hip+hem*Vector3.up*690+new Vector3(0,kneeClearance*.17f,kneeClearance),hem);
            Quaternion mantle=Quaternion.Euler(3+16*wind+2*Sin(3*time)+bend*6+flare*hold,
                twist+7*Sin(2*time)+yaw*.55f+lag*hold,step*7+roll*.6f);
            Place(Joint.Mantle,chest+mantle*Vector3.up*583,mantle);
            Leg(true,hip,hold,spread); Leg(false,hip,hold,spread);
            var right=origin+turn*new Vector3(173,-342,0);
            var support=origin+turn*new Vector3(-173,-342,0);
            grip=Vector3.Lerp(carry,grip,hold);
            Quaternion target=Quaternion.LookRotation(Vector3.Cross(axis,spine),-axis);
            Quaternion weapon=Quaternion.Slerp(rest,target,hold);
            Place(Joint.RightHand,grip,weapon);
            if(both) left=grip+weapon*Vector3.up*80;
            float join=both?SmoothStep(0,1,hold/.84f):hold;
            left=Vector3.Lerp(free,left,join);
            Place(Joint.LeftHand,left,both?Quaternion.Slerp(Quaternion.identity,weapon,join):Quaternion.identity);
            right=Shoulder(right,grip,hold);
            support=Shoulder(support,left,hold);
            Place(Joint.Accessory,support,turn*Quaternion.Euler(-9*hold,0,-8));
            Arm(true,right,grip,hold);
            Arm(false,support,left,hold);
            if(blend<1) BlendTransition(blend);
        }

    }
}
