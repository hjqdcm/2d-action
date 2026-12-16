using UnityEngine;
using static UnityEngine.Mathf;
using static SlashDemo.JadeSnakeGeometry;

namespace SlashDemo
{
    public sealed class SnakeAnimation : WildernessModel
    {
        SnakeCombat combat;
        float coil,reach;
        Vector2 direction;
        protected override float Stride=>1.6f;
        protected override Vector2 LockedAim
        {
            get
            {
                if(!combat) combat=GetComponent<SnakeCombat>();
                return combat?combat.LockedAim:direction;
            }
        }
        public Vector3 MouthPosition=>Root.TransformPoint(LocalPoint(0,Mouth));
        public Vector3 TailPosition=>LocalPoint(Keys.Length-1,Anchor(Keys.Length-1));

        public void SetAttackPose(float compression,float extension,Vector2 aim)
        { coil=Clamp01(compression); reach=Clamp01(extension); direction=aim; }

        protected override void Pose()
        {
            float beat=2*PI*Phase;
            float calm=1-Max(coil,reach);
            var headTurn=Quaternion.Euler(-9*coil+16*reach+2*Sin(Clock*3),calm*5*Sin(Clock*2),4*Cos(Clock*2));
            Vector3 head=default;
            for(int i=0;i<Keys.Length;i++)
            {
                var anchor=Anchor(i);
                float weight=1-SmoothStep(0,1,i*.25f);
                float tail=SmoothStep(0,1,InverseLerp(7,10,i));
                float slither=Sin(beat-i*1.37f)*Blend;
                float drift=Clock*1.85f-i*.28f;
                var offset=new Vector3(42*slither+calm*weight*31*Sin(Clock*2-i*.53f)+tail*28*Sin(drift),
                    weight*(10*Sin(Clock*2.7f)-92*coil-185*reach-560*Death)+tail*23*Cos(drift),
                    weight*(365*reach-125*coil)+21*Blend*Cos(beat-i*1.37f));
                var turn=i==0?headTurn:Quaternion.Euler(weight*(reach*12-6*coil),slither*5+tail*6*Sin(drift),0);
                if(i==0) head=anchor+offset;
                Place(i,anchor,anchor+offset,turn);
            }
            var jaw=headTurn*Quaternion.Euler(-2+13*coil+26*reach,0,0);
            Place(Keys.Length,Hinge,head+headTurn*(Hinge-Neck),jaw);
            var tongue=headTurn*Quaternion.Euler(5*Sin(Clock*13)+19*reach,8*Sin(Clock*9),0);
            Place(Keys.Length+1,Mouth,head+headTurn*(Mouth-Neck),tongue);
            var gum=new Vector3(0,752,313);
            var fangs=headTurn*Quaternion.Euler(78*(1-Clamp01(.52f*coil+reach)),0,0);
            Place(Keys.Length+2,gum,head+headTurn*(gum-Neck),fangs);
        }
    }
}
