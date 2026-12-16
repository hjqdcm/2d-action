using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    internal sealed class BloodSaberGeometry : CultivatorGeometry
    {
        internal static readonly Vector3 Point = new Vector3(102,-605,0);
        void Face()
        {
            joint=Joint.Head;
            // Nose bridge, brow ridge, cheekbones and tapered jaw share continuous UVs.
            Row[] skull={new(59,8,12,-16),new(80,50,55,-13),new(109,61,67,-6),
                new(130,59,67),new(149,56,67,1),new(157,54,67),new(165,53,64),
                new(174,52,66),new(186,49,64,2),new(192,48,62,3),new(198,47,60,4),
                new(208,45,57,6),new(220,39,50,10),new(232,27,32,28),new(242,16,17,43),new(247,2,3,46)};
            Grid(52,skull.Length-1,(u,v)=>{
                var r=skull[RoundToInt(v*(skull.Length-1))];
                float a=(u-.5f)*2*PI, x=Sin(a)*r.w, f=Cos(a);
                float nose=Exp(-Sq(x/10))*(17*Exp(-Sq((r.y-187)/10))+10*Exp(-Sq((r.y-174)/19)));
                float cheek=Exp(-Sq((Abs(x)-29)/14))*(5*Exp(-Sq((r.y-175)/8))+5*Exp(-Sq((r.y-154)/6)));
                var p=P(x,r.y,r.z+r.r*f+(nose+cheek+7*Sq(Sin(a)))*Max(0,f));
                float back=SmoothStep(0,1,InverseLerp(.17f,-.32f,f));
                Vertex(p,UV(512-x, Lerp(r.y,91+12*Sin(a*4)+.14f*(r.y-150),back)),paint);
            });
            for(int side=-1;side<=1;side+=2)
            {
                Oval(P(55*side,166,-3),new(10,21,14),paint,0,14,9,p=>UV(512-p.x,-p.y));
                Sweep(hair,0,t=>5*(1-t)+.5f,P(46*side,110,40),P(50*side,131,36),P(52*side,152,30),
                    P(48*side,184,26),P(40*side,208,31),P(22*side,229,47),P(8*side,235,55));
                Sweep(hair,0,t=>3*(1-t)+.4f,P(39*side,118,54),P(44*side,133,52),P(40*side,142,56),P(42*side,154,54));
            }
            // Swept hairline dips at the centre of the forehead and extends down the nape.
            Grid(48,14,(u,v)=>{
                float a=u*2*PI, f=Cos(a), b=v*(1.58f-.22f*f+.72f*Max(0,-f));
                float r=Sin(b)*(1+.025f*Sin(21*a+v*2));
                float y=129-70*Cos(b)+13*Pow(Max(0,f),25)*v;
                var p=P(65*r*Sin(a),y,-8+82*r*f);
                Vertex(p,UV(512-49*Sin(a*2.5f),69+(37+11*Pow(Max(0,f),20))*v),paint,.07f);
            });
            Oval(P(0,54,-47),new(35,27,36),paint,.07f,24,14,p=>UV(512-p.x*.82f,Clamp(-p.y,36,61)));
            Band(62,30,30,4,cord,-47);
            Band(66,31,31,1.8f,gold,-47);
        }

        void Body()
        {
            joint=Joint.Chest;
            Profile(32,(p,a)=>UV(506-p.x*.48f,Clamp(-p.y,247,284)),0,
                new(162,40,41),new(235,53,53),new(264,75,68),new(324,96,80));
            Profile(40,(p,a)=>Portrait(p),0,
                new(218,55,55,-9),new(235,103,77,-10),new(264,161,96),
                new(293,184,103),new(346,177,115),new(395,159,112),new(466,136,98),
                new(506,128,94),new(538,117,89),new(606,115,83),new(633,116,81));
            for(int side=-1;side<=1;side+=2)
            {
                Grid(8,20,(u,t)=>{
                    float x=side*(72- (side<0?43:139)*t + (u-.5f)*43);
                    float y=224+t*(side<0?129:292);
                    float r=Min(1,t*3.1f);
                    float z=Lerp(24,120,r)-Max(0,y-373)*.13f-27*Sq(x/113)+7*Sin(u*PI);
                    var p=P(x,y,z);
                    Vertex(p,Portrait(p),paint);
                });
                float pin=side>0?74:-87;
                Oval(P(pin,343,118),new(24,22,16),paint,.75f,18,10,p=>Portrait(p));
                Cord(cord,0,4,P(pin,356,121),P(pin+3,386,125),P(pin+5,409,124));
                Oval(P(pin+5,407,126),new(7,8,7),gold,.8f);
                for(int i=-2;i<=2;i++)
                    Sweep(cord,0,t=>3+t,P(pin+5,411,126),P(pin+5+i*3,441,124),P(pin+6+i*5,465-Abs(i)*3,131));
            }
            for(int i=-1;i<=1;i+=2)
                Cord(cord,0,6,P(-88,342+i*4,121),P(-30,347+i*4,132),P(29,349+i*4,132),P(75,344+i*4,121));
            joint=Joint.Hips;
            Profile(40,(p,a)=>Portrait(p),.38f,new(511,120,95),new(524,128,101),new(563,121,101),
                new(587,124,101),new(622,134,104),new(641,133,104));
            Band(547,122,101,3,darkGold);
            Band(590,124,102,3,gold);
            Band(612,130,105,8,cord);
            Band(629,133,106,6,cord);
            Oval(P(0,578,105),new(57,39,24),paint,.75f,24,12,Portrait);
            for(int s=-1;s<=1;s+=2)
                Oval(P(s*19,576,127),new(4,2,3),gold,.6f);
        }

        void Robe()
        {
            joint=Joint.Hips;
            // Carry the front panels over bent knees while the waistband stays with the hips.
            static float Drape(float t,float a) =>
                SmoothStep(0,1,t/.74f)*SmoothStep(0,1,InverseLerp(-.45f,.47f,Cos(a)));
            for(int i=0;i<14;i++)
            {
                int panel=i;
                Grid(9,18,(u,t)=>{
                    float a=(panel-.55f+u*1.11f)*2*PI/14;
                    float hem=1077+56*Cos(a*4)+135*Pow(Max(0,Cos(a)),41)+14*Sin(53*u+panel)+8*Sin(21*u);
                    float y=Lerp(618,hem,t);
                    float pleat=6*Sin(u*PI)+3*Sin(3*PI*u+t*2);
                    float w=137+.195f*(y-618)+pleat;
                    float d=112+.15f*(y-618)+pleat;
                    var p=P(w*Sin(a),y,d*Cos(a)-25*t*t);
                    // Side and rear panels use the uninterrupted brocade beside the central sash.
                    bool front=panel==0 || panel==1 || panel==13;
                    float px=front?512-p.x*.89f:424+14*Cos(PI*u);
                    float py=front?Min(1050,y):Lerp(782,1020,t);
                    if(panel==0 && y>1050)
                    {
                        px=512-p.x*.52f;
                        py=1050-(y-1050)*.67f;
                    }
                    Vertex(p,UV(px,py),front?paint:paint*(.52f+.44f*Sin(PI*u)),0,Drape(t,a),Joint.Hem);
                });
            }
            // Overlapping lamellae on the left hip, with raised brass rims and studs.
            for(int i=0;i<6;i++)
            {
                float top=635+i*56;
                Grid(20,8,(u,t)=>{
                    float a=-.26f-1.26f*u;
                    float y=top+76*t-13*u;
                    float flare=(y-620)*.21f+17+15*t;
                    float w=134+flare, d=113+flare*.80f;
                    Vector3 p=P(w*Sin(a),y,d*Cos(a));
                    bool edge=t>.99f || u==0;
                    Vertex(p,UV(571+u*84+9*i,663+56*i+t*44),edge?new Color(3,2,1):paint,.62f,Drape((y-620)/440,a),Joint.Hem);
                });
            }
        }

        void Cape()
        {
            joint=Joint.Chest;
            // Long ragged tails sit beneath successively shorter folds and a draped hood.
            for(int layer=0;layer<5;layer++)
            {
                int k=layer;
                Grid(96,22,(u,t)=>{
                    float side=u*2-1, span=Abs(side);
                    float spread=k==0?1.32f:k==4?2.34f:1.86f;
                    float a=side*Lerp(2.47f,spread,t);
                    float start=219+111*Pow(span,3);
                    float hem=k==0?1190+49*Sin(14*a)+34*Cos(10*a):
                        Lerp(1240-164*k,865-122*k,SmoothStep(0,1,span));
                    float tear=Sin(197*u+k)*13+Sin(401*u)*10+Sin(127*u)*9;
                    float y=Lerp(start,hem,t)+Pow(t,5)*(tear+15*Cos(9*a+k));
                    float fall=Max(0,y-285), shoulder=SmoothStep(0,1,InverseLerp(217,350,y));
                    float fold=Sin(12*a+2*t)*10+Cos(23*a-3*t)*4+6*Sin(5*a+2*t);
                    float drape=Sin(PI*t);
                    float w=94+shoulder*155+fall*.102f+fold+6*k+13*drape;
                    float d=78+shoulder*56+fall*.114f+fold+13*k+26*drape;
                    float back=Max(0,y-350)*.14f;
                    float cowl=Sin(PI*3*t)*13*Max(0,k-3);
                    float z=-(d+cowl)*Cos(a)-back;
                    if(side<0 && z>0) z*=.66f;
                    var p=P(w*Sin(a),y,z);
                    float light=(.51f+.02f*fold+.068f*k)*(.72f+.28f*drape);
                    // Contact shadow under each shorter layer.
                    float next=Lerp(1240-164*(k+1),865-122*(k+1),SmoothStep(0,1,span));
                    if(k<4) light*=.31f+.69f*SmoothStep(0,1,Abs(y-next)/77);
                    if(t>.95f) light*=1.33f;
                    if(t==1) light*=.36f;
                    // Sample only the patterned red silk between the two front panels.
                    Vertex(p,UV(460+6*Sin(45*a),877+60*Sin(11*t+Cos(5*a))),
                        new Color(1.51f,.96f,1.03f)*light,-1,SmoothStep(0,1,fall/890),Joint.Mantle);
                });
            }
            // Rolled folds of the hood hang between the shoulder blades.
            for(int i=0;i<3;i++)
            {
                int layer=i;
                Grid(38,9,(u,v)=>{
                    float f=u*2-1, sag=1-f*f;
                    float x=f*(161+layer*14);
                    float y=236+64*sag+layer*(18+57*sag)+v*(22+56*sag);
                    float z=-54-sag*(158+layer*32)-Sin(v*PI)*24;
                    float light=(.35f+.67f*Sin(v*PI))*(.92f+.12f*Cos(24*f));
                    Vertex(P(x,y,z),UV(455+9*Sin(13*f),823+109*v),new Color(1.33f,.87f,.94f)*light,-1);
                });
            }
            Grid(24,12,(t,v)=>{
                float x=77+211*Sin(t*1.85f);
                float y=337-99*Sin(PI*t)+t*38+v*(26+212*t);
                float z=107+35*Sin(PI*t)-149*Pow(t,4);
                Vertex(P(x,y,z),UV(458+9*Sin(12*t),810+108*v),new Color(.48f,.37f,.39f),-1);
            });
            // Fan out from the brooch over the sword shoulder.
            for(int i=0;i<3;i++)
            {
                int layer=i;
                Grid(30,7,(t,v)=>{
                    float x=77+(206+17*layer)*Sin(t*1.85f);
                    float y=338+(-109+47*layer)*Sin(PI*t)+t*(36+layer*62)+v*(13+120*t);
                    float z=109+43*Sin(PI*t)+13*Sin(v*PI)-156*Pow(t,4)+8*layer;
                    Vertex(P(x,y,z),UV(461+6*Sin(22*t),891+59*v),
                        new Color(1.36f,.87f,.91f)*(v>.96f?.26f:.48f+.54f*Sin(v*PI)),-1);
                });
            }
        }

        void Armor()
        {
            joint=Joint.Accessory;
            for(int i=0;i<4;i++)
            {
                float top=-60+43*i;
                Grid(32,9,(u,t)=>{
                    float a=(u-.5f)*4.38f;
                    float r=76+17*t+4*Cos(a*9);
                    float y=top+68*t-17*Cos(a)+11*Sq(a/2);
                    var p=P(-35-r*Cos(a),y,r*1.2f*Sin(a));
                    bool edge=t>.95f||u==0||u==1;
                    Vertex(p,UV(699+98*u+8*i,285+37*t+36*i),edge?new Color(3,2,1):paint,.76f);
                });
                for(int j=-4;j<=4;j++)
                {
                    float a=j*.42f;
                    Oval(P(-35-94*Cos(a),top+59-17*Cos(a)+11*Sq(a/2),113*Sin(a)),new(4,4,4),gold,.9f,8,4);
                }
            }
            Oval(P(-44,-49,0),new(98,62,108),paint,.8f,30,15,p=>UV(733-(p.x+45)*.56f,264-p.z*.28f-p.y*.11f));
            // Sculpted beast mask and recurved horns.
            Oval(P(-38,-49,93),new(65,49,44),paint,.73f,24,12,p=>UV(512-(p.x+38)*.73f,615+p.y*.75f));
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*64;
                Sweep(darkGold,.93f,t=>21*Pow(1-t,1.15f)+.5f,
                    P(-24,-63,z),P(-9,-85,z+8*s),P(-13,-112,z+11*s),P(-32,-136,z+12*s),
                    P(-37,-156,z+8*s),P(-30,-174,z),P(-11,-204,z-6*s));
                Cord(darkGold,.8f,6,P(-6,-25,z),P(19,-40,z),P(26,-66,z),P(18,-77,z),P(8,-71,z));
                Oval(P(-38+s*24,-52,134),new(9,4,5),gold,.9f);
            }
            Oval(P(-38,-36,134),new(23,14,13),paint,.8f,14,8,p=>UV(507-(p.x+38),612+p.y));
            for(int side=-1;side<=1;side+=2)
            {
                Cord(gold,.76f,4,P(-38,-52,136),P(-38+side*21,-65,135),P(-38+side*41,-62,123));
                Sweep(gold,.7f,t=>6*(1-t),P(-38+side*13,-27,119),P(-38+side*14,-16,120),P(-38+side*10,-9,123));
                Cord(darkGold,.85f,5,P(-39+side*82,-65,18),P(-39+side*61,-91,32),P(-39+side*26,-102,46),P(-39,-109,59));
            }
        }
        void Arm(bool right)
        {
            joint=right?Joint.RightArm:Joint.LeftArm;
            Profile(22,(p,a)=>UV(316-p.x*.62f,Clamp(352-p.y,412,552)),0,
                new(-62,7,8),new(-42,61,59),new(-8,80,83),new(56,75,77),new(96,66,73),
                new(128,73,77),new(158,62,61),new(172,67,69),new(196,62,65),new(201,40,41));
            Band(190,62,65,3,darkGold);
            joint=right?Joint.RightForearm:Joint.LeftForearm;
            Profile(20,(p,a)=>UV(304-p.x*.62f,Clamp(552-p.y,567,615)),0,
                new(-43,8,8),new(-26,39,39),new(3,46,46),new(40,46,44),new(100,37,35),new(201,25,24));
            Profile(20,(p,a)=>UV(291-p.x*.63f,628+(-p.y-57)*.83f),.44f,
                new(58,42,43),new(66,48,48),new(85,44,44),new(129,36,37),
                new(166,32,33),new(183,35,34),new(199,29,30));
            Band(73,46,46,4,gold);
            Band(169,34,34,5,cord);
            Band(186,34,34,3,darkGold);
            Band(198,29,29,3,gold);
            joint=right?Joint.RightHand:Joint.LeftHand;
            Oval(P(0,-9,0),new(29,39,27),paint,0,16,9,p=>UV(282-p.x*.55f,783-p.y*.54f));
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*12;
                if(right)
                    Cord(skin,0,7,P(-21,i*12-24,-5),P(-17,i*12-25,15),P(-5,i*12-23,21),P(10,i*12-23,15));
                else
                    Sweep(skin,0,t=>7.7f-t*2,P(x,8,6),P(x*1.14f,32,6),P(x*1.08f,53-Abs(x)*.5f,1),P(x,69-Abs(x)*.7f,-9));
            }
            Cord(skin,0,10,P(17,-24,9),P(25,-6,15),P(18,12,21),P(9,16,20));
        }
        void Leg(bool right)
        {
            joint=right?Joint.RightThigh:Joint.LeftThigh;
            Profile(20,(p,a)=>UV(389-p.x*.69f,1096+(-p.y)*.21f),0,
                new(-60,62,64),new(36,83,92),new(189,82,85),new(282,89,86),
                new(325,82,81),new(344,89,86),new(370,78,71),new(392,72,66),new(411,41,46));
            joint=right?Joint.RightShin:Joint.LeftShin;
            Profile(20,(p,a)=>UV(401-p.x*.8f,1169+(-p.y)*.79f+(Cos(a)<0?29:0)),.27f,
                new(-52,20,30),new(-22,71,72),new(0,79,74),new(23,69,71),new(35,74,78),
                new(64,54,57),new(85,61,64),new(111,55,52),new(222,40,44),new(258,45,45),new(282,41,45),new(323,42,44),new(350,38,40));
            Band(90,61,62,5,gold);
            Band(160,51,52,6,cord);
            Band(226,42,45,6,cord);
            Band(247,45,45,4,darkGold);
            Grid(14,9,(u,v)=>{
                float s=2*u-1;
                float y=74+21*Abs(s)+v*(94-57*Abs(s));
                Vertex(P(61*s,y,71-38*s*s+8*Sin(PI*v)),UV(402+54*s,1219+19*Abs(s)+v*(86-56*Abs(s))),paint,.78f);
            });
            joint=right?Joint.RightFoot:Joint.LeftFoot;
            Profile(24,(p,a)=>UV(399-p.x*.83f,Clamp(1435-p.y,1391,1500)-22*(1-Cos(a))),.28f,
                new(-57,36,40),new(-30,44,54,4),new(-7,47,66,12),new(20,52,91,35),
                new(42,52,102,44),new(54,53,101,44),new(68,54,103,44),new(71,50,99,44),new(71,2,2,44));
            Band(58,53,103,4,gold,44);
        }

        // The glow and swept surface sample the same curve as the painted edge.
        static float HalfWidth(float t) => 26*Pow(Max(0,1-Pow(t,3.5f)),.86f);
        static float Center(float t) => Point.x*Pow(t,4.1f);
        internal static Vector3 Edge(float t) =>
            P(Center(t)-HalfWidth(t),Lerp(86,-Point.y,t),0)*Unit;

        void Saber()
        {
            joint=Joint.RightHand;
            Profile(16,(p,a)=>UV(306-p.x*.62f+p.y*.36f,778-p.y*.85f),.16f,
                new(-150,10,10),new(-135,16,16),new(58,17,17),new(75,21,21));
            Oval(P(0,-138,0),new(24,24,24),paint,.81f,14,8,p=>UV(346-p.x*.77f,704-(p.y-138)*.75f));
            Oval(P(0,76,0),new(59,19,51),paint,.88f,24,10,p=>UV(257-p.x*.55f,846-(p.y+76)*.65f));
            Band(68,53,47,4,gold);
            Band(84,55,48,4,gold);
            // The centreline and border strips follow the curved silhouette in the reference.
            float[] widths={-1,-.90f,-.79f,-.2f,.36f,.84f,1};
            for(int s=-1;s<=1;s+=2)
            {
                int side=s;
                Grid(6,36,(u,t)=>{
                    int i=RoundToInt(u*6);
                    float w=widths[i];
                    float half=HalfWidth(t);
                    float curve=Center(t);
                    float x=curve+w*half;
                    float y=Lerp(86,-Point.y,t);
                    float z=side*(1-Abs(w)*.95f)*8*(1-t*t);
                    float px=247-148*t-79*Pow(t,4)-w*half*.78f;
                    float py=867+326*t-w*half*.36f;
                    bool edge=i<2;
                    Vertex(P(x,y,z),UV(px,py),edge?ember:paint,edge?2:.66f);
                });
            }
        }

        internal Mesh Build()
        {
            Body(); Face(); Robe(); Cape(); Armor(); Arm(true); Arm(false); Leg(true); Leg(false); Saber();
            return Finish("Blood Saber - articulated robe and lamellar armor");
        }
    }
}
