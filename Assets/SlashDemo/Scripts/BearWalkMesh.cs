using UnityEngine;
using static UnityEngine.Mathf;
using static SlashDemo.RockBearGeometry;

namespace SlashDemo
{
    public sealed class BearWalkMesh : WildernessModel
    {
        BearCombat combat;
        float raise, swing=-1, brace;
        Vector2 direction;
        protected override float Stride=>1.05f;
        protected override bool IsRunning=>combat && combat.Current==BearCombat.State.Charging;
        protected override Vector2 LockedAim
        {
            get
            {
                if(!combat) combat=GetComponent<BearCombat>();
                return combat?combat.LockedAim:direction;
            }
        }

        public void SetSkillPose(float lift,float swipe,float load,Vector2 aim)
        { raise=lift; swing=swipe; brace=load; direction=aim; }

        public Vector3 PawPosition(int i)
        {
            Leg(i,out _,out _,out var foot);
            return LocalPoint(3+2*i,foot);
        }
        protected override void Pose()
        {
            float beat=Phase*2*PI;
            float breath=7*Sin(Clock*2.7f);
            float cut=swing<0?0:Sin(PI*swing);
            float wind=raise*(swing<0?1:1-SmoothStep(0,1,swing*2));
            var pivot=Spine+Vector3.up*(breath+13*Blend*Sin(beat*2)-brace*49-140*Death);
            var lean=Quaternion.Euler(10*brace-6*wind+6*cut,13*wind-17*cut,3*Blend*Cos(beat)+37*Death);
            Vector3 Move(Vector3 p)=>pivot+lean*(p-Spine);
            Place(0,Spine,pivot,lean);
            Place(1,Neck,Move(Neck),lean*Quaternion.Euler(2*Sin(Clock*2.7f+.43f)-7*brace,9*cut-8*wind,0));
            for(int i=0;i<4;i++)
            {
                Leg(i,out var hip,out var knee,out var paw);
                var stride=Step(i switch {0=>0,1=>.5f,2=>.75f,_=>.25f});
                var target=paw+new Vector3(0,stride.y,stride.x);
                if(i==2 && (wind>0 || cut>0))
                {
                    float yaw=44*wind+Lerp(40,-65,SmoothStep(0,1,swing))*cut;
                    var arc=Quaternion.Euler(-62*wind-57*cut,yaw,0);
                    target=Vector3.Lerp(target,Move(hip)+arc*(paw-hip),Clamp01(1.5f*(wind+cut)));
                }
                LegPose(i,hip,knee,paw,Move(hip),target);
            }
        }
    }
}
