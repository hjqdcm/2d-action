using UnityEngine;
using static UnityEngine.Mathf;
using static SlashDemo.MountainApeGeometry;

namespace SlashDemo
{
    public sealed class ApeAnimation : WildernessModel
    {
        ApeCombat combat;
        float draw, contact, follow, crouch, jump, land;
        protected override float Stride=>.96f;
        protected override Vector2 LockedAim
        {
            get
            {
                if(!combat) combat=GetComponent<ApeCombat>();
                return combat?combat.LockedAim:default;
            }
        }

        public void SetAttackPose(ApeCombat.State state,float progress,bool poundRecovery=false)
        {
            draw=contact=follow=crouch=jump=land=0;
            float t=SmoothStep(0,1,progress);
            switch(state)
            {
                case ApeCombat.State.PalmWindup: draw=t; break;
                case ApeCombat.State.PalmSwing:
                    draw=1-SmoothStep(0,1,progress*2);
                    follow=SmoothStep(0,1,progress*2-1);
                    contact=1-draw-follow;
                    break;
                case ApeCombat.State.PoundWindup: crouch=t; break;
                case ApeCombat.State.PoundAir:
                    crouch=1-SmoothStep(0,1,progress*2);
                    land=SmoothStep(0,1,InverseLerp(.63f,1,progress));
                    jump=1-crouch-land;
                    break;
                case ApeCombat.State.Recovery:
                    if(poundRecovery) land=1-t; else follow=1-t;
                    break;
            }
        }

        public Vector3 FootPosition(int i)
        {
            Limb(i,out _,out _,out var end);
            return LocalPoint(3+2*i,end);
        }
        public Vector3 FistPosition(int i)=>FootPosition(i+2);

        protected override void Pose()
        {
            float beat=Phase*2*PI;
            float twist=26*draw-9*contact-32*follow;
            float dip=crouch+land;
            var pivot=Hip+Vector3.up*(7*Sin(Clock*3)+15*Blend*Sin(2*beat)-92*dip-145*Death);
            var lean=Quaternion.Euler(15*dip-17*jump+7*contact,twist+7*Blend*Cos(beat),3*Blend*Sin(beat)+47*Death);
            Vector3 Move(Vector3 p)=>pivot+lean*(p-Hip);
            Place(0,Hip,pivot,lean);
            Place(1,Neck,Move(Neck),lean*Quaternion.Euler(-8-7*dip+14*jump+3*Sin(Clock*2),-twist*.65f,0));
            for(int i=0;i<4;i++)
            {
                Limb(i,out var start,out var bend,out var end);
                int s=i%2==0?1:-1;
                var step=Step(s==1?0:.5f);
                if(i<2)
                {
                    LegPose(i,start,bend,end,Move(start),end+new Vector3(0,step.y+135*jump,step.x-117*jump));
                    continue;
                }
                float turn=step.x*.092f-149*jump-18*dip;
                float yaw=s*9*jump;
                if(i==2)
                {
                    turn+=13*draw-74*contact-43*follow;
                    yaw+=32*draw-24*contact-43*follow;
                }
                else turn+=-24*draw+19*contact+12*follow;
                var arm=Quaternion.Euler(turn,yaw,s*(14*draw+17*jump));
                var elbow=arm*Quaternion.Euler(-15*jump-12*draw+12*dip,0,0);
                Place(2+2*i,start,Move(start),arm);
                Place(3+2*i,bend,Move(start)+arm*(bend-start),elbow);
            }
            var swish=Quaternion.Euler(4*Sin(Clock*2)+7*Blend*Sin(beat)+8*dip,-15+12*Sin(Clock*1.7f)-twist*.45f,0);
            var wave=swish*Quaternion.Euler(8*Sin(Clock*2-.7f),8*Cos(Clock*2),6*Sin(Clock));
            var curl=wave*Quaternion.Euler(12*Sin(Clock*2-1.4f),9*Sin(Clock*1.7f),0);
            var bendPoint=Move(Tail)+swish*(Bend-Tail);
            Place(10,Tail,Move(Tail),swish);
            Place(11,Bend,bendPoint,wave);
            Place(12,Curl,bendPoint+wave*(Curl-Bend),curl);
        }
    }
}
