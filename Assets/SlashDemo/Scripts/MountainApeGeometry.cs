using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    internal sealed class MountainApeGeometry : WildernessGeometry
    {
        internal MountainApeGeometry() : base(58000) { }
        internal static readonly Vector3 Hip=new(0,446,-65), Neck=new(0,758,145);
        internal static readonly Vector3 Tail=new(0,430,-154), Bend=new(83,703,-467), Curl=new(39,884,-695);
        static readonly Color Fur=new(.116f,.076f,.06f), Mane=new(.055f,.033f,.026f);
        static readonly Color Silver=new(.42f,.335f,.265f), Skin=new(.365f,.162f,.088f);
        static readonly Color Leather=new(.219f,.115f,.068f), Cord=new(.323f,.168f,.063f);
        static readonly Color Cloth=new(.129f,.147f,.12f);
        static readonly Color Nail=new(.09f,.047f,.028f);
        internal static void Limb(int i,out Vector3 hip,out Vector3 joint,out Vector3 end)
        {
            int s=i%2==0?1:-1;
            hip=i<2?new(s*91,425,-70):new(s*218,691,74);
            joint=i<2?new(s*227,245,67):new(s*366,440,80);
            end=i<2?new(s*264,45,-71+s*57):new(s*418,149,212+s*46);
        }

        protected override void TubeWeights(float k,out int other,out float mix)
        {
            other=0; mix=0;
            if(bone<10) return;
            bone=k<4?10:11;
            other=bone+1;
            mix=SmoothStep(0,1,InverseLerp(bone==10?2:4,bone==10?4:6,k));
        }
        protected override void Sculpt()
        {
            var torso=Tube(Fur,30,30, .79f,new(0,286,-66,0),new(0,377,-72,157),new(0,510,-34,135),
                new(0,636,30,193),new(0,700,54,238),new(0,766,84,156),new(0,790,114,0));
            Pelt(torso,Fur,5.14f,1.71f,5,11,25,-.11f,.72f);
            for(int s=-1;s<=1;s+=2)
            {
                var chest=Oval(new(91*s,660,174),new(112,95,72),Leather,16,10,new(0,0,12*s));
                Pelt(chest,Leather,.18f,.76f,2,6,14,-.23f,.46f);
                for(int j=0;j<3;j++)
                {
                    var belly=Oval(new(49*s,571-43*j,116-21*j),new(57,42,41),Leather,12,9,new(0,0,12*s));
                    Pelt(belly,Leather,.17f,.77f,1,4,8,-.22f,.44f);
                }
                for(int j=0;j<6;j++) Lock(new(s*(148+11*j),596+28*j,4),new(s*(189+14*j),521+34*j,-121),51,Fur,.5f);
            }
            Waist();
            Head();
            for(int i=0;i<4;i++) ArmOrLeg(i);
            bone=10;
            var tail=Tube(Fur,24,82,1,At(Tail,49),new(25,402,-313,43),new(72,502,-434,38),At(Bend,39),
                new(72,834,-534,38),At(Curl,37),new(-17,847,-842,39),new(-45,723,-883,42),
                new(-36,621,-840,47),new(14,590,-744,37),new(56,633,-693,0));
            Pelt(tail,Fur,.48f,9.49f,13,6,7);
        }

        void Waist()
        {
            for(int i=0;i<15;i++)
            {
                float a=i*PI*2/15;
                Vector3 radial=new(Sin(a),0,Cos(a)), side=new(Cos(a),0,-Sin(a));
                float drop=i==0?255:135+37*Cos(3*i);
                Vector3 root=Hip+radial*123;
                Vector3 hem=Hip+radial*(i==0?234:203)-Vector3.up*drop;
                // Shape a fold down each panel and finish it with a narrow ochre hem.
                const int columns=7;
                for(int j=0;j<=8;j++)
                {
                    float t=j switch {6=>.86f,7=>.91f,8=>1f,_=>j*.15f};
                    var p=Vector3.Lerp(root,hem,t)+radial*Sin(PI*t)*17;
                    float width=34+20*t;
                    for(int lane=0;lane<columns;lane++)
                    {
                        float x=lane/3f-1;
                        float fold=Cos(x*PI*.86f);
                        float flare=Sin(t*PI)*Sin(i*4)*9;
                        var q=p+side*(x*width+flare)+radial*(8+fold*10)
                            -Vector3.up*((1-Abs(x))*26*t);
                        Color dye=j==6||j==7 ? Cord : Cloth;
                        int v=Vertex(q,dye,x,t*2-1,(.91f+.2f*fold)*(.76f+.34f*t));
                        if(j==0 || lane==0) continue;
                        Tri(v-columns-1,v-1,v);
                        Tri(v-columns-1,v,v-columns);
                    }
                }
                Tuft(hem-side*24+Vector3.up*29,hem-side*42+Vector3.down*40,12,Cloth);
            }
            for(int j=0;j<3;j++)
            {
                var loop=new Vector4[25];
                for(int i=0;i<=24;i++)
                {
                    float a=i*PI/12;
                    loop[i]=new(142*Sin(a),444+j*19+12*Sin(a+j*1.4f),-42+122*Cos(a),15);
                }
                Tube(Cord,10,36,1,loop);
            }
            Oval(new(0,456,103),new(43,35,31),Cord);
            for(int s=-1;s<=1;s+=2)
            {
                Tube(Cord*1.23f,9,16,1,new(s*4,446,134,12),new(s*52,435,120,12),
                    new(s*77,466,100,11),new(s*56,484,102,12),new(s*3,466,129,12));
                Tube(new Color(.46f,.27f,.095f),7,11,.85f,new(s*17,442,119,3),
                    new(s*37,381,152,5),new(s*44,302,167,5),new(s*61,228,171,0));
            }
            Tube(Cord*1.29f,10,10,1,new(0,485,90,12),new(0,470,138,15),
                new(0,439,138,14),new(0,421,106,9));
            for(int s=-1;s<=1;s+=2)
                Tube(Cord,8,12,1,new(0,456,111,12),new(39*s,438,152,12),new(41*s,367,182,10),
                    new(35*s,340,189,15),new(58*s,292,210,0));
        }

        void Head()
        {
            bone=1;
            var nape=Oval(new(0,818,171),new(156,163,149),Mane,22,14);
            Pelt(nape,Mane,.12f,.81f,3,10,25,.2f,.6f);
            Oval(new(0,802,273),new(119,111,84),Skin,24,17);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(new(136*s,837,233),new(48,62,31),Skin,12,7,new(0,6*s,30*s));
                Oval(new(146*s,841,248),new(29,41,23),new Paint(819,304,12,13),10,6,new(0,6*s,30*s));
                for(int i=0;i<8;i++)
                {
                    float a=.36f*i;
                    var root=new Vector3(s*(75+56*Sin(a)),822+133*Cos(a),172);
                    Lock(root,root+new Vector3(s*(89+26*Sin(i*5)),115*Cos(a),-139),59,Mane,.72f);
                    if(i>=3) Lock(root+new Vector3(-28*s,-20,103),
                        root+new Vector3((119-12*i+13*Sin(i*4))*s,-35-i*14,29+10*i),32+5*Cos(i*3),Silver,.27f);
                }
                for(int j=0;j<4;j++)
                    Lock(new(26*s*j,910,251-21*j),new((47*j+13)*s,1070-12*j+18*Sin(j*5+s),-5+25*j),53,Mane,.78f);
                Oval(new(76*s,791,305),new(37,35,34),new Color(.336f,.134f,.071f),14,9);
                Eye(new(53*s,826,345),s,21);
                Tube(new Color(.25f,.104f,.047f),8,9,.71f,new(4*s,864,345,1),
                    new(29*s,880,327,5),new(66*s,893,293,0));
                Tube(new Color(.47f,.219f,.124f),8,8,1,new(5*s,795,356,11),new(12*s,824,352,9),
                    new(23*s,847,355,0));
                Tube(Skin,10,8,1,new(0,839,352,16),new(51*s,858,337,25),new(96*s,879,298,17),new(129*s,907,242,0));
                Tube(Mane,8,8,.72f,new(6*s,849,369,2),new(47*s,870,356,11),
                    new(93*s,884,315,14),new(137*s,901,256,0));
                Tube(new Color(.26f,.098f,.052f),7,6,.72f,new(20*s,823,357,2),
                    new(55*s,802,350,7),new(94*s,820,325,0));
                Lock(new(70*s,787,320),new(114*s,718,283),21,Silver,.52f);
                Lock(new(39*s,701,297),new(28*s,631,277),29,Silver);
            }
            Oval(new(0,731,330),new(79,54,58),Skin,22,13);
            Oval(new(0,741,360),new(74,5,44),Ink);
            Oval(new(0,765,351),new(77,35,56),Skin,22,13);
            Oval(new(0,791,373),new(42,28,41),new Paint(new Color(.46f,.19f,.094f),.12f),14,8);
            for(int s=-1;s<=1;s+=2) Oval(new(s*20,787,406),new(7,13,6),Ink,8,5,new(0,0,-33*s));
        }

        void ArmOrLeg(int i)
        {
            Limb(i,out var start,out var middle,out var end);
            int s=i%2==0?1:-1;
            bool arm=i>=2;
            bone=2+2*i;
            var upper=Tube(Fur,24,22,1,At(start+Vector3.up*87,0),At(start,111),At(Vector3.Lerp(start,middle,.48f),96),
                At(middle,67),At(middle+Vector3.down*54,0));
            Pelt(upper,Fur,.88f,3.18f,3,10,arm?21:16);
            if(arm)
            {
                var shoulder=Oval(start+Vector3.up*18,new(108,105,106),Fur,20,13);
                Pelt(shoulder,Fur,.12f,.67f,2,11,23);
                var bicep=Oval(Vector3.Lerp(start,middle,.54f)+Vector3.forward*52,new(68,120,58),Leather,18,12,new(0,0,28*s));
                Pelt(bicep,Color.Lerp(Fur,Leather,.56f),.17f,.76f,2,5,13,-.23f,.46f);
            }
            for(int j=0;j<4;j++)
                Lock(start+new Vector3(69*s,39-j*42,0),start+new Vector3((157+j*21)*s,-41-j*39,-62),44,Fur);
            bone++;
            var lower=Tube(Fur,24,22,1,At(middle+Vector3.up*59,0),At(middle,67),At(Vector3.Lerp(middle,end,.31f),arm?101:81),
                At(Vector3.Lerp(middle,end,.84f),arm?72:55),At(end,51),At(end+Vector3.down*36,0));
            Pelt(lower,Fur,.97f,3.9f,3,10,arm?22:15);
            for(int j=0;j<(arm?6:3);j++)
                Lock(middle+new Vector3(67*s,-44-14*j,22*j-34),middle+new Vector3((137-j*6)*s,-132-22*j,29*j-36),38,Fur);
            if(arm)
            {
                Oval(end,new(86,84,79),Leather,20,12);
                for(int j=0;j<6;j++)
                {
                    float a=j*PI/3;
                    var offset=new Vector3(Cos(a),0,Sin(a));
                    var root=Vector3.Lerp(middle,end,.54f)+offset*74;
                    Lock(root,end+offset*89+Vector3.up*(36+17*Cos(4*j)),28,
                        j%2==0?Mane:Fur,.16f);
                }
                for(int j=0;j<4;j++)
                {
                    var joint=end+new Vector3(s*(j*35-51),-13,-22+9*j);
                    Tube(Leather,14,15,1,At(joint+Vector3.up*49,19),At(joint+Vector3.forward*69,25),
                        At(joint+new Vector3(0,-45,59),24),At(joint+new Vector3(0,-56,16),21),At(joint,13));
                    Oval(joint+new Vector3(0,0,75),new(18,17,16),Leather*1.2f,14,10);
                }
                Oval(end+new Vector3(-62*s,-24,103),new(16,18,7),Nail,10,7,new(0,-11*s,32*s));
                Tube(Leather,14,14,1,At(end+new Vector3(-57*s,40,0),30),At(end+new Vector3(-86*s,7,65),30),
                    At(end+new Vector3(-51*s,-26,82),26),At(end+new Vector3(-17*s,-39,65),0));
            }
            else
            {
                var ankle=Oval(end+Vector3.forward*33,new(72,44,116),Fur,20,12);
                Pelt(ankle,Fur,.15f,.48f,1,9,9);
                for(int j=-2;j<=2;j++)
                {
                    var toe=end+new Vector3(s*j*28,-17,131-9*j*j);
                    Oval(toe,new(19,26,51),Leather,14,9);
                    Oval(toe+new Vector3(0,2,42),new(13,15,11),Nail,12,7);
                }
            }
        }
    }
}
