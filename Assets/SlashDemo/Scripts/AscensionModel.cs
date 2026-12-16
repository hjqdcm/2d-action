using UnityEngine;
using static UnityEngine.Mathf;
using Joint = SlashDemo.CultivatorGeometry.Joint;
using Path = SlashDemo.AscensionCultivator.Path;

namespace SlashDemo
{
    public sealed class AscensionModel : CultivatorRig
    {
        readonly Path path;
        bool Body => path==Path.Body;
        bool Sword => path==Path.Sword;
        bool Spell => path==Path.Spell;
        bool Seal => path==Path.Talisman;

        public AscensionModel(Transform owner, ObliqueView view, Path path, Texture2D texture)
            : base(owner,view,new AscensionGeometry(path).Build,texture,path+" cultivator 360",
                AscensionCultivator.Height/2.25f,"Hair","RightHand")
        {
            this.path=path;
            Reset();
        }
        public void Reset()
        {
            ResetMotion();
            Pose(-1,0,0);
        }
        public void Advance(float dt,Vector2 travel,Vector2 facing,bool rush=false)
        {
            Face(facing);
            AdvanceMotion(dt,travel,!rush);
        }

        // hold blends from locomotion into the gesture. release moves from anticipation to contact.
        public void Pose(int skill,float hold,float release,int wave=0,bool rush=false,bool slash=false)
        {
            Orient();
            float step=Cos(gait)*stride;
            float breath=Sin(time*2.8f);
            float yaw=0, pitch=0, dip=0, lift=0;
            float side=Body?189:Sword?135:Spell?128:145;
            float shoulderY=Body?336:329;
            Vector3 right, left;
            Quaternion r=Quaternion.identity,l=Quaternion.identity;
            if(Body)
            {
                right=new(249,778,83-step*100);
                left=new(-208,1168,249+step*36);
                r=Quaternion.Euler(-9,0,9);
                l=Quaternion.Euler(-20,0,-13);
                switch(skill)
                {
                    case 0:
                        yaw=Lerp(34,-31,release);
                        pitch=Lerp(-6,16,release);
                        right=Vector3.Lerp(right,new(114,1112,148+release*418),hold);
                        left=Vector3.Lerp(left,new(-204,1089,270-100*release),hold);
                        break;
                    case 1:
                        lift=hold*(1-release);
                        dip=99*release;
                        pitch=18*release;
                        right=Vector3.Lerp(right,Vector3.Lerp(new(233,1270,201),new Vector3(278,827,193),release),hold);
                        left=Vector3.Lerp(left,new(-237,1150-372*release,189),hold);
                        break;
                    case 2:
                        dip=release*143;
                        pitch=18*release;
                        float wide=wave==0?189:346;
                        right=Vector3.Lerp(right,new(wide,1495-783*release,205+137*release),hold);
                        left=Vector3.Lerp(left,new(-wide,1495-783*release,205+137*release),hold);
                        break;
                    case 3:
                        dip=86; pitch=10;
                        right=Vector3.Lerp(right,new(-49+release*302,1146,252+161*release),hold);
                        left=Vector3.Lerp(left,new(41-release*294,1196,295+118*release),hold);
                        break;
                }
            }
            else if(Sword)
            {
                right=new(244,759,87-84*step);
                left=new(-220,760,36+100*step);
                r=Quaternion.FromToRotation(Vector3.down,new Vector3(.49f,-.8f,.38f));
                Vector3 target=right;
                Quaternion blade=r;
                if(skill==0 || slash)
                {
                    float a=Lerp(84,-55,release);
                    yaw=.61f*a; dip=66; pitch=10;
                    target=Quaternion.Euler(0,a*.75f,0)*new Vector3(85,1031,372);
                    blade=Quaternion.Euler(0,a,0)*Quaternion.Euler(-90,0,0);
                }
                else if(skill==2)
                {
                    target=Vector3.Lerp(new(133,1286,263),new Vector3(27,1073,424),release);
                    yaw=Lerp(22,-19,release); pitch=9*release;
                    blade=Quaternion.Euler(Lerp(-165,-82,release),0,0)*Quaternion.Euler(0,81,0);
                }
                else if(skill>=0)
                {
                    float reach=rush?520:467;
                    pitch=release*(skill==3?25:14);
                    dip=release*85; yaw=Lerp(35,-21,release);
                    target=Vector3.Lerp(new(261,957,110),new Vector3(61,1047,reach),release);
                    blade=Quaternion.Euler(-90-9*(1-release),0,0)*Quaternion.Euler(0,72,0);
                }
                right=Vector3.Lerp(right,target,hold);
                left=Vector3.Lerp(left,new(-203,1031,248-399*release),hold);
                r=Quaternion.Slerp(r,blade,hold);
            }
            else if(Spell)
            {
                right=new(11,1141,229);
                left=new(-265,1029,218);
                float reach=skill==1?484:396;
                right=Vector3.Lerp(right,new(137-114*release,skill==2?1345-176*release:1192-97*release,
                    Lerp(204,reach,release)),hold);
                left=Vector3.Lerp(left,new(-236+release*83,skill==3?1097+release*73:1205-157*release,
                    213+183*release),hold);
                yaw=Lerp(18,-17,release);
                pitch=release*10-4;
                r=Quaternion.Euler(0,0,Lerp(204,182,hold))*Quaternion.Euler(-release*hold*61,0,0);
                l=Quaternion.Euler(-12,13+hold*release*17,3+hold*11);
            }
            else
            {
                right=new(302,808,230-64*step);
                left=new(-228,1157,253);
                float brushArc=Sin(release*PI);
                right=Vector3.Lerp(right,new(225-(skill==1?361:207)*release,
                    (skill==2?1349:1190)-258*release+brushArc*79,208+179*brushArc),hold);
                left=Vector3.Lerp(left,new(-121-116*release,1107+(skill==3?75:151)*release,
                    181+202*release),hold);
                r=Quaternion.Euler(-19-70*release*hold,0,-24+64*brushArc*hold);
                l=Quaternion.Euler(-7,13,-11+hold*22);
                yaw=Lerp(23,-23,release); pitch=11*release;
            }

            dip=hold*dip+37*Abs(step);
            Vector3 hip=new(step*11,Height-690-dip,0);
            Place(Joint.Hips,hip+Vector3.up*690,Quaternion.identity);
            Quaternion torso=Quaternion.Euler(pitch*hold+stride*7,step*6+yaw*hold,2*step);
            Vector3 origin=hip+Vector3.up*(107+4*breath)+torso*Vector3.up*583;
            Place(Joint.Chest,origin,torso);
            Quaternion head=Quaternion.Euler(-4+pitch*hold*.54f+breath,yaw*hold*.23f,step);
            Vector3 neck=origin+torso*new Vector3(0,-217,14);
            Place(Joint.Head,neck+head*Vector3.up*217,head);
            Quaternion hair=Quaternion.Euler(4+wind*16+(rush?32:0)+2*Sin(3*time),twist+step*12,Sin(2*time)*4);
            Vector3 tie=new(0,-52,-54);
            Place(Joint.Accessory,neck+head*(Vector3.up*217+tie)-hair*tie,hair);

            float swing=Min(284,stride*239+dip*1.4f+lift*208);
            Quaternion hem=Quaternion.Euler(wind*8,twist*.53f+step*5,step*3);
            Place(Joint.Hem,hip+hem*Vector3.up*690+new Vector3(0,swing*.24f,swing),hem);
            Bone(Joint.Hem).localScale=new Vector3(1+.0008f*swing,1,1);
            Quaternion tails=Quaternion.Euler(2+wind*16+Sin(time*2)+(rush?21:0),twist,step*5);
            Place(Joint.Mantle,hip+tails*Vector3.up*690,tails);
            for(int s=-1;s<=1;s+=2)
            {
                bool lead=s==1;
                float t=Repeat(gait/(2*PI)+(lead?0:.5f),1);
                float footLift=Max(0,-Sin(t*2*PI))*stride+(lead?lift*1.75f:0);
                float z=t<.5f?1-4*t:2*SmoothStep(0,1,t*2-1)-1;
                float stance=Body?155:Spell?104:124;
                var foot=new Vector3(s*(stance+dip*.18f),71+105*footLift,
                    226*z*stride+s*(47*hold+(rush?126:0))+(lead?lift*75:0));
                var start=hip+new Vector3(s*(Body?89:68),0,0);
                var knee=Hinge(start,foot,new Vector3(.21f*s,0,1),391,354);
                Segment(lead?Joint.RightThigh:Joint.LeftThigh,start,knee,391);
                Segment(lead?Joint.RightShin:Joint.LeftShin,knee,foot,354);
                Place(lead?Joint.RightFoot:Joint.LeftFoot,foot,Quaternion.Euler(11*footLift,11*s,0));

                var shoulder=origin+torso*new Vector3(s*side,-shoulderY,0);
                var palm=(lead?right:left)-Vector3.up*(36*Abs(step));
                var elbow=Hinge(shoulder,palm,new Vector3(.79f*s,-1,-.46f),222,243);
                Segment(lead?Joint.RightArm:Joint.LeftArm,shoulder,elbow,222);
                Segment(lead?Joint.RightForearm:Joint.LeftForearm,elbow,palm,243);
                Place(lead?Joint.RightHand:Joint.LeftHand,palm,lead?r:l);
                if(Seal || Spell)
                    Place(lead?Joint.RightCuff:Joint.LeftCuff,Vector3.Lerp(elbow,palm,.54f)-Vector3.forward*33,
                        Quaternion.Euler(wind*17+Sin(time*3)*2,0,s*(9+6*hold)));
            }
        }
    }
}
