using System;
using System.IO;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SlashDemo.Editor
{
    public static class Hero360Validation
    {
        static int count;
        static void Check(bool condition, string message)
        { if (!condition) throw new Exception(message); count++; }

        [MenuItem("Tools/Slash Demo/Validate 360 Hero")]
        public static void ValidateAndRender()
        {
            count = 0;
            var root = new GameObject("360 prototype validation") { hideFlags = HideFlags.HideAndDontSave };
            Hero360Model model = null;
            try
            {
                var view = root.AddComponent<ObliqueView>(); view.characterScale = 1;
                model = new Hero360Model(root.transform, view);
                Check(!ShaderUtil.ShaderHasError(model.Renderer.sharedMaterial.shader), "360 toon shader failed to import.");
                Check(model.Renderer.sharedMaterial.GetTexture("_DetailAtlas") == Resources.Load<Texture2D>("SlashDemo/WhiteSwordsmanAtlas"),
                    "Detailed model no longer references the original painted fabric.");
                Check(model.Renderer.sharedMaterial.GetTexture("_PortraitAtlas") is Texture2D,
                    "Missing original directional portrait.");
                foreach (float elevation in new[] { 30f, 45f, 65f })
                {
                    view.elevation = elevation;
                    for (int angle = 0; angle < 360; angle += 5)
                    {
                        Vector2 aim = DemoArt.Direction(angle);
                        Build(model, view, aim, SwordMotion.Evaluate(SwordMotion.Defaults()[0], 1), false, 0, true);
                        Check(Vector3.Dot(model.Root.forward, (Vector3)aim.normalized) > 0.99999f,
                            "Hero stopped facing its aim along the ground.");
                        Check(Vector3.Dot(model.Root.up, ObliqueProjection.GroundNormal) > .99999f,
                            "The hero's upright axis follows the view instead of the ground.");
                        Check(model.Mesh.vertexCount > 1000 && model.Mesh.bounds.size.z > 0.1f, "Hero has no 3D volume.");
                        Check(model.Mesh.vertexCount < 100000 && model.Mesh.indexFormat == IndexFormat.UInt32 && model.Mesh.uv.Length == model.Mesh.vertexCount
                            && model.Mesh.uv2.Length == model.Mesh.vertexCount
                            && model.Mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord1) == 4,
                            "Detail geometry lost its UVs or exceeded its prototype vertex budget.");
                        foreach (var v in model.Mesh.vertices)
                            Check(float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z), "Mesh contains nonfinite vertices.");
                    }
                }
                view.elevation = 45;
                foreach (float scale in new[] { 1f, 1.25f, 1.6f })
                {
                    view.characterScale = scale;
                    var rest = SwordMotion.Evaluate(SwordMotion.Defaults()[0],1);
                    Build(model,view,Vector2.right,rest,false,0,true);
                    float length = Vector3.Distance(model.WorldSocket,model.WorldCaseEnd);
                    Check(Mathf.Abs(length-model.VisibleBladeLength)<.0001f &&
                        Vector3.Distance(model.WorldTip,model.WorldCaseEnd)<.0001f,"Sheathed tip missed the end cap");
                    Check(Vector3.Distance(model.RightPalm,model.HandFocus)>.22f*scale &&
                        Vector3.Distance(model.LeftPalm,model.WorldSocket)>.12f*scale,"Hands must rest clear of the belted sword");
                    Build(model,view,Vector2.right,rest,false,0,true,SwordMotion.ExtractFraction);
                    Check(Vector3.Distance(model.WorldTip,model.WorldSocket)<.0001f,"Sword rotated before clearing the case");
                    Build(model,view,Vector2.right,rest,false,0,false);
                    Check(Mathf.Abs(model.VisibleBladeLength-length)<.0001f,"Drawing changed the blade length");
                    Check(Vector3.Distance((model.RightPalm+model.LeftPalm)*.5f,model.HandFocus)<.0001f,
                        "Two hands must straddle the handle centre");
                }
                view.characterScale = 1;
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    var rest = SwordMotion.Evaluate(SwordMotion.Defaults()[0],1);
                    foreach(var sample in new[]{("palm",Vector2.down,true),("knuckles",new Vector2(.83f,-.558f).normalized,true),
                        ("both",new Vector2(.65f,-.76f).normalized,false),("reverse",new Vector2(-.97f,.24f).normalized,false)})
                    {
                        Build(model,view,sample.Item2,rest,false,0,sample.Item3);
                        Render(model,view,"Verification/Artifacts/Hero360-"+sample.Item1+".png",.166f,
                            Vector3.Dot(model.HandFocus,view.Up),768,model.HandFocus.x);
                    }
                }
                foreach (var strike in SwordMotion.Defaults())
                    for (int frame = 0; frame <= 20; frame++)
                    {
                        float time = frame / 20f;
                        BuildCombo(model,view,Vector2.down,strike,time,0,0);
                        if (time >= strike.windupRatio && time <= strike.windupRatio + strike.activeRatio)
                            CheckComboCut(model,view,strike.action);
                        Check(model.Mesh.triangles.Length > 3000, "Attack pose lost geometry.");
                        Check(model.MinHandRadius>=.016f,$"Hand intersects the grip during {strike.action} t={time} radius={model.MinHandRadius}");
                    }
                var finish = SwordMotion.Defaults()[2];
                foreach (var sample in new[] { ("front",Vector2.down,.28f), ("side",Vector2.right,.535f), ("end",Vector2.right,.64f) })
                {
                    BuildCombo(model,view,sample.Item2,finish,sample.Item3,1,0);
                    CheckComboCut(model,view,finish.action);
                    if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                        Render(model,view,"Verification/Artifacts/Hero360-finish-"+sample.Item1+".png",1.50f,.54f,768);
                }
                model.SetCharge(1);
                foreach (Vector2 aim in new[] { Vector2.down, Vector2.right, Vector2.up, Vector2.left })
                    for (int i = 0; i <= 12; i++)
                    {
                        var heavy = SwordMotion.HeavyPose(1,true,i/12f,0,0);
                        Build(model,view,aim,heavy,true,0,false);
                        if (i >= 3) CheckHorizontalCut(model);
                        model.BladeTrail(heavy,aim,model.Root.parent.position,out _,out Vector2 tip);
                        Check(Vector2.Distance(tip,model.EffectPoint(model.WorldTip)) < .0001f,"Heavy trail detached from the mesh");
                    }
                Build(model, view, Vector2.down, SwordMotion.HeavyPose(1, false, 0, 0, 0), true, 0, false);
                bool hdr = false;
                foreach (var c in model.Mesh.colors) if (c.b > 1.5f) hdr = true;
                Check(hdr, "Charged 3D blade lost its HDR brightness.");
                model.SetCharge(0);
                foreach (var entry in new[] { ("front", Vector2.down), ("side", Vector2.right), ("back", Vector2.up), ("diagonal", new Vector2(-0.6f, -0.8f)) })
                {
                    Build(model, view, entry.Item2, SwordMotion.Evaluate(SwordMotion.Defaults()[0], 1), false, 0, true);
                    Export(model, "Verification/Artifacts/Hero360-" + entry.Item1 + ".obj");
                    if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) continue;
                    string path = "Verification/Artifacts/Hero360-" + entry.Item1;
                    Render(model, view, path + ".png");
                    if (entry.Item1 == "front") Render(model,view,path+"-costume.png",.37f,.825f);
                    if (entry.Item1 == "side") Render(model,view,path+"-shoulder.png",.255f,.96f,800,.052f);
                    if (entry.Item1 != "back") Render(model, view, path + "-portrait.png", .21f, Hero360Model.PortraitHeight);
                }
                ValidateLeftDraw(model,view);
                ValidateMotion(model, view);
                ValidateDiagonalCuts(model,view);
                ValidateHorizontalFinish(model,view);
                ValidateShoulder(model,view);
                Debug.Log("HERO360_NATIVE_PASS: " + count + " checks; OBJ snapshots in Verification/Artifacts/Hero360-*.obj. "
                    + (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ? "No GPU: PNG and actual shader rendering were not tested. " : "Four full-length previews, three portraits and a costume detail generated. ")
                    + "No scene was saved or rebuilt.");
            }
            finally
            {
                model?.Dispose(); UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void CheckHorizontalCut(Hero360Model model)
        {
            Vector3 groundNormal = ObliqueProjection.GroundNormal;
            Check(Mathf.Abs(Vector3.Dot(model.WorldTip-model.WorldGrip,groundNormal)) < .0001f,"Tip drifted above or below the grip");
            Check(Vector3.Dot(model.BladeNormal,groundNormal) > .9999f,"Broad face tilted out of the horizontal plane");
        }

        static void BuildCombo(Hero360Model model, ObliqueView view, Vector2 aim, SlashPlayer.Strike strike, float time,
            float incoming, float outgoing)
        {
            float release = HeroArmMath.SingleHandWeight(true,(int)strike.action,false,true,time,strike.windupRatio,strike.activeRatio,incoming,outgoing);
            Build(model,view,aim,SwordMotion.EvaluateCombo(strike,time,incoming,outgoing),true,release,false);
        }

        static void CheckComboCut(Hero360Model model,ObliqueView view,SwordAction action)
        {
            Vector3 normal = model.Root.InverseTransformDirection(model.BladeNormal);
            float scale = view.characterScale;
            float clearance = Vector3.Distance(model.LeftPalm,model.RightPalm)/scale;
            Check(clearance > (action == SwordAction.WideCleave ? .25f : .19f),
                $"Off hand too close during {action}: {clearance}");
            Check(Mathf.Abs(Vector3.Distance(model.RightPalm,model.WorldGrip)/scale-.121f)<.001f,
                "Sword hand missed the middle of the hilt during " + action);
            if (action == SwordAction.WideCleave)
            {
                CheckHorizontalCut(model);
                return;
            }
            float direction = action == SwordAction.Cleave ? 1 : -1;
            Check(normal.x * direction > .55f && normal.y > .70f && Mathf.Abs(normal.z) < .0001f,
                "Blade face does not follow the diagonal sweep plane");
        }

        static void ValidateShoulder(Hero360Model model, ObliqueView view)
        {
            const string dir = "Verification/Artifacts/Hero360-Shoulder/";
            var lift = SwordMotion.Defaults()[0];
            float scale = view.characterScale;
            Vector3 previous = default;
            float initialHeight = 0;
            for (int i = 0; i <= 40; i++)
            {
                float t = i/40f;
                // Exercise the shoulder in isolation with a raised, one-handed pose.
                var pose = SwordMotion.EvaluateCombo(lift,t,0,0);
                pose.grip.y = Mathf.Lerp(-.06f, -.475f, pose.cutWeight);
                pose.angle = Mathf.Lerp(-25, -108, pose.cutWeight);
                pose.cutTilt = 72 * pose.cutWeight;
                pose.tip = pose.grip + DemoArt.Direction(pose.angle) * pose.bladeLength;
                pose.freeArm = new Vector3(-.22f,-.38f,-.06f);
                Build(model,view,Vector2.right,pose,true,pose.cutWeight,false);
                Vector3 shoulder = model.Root.InverseTransformPoint(model.RightShoulder);
                if (i == 0) initialHeight = shoulder.y;
                else Check(Vector3.Distance(previous,shoulder)<.045f,"Shoulder jumps between adjacent poses");
                if (i == 11)
                {
                    Check(shoulder.y > initialHeight+.018f,"Shoulder stayed fixed as the arm rose");
                    Check(shoulder.y > model.Root.InverseTransformPoint(model.LeftShoulder).y+.012f,
                        "Both shoulders shrugged during a one-arm lift");
                }
                if (i == 40) Check(shoulder.y < initialHeight+.01f,"Shoulder failed to settle");
                previous = shoulder;
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    Render(model,view,dir+i.ToString("D3")+".png",.405f*scale,1.01f*scale,640,.165f*scale);
            }
        }

        static void ValidateLeftDraw(Hero360Model model, ObliqueView view)
        {
            var first = SwordMotion.Defaults()[0];
            var ready = SwordMotion.EvaluateCombo(first,0,0,0);
            foreach (Vector2 aim in new[]{Vector2.down,Vector2.left,Vector2.up,Vector2.right})
            {
                Vector3 previous = default;
                for (int i=0; i<=100; i++)
                {
                    float draw = i/100f;
                    Build(model,view,aim,ready,true,i==100?1:0,i<100,draw);
                    bool pulling = draw < SwordMotion.ExtractFraction;
                    Check(model.CaseVisible == pulling,"Case visibility out of sync with the draw");
                    Check(model.MinHandRadius >= .016f,"Hand penetrated the handle");
                    bool grasped = draw >= Hero360Model.GraspFraction;
                    if (grasped)
                        Check(Vector3.Distance(model.RightPalm,model.HandFocus)<.0001f,"Right hand left the handle");
                    else
                        Check(Vector3.Distance(model.WorldTip,model.WorldCaseEnd)<.0001f,"Blade moved before both hands arrived");
                    Vector3 wrist = model.Root.InverseTransformPoint(model.LeftWrist);
                    if (i>0) Check(Vector3.Distance(wrist,previous)<.055f,"Left wrist jumped at release");
                    previous=wrist;
                    if (!pulling) continue;
                    Vector3 axis = (model.WorldCaseEnd-model.WorldSocket).normalized;
                    Check(model.Root.InverseTransformPoint(model.WorldSocket).x<-.15f &&
                        model.Root.InverseTransformPoint(model.WorldCaseEnd).x<-.15f,"Case crossed to the right hip");
                    if (grasped) Check(Vector3.Distance(model.LeftPalm,model.WorldSocket+axis*(.105f*view.characterScale))<.0001f,
                        "Left hand slipped off the case");
                    Check(Vector3.Cross(model.WorldTip-model.WorldSocket,axis).magnitude<.0001f &&
                        Vector3.Dot(model.WorldTip-model.WorldSocket,axis)>0,"Tip left the case too early");
                    Check(model.MinCaseClearance>=1f,$"Hand intersects case at {draw}: {model.MinCaseClearance}");
                }
            }
        }

        static void ValidateHorizontalFinish(Hero360Model model, ObliqueView view)
        {
            const string dir = "Verification/Artifacts/Hero360-Finisher/";
            var strike = SwordMotion.Defaults()[2];
            Vector2 aim = Vector2.down;
            float scale = view.characterScale;
            Vector3 origin = model.Root.parent.position;
            Vector3 previousWrist = default, previousElbow = default;
            for (int i = 0; i <= 80; i++)
            {
                float t = i/80f;
                if (i > 0) model.AdvanceWalk(Vector2.zero,strike.duration/80,false);
                BuildCombo(model,view,aim,strike,t,1,0);
                Check(model.MinHandRadius >= .016f,$"Finisher hand contact at {t}: {model.MinHandRadius}");
                Check(Vector3.Distance(model.LeftPalm,model.LeftShoulder)<.59f*scale,"Free arm stretched");
                Vector3 wrist = model.Root.InverseTransformPoint(model.LeftWrist);
                Vector3 elbow = model.Root.InverseTransformPoint(model.LeftElbow);
                if (i > 0)
                    Check(Vector3.Distance(wrist,previousWrist)<.075f && Vector3.Distance(elbow,previousElbow)<.065f,
                        $"Left arm jumped during release or recovery at {t}");
                previousWrist = wrist;
                previousElbow = elbow;
                if (i == 80)
                    Check(Vector3.Distance(model.LeftPalm,model.RightPalm)<.10f*scale,"Hands failed to meet");
                if (t >= strike.windupRatio && t <= strike.windupRatio + strike.activeRatio)
                {
                    CheckComboCut(model,view,strike.action);
                    Vector3 shoulder = model.Root.InverseTransformPoint(model.LeftShoulder);
                    Check(elbow.y < shoulder.y - .14f && wrist.y < elbow.y && wrist.z > elbow.z + .08f,
                        $"Left elbow or wrist folded behind the body at {t}");
                    Check(Mathf.Abs(Vector3.Distance(shoulder,elbow)-.245f)<.005f
                        && Mathf.Abs(Vector3.Distance(elbow,wrist)-.183f)<.005f,"Left arm changed length during sweep");
                    var sample = SwordMotion.EvaluateCombo(strike,t,1,0);
                    model.BladeTrail(sample,aim,origin,out _,out Vector2 tip);
                    Check(Vector2.Distance(tip,model.EffectPoint(model.WorldTip)) < .0001f,"Sweep trail detached");
                    Vector2 direction = SwordMotion.ToWorld(SwordMotion.EvaluateAttack(strike,t).tip,aim).normalized;
                    Check(Vector2.Dot(direction,((Vector2)(model.WorldTip-origin)).normalized) > .99999f,
                        "Third cut diverged from the hit angle");
                    Check(Mathf.Abs(Vector3.Dot(model.WorldTip-origin,ObliqueProjection.GroundNormal)
                        - model.SweepHeight) < .0001f,"Sweep changed height");
                }
                if (i % 2 == 0 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    Render(model,view,dir+(i/2).ToString("D3")+".png",1.27f*scale,.44f*scale,640);
            }
        }

        static void ValidateDiagonalCuts(Hero360Model model,ObliqueView view)
        {
            const string dir = "Verification/Artifacts/Hero360-Diagonal/";
            bool gpu = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var attacks = SwordMotion.Defaults();
            var aim = new Vector2(.28f,-.96f);
            for (int hit = 0; hit < 2; hit++)
            {
                var strike = attacks[hit];
                // Scrub both a stopped swing and early/late buffered combos.
                foreach (float link in new[] { 0f, .5f, 1f })
                {
                    Vector3 wrist = default, elbow = default;
                    for (int frame = 0; frame <= 100; frame++)
                    {
                        float t = frame / 100f;
                        BuildCombo(model,view,aim,strike,t,hit == 0 ? 0 : link,link);
                        var nextWrist = model.Root.InverseTransformPoint(model.LeftWrist);
                        var nextElbow = model.Root.InverseTransformPoint(model.LeftElbow);
                        if (frame > 0)
                            Check(Vector3.Distance(nextWrist,wrist)<.065f && Vector3.Distance(nextElbow,elbow)<.065f,
                                $"Off arm jumped during cut {hit+1} at {t}, link={link}");
                        wrist = nextWrist;
                        elbow = nextElbow;
                        Check(model.MinHandRadius >= .016f, $"Grip contact during cut {hit+1} at {t}, link={link}");
                        if (frame == 100)
                        {
                            BuildCombo(model,view,aim,attacks[hit+1],0,link,0);
                            Check(Vector3.Distance(nextWrist,model.Root.InverseTransformPoint(model.LeftWrist))<.0001f &&
                                Vector3.Distance(nextElbow,model.Root.InverseTransformPoint(model.LeftElbow))<.0001f,
                                $"Off arm discontinuity after cut {hit+1}, link={link}");
                        }
                    }
                }
                float direction = hit == 0 ? 1 : -1;
                Vector3 previous = default;
                for (int i = 0; i <= 16; i++)
                {
                    float time = strike.windupRatio + strike.activeRatio * i / 16;
                    BuildCombo(model,view,Vector2.right,strike,time,0,0);
                    CheckComboCut(model,view,strike.action);
                    Vector3 local = model.Root.InverseTransformDirection(model.WorldTip-model.WorldGrip);
                    if (i == 0) Check(local.x*direction < -.3f && local.y > .25f,"Incorrect upper corner");
                    if (i == 16) Check(local.x*direction > .3f && local.y < -.25f,"Incorrect lower corner");
                    if (i > 0)
                    {
                        Vector3 delta = model.WorldTip-previous;
                        Check(Vector3.Dot(delta,ObliqueProjection.GroundNormal) < 0 && Mathf.Abs(Vector3.Dot(delta,model.BladeNormal)) < .0001f,
                            "The edge left the descending path");
                    }
                    previous = model.WorldTip;
                    if (gpu && (i == 0 || i == 16))
                        Render(model,view,dir+"side-"+hit+"-"+i+".png",1.19f,.91f,768,.38f);
                }
            }
            for (int i = 0; i < 63; i++)
            {
                int hit = i < 17 ? 0 : i < 35 ? 1 : 2;
                float time = Mathf.Clamp01((i - (hit == 0 ? 0 : hit == 1 ? 17 : 35)) / (60 * attacks[hit].duration));
                model.AdvanceWalk(Vector2.zero,1f/60,false);
                BuildCombo(model,view,aim,attacks[hit],time,hit>0?1:0,hit<2?1:0);
                Check(model.MinHandRadius >= .016f,"Hand intersects grip during the linked diagonal cuts");
                if (gpu) Render(model,view,dir+i.ToString("D3")+".png",1.37f,1.21f,624,.10f);
            }
        }

        static void Build(Hero360Model model, ObliqueView view, Vector2 aim, SwordMotion.Pose pose, bool attack, float relaxed, bool sheathed, float amount=0)
        {
            model.SetFacing(aim);
            if (sheathed) pose = SwordMotion.EquipPose(pose, amount, out _);
            model.SetBodyPose(pose, attack, view);
            model.BuildFrame(sheathed && amount < SwordMotion.ExtractFraction, relaxed, sheathed ? amount : 1);
            Check(Mathf.Abs(model.VisibleBladeLength-SwordMotion.CarryLength*view.characterScale)<.0001f,"Blade no longer fits the scabbard");
        }

        static void Export(Hero360Model model, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var writer = new StreamWriter(path))
            {
                writer.WriteLine("# World-space pose with the original cloth and portrait sampled into linear vertex RGB.");
                Vector3[] vertices = model.Mesh.vertices; Color[] colors = model.Mesh.colors;
                Vector2[] uv0 = model.Mesh.uv, surfaces = model.Mesh.uv2;
                var material = model.Renderer.sharedMaterial;
                var silk = (Texture2D)material.GetTexture("_DetailAtlas");
                var portrait = (Texture2D)material.GetTexture("_PortraitAtlas");
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = model.Root.TransformPoint(vertices[i]); Color c = colors[i];
                    int id = Mathf.RoundToInt(surfaces[i].y);
                    if (id != 0)
                    {
                        var sample = (id == 6 ? portrait : silk).GetPixelBilinear(uv0[i].x, uv0[i].y);
                        if (id == 6) c = Color.Lerp(c, sample, sample.a * surfaces[i].x);
                        else if (id == 5 || id == 7) c *= Color.Lerp(Color.white, sample, sample.a);
                        else c *= Mathf.Lerp(1, Mathf.Clamp(sample.grayscale / .88f,.61f,1.1f), sample.a * surfaces[i].x);
                    }
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "v {0} {1} {2} {3} {4} {5}", p.x, p.y, p.z, c.r, c.g, c.b));
                }
                foreach (var uv in model.Mesh.uv) writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "vt {0} {1}", uv.x, uv.y));
                foreach (var normal in model.Mesh.normals)
                {
                    Vector3 n = model.Root.TransformDirection(normal);
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "vn {0} {1} {2}", n.x, n.y, n.z));
                }
                int[] indices = model.Mesh.triangles;
                string Corner(int index) => $"{index}/{index}/{index}";
                for (int i = 0; i < indices.Length; i += 3)
                    writer.WriteLine($"f {Corner(indices[i]+1)} {Corner(indices[i+1]+1)} {Corner(indices[i+2]+1)}");
            }
        }
        static void ValidateMotion(Hero360Model model,ObliqueView view)
        {
            const string dir = "Verification/Artifacts/Hero360-";
            bool gpu = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var attacks = SwordMotion.Defaults();
            var aim = new Vector2(.83f,-.558f).normalized;
            var idle = SwordMotion.Evaluate(attacks[0],1);
            // Match SlashArena's scale and base movement speed in the recording.
            const float scale = 1.25f;
            view.characterScale = scale;
            Vector3 right = default, left = default;
            float minRadius = float.PositiveInfinity, peakHair = 0, peakHem = 0;
            for (int i=0; i<=80; i++)
            {
                Build(model,view,aim,idle,false,0,true,i/80f);
                if (model.MinHandRadius<.016f) Debug.LogWarning($"HERO360_CONTACT draw={i/80f} radius={model.MinHandRadius}");
                minRadius = Mathf.Min(minRadius,model.MinHandRadius);
            }
            Vector2 ground = Vector2.zero;
            const float dt = 1f/30;
            for(int i=0;i<135;i++)
            {
                bool running = i>=6 && i<40;
                bool dash = i>=28 && i<33;
                if(running) ground += aim*((dash?10f:5.4f)*dt);
                model.AdvanceWalk(ground,dt,dash);
                bool attacking = i>=55 && i<87;
                int hit = i<64?0:i<73?1:2;
                float time = Mathf.Clamp01((i-(hit==0?55:hit==1?64:73))/(hit==2?13f:8f));
                float draw = Mathf.Min(Mathf.Clamp01((i-41)/12f),Mathf.Clamp01((111-i)/12f));
                if (attacking) BuildCombo(model,view,aim,attacks[hit],time,hit>0?1:0,hit<2?1:0);
                else Build(model,view,aim,idle,false,0,draw<1,draw);
                if (running && draw==0)
                    Check(Vector3.Distance(model.RightPalm,model.HandFocus)>.22f*scale &&
                        Vector3.Distance(model.LeftPalm,model.WorldSocket)>.10f*scale,"Walking hands grabbed the belted sword");
                if (i == 54) { right = model.RightAnkle; left = model.LeftAnkle; }
                minRadius = Mathf.Min(minRadius,model.MinHandRadius);
                if (attacking)
                {
                    if (time >= attacks[hit].windupRatio && time <= attacks[hit].windupRatio + attacks[hit].activeRatio)
                        CheckComboCut(model,view,attacks[hit].action);
                    Check(Vector3.Distance(right,model.RightAnkle)<.0001f && Vector3.Distance(left,model.LeftAnkle)<.0001f,
                        "A support foot moved during the stationary combo");
                    peakHair = Mathf.Max(peakHair,model.HairSwing);
                    peakHem = Mathf.Max(peakHem,model.HemSwing);
                }
                if(i==24) Check(model.HairSwing>.05f && model.HemSwing>.05f,"No movement response");
                if (!gpu) continue;
                if(i==0) Render(model,view,dir+"hand.png",.24f*scale,.75f*scale,1024,.08f*scale);
                if(i==54 || i==78) Render(model,view,dir+(i==54?"grasp":"grasp-cut")+".png",.226f*scale,
                    Vector3.Dot(model.HandFocus,view.Up),1024,model.HandFocus.x);
                if(i==60 || i==80 || i==81) Render(model,view,dir+"cut"+i+".png",1.1f*scale,.9f*scale,1024,.25f*scale);
                if(i==27) Render(model,view,dir+"run.png",.98f*scale,.7f*scale);
                float zoom = Mathf.Min(Mathf.SmoothStep(0,1,(i-36)/16f),Mathf.SmoothStep(0,1,(116-i)/14f));
                Render(model,view,dir+"Motion/"+i.ToString("D3")+".png",(.89f+.23f*zoom)*scale,(.70f+.26f*zoom)*scale,576,(.34f*zoom-.09f)*scale);
            }
            Debug.Log($"HERO360_MOTION minRadius={minRadius} attack={peakHair}/{peakHem} settled={model.HairSwing}/{model.HemSwing}");
            Check(peakHair>.055f && peakHem>.055f,"No attack response");
            Check(model.HairSwing<.003f && model.HemSwing<.003f,"Drape failed to settle");
            Check(minRadius>=.016f,"Closed hand intersects the grip");
        }
        static void Render(Hero360Model model, ObliqueView view, string path, float size = .79f, float height = .49f, int resolution=1024,float horizontal=0)
        {
            var go = new GameObject("360 preview camera") { hideFlags = HideFlags.HideAndDontSave };
            var target = RenderTexture.GetTemporary(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Texture2D pixels = null;
            try
            {
                var camera = go.AddComponent<Camera>(); camera.enabled = false;
                camera.orthographic = true; camera.orthographicSize = size; camera.aspect = 1;
                camera.nearClipPlane = 0.1f; camera.farClipPlane = 20;
                camera.transform.position = -ObliqueProjection.Forward(view.elevation) * 6 + view.Up * height + Vector3.right*horizontal;
                camera.transform.rotation = view.Rotation;
                using (var commands = new CommandBuffer())
                {
                    commands.SetRenderTarget(target);
                    commands.SetViewport(new Rect(0, 0, target.width, target.height));
                    commands.ClearRenderTarget(true, true, new Color(0.028f, 0.048f, 0.066f, 1));
                    commands.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
                    commands.DrawMesh(model.Mesh, model.Root.localToWorldMatrix, model.Renderer.sharedMaterial, 0, 0);
                    Graphics.ExecuteCommandBuffer(commands);
                }
                RenderTexture.active = target;
                pixels = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0); pixels.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, pixels.EncodeToPNG());
                Check(!ShaderUtil.ShaderHasError(model.Renderer.sharedMaterial.shader), "Shader failed during native rendering.");
            }
            finally
            {
                RenderTexture.active = previous;
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(go);
            }
        }
        public static void RunBatch()
        {
            try
            {
                // A batch launch can start without a scene. Exiting that way leaves the
                // next interactive session in Untitled, even with the arena in Build Settings.
                if (Application.isBatchMode && SceneManager.sceneCount <= 1 &&
                    string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                    EditorSceneManager.OpenScene(SlashDemoTools.ScenePath);
                ValidateAndRender();
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogError("HERO360_NATIVE_FAIL: " + error); EditorApplication.Exit(1); }
        }

        const string PlayCheck = "SlashDemo.CheckHero360";
        public static void RunArenaBatch()
        {
            SessionState.SetBool(PlayCheck, true);
            WatchArena();
        }

        [InitializeOnLoadMethod]
        static void WatchArena()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(PlayCheck, false)) return;
            int phase = 0, frame = 0;
            bool starting = false;
            double ready = EditorApplication.timeSinceStartup + 3;
            double deadline = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update += Tick;
            void Tick()
            {
                try
                {
                    Check(EditorApplication.timeSinceStartup < deadline, "Arena timed out in phase " + phase);
                    // Enter only after startup imports and assembly reloads have settled.
                    if (!EditorApplication.isPlaying)
                    {
                        if (starting || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                            EditorApplication.timeSinceStartup < ready) return;
                        starting = true;
                        EditorSceneManager.OpenScene(SlashDemoTools.ScenePath);
                        EditorApplication.isPlaying = true;
                        return;
                    }
                    SessionState.EraseBool(PlayCheck);
                    if (Time.frameCount < frame + 4) return;
                    var arena = UnityEngine.Object.FindAnyObjectByType<SlashArena>();
                    if (arena == null || arena.Player == null) return;
                    var player = arena.Player;
                    var hero = player.GetComponent<HeroAppearance>();
                    Check(hero != null && hero.Continuous3D && hero.ContinuousModel.Mesh.vertexCount > 1000,
                        "Arena did not initialize the 3D hero.");
                    if (phase == 0)
                    {
                        Time.captureFramerate = 60;
                        float elevation = Mathf.Asin(Vector3.Dot(arena.WorldCamera.transform.forward,
                            -ObliqueProjection.GroundNormal)) * Mathf.Rad2Deg;
                        Check(Mathf.Abs(elevation - arena.View.elevation) < .01f, "Arena camera elevation is incorrect.");
                        Check(Vector3.Dot(hero.ContinuousModel.Root.up, ObliqueProjection.GroundNormal) > .99999f,
                            "The 3D hero does not stand perpendicular to the ground.");
                        Debug.Log($"HERO360_CAMERA_PASS - ground-relative elevation {elevation:F1} degrees");
                        CaptureArena(arena.WorldCamera, "idle");
                        Check(player.RequestAttack(Vector2.right), "Could not start a strike.");
                    }
                    else if (phase == 1)
                    {
                        if (player.IsDrawingSword) return;
                        CaptureArena(arena.WorldCamera, "attack");
                    }
                    else if (phase == 2)
                    {
                        if (player.ComboIndex < 2)
                        {
                            player.RequestAttack(Vector2.right);
                            return;
                        }
                        var model = hero.ContinuousModel;
                        if (Vector3.Dot(model.BladeNormal,model.Root.up)<.99999f ||
                            Vector3.Distance(model.LeftPalm,model.RightPalm)<.25f*arena.View.characterScale) return;
                        if (model.Root.InverseTransformPoint(model.WorldTip).x < .36f) return;
                        CheckComboCut(model,arena.View,SwordAction.WideCleave);
                        CaptureArena(arena.WorldCamera,"finisher");
                        Time.captureFramerate = 0;
                        Check(player.TryDash(Vector2.right), "Could not start a dash.");
                    }
                    else if (phase == 3)
                    {
                        if (player.IsDashing) return;
                        arena.Restart();
                    }
                    else
                    {
                        Debug.Log("HERO360_ARENA_PASS - idle, draw, three single-handed cuts, dash and restart");
                        EditorApplication.update -= Tick;
                        EditorApplication.Exit(0);
                    }
                    frame = Time.frameCount;
                    phase++;
                }
                catch (Exception error)
                {
                    EditorApplication.update -= Tick;
                    Debug.LogError("HERO360_ARENA_FAIL " + error);
                    EditorApplication.Exit(1);
                }
            }
        }

        static void CaptureArena(Camera camera, string name)
        {
            var previous = RenderTexture.active;
            var oldTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                Directory.CreateDirectory("Verification/Artifacts");
                File.WriteAllBytes("Verification/Artifacts/Hero360-" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
