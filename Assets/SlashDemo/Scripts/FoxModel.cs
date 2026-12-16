using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static SlashDemo.FoxGeometry;

namespace SlashDemo
{
    public sealed class FoxModel : IDisposable
    {
        readonly Transform[] joints = new Transform[Count];
        readonly Mesh mesh;
        readonly Material material;
        readonly ObliqueView view;
        public Transform Root { get; }
        public SkinnedMeshRenderer Renderer { get; }
        public Vector3 Muzzle => joints[Head].TransformPoint(new Vector3(0,245,569)*Unit);
        public float Rebirth { get; internal set; }
        internal float DeathProgress { get; set; }
        internal float Flash { get; set; }

        public FoxModel(Transform parent,ObliqueView cameraView,Texture2D artwork)
        {
            view=cameraView;
            var shader=Resources.Load<Shader>("SlashDemo/BloodSaberToon");
            if(!shader || !shader.isSupported || !artwork) throw new InvalidOperationException("Fox shader or art missing");
            mesh=new FoxGeometry().Build();
            material=new Material(shader){name="Red fox fur",mainTexture=artwork,hideFlags=HideFlags.DontSave};
            Root=new GameObject("Three-tailed fox 360").transform;
            Root.SetParent(parent,false);
            string[] names={"Spine","Head","Right fore","Right fore paw","Left fore","Left fore paw",
                "Right hind","Right hind paw","Left hind","Left hind paw","Low tail","Low tip",
                "Middle tail","Middle tip","High tail","High tip"};
            for(int i=0;i<Count;i++)
            {
                joints[i]=new GameObject(names[i]).transform;
                joints[i].SetParent(Root,false);
            }
            Renderer=Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            Renderer.sharedMesh=mesh;
            Renderer.sharedMaterial=material;
            Renderer.bones=joints;
            Renderer.rootBone=Root;
            Renderer.localBounds=new Bounds(new Vector3(0,1,-.2f),new Vector3(5.6f,5.5f,6.5f));
            Renderer.shadowCastingMode=ShadowCastingMode.Off;
            Renderer.receiveShadows=false;
            Renderer.quality=SkinQuality.Bone2;
            Face(Vector2.down);
            Pose(0,0,0,default,0);
        }

        public void Face(Vector2 aim)
        {
            if(aim.sqrMagnitude>.00001f) Root.rotation=Hero360Model.FacingRotation(aim);
        }

        // All bind matrices are identity. Each joint maps the painted rest position to its current anchor.
        void Place(int index,Vector3 rest,Vector3 target,Quaternion rotation)
        {
            joints[index].SetLocalPositionAndRotation((target-rotation*rest)*Unit,rotation);
        }

        internal void Pose(float time,float phase,float gait,FoxSkillPose skill,float death)
        {
            float air=Clamp01(1-skill.Support.x-skill.Support.y-skill.Support.z);
            float advance=skill.Body.x*air;
            float jump=Max(0,skill.Body.y)*air+.36f*Rebirth;
            float beat=phase*2*PI;
            float crouch=Min(0,skill.Body.y)*.48f/Unit;
            float lift=crouch+6*Sin(time*3)+gait*13*Sin(2*beat-.7f)-138*death;
            var pitch=Quaternion.Euler(-skill.Body.z-9*Rebirth+8*death,0,2.5f*gait*Sin(beat)+48*death);
            var center=Spine+new Vector3(0,lift,skill.Body.x*(1-air)*.26f/Unit);
            Vector3 Move(Vector3 point)=>center+pitch*(point-Spine);
            Root.localScale=Vector3.one*(view.characterScale*(1-.45f*death));
            Root.localPosition=Root.forward*advance + ObliqueProjection.GroundNormal*jump;
            Place(Body,Spine,center,pitch);
            var nod=Quaternion.Euler(2.3f*Sin(3*time+.7f)+skill.Body.z*.42f-11*Rebirth,0,2*Cos(time*1.8f));
            Place(Head,Neck,Move(Neck),pitch*nod);

            for(int i=0;i<4;i++)
            {
                Leg(i,out var hip,out var hock,out var paw);
                float t=Repeat(phase+(i==0 || i==3?0:.5f)+(i>=2?.09f:0),1);
                float swing=Clamp01((t-.54f)/.46f);
                float reach=t<.54f?1-2*t/.54f:SmoothStep(-1,1,swing);
                var offset=i switch {0=>skill.NearFore,1=>skill.FarFore,2=>skill.Rear,_=>skill.FarRear};
                float rise=Max(0,offset.y/Unit)+Sin(PI*swing)*68*gait+42*Rebirth;
                Vector3 target=paw+new Vector3(0,rise,reach*108*gait+offset.x/Unit);
                PoseLeg(i,hip,hock,paw,Move(hip),target);
            }
            for(int i=0;i<3;i++)
            {
                int index=Tails+2*i;
                float oscillation=time*2.4f-i*1.65f;
                float fan=skill.Tails[i]*.74f;
                float sway=(5+3*gait)*Sin(oscillation)+4*gait*Cos(beat-i);
                float spread=(i==0?-1:i==1?1:0)*(Rebirth*13+Abs(fan)*.36f);
                var turn=pitch*Quaternion.Euler(3*Sin(oscillation+.8f)+fan-31*death,sway+spread,0);
                Place(index,TailRoot,Move(TailRoot),turn);
                Vector3 mid=i switch {0=>new(353,483,-598),1=>new(-220,630,-641),_=>UpperTailBend};
                float tipPitch = i == 2 ? 4.5f : 7f;
                var follow=Quaternion.Euler(tipPitch*Sin(oscillation-1.2f)+fan*.75f,12*Sin(oscillation-.96f),0);
                Place(index+1,mid,Move(TailRoot)+turn*(mid-TailRoot),turn*follow);
            }
            material.SetVector("_ViewDirection",-ObliqueProjection.Forward(view.elevation));
            material.SetFloat("_Opacity",(1-skill.Fade)*(1-death)*(1-death));
            material.SetFloat("_Flash",Max(Flash,.5f*Rebirth));
        }

        void PoseLeg(int i,Vector3 hip,Vector3 hock,Vector3 paw,Vector3 start,Vector3 target)
        {
            var axis=target-start;
            float distance=Max(.001f,axis.magnitude);
            axis/=distance;
            float a=(hip-hock).magnitude,b=(hock-paw).magnitude;
            float along=Clamp((a*a-b*b+distance*distance)/(2*distance),0,distance);
            float bend=Sqrt(Max(0,a*a-along*along));
            var joint=start+axis*along+Vector3.ProjectOnPlane(Vector3.back,axis).normalized*bend;
            // Anchor the distal segment at the paw so its contact stays fixed during body motion.
            Place(Legs+2*i,hip,start,Quaternion.FromToRotation(hock-hip,joint-start));
            Place(Legs+2*i+1,paw,target,Quaternion.FromToRotation(paw-hock,target-joint));
        }

        public void Dispose()
        {
            Release(mesh); Release(material);
            if(Root) Release(Root.gameObject);
        }
        static void Release(UnityEngine.Object item)
        {
            if(Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }
    }
}
