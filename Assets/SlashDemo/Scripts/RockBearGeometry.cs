using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    internal sealed class RockBearGeometry : WildernessGeometry
    {
        internal RockBearGeometry() : base(64000) { }
        internal static readonly Vector3 Spine=new(0,481,0), Neck=new(0,601,315);
        static readonly Color Coat=new(.076f,.029f,.015f), Ruff=new(.153f,.061f,.026f);
        static readonly Color Sand=new(.42f,.222f,.107f);
        static readonly Color Chestnut=new(.129f,.050f,.025f), Umber=new(.079f,.028f,.014f);
        static readonly Color Tawny=new(.211f,.083f,.036f);
        static readonly Color Mantle=new(.104f,.038f,.017f);
        internal static void Leg(int i,out Vector3 hip,out Vector3 knee,out Vector3 foot)
        {
            int s=i%2==0?1:-1;
            hip=i<2?new(s*173,449,-301):new(s*206,562,204);
            knee=i<2?new(s*219,245,-402):new(s*264,301,171);
            foot=i<2?new(s*242,70,-342+s*24):new(s*289,77,331+s*41);
        }

        // Taper the locks along the shoulder slope, keeping the roots inside the coat.
        void ShoulderFur()
        {
            // Bridge the moving head and the high shoulder line with a shorter layer.
            for(int i=-6;i<=6;i++)
            {
                float angle=i*.21f;
                var n=new Vector3(Sin(angle),Cos(angle),0);
                var root=new Vector3(0,589,431+13*Cos(i*4))+n*232;
                var tip=new Vector3(0,587,245+23*Sin(i*5))+n*(354+11*Cos(i*3));
                Lock(root,tip,51,i%3==0?Chestnut:Mantle,1.45f*Cos(angle));
            }
            for(int i=-5;i<=5;i++)
            {
                float angle=i*.24f;
                var n=new Vector3(Sin(angle),Cos(angle),0);
                float offset=49*Cos(i*4)+16*Sin(i*7);
                var root=new Vector3(0,565,245+offset)+n*(301+12*Cos(i*7));
                var tip=new Vector3(0,513,-19+offset)+n*(360+15*Sin(i*4));
                Lock(root+n*22,tip+n*12,76,i%3==0?Mantle:Coat,1.55f);
            }
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<7;j++)
            {
                float a=.24f+.22f*j;
                var n=new Vector3(s*Sin(a),Cos(a),0);
                var root=new Vector3(0,518,76)+n*297;
                Lock(root,root+new Vector3(s*(17+3*j),26-18*j,-185+23*Sin(6*j+s)),55,
                    j%3==0?Chestnut:Umber,.42f);
            }
        }

        protected override void Sculpt()
        {
            var body=Tube(Coat,40,34,1.08f,new(0,447,-550,0),new(0,442,-465,187),new(0,433,-281,271),
                new(0,455,-82,302),new(0,548,154,350),new(0,589,300,300),new(0,600,449,130),new(0,600,480,0));
            // Sweep the undercoat from the ruff to the rump, beneath the longer shoulder locks.
            Pelt(body,Coat*1.08f,6.05f,1.44f,8,22,30);
            Pelt(body,Coat,.035f,.97f,6,7,25,capRadius:1.52f);
            var tail=Oval(new(0,486,-532),new(79,73,68),Coat,16,12);
            Pelt(tail,Mantle,.13f,.83f,2,7,14,.24f,.52f);
            ShoulderFur();
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<7;j++)
            {
                float z=-365+j*94;
                float x=234+12*j;
                var basePoint=new Vector3(s*(x-14),456+14*j+22*Sin(j*5),z);
                Lock(basePoint,basePoint+new Vector3(31*s,-145-21*Sin(j*2),-110+33*Cos(j)),63,
                    j%2==0?Umber:Chestnut,.24f);
            }
            Face();
            for(int i=0;i<4;i++) Limb(i);
        }
        void Face()
        {
            bone=1;
            var ruff=Oval(new(0,590,406),new(272,246,204),Ruff,24,16);
            Pelt(ruff,Chestnut,.12f,.77f,3,12,28,.14f,.72f);
            Oval(new(0,582,529),new(210,191,181),new Color(.16f,.066f,.028f),32,22);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(new(163*s,759,490),new(77,85,54),Ruff,24,16,new(0,23*s,-22*s));
                Oval(new(172*s,768,511),new(50,56,37),new Paint(906,313,25,28),16,10,new(0,23*s,-22*s));
                for(int i=0;i<4;i++)
                    Lock(new((146+12*i)*s,732,536),new((138+19*i)*s,756+9*Sin(4*i),548),10,Chestnut);
                for(int j=0;j<8;j++)
                {
                    float a=j*.368f;
                    var start=new Vector3(s*213*Sin(a),598+179*Cos(a),479);
                    Lock(start,start+new Vector3(s*(57+81*Sin(a)),105*Cos(a)-117,-108+28*Sin(j*7)),63,
                        j%3==0?Chestnut:Umber,.23f);
                    if(j>=3) Lock(start+Vector3.forward*70,start+new Vector3(85*s,-151,36),49,Chestnut);
                }
                for(int j=0;j<6;j++)
                    Lock(new(s*(120+j*9),597-j*17,630-j*10),new(s*(233-j*13),540-j*39,529+9*j),38,
                        Color.Lerp(Tawny,Chestnut,j*.2f),.38f);
                for(int j=0;j<5;j++)
                {
                    var root=new Vector3((21+26*j)*s,455+8*j,613-16*j);
                    Lock(root,root+new Vector3((14+6*j)*s,-138+16*Sin(j*4),-45),37,Chestnut,.5f);
                }
                Tube(Ruff,12,14,1,new(113*s,760,524,4),new(142*s,814,525,14),
                    new(187*s,815,523,15),new(225*s,774,506,6));
                Eye(new(89*s,627,685),s,21);
                Tube(Tawny,9,8,.68f,new(12*s,671,691,1),new(43*s,696,671,14),
                    new(65*s,729,633,18),new(143*s,758,536,0));
                for(int j=0;j<4;j++)
                {
                    var p=new Vector3((30+28*j)*s,749-7*j,554);
                    Lock(p,p+new Vector3((27+15*j)*s,64-12*j,-117),35,Mantle,.9f);
                }
                Tube(Chestnut,10,7,1,new(31*s,636,693,10),new(79*s,661,676,23),
                    new(142*s,672,622,19),new(178*s,677,546,0));
                Lock(new(67*s,529,649),new(156*s,408,564),57,Tawny);
                Lock(new(40*s,638,693),new(157*s,689,631),23,Chestnut,.8f);
            }
            Oval(new(0,483,674),new(105,51,105),Chestnut,16,8);
            Oval(new(0,504,688),new(111,14,102),Ink,14,7);
            Oval(new(0,568,699),new(98,76,119),Sand,28,18);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(new(51*s,538,730),new(62,45,86),Sand,24,15);
                Tube(new Color(.054f,.023f,.011f),8,8,1,new(0,542,813,3),new(8*s,512,802,4),
                    new(60*s,500,777,5),new(103*s,510,730,1));
                Tube(Ivory,8,4,1,new(75*s,527,762,13),new(76*s,496,768,9),new(73*s,475,761,0));
            }
            Oval(new(0,579,802),new(64,40,39),new Paint(new Color(.023f,.012f,.013f),.62f),24,15);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(new(30*s,581,834),new(17,9,7),Ink,12,8,new(0,0,38*s));
                Tube(new Paint(new Color(.043f,.023f,.018f),.38f),8,9,1,new(9*s,573,840,2),
                    new(23*s,589,837,4),new(44*s,594,825,4),new(51*s,577,821,0));
                for(int j=0;j<3;j++)
                {
                    float y=538+10*j;
                    var root=new Vector3((58+13*j)*s,y,804-10*j);
                    Tube(new Color(.24f,.124f,.062f),5,7,1,At(root,1.8f),
                        At(root+new Vector3(49*s,5,22),1.35f),At(root+new Vector3((78+j*8)*s,9-j*10,19),0));
                }
            }
        }

        void Limb(int i)
        {
            Leg(i,out var hip,out var knee,out var paw);
            int s=i%2==0?1:-1;
            bool fore=i>=2;
            float r=fore?151:132;
            bone=2+i*2;
            var upper=Tube(Coat,22,16,1.07f,At(hip+Vector3.up*135,0),At(hip,r),At(Vector3.Lerp(hip,knee,.58f),r*.92f),
                At(knee,.77f*r),At(knee-Vector3.up*83,0));
            Pelt(upper,Coat,.88f,3.22f,3,11,24);
            for(int j=0;j<4;j++) Lock(Vector3.Lerp(hip,knee,.49f)+new Vector3(s*r*.68f,0,48*j-87),
                knee+new Vector3(s*138,-56+13*Sin(j*9),55*j-109),48,Umber);
            bone++;
            var lower=Tube(Coat,20,15,1,At(knee+Vector3.up*92,0),At(knee,r*.81f),
                At(Vector3.Lerp(knee,paw,.56f),r*.74f),At(paw,76),At(paw+Vector3.forward*70,0));
            Pelt(lower,Umber*1.14f,.82f,2.93f,3,10,18);
            for(int j=0;j<4;j++)
            {
                float a=(j-1.5f)*.79f;
                Vector3 n=new(s*Cos(a),0,Sin(a));
                var root=Vector3.Lerp(knee,paw,.18f)+n*(r*.56f);
                var tip=Vector3.Lerp(knee,paw,.85f)+n*(r*.7f)+new Vector3(14*s,14*Sin(j*8),-17);
                Lock(root,tip,39,j%2==0?Umber:Chestnut,.36f);
            }
            var pawTop=Oval(paw,new(r*.87f,paw.y-3,119),Mantle,22,12);
            Pelt(pawTop,Mantle,.16f,.52f,1,10,13);
            for(int k=-2;k<=2;k++)
            {
                // Curve the knuckles over each paw and taper the outside toes.
                float arch=1-.04f*k*k;
                var toe=paw+new Vector3(k*r*.319f,-8-2*k*k,83-9*k*k);
                Oval(toe,new(r*.22f,50*arch,65),Color.Lerp(Coat,Chestnut,.45f),15,10,new(0,4*k,-6*k));
                Tube(new Paint(new Color(.133f,.078f,.047f),.36f),14,10,.91f,At(toe+new Vector3(0,8,35),21),
                    At(toe+new Vector3(2*k,7,66),20*arch),At(toe+new Vector3(4*k,-12,86),13*arch),
                    At(toe+new Vector3(6*k,-toe.y+6,98),0));
            }
        }
    }
}
