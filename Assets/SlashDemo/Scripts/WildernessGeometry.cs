using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    // Rest space is Y up, Z forward. Patches use pixels in the original 1254px paintings.
    internal abstract class WildernessGeometry
    {
        internal const float Unit = .0022f;
        protected int bone;
        protected bool Compact { get; private set; }
        readonly List<Vector3> positions;
        readonly List<Vector2> uv;
        readonly List<Color> colors;
        readonly List<BoneWeight> weights;
        readonly List<int> indices;
        protected WildernessGeometry(int vertexCapacity=42000)
        {
            positions=new(vertexCapacity);
            uv=new(vertexCapacity);
            colors=new(vertexCapacity);
            weights=new(vertexCapacity);
            indices=new(vertexCapacity*6);
        }
        protected static readonly Color Ink = new(.008f,.004f,.003f), Ivory = new(.89f,.64f,.32f);
        protected readonly struct Paint
        {
            public readonly Vector2 pixel, span;
            public readonly Color tint;
            public readonly float gloss;
            public Paint(int x,int y,int w,int h,float light=1,float sheen=0)
            {
                pixel=new(x,y); span=new(w,h); tint=Color.white*light; gloss=sheen;
            }
            public Paint(Color c,float sheen=0)
            {
                pixel=span=default; tint=c; gloss=sheen;
            }
            public static implicit operator Paint(Color color)=>new(color);
        }

        protected int Vertex(Vector3 p, Paint paint,float u=0,float v=0,float value=1,int other=0,float mix=0)
        {
            Vector2 pixel=paint.pixel+Vector2.Scale(paint.span,new Vector2(u,v));
            uv.Add(pixel.x==0 ? Vector2.zero : new Vector2(pixel.x/1254,1-pixel.y/1254));
            Color color=paint.tint*value;
            color.a=paint.gloss;
            colors.Add(color);
            weights.Add(new BoneWeight{boneIndex0=bone,weight0=1-mix,boneIndex1=other,weight1=mix});
            positions.Add(p*Unit);
            return positions.Count-1;
        }

        protected void Tri(int a,int b,int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
        protected void Join(int first,int sides)
        {
            for(int i=0;i<sides;i++)
            {
                int a=first+i,b=first+(i+1)%sides;
                Tri(a,a+sides,b+sides); Tri(a,b+sides,b);
            }
        }
        // Ring coordinates let the short fur follow the actual mesh, including curved limbs.
        protected readonly struct Surface
        {
            public readonly int first, sides, rows, segments;
            public readonly bool oval;
            public Surface(int first,int sides,int rows,int segments,bool oval=false)
            {
                this.first=first; this.sides=sides; this.rows=rows;
                this.segments=segments; this.oval=oval;
            }
        }

        protected Surface Oval(Vector3 center,Vector3 radius,Paint paint,int n=12,int rows=8,Vector3 tilt=default)
        {
            if(Compact) { n=Max(6,(n*3+2)/5); rows=Max(4,(rows*3+2)/5); }
            Quaternion q=Quaternion.Euler(tilt);
            int top=Vertex(center+q*Vector3.up*radius.y,paint,0,-1);
            for(int j=1;j<rows;j++)
            {
                float a=j*PI/rows;
                int start=positions.Count;
                for(int i=0;i<n;i++)
                {
                    float b=i*2*PI/n;
                    var axis=new Vector3(Sin(b)*Sin(a),Cos(a),Cos(b)*Sin(a));
                    float u=axis.x+.24f*axis.z, v=-axis.y+.3f*axis.z;
                    Vertex(center+q*Vector3.Scale(axis,radius),paint,u,v,.83f+.28f*axis.y);
                }
                if(j>1) Join(start-n,n);
                else for(int i=0;i<n;i++) Tri(top,start+i,start+(i+1)%n);
            }
            int end=Vertex(center+q*Vector3.down*radius.y,paint,0,1,.81f);
            for(int i=0;i<n;i++) Tri(end,end-n+(i+1)%n,end-n+i);
            return new Surface(top+1,n,rows,1,true);
        }

        protected static Vector4 Curve(Vector4[] path,float k)
        {
            k=Clamp(k,0,path.Length-1);
            int i=Min((int)k,path.Length-2);
            k-=i;
            var a=path[Max(0,i-1)]; var b=path[i]; var c=path[i+1]; var d=path[Min(i+2,path.Length-1)];
            return b+.5f*k*(c-a+k*(2*a-5*b+4*c-d+k*(3*(b-c)+d-a)));
        }

        protected static Vector4 At(Vector3 p,float r)=>new(p.x,p.y,p.z,r);
        protected virtual void TubeWeights(float k,out int other,out float mix) { other=0; mix=0; }
        protected Surface Tube(Paint paint,int sides,int rows,float flat,params Vector4[] line)
        {
            if(Compact)
            {
                sides=Max(5,(sides*3+2)/5);
                rows=Max(line.Length-1,(rows*3+2)/5);
            }
            var surface=new Surface(positions.Count,sides,rows,line.Length-1);
            Vector3 cross=Vector3.right;
            for(int j=0;j<=rows;j++)
            {
                float t=(float)j/rows,k=t*(line.Length-1);
                Vector4 p=Curve(line,k);
                Vector3 tangent=((Vector3)(Curve(line,k+.02f)-Curve(line,k-.02f))).normalized;
                if(Abs(Vector3.Dot(tangent,cross))>.99f) cross=Vector3.up;
                Vector3 up=Vector3.Cross(tangent,cross).normalized;
                cross=Vector3.Cross(up,tangent);
                TubeWeights(k,out int other,out float mix);
                int first=positions.Count;
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*PI/sides;
                    Vector3 dir=Cos(a)*cross+flat*Sin(a)*up;
                    float u=Cos(a)+.2f*Sin(a), v=2*t-1+.23f*Sin(a);
                    Vertex((Vector3)p+Max(.12f,p.w)*dir,paint,u,v,.88f+.18f*Sin(a),other,mix);
                }
                if(j>0) Join(first-sides,sides);
            }
            return surface;
        }

        // Sample a patch between neighboring rings; oval poles are single vertices.
        Vector3 CoatPoint(Surface surface,float turn,float k,out Vector3 normal)
        {
            float u=Repeat(turn,1)*surface.sides;
            float v=k*surface.rows/surface.segments-(surface.oval?1:0);
            int last=surface.rows-(surface.oval?2:0);
            v=Clamp(v,0,last);
            int i=(int)u, j=Min((int)v,last-1);
            int ring=surface.first+j*surface.sides;
            int a=ring+i%surface.sides,b=ring+(i+1)%surface.sides;
            var p=positions[a]; var q=positions[b];
            var r=positions[a+surface.sides]; var s=positions[b+surface.sides];
            Vector3 across=Vector3.Lerp(q-p,s-r,v-j);
            Vector3 along=Vector3.Lerp(r-p,s-q,u-i);
            normal=Vector3.Cross(across,along).normalized*(surface.oval?-1:1);
            return (p+across*(u-i)+(r-p)*(v-j))/Unit;
        }

        // Each overlapping lock starts inside the coat, arches out and ends in two fine tips.
        // Tube coordinates use control-point indices, ovals use fractions from crown to base.
        protected void Pelt(Surface surface,Color tint,float from,float to,int layers,int count,
            float lift,float start=0,float arc=1,float capRadius=0)
        {
            // Keep every tuft and its silhouette; sample fewer interior points at combat scale.
            int width=Compact?5:7, rows=Compact?3:4;
            float step=(to-from)/(layers+.44f);
            float spacing=arc/count;
            for(int j=0;j<layers;j++)
            for(int i=0;i<count;i++)
            {
                float seed=i*17.37f+j*41.57f+from*5;
                float lean=Sin(seed), twist=Cos(seed*3.2f);
                float angle=start+spacing*(i+.26f+.49f*(j%2)+.16f*twist);
                float root=from+step*(j+.19f*Sin(seed*4));
                float length=step*(1.56f+.19f*twist);
                float size=lift*(1+.19f*lean);
                var color=tint*(.96f+.11f*Cos(seed*1.73f));
                for(int row=0;row<=rows;row++)
                {
                    float t=(float)row/rows;
                    float span=.72f+.09f*Sin(t*PI)-.59f*t*t;
                    for(int column=0;column<width;column++)
                    {
                        float x=(column-width/2)/(float)(width/2);
                        float edge=1-x*x;
                        float split=column==(lean>0?1:width-2)?1:0;
                        float flow=t*(1-t*(.39f*x*x-.11f*split+.036f*x*lean));
                        float k=Clamp(root+length*flow,0,surface.segments);
                        float turn=angle+spacing*(span*x+.44f*flow*lean+.19f*Sin(t*PI)*twist);
                        // Cross the rear cap vertically so the coat hangs past the tail root.
                        if(capRadius>0)
                        {
                            float a=turn*2-1,b=1-k*2;
                            turn=Atan2(b,a)/(2*PI);
                            k=capRadius*Sqrt(a*a+b*b);
                        }
                        var p=CoatPoint(surface,turn,k,out var normal);
                        float ridge=1-.62f*Abs(x)+.35f*split;
                        float arch=Sin(PI*(.79f*flow-.08f));
                        float height=size*(arch*ridge*edge-.19f*(1-edge)+.38f*t*t);
                        float value=.57f+.42f*edge+.22f*split+.22f*t-.1f*x+.16f*ridge;
                        // Use the same joints as the underlying tail on either side of each bend.
                        TubeWeights(k,out int other,out float mix);
                        int v=Vertex(p+normal*height,color,0,0,value,other,mix);
                        if(row==0 || column==0) continue;
                        if((to>from)!=surface.oval)
                        {
                            Tri(v-width-1,v-width,v); Tri(v-width-1,v,v-1);
                        }
                        else
                        {
                            Tri(v-width-1,v,v-width); Tri(v-width-1,v-1,v);
                        }
                    }
                }
            }
        }

        protected void Tuft(Vector3 start,Vector3 tip,float radius,Paint paint,float curl=0)
        {
            var peak=Vector3.Lerp(start,tip,.42f)+new Vector3(Sign(start.x)*.35f,curl,.28f)*radius;
            Tube(paint,7,5,.71f,At(start,.64f*radius),At(peak,radius),
                At(Vector3.Lerp(peak,tip,.52f),.6f*radius),At(tip,0));
        }

        // Thin, curved locks with a central ridge and a smaller tip peeling away from it.
        // The lock uses its own tangent frame, so it can follow a limb or sweep over a shoulder.
        protected void Lock(Vector3 start,Vector3 tip,float radius,Color c,float curl=0)
        {
            var tangent=(tip-start).normalized;
            var outward=new Vector3(Sign(start.x),curl,.5f);
            var normal=Vector3.ProjectOnPlane(outward,tangent).normalized;
            var side=Vector3.Cross(tangent,normal);
            float variation=Sin(tip.y*.43f+tip.z*.093f);
            float hand=variation<0?-1:1;
            c*=.92f+.14f*variation;
            Vector3 Center(float t)=>Vector3.Lerp(start,tip,t)+radius*Sin(PI*t)*
                (normal*(.53f+.2f*curl)+side*(.24f*variation-.28f*t));
            int width=Compact?8:14, rows=Compact?5:8;
            for(int j=0;j<=rows;j++)
            {
                float t=(float)j/rows;
                var p=Center(t);
                float r=radius*Max(.003f,(1-t)*(.61f+1.11f*Sin(t*PI)));
                int first=positions.Count;
                for(int i=0;i<width;i++)
                {
                    float a=i*2*PI/width, across=Sin(a), outwards=Cos(a);
                    // Bend the highlights and the shallow grooves together towards the split.
                    float wave=Cos(6*a+.77f*Sin(PI*t)*variation);
                    float ridge=outwards*(.46f+.074f*Cos(4*a)+.042f*wave);
                    float light=.55f+.47f*t+.4f*outwards+.13f*wave+.09f*Sin(4*a);
                    light+=.18f*Max(0,outwards)*Sin(PI*t);
                    Vertex(p+r*(normal*ridge+side*across),c,0,0,light);
                }
                if(j!=0) Join(first-width,width);
            }
            var split=Center(.69f)+radius*(side*(hand*.49f)+normal*.16f);
            var point=Center(.94f)+radius*(side*(hand*.65f)+normal*(.18f+.15f*variation));
            Tube(c*1.18f,7,5,.58f,At(Center(.36f)+side*(hand*radius*.4f),radius*.24f),
                At(split,radius*.29f),At(point,0));
        }

        protected void Eye(Vector3 p,int s,float r)
        {
            var tilt=new Vector3(-6,s*28,s*14);
            var q=Quaternion.Euler(tilt);
            Vector3 EyePoint(float x,float y,float z)=>p+q*new Vector3(x,y,z)*r;
            Oval(p,new Vector3(1.39f,.91f,.65f)*r,Ink,20,12,tilt);
            Oval(EyePoint(0,0,.3f),new Vector3(.98f,.74f,.48f)*r,new Paint(new Color(.94f,.32f,.036f),.13f),20,12,tilt);
            Oval(EyePoint(0,.05f,.67f),new Vector3(.52f,.57f,.17f)*r,Ink,16,9,tilt);
            Oval(EyePoint(-.23f,.28f,.82f),Vector3.one*(r*.143f),Color.white*1.6f,8,5);
            Tube(new Color(.06f,.023f,.008f),8,8,1,At(EyePoint(-s*1.2f,0,.23f),r*.04f),
                At(EyePoint(0,.66f,.51f),r*.14f),At(EyePoint(s*1.5f,.2f,.03f),0));
        }

        protected abstract void Sculpt();
        internal Mesh Build(int count,bool compact)
        {
            Compact=compact;
            Sculpt();
            var mesh=new Mesh {name=compact?"Combat":"CloseUp"};
            mesh.SetVertices(positions); mesh.SetUVs(0,uv); mesh.SetColors(colors);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            var bind=new Matrix4x4[count];
            for(int i=0;i<count;i++) bind[i]=Matrix4x4.identity;
            mesh.bindposes=bind; mesh.boneWeights=weights.ToArray();
            return mesh;
        }
    }
}
