using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    internal sealed class JadeSnakeGeometry : WildernessGeometry
    {
        internal static readonly Vector3 Neck=new(0,844,90), Hinge=new(0,796,128), Mouth=new(0,734,368);
        static readonly Paint Belly=new(579,412,12,14,1.07f,.08f);
        static readonly Paint Horn=new(711,179,9,14,.94f,.24f);
        static readonly Paint Laurel=new(new Color(.026f,.164f,.12f),.16f);
        static readonly Paint Celadon=new(new Color(.21f,.54f,.37f),.19f);
        static readonly Paint Honey=new(new Color(.81f,.43f,.096f),.19f);
        static readonly Vector4[] Spine={
            At(Neck,74),new(0,860,-36,87),new(-40,774,-128,92),new(-45,650,-112,94),
            new(0,543,13,104),new(27,424,133,119),new(-28,303,212,128),
            new(-186,253,183,127),new(-297,153,23,123),new(-282,119,-159,116),
            new(-109,113,-290,111),new(147,111,-282,108),new(339,106,-113,104),
            new(360,104,117,101),new(235,100,282,97),new(25,96,325,93),
            new(-222,90,334,87),new(-431,85,262,81),new(-517,75,51,71),
            new(-491,70,-168,64),new(-402,66,-334,56),new(-286,67,-441,51),
            new(-155,78,-508,46),new(-69,88,-590,38),new(-91,84,-654,30),
            new(-165,73,-674,20),new(-194,69,-661,13),new(-201,68,-654,0)
        };
        internal static readonly int[] Keys={0,2,4,6,8,11,14,17,20,22,24};
        internal static Vector3 Anchor(int i)=>(Vector3)Spine[Keys[i]];

        // The belly follows the inside of the S, then rolls onto the ground under the coil.
        void Frame(float k,out Vector3 center,out Vector3 axis,out Vector3 right,out Vector3 down,out float radius)
        {
            var p=Curve(Spine,k);
            center=p; radius=Max(.1f,p.w);
            axis=((Vector3)(Curve(Spine,k+.01f)-Curve(Spine,k-.01f))).normalized;
            // Follow the belly normal while the body turns sideways into its first loop.
            // Projecting the sideways vector here would twist the scales where it meets the tangent.
            float roll=SmoothStep(0,1,InverseLerp(4,8,k));
            var underside=Vector3.Lerp(Vector3.forward,Vector3.down,roll);
            var across=Vector3.Lerp(Vector3.right,Vector3.Cross(underside,axis),SmoothStep(0,1,InverseLerp(3,4,k)));
            right=Vector3.ProjectOnPlane(across,axis).normalized;
            down=Vector3.Cross(axis,right);
        }
        void Weigh(float k,out int other,out float mix)
        {
            int j=0;
            while(j<Keys.Length-2 && k>Keys[j+1]) j++;
            bone=j; other=j+1;
            mix=InverseLerp(Keys[j],Keys[j+1],k);
        }
        // Use gentle relief in the coil itself. Both the pattern and the ivory belly
        // fade out before the end of the tail, where the taper is too narrow for scales.
        static Paint Coil(float k,float theta,out float profile)
        {
            float d=Cos(theta);
            float tip=SmoothStep(0,1,InverseLerp(17.5f,24,k));
            float relief=(1-tip)*Lerp(.42f,1,SmoothStep(0,1,InverseLerp(4,7,k)));
            float facet=.5f+.5f*Cos(4*theta)*Cos(PI*(k-5)*1.42f);
            float ripple=Sin(k*1.9f);
            float belly=SmoothStep(0,1,InverseLerp(.26f,.49f,d))*(1-tip);
            float line=Pow(Max(0,1-Abs(d-.34f)*5),2)*(1-tip);
            // Keep the ventral plates broad on the upright neck and soften the seam at each edge.
            float fold=Pow(.5f+.5f*Cos(k*PI*3.6f+1.6f*d),5);
            profile=1+relief*(facet-.45f)*.047f*(1-belly)-belly*fold*.032f;
            Color jade=Color.Lerp(new Color(.006f,.066f,.054f),new Color(.03f,.216f,.148f),.5f+.5f*d);
            jade*=1+relief*.57f*(facet-.5f)+.083f*ripple;
            // A broad, low-contrast jade marking follows the coil without outlined scales.
            float arc=Abs(Sin(theta));
            float stripe=Pow(.5f+.5f*Cos(PI*(k+arc*.62f)),6);
            jade+=new Color(.022f,.082f,.048f)*stripe*relief*(1-arc*.68f);
            jade=Color.Lerp(jade,new Color(.076f,.307f,.189f),tip*.74f);
            var pearl=new Color(.75f,.615f,.382f)*(1-.22f*fold);
            var color=Color.Lerp(jade,pearl,belly);
            return new Paint(Color.Lerp(color,new Color(.74f,.5f,.14f),.72f*line),.24f-.15f*belly);
        }
        // Map the domed scales onto the same curved surface and weights as the underlying coil.
        // This keeps their rims in contact with the skin when the tail sways.
        void ScaleAt(float station,float azimuth,float length,float width)
        {
            int sides=Compact?12:24;
            float speed=((Vector3)(Curve(Spine,station+.05f)-Curve(Spine,station-.05f))).magnitude*10;
            float along=Min(station<6.5f?.317f:.41f,length*.5f/Max(1,speed));
            float fade=SmoothStep(0,1,InverseLerp(18,24,station));
            var deep=new Color(.004f,.052f,.044f);
            var stone=Color.Lerp(new Color(.013f,.18f,.145f),new Color(.066f,.31f,.194f),fade);
            int Sample(float ring,float a,float height)
            {
                float v=Cos(a)*ring;
                float u=Sin(a)*ring*(1-.46f*v);
                float k=station+along*(v-.15f*u*u);
                float theta=PI-azimuth-width*u;
                Frame(k,out var p,out _,out var right,out var down,out var r);
                var basePaint=Coil(k,theta,out float profile);
                var normal=Sin(theta)*right+Cos(theta)*down;
                // A rounded keel and two sloping faces catch the light along the length of the scale.
                float keel=Pow(Max(0,1-Abs(u)*1.45f),3)*(1-ring);
                var position=p+normal*r*(profile+height*(.78f+.16f*v)+.022f*keel);
                var color=Color.Lerp(stone,deep,.52f*ring+.14f*u-.12f*v);
                color+=new Color(.048f,.148f,.106f)*keel;
                color+=new Color(.011f,.042f,.026f)*Max(0,1-Abs(ring-.52f)*3)*(.5f+.5f*Cos(6*a));
                if(ring>.9f)
                {
                    float gilt=SmoothStep(0,1,InverseLerp(-.28f,.83f,v))*(1-.64f*fade);
                    color=Color.Lerp(deep,new Color(.8f,.51f,.1f),gilt*(ring>.95f?.94f:.61f));
                }
                if(ring>=1) color=basePaint.tint;
                Weigh(k,out int other,out float mix);
                return Vertex(position,new Paint(color,.32f),0,0,1,other,mix);
            }
            int center=Sample(0,0,.084f);
            int rings=Compact?4:6;
            for(int j=0;j<rings;j++)
            {
                // Keep the inner edge of the gilding so the rim stays thin when zoomed out.
                int ring=Compact?(j<2?j+1:j+2):j;
                var (radial,lift)=ring switch {0=>(.22f,.082f),1=>(.52f,.073f),2=>(.82f,.05f),
                    3=>(.91f,.038f),4=>(.966f,.025f),_=>(1f,-.018f)};
                int first=center+1+j*sides;
                for(int i=0;i<sides;i++) Sample(radial,i*2*PI/sides,lift);
                if(j>0) Join(first-sides,sides);
                else for(int i=0;i<sides;i++) Tri(center,first+i,first+(i+1)%sides);
            }
        }

        void Scales()
        {
            // The raised S is tighter than the coil. Narrow its outer rows at the belly.
            for(int i=0;i<9;i++)
            {
                float k=.43f+.687f*i;
                float r=Curve(Spine,k).w;
                ScaleAt(k,0,1.33f*r,.44f);
                for(int s=-1;s<=1;s+=2)
                {
                    ScaleAt(k+.34f,.831f*s,1.14f*r,.36f);
                    if(i<8) ScaleAt(k+.06f,1.521f*s,1.02f*r,.315f);
                }
            }

            // Three staggered rows narrow to a single line before the smooth, rounded tip.
            for(int i=0;i<18;i++)
            {
                float k=6.65f+i*.98f;
                float r=Curve(Spine,k).w;
                ScaleAt(k,.055f*Sin(i*2.3f),1.47f*r,.49f);
                if(i>=15) continue;
                for(int s=-1;s<=1;s+=2)
                    ScaleAt(k+.47f,s*.96f,1.19f*r,.38f);
            }
        }

        protected override void Sculpt()
        {
            int sides=Compact?32:48, rows=Compact?162:288;
            for(int j=0;j<=rows;j++)
            {
                float k=j*(Spine.Length-1f)/rows;
                Frame(k,out var p,out _,out var right,out var down,out float radius);
                Weigh(k,out int other,out float mix);
                int start=0;
                for(int i=0;i<sides;i++)
                {
                    float theta=(2f*i/sides-1)*PI;
                    var paint=Coil(k,theta,out float profile);
                    var pos=p+radius*profile*(Sin(theta)*right+Cos(theta)*down);
                    int index=Vertex(pos,paint,0,0,1,other,mix);
                    if(i==0) start=index;
                }
                if(j!=0) Join(start-sides,sides);
            }

            Scales();
            Head();
        }

        // Keep both glints inside the curved pupil when viewed from above.
        void SoftEye(int s)
        {
            Vector3 center=new(s*98,826,226);
            Vector3 tilt=new(-16,58*s,5*s);
            Quaternion q=Quaternion.Euler(tilt);
            Vector3 AtEye(float x,float y,float z)=>center+q*new Vector3(x,y,z);
            Oval(center,new(36,28,14),new Color(.012f,.046f,.033f),24,12,tilt);
            Oval(AtEye(0,0,5),new(29,24,13),Honey,24,12,tilt);
            Oval(AtEye(0,2,11),new(22,21,11),new Paint(new Color(.012f,.025f,.024f),.08f),24,12,tilt);
            Oval(AtEye(-7,10,20),new(5,5,2.8f),Color.white*1.5f,8,5,tilt);
            Oval(AtEye(8,3,21),new(2.7f,2.7f,1.5f),new Color(.73f,1,.91f),7,4,tilt);
            Tube(Laurel,10,14,.78f,At(AtEye(-35*s,1,1),1),At(AtEye(-22*s,21,4),6),
                At(AtEye(9*s,27,5),6),At(AtEye(38*s,12,0),0));
            Tube(Celadon,10,13,.7f,At(AtEye(-31*s,-9,1),0),At(AtEye(0,-27,3),4),At(AtEye(34*s,-10,2),0));
        }

        // Draw the cheek and brow markings in the local cross section of the muzzle.
        void Crown()
        {
            Vector4[] profile={new(0,850,7,0),new(0,839,97,119),new(0,820,169,126),
                new(0,798,265,95),new(0,772,349,75),new(0,756,389,0)};
            int rows=Compact?28:48, sides=Compact?36:64;
            for(int j=0;j<=rows;j++)
            {
                float k=5f*j/rows;
                Vector4 p=Curve(profile,k);
                Vector3 forward=((Vector3)(Curve(profile,k+.01f)-Curve(profile,k-.01f))).normalized;
                var up=Vector3.Cross(forward,Vector3.right);
                int start=0;
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*PI/sides;
                    float x=Sin(a),y=Cos(a);
                    float lane=Abs(x);
                    float brow=.24f+.38f*SmoothStep(0,1,InverseLerp(3.95f,1.4f,k));
                    float mask=SmoothStep(0,1,InverseLerp(4.46f,3.9f,k))*SmoothStep(0,1,InverseLerp(.3f,1.2f,k));
                    var color=Color.Lerp(new Color(.013f,.074f,.059f),new Color(.055f,.251f,.166f),.5f+.5f*y);
                    if(y>0)
                    {
                        float band=SmoothStep(1,0,Abs(lane-brow)*4);
                        color=Color.Lerp(color,new Color(.007f,.052f,.047f),band*mask);
                        color+=new Color(.055f,.116f,.06f)*mask*Max(0,1-6*lane);
                    }
                    color=Color.Lerp(color,new Color(.28f,.46f,.235f),SmoothStep(0,1,InverseLerp(.06f,-.49f,y)));
                    int index=Vertex((Vector3)p+Max(.12f,p.w)*(x*Vector3.right+.76f*y*up),new Paint(color,.27f));
                    if(i==0) start=index;
                }
                if(j>0) Join(start-sides,sides);
            }
        }

        void Head()
        {
            bone=0;
            Crown();
            Tube(Belly,28,18,.43f,new(0,786,74,0),new(0,783,154,114),new(0,753,255,96),
                new(0,741,350,62),new(0,741,388,0));
            for(int s=-1;s<=1;s+=2)
            {
                SoftEye(s);
                Oval(new(s*35,791,369),new(12,8,15),Laurel,12,8,new(22,23*s,0));
                Oval(new(s*36,797,371),new(7,5,10),new Color(.005f,.033f,.023f),10,6,new(22,23*s,0));
                Tube(Laurel,12,10,.83f,new(57*s,850,269,2),new(80*s,866,212,10),
                    new(110*s,875,132,15),new(135*s,880,64,0));
                Tube(Honey,8,17,1,new(9*s,832,329,1),new(25*s,855,293,3.6f),
                    new(47*s,884,230,4),new(60*s,910,157,3.5f),new(77*s,914,99,0));
                Tube(Laurel,9,13,.7f,new(30*s,762,357,0),new(68*s,774,315,4),
                    new(98*s,788,236,7),new(112*s,809,149,2));
                Tube(Horn,22,26,.8f,new(87*s,851,171,17),new(122*s,901,97,31),
                    new(154*s,956,-14,23),new(169*s,982,-82,14),new(176*s,1019,-119,0));
                for(int j=0;j<3;j++)
                {
                    var tilt=new Vector3(-9+12*j,s*(32+6*j),-12*s);
                    Vector3 cheek=new((110+6*j)*s,805+27*j,130-11*j);
                    Oval(cheek,new(16,19,50),new Paint(new Color(.02f,.135f+.03f*j,.1f),.25f),14,8,tilt);
                }
            }
            Tube(Horn,20,22,1,new(0,900,132,18),new(0,946,74,23),new(0,1012,-18,0));
            Oval(new(0,888,233),new(23,10,41),Honey,20,12,new(26,0,0));
            Oval(new(0,894,235),new(18,11,34),new Paint(new Color(.02f,.34f,.207f),.87f),20,12,new(26,0,0));
            // Light rolls across the cabochon on the brow as the head tilts.
            Oval(new(-6,904,236),new(3.5f,1.7f,8),new Color(.49f,.91f,.67f),12,8,new(26,0,17));
            bone=Keys.Length;
            Oval(new(0,736,250),new(90,23,136),Ink,28,14,new(11,0,0));
            Oval(new(0,722,247),new(92,33,142),Belly,32,15,new(11,0,0));
            bone++;
            Tube(new Paint(new Color(.012f,.066f,.029f),.58f),9,17,1,At(Mouth,9),
                new(0,723,394,8),new(3,704,427,6),new(0,696,449,4));
            for(int s=-1;s<=1;s+=2)
                Tube(Honey,7,8,1,new(0,696,448,4),new(12*s,692,467,3),new(19*s,685,481,0));
            bone++;
            for(int s=-1;s<=1;s+=2)
                Tube(Ivory,10,8,1,new(s*48,752,313,16),new(s*49,705,315,10),new(s*48,673,298,0));
        }
    }
}
