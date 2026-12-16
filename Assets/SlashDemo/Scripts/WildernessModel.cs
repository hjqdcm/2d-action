using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static SlashDemo.WildernessGeometry;

namespace SlashDemo
{
    [DefaultExecutionOrder(80), DisallowMultipleComponent]
    public abstract class WildernessModel : MonoBehaviour
    {
        // A pack shares the expensive immutable data. Each actor owns its pose and hit tint.
        sealed class Skin
        {
            public Mesh combat,closeUp;
            public Material material;
            public int users;
        }
        static readonly Skin[] cache=new Skin[3];
        static readonly int ViewDirection=Shader.PropertyToID("_ViewDirection");
        static readonly int Opacity=Shader.PropertyToID("_Opacity");
        static readonly int Flash=Shader.PropertyToID("_Flash");
        MaterialPropertyBlock properties;
        float lastElevation=float.NaN,lastDeath,lastFlash;
        bool closeUp;
        Transform[] joints;
        Vector2 previous;
        SlashArena arena;
        ObliqueView view;
        ObliqueActor actor;
        SlashEnemy enemy;
        float speed;
        int slot;
        public Transform Root { get; private set; }
        public SkinnedMeshRenderer SkinRenderer { get; private set; }
        public float Phase { get; private set; }
        public float Blend { get; private set; }
        protected float Clock { get; private set; }
        protected float Death => enemy ? enemy.DeathProgress : 0;
        protected abstract float Stride { get; }
        protected abstract Vector2 LockedAim { get; }
        protected abstract void Pose();

        static int JointCount(WildernessCreature kind)=>kind switch
        {
            WildernessCreature.Bear=>10, WildernessCreature.Ape=>13, _=>JadeSnakeGeometry.Keys.Length+3
        };

#if UNITY_EDITOR
        // Called by the asset importer, never while spawning an encounter.
        public static Mesh BakeSkin(WildernessCreature kind,bool compact)
        {
            WildernessGeometry body=kind switch
            {
                WildernessCreature.Bear=>new RockBearGeometry(),
                WildernessCreature.Ape=>new MountainApeGeometry(),
                _=>new JadeSnakeGeometry()
            };
            return body.Build(JointCount(kind),compact);
        }
#endif

        public void Initialize(WildernessCreature kind,ObliqueView cameraView,Texture2D art,
            SlashArena world=null,bool compactPreview=false)
        {
            arena=world;
            properties=new MaterialPropertyBlock();
            view=cameraView;
            previous=transform.position;
            slot=(int)kind;
            int count=JointCount(kind);
            if(cache[slot]==null)
            {
                var shader=Resources.Load<Shader>("SlashDemo/BloodSaberToon");
                if(!art || !shader || !shader.isSupported) throw new System.InvalidOperationException("Missing wilderness art or shader");
                // Unity may rename the main mesh after its source file. Subasset order is unspecified.
                var meshes=Resources.LoadAll<Mesh>("SlashDemo/"+kind+"Skin");
                if(meshes.Length!=2) throw new System.InvalidOperationException($"Expected two baked meshes for {kind}, got {meshes.Length}");
                int low=meshes[0].vertexCount<meshes[1].vertexCount?0:1;
                var skin=new Skin{combat=meshes[low],closeUp=meshes[1-low]};
                skin.material=new Material(shader){name=kind+" skin",mainTexture=art,hideFlags=HideFlags.DontSave};
                cache[slot]=skin;
            }
            var data=cache[slot];
            data.users++;
            Root=new GameObject(kind+" 360").transform;
            Root.SetParent(arena?transform.Find("Visual"):transform,false);
            joints=new Transform[count];
            for(int i=0;i<count;i++)
            {
                joints[i]=new GameObject(kind+" joint "+i).transform;
                joints[i].SetParent(Root,false);
            }
            SkinRenderer=Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            closeUp=arena?UseCloseUp(false):!compactPreview;
            SkinRenderer.sharedMesh=closeUp?data.closeUp:data.combat;
            SkinRenderer.sharedMaterial=data.material;
            SkinRenderer.bones=joints;
            SkinRenderer.rootBone=Root;
            SkinRenderer.localBounds=new Bounds(new Vector3(0,1,0),new Vector3(5.6f,5.5f,6.2f));
            SkinRenderer.shadowCastingMode=ShadowCastingMode.Off;
            SkinRenderer.receiveShadows=false;
            SkinRenderer.quality=SkinQuality.Bone2;
            Face(Vector2.down);
            Refresh();
        }

        // Orthographic projection has no distance falloff. Use pixels per world unit with
        // separate entry and exit thresholds so camera impacts don't flicker between meshes.
        bool UseCloseUp(bool current)
        {
            var camera=arena.WorldCamera;
            if(!camera || !camera.orthographic) return true;
            return camera.pixelHeight*view.characterScale > 2*camera.orthographicSize*(current?145:165);
        }

        public void Face(Vector2 aim)
        {
            if(aim.sqrMagnitude>.00001f) Root.rotation=Hero360Model.FacingRotation(aim);
        }
        protected void Place(int index,Vector3 rest,Vector3 target,Quaternion rotation)
        {
            joints[index].SetLocalPositionAndRotation((target-rotation*rest)*Unit,rotation);
        }
        protected Vector3 LocalPoint(int index,Vector3 point)
            => joints[index].localPosition+joints[index].localRotation*(point*Unit);

        protected Vector2 Step(float offset)
        {
            const float stance=.62f;
            float t=Repeat(Phase+offset,1);
            float s=Clamp01((t-stance)/(1-stance));
            float reach=t<stance?1-2*t/stance:SmoothStep(-1,1,s);
            return new Vector2(reach*Stride*stance*.5f,Sin(s*PI)*.2f)*(Blend/Unit);
        }

        // Solve each leg in its own bend plane. The paw stays on the ground during stance.
        protected void LegPose(int i,Vector3 hip,Vector3 knee,Vector3 end,Vector3 start,Vector3 target)
        {
            Vector3 axis=target-start;
            float length=Max(.001f,axis.magnitude);
            axis/=length;
            float a=(hip-knee).magnitude,b=(knee-end).magnitude;
            float along=Clamp((a*a-b*b+length*length)/(2*length),0,length);
            Vector3 pole=Vector3.ProjectOnPlane(knee-hip,(end-hip).normalized);
            Vector3 bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            var joint=start+axis*along+bend*Sqrt(Max(0,a*a-along*along));
            Place(2+i*2,hip,start,Quaternion.FromToRotation(knee-hip,joint-start));
            Place(3+i*2,end,target,Quaternion.FromToRotation(end-knee,target-joint));
        }

        public void Advance(Vector2 delta,float dt,bool walking)
        {
            if(dt<=0) return;
            Clock+=dt;
            float travel=delta.magnitude;
            if(travel>1.5f) travel=0;
            speed=Lerp(speed,walking?travel/dt:0,1-Exp(-14*dt));
            Blend=MoveTowards(Blend,walking?Clamp01(speed/.65f):0,dt*7);
            if(walking) Phase=Repeat(Phase+travel/(Stride*Max(.1f,view.characterScale)),1);
        }

        public void Refresh()
        {
            if(arena)
            {
                if(!enemy) enemy=GetComponent<SlashEnemy>();
                if(!actor) actor=GetComponent<ObliqueActor>();
                if(actor) Root.position=actor.CreatureOrigin;
                if(enemy && enemy.Alive && arena.Player)
                    Face(enemy.IsChasing?(Vector2)(arena.Player.transform.position-transform.position):LockedAim);
            }
            Pose();
            float death=Death, flash=enemy?enemy.HitFlash:0;
            if(view.elevation==lastElevation && death==lastDeath && flash==lastFlash) return;
            lastElevation=view.elevation; lastDeath=death; lastFlash=flash;
            properties.SetVector(ViewDirection,-ObliqueProjection.Forward(lastElevation));
            properties.SetFloat(Opacity,(1-death)*(1-death));
            properties.SetFloat(Flash,flash);
            SkinRenderer.SetPropertyBlock(properties);
        }

        protected void LateUpdate()
        {
            if(!arena) return;
            if(UseCloseUp(closeUp)!=closeUp)
            {
                closeUp=!closeUp;
                SkinRenderer.sharedMesh=closeUp?cache[slot].closeUp:cache[slot].combat;
            }
            Vector2 now=transform.position;
            if(!arena.Paused && enemy && enemy.Alive)
                Advance(now-previous,Time.deltaTime,enemy.IsChasing || IsRunning);
            previous=now;
            Refresh();
        }
        protected virtual bool IsRunning=>false;

        protected void OnEnable()
        {
            previous=transform.position;
            if(!SkinRenderer) return;
            SkinRenderer.enabled=true;
            // ObliqueActor rotates the Visual parent when the pack first becomes active.
            if(arena) Refresh();
        }
        protected void OnDisable() { if(SkinRenderer) SkinRenderer.enabled=false; }
        protected void OnDestroy()
        {
            if(joints==null) return;
            var data=cache[slot];
            if(--data.users!=0) return;
            cache[slot]=null;
            // Mesh assets are owned by Resources and can be reused on the next visit.
            if(Application.isPlaying) Destroy(data.material);
            else DestroyImmediate(data.material);
        }
    }
}
