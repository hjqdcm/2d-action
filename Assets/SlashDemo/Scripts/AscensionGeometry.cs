using UnityEngine;
using static UnityEngine.Mathf;
using Path = SlashDemo.AscensionCultivator.Path;

namespace SlashDemo
{
    // Dimensions and paint samples are in pixels of the four 1024 x 1536 character portraits.
    internal sealed class AscensionGeometry : CultivatorGeometry
    {
        readonly Path path;
        bool Body => path==Path.Body;
        bool Sword => path==Path.Sword;
        bool Spell => path==Path.Spell;
        bool Seal => path==Path.Talisman;
        static readonly Color silver=new(.44f,.46f,.55f), jade=new(.29f,.55f,.48f),
            ink=new(.026f,.021f,.031f), silk=new(.89f,.78f,.64f), bronze=new(.68f,.43f,.21f);
        Color trim => Sword?silver:bronze;
        Color flesh => Body?new(.55f,.268f,.17f):Spell?new(.80f,.51f,.40f):new(.66f,.37f,.255f);
        float Pick(float body,float sword,float spell,float seal) => path switch
            { Path.Body=>body,Path.Sword=>sword,Path.Spell=>spell,_=>seal };

        internal AscensionGeometry(Path path) => this.path=path;

        internal Mesh Build()
        {
            Face();
            Hair();
            Jacket();
            LowerRobe();
            for(int side=-1;side<=1;side+=2)
            {
                Leg(side);
                Arm(side);
                Hand(side);
            }
            if(Sword) Longsword();
            if(Spell) Disc();
            if(Seal) Tools();
            return Finish(path+" cultivator",Spell || Seal);
        }

        void Face()
        {
            joint=Joint.Head;
            // Recenter the foreshortened eye and jaw on either side of the nose.
            float mid=Pick(551,598,563,535), eye=Pick(155,181,157,160);
            float jaw=Pick(239,252,233,235), width=Pick(61,53,54,55);
            float[] levels={-68,-47,-34,-19,-9,0,9,19,27,32,37,45,51,59,67,72,75};
            float[] widths={.55f,.87f,1,1,1,.98f,.96f,.93f,.88f,.85f,.82f,.76f,.70f,.59f,.43f,.26f,.02f};
            Grid(56,levels.Length-1,(u,v)=>{
                int row=RoundToInt(v*(levels.Length-1));
                float a=(u-.5f)*PI*2, f=Cos(a), k=levels[row];
                float x=width*widths[row]*Sin(a);
                float y=eye+(k<0?k:k*(jaw-eye)/75);
                float chin=SmoothStep(0,1,InverseLerp(19,75,k));
                float nose=Exp(-Sq(x/9))*(12*Exp(-Sq((k-19)/16))+11*Exp(-Sq((k-30)/7)));
                float cheek=Exp(-Sq((Abs(x)-25)/15))*(4*Exp(-Sq((k-10)/9))+4*Exp(-Sq((k+8)/4)));
                float z=(65-51*chin)*f+45*chin+(nose+cheek+7*Sq(Sin(a)))*Max(0,f);
                float px=mid-x*(x>0?1.02f:.69f)-6*chin+3*Exp(-Sq((k-30)/11));
                float py=Min(jaw-2,y+1.8f*Sin(-a));
                float back=SmoothStep(0,1,InverseLerp(.26f,-.05f,f));
                Vertex(P(x,y,z),UV(Lerp(px,mid-39-12*Sin(3*a),back),Lerp(py,eye-63+7*Sin(6*a),back)),paint);
            });
            for(int s=-1;s<=1;s+=2)
            {
                Oval(P(s*width,eye+12,0),new(10,19,12),flesh,0,14,10);
                Oval(P(s*(width+5),eye+11,6),new(5,12,7),flesh*.61f);
                if(Spell)
                {
                    Cord(bronze,.7f,1.6f,P(s*59,177,9),P(s*63,198,12));
                    Oval(P(s*63,204,12),new(5,12,5),jade,.52f);
                }
            }
        }

        void Hair()
        {
            joint=Joint.Head;
            float eye=Pick(155,181,157,160), mid=Pick(518,564,535,508);
            float width=Pick(71,70,71,72);
            Grid(56,18,(u,t)=>{
                float a=(u-.5f)*PI*2, f=Cos(a);
                float b=t*(1.61f-.55f*f+.54f*Max(0,-f)+.13f*Pow(Max(0,f),16));
                float r=Sin(b)*(1+.013f*Cos(23*a+t*4)+.012f*Sin(17*a-t*3));
                var p=P(width*Sin(a)*r,eye-8-91*Cos(b),-8+86*f*r);
                Vertex(p,UV(mid+37*Sin(a*2.5f+t*.2f),eye-82+34*t),paint,.035f);
            });
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<4;i++)
            {
                int s=side;
                float l=i*4.5f;
                Sweep(i%2==0?ink:hair,.04f,t=>1+(1-t)*(6-i),
                    P(s*(8+l),eye-67,51),P(s*(27+l),eye-53,62-l),P(s*(43+l),eye-25,50-l),
                    P(s*(49+l),eye+4,31-l),P(s*(43+l),eye+26,25-l),P(s*(38+l),eye+53-l,34-l));
            }
            // Fine raised locks follow the hairline into the gathered crown.
            for(int j=-6;j<=6;j++)
            {
                float f=j/6f;
                Sweep(j%2==0?ink:hair,.09f,t=>2+4*Sin(PI*t),
                    P(53*f,eye-46+15*f*f,64-34*f*f),P(53*f,eye-69,51-33*f*f),
                    P(45*f,eye-85,26-24*f*f),P(31*f,eye-96,-19));
            }
            float tie=Pick(59,68,55,54);
            Oval(P(0,tie-8,-50),new(42,38,46),paint,.04f,22,12,p=>UV(mid+.67f*p.x,eye-79-p.y*.25f));
            Band(tie,38,42,6,trim,-50);
            Band(tie+8,39,44,2,trim,-50);
            if(Sword || Spell)
                Cord(trim,.75f,2,P(-82,tie,-41),P(82,tie,-41));
            if(Spell)
            {
                for(int j=0;j<7;j++)
                {
                    float a=j*2*PI/7;
                    Oval(P(53+13*Cos(a),76+13*Sin(a),-4),new(10,10,9),new(.57f,.41f,.66f),.21f);
                }
                Oval(P(53,76,6),new(7,7,8),gold,.8f);
                for(int s=-1;s<=1;s+=2)
                {
                    Cord(bronze,.8f,3,P(s*34,64,-28),P(s*42,31,-30),P(s*23,45,3),P(0,25,6));
                    Tassel(P(s*73,68,-40),jade,118,6);
                }
                Oval(P(0,37,8),new(7,10,5),jade,.7f);
            }
            else
            {
                Oval(P(0,tie,-6),new(17,12,7),trim,.7f);
                if(Sword)
                    for(int j=-1;j<=1;j++)
                        Sweep(silver,.7f,t=>7*(1-t),P(58,tie,-40),P(75,tie+j*7,-40),P(88,tie+j*15,-40));
            }

            // The ponytail root follows the skull. Its free end follows a second, damped joint.
            int locks=Spell?14:Sword?10:8;
            for(int n=0;n<locks;n++)
            {
                float l=(float)n/(locks-1)*2-1, len=Pick(327,553,856,426)*(1-.18f*l*l+.07f*Sin(8*n));
                float phase=n*1.77f;
                Grid(10,22,(u,t)=>{
                    float a=u*PI*2;
                    float spread=Pick(61,78,146,68);
                    float x=l*Lerp(26,spread,Sqrt(t))+Sin(7*t+phase)*19*t+32*Sin(5*t)+t*Pick(57,128,72,89);
                    float y=tie-9+len*t-59*Sin(Min(1,t*3)*PI);
                    float z=-53-90*Sin(Min(1,t*2.7f)*PI*.5f)-t*98+21*Sin(phase+6*t);
                    float radius=(Spell?35:25)*Pow(1-t,.58f)+.4f;
                    Vertex(P(x+radius*Sin(a),y,z+radius*Cos(a)),
                        UV(mid+32*Sin(a+phase),eye-82+32*t),paint*(.85f+.18f*Sin(a*4+t)),.035f,
                        SmoothStep(0,1,t*1.4f),Joint.Accessory);
                });
            }
            if(Spell)
                Oval(P(0,96,-63),new(59,73,42),paint,.04f,22,12,p=>UV(516+p.x*.51f,91+13*Sin(p.y*.05f)));
            if(Seal || Spell)
                for(int s=-1;s<=1;s+=2)
                    Grid(4,22,(u,t)=>{
                        float x=s*(32+t*139+26*Sin(5*t))+(u-.5f)*22;
                        var p=P(x,62+t*(Seal?339:507),-60-212*t-54*Sin(PI*t)+10*Cos(PI*u+7*t));
                        Vertex(p,Vector2.zero,Seal?new(.68f,.48f,.29f):jade,.1f,t,Joint.Accessory);
                    });
        }

        void Tassel(Vector3 start,Color color,float length,float radius)
        {
            Vector3 end=start+Vector3.down*length;
            Cord(trim,.47f,2.6f,start,Vector3.Lerp(start,end,.6f));
            foreach(float f in new[]{.18f,.40f,.51f})
                Oval(Vector3.Lerp(start,end,f),new(radius,radius*1.13f,radius),f==.4f?jade:trim,.75f);
            for(int j=-3;j<=3;j++)
                Cord(color*(1-.065f*Abs(j)),.08f,radius*.38f,Vector3.Lerp(start,end,.54f),
                    end+new Vector3(j*radius*.59f,Abs(j)*1.7f,4*Sin(j)));
        }

        void Jacket()
        {
            joint=Joint.Chest;
            float y=Pick(522,477,452,506), waist=Pick(128,91,91,104);
            float shoulder=Pick(188,140,137,158);
            float neck=Pick(47,33,33,37);
            Profile(26,(p,a)=>UV(Pick(499,552,516,491)-p.x*.54f,Pick(235,245,240,218)+p.z*.09f-p.y*.031f),0,
                new(177,neck*.86f,neck),new(235,neck,neck),new(264,neck+4,neck+4),new(305,neck+13,neck+11));
            Grid(38,7,(u,t)=>{
                float a=(u-.5f)*PI*2, f=Cos(a);
                float rise=Max(0,f);
                float y0=217+63*Pow(rise,4);
                float x=(neck+9+t*29)*Sin(a);
                float z=(neck+7+t*20)*f;
                float px=Pick(443,534,449,473)+30*t;
                float py=Pick(269,311,327,284)+7*Cos(a);
                Vertex(P(x,y0+52*t,z),UV(px,py),paint*(t==0?1.6f:.92f));
            });
            float bottomEdge=y+25;
            Grid(48,26,(u,t)=>{
                float a=(u-.5f)*PI*2, f=Cos(a);
                float down=Lerp(243+32*Pow(Max(0,f),3),bottomEdge,t);
                float w=Lerp(neck-4,shoulder,SmoothStep(0,1,t*3.5f));
                w=Lerp(w,waist,SmoothStep(0,1,InverseLerp(320,y,down)));
                float chest=Exp(-Sq((down-379)/67));
                float d=Lerp(neck-5,Body?99:78,Clamp01(t*3.8f))+chest*(Body?22:17);
                d=Lerp(d,waist*.78f,InverseLerp(y-54,y+6,down));
                float x=w*Sin(a);
                float z=d*f+3*Cos(11*a+3*t);
                float px=Pick(520,573,438,557)+Pick(74,38,24,29)*Sin(a*-1.5f);
                float py=Pick(361,328,295,356)+Pick(133,127,74,117)*t;
                if(Body && f>.5f) px=526-x*.51f;
                if(Sword && f>.5f) px=579-x*.39f;
                if(Seal && x>31) { px=536+11*Sin(6*a); py=414+56*t; }
                if(Spell && f<.75f) { px=449+13*Sin(5*a); py=303+48*t; }
                Vertex(P(x,down,z),UV(px,py),paint);
            });
            // Folded lapels follow the V of the neckline. The far layer ends at the overlap.
            for(int s=-1;s<=1;s+=2)
            {
                bool outer=s==-1;
                Grid(12,24,(u,t)=>{
                    float down=Lerp(229,outer?y+4:374,t);
                    float x=s*Lerp(neck+8,outer?-waist*.47f:-3,t)+(u-.5f)*(Body?39:34);
                    float d=(Body?107:85)+23*Exp(-Sq((down-379)/67));
                    float z=Lerp(12,d,Clamp01((down-227)/94))-17*Sq(x/waist)+6*Sin(u*PI)+(outer?5:0);
                    float px=Pick(539,630,573,559)+s*(u-.5f)*Pick(29,24,33,28);
                    float py=Pick(425,408,327,424)+t*38;
                    if(Spell) { px=604+21*(u-.5f); py=381+t*33; }
                    if(!outer && !Body) { px=Pick(0,640,570,562)+13*(u-.5f); py=Pick(0,391,297,436)+11*t; }
                    if(Seal && outer) {px=529+12*u;py=376+21*t;}
                    if(Sword && outer) {px=611+15*u;py=441+19*t;}
                    if(Body) { px=Lerp(561,512,t)+26*(u-.5f); py=Lerp(419,506,t); }
                    if(u==0 || u==1) Vertex(P(x,down,z),UV(px,py),paint*1.74f,.31f);
                    else Vertex(P(x,down,z),UV(px,py),paint);
                });
            }
            // A short mantle covers the shoulders, leaving the brawler's arms bare.
            Grid(58,13,(u,t)=>{
                float a=(u-.5f)*PI*2, side=Sin(a), f=Cos(a);
                float fall=Max(0,-f);
                float spread=Seal?214:Body?131:165;
                float x=(neck+8+spread*t)*side;
                float down=232+36*Max(f,0)+t*(Seal?96:65)+t*t*(Seal?106:50)+fall*t*27;
                float z=(neck+7+51*t)*f;
                if(f>0) { x*=1-.24f*f; z-=f*55*t; }
                float px=Pick(476,539,439,362)+Pick(33,23,28,39)*Sin(3*a);
                float py=Pick(312,326,302,318)+t*Pick(61,56,73,94);
                Vertex(P(x,down,z),UV(px,py),paint*(t==1?1.32f:.88f));
            });
            if(Spell)
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*67;
                    Sweep(hair,.03f,t=>7*(1-t)+1,P(x,214,24),P(x*1.36f,277,67),
                        P(x*1.42f,323,89),P(x*1.28f,372,101),P(x*1.4f,414,98));
                }
            if(Seal)
            {
                for(int layer=0;layer<2;layer++)
                    Grid(32,8,(u,t)=>{
                        float f=u*2-1;
                        Vertex(P((126+42*layer)*f,232+(1-f*f)*(65+61*layer)+59*t,-53-(1-f*f)*(81+24*layer)-12*Sin(t*PI)),
                            UV(370+41*f,313+43*t),paint*(.54f+.44f*Sin(t*PI)));
                    });
                Oval(P(91,332,92),new(19,18,10),paint,.69f,14,8,p=>UV(481+(p.x-91),-p.y-9));
                Tassel(P(90,336,99),bronze,139,8);
            }

            joint=Joint.Hips;
            float bottom=Pick(638,554,533,579);
            float mid=(y+bottom)*.5f;
            float r=waist+9;
            Profile(40,(p,a)=>UV(Pick(466,561,562,492)-31*Sin(2*a),Clamp(-p.y,y+6,bottom-8)),.13f,
                new(y-7,2,2),new(y-4,r,r*.87f),new(y+13,r+3,r*.9f),new(mid,r-2,r*.87f),new(bottom-8,r+4,r*.9f),new(bottom,r+5,r*.89f));
            Band(y+3,r,r*.88f,2.7f,trim);
            Band(bottom-4,r+3,r*.90f,2.9f,trim);
            float buckle=Pick(595,623,622,574);
            Oval(P(0,mid,r*.86f),new(43,Body?31:21,15),paint,.69f,22,11,
                p=>UV(buckle-p.x,Pick(578,515,491,544)-p.y-mid));
            if(Spell || Seal || Sword)
                Tassel(P(Sword?31:-10,mid+19,r*.94f+22),Spell?new(.46f,.36f,.57f):Sword?silver:bronze,Spell?234:187,11);
            if(Seal) Pouch();
        }


        void LowerRobe()
        {
            joint=Joint.Hips;
            float top=Pick(625,541,521,566);
            float radius=Pick(138,99,97,110);
            float length=Pick(365,667,858,582);
            // Pleated skirt and split overcoat. Each panel has its own lining and asymmetric hem.
            for(int j=0;j<16;j++)
            {
                int panel=j;
                Grid(10,21,(u,t)=>{
                    float a=(panel+1.08f*u-.54f)*PI/8, f=Cos(a);
                    float side=Sin(a);
                    float back=Max(0,-f);
                    float hem=length+49*Sin(5*a+.7f)+34*Sin(8*a+u)+65*back;
                    if(Body) hem-=95*Max(0,f);
                    else if(Spell) hem=836+35*Cos(8*a)+26*back;
                    else hem-=148*Pow(Max(0,f),6);
                    float down=top+t*hem;
                    float pleat=(10*Sin(PI*u)+5*Sin(a*15+t*2))*SmoothStep(0,1,t*6);
                    float w=radius+Pow(t,Body?.86f:1.12f)*Pick(138,207,226,173)+pleat;
                    float d=radius*.84f+t*Pick(58,111,137,96)+pleat;
                    float x=w*side, z=d*f-t*t*Pick(36,112,58,72);
                    float px=Pick(612,485,342,674)+Pick(20,14,15,22)*Cos(PI*u);
                    float py=Lerp(Pick(695,813,884,890),Pick(890,862,1054,1033),t);
                    // Follow the grain of the outer cloth. The paired folds expose the embroidered lining.
                    float across=(panel<8?u:1-u)-.5f;
                    bool inset=panel==6 || panel==10;
                    if(Sword && panel>=3 && panel<=13)
                    {
                        px=inset?639-65*t+(44+44*t)*across:538-165*t+(44+28*t)*across;
                        py=inset?Lerp(749,1137-37*across,t):Lerp(839,1190,t);
                    }
                    if(Seal && panel>=3 && panel<=13)
                    {
                        px=inset?417-47*t+58*across:642+54*t+62*across;
                        py=inset?Lerp(812,994+9*across,t):Lerp(890,1145-26*across,t);
                    }
                    if(Spell && panel>=4 && panel<=12)
                    {
                        px=inset?568+12*t+(58+74*t)*across:389-132*t+72*across;
                        py=inset?Lerp(914,1313-35*across,t):Lerp(892,1273+9*across,t);
                    }
                    if(Spell && f>.49f)
                    {
                        px=566-78*side;
                        py=Lerp(726,1386,t);
                    }
                    if(!Body && !Spell && f>.79f)
                    {
                        px=Pick(0,637,0,536)-side*81;
                        py=Lerp(674,1001,t);
                    }
                    float shade=(.79f+.21f*Sin(u*PI))*(.88f+.12f*f);
                    if(t==1) shade*=1.42f;
                    Vertex(P(x,down,z),UV(px,py),paint*shade,.035f,
                        SmoothStep(0,1,t)*(f<0?-f:InverseLerp(0,.52f,f)),f<0?Joint.Mantle:Joint.Hem);
                });
            }
            for(int s=-1;s<=1;s+=2)
            {
                // Outer fronts drift apart as the legs advance, exposing the under-robe.
                Grid(15,23,(u,t)=>{
                    float a=s*(u*Pick(.99f,1.21f,1.48f,1.13f)+t*Pick(.12f,.15f,.42f,.10f));
                    float hem=Pick(358,627,753,534)+73*Sin(PI*u+1.8f*s)-27*Sin(u*PI*2);
                    float down=top+t*hem;
                    float w=radius+14+t*Pick(132,230,253,197);
                    float d=radius*.84f+21+t*Pick(88,157,161,129)+12*Sin(u*PI*3);
                    float x=w*Sin(a), z=d*Cos(a)-t*t*Pick(23,85,51,68);
                    float px,py;
                    if(Body)
                    {
                        px=s==1?Lerp(493,401,u):Lerp(549,656,u);
                        py=s==1?Lerp(645,861,t):Lerp(676,1015-98*u,t);
                    }
                    else if(Sword)
                    {
                        px=s==1?Lerp(582-126*t,499-160*t,u):Lerp(665-41*t,681+62*t,u);
                        py=Lerp(582,1182-211*u,t);
                    }
                    else if(Spell)
                    {
                        px=s==1?Lerp(526-97*t,461-153*t,u):Lerp(668+54*t,691+84*t,u);
                        py=Lerp(771,1106+114*u,t);
                    }
                    else
                    {
                        px=s==1?Lerp(532-67*t,434-110*t,u):Lerp(557-60*t,624+78*t,u);
                        py=Lerp(649,1037+35*Cos(PI*u),t);
                    }
                    Vertex(P(x,down,z),UV(px,py),paint*((u==0 || t==1)?1.46f:1),.06f,
                        SmoothStep(0,1,t)*InverseLerp(-.4f,.56f,Cos(a)),Joint.Hem);
                });
            }
            if(Body)
            {
                Oval(P(27,619,146),new(33,31,25),paint,.03f,14,9,p=>UV(504+(.6f*p.x-16),-p.y));
                for(int i=0;i<2;i++)
                    Grid(8,17,(u,t)=>{
                        float x=28+48*i*t+25*Sin(PI*t)+(u-.5f)*54;
                        Vertex(P(x,626+t*(428-i*174-46*u),162+51*t+8*Sin(u*2*PI)),UV(485+32*u,667+163*t),
                            paint*(.83f+.2f*Sin(6*u)),.03f,t,Joint.Hem);
                    });
            }
            if(Spell)
                Grid(16,22,(u,t)=>{
                    float x=(u-.5f)*(115+86*t);
                    Vertex(P(x,541+t*(791-66*u),113+105*t+8*Cos(PI*u*4)),UV(510+132*u,726+570*t),
                        paint,.04f,SmoothStep(0,1,t),Joint.Hem);
                });
        }

        void Leg(int s)
        {
            joint=s==1?Joint.RightThigh:Joint.LeftThigh;
            float w=Pick(105,72,64,79);
            float px=Pick(365,654,316,381);
            Profile(22,(p,a)=>UV(px-p.x*.45f,Pick(994,1140,1432,1078)-p.y*Pick(.48f,.26f,.09f,.32f)),0,
                new(-49,36,46),new(0,w*.51f,w*.59f),new(153,w*.72f,w*.83f),new(282,w*.96f,w*.99f),
                new(337,w*1.04f,w),new(359,w*.89f,w*.91f),new(381,w*.93f,w*.97f),new(412,w*.69f,w*.72f),new(434,39,38));
            joint=s==1?Joint.RightShin:Joint.LeftShin;
            float boot=Pick(54,37,37,45);
            Profile(22,(p,a)=>UV(Pick(310,368,307,332)-.74f*p.x,Pick(1140,1132,1407,1141)-p.y*(Spell?.19f:.84f)),.14f,
                new(-45,w*.52f,w*.6f),new(-14,w*.82f,w*.86f),new(18,w*.91f,w*.92f),
                new(53,w*.69f,w*.8f),new(67,w*.78f,w*.72f),new(85,boot,boot+6),
                new(118,boot*1.15f,boot*1.18f),new(141,boot*1.21f,boot*1.24f),new(237,boot,boot+4),
                new(284,boot*.83f,boot*.92f),new(309,boot*.92f,boot*.95f),new(350,boot*.84f,boot));
            if(!Spell)
            {
                Band(132,boot*1.18f,boot*1.23f,3,trim);
                Band(303,boot*.92f,boot*.99f,3,trim);
                Grid(12,9,(u,t)=>{
                    float f=u*2-1;
                    float y=137+15*Abs(f)+t*(85-71*Abs(f));
                    Vertex(P(boot*f,y,boot*(1.36f-.54f*f*f)),UV(px-boot*f*.74f,Pick(1220,1258,0,1228)+(y-137)*.88f),paint,.48f);
                });
            }
            joint=s==1?Joint.RightFoot:Joint.LeftFoot;
            float width=Pick(52,36,39,43);
            Profile(22,(p,a)=>UV(Pick(289,344,302,312)-p.x*.83f,Clamp(1449-p.y,1399,1510)),.14f,
                new(-53,width*.8f,width),new(-19,width*.92f,width*1.13f),new(14,width,74,27),
                new(36,width,91,43),new(51,width,94,44),new(67,width*.98f,94,44),new(71,1,2,44));
            Band(62,width,93,3,trim,44);
        }

        void Arm(int s)
        {
            joint=s==1?Joint.RightArm:Joint.LeftArm;
            if(Body)
            {
                Profile(28,(p,a)=>UV(358-p.x*.68f+Min(0,p.y)*.29f,Max(312,337-p.y*.91f)),0,
                    new(-63,16,17),new(-49,63,59),new(-13,80,84),new(25,81,82),new(61,68,69),
                    new(113,70,79,9),new(162,63,74,8),new(193,55,58),new(223,48,49),new(244,23,23));
                Oval(P(7*s,93,24),new(53,89,62),paint,0,20,12,p=>UV(349-p.x*.61f+p.y*.27f,354-p.y*.78f));
            }
            else
            {
                Profile(22,(p,a)=>UV(Pick(0,451,430,374)-p.x*.51f+p.y*.24f,365-p.y*.74f),0,
                    new(-42,32,42),new(1,58,68),new(68,56,61),new(117,49,54),new(174,61,69),
                    new(191,68,77),new(207,59,69),new(230,68,74),new(253,39,44));
                // The shoulders flare above the softer sleeves.
                Grid(26,9,(u,t)=>{
                    float a=u*2*PI;
                    float width=Lerp(20,Seal?104:78,Sqrt(t));
                    float y=-55+t*Pick(0,142,169,203)+18*Cos(a*3)*t;
                    float px=Pick(0,511,424,396)-41*Sin(a);
                    float py=Pick(0,322,304,313)+t*Pick(0,55,93,119);
                    Vertex(P(width*Sin(a),y,width*Cos(a)),UV(px,py),paint*(t==1?1.51f:1),.05f);
                });
            }
            joint=s==1?Joint.RightForearm:Joint.LeftForearm;
            if(Body)
            {
                Profile(24,(p,a)=>UV(276-p.x*.72f,503-p.y*.93f),.2f,
                    new(-35,40,40),new(0,56,62),new(36,63,65),new(65,60,64),new(107,53,57),
                    new(167,42,44),new(194,45,46),new(223,39,41),new(242,37,41));
                Band(58,61,65,5,bronze);
                Band(174,44,46,4,bronze);
            }
            else if(Sword)
            {
                Profile(22,(p,a)=>UV(386+p.y*.26f-p.x*.58f,528-p.y*.81f),.12f,
                    new(-32,45,55),new(9,56,63),new(37,48,51),new(65,32,37),new(91,35,37),
                    new(144,28,34),new(196,23,24),new(212,26,25),new(249,22,21));
                Band(65,34,38,3,trim);
                Band(218,26,25,3,trim);
            }
            else
            {
                Profile(20,(p,a)=>UV(Spell?437-p.x*.47f:319-p.x*.42f,Spell?496-p.y*.38f:506-p.y*.24f),0,
                    new(-45,52,54),new(24,68,66),new(130,62,68),new(184,49,52),new(190,40,44),new(228,25,25));
                Band(182,49,52,4,Spell?jade:ink);
                Profile(18,(p,a)=>UV(Spell?524-p.x*.33f:246-p.x*.52f,Spell?428-p.y*.024f:644-p.y*.038f),0,
                    new(190,35,39),new(211,29,30),new(230,24,24));
                // Hanging cuffs blend from the moving forearm to a vertical fold under the wrist.
                joint=s==1?Joint.RightCuff:Joint.LeftCuff;
                for(int layer=0;layer<2;layer++)
                    Grid(26,15,(u,t)=>{
                        float a=u*2*PI;
                        float opening=layer==0?1:.78f;
                        float radius=(62+35*Sin(PI*t))*opening;
                        float down=Pick(0,0,407,255)*t+10*Sin(a*3+t);
                        float width=radius*(.72f+.12f*Sin(5*a+3*t));
                        var p=P(width*Sin(a)+s*48*t,down+12*Sin(3*a+t),-t*134+(radius+8)*Cos(a));
                        float px=Spell?417-133*t+53*Sin(a):344-55*t+33*Sin(a);
                        float py=Spell?473+255*t:491+85*t;
                        if(layer==1) px=Spell?504-186*t:358-73*t;
                        if(Cos(a)>.64f)
                        {
                            px=Spell?388-79*t+53*Sin(a):306-22*t+36*Sin(a);
                            py=Spell?521+218*t:527+39*t;
                        }
                        float fold=.83f+.18f*Cos(5*a+2*t);
                        Vertex(p,UV(px,py),paint*fold*(layer==0?.93f:1.13f));
                    });
            }
        }


        void Hand(int s)
        {
            joint=s==1?Joint.RightHand:Joint.LeftHand;
            if(Body)
            {
                Oval(P(0,-5,0),new(54,56,52),paint,0,20,12,p=>UV(284-.86f*p.x,740-p.y*.85f));
                for(int i=0;i<4;i++)
                    Oval(P(s*(i*19-27),19,33),new(12,23,15),paint,0,12,7,p=>UV(284-p.x*.91f,732-p.y*.78f));
                Oval(P(-s*36,1,32),new(19,35,17),paint,0,14,9,p=>UV(286-p.x*.83f,735-p.y));
                return;
            }
            Oval(P(0,0,0),new(26,34,20),flesh*.9f,0,18,11);
            Cord(flesh,0,9,P(-s*17,-13,0),P(-s*29,7,12),P(-s*17,24,20));
            for(int i=0;i<4;i++)
            {
                float x=s*(i*11-16);
                if(s==1 && (Sword || Seal))
                    Cord(flesh,0,6,P(-21,i*12-15,5),P(-15,i*12-16,20),P(9,i*12-16,20),P(15,i*12-16,8));
                else if(Spell && s==1 && i<2)
                    Sweep(flesh,0,t=>7-2*t,P(x,8,4),P(x,46,6),P(x,70,9),P(x,86,12));
                else if(Spell && s==-1)
                    Cord(flesh,0,6,P(x,11,7),P(x*1.25f,-2,23),P(x*1.48f,-29,18));
                else if(Seal || Spell && s==1)
                    Cord(flesh,0,6,P(x,14,4),P(x,30,17),P(x,11,25));
                else
                    Sweep(flesh,0,t=>7-2*t,P(x,12,5),P(x,37,7),P(x,56-Abs(x)*.39f,1),P(x,73-Abs(x)*.55f,-13));
            }
        }

        void Longsword()
        {
            joint=Joint.RightHand;
            Profile(16,(p,a)=>UV(331-p.x*.61f+p.y*.52f,763-p.y*.74f),.16f,
                new(-97,16,16),new(-85,13,13),new(42,13,13),new(53,17,17));
            Oval(P(0,-92,0),new(17,17,17),silver,.8f);
            Oval(P(0,59,0),new(42,13,38),paint,.85f,20,10,p=>UV(296-p.x*.59f,818-(p.y+59)*.54f));
            Band(57,41,38,2,silver);
            for(int side=-1;side<=1;side+=2)
                Grid(8,18,(u,t)=>{
                    float x=2*u-1, w=(1-Pow(t,7))*17;
                    var p=P(x*w,67+t*528,side*(1-Abs(x))*6*(1-t*t));
                    Vertex(p,UV(281-251*t-x*w*.62f,839+396*t-x*w*.37f),paint*(Abs(x)>.85f?1.72f:1.15f),.86f);
                });
        }

        void Disc()
        {
            joint=Joint.LeftHand;
            // Open centre, gilt inner and outer rims and four compass studs.
            for(int side=-1;side<=1;side+=2)
                Grid(48,8,(u,t)=>{
                    float a=2*PI*u, r=Lerp(18,70,t);
                    float x=r*Sin(a), y=r*Cos(a);
                    Vertex(P(x,-89+y,side*(7+5*Sin(PI*t))),UV(789-x*.94f,417+y*.94f),paint,.3f);
                });
            foreach(float r in new[]{18f,69f})
                Grid(48,9,(u,t)=>{
                    float a=2*PI*u, b=2*PI*t;
                    Vertex(P((r+3*Cos(b))*Sin(a),-89+(r+3*Cos(b))*Cos(a),9*Sin(b)),Vector2.zero,bronze,.86f);
                });
            for(int i=0;i<4;i++)
            {
                float a=i*PI*.5f;
                Oval(P(64*Sin(a),-89+64*Cos(a),9),new(13,13,9),paint,.69f,12,8,
                    p=>UV(789-p.x*.89f,417+(-p.y+89)*.9f));
            }
        }

        void Pouch()
        {
            Profile(24,(p,a)=>UV(424-(p.x-124)*.78f,-p.y),.08f,
                new(636,49,38,87,124),new(652,65,43,88,124),new(704,65,41,88,124),
                new(750,59,41,89,124),new(753,4,4,89,124));
            Oval(P(125,676,128),new(57,33,12),paint,.08f,20,9,p=>UV(429-(p.x-125)*.77f,-p.y));
            Oval(P(124,712,139),new(10,12,6),bronze,.72f);
            for(int j=-1;j<=1;j++)
                Grid(4,6,(u,t)=>{
                    float x=124+(u-.5f)*27+29*j;
                    Vertex(P(x,596+t*53+3*j,98+8*t),UV(448+22*u,596+43*t),paint);
                });
        }

        void Tools()
        {
            joint=Joint.RightHand;
            Cord(new(.116f,.049f,.03f),.42f,7,P(0,-106,0),P(0,88,0));
            Band(-87,8,8,3,bronze);
            Band(78,8,8,3,bronze);
            Sweep(silk,0,t=>Lerp(9,13,t),P(0,84,0),P(0,98,0));
            Sweep(ink,0,t=>13*(1-t),P(0,98,0),P(-1,109,0),P(-4,138,0));
            joint=Joint.LeftHand;
            Grid(10,18,(u,t)=>{
                float x=26-52*u;
                Vertex(P(x,-146+130*t,5+4*Sin(t*PI)),UV(721+48*u-29*t,203+10*u+121*t),paint*1.24f,.08f);
            });
        }
    }
}
