using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlashDemo.Editor
{
    public static class SnakeAnimationValidation
    {
        const string Key = "SlashDemo.SnakeAnimationValidation";
        static SlashArena arena;
        static SlashEnemy enemy;
        static SnakeAnimation mesh;
        static SnakeCombat combat;
        static int stage, frames;
        static Vector2 origin;
        static float initialPhase, minBlend = 1;
        static double next, deadline, nextFrame;
        static void Check(bool yes, string message) { if (!yes) throw new Exception(message); }
        public static void RunBatch()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.OpenScene(SlashDemoTools.ScenePath);
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".Launch", true);
        }
        [InitializeOnLoadMethod]
        static void Hook()
        { EditorApplication.update -= Tick; EditorApplication.update += Tick; deadline = EditorApplication.timeSinceStartup + 100; next = EditorApplication.timeSinceStartup + 2; }

        static void Capture(string folder, int frame)
        {
            if(folder=="Bite") arena.Travel.ActiveMap.GetComponent<BeastAttackParticles>()?.Advance(frame<16?enemy.windupTime/16:frame<28?.02f:.046875f);
            enemy.GetComponent<SerpentGazeVfx>()?.RefreshPresentation();
            var camera = arena.WorldCamera; var old = camera.transform.position; float zoom = camera.orthographicSize;
            camera.transform.position = enemy.transform.position + arena.View.Up * 1.35f - ObliqueProjection.Forward(arena.View.elevation) * 20;
            camera.orthographicSize = 2.75f;
            if(folder=="Bite")
            {
                camera.transform.position=enemy.transform.position+arena.View.Up*.5f-ObliqueProjection.Forward(arena.View.elevation)*20;
                camera.orthographicSize=3.9f;
            }
            var image = ManorOcclusionValidation.Capture(camera);
            string path = "Verification/Artifacts/BeastParticles-v1/Gaze/" + folder;
            Directory.CreateDirectory(path); File.WriteAllBytes(path + "/frame-" + frame.ToString("D3") + ".png", image.EncodeToPNG());
            UnityEngine.Object.Destroy(image); camera.transform.position = old; camera.orthographicSize = zoom;
        }

        static void VerifyGeometry()
        {
            WildernessModelValidation.VerifyWalk(mesh,arena.View.characterScale);
            mesh.SetAttackPose(1,0,Vector2.down);
            mesh.Refresh();
            var mouth=mesh.MouthPosition;
            mesh.SetAttackPose(0,1,Vector2.down);
            mesh.Refresh();
            Check(Vector3.Distance(mouth,mesh.MouthPosition)>.6f,"Bite did not extend the neck.");
            mesh.SetAttackPose(0,0,Vector2.down);
            float phase=mesh.Phase; mesh.Advance(Vector2.one,0,true); Check(mesh.Phase==phase,"Zero-delta time advanced animation.");
            for(int i=0;i<200;i++) mesh.Advance(i%4==0?Vector2.right*.03f:Vector2.zero,.005f,true);
            Check(mesh.Blend>.9f,"High frame rate faded out movement.");
            mesh.Advance(Vector2.zero,1,false); Check(mesh.Blend==0,"Stopped snake continued swimming.");
            mesh.Refresh();
            Debug.Log("SNAKE_MESH_PASS: skinned tail, neck extension, fixed UVs, pause, stop, high FPS and shader.");
        }

        static void VerifyCombat()
        {
            enemy.moveSpeed=0; combat.Stop();
            var gaze=enemy.GetComponent<SerpentGazeVfx>();
            Check(gaze!=null && !ShaderUtil.ShaderHasError(gaze.FanRenderer.sharedMaterial.shader),"Missing gaze effect or shader error.");
            Check(gaze.FanRenderer.GetComponentsInChildren<Renderer>(true).Length==1,"Eye glow renderer still exists.");
            var settings=arena.Tuning.Settings;
            Check(Mathf.Abs(enemy.attackRange-settings.enemyRange*BearDemon.RangeScale*.9f)<.0001f,"Snake normal attack radius is not 90% of the bear claw radius.");
            Check(Mathf.Abs(enemy.windupTime-settings.enemyWindup*1.45f*.8f)<.0001f,"Snake windup did not decrease by 20%.");
            float range=enemy.attackRange,windup=enemy.windupTime;
            enemy.ApplyTuning(settings); enemy.ApplyTuning(settings);
            Check(Mathf.Abs(enemy.attackRange-range)<.0001f && Mathf.Abs(enemy.windupTime-windup)<.0001f,"Tuning compounded the skill multipliers.");
            int casts=gaze.Casts;
            float targetDistance=enemy.attackRange*.95f;
            Check(targetDistance>enemy.attackRange/1.5f+.29f,"Positive test target is still within the old hit range.");
            arena.Player.Teleport((Vector2)enemy.transform.position + Vector2.down*targetDistance);
            arena.Player.invincible=false; Physics2D.SyncTransforms();
            int health=arena.Player.Health, events=combat.DamageEvents;
            combat.Tick(.01f); Check(combat.Current==SnakeCombat.State.Windup,"Bite did not wind up.");
            Check(gaze.Visible && !gaze.BlastActive,"Cone windup did not start.");
            Vector2 aim=combat.LockedAim;
            for(int i=0;i<16;i++)
            {
                combat.Tick(enemy.windupTime/16); mesh.Refresh(); Capture("Bite",i);
                if(i==14) Check(combat.Current==SnakeCombat.State.Windup,"Windup completed before the new duration.");
            }
            // Floating-point accumulation may leave the final windup infinitesimally short.
            if(combat.Current==SnakeCombat.State.Windup) combat.Tick(.001f);
            Check(combat.Current==SnakeCombat.State.Bite && combat.DamageEvents==events,"Damage occurred before extension.");
            Check(gaze.Casts==casts,"Gaze fired before the damage frame.");
            int hp=enemy.Health; enemy.TakeHit(1,Vector2.right,99,true);
            Check(enemy.Health==hp-1 && combat.Current==SnakeCombat.State.Bite && combat.LockedAim==aim,"Hit interrupted the bite.");
            arena.TogglePause(); float progress=combat.Progress, phase=mesh.Phase;
            combat.Tick(1); Check(combat.Progress==progress && mesh.Phase==phase,"Pause advanced bite."); arena.TogglePause();
            for(int i=0;i<12;i++)
            {
                combat.Tick(SnakeCombat.BiteDuration/12); mesh.Refresh(); Capture("Bite",16+i);
                if(i==9)
                {
                    Check(gaze.BlastActive && gaze.Aim==aim && Mathf.Abs(gaze.Reach-enemy.attackRange)<.001f,"Gaze cone failed to match the locked damage arc.");
                    float gazeAge=gaze.Age; arena.TogglePause(); gaze.Advance(1);
                    Check(gaze.Age==gazeAge,"Pause advanced VFX."); arena.TogglePause();
                    var vertices=gaze.FanRenderer.GetComponent<MeshFilter>().sharedMesh.vertices;
                    for(int j=vertices.Length-49;j<vertices.Length;j++)
                        Check(Mathf.Abs(Vector2.Distance(vertices[j]-arena.View.Up*.06f,gaze.Origin)-enemy.attackRange)<.001f,"VFX extends beyond damage range.");
                    var camera=arena.WorldCamera;
                    var oldPosition=camera.transform.position; float oldZoom=camera.orthographicSize;
                    camera.transform.position=enemy.transform.position+arena.View.Up*.5f-ObliqueProjection.Forward(arena.View.elevation)*20;
                    camera.orthographicSize=3.9f;
                    var withEffect=ManorOcclusionValidation.Capture(camera);
                    gaze.FanRenderer.enabled=false;
                    var withoutEffect=ManorOcclusionValidation.Capture(camera);
                    gaze.FanRenderer.enabled=true;
                    camera.transform.position=oldPosition; camera.orthographicSize=oldZoom;
                    var a=withEffect.GetPixels32(); var b=withoutEffect.GetPixels32(); int changed=0;
                    for(int p=0;p<a.Length;p++)
                        if(Mathf.Abs(a[p].r-b[p].r)+Mathf.Abs(a[p].g-b[p].g)+Mathf.Abs(a[p].b-b[p].b)>24) changed++;
                    UnityEngine.Object.Destroy(withEffect); UnityEngine.Object.Destroy(withoutEffect);
                    Check(changed>200,"Gaze fan is invisible in the actual render: "+changed);
                    Debug.Log("SERPENT_GAZE_RENDER_PASS: cone changes "+changed+" actual pixels.");
                    BeastParticlesValidation.CaptureActual(arena,enemy.transform.position+arena.View.Up*.5f,3.9f,"Verification/Artifacts/BeastParticles-v1/Snake-gaze-impact.png");
                }
            }
            Check(combat.DamageEvents==events+1 && arena.Player.Health<health,"Peak extension did not deal one hit.");
            Check(gaze.Casts==casts+1,"Gaze did not fire exactly once at the damage frame.");
            Check(arena.Travel.ActiveMap.GetComponent<BeastAttackParticles>().GazeEvents==1,"Actual gaze attack emitted no venom motes.");
            Debug.Log("GAZE_PARTICLES_PASS: actual gaze damage frame emits venom motes and gold flecks without eye glow.");
            for(int i=0;i<16;i++) { combat.Tick(SnakeCombat.RecoveryDuration/16); mesh.Refresh(); Capture("Bite",28+i); }
            Check(combat.DamageEvents==events+1,"Bite dealt repeat damage.");
            Check(!gaze.Visible,"Gaze did not fade after recovery.");
            combat.Stop(); combat.Tick(.01f); aim=combat.LockedAim;
            arena.Player.Teleport((Vector2)enemy.transform.position - aim*1.65f); Physics2D.SyncTransforms();
            combat.Tick(enemy.windupTime+.01f); combat.Tick(SnakeCombat.BiteDuration*.6f);
            Check(combat.LockedAim==aim && combat.DamageEvents==events+1,"Locked bite tracked or hit a dodging player.");
            Check(gaze.Casts==casts+2 && gaze.BlastActive,"A missed attack should still show its cone.");
            combat.Stop();
            arena.Player.Teleport((Vector2)enemy.transform.position+Vector2.down*enemy.attackRange*.9f);
            combat.Tick(.01f); aim=combat.LockedAim;
            float oldRange=enemy.attackRange/.8f;
            arena.Player.Teleport((Vector2)enemy.transform.position+aim*(oldRange*.95f)); Physics2D.SyncTransforms();
            Check(oldRange*.95f>enemy.attackRange+.29f,"Range-shrink miss test is inside the new collision allowance.");
            combat.Tick(enemy.windupTime+.01f); combat.Tick(SnakeCombat.BiteDuration*.6f);
            Check(combat.DamageEvents==events+1,"A target only inside the previous 20% larger radius was still hit.");
            enemy.gameObject.SetActive(false); Check(combat.Current==SnakeCombat.State.Pursuit,"Disable did not clean up bite.");
            Check(!gaze.Visible,"Disable leaked the gaze effect.");
            enemy.gameObject.SetActive(true); combat.Stop();
            enemy.TakeHit(100000,Vector2.zero,0); combat.Tick(1);
            Check(!enemy.Alive && combat.DamageEvents==events+1 && !enemy.GetComponent<ObliqueActor>().GroundWarning.gameObject.activeSelf,"Death left an active bite.");
            Check(!gaze.Visible,"Death leaked the gaze effect.");
            Check(arena.Travel.TrySkipLoot() && !arena.Paused,"Close the reward panel before waiting for death animations.");
            Debug.Log("SERPENT_GAZE_PASS: no eye glow; 20% smaller attack radius with inside hit and former-range miss; 20% shorter windup; stable tuning multipliers; single burst on damage frame, correct locked cone/range, pause, fade, visible miss and disable/death cleanup.");
            Debug.Log("SNAKE_BITE_PASS: windup, animated extension and single synchronized hit; recovery; locked aim/dodge; pause; hit immunity; disable and death cleanup.");
        }

        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||EditorApplication.isCompiling||EditorApplication.isUpdating) return;
            try
            {
                if(SessionState.GetBool(Key+".Launch",false))
                { SessionState.SetBool(Key+".Launch",false); EditorApplication.isPlaying=true; return; }
                if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Timeout at "+stage);
                if(!EditorApplication.isPlaying) return;
                if(stage==2 && enemy!=null && EditorApplication.timeSinceStartup>=nextFrame)
                {
                    nextFrame=EditorApplication.timeSinceStartup+.055;
                    if(frames>2) minBlend=Mathf.Min(minBlend,mesh.Blend);
                    Capture("Live",frames++);
                }
                if(EditorApplication.timeSinceStartup<next) return;
                switch(stage)
                {
                    case 0:
                        arena=UnityEngine.Object.FindAnyObjectByType<SlashArena>(); if(arena==null||arena.Travel==null) return;
                        arena.Player.Teleport(SceneTravel.ManorGate.center); stage=1; next=EditorApplication.timeSinceStartup+.3; break;
                    case 1:
                        WildernessEncounterValidation.Enter(arena,WildernessCreature.Snake);
                        enemy=arena.Enemies[1];
                        foreach(var other in new[]{arena.Enemies[0],arena.Enemies[2],arena.Enemies[3]}) { other.gameObject.SetActive(false); arena.UnregisterEnemy(other); }
                        mesh=enemy.GetComponent<SnakeAnimation>(); combat=enemy.GetComponent<SnakeCombat>();
                        Check(mesh!=null&&combat!=null,"Missing snake animation/combat.");
                        origin=enemy.transform.position; initialPhase=mesh.Phase;
                        stage=2; next=EditorApplication.timeSinceStartup+1.6; break;
                    case 2:
                        Check(Vector2.Distance(origin,enemy.transform.position)>.5f&&frames>=8&&minBlend>.7f&&mesh.Phase!=initialPhase,"Live pursuit did not sustain animation.");
                        arena.TogglePause(); VerifyGeometry(); arena.TogglePause(); VerifyCombat();
                        stage=3; next=EditorApplication.timeSinceStartup+.7; break;
                    case 3:
                        Check(enemy==null,"Death did not release the animated mesh.");
                        arena.Restart(); Check(arena.Enemies.Count==3,"Restart did not restore manor.");
                        SessionState.SetBool(Key,false); Debug.Log("SNAKE_ANIMATION_PASS: geometry, actual pursuit, bite timing/dodge, pause, death and cleanup verified; rendered walk/bite sequences.");
                        EditorApplication.Exit(0); break;
                }
            }
            catch(Exception ex)
            { SessionState.SetBool(Key,false); Debug.LogError("SNAKE_ANIMATION_FAIL: stage="+stage+" "+ex); EditorApplication.Exit(1); }
        }
    }
}
