using System;
using UnityEngine;
using UnityEngine.Rendering;
using Joint = SlashDemo.CultivatorGeometry.Joint;
using static UnityEngine.Mathf;

namespace SlashDemo
{
    // The five humanoid bosses use the same joint spaces and two-weight skinning.
    public abstract class CultivatorRig : IDisposable
    {
        protected const float Height = 1506;
        readonly Transform[] bones;
        protected readonly ObliqueView view;
        readonly Mesh mesh;
        protected readonly Material material;
        protected float gait, stride, grace, time, twist, wind, lastYaw;
        Vector2 heading=Vector2.down;
        public Transform Root { get; }
        public SkinnedMeshRenderer Renderer { get; }
        public Vector3 Grip => Bone(Joint.RightHand).position;
        public Vector3 Palm => Bone(Joint.LeftHand).position;
        private protected Transform Bone(Joint joint) => bones[(int)joint];

        readonly float size;
        protected float Scale => size*view.characterScale;

        private protected CultivatorRig(Transform parent, ObliqueView view, Func<Mesh> build,
            Texture2D art, string name, float size, string accessory, string rightHand)
        {
            this.view=view;
            this.size=size;
            var shader=Resources.Load<Shader>("SlashDemo/BloodSaberToon");
            if (!shader || !shader.isSupported || !art) throw new InvalidOperationException(name+" material unavailable");
            mesh=build();
            bones=new Transform[mesh.bindposeCount];
            material=new Material(shader){name=name,mainTexture=art,hideFlags=HideFlags.DontSave};
            Root=new GameObject(name).transform;
            Root.SetParent(parent,false);
            for(int i=0;i<bones.Length;i++)
            {
                bones[i]=new GameObject((Joint)i==Joint.Accessory?accessory:(Joint)i==Joint.RightHand?rightHand:((Joint)i).ToString()).transform;
                bones[i].SetParent(Root,false);
            }
            Renderer=Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            Renderer.sharedMesh=mesh;
            Renderer.sharedMaterial=material;
            Renderer.bones=bones;
            Renderer.rootBone=Root;
            Renderer.localBounds=new Bounds(Vector3.up*1.35f,new Vector3(4.7f,4.7f,4.7f));
            Renderer.quality=SkinQuality.Bone2;
            Renderer.shadowCastingMode=ShadowCastingMode.Off;
            Renderer.receiveShadows=false;
        }
        protected void ResetMotion()
        {
            stride=gait=grace=time=twist=wind=lastYaw=0;
            heading=Vector2.down;
            SetOpacity(1);
        }
        public void Face(Vector2 direction)
        {
            if(direction.sqrMagnitude>.00001f) heading=direction.normalized;
            Root.rotation=Hero360Model.FacingRotation(heading);
        }
        protected void AdvanceMotion(float dt,Vector2 travel,bool chasing)
        {
            float distance=chasing?travel.magnitude:0;
            if(distance>1.9f) distance=0;
            time+=dt;
            if(distance>.0001f) grace=.05f;
            else grace=Max(0,grace-dt);
            stride=MoveTowards(stride,chasing && grace>0?1:0,dt*10);
            gait=Repeat(gait+distance*2*PI/(1.38f*Scale),2*PI);
            float yaw=Atan2(heading.x,-heading.y)*Rad2Deg;
            twist=Lerp(twist,Clamp(DeltaAngle(lastYaw,yaw)*3,-26,26),1-Exp(-dt*11));
            lastYaw=yaw;
            wind=Lerp(wind,stride,1-Exp(-dt*6));
        }
        protected void Orient()
        {
            Root.localScale=Vector3.one*Scale;
            Face(heading);
            material.SetVector("_ViewDirection",-ObliqueProjection.Forward(view.elevation));
        }
        public void SetOpacity(float alpha) => material.SetFloat("_Opacity",alpha);
        public void Flash(float value) => material.SetFloat("_Flash",value);
        public void Death(float t)
        {
            SetOpacity((1-t)*(1-t));
            Root.localScale=Vector3.one*(Scale*(1-t*.45f));
            Root.rotation=Quaternion.AngleAxis(-25*t,view.Rotation*Vector3.forward)*Hero360Model.FacingRotation(heading);
        }
        private protected void Place(Joint joint,Vector3 point,Quaternion rotation)
        {
            Bone(joint).SetLocalPositionAndRotation(point*CultivatorGeometry.Unit,rotation);
        }
        private protected void Segment(Joint joint,Vector3 from,Vector3 to,float length)
        {
            Vector3 axis=to-from;
            Place(joint,from,Quaternion.FromToRotation(Vector3.down,axis));
            Bone(joint).localScale=new Vector3(1,axis.magnitude/length,1);
        }
        protected static Vector3 Hinge(Vector3 start,Vector3 end,Vector3 pole,float upper,float lower)
        {
            Vector3 axis=end-start;
            float d=Max(1,axis.magnitude);
            axis/=d;
            float reach=Clamp((d*d+upper*upper-lower*lower)/(2*d),0,d*.55f);
            float offset=Sqrt(Max(0,upper*upper-reach*reach));
            return start+axis*reach+Vector3.ProjectOnPlane(pole,axis).normalized*offset;
        }
        public void Dispose()
        {
            Release(mesh); Release(material);
            if(Root) Release(Root.gameObject);
        }
        static void Release(UnityEngine.Object value)
        {
            if(Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
