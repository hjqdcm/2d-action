using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace SlashDemo.Editor
{
    public static class FoxModelValidation
    {
        const string Name="RedFoxElite";
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }

        [MenuItem("Tools/Slash Demo/Validate 360 Fox")]
        public static void Validate()
        {
            System.IO.Directory.CreateDirectory("Verification/Artifacts");
            var host=new GameObject("Fox preview"){hideFlags=HideFlags.HideAndDontSave};
            var rig=new GameObject("Fox camera"){hideFlags=HideFlags.HideAndDontSave};
            var baked=new Mesh();
            try
            {
                var camera=rig.AddComponent<Camera>();
                camera.enabled=false; camera.orthographic=true; camera.aspect=1;
                camera.nearClipPlane=.1f; camera.farClipPlane=20;
                var view=host.AddComponent<ObliqueView>();
                view.characterScale=1;
                using var fox=new FoxModel(host.transform,view,Resources.Load<Texture2D>(FoxDemon.ArtResource));
                var skin=fox.Renderer;
                var mesh=skin.sharedMesh;
                int triangles=mesh.triangles.Length/3;
                Check(mesh.vertexCount<21000 && triangles>=29000 && triangles<=31000 && mesh.subMeshCount==1,
                    $"Fox mesh budget: {mesh.vertexCount} vertices, {triangles} triangles");
                Check(!ShaderUtil.ShaderHasError(skin.sharedMaterial.shader) && skin.bones.Length==16,"Fox skin or shader");
                var motion=typeof(FoxDemon).Assembly.GetType("SlashDemo.FoxSkillMotion");
                var pose=typeof(FoxModel).GetMethod("Pose",Private);
                void Frame(string skill,float t,float stride=0)
                {
                    object frame=skill==null?null:motion.GetMethod(skill,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{t});
                    pose.Invoke(fox,new object[]{t,t,stride,frame,0f});
                    skin.BakeMesh(baked);
                    foreach(var v in baked.vertices)
                        Check(float.IsFinite(v.sqrMagnitude) && skin.localBounds.Contains(v),"Invalid skinned fox vertex");
                }
                foreach(string skill in new[]{"SideHop","Pounce","SealReady","SealThrow","SealCatch","Mirage","Feint","FireTell","FireLaunch"})
                    for(int k=0;k<=10;k++) Frame(skill,k*.1f);
                for(int i=0;i<360;i+=5)
                {
                    var aim=DemoArt.Direction(i);
                    fox.Face(aim);
                    Check(Vector3.Dot(fox.Root.forward,aim)>.99999f && Vector3.Dot(fox.Root.up,Vector3.back)>.99999f,"Fox facing");
                }
                foreach(var sample in new[]{("front",-90f,6f),("side",0f,9f),("angle",-32f,20f),("other",-144f,18f),
                    ("back",90f,12f),("game",-36f,45f),("run",-20f,21f),("pounce",-48f,19f),("guard",-64f,20f)})
                {
                    var (name,angle,elevation)=sample;
                    view.elevation=elevation;
                    fox.Face(DemoArt.Direction(angle));
                    if(name=="run") Frame(null,.76f,1);
                    else if(name=="pounce") Frame("Pounce",1);
                    else if(name=="guard") Frame("Feint",.43f);
                    else Frame(null,0);
                    if(name=="front") BloodSaberValidation.WriteSnapshot(baked,Name);
                    if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) continue;
                    camera.transform.rotation=view.Rotation;
                    var bounds=new Bounds();
                    bool start=true;
                    foreach(var p in baked.vertices)
                    {
                        var screen=Quaternion.Inverse(view.Rotation)*(fox.Root.position+fox.Root.rotation*p);
                        if(start) { bounds=new Bounds(screen,Vector3.zero); start=false; }
                        else bounds.Encapsulate(screen);
                    }
                    camera.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.y)*1.12f;
                    camera.transform.position=view.Rotation*(bounds.center-Vector3.forward*6);
                    BloodSaberValidation.Render(camera,skin,baked,name,Name);
                }
                Debug.Log($"FOX_MODEL_PASS {mesh.vertexCount} vertices, {triangles} triangles, {skin.bones.Length} bones");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baked);
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(rig);
            }
        }

        const string Pending="SlashDemo.Fox.Run";
        public static void RunBatch()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SlashDemoTools.ScenePath);
            Validate();
            SessionState.SetBool(Pending,true);
            Watch();
        }

        [InitializeOnLoadMethod]
        static void Watch()
        {
            if(!Application.isBatchMode || !SessionState.GetBool(Pending,false)) return;
            double start=EditorApplication.timeSinceStartup;
            bool launched=false;
            int stage=0;
            float until=0;
            Vector2 spawn=default;
            SlashEnemy enemy=null;
            FoxDemon fox=null;
            Component combat=null;
            var type=typeof(FoxDemon).Assembly.GetType("SlashDemo.FoxCombat");
            EditorApplication.update+=Tick;
            void Tick()
            {
                try
                {
                    Check(EditorApplication.timeSinceStartup-start<120,"Cavern timeout");
                    if(!EditorApplication.isPlaying)
                    {
                        if(launched || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                            EditorApplication.timeSinceStartup-start<3) return;
                        launched=true;
                        EditorApplication.isPlaying=true;
                        return;
                    }
                    if(Time.frameCount<6 || Time.time<until) return;
                    var arena=UnityEngine.Object.FindAnyObjectByType<SlashArena>();
                    if(!arena || !arena.Player || !arena.Travel) return;
                    SessionState.EraseBool(Pending);
                    void Cast(string name,float range=2.55f)
                    {
                        type.GetMethod("Stop",Private).Invoke(combat,null);
                        var body=enemy.GetComponent<Rigidbody2D>();
                        body.position=spawn;
                        enemy.transform.position=spawn;
                        var skill=Enum.Parse(type.GetNestedType("Skill",BindingFlags.NonPublic),name);
                        for(int i=0;i<12;i++)
                        {
                            var point=spawn+DemoArt.Direction(-33+i*30)*range;
                            if(!enemy.GetComponent<WildernessNavigation>().Walkable(point)) continue;
                            arena.Player.Teleport(point);
                            Physics2D.SyncTransforms();
                            if(!(bool)type.GetMethod("TryStart",Private).Invoke(combat,new object[]{skill,point})) continue;
                            var aim=(Vector2)type.GetField("aim",Private).GetValue(combat);
                            Check(Vector3.Dot(fox.Model.Root.forward,aim)>.9999f,"Incorrect aim "+name);
                            Debug.Log("FOX_CAST_PASS "+name);
                            return;
                        }
                        throw new Exception("Could not start "+name);
                    }
                    void Capture(string suffix)
                    {
                        if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                            BloodSaberValidation.RenderArena(arena.WorldCamera,Name+suffix);
                    }
                    float delay=.45f;
                    switch(stage++)
                    {
                        case 0:
                            var enter=typeof(SceneTravel).GetMethod("EnterDestination",Private);
                            Check((bool)enter.Invoke(arena.Travel,new object[]{TravelDestination.HiddenCavern}),"Enter cavern");
                            arena.Player.invincible=true;
                            enemy=arena.Enemies[0];
                            spawn=enemy.transform.position;
                            fox=enemy.GetComponent<FoxDemon>();
                            combat=enemy.GetComponent(type);
                            Check(fox.Model!=null && enemy.Health==500 && fox.Model.Renderer.enabled &&
                                enemy.transform.Find("Visual/Fox skin").GetComponent<SpriteRenderer>().forceRenderingOff,"Fox spawn");
                            arena.Player.Teleport(spawn+DemoArt.Direction(-33)*4.1f);
                            break;
                        case 1:
                            Check(Vector2.Distance(enemy.transform.position,spawn)>.1f,"Fox did not pursue");
                            Capture("");
                            Cast("SidePounce",4.1f);
                            delay=1.32f;
                            break;
                        case 2:
                            Cast("Seal");
                            delay=1.85f;
                            break;
                        case 3:
                            Cast("Mirage");
                            break;
                        case 4:
                            int active=0;
                            foreach(var m in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
                                if(m.name=="Fox mirage" && m.enabled && m.GetComponent<MeshFilter>().sharedMesh==fox.Model.Renderer.sharedMesh) active++;
                            Check(active==2,"Expected two 3D illusions");
                            Capture("-mirage");
                            delay=1;
                            break;
                        case 5:
                            Cast("Feint");
                            break;
                        case 6:
                            enemy.TakeHit(31,Vector2.up,0);
                            Check(enemy.Health==500 && type.GetField("strikeAction",Private).GetValue(combat).ToString()=="Counter","Guard");
                            delay=1.14f;
                            break;
                        case 7:
                            enemy.TakeHit(10000,Vector2.right,0);
                            enemy.TakeHit(10000,Vector2.right,0);
                            Check(fox.Life==2 && enemy.Health==600,"Second life or invulnerability");
                            break;
                        case 8:
                            Check(fox.Model.Rebirth>.25f,"Rebirth animation");
                            Capture("-rebirth");
                            delay=.8f;
                            break;
                        case 9:
                            Cast("ReturningFire");
                            delay=1.15f;
                            break;
                        case 10:
                            Check((bool)type.GetField("orbitActive",Private).GetValue(combat),"Fox fire");
                            Capture("-fire");
                            enemy.TakeHit(10000,Vector2.up,0);
                            Check(fox.Life==3 && enemy.Health==800,"Third life");
                            delay=1.23f;
                            break;
                        case 11:
                            var stones=arena.Resources.SpiritStones;
                            enemy.TakeHit(10000,Vector2.up,0);
                            Check(!enemy.Alive && !arena.Travel.CanSelectDestination(TravelDestination.HiddenCavern),"Victory");
                            Check(arena.Travel.Portal!=null && arena.Resources.SpiritStones==stones+100 &&
                                arena.Travel.TryClaimLoot(0),"Cavern victory rewards");
                            delay=1;
                            break;
                        default:
                            Check(enemy==null,"Fox did not despawn");
                            Debug.Log("FOX_CAVERN_PASS pursuit, pounce, seal, mirage, guard and counter, returning fire, three lives, victory");
                            EditorApplication.update-=Tick;
                            EditorApplication.Exit(0);
                            return;
                    }
                    until=Time.time+delay;
                }
                catch(Exception error)
                {
                    SessionState.EraseBool(Pending);
                    Debug.LogError("FOX_CAVERN_FAIL "+stage+" "+error);
                    EditorApplication.update-=Tick;
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
