using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    // +Z is the muzzle direction. Fur samples use the original 1254 px painting, top left origin.
    internal sealed class FoxGeometry
    {
        internal const float Unit = .00216f;
        internal const int Body = 0, Head = 1, Legs = 2, Tails = 10, Count = 16;
        internal static readonly Vector3 Spine = new(0, 363, 0), Neck = new(0, 372, 293);
        internal static readonly Vector3 TailRoot = new(0, 413, -255);
        internal static readonly Vector3 UpperTailBend = new(4, 763, -223);

        internal static void Leg(int i, out Vector3 hip, out Vector3 bend, out Vector3 paw)
        {
            int s = i % 2 == 0 ? 1 : -1;
            bool front = i < 2;
            hip = front ? new(105*s, 357, 179) : new(89*s, 384, -202);
            bend = front ? new(154*s, 179, 121) : new(114*s, 169, -341);
            paw = front ? new(178*s, 41, 267+23*s) : new(135*s, 38, -294+18*s);
        }

        const int Capacity = 19000;
        readonly List<Vector3> positions = new(Capacity);
        readonly List<Vector2> uv = new(Capacity);
        readonly List<Color> colors = new(Capacity);
        readonly List<BoneWeight> weights = new(Capacity);
        readonly List<int> indices = new(93000);
        static readonly Color dark = new(.016f,.009f,.013f);
        static readonly Color fur = new(1.22f,1.14f,1.11f);
        int bone;

        void Point(Vector3 p, float x, float y, Color tint, float gloss=0, float mix=0, int other=Body)
        {
            positions.Add(p*Unit);
            uv.Add(x==0 ? Vector2.zero : new Vector2(x/1254,1-y/1254));
            tint.a=gloss;
            colors.Add(tint);
            weights.Add(new BoneWeight {boneIndex0=bone,weight0=1-mix,boneIndex1=other,weight1=mix});
        }

        // Share the first and last edge of closed rings so the normals blend across the join.
        void Surface(int width,int height,Action<float,float> vertex,bool closed=true)
        {
            int start=positions.Count;
            int stride=closed?width:width+1;
            for(int j=0;j<=height;j++)
            for(int i=0;i<stride;i++)
            {
                vertex((float)i/width,(float)j/height);
                if(j==0 || i==width) continue;
                int a=start+(j-1)*stride+i,b=a+(i+1==stride?1-stride:1);
                indices.Add(a); indices.Add(a+stride); indices.Add(b+stride);
                indices.Add(a); indices.Add(b+stride); indices.Add(b);
            }
        }

        void Oval(Vector3 center,Vector3 size,Color c,float gloss=0,int n=10,int rings=6)
        {
            Surface(n,rings,(u,t)=>{
                float a=u*2*PI,b=t*PI;
                Vector3 p=center+Vector3.Scale(size,new Vector3(Sin(a)*Sin(b),Cos(b),Cos(a)*Sin(b)));
                Point(p,0,0,c,gloss);
            });
        }

        // Transport a cross section along the curve to keep the painted locks aligned through bends.
        static Vector4 Curve(Vector4[] path,float t)
        {
            float k=Clamp01(t)*(path.Length-1);
            int i=Min((int)k,path.Length-2);
            k-=i;
            var a=path[Max(0,i-1)]; var b=path[i]; var c=path[i+1]; var d=path[Min(i+2,path.Length-1)];
            return b+.5f*k*(c-a+k*(2*a-5*b+4*c-d+k*(3*(b-c)+d-a)));
        }
        void Sweep(int sides,int length,float flat,Action<Vector3,float,float,float> add, params Vector4[] path)
        {
            Vector3 cross=Vector3.zero,up=Vector3.zero;
            Vector4 center=default;
            Surface(sides,length,(u,t)=>{
                if(u==0)
                {
                    center=Curve(path,t);
                    Vector3 axis=((Vector3)(Curve(path,t+.01f)-Curve(path,t-.01f))).normalized;
                    if(t==0) cross=Abs(axis.x)<.87f?Vector3.right:Vector3.forward;
                    up=Vector3.Cross(axis,cross).normalized;
                    cross=Vector3.Cross(up,axis);
                }
                float a=2*PI*u;
                add((Vector3)center+Max(.1f,center.w)*(cross*Cos(a)+flat*up*Sin(a)),t,Cos(a),Sin(a));
            });
        }
        void Lock(Vector3 root,Vector3 tip,float radius,bool white=false,int sample=0)
        {
            float curl=Sin(tip.y*.073f+tip.z*.04f);
            var outwards=new Vector3(Sign(root.x)*.52f,-.42f+.23f*curl,.12f);
            var crown=Vector3.Lerp(root,tip,.38f)+outwards*radius;
            var bend=Vector3.Lerp(root,tip,.76f)+new Vector3(.18f*Sign(root.x),-.48f,.15f)*radius;
            Sweep(8,5,.73f,(p,t,c,s)=>{
                float x=white?882-t*73:743+t*61;
                float y=white?861-45*t:641+23*t;
                Point(p,x+c*15+sample,y+s*15+curl*9,fur*(.85f+.31f*t+.06f*c));
            },new(root.x,root.y,root.z,radius*.7f),new(crown.x,crown.y,crown.z,radius),
                new(bend.x,bend.y,bend.z,radius*.51f),new(tip.x,tip.y,tip.z,0));
        }

        internal Mesh Build()
        {
            Torso();
            Face();
            for(int i=0;i<4;i++) Limb(i);
            for(int i=0;i<3;i++) Tail(i);
            var mesh=new Mesh { name="Three-tailed red fox" };
            mesh.SetVertices(positions);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var bind=new Matrix4x4[Count];
            for(int i=0;i<Count;i++) bind[i]=Matrix4x4.identity;
            mesh.bindposes=bind;
            mesh.boneWeights=weights.ToArray();
            return mesh;
        }

        void Torso()
        {
            bone=Body;
            Sweep(24,26,1.07f,(p,t,c,s)=>{
                float x=Lerp(529,911,t);
                float y=593+106*t-69*s+12*Cos(4*t);
                Point(p,x,y,fur,0,SmoothStep(0,1,InverseLerp(.76f,1,t)),Head);
            },new(0,398,-351,1),new(0,392,-248,134),new(0,408,-144,128),new(0,402,-35,118),
                new(0,368,98,134),new(0,364,185,169),new(0,360,256,156),new(0,346,347,118),new(0,352,419,1));
            // White chest ruff and swept guard hairs along the haunches.
            Sweep(18,12,.87f,(p,t,c,s)=>Point(p,854+34*c,822+63*t+15*s,fur),
                new(0,378,246,100),new(0,289,256,151),new(0,207,237,86),new(0,165,198,3));
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<6;j++)
                {
                    float a=j*.55f;
                    Lock(new(side*(94+16*Sin(a)),367-j*22,285-j*5),
                        new(side*(191-j*15+22*Sin(3*a)),280-j*27,132-j*15+32*Cos(4*a)),45+j,true,-10);
                    Lock(new(side*(102-4*j),420-j*13,249-j*33),
                        new(side*(177-j*10),476-j*21+13*Sin(a*4),111-j*40),43,false,j*5);
                }
                for(int j=0;j<4;j++)
                    Lock(new(side*(57+7*j),394-22*j,-243),new(side*(99+j*7),333-j*25,-362-16*Sin(j*2)),27,j>1);
                for(int j=0;j<3;j++)
                    Lock(new(side*(81+j*13),442-22*j,-123),new(side*(154+18*j),415-36*j,-278-14*j),41,false,10*j);
            }
            for(int j=0;j<6;j++)
                Lock(new(0,463+23*Sin(j*.7f),344-j*51),new(0,556-8*j+14*Sin(j*3),212-j*49),42);
            for(int j=-2;j<=2;j++)
                Lock(new(j*37,267,299),new(j*57,112+Abs(j)*19,210+11*j),36,true);
        }

        void Face()
        {
            bone=Head;
            // The face narrows twice, at the eye sockets and at the bridge of the nose.
            // Each row carries a painted centerline and the corresponding span on the near cheek.
            (float y,float width,float depth,float center,float px,float py,float span)[] rows={
                (500,1,1,332,1030,770,5),(483,69,69,348,1041,790,69),
                (454,105,96,355,1060,819,99),(419,123,116,359,1072,850,108),
                (382,128,126,365,1081,884,117),(360,122,127,370,1085,904,113),
                (340,120,118,381,1088,923,106),(319,114,110,385,1091,939,99),
                (298,89,106,403,1095,953,92),(275,60,94,438,1099,971,68),
                (254,39,72,483,1101,989,49),(238,31,53,503,1101,1000,39),
                (218,24,34,506,1097,1004,30),(212,1,1,506,1092,1008,1)};
            var skull=new Vector4[rows.Length];
            for(int j=0;j<rows.Length;j++)
            {
                var r=rows[j];
                skull[j]=new(r.width,r.y,r.center,r.depth);
            }
            Surface(44,2*(rows.Length-1),(u,t)=>{
                var profile=Curve(skull,t);
                float row=t*(rows.Length-1);
                int k=Min((int)row,rows.Length-2);
                var r=rows[k]; var next=rows[k+1];
                float a=(u-.5f)*2*PI,c=Sin(a),f=Cos(a);
                float side=Abs(c);
                float socket=Exp(-Pow((profile.y-338)/18,2)-Pow((side-.43f)/.22f,2));
                var p=new Vector3(profile.x*c,profile.y,profile.z+profile.w*f-5*socket*Max(f,0));
                float back=SmoothStep(0,1,InverseLerp(.67f,.16f,f));
                float x=Lerp(r.px-r.span*side,next.px-next.span*side,row-k);
                float y=Lerp(r.py,next.py,row-k);
                Point(p,Lerp(x,860+24*c,back),Lerp(y,631+t*100+18*f,back),fur*(1+.25f*socket));
            });
            Sweep(14,7,.38f,(p,t,c,b)=>Point(p,866+16*c,833+25*t+12*b,fur*.8f),
                new(0,259,399,24),new(0,241,453,46),new(0,223,505,35),new(0,226,547,2));
            Oval(new(0,245,555),new(22,16,15),dark,.32f,16,7);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(new(s*11,245,566),new(5,4,3),Color.black);
                Sweep(6,9,1,(p,t,c,b)=>Point(p,0,0,new(.047f,.022f,.022f)),
                    new(s*57,258,445,0),new(s*45,247,469,1.65f),new(s*33,233,504,1.35f),
                    new(s*23,231,539,1.1f),new(s*3,232,555,.2f));
                // Deep triangular pinnae with dark rims and lighter recessed fur.
                Surface(20,14,(u,t)=>{
                    float a=(u-.5f)*2*PI,c=Sin(a),f=Cos(a);
                    float w=56*Pow(1-t,.71f);
                    float x=s*(83+79*t+c*w+6*Sin(t*PI));
                    float y=409+193*t-8*c*(1-t);
                    float z=372-75*t+w*(.76f*f-.68f*Max(0,f*f*f)-.18f*c);
                    float px=952-60*t-c*(47-46*t),py=845-144*t+15*c;
                    if(f<0) { px=860+24*c; py=649+43*t; }
                    Point(new(x,y,z),px,py,fur*(f<0?.73f:1.14f));
                });
                Sweep(6,12,1,(p,t,c,b)=>Point(p,0,0,dark*(1+.42f*b),.07f),
                    new(s*131,414,374,4),new(s*153,474,348,4),new(s*161,537,325,3.3f),new(s*162,601,297,0));
                for(int j=0;j<3;j++)
                    Sweep(6,5,.54f,(p,t,c,b)=>Point(p,963-33*t+7*c,836-55*t+6*b,fur*(.91f+.33f*t)),
                        new(s*(82+12*j),423+8*j,383-5*j,8),new(s*(107+9*j),452+10*j,377-5*j,12),
                        new(s*(132+6*j),463+19*j,373-10*j,0));
                Sweep(10,7,.83f,(p,t,c,b)=>Point(p,904-95*t+9*c,881-62*t+30*b,fur),
                    new(77*s,316,415,21),new(112*s,319,361,56),new(148*s,303,292,46),new(186*s,278,239,2));
                for(int j=0;j<4;j++)
                {
                    Lock(new(s*82,368-15*j,423),new(s*(168+11*j+17*Sin(j*2)),417-j*34,296-27*j),37,j>0);
                    Lock(new(s*70,319-12*j,430),new(s*(172-8*j+15*Cos(j*2)),339-42*j,302-16*j),36,true,-10);
                }
                for(int j=0;j<3;j++)
                    Lock(new(s*62,450-j*20,377),new(s*(69+22*j),529-j*17,254-j*10),26);
                // Raised almond-shaped eyes follow the slant of the original lids.
                Surface(16,7,(u,v)=>{
                    float x=24+52*u, h=Sin(u*PI);
                    float y=325+30*u+13*h*(2*v-1);
                    float z=501-117*(1-Sqrt(1-Pow(x/120,2)))+5*h*Sin(v*PI);
                    Point(new(s*x,y,z),1060-47*u,938-29*u-12*h*(2*v-1),new Color(1.65f,1.45f,1.32f),.22f);
                },false);
                Sweep(6,10,1,(p,t,c,b)=>Point(p,0,0,dark),
                    new(23*s,324,499,.3f),new(40*s,346,497,2.1f),new(67*s,357,482,2.7f),new(88*s,369,466,0));
                Oval(new(s*47,342,497),new(2.4f,2.4f,1.7f),new(1.7f,1.24f,.67f),.5f,6,4);
                for(int j=0;j<3;j++)
                {
                    float h=246-6*j;
                    Sweep(5,6,1,(p,t,c,b)=>Point(p,0,0,new(.44f,.38f,.39f)),
                        new(23*s,h,532-j*4,1.5f),new(70*s,h+9,536-j*9,1.05f),new((143-9*j)*s,h-9*j,502-j*16,0));
                }
            }
        }

        void Limb(int i)
        {
            Leg(i,out var hip,out var hock,out var paw);
            bool front=i<2;
            int s=i%2==0?1:-1;
            bone=Legs+2*i;
            Vector3 elbow=Vector3.Lerp(hip,hock,.56f)+Vector3.forward*(front?-20:58);
            Sweep(16,20,1.03f,(p,t,c,b)=>{
                float x=front?Lerp(778,718,t*2.5f)+55*Clamp01((t-.4f)/.5f)
                    :t<.48f?Lerp(559,502,t/.48f):Lerp(502,342,Sin(InverseLerp(.48f,1,t)*PI*.5f));
                float y=front?770+345*t:t<.48f?Lerp(571,719,t/.48f):Lerp(719,896,InverseLerp(.48f,1,t));
                if(!front) x-=26*Exp(-Pow((t-.681f)/.088f,2));
                float shade=1-.26f*SmoothStep(0,1,InverseLerp(.55f,.85f,t));
                // Mirror the painted haunch on both sides. Keep its pale fringe on the inside.
                float across=front?c:-s*c;
                Point(p,x+Lerp(37,14,InverseLerp(.38f,.66f,t))*across,y+12*b,fur*shade,0,
                    SmoothStep(0,1,InverseLerp(.53f,.79f,t)),bone+1);
            },new(hip.x*.58f,hip.y+104,hip.z,14),new(hip.x*.97f,hip.y,hip.z,front?83:96),
                new(elbow.x,elbow.y,elbow.z,front?65:83),new(hock.x,hock.y,hock.z,front?46:43),
                new(paw.x,paw.y+50,paw.z-25,35),new(paw.x,paw.y,paw.z,37));
            for(int j=0;j<3;j++)
                Lock(new(elbow.x,elbow.y+28*j,elbow.z-31),
                    new(s*(169-j*7),elbow.y+39*j-27,elbow.z-109-11*j),23,front?j==0:j==2);
            bone++;
            Sweep(14,8,.65f,(p,t,c,b)=>Point(p,771+29*t+20*c,1103+72*t+7*b,fur),
                new(paw.x,paw.y+11,paw.z-48,2),new(paw.x,paw.y,paw.z,50),new(paw.x,33,paw.z+35,56),
                new(paw.x,29,paw.z+68,2));
            for(int j=-1;j<=1;j++)
            {
                float x=paw.x+38*j,z=paw.z+62-Abs(j)*12;
                Sweep(10,6,1.07f,(p,t,c,b)=>Point(p,819+15*c,1152+44*t+8*b,fur*(.84f+.14f*b)),
                    new(x-9*j,36,z-39,13),new(x,28,z,24),new(x+2*j,23,z+24,16),new(x+3*j,20,z+31,1));
                Sweep(8,4,1,(p,t,c,b)=>Point(p,0,0,new Color(.077f,.049f,.061f)*(.88f+.42f*b),.35f),
                    new(x,29,z+16,10),new(x+3*j,23,z+34,8),new(x+6*j,4,z+45,0));
            }
        }

        void Tail(int i)
        {
            bone=Tails+2*i;
            Vector4[] spine=i switch {
                0=>new Vector4[]{new(0,402,-234,53),new(94,448,-372,89),new(209,510,-501,123),
                    new(366,474,-616,125),new(430,399,-687,109),new(475,307,-765,69),new(571,264,-832,0)},
                1=>new Vector4[]{new(0,413,-235,51),new(-96,492,-351,83),new(-158,610,-497,109),
                    new(-229,621,-670,120),new(-298,566,-833,103),new(-345,495,-933,68),new(-371,522,-1052,0)},
                _=>new Vector4[]{new(0,419,-222,54),new(0,534,-275,89),new(15,665,-194,133),
                    new(UpperTailBend.x,UpperTailBend.y,UpperTailBend.z,135),
                    new(-28,819,-325,115),new(-70,846,-446,77),new(-93,906,-562,0)}
            };
            // XY follows the painted fur. ZW spans each cross section of the matching tail.
            Vector4[] paint=i switch {
                0=>new Vector4[]{new(511,501,2,32),new(418,517,12,54),new(302,524,18,76),
                    new(209,566,48,65),new(169,666,61,36),new(141,744,33,14),new(86,805,0,0)},
                1=>new Vector4[]{new(515,468,7,24),new(448,387,46,-25),new(367,312,20,-64),
                    new(265,277,9,-59),new(201,306,36,-31),new(152,364,19,-21),new(103,367,0,0)},
                _=>new Vector4[]{new(547,462,21,14),new(639,389,33,50),new(700,301,79,26),
                    new(681,204,67,-40),new(586,150,10,-55),new(472,132,10,-38),new(401,73,0,0)}
            };
            void Paint(Vector3 p,float t,float across,float shade)
            {
                // Draw out the pale tips into a hook, with the longest guard hairs curving upward.
                float tip=InverseLerp(.77f,1,t);
                var hook=i switch {
                    0=>new Vector3(38,46,-78),1=>new Vector3(-13,54,-51),_=>new Vector3(8,19,-52)
                };
                p+=hook*(tip*tip);
                Vector4 sample=Curve(paint,t+.022f*Sin(PI*t)*Sin(7*across+9*t));
                Point(p,sample.x+sample.z*across,sample.y+sample.w*across,fur*shade,0,
                    SmoothStep(0,1,InverseLerp(.24f,.68f,t)),bone+1);
            }
            // Soft ridges spiral with the brush. Leave the shared base smooth where the three tails meet.
            Sweep(24,32,1.04f,(p,t,c,s)=>{
                Vector3 center=Curve(spine,t);
                float a=Atan2(s,c);
                float ridge=Sin(6*a+6*t+1.8f*Sin(5*t+i))+.36f*Cos(9*a-9*t);
                float shape=SmoothStep(0,1,t*3);
                p+=(p-center)*(.048f*ridge*shape);
                Paint(p,t,s,.96f+.06f*c+.065f*ridge*shape);
            },spine);
            for(int k=0;k<24;k++)
            {
                float start=.061f+.03f*k;
                float angle=k*2.4f+i;
                float length=.192f+.03f*Sin(angle*2);
                float width=(32+8*Sin(angle*3))*(1-.44f*InverseLerp(.59f,.76f,start));
                // Follow the bend at each control point, keeping the locks tangent to the tail.
                Vector4 Strand(float progress,float offset,float w)
                {
                    float t=start+length*progress;
                    float a=angle+.3f*Sin(PI*progress)-.21f*progress;
                    var dir=((Vector3)(Curve(spine,t+.01f)-Curve(spine,t-.01f))).normalized;
                    Vector3 side=Vector3.Cross(dir,Vector3.right).normalized;
                    Vector3 outwards=Cos(a)*side+Sin(a)*Vector3.Cross(dir,side);
                    var station=Curve(spine,t);
                    var p=(Vector3)station+outwards*(station.w*offset+progress*progress*(16+12*Cos(angle)));
                    return new(p.x,p.y,p.z,w);
                }
                Sweep(7,5,.57f,(p,t,c,s)=>Paint(p,start+length*t,.75f*Cos(angle)+.21f*c,.91f+t*.23f),
                    Strand(0,.69f,width*.65f),Strand(.34f,.88f,width),Strand(.7f,.98f,width*.56f),Strand(1,1.03f,0));
            }
        }
    }
}
