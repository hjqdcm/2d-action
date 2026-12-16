using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    // Author in pixels of the 1024 x 1536 portrait. Local +X is the character's right.
    // Each rigid section is built in its joint space. Cloth blends between torso and hem.
    internal abstract class CultivatorGeometry
    {
        internal enum Joint { Chest, Head, Hips, Hem, Mantle, RightArm, RightForearm, LeftArm, LeftForearm,
            RightThigh, RightShin, RightFoot, LeftThigh, LeftShin, LeftFoot, Accessory, RightHand, LeftHand, RightCuff, LeftCuff, Count }
        internal const float Unit = 2.25f / 1475;
        readonly List<Vector3> positions = new(40000);
        readonly List<Color> colors = new(40000);
        readonly List<Vector2> texels = new(40000);
        readonly List<int> indices = new(210000);
        readonly List<BoneWeight> weights = new(40000);
        protected Joint joint;
        protected static readonly Color paint = Color.white, gold = new(1,.56f,.21f), darkGold = new(.48f,.205f,.081f),
            cord = new(.39f,.019f,.029f), hair = new(.037f,.021f,.026f), skin = new(.67f,.29f,.18f),
            ember = new(2.6f,.018f,.038f);
        protected static Vector3 P(float x,float down,float z) => new(x,-down,z);
        protected static Vector2 UV(float x,float y) => new(x/1024,1-y/1536);
        protected static Vector2 Portrait(Vector3 p) => UV(512-p.x, -p.y);
        protected static float Sq(float x) => x*x;

        protected void Vertex(Vector3 p, Vector2 uv, Color color, float metal=0, float blend=0, Joint other=Joint.Chest)
        {
            positions.Add(p*Unit);
            texels.Add(uv);
            // Alpha stores specularity. Values above one mark the emissive edge.
            color.a = metal;
            colors.Add(color);
            weights.Add(new BoneWeight { boneIndex0=(int)joint, weight0=1-blend, boneIndex1=(int)other, weight1=blend });
        }
        protected void Grid(int across,int down, Action<float,float> add)
        {
            int first = positions.Count;
            for (int j=0;j<=down;j++)
            for (int i=0;i<=across;i++)
            {
                add((float)i/across,(float)j/down);
                if (i==0 || j==0) continue;
                int d=first+j*(across+1)+i, a=d-across-2;
                indices.Add(a); indices.Add(d-1); indices.Add(d);
                indices.Add(a); indices.Add(d); indices.Add(a+1);
            }
        }
        // A lathed section with a custom profile and cylindrical or projected painted coordinates.
        protected readonly struct Row
        {
            public readonly float y, w, r, z, x;
            public Row(float y,float w,float r,float z=0,float x=0)
            { this.y=y; this.w=w; this.r=r; this.z=z; this.x=x; }
        }
        protected void Profile(int sides, Func<Vector3,float,Vector2> map, float metal, params Row[] rows)
        {
            Grid(sides,rows.Length-1,(u,v)=>{
                var row=rows[RoundToInt(v*(rows.Length-1))];
                float angle=(u-.5f)*2*PI;
                var p=P(row.x+row.w*Sin(angle),row.y,row.z+row.r*Cos(angle));
                Vertex(p,map(p,angle),paint,metal);
            });
        }
        protected void Oval(Vector3 center,Vector3 radii, Color c,float metal=0,int sides=12,int rings=7,
            Func<Vector3,Vector2> map=null)
        {
            Grid(sides,rings,(u,v)=>{
                float a=u*PI*2,b=v*PI;
                var p=center+Vector3.Scale(radii,new Vector3(Sin(a)*Sin(b),Cos(b),Cos(a)*Sin(b)));
                Vertex(p,map==null?Vector2.zero:map(p),c,metal);
            });
        }
        protected void Cord(Color c,float metal,float radius,params Vector3[] path)
            => Sweep(c,metal,t=>radius,path);
        protected void Sweep(Color c,float metal,Func<float,float> radius,params Vector3[] path)
        {
            Vector3 x=Vector3.zero,y=Vector3.zero;
            Grid(8,path.Length-1,(u,v)=>{
                int i=RoundToInt(v*(path.Length-1));
                if (u==0)
                {
                    var tangent=(path[Min(i+1,path.Length-1)]-path[Max(i-1,0)]).normalized;
                    if(i==0) x=Abs(tangent.z)<.9f?Vector3.forward:Vector3.right;
                    y=Vector3.Cross(x,tangent).normalized;
                    x=Vector3.Cross(tangent,y).normalized;
                }
                Vertex(path[i]+radius(v)*(x*Cos(u*2*PI)+y*Sin(u*2*PI)),Vector2.zero,c,metal);
            });
        }
        protected void Band(float down,float width,float depth,float thickness,Color c,float z=0,float x=0)
        {
            Grid(24,5,(u,v)=>{
                float a=u*2*PI, b=v*2*PI;
                Vertex(P(x+Sin(a)*(width+Cos(b)*thickness),down+Sin(b)*thickness,z+Cos(a)*(depth+Cos(b)*thickness)),
                    Vector2.zero,c,c==cord?0:.8f);
            });
        }

        protected Mesh Finish(string name, bool wideSleeves=false)
        {
            var mesh=new Mesh { name=name };
            mesh.SetVertices(positions);
            mesh.SetUVs(0,texels);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var bind=new Matrix4x4[wideSleeves?(int)Joint.Count:(int)Joint.RightCuff];
            for(int i=0;i<bind.Length;i++) bind[i]=Matrix4x4.identity;
            mesh.bindposes=bind;
            mesh.boneWeights=weights.ToArray();
            return mesh;
        }
    }
}
