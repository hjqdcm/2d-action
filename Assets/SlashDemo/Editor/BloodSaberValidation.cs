using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Action = SlashDemo.BloodSaberModel.Action;

namespace SlashDemo.Editor
{
    public static class BloodSaberValidation
    {
        const string Folder = "Verification/Artifacts/";
        static bool captureSkillEffects;
        static void Check(bool ok,string error) { if (!ok) throw new Exception(error); }

        [MenuItem("Tools/Slash Demo/Validate 360 Blood Saber")]
        public static void Validate()
        {
            Directory.CreateDirectory(Folder);
            var host=new GameObject("Blood Saber preview"){hideFlags=HideFlags.HideAndDontSave};
            var baked=new Mesh();
            var rig=new GameObject("Camera"){hideFlags=HideFlags.HideAndDontSave};
            try
            {
                var view=host.AddComponent<ObliqueView>(); view.characterScale=1;
                using var model=new BloodSaberModel(host.transform,view);
                var mesh=model.Renderer.sharedMesh;
                Check(mesh.vertexCount<50000 && mesh.vertexCount>10000 && mesh.subMeshCount==1,"Unexpected detail budget");
                Check(!ShaderUtil.ShaderHasError(model.Renderer.sharedMaterial.shader),"Blood Saber shader import failed");
                float length=Vector3.Distance(model.Grip,model.Tip);
                var foot=model.Root.Find("RightFoot");
                model.Advance(.1f,Vector2.right*.138f,true);
                Vector3 start=foot.localPosition;
                model.Advance(.1f,Vector2.right*.138f,true);
                Check(Mathf.Abs(start.z-foot.localPosition.z-.138f)<.001f && Mathf.Abs(start.y-foot.localPosition.y)<.001f,
                    "Support foot slipped on the ground");
                model.Advance(.1f,Vector2.right*.759f,true);
                Check(foot.localPosition.y>start.y+.09f,"Swing foot did not clear the ground");
                foreach(float elevation in new[]{30f,45f,65f})
                for(int i=0;i<360;i+=5)
                {
                    view.elevation=elevation;
                    Vector2 aim=DemoArt.Direction(i);
                    model.Face(aim);
                    model.Advance(1/60f,aim*.062f,true);
                    Check(Vector3.Dot(model.Root.forward,aim)>.99999f &&
                        Vector3.Dot(model.Root.up,ObliqueProjection.GroundNormal)>.99999f,"Ground orientation");
                    model.Pose(Action.Sweep,1,i);
                    Check(Mathf.Abs(model.Grip.z-model.Tip.z)<.0002f,"Sweep plane");
                    model.Pose(Action.Plant,1,1);
                    Check(Mathf.Abs(model.Tip.z)<.0002f,"Tip missed the ground");
                    Check(Mathf.Abs(Vector3.Distance(model.Grip,model.Tip)-length)<.0001f,"Weapon length changed");
                }
                model.Reset();
                var saber=model.Root.Find("Saber");
                for(int i=0;i<=60;i++)
                {
                    float t=i/60f;
                    model.Pose(Action.Cut,1,Mathf.Lerp(57,-56,t));
                    CheckDownstroke(model,saber);
                    model.Pose(Action.Cast,1,t);
                    CheckDownstroke(model,saber);
                }
                var joints=model.Renderer.bones;
                model.Pose(Action.Sweep,1,-137);
                var interrupted=Array.ConvertAll(joints,j=>j.localToWorldMatrix);
                model.CaptureTransition();
                model.Pose(Action.Plant,0,0,transition:true);
                for(int i=0;i<joints.Length;i++)
                    Check(interrupted[i]==joints[i].localToWorldMatrix,"Phase change snapped "+joints[i].name);
                model.Reset();
                foreach(Action action in Enum.GetValues(typeof(Action)))
                {
                    model.Pose(action,1,.75f);
                    model.Renderer.BakeMesh(baked);
                    foreach(var v in baked.vertices)
                        Check(float.IsFinite(v.sqrMagnitude) && model.Renderer.localBounds.Contains(v),"Invalid skinned position "+v);
                }
                var camera=rig.AddComponent<Camera>(); camera.enabled=false;
                camera.orthographic=true; camera.aspect=1; camera.nearClipPlane=.1f; camera.farClipPlane=20;
                foreach(var sample in new[]{
                    ("front", -90f, 4f, Action.Idle,0f), ("side",0f,8f,Action.Idle,0f),
                    ("back",90f,8f,Action.Idle,0f),("angle",-53f,18f,Action.Idle,0f),
                    ("game",-75f,45f,Action.Idle,0f),("run",-33f,28f,Action.Idle,0f),("sweep",-45f,34f,Action.Sweep,-23f),
                    ("cut-ready",-35f,20f,Action.Cut,57f),("cut-impact",-35f,20f,Action.Cut,-32f),
                    ("plant",-39f,28f,Action.Plant,1f),("cast",-75f,30f,Action.Cast,.6f)})
                {
                    view.elevation=sample.Item3;
                    model.Reset();
                    model.Face(DemoArt.Direction(sample.Item2));
                    model.Pose(sample.Item4,sample.Item4==Action.Idle?0:1,sample.Item5);
                    if(sample.Item1=="run")
                        for(int step=0;step<9;step++) model.Advance(1/60f,Vector2.right*.048f,true);
                    model.Renderer.BakeMesh(baked);
                    if(sample.Item1=="front") WriteSnapshot(baked);
                    if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) continue;
                    camera.orthographicSize=sample.Item4==Action.Sweep?1.76f:1.31f;
                    camera.transform.position=-ObliqueProjection.Forward(view.elevation)*6+view.Up*(1.11f*Mathf.Cos(view.elevation*Mathf.Deg2Rad));
                    if(sample.Item4==Action.Cut)
                    {
                        camera.orthographicSize=1.72f;
                        camera.transform.position+=view.Up*.38f+Vector3.right*.35f;
                    }
                    camera.transform.rotation=view.Rotation;
                    Render(camera,model,baked,sample.Item1);
                }
                Debug.Log($"BLOOD_SABER_PASS {mesh.vertexCount} vertices, {mesh.triangles.Length/3} triangles, {model.Renderer.bones.Length} bones, {SystemInfo.graphicsDeviceType}");
            }
            finally { UnityEngine.Object.DestroyImmediate(baked); UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(rig); }
        }

        static void CheckDownstroke(BloodSaberModel model,Transform saber)
        {
            // Local -X is the red edge. It should lead along the tangent of the descending arc.
            Vector3 axis=saber.TransformDirection(Vector3.down);
            Vector3 descent=Vector3.Cross(model.Root.right,axis);
            Check(Vector3.Dot(-saber.right,descent)>.999f,"Saber edge did not lead the downstroke");
        }

        internal static void WriteSnapshot(Mesh mesh,string prefix="BloodSaber")
        {
            using var file=new BinaryWriter(File.Create(Folder+prefix+".bin"));
            file.Write(mesh.vertexCount);
            foreach(var p in mesh.vertices){file.Write(p.x);file.Write(p.y);file.Write(p.z);}
            foreach(var p in mesh.normals){file.Write(p.x);file.Write(p.y);file.Write(p.z);}
            foreach(var p in mesh.uv){file.Write(p.x);file.Write(1-p.y);}
            foreach(var c in mesh.colors){file.Write(c.r);file.Write(c.g);file.Write(c.b);file.Write(c.a);}
            foreach(int index in mesh.triangles) file.Write((ushort)index);
        }

        internal static void Render(Camera camera,CultivatorRig model,Mesh mesh,string name,string prefix="BloodSaber")
            => Render(camera,model.Renderer,mesh,name,prefix);

        internal static void Render(Camera camera,SkinnedMeshRenderer renderer,Mesh mesh,string name,string prefix)
        {
            var target=RenderTexture.GetTemporary(900,900,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            var pixels=new Texture2D(900,900,TextureFormat.RGB24,false);
            try
            {
                using var commands=new CommandBuffer();
                commands.SetRenderTarget(target);
                commands.SetViewport(new Rect(0,0,target.width,target.height));
                commands.ClearRenderTarget(true,true,new Color(.028f,.048f,.066f,1));
                commands.SetViewProjectionMatrices(camera.worldToCameraMatrix,camera.projectionMatrix);
                var properties=new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                commands.DrawMesh(mesh,Matrix4x4.TRS(renderer.transform.position,renderer.transform.rotation,Vector3.one),renderer.sharedMaterial,0,0,properties);
                Graphics.ExecuteCommandBuffer(commands);
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,900,900),0,0); pixels.Apply();
                File.WriteAllBytes(Folder+prefix+"-"+name+".png",pixels.EncodeToPNG());
                Check(!ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader),"Shader failed during render");
            }
            finally
            {
                RenderTexture.active=previous;
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }
        internal static void CheckCombat(SlashArena arena, SlashEnemy enemy, EvilCultivatorBoss boss)
        {
            var player=arena.Player;
            Vector2 saved=player.transform.position;
            bool invincible=player.invincible;
            var model=boss.Model;
            try
            {
                player.invincible=true;
                Vector2 origin=boss.transform.position;
                for(int angle=0;angle<360;angle+=15)
                {
                    boss.SendMessage("Stop");
                    Vector2 direction=DemoArt.Direction(angle);
                    player.Teleport(origin+direction*1.3f);
                    boss.SendMessage("Tick",.02f);
                    Check(Vector3.Dot(model.Root.forward,direction)>.999f,"Boss snapped to an atlas direction");
                    Check(boss.CastingSkill=="饮血横斩","Expected horizontal cut");
                    boss.SendMessage("Tick",Mathf.Max(.52f,enemy.windupTime));
                    Check(Mathf.Abs(model.Tip.z-model.Grip.z)<.001f,"Sweep missed the ground plane");
                    Check(Vector3.Dot(model.Root.Find("Saber").TransformDirection(Vector3.down),direction)>.999f,
                        "The cut missed its telegraph");
                }
                boss.SendMessage("Stop");
                player.Teleport(origin+DemoArt.Direction(-46)*1.3f);
                var hand=model.Root.Find("Saber");
                var right=model.Root.Find("RightFoot");
                var left=model.Root.Find("LeftFoot");
                var effects=arena.Travel.ActiveMap.transform.Find("Final boss skill effects");
                var trail=effects.Find("Saber swing trail").GetComponent<LineRenderer>();
                var surface=effects.Find("Blood saber afterimage").GetComponent<MeshRenderer>();
                var strip=surface.GetComponent<MeshFilter>().sharedMesh;
                var particles=arena.Travel.ActiveMap.GetComponent<BeastAttackParticles>();
                bool saveFrames=captureSkillEffects && Array.IndexOf(Environment.GetCommandLineArgs(),"-bloodSaberFrames")>=0;
                if(saveFrames) Directory.CreateDirectory(Folder+"BloodSaber-Motion");
                foreach(string skill in new[]{"饮血横斩","贯血刀","裂地血潮","三途飞刃"})
                {
                    string shot=skill switch { "饮血横斩"=>"slash", "贯血刀"=>"cut", "裂地血潮"=>"tide", _=>"blades" };
                    if(captureSkillEffects)
                    {
                        float distance=shot switch { "slash"=>.88f, "tide"=>1.12f, _=>1.55f };
                        player.Teleport(origin+DemoArt.Direction(-24)*enemy.attackRange*distance);
                    }
                    boss.SendMessage("Tick",.03f);
                    Check(boss.CastingSkill==skill,"Unexpected skill, expected "+skill);
                    Vector3 rest=model.Tip;
                    bool struck=false;
                    LineRenderer[] lines=null;
                    int impactFrame=-1;
                    int cutFrames=Mathf.CeilToInt(Mathf.Max(.52f,enemy.windupTime*1.16f)*60);
                    for(int frame=0;frame<240 && !enemy.IsChasing;frame++)
                    {
                        var rotation=hand.localRotation;
                        var a=right.localPosition; var b=left.localPosition;
                        boss.SendMessage("Tick",1f/60);
                        Check(particles==null || particles.ActiveCount==0,"Unexpected scattered particles during "+skill);
                        if(captureSkillEffects)
                        {
                            if(shot=="cut")
                            {
                                if(frame==cutFrames-15) RenderSkill(arena,origin,"charge");
                                if(frame==cutFrames-3) RenderSkill(arena,origin,"swing");
                                if(impactFrame>=0 && frame==impactFrame+5) RenderSkill(arena,origin,"wake");
                            }
                            else if(impactFrame>=0 && frame==impactFrame+(shot=="slash"?6:10))
                                RenderSkill(arena,origin,shot);
                            if(saveFrames && frame%2==0)
                            {
                                string prefix=shot=="cut"?"frame":shot;
                                RenderSkill(arena,origin,$"Motion/{prefix}-{frame:D3}");
                            }
                        }
                        float turn=Quaternion.Angle(rotation,hand.localRotation);
                        Check(turn<38,$"{skill} snapped by {turn:F1} degrees on frame {frame}");
                        if(frame==26) Check(Vector3.Distance(rest,model.Tip)>.2f,"No windup for "+skill);
                        if(!struck && boss.CastingSkill==null)
                        {
                            struck=true;
                            impactFrame=frame;
                            if(captureSkillEffects && shot=="cut") RenderSkill(arena,origin,"strike");
                            lines=effects.GetComponentsInChildren<LineRenderer>(true);
                            Check(Array.Exists(lines,l=>l.enabled && l.name=="Skill core"),"Missing impact for "+skill);
                            Check(Vector3.Distance(a,right.localPosition)<.001f && Vector3.Distance(b,left.localPosition)<.001f,
                                "Feet moved on impact for "+skill);
                            if(skill=="裂地血潮") Check(Mathf.Abs(model.Tip.z)<.001f,"Ground stab");
                            if(skill=="贯血刀" || skill=="三途飞刃") CheckDownstroke(model,hand);
                            if(skill=="贯血刀" || skill=="饮血横斩")
                            {
                                Check(trail.enabled && surface.enabled,"Missing saber trail for "+skill);
                                Check(Vector3.Distance(trail.GetPosition(trail.positionCount-1),model.Tip)<.002f,
                                    "Trail missed the tip for "+skill);
                                var end=surface.transform.TransformPoint(strip.vertices[strip.vertexCount-1]);
                                Check(Vector3.Distance(end,model.Tip)<.002f,"Afterimage missed the tip for "+skill);
                            }
                        }
                    }
                    Check(struck && enemy.IsChasing,"Incomplete attack cycle for "+skill);
                    Check(!trail.enabled && !surface.enabled,"Trail remained after "+skill);
                    Check(!Array.Exists(lines,l=>l.enabled),"Lingering attack stroke after "+skill);
                    Check(Vector3.Distance(model.Tip,rest)<.002f,"Did not settle to idle after "+skill);
                }
            }
            finally
            {
                boss.SendMessage("Stop");
                player.invincible=invincible;
                player.Teleport(saved);
            }
        }

        internal static void RenderSkill(SlashArena arena,Vector2 origin,string phase)
        {
            if(!captureSkillEffects) return;
            var camera=arena.WorldCamera;
            var position=camera.transform.position;
            float size=camera.orthographicSize;
            // Combat ticks run in one editor frame, so the normal skinning pass still shows the draw.
            var model=arena.Enemies[0].GetComponent<EvilCultivatorBoss>().Model;
            var skin=model.Renderer;
            var snapshot=new GameObject("Blood Saber preview pose");
            var mesh=new Mesh();
            // Previous test hits never get their normal Update during this single-frame simulation.
            var oldHits=Array.FindAll(arena.Effects.GetComponentsInChildren<Renderer>(),r=>!r.forceRenderingOff);
            try
            {
                foreach(var hit in oldHits) hit.forceRenderingOff=true;
                skin.BakeMesh(mesh,true);
                snapshot.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
                snapshot.transform.localScale=skin.transform.lossyScale;
                Check(Vector3.Distance(snapshot.transform.TransformPoint(mesh.vertices[mesh.vertexCount-1]),model.Tip)<.002f,
                    "Preview scale does not match the animated model");
                snapshot.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=snapshot.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=skin.sharedMaterial;
                renderer.sortingOrder=skin.sortingOrder;
                var properties=new MaterialPropertyBlock();
                skin.GetPropertyBlock(properties);
                renderer.SetPropertyBlock(properties);
                skin.enabled=false;
                bool tide=phase.Contains("tide"), blades=phase.Contains("blades");
                camera.orthographicSize=tide?3.85f:blades?4.25f:2.85f;
                float pan=tide || phase=="frenzy" || phase=="mist"?0:phase.Contains("slash")?1f:2.1f;
                camera.transform.position=(Vector3)origin+Vector3.right*pan+arena.View.Up*(tide || blades ? .12f : .66f)-camera.transform.forward*16;
                RenderArena(camera,"BloodSaber-"+phase);
            }
            finally
            {
                foreach(var hit in oldHits) hit.forceRenderingOff=false;
                skin.enabled=true;
                UnityEngine.Object.DestroyImmediate(snapshot);
                UnityEngine.Object.DestroyImmediate(mesh);
                camera.transform.position=position;
                camera.orthographicSize=size;
            }
        }

        internal static void RenderArena(Camera camera, string name = "BloodSaber")
        {
            var old=camera.targetTexture;
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1600,900,24);
            var pixels=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1600,900),0,0);
                pixels.Apply();
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Folder+name+"-arena.png",pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=old;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        const string Pending="SlashDemo.BloodSaber.Arena";
        public static void RunArenaBatch()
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
            int stage=0, frame=0;
            EditorApplication.update+=Tick;
            void Tick()
            {
                try
                {
                    Check(EditorApplication.timeSinceStartup-start<100,"Arena timeout");
                    if(!EditorApplication.isPlaying)
                    {
                        if(launched || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                            EditorApplication.timeSinceStartup-start<3) return;
                        launched=true;
                        EditorApplication.isPlaying=true;
                        return;
                    }
                    if(Time.frameCount<frame+5) return;
                    var arena=UnityEngine.Object.FindAnyObjectByType<SlashArena>();
                    if(!arena || !arena.Player || !arena.Travel) return;
                    SessionState.EraseBool(Pending);
                    if(stage==0)
                    {
                        var enter=typeof(SceneTravel).GetMethod("EnterDestination",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                        Check((bool)enter.Invoke(arena.Travel,new object[]{TravelDestination.FinalBattle}),"Failed to enter arena");
                        captureSkillEffects=true;
                        SlashEnemy enemy;
                        try { enemy=SceneTravelValidation.CheckFinalBoss(arena,true); }
                        finally { captureSkillEffects=false; }
                        Check(enemy.GetComponent<EvilCultivatorBoss>().Model!=null,"3D boss missing");
                        arena.Player.Teleport(enemy.transform.position+Vector3.down*3.2f);
                        arena.Player.invincible=true;
                    }
                    else if(stage==1)
                    {
                        RenderArena(arena.WorldCamera);
                        var enemy=arena.Enemies[0];
                        enemy.TakeHit(100000,Vector2.zero,0);
                        enemy.SendMessage("Tick",4f);
                        enemy.SendMessage("Tick",.75f);
                        enemy.TakeHit(100000,Vector2.zero,0);
                        Check(!enemy.Alive,"Death check failed");
                    }
                    else
                    {
                        Debug.Log("BLOOD_SABER_ARENA_PASS");
                        EditorApplication.update-=Tick;
                        EditorApplication.Exit(0);
                    }
                    frame=Time.frameCount+(stage==0?22:0);
                    stage++;
                }
                catch(Exception error)
                {
                    SessionState.EraseBool(Pending);
                    Debug.LogError("BLOOD_SABER_ARENA_FAIL "+error);
                    EditorApplication.update-=Tick;
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
