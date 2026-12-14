using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlashDemo
{
    // Local +Y stands upright, +Z faces the aim. Keep the whole mesh for every camera angle.
    [BurstCompile]
    public sealed class Hero360Model : IDisposable
    {
        public static Vector3 FacingForward(Vector2 facing)
        {
            if (facing.sqrMagnitude < 0.00001f) facing = Vector2.down;
            return facing.normalized;
        }
        public static Quaternion FacingRotation(Vector2 facing)
            => Quaternion.LookRotation(FacingForward(facing), ObliqueProjection.GroundNormal);

        public sealed class Echo : IDisposable
        {
            readonly GameObject root;
            readonly Mesh shape;
            readonly Material tint;
            float age;
            public Echo(Hero360Model source, Transform parent)
            {
                root = new GameObject("3D dash afterimage");
                root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(source.Root.position, source.Root.rotation);
                root.transform.localScale = source.Root.lossyScale;
                shape = UnityEngine.Object.Instantiate(source.mesh);
                tint = new Material(source.material);
                tint.SetColor("_Tint", new Color(0.35f, 0.85f, 1, 0.28f));
                tint.SetFloat("_Flash", 0); tint.SetFloat("_Opacity", 1);
                root.AddComponent<MeshFilter>().sharedMesh = shape;
                var renderer = root.AddComponent<MeshRenderer>(); renderer.sharedMaterial = tint;
                renderer.sortingOrder = ObliqueProjection.DepthOrder(source.owner.position.y) - 1;
            }
            public bool Advance(float dt)
            {
                age += Mathf.Max(0, dt);
                if (age >= 0.24f || root == null) return false;
                tint.SetFloat("_Opacity", 1 - age / 0.24f);
                return true;
            }
            public void Dispose() { Release(root); Release(shape); Release(tint); }
        }

        sealed class Shape
        {
            public Vector3[] points, normals;
            public Vector2[] uv;
            public bool[] lining;
            public Color[] tint;
            public int[] indices;
            public Vertex[] fixedVertices;
        }
        enum Surface { Plain, WhiteCloth, BlueCloth, Hair, Silver, Embroidery, Face, Sleeve, Brocade, Lapel, Sash, Jade, Silk, BootLeather, Azure, Braid, Lacquer }
        static readonly Shape smallSphere = Sphere(8, 14);
        static readonly Shape cylinder = Profile(new[] { -0.5f, 0.5f }, new[] { 1f, 1f }, new[] { 1f, 1f }, 20, 1);
        static readonly Shape skirt = Profile(new[] { .602f, .68f, .743f, .804f },
            new[] { .157f, .145f, .124f, .112f }, new[] { .115f, .109f, .096f, .088f });
        // Match the inner tunic to the robe from waist to collar. The chest
        // reaches its maximum depth below the widest part of the shoulders.
        static readonly float[] chestY = { .779f,.841f,.899f,.947f,.983f,1.008f,1.031f,1.052f,1.069f };
        static readonly float[] robeWidth = { .121f,.12f,.131f,.145f,.154f,.151f,.132f,.091f,.055f };
        static readonly float[] robeFront = { .099f,.095f,.105f,.11f,.106f,.098f,.086f,.068f,.055f };
        static readonly float[] robeBack = { .096f,.088f,.094f,.101f,.099f,.092f,.08f,.064f,.053f };
        static readonly Shape torso = Profile(chestY,
            new[] { .113f,.11f,.12f,.133f,.14f,.137f,.116f,.079f,.047f },
            new[] { .086f,.082f,.088f,.095f,.092f,.084f,.073f,.057f,.045f });
        const float ShoulderOffset = .139f;
        // Raise the hips and the fitted clothing together. Feet and robe hems stay grounded.
        const float ExtraLegLength = .04f;
        static readonly Vector3 HipLift = Vector3.up * ExtraLegLength;
        // Head coordinates start at the chin. Pitch around the ears, keeping the eyes,
        // jaw and hair in one coordinate system even when the torso twists.
        const float NeckJoint = 1.185f;
        public const float PortraitHeight = NeckJoint + ExtraLegLength - .02f;
        const float HeadForward = .031f;
        const float EarHeight = .084f;
        static readonly Shape neck = SculptNeck();
        static readonly Shape head = SculptHead();
        static readonly Shape hairCap = HairCap();
        static readonly Shape armSleeve = TailoredSleeve();
        static readonly Shape boot = Boot();
        static readonly Shape[] hand = HandSculpt.Poses();
        static readonly Shape neckband = StandingCollar();
        static readonly Shape collarLeft = Swept(new[] { new Vector3(-.046f,1.071f,.018f), new Vector3(-.042f,1.026f,.086f),
            new Vector3(.017f,.905f,.098f), new Vector3(.070f,.802f,.076f) },
            new[] { .021f,.024f,.023f,.019f }, new[] { .008f,.012f,.008f,.006f });
        static readonly Shape collarRight = Swept(new[] { new Vector3(.046f,1.071f,.018f), new Vector3(.039f,1.027f,.086f),
            new Vector3(.018f,.975f,.097f), new Vector3(.006f,.948f,.094f) },
            new[] { .019f,.021f,.021f,.017f }, new[] { .008f,.011f,.007f,.004f });
        static readonly Shape[] coatPanels = { CoatPanel(39, 100), CoatPanel(100, 128), CoatPanel(128, 162),
            CoatPanel(162, 198), CoatPanel(198,232), CoatPanel(232,260), CoatPanel(260,321) };
        static readonly Shape coatUpper = CoatPanel(29, 331, true);
        static readonly Shape[] backLocks = HairLocks(false);
        static readonly Shape[] frontLocks = HairLocks(true);
        static readonly Shape blade = Profile(new[] { 0f,.075f,.63f,.86f,.95f,1f },
            new[] { .030f,.038f,.032f,.027f,.017f,.0005f },
            new[] { .010f,.011f,.008f,.006f,.004f,.00035f },20,3);
        // All 3D prop dimensions are local to the character. The blade starts
        // at the front edge of the guard, independent of the wrapped handle.
        const float GuardDepth = .04f;
        const float TipDistance = GuardDepth + SwordMotion.BladeLength;
        const float CapLength = .037f;
        const float CaseGrip = .105f;
        public const float GraspFraction = .30f;
        const float HiltFront = .019f, HiltBack = .223f;
        const float HiltMiddle = (HiltFront + HiltBack) * .5f;
        const float HalfHandSpacing = .043f;
        static readonly Shape hilt = Profile(new[] { -HiltBack,-.210f,-HiltMiddle,-.031f,-HiltFront },
            new[] { .015f,.016f,.0155f,.016f,.015f },new[] { .015f,.016f,.0155f,.016f,.015f },24,4);
        static readonly Shape plume = Swept(new[] { Vector3.zero,new Vector3(.027f,.009f,0),
            new Vector3(.048f,.025f,0),new Vector3(.068f,.029f,0),new Vector3(.085f,.018f,0) },
            new[] { .013f,.016f,.011f,.006f,.0006f },new[] { .011f,.012f,.009f,.005f,.0005f });
        static readonly Shape cover = Profile(new[] {0f,.09f,.68f,.94f,1f},
            new[] { .041f,.042f,.038f,.031f,.025f },new[] { .021f,.022f,.019f,.016f,.013f },28,4);
        // Linear vertex colours, tuned for the small orthographic gameplay view.
        static readonly Color ivory = new Color(.975f,.98f,1f), hair = new Color(.85f,.83f,.93f);
        static readonly Color blue = new Color(.39f,.612f,.935f), jade = new Color(.68f,.855f,.78f);
        static readonly Color silver = new Color(.81f,.836f,.902f), skin = new Color(.985f,.714f,.59f);
        static readonly Color trim = new Color(.137f,.215f,.35f), ice = new Color(.19f,.56f,.89f);
        static readonly Color clasp = new Color(.82f,.608f,.35f), shadow = new Color(.475f,.486f,.636f);
        static readonly float[] caseBands = { .019f,.065f,.80f,.94f,.977f };
        readonly Transform owner;
        const int VertexCapacity = 96000;
        struct Vertex
        {
            public Vector3 position, normal;
            public Vertex(Vector3 position, Vector3 normal) { this.position = position; this.normal = normal; }
        }
        static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4, 1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 3)
        };
        Vertex[] vertices = new Vertex[VertexCapacity];
        int vertexCount;
        readonly List<Color> colors = new List<Color>(VertexCapacity);
        readonly List<Vector2> detailUV = new List<Vector2>(VertexCapacity);
        // XY select the painted material, ZW retain the coordinates before atlas remapping.
        Vector4[] surfaceUV = new Vector4[VertexCapacity];
        readonly List<int> indices = new List<int>(540000);
        bool rebuildLayout, colorsChanged;
        int indexCursor, leftHandColorPose;
        int coatStart, rightSleeveStart, leftSleeveStart, sleeveCapCount;
        struct SleeveSection { public float t, radiusLimit; public Vector3 center, tangent, across, depth; }
        readonly Vector3[] sleevePath = new Vector3[5];
        readonly Vector3[] sleeveNormalSums = new Vector3[armSleeve.points.Length];
        readonly Mesh mesh;
        readonly Material material;
        SwordMotion.Pose pose;
        ObliqueView view;
        Vector2 facing = Vector2.down, previousGround;
        float phase, walking, charge;
        Vector3 bodyShift, stepTravel;
        float chestTurn, forwardLean, stance = .5f;
        Vector2 groundVelocity, previousFacing;
        float pendingTime, previousTurn, previousAngle, flutter, stepGrace;
        bool wasAttacking;
        struct Spring
        {
            public Vector3 displacement, speed;
            public void Step(Vector3 target, float frequency, float dt)
            {
                speed += ((target-displacement)*(frequency*frequency) - speed*(1.35f*frequency))*dt;
                displacement += speed*dt;
                if (target.sqrMagnitude < 1e-9f && displacement.sqrMagnitude < 1e-8f && speed.sqrMagnitude < 1e-6f)
                    displacement = speed = Vector3.zero;
            }
        }
        Spring hairBase, hairEnd, cloth;
        struct Bend { public float cosine, sine; public Vector3 shift; }
        const int HairRings = 49, HairSides = 20;
        readonly Bend[] skirtBends = new Bend[33];
        bool combat;
        struct FrameState
        {
            public Vector3 right, left, grip, tip, socket, caseAxis;
            public Quaternion rotation, swordRotation;
            public Vector4 deformation, appearance;
            public Vector3 roots, ends, hem, step, shift;
            public float gaitPhase, draw;
            public float ripple;
            public float elevation;
            public bool caseVisible;
            public bool Matches(FrameState b) => (right - b.right).sqrMagnitude < 1e-10f && (left - b.left).sqrMagnitude < 1e-10f
                && (grip - b.grip).sqrMagnitude < 1e-10f && (tip - b.tip).sqrMagnitude < 1e-10f && (socket - b.socket).sqrMagnitude < 1e-10f
                && (caseAxis - b.caseAxis).sqrMagnitude < 1e-10f && Mathf.Abs(Quaternion.Dot(rotation, b.rotation)) > 0.9999999f
                && Mathf.Abs(Quaternion.Dot(swordRotation,b.swordRotation)) > .9999999f
                && (deformation - b.deformation).sqrMagnitude < 1e-12f && (appearance - b.appearance).sqrMagnitude < 1e-12f
                && roots == b.roots && ends == b.ends && hem == b.hem && ripple == b.ripple
                && step == b.step && shift == b.shift && gaitPhase == b.gaitPhase && draw == b.draw
                && elevation == b.elevation && caseVisible == b.caseVisible;
        }
        FrameState lastFrame;
        bool hasFrame;
        public Transform Root { get; }
        public MeshRenderer Renderer { get; }
        public Mesh Mesh => mesh;
        public Vector3 WorldTip => Root.TransformPoint(lastFrame.tip);
#if UNITY_EDITOR
        public float VisibleBladeLength => (lastFrame.tip - lastFrame.grip).magnitude * view.characterScale - GuardDepth * view.characterScale;
        public Vector3 WorldSocket => Root.TransformPoint(lastFrame.socket);
        public Vector3 WorldCaseEnd => Root.TransformPoint(lastFrame.socket + lastFrame.caseAxis * SwordMotion.CarryLength);
        public Vector3 WorldGrip => Root.TransformPoint(lastFrame.grip);
        public Vector3 LeftPalm { get; private set; }
        public Vector3 LeftElbow { get; private set; }
        public Vector3 LeftWrist { get; private set; }
        public Vector3 RightPalm { get; private set; }
        public Vector3 BladeNormal => Root.TransformDirection(lastFrame.swordRotation * Vector3.forward);
        public Vector3 RightAnkle { get; private set; }
        public Vector3 LeftAnkle { get; private set; }
        public float MinHandRadius { get; private set; }
        public float MinCaseClearance { get; private set; }
        public bool CaseVisible => lastFrame.caseVisible;
        int palmStart;
        public Vector3 HandFocus { get; private set; }
        public float HairSwing => hairEnd.displacement.magnitude;
        public float HemSwing => cloth.displacement.magnitude;
#endif
        public float SwordBrightness => Mathf.Lerp(1, 1.8f, charge);
        public float Bob => -.014f * (1 + Mathf.Cos(phase * 2)) * walking;
        Vector3 rightClavicle, leftClavicle;
        static Vector3 ShoulderJoint(int side) => HipLift + new Vector3(side*ShoulderOffset,.996f,.008f);
        public Vector3 RightShoulder => Root.TransformPoint(TorsoPoint(ShoulderJoint(1) + rightClavicle));
        public Vector3 LeftShoulder => Root.TransformPoint(TorsoPoint(ShoulderJoint(-1) + leftClavicle));
        public Vector3 RelaxedLeftHand => LeftShoulder - Root.up * (0.462f * view.characterScale)
            - Root.right * (0.035f * view.characterScale);
        public bool BackFacing => Vector3.Dot(Root.forward, ObliqueProjection.Forward(view.elevation)) > 0.2f;

        public Hero360Model(Transform player, ObliqueView projection)
        {
            owner = player; view = projection; previousGround = player.position;
            Shader shader = Resources.Load<Shader>("SlashDemo/Hero360Toon");
            if (shader == null) throw new InvalidOperationException("Hero360Toon shader is missing.");
            var go = new GameObject("White swordsman 360 mesh");
            Root = go.transform; Root.SetParent(player, false);
            mesh = new Mesh { name = "Continuous swordsman - articulated 3D geometry" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.MarkDynamic();
            material = new Material(shader) { name = "White swordsman - painted silk", hideFlags = HideFlags.DontSave };
            material.SetTexture("_DetailAtlas", Resources.Load<Texture2D>("SlashDemo/WhiteSwordsmanAtlas"));
            material.SetTexture("_PortraitAtlas", Resources.Load<Texture2D>(HeroAppearance.DirectionalAtlasResource));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Renderer = go.AddComponent<MeshRenderer>();
            Renderer.sharedMaterial = material;
            Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer.receiveShadows = false;
            SetBodyPose(default, false, projection);
        }

        public void SetFacing(Vector2 aim)
        {
            if (aim.sqrMagnitude > 0.00001f) facing = aim.normalized;
            Root.rotation = FacingRotation(facing);
        }
        public void AdvanceWalk(Vector2 ground, float dt, bool dashing)
        {
            Vector2 travel = ground-previousGround; previousGround = ground;
            if (dt <= 0) return;
            pendingTime = Mathf.Min(dt,.1f);
            float distance = travel.magnitude;
            if (distance > 2f) { groundVelocity = Vector2.zero; walking = 0; return; }
            groundVelocity = Vector2.Lerp(groundVelocity,Vector2.ClampMagnitude(travel/dt,dashing ? 16 : 9),1-Mathf.Exp(-dt*27));
            if (groundVelocity.sqrMagnitude < .00001f) groundVelocity = Vector2.zero;
            // A render frame between physics ticks must not restart the gait.
            stepGrace = distance > .0001f ? .045f : Mathf.Max(0,stepGrace-dt);
            float target = !dashing && stepGrace > 0 ? 1 : 0;
            walking = Mathf.MoveTowards(walking, target, dt * 12);
            // Shorten ground contact at running speeds instead of cycling faster
            // and faster. A stationary physics frame must not advance the feet.
            if (!dashing && distance > 0)
            {
                float speed = groundVelocity.magnitude / view.characterScale;
                stance = Mathf.MoveTowards(stance, Mathf.Clamp(1.22f / Mathf.Max(.1f,speed),.28f,.5f),dt * .85f);
                float cycles = distance / view.characterScale * stance / .54f;
                phase = Mathf.Repeat(phase + Mathf.Min(cycles, .10f) * 2 * Mathf.PI,2*Mathf.PI);
            }
        }
        public void SetBodyPose(SwordMotion.Pose motion, bool attacking, ObliqueView projection)
        {
            view = projection; pose = motion; combat = attacking;
            rightClavicle = leftClavicle = Vector3.zero;
            Root.localScale = Vector3.one * view.characterScale;
            Root.rotation = FacingRotation(facing);
            Vector3 local = Root.InverseTransformDirection(groundVelocity.normalized);
            stepTravel = local * (.27f * walking);
            stepTravel.x = Mathf.Clamp(stepTravel.x,-.08f,.08f);
            stepTravel.y *= .50f;
            float sway = .018f * Mathf.Sin(phase) * walking;
            bodyShift = new Vector3(sway, Bob, 0);
            if (combat) bodyShift += CombatShift(pose);
            Root.position = owner.position + Root.TransformVector(bodyShift);
            chestTurn = 6 * Mathf.Cos(phase) * walking * local.z;
            forwardLean = walking * .15f * local.z + (combat ? Mathf.Clamp(pose.bodyOffset.x * 2,-.05f,.18f) : 0);
            forwardLean += pose.finishWeight * pose.bodyOffset.x * .85f;
            if (combat) chestTurn += pose.torsoTurn + .72f * pose.shoulderTurn + 45 * pose.torsoShear;
            AdvanceDrape();
            material.SetVector("_ViewDirection", -ObliqueProjection.Forward(view.elevation));
        }
        void AdvanceDrape()
        {
            float dt = pendingTime;
            pendingTime = 0;
            if (dt <= 0) return;
            float turn = combat ? pose.torsoTurn : 0;
            float yaw = previousFacing == Vector2.zero ? 0 : Vector2.SignedAngle(previousFacing,facing);
            float swing = combat && wasAttacking ? Mathf.DeltaAngle(previousAngle,pose.angle) : 0;
            float spin = Mathf.Clamp((turn-previousTurn-yaw*.32f-swing*.14f)/dt/170f,-1,1);
            wasAttacking = combat;
            previousAngle = pose.angle;
            previousTurn = turn; previousFacing = facing;
            Vector3 local = Root.InverseTransformDirection(groundVelocity);
            float rush = Mathf.Clamp01(groundVelocity.magnitude/6f);
            float sweep = combat ? pose.torsoShear : 0;
            // X trails the actor sideways, Y streams backward, Z twists the lower panels.
            Vector3 wind = new Vector3(-local.x*.085f - spin*.84f - sweep*1.7f,
                Mathf.Max(0,local.z)*.115f + rush*.26f + Mathf.Abs(spin)*.56f, spin + sweep*1.6f);
            Vector3 clothTarget = wind;
            clothTarget.y -= Mathf.Max(0,-local.z)*.12f;
            int steps = Mathf.CeilToInt(dt*120);
            for (int i=0;i<steps;i++)
            {
                hairBase.Step(wind,24,dt/steps);
                hairEnd.Step(hairBase.displacement,15,dt/steps);
                cloth.Step(clothTarget,19,dt/steps);
            }
            flutter = (hairEnd.displacement == Vector3.zero && cloth.displacement == Vector3.zero)
                ? 0 : Mathf.Repeat(flutter+dt*8,Mathf.PI*2);
        }
        public void SetCharge(float progress) { charge = Mathf.Clamp01(progress); }
        public void SetFeedback(float flash, float opacity)
        {
            material.SetFloat("_Flash", flash > 0 ? 1 : 0);
            material.SetFloat("_Opacity", Mathf.Clamp01(opacity));
        }
        public void Fall()
        {
            Root.Rotate(ObliqueProjection.Forward(view.elevation), -75, Space.World);
        }
        Vector3 TorsoPoint(Vector3 p)
        {
            return TorsoPoint(p,Quaternion.Euler(0,chestTurn,0));
        }
        Vector3 TorsoPoint(Vector3 p, Quaternion turn)
        {
            Vector3 waist = HipLift + new Vector3(0,.78f,0);
            p = turn * (p - waist) + waist;
            if (combat) p.x += pose.torsoShear * .45f * (p.y - waist.y);
            p.z += forwardLean * (p.y - waist.y);
            return p;
        }

        static Vector3 CombatShift(SwordMotion.Pose p) => new Vector3(0, p.sink * .48f, p.bodyOffset.x * .8f);

        Vector3 ShoulderMotion(int side, Vector3 target)
        {
            // Derive each clavicle independently from the arm target in chest
            // space, so even a frozen frame can be rebuilt without pose history.
            Vector3 delta = target - TorsoPoint(ShoulderJoint(side));
            Vector3 reach = Quaternion.Euler(0,-chestTurn,0) * delta;
            float lift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.74f,.68f,reach.normalized.y));
            float forward = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.46f,reach.z));
            float back = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.32f,-reach.z));
            return new Vector3(-side*(.009f*lift + .004f*forward), .037f*lift + .004f*forward,
                .010f*lift + .024f*forward - .014f*back);
        }

        static void DrapeShoulder(ref Vector3 p, ref Vector3 normal, Vector3 shift)
        {
            // Fade the lift into the upper chest, leaving the collar and waist fixed.
            float x = Mathf.InverseLerp(.049f,.145f,Mathf.Abs(p.x));
            float y = Mathf.InverseLerp(.888f,1.012f,p.y-ExtraLegLength);
            if (x <= 0 || y <= 0) return;
            float wx = x*x*(3-2*x), wy = y*y*(3-2*y);
            // Inverse transpose of the weighted translation keeps the lighting
            // continuous over the new slope from the neck to the sleeve.
            Vector3 gradient = new Vector3(Mathf.Sign(p.x)*6*x*(1-x)*wy/.096f,6*y*(1-y)*wx/.124f,0);
            normal -= gradient * (Vector3.Dot(normal,shift)/(1 + Vector3.Dot(gradient,shift)));
            p += shift * (wx*wy);
        }

        // Solve both wrists in body space. Ground-plane targets would stretch
        // the arms when the character turns away from the camera.
        const float GripHeight = .865f;
        public float SweepHeight => GripHeight * view.characterScale;

        void BladePose(SwordMotion.Pose p, bool drawing, out Vector3 grip, out Vector3 line)
        {
            Vector2 reach = drawing ? new Vector2(.39f,-.06f) : p.grip - p.bodyOffset;
            Vector2 heading = DemoArt.Direction(drawing ? -25 : p.angle);
            float pitch = Mathf.Lerp(12 + p.bladePitch,0,p.cutWeight) * Mathf.Deg2Rad;
            Quaternion plane = Quaternion.AngleAxis(p.cutTilt,Vector3.forward);
            line = plane * new Vector3(-heading.y * Mathf.Cos(pitch), Mathf.Sin(pitch), heading.x * Mathf.Cos(pitch));
            // The chest sinks during a cut, but the hands stay on the sweep plane.
            float lift = Mathf.Lerp(p.handLift,-CombatShift(p).y,p.cutWeight);
            float depth = Mathf.Lerp(Mathf.Clamp(reach.x,.29f,.48f),reach.x,p.finishWeight);
            grip = Vector3.up * (GripHeight + lift) + plane * new Vector3(-reach.y,0,depth);
            if (p.finishWeight > 0 && !drawing)
            {
                // Offset the wrist's curved path so the tip traces the same ground
                // angle as the hit samples, at every character scale.
                Vector3 across = new Vector3(heading.x, 0, heading.y);
                Vector3 shift = CombatShift(p) + Vector3.right * (.018f * Mathf.Sin(phase) * walking);
                float offset = Vector3.Dot(grip + shift, across);
                float yaw = Mathf.Asin(Mathf.Clamp(offset / TipDistance, -1, 1));
                line = Quaternion.AngleAxis(-yaw * Mathf.Rad2Deg * p.finishWeight, Vector3.up) * line;
            }
        }

        // Ribbons sample several poses per frame. Project each sample
        // onto the same effect plane as the charge particles.
        public Vector2 EffectPoint(Vector3 world)
        {
            Vector2 screen = new Vector2(world.x,Vector3.Dot(world,view.Up) - view.WeaponHeight);
            return ObliqueProjection.UnprojectGround(screen,view.elevation);
        }
        public void BladeTrail(SwordMotion.Pose sample, Vector2 aim, Vector3 origin, out Vector2 inner, out Vector2 tip)
        {
            BladePose(sample,false,out Vector3 grip,out Vector3 line);
            Quaternion turn = FacingRotation(aim);
            Vector3 shift = new Vector3(.018f * Mathf.Sin(phase) * walking,Bob,0) + CombatShift(sample);
            Vector3 start = origin + turn * ((shift + grip) * view.characterScale);
            Vector3 blade = turn * line * (TipDistance * view.characterScale);
            inner = EffectPoint(start + blade * .72f);
            tip = EffectPoint(start + blade);
        }

        public void BuildFrame(bool caseVisible, float relaxedLeft, float draw = 1)
        {
            float stride = Mathf.Cos(phase) * walking;
            float lag = Mathf.Sin(phase - 0.7f) * walking * 0.025f + (combat ? pose.torsoShear * 0.06f : 0);
            float align = Mathf.SmoothStep(0,1,Mathf.InverseLerp(SwordMotion.ExtractFraction,1,draw));
            bool drawingToCut = draw < 1 && pose.freeArm != Vector3.zero;
            float release = drawingToCut ? align : relaxedLeft;
            BladePose(pose,draw < 1,out Vector3 held,out Vector3 line);
            // Negative local X is the character's left at every facing. Both
            // palms follow the same rigid axis until the tip clears the mouth.
            // Hands reach the belt before the blade starts to move. Reversing
            // the timeline seats the blade before either hand lets go.
            float loose = 1-Mathf.Clamp01(draw/GraspFraction);
            float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(GraspFraction,SwordMotion.ExtractFraction,draw));
            float lift = Mathf.Sin(Mathf.PI * pull);
            float flare = Mathf.Clamp01(cloth.displacement.magnitude) * (1-pull);
            Vector3 axis = Vector3.Slerp(new Vector3(-.46f-.10f*flare,-.39f+.06f*flare,-.80f).normalized,
                new Vector3(-.915f,-.235f,-.33f).normalized,pull);
            Vector3 socket = HipLift + Vector3.Lerp(new Vector3(-.188f,.687f,.15f),
                new Vector3(-.34f,.738f,.048f),pull) + new Vector3(-.02f,.04f,.083f)*lift;
            if (loose > 0)
            {
                float belt = Mathf.SmoothStep(0,1,loose);
                socket = Vector3.Lerp(socket,HipLift + new Vector3(-.167f,.72f,.087f),belt);
                axis = Vector3.Slerp(axis,new Vector3(-.16f,-.42f,-.89f).normalized,belt);
            }
            var frame = new FrameState {
                right = HipLift + new Vector3(.216f,.548f,.148f),
                left = HipLift + new Vector3(-.216f,.548f,.148f + .113f * stride),
                grip = held,
                socket = socket, caseAxis = axis,
                rotation = Root.rotation, deformation = new Vector4(stride, lag, chestTurn, combat ? pose.torsoShear : 0),
                step = stepTravel, shift = bodyShift, gaitPhase = walking > 0 ? phase : 0, draw = draw,
                roots = hairBase.displacement, ends = hairEnd.displacement, hem = cloth.displacement, ripple = flutter,
                appearance = new Vector4(charge, release, view.characterScale, combat ? 1 : 0), elevation = view.elevation, caseVisible = caseVisible
            };
            if (loose > 0)
            {
                frame.left = WalkingPalm(-1);
                frame.right = WalkingPalm(1);
            }
            else if (pose.freeArm != Vector3.zero && (drawingToCut || relaxedLeft > 0))
                frame.left = TorsoPoint(ShoulderJoint(-1)) + Quaternion.Euler(0,chestTurn,0) * pose.freeArm;
            Vector3 leftSeat = held - line * (HiltMiddle + HalfHandSpacing);
            Vector3 leftLine = line;
            float onCase = 1-align;
            if (draw < 1)
            {
                Vector3 grip = socket - axis * (GuardDepth + pull * SwordMotion.CarryLength);
                float arc = Mathf.Sin(Mathf.PI*align);
                frame.grip = Vector3.Lerp(grip,held,align) + new Vector3(.04f,.055f,.065f)*arc;
                line = Vector3.Slerp(axis,line,align);
                // Thumb points towards the mouth. After release the left hand
                // comes in below the blade, clear of the moving guard.
                Vector3 support = socket + axis*CaseGrip;
                leftSeat = drawingToCut ? support : Vector3.Lerp(support,leftSeat,align)
                    + new Vector3(0,-.105f,.048f)*arc;
                leftLine = drawingToCut ? -axis : Vector3.Slerp(-axis,leftLine,align);
                if (!drawingToCut && align > .56f)
                {
                    // For a two-handed ready stance, roll the open palm onto the
                    // moving handle before closing the fingers around it.
                    float join = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.8f,align));
                    onCase *= 1-join;
                    leftSeat = Vector3.Lerp(leftSeat,frame.grip-line*(HiltMiddle+HalfHandSpacing),join);
                    leftLine = Vector3.Slerp(leftLine,line,join);
                    release = .31f * join * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,align)));
                    frame.appearance.y = release;
                }
            }
            frame.tip = frame.grip + line * TipDistance;
            frame.swordRotation = SwordRotation(line,axis,align,pose);
            float solo = drawingToCut ? 1 : Mathf.Max(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,1,release)),
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,align)));
            Vector3 rightSeat = frame.grip - line * (HiltMiddle - HalfHandSpacing * (1-solo));
            float free = Mathf.SmoothStep(0,1,loose);
            rightClavicle = ShoulderMotion(1,Vector3.Lerp(rightSeat,frame.right,free));
            leftClavicle = ShoulderMotion(-1,Vector3.Lerp(leftSeat,frame.left,loose > 0 ? free : drawingToCut ? align : FreeHandReach(release)));
            if (hasFrame && frame.Matches(lastFrame)) return;
            // The scabbard is the last range. Keep its storage and switch only the drawn
            // index count, so drawing and sheathing never rebuild the entire character.
            rebuildLayout = !hasFrame;
            colorsChanged = rebuildLayout || charge != lastFrame.appearance.x;
            indexCursor = 0;
            vertexCount = 0;
            if (rebuildLayout)
            {
                indices.Clear();
                colors.Clear();
                detailUV.Clear();
            }
            Leg(-1,draw);
            Leg(1,draw);
            Append(skirt, HipLift, Quaternion.identity, Vector3.one, ivory, false, Surface.WhiteCloth, fixedBasis: true);
            Append(torso, HipLift, Quaternion.identity, Vector3.one, blue, true, Surface.BlueCloth);
            coatStart = vertexCount;
            Append(coatUpper, HipLift, Quaternion.identity, Vector3.one, ivory, true, Surface.WhiteCloth);
            for (int i = 0; i < coatPanels.Length; i++)
            {
                bool white = (i & 1) == 0;
                Append(coatPanels[i], Vector3.zero, Quaternion.identity,
                    Vector3.one, white ? ivory : blue, false, white ? Surface.Embroidery : Surface.BlueCloth, fixedBasis: true);
                Drape(coatPanels[i],i,stride);
            }
            Append(neckband, HipLift, Quaternion.identity, Vector3.one, blue, true, Surface.BlueCloth);
            Append(collarRight, HipLift + Vector3.forward * .003f, Quaternion.identity, Vector3.one, ivory, true, Surface.Lapel);
            Append(collarLeft, HipLift + Vector3.forward * .005f, Quaternion.identity, Vector3.one, blue, true, Surface.Lapel);
            Costume(stride);
            Pendant(stride);

            // The neck follows the chest bend. Move the face and hair together at the jaw joint.
            Append(neck, HipLift, Quaternion.identity, Vector3.one, skin, true);
            Vector3 joint = HipLift + new Vector3(0, NeckJoint, HeadForward);
            Quaternion pitch = Quaternion.Euler(5, 0, 0);
            Vector3 chin = TorsoPoint(joint) - pitch * (Vector3.up * EarHeight);
            Head(chin, pitch, lag);

#if UNITY_EDITOR
            HandFocus = Root.TransformPoint(frame.grip-line*HiltMiddle);
#endif
            Arm(TorsoPoint(ShoulderJoint(1)+rightClavicle),rightSeat,line,1,0,frame.right,0,loose);
#if UNITY_EDITOR
            MinHandRadius = MinCaseClearance = float.PositiveInfinity;
            if (!Application.isPlaying) MeasureHand(frame,line,false);
#endif
            Arm(TorsoPoint(ShoulderJoint(-1)+leftClavicle),leftSeat,leftLine,-1,release,frame.left,onCase,loose);
#if UNITY_EDITOR
            if (!Application.isPlaying) MeasureHand(frame,line,caseVisible);
#endif
            Sword(frame.grip, frame.tip, frame.swordRotation);
            int bodyIndices = indexCursor;
            int bodyVertices = vertexCount;
            if (caseVisible || rebuildLayout) Scabbard(frame.socket, frame.caseAxis,free);
            Upload(caseVisible, bodyIndices, bodyVertices);
            lastFrame = frame; hasFrame = true;
        }

        static readonly Shape trousers = Profile(new[] { 0f,.049f,.11f,.16f,.26f,.39f,.52f,.74f,1f },
            new[] { .041f,.062f,.058f,.071f,.068f,.079f,.073f,.082f,.065f },
            new[] { .044f,.067f,.061f,.075f,.068f,.082f,.079f,.091f,.078f }, 24, 3);
        static readonly Shape bootTop = Profile(new[] { 0f,.07f,.19f,.43f,.78f,.93f,1f },
            new[] { .046f,.05f,.047f,.05f,.055f,.052f,.052f },
            new[] { .049f,.052f,.05f,.054f,.058f,.054f,.056f }, 24, 2);
        static readonly Shape tabard = FittedTabard();
        static Shape FittedTabard()
        {
            Shape panel = Swept(new[] {
                new Vector3(-.005f,.775f,.086f), new Vector3(-.022f,.632f,.135f), new Vector3(-.056f,.453f,.148f),
                new Vector3(-.117f,.278f,.18f), new Vector3(-.186f,.14f,.21f) },
                new[] { .081f,.099f,.096f,.086f,.067f }, new[] { .014f,.016f,.018f,.017f,.011f });
            // Tuck the corners under the curved belt and release the fold below it.
            for (int i=0; i<panel.points.Length; i++)
            {
                Vector3 p = panel.points[i];
                float t = Mathf.InverseLerp(.686f,.762f,p.y);
                float fold = 3.7f * Mathf.SmoothStep(0,1,t);
                panel.points[i].z -= fold*p.x*p.x;
                Vector3 n = panel.normals[i];
                n.x += n.z * 2*fold*p.x;
                n.y += n.z * 3.7f*p.x*p.x * 6*t*(1-t)/.076f;
                panel.normals[i] = n.normalized;
            }
            return panel;
        }
        static readonly Shape tassel = Profile(new[] { 0f,.004f,.035f,.14f,.163f,.171f },
            new[] { .025f,.027f,.025f,.014f,.012f,.008f }, new[] { .012f,.014f,.014f,.011f,.01f,.009f }, 48, 2);
        const float BeltDepth = .114f;
        static readonly Shape beltCloth = Profile(new[] { -.032f,-.027f,-.014f,.009f,.027f,.032f },
            new[] { .134f,.137f,.136f,.135f,.137f,.134f }, new[] { .110f,.113f,.112f,.111f,.113f,.110f },64,3);
        static readonly Shape piping = Profile(new[] { -.5f,0f,.5f },new[] { .985f,1,.985f },new[] { .985f,1,.985f },56,1);
        static readonly Shape setting = Profile(new[] { -.5f,-.34f,.22f,.5f },new[] { .89f,1,1,.80f },
            new[] { .89f,1,1,.80f },8,1);
        static readonly Quaternion FaceFront = new Quaternion(.70710678f,0,0,.70710678f);

        void Leg(int side,float draw)
        {
            float cycle = Mathf.Repeat(phase / (2 * Mathf.PI) + (side < 0 ? .5f : 0), 1);
            float swing = Mathf.InverseLerp(stance,1,cycle);
            float step = cycle < stance ? 1 - 2 * cycle / stance : Mathf.SmoothStep(-1, 1, swing);
            float lift = Mathf.Sin(swing * Mathf.PI) * walking;
            // Stagger the feet while drawing, then keep that base throughout
            // the combo. Lift only the foot that is changing position.
            float shift = Mathf.InverseLerp(0,.5f,side > 0 ? draw : draw - .5f);
            float plant = Mathf.SmoothStep(0, 1, shift);
            float raise = .04f * Mathf.Sin(shift * Mathf.PI) * (1 - walking);
            Vector3 ankle = new Vector3(side * (.105f + .018f * plant), .052f + lift * .102f + raise,
                .016f + side * (.045f + .135f * plant) * (1 - walking))
                + stepTravel * step - bodyShift;
#if UNITY_EDITOR
            if (side > 0) RightAnkle = Root.TransformPoint(ankle);
            else LeftAnkle = Root.TransformPoint(ankle);
#endif
            Vector3 hip = HipLift + new Vector3(side * .077f,.693f,0);
            float flex = .028f + .112f * lift + .065f * walking * (1 - step * step)
                + Mathf.Max(0, -bodyShift.y) * .9f;
            Vector3 knee = Vector3.Lerp(ankle, hip, .475f) + new Vector3(side * .16f, 0, 1) * flex;
            Vector3 shin = knee - ankle;
            Quaternion shinRotation = Quaternion.FromToRotation(Vector3.up, shin);
            Quaternion foot = Quaternion.Euler(lift * Mathf.Lerp(32,-22,swing),side*(11-7*walking),0);
            Append(boot, ankle, foot, new Vector3(.91f,1,.95f), ivory, false, Surface.BootLeather);
            Vector3 sole = ankle + foot*new Vector3(0,-.044f,.037f);
            Append(piping,sole,foot,new Vector3(.056f,.016f,.108f),trim);
            Append(piping,sole+Vector3.up*.008f,foot,new Vector3(.057f,.005f,.109f),silver,false,Surface.Silver);
            Append(bootTop, ankle, shinRotation, new Vector3(1,shin.magnitude * .718f,1), silver, false, Surface.WhiteCloth);
            for (int i = 0; i < 2; i++)
                Append(piping, ankle + shin * (.22f+.10f*i), shinRotation * Quaternion.Euler(0,0,side*(i==0?18:-18)),
                    new Vector3(.054f,.014f,.059f),i==0 ? blue : ivory);
            Append(piping, ankle + shin * .7f, shinRotation, new Vector3(.057f,.025f,.060f), trim, false, Surface.Silver);
            Append(piping, ankle + shin * .7f, shinRotation, new Vector3(.058f,.016f,.061f), silver, false, Surface.Silver);
            Vector3 gather = ankle + shin * .694f;
            Vector3 leg = hip - gather;
            // Curve the gathered trouser folds over the moving knee.
            int start = vertexCount;
            Append(trousers, gather, Quaternion.FromToRotation(Vector3.up,leg), new Vector3(1,leg.magnitude,1), ivory, false, Surface.WhiteCloth);
            float bendAt = Vector3.Distance(knee,gather) / leg.magnitude;
            Vector3 bend = knee - Vector3.Lerp(gather,hip,bendAt);
            for (int i = 0; i < trousers.points.Length; i++)
            {
                Vector3 p = trousers.points[i];
                float k = p.y < bendAt ? p.y / bendAt : (1 - p.y) / (1 - bendAt);
                vertices[start+i].position += bend * Mathf.SmoothStep(0,1,k) + Vector3.up * (.005f * Mathf.Sin(42*p.y + 27*p.x) * (1-p.y));
            }
        }

        void Drape(Shape panel,int index,float stride)
        {
            Vector3 flow = cloth.displacement;
            if (flow == Vector3.zero && stride == 0) return;
            float strength = Mathf.Min(flow.magnitude,1.25f);
            for (int i=0;i<skirtBends.Length;i++)
            {
                float t = i/32f, w = t*t;
                float ripple = Mathf.Sin(flutter - 4*t + index*1.76f)*strength;
                float yaw = w*(flow.z*23 + stride*5 + ripple*2.6f);
                Matrix4x4 rotation = Matrix4x4.Rotate(Quaternion.Euler(0,yaw,0));
                skirtBends[i].cosine = rotation.m00;
                skirtBends[i].sine = rotation.m02;
                skirtBends[i].shift = new Vector3(.118f*flow.x + ripple*.014f,
                    Mathf.Max(0,.095f*strength + .034f*ripple + .012f*stride*stride),-.124f*flow.y)*w;
            }
            DeformCloth(ref vertices[vertexCount-panel.points.Length], panel.points.Length, ref skirtBends[0]);
        }

        [BurstCompile]
        static void DeformCloth(ref Vertex first, int count, ref Bend bends)
        {
            for (int j=0; j<count; j++)
            {
                ref Vertex vertex = ref Unsafe.Add(ref first, j);
                float t = Mathf.Clamp01((.803f-vertex.position.y)/.61f)*32;
                int a = Mathf.Min(31,(int)t);
                Bend lo = Unsafe.Add(ref bends,a), hi = Unsafe.Add(ref bends,a+1);
                float blend = t-a;
                // Blend the two yaw matrices once, then use the same result for
                // the position and normal of this point on the cloth.
                float cosine = Mathf.LerpUnclamped(lo.cosine, hi.cosine, blend);
                float sine = Mathf.LerpUnclamped(lo.sine, hi.sine, blend);
                Vector3 p = vertex.position;
                Vector3 n = vertex.normal;
                vertex.position = new Vector3(cosine*p.x + sine*p.z, p.y, cosine*p.z - sine*p.x)
                    + Vector3.LerpUnclamped(lo.shift, hi.shift, blend);
                vertex.normal = new Vector3(cosine*n.x + sine*n.z, n.y, cosine*n.z - sine*n.x).normalized;
            }
        }
        void Costume(float stride)
        {
            const float stretch = ExtraLegLength / (.775f - .14f);
            Append(tabard, Vector3.down * (.14f * stretch), Quaternion.identity, new Vector3(1,1+stretch,1),
                blue, false, Surface.Sash, fixedBasis: true);
            Drape(tabard,7,stride);
            Vector3 belt = HipLift + Vector3.up * .793f;
            Append(beltCloth, belt, Quaternion.identity, Vector3.one, ivory, false, Surface.Brocade);
            for (int side = -1; side <= 1; side += 2)
            {
                Append(piping, belt + Vector3.up * (side * .031f), Quaternion.identity, new Vector3(.138f,.005f,BeltDepth), trim);
                Append(piping, belt + Vector3.up * (side * .026f), Quaternion.identity, new Vector3(.139f,.005f,BeltDepth+.001f), silver, false, Surface.Silver);
                Append(piping, belt + Vector3.up * (side * .021f), Quaternion.identity, new Vector3(.139f,.003f,BeltDepth+.001f), clasp, false, Surface.Silver);
                for (int i=0; i<2; i++)
                    Append(smallSphere, belt + new Vector3(side*.031f, (i-.5f)*.011f,BeltDepth-.004f),
                        Quaternion.Euler(0,side*13,side*(i==0?21:-21)),new Vector3(.022f,.0045f,.003f), silver, false, Surface.Silver);
            }
            Vector3 center = belt + Vector3.forward*BeltDepth;
            Append(setting, center, FaceFront, new Vector3(.025f,.01f,.026f),trim);
            Append(setting, center + Vector3.forward*.004f, FaceFront, new Vector3(.022f,.009f,.023f),clasp,false,Surface.Silver);
            Append(smallSphere,center + Vector3.forward*.008f,Quaternion.identity,new Vector3(.013f,.015f,.007f),jade,false,Surface.Jade);
        }

        void Head(Vector3 chin, Quaternion pitch, float lag)
        {
            Vector3 At(float x, float y, float z) => chin + pitch * new Vector3(x,y,z);
            Append(head, chin, pitch, Vector3.one, skin, false, Surface.Face, fixedBasis: true);
            Append(features, chin, pitch, Vector3.one, Color.white, fixedBasis: true);
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = At(side*.062f, EarHeight, .001f);
                Quaternion tilt = pitch * Quaternion.Euler(-15, 0, -side*12);
                Append(smallSphere, ear, tilt, new Vector3(.011f,.021f,.012f), skin);
                Append(smallSphere, ear + tilt * new Vector3(side*.007f,.002f,.005f), tilt,
                    new Vector3(.004f,.013f,.006f), new Color(.71f,.37f,.28f));
            }

            Append(hairCap, chin, pitch, Vector3.one, hair, false, Surface.Hair, fixedBasis: true);
            for (int i = 0; i < frontLocks.Length; i++)
            {
                Shape lockShape = frontLocks[i];
                Append(lockShape, chin, pitch, Vector3.one, Color.Lerp(hair,ivory,(i%4)*.1f), false, Surface.Hair, fixedBasis: true);
                // Only loose temple strands lift. Keep the combed hair against the skull.
                if(i%8<6 || i>=16 || hairBase.displacement==Vector3.zero) continue;
                Vector3 root = chin + pitch*lockShape.points[0];
                float side = i<8?-1:1;
                Vector3 flow = hairBase.displacement;
                float sweep = Mathf.Max(-2,flow.x*side*12+flow.y*6);
                Quaternion q = Quaternion.Euler(Mathf.Clamp(flow.y*17,0,23),0,side*sweep);
                int start = vertexCount-lockShape.points.Length;
                for(int j=0;j<lockShape.points.Length;j++)
                {
                    int k = start+j;
                    float w = 1-lockShape.uv[j].y;
                    if (i%8==6) w *= .44f;
                    ref Vertex vertex = ref vertices[k];
                    vertex.position = Vector3.Lerp(vertex.position,root+q*(vertex.position-root),w*w);
                    vertex.normal = Vector3.Lerp(vertex.normal,q*vertex.normal,w*w).normalized;
                }
            }
            Vector3 tie = At(0,.172f,-.055f);
            Quaternion band = pitch * Quaternion.Euler(-38,0,0);
            Append(cylinder, tie, band, new Vector3(.036f,.029f,.038f), silver, false, Surface.Silver);
            for (int side=-1;side<=1;side+=2)
                Append(piping,tie + band*Vector3.up*(side*.014f),band,new Vector3(.038f,.005f,.040f),clasp,false,Surface.Silver);
            for (int i = -2; i <= 2; i++)
                Small(tie + pitch * new Vector3(.015f*i,.01f,.034f-.005f*i*i), new Vector3(.008f,.01f,.008f), i == 0 ? ivory : clasp);
            for (int i = 0; i < backLocks.Length; i++)
            {
                Append(backLocks[i],tie,Quaternion.identity,new Vector3(.92f,.91f,.94f),
                    Color.Lerp(hair,shadow,.085f*(i%4)),false,Surface.Hair, fixedBasis: true);
                BendStrand(backLocks[i],i,tie,lag);
            }
        }

        void BendStrand(Shape shape,int index,Vector3 tie,float lag)
        {
            if (hairBase.displacement == Vector3.zero && hairEnd.displacement == Vector3.zero && lag == 0) return;
            int start = vertexCount-shape.points.Length;
            // Follow the centre line by transporting each ring with its predecessor.
            // This keeps the tie pinned and preserves arc length even during a dash.
            Vector3 previous = tie, moved = tie;
            float energy = Mathf.Min(1,hairEnd.displacement.magnitude);
            int cap = start + HairRings*HairSides;
            for (int ring=0;ring<HairRings;ring++)
            {
                float u = ring/(HairRings-1f), t = Mathf.SmoothStep(0,1,(u-.09f)/.86f);
                Vector3 wind = Vector3.Lerp(hairBase.displacement,hairEnd.displacement,t);
                float flick = energy*Mathf.Sin(flutter - 5*u + index*2.4f);
                float side = Mathf.Clamp(wind.x*41 + flick*9 + lag*200,-62,62);
                float back = Mathf.Clamp(wind.y*47 + flick*5,-4,66);
                Quaternion q = Quaternion.Euler(t*back,-t*wind.z*12,t*side);
                int first = start + ring*HairSides;
                Vector3 rest = (vertices[first].position+vertices[first+HairSides/2].position)*.5f;
                moved += q*(rest-previous);
                Vector3 shift = moved-q*rest;
                Matrix4x4 rotation = Matrix4x4.Rotate(q);
                RotateRange(ref vertices[first], HairSides, rotation, shift);
                if (ring == 0) RotateRange(ref vertices[cap], HairSides+1, rotation, shift);
                if (ring == HairRings-1) RotateRange(ref vertices[cap+HairSides+1], HairSides+1, rotation, shift);
                previous = rest;
            }
        }

        [BurstCompile]
        static void RotateRange(ref Vertex first, int count, in Matrix4x4 rotation, in Vector3 shift)
        {
            for (int i = 0; i < count; i++)
            {
                ref Vertex vertex = ref Unsafe.Add(ref first, i);
                vertex.position = rotation.MultiplyVector(vertex.position) + shift;
                vertex.normal = rotation.MultiplyVector(vertex.normal);
            }
        }

        void Pendant(float stride)
        {
            Vector3 at = HipLift + new Vector3(-.064f,.762f,BeltDepth-.013f);
            Vector3 end = HipLift + new Vector3(-.087f + stride*.01f,.65f,.178f);
            for(int side=-1;side<=1;side+=2)
                Segment(at + Vector3.right*(side*.006f),end,.0018f,trim);
            Small(at,new Vector3(.006f,.007f,.006f),clasp);
            Vector3 knot = Vector3.Lerp(at,end,.48f);
            Append(setting,knot,FaceFront,new Vector3(.014f,.015f,.019f),silver,false,Surface.Silver);
            Small(knot+Vector3.forward*.007f,new Vector3(.007f,.009f,.004f),clasp);
            Append(setting,end,FaceFront,new Vector3(.023f,.014f,.033f),trim);
            Append(setting,end+Vector3.forward*.002f,FaceFront,new Vector3(.022f,.015f,.031f),silver,false,Surface.Silver);
            Append(setting,end+Vector3.forward*.005f,FaceFront,new Vector3(.020f,.017f,.029f),jade,false,Surface.Jade);
            Append(setting,end+Vector3.forward*.014f,FaceFront,new Vector3(.009f,.002f,.012f),ivory);
            Append(setting,end+Vector3.forward*.015f,FaceFront,new Vector3(.006f,.002f,.008f),jade,false,Surface.Jade);
            Vector3 cap = end + new Vector3(0,-.056f,.004f);
            Segment(end,cap,.0035f,trim);
            Small(end-Vector3.up*.038f,Vector3.one*.007f,clasp);
            Quaternion swing = Quaternion.Euler(-5,0,3*stride);
            Append(tassel,cap-swing*Vector3.up*.171f,swing,Vector3.one,ice,false,Surface.Silk);
            Append(smallSphere,cap,swing,new Vector3(.013f,.015f,.013f),silver,false,Surface.Silver);
            Append(cylinder,cap-swing*Vector3.up*.008f,swing,new Vector3(.014f,.006f,.014f),clasp,false,Surface.Silver);
        }

        Vector3 WalkingPalm(int side)
        {
            // Counter-swing with the opposite foot. The left cuff passes
            // outside the scabbard rather than through its mouth.
            float cycle = -side * Mathf.Cos(phase + .34f) * walking;
            float swing = cycle * (side < 0 ? .126f : .156f);
            float width = side < 0 ? .313f : .218f;
            return HipLift + new Vector3(side*(width+.012f*cycle*cycle),
                .54f+.045f*cycle*cycle+.025f*cycle, .047f+swing);
        }

        static void RelaxArm(int side, Vector3 shoulder, Vector3 palm, float loose, ref Vector3 elbow,
            ref Vector3 origin, ref Quaternion basis, ref float spread, ref float caseFit)
        {
            float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,1,loose));
            Vector3 axis = palm-shoulder;
            Vector3 pole = Vector3.ProjectOnPlane(new Vector3(side*.32f,0,-1),axis).normalized;
            float bend = Mathf.Sqrt(Mathf.Max(.0025f,.253f*.253f-axis.sqrMagnitude*.25f));
            Vector3 joint = shoulder + axis*.49f + pole*bend;
            Vector3 forearm = (palm-joint).normalized;
            Vector3 thumb = Vector3.ProjectOnPlane(new Vector3(-side*.25f,0,1),forearm).normalized;
            Quaternion open = Quaternion.LookRotation(Vector3.Cross(-side*forearm,thumb),thumb);
            // Uncurl at the prop, withdraw along the back of the hand, then
            // soften the fingers as the forearm settles beside the robe.
            float clear = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.135f,.32f,loose));
            Vector3 start = origin + basis*Vector3.forward*(.106f*clear);
            origin = Vector3.Lerp(start,palm-open*Vector3.forward*.028f,blend);
            basis = Quaternion.Slerp(basis,open,blend);
            elbow = Vector3.Lerp(elbow,joint,blend);
            // Keep the thumb outside the oval section until the palm clears it.
            spread = Mathf.SmoothStep(0,.625f,loose/.15f) * (1-.10f*blend);
            caseFit *= 1-blend;
        }

        static float FreeHandReach(float release) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,1,release));

        void Arm(Vector3 shoulder, Vector3 seat, Vector3 line, int side, float release, Vector3 relaxedPoint, float onCase, float loose)
        {
            float spread = .625f*Mathf.SmoothStep(0,1,release/.19f)
                +.375f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.45f,release));
            bool balancing = side < 0 && pose.freeArm != Vector3.zero;
            float retreat = balancing ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.46f,release))
                : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.36f,release));
            bool leavingCase = onCase > 0 && balancing;
            float reach = leavingCase ? release : FreeHandReach(release);
            float mirror = -side;
            Vector3 axis = Vector3.Lerp(seat,relaxedPoint,reach)-shoulder;
            Vector3 bend = Vector3.ProjectOnPlane(new Vector3(side*.76f,-1,-.32f),axis.normalized);
            float amount = Mathf.Lerp(Mathf.Clamp(.19f-axis.magnitude*.21f,.04f,.152f),.032f,release);
            Vector3 elbow = shoulder + axis*.49f + bend.normalized*amount;
            if (balancing && reach > 0)
            {
                // Solve the bent arm to the palm, keeping the elbow outside the
                // ribs even when the shoulder turns through the camera axis.
                const float upperLength = .245f, lowerToPalm = .26f;
                Vector3 target = relaxedPoint - shoulder;
                Vector3 pole = Quaternion.Euler(0,chestTurn,0) * new Vector3(-.64f,-1,-.82f);
                float along = (target.sqrMagnitude + upperLength*upperLength - lowerToPalm*lowerToPalm)
                    / (2 * target.magnitude);
                float depth = Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength - along*along));
                Vector3 offset = Vector3.ProjectOnPlane(pole,target).normalized * depth;
                elbow = Vector3.Lerp(elbow, shoulder + target.normalized*along + offset,reach);
                // Relax into a loose fist once the fingers have cleared the grip.
                spread = Mathf.Lerp(spread,.055f,reach);
            }

            // Aim the heel of the palm towards the elbow. The wrist enters through
            // the narrow end of the palm; the dorsal surface runs along the arm.
            Vector3 radial = Vector3.ProjectOnPlane(elbow-seat + Vector3.right*(side*.016f),line).normalized;
            if(radial.sqrMagnitude<.5f) radial=Vector3.Cross(line,Mathf.Abs(line.y)<.9f ? Vector3.up : Vector3.forward).normalized;
            Quaternion hold = Quaternion.LookRotation(radial,line)*Quaternion.Euler(0,mirror*76,0);
            // Once released, the elbow can pass through the handle axis. Use
            // the palm's outward direction for the return arc so it cannot flip.
            if (balancing && release > 0 && release < 1)
            {
                Vector3 outward = Vector3.ProjectOnPlane(new Vector3(-.8f,-.52f,.2f),line);
                if (outward.sqrMagnitude > .0001f)
                    hold = Quaternion.Slerp(hold,Quaternion.LookRotation(outward,line),
                        Mathf.SmoothStep(0,1,release/.18f));
            }
            if (onCase > 0)
            {
                Quaternion clasp = CaseRotation(-line) * Quaternion.Euler(0,0,180);
                hold = leavingCase ? clasp : Quaternion.Slerp(hold,clasp,onCase);
                spread = leavingCase ? .055f*reach + .26f*Mathf.Sin(Mathf.PI*reach)
                    : Mathf.Max(spread,.48f*Mathf.Sin(Mathf.PI*onCase));
            }
            Vector3 forearm = (relaxedPoint-elbow).normalized;
            Vector3 idleAcross = Vector3.ProjectOnPlane(new Vector3(-side*.68f,0,1),forearm).normalized;
            if (balancing && reach > 0)
                idleAcross = Quaternion.AngleAxis(-60f * reach,forearm)
                    * Vector3.ProjectOnPlane(Vector3.up,forearm).normalized;
            Quaternion open = Quaternion.LookRotation(Vector3.Cross(forearm*mirror,idleAcross),idleAcross);
            Quaternion basis = Quaternion.Slerp(hold,open,reach);
            Vector3 origin = seat;
            if (leavingCase)
            {
                // Once the case vanishes, relax directly into the first cut.
                origin = Vector3.Lerp(seat,relaxedPoint-open*Vector3.forward*.028f-forearm*.024f,reach);
            }
            else if(release>0)
            {
                // Interpolate around the local axis so the open fingers cannot
                // cut across the prop while the forearm is rolling.
                Vector3 free = relaxedPoint-open*Vector3.forward*.028f-forearm*.024f-seat;
                Vector3 outwards = hold*Vector3.forward;
                Vector3 lateral = Vector3.ProjectOnPlane(free,line);
                float turn = Vector3.SignedAngle(outwards,lateral,line);
                float radius = Mathf.Lerp(.102f*retreat,lateral.magnitude,reach);
                origin += Quaternion.AngleAxis(turn*reach,line)*outwards*radius+line*(Vector3.Dot(free,line)*reach);
            }
            if (loose > 0) RelaxArm(side,shoulder,relaxedPoint,loose,ref elbow,ref origin,ref basis,ref spread,ref onCase);
            Vector3 wrist = origin+basis*new Vector3(-mirror*(.053f+.026f*onCase),0,.028f+.006f*onCase);
            Vector3 towardElbow=(elbow-wrist).normalized;
            Vector3 cuff = wrist + towardElbow*Mathf.Min(.026f,(elbow-wrist).magnitude*.30f);
            // Keep the sleeve cap and embroidery on one continuous surface.
            Vector3 shift = side > 0 ? rightClavicle : leftClavicle;
            Vector3 root = TorsoPoint(HipLift + new Vector3(side*.110f,1.004f,.004f) + shift*.72f);
            Vector3 middle = Vector3.Lerp(elbow,(root+cuff)*.5f,.19f);
            Vector3 upper = Vector3.Lerp(shoulder,elbow,.41f) + Quaternion.Euler(0,chestTurn,0)*new Vector3(side*.004f,.002f,0);
            sleevePath[0] = root;
            sleevePath[1] = upper;
            sleevePath[2] = middle;
            sleevePath[3] = Vector3.Lerp(elbow,cuff,.54f);
            sleevePath[4] = cuff;
            AppendSleeve(sleevePath);
            BlendSleeveCap(shoulder,side);
#if UNITY_EDITOR
            if (side > 0) RightPalm = Root.TransformPoint(origin);
            else
            {
                LeftPalm = Root.TransformPoint(origin);
                LeftElbow = Root.TransformPoint(elbow);
                LeftWrist = Root.TransformPoint(wrist);
            }
            palmStart = indexCursor;
#endif
            Quaternion flex = Quaternion.FromToRotation(basis*Vector3.left*mirror,towardElbow);
            AppendHand(origin,basis,wrist,flex,mirror,spread,onCase);
        }
#if UNITY_EDITOR
        // The support palm can leave the case without ever touching the handle.
        // Measure against the rendered props, independent of the IK target.
        void MeasureHand(FrameState frame,Vector3 line,bool checkCase)
        {
            Quaternion toCase = checkCase ? Quaternion.Inverse(CaseRotation(frame.caseAxis)) : Quaternion.identity;
            Vector3 CasePoint(Vector3 p)
            {
                Vector3 v = toCase*(p-frame.socket);
                return new Vector3(v.x/.042f,v.y,v.z/.022f);
            }
            for(int k=palmStart;k<indexCursor;k+=3)
            {
                Vector3 a = vertices[indices[k]].position, b = vertices[indices[k+1]].position,
                    c = vertices[indices[k+2]].position;
                if (checkCase)
                {
                    Vector3 x=CasePoint(a), y=CasePoint(b), z=CasePoint(c);
                    if (Mathf.Min(x.y,Mathf.Min(y.y,z.y)) < .17f && Mathf.Max(x.y,Mathf.Max(y.y,z.y)) > 0)
                        MinCaseClearance=Mathf.Min(MinCaseClearance,TriangleRadius(x,y,z,Vector3.up));
                }
                a-=frame.grip; b-=frame.grip; c-=frame.grip;
                float u=Vector3.Dot(a,line), v=Vector3.Dot(b,line), w=Vector3.Dot(c,line);
                if (Mathf.Max(u,Mathf.Max(v,w)) < -HiltBack || Mathf.Min(u,Mathf.Min(v,w)) > -HiltFront) continue;
                MinHandRadius = Mathf.Min(MinHandRadius,TriangleRadius(a,b,c,line));
            }
        }

        static float TriangleRadius(Vector3 a,Vector3 b,Vector3 c,Vector3 line)
        {
            Vector3 outward = Vector3.ProjectOnPlane(a+b+c,line).normalized;
            return Mathf.Min(Vector3.Dot(a,outward),Mathf.Min(Vector3.Dot(b,outward),Vector3.Dot(c,outward)));
        }
#endif
        void AppendHand(Vector3 origin,Quaternion basis,Vector3 wrist,Quaternion flex,float mirror,float spread,float onCase)
        {
            float poseIndex = spread*(hand.Length-1);
            int lower = Mathf.Min(hand.Length-2,(int)poseIndex);
            float blend = poseIndex-lower;
            Shape a=hand[lower], b=hand[lower+1];
            int start = ReserveVertices(a.points.Length);
            bool updateTint = mirror > 0 && lower != leftHandColorPose;
            if (mirror > 0) leftHandColorPose = lower;
            colorsChanged |= updateTint;
            Matrix4x4 handRotation = Matrix4x4.Rotate(basis);
            Matrix4x4 fullFlex = Matrix4x4.Rotate(Quaternion.Slerp(Quaternion.identity,flex,1));
            for(int i=0;i<a.points.Length;i++)
            {
                Vector3 p=Vector3.Lerp(a.points[i],b.points[i],blend);
                Vector3 n=Vector3.Lerp(a.normals[i],b.normals[i],blend).normalized;
                if (onCase > 0)
                {
                    // Fit the oval case without scaling the width of the fingers.
                    p.x += .026f * onCase * Mathf.Clamp(p.x/.016f,-1,1);
                    p.z += .006f * onCase * Mathf.Clamp(p.z/.016f,-1,1);
                }
                p.x*=mirror; n.x*=mirror;
                p=origin+handRotation.MultiplyVector(p);
                n=handRotation.MultiplyVector(n);
                float weight = a.uv[i].x;
                if (weight >= 1)
                {
                    p=wrist+fullFlex.MultiplyVector(p-wrist);
                    n=fullFlex.MultiplyVector(n);
                }
                else if(weight>0)
                {
                    Quaternion turn=Quaternion.Slerp(Quaternion.identity,flex,weight);
                    p=wrist+turn*(p-wrist); n=turn*n;
                }
                vertices[start + i] = new Vertex(p, n);
                if (rebuildLayout)
                {
                    colors.Add(skin*a.tint[i]);
                    detailUV.Add(Vector2.zero);
                    surfaceUV[start+i] = Vector4.zero;
                }
                else if (updateTint) colors[start+i] = skin*a.tint[i];
            }
            AddIndices(a, start, mirror < 0);
        }
        static Quaternion CaseRotation(Vector3 axis)
        {
            Vector3 across = new Vector3(.8f,-.72f,.38f);
            return Quaternion.LookRotation(Vector3.Cross(axis,across),axis);
        }
        Quaternion SwordRotation(Vector3 axis, Vector3 caseAxis, float align, SwordMotion.Pose motion)
        {
            if (align <= 0) return CaseRotation(caseAxis);
            // Mesh Y is its length, X its width and Z the broad face normal.
            // Once drawn the roll follows the pose, independent of the camera.
            Vector3 planeNormal = Quaternion.AngleAxis(motion.cutTilt,Vector3.forward) * Vector3.up;
            Quaternion aligned = Quaternion.LookRotation(Vector3.ProjectOnPlane(planeNormal,axis),axis);
            Quaternion held = aligned * Quaternion.AngleAxis(90 * (1 - motion.cutWeight),Vector3.up);
            return align >= 1 ? held : Quaternion.Slerp(Quaternion.FromToRotation(caseAxis,axis)*CaseRotation(caseAxis),held,align);
        }
        void Sword(Vector3 grip,Vector3 tip,Quaternion rotation)
        {
            Vector3 axis = (tip-grip).normalized;
            if (axis == Vector3.zero) axis = Vector3.forward;
            Vector3 face = rotation*Vector3.forward;
            Append(blade,grip,rotation,new Vector3(1,Mathf.Max(.001f,(tip-grip).magnitude),1),
                new Color(.61f,.92f,1)*SwordBrightness,false,Surface.Azure);
            Append(hilt,grip,rotation,Vector3.one,ivory,false,Surface.Braid);
            Append(cylinder,grip-axis*.022f,rotation,new Vector3(.020f,.013f,.020f),clasp,false,Surface.Silver);
            Append(cylinder,grip-axis*.219f,rotation,new Vector3(.019f,.011f,.019f),clasp,false,Surface.Silver);
            for(int side=-1;side<=1;side+=2)
            {
                Quaternion wing = rotation*Quaternion.Euler(0,side>0?0:180,0);
                Append(plume,grip,wing,Vector3.one,silver,false,Surface.Silver);
                Append(plume,grip-axis*.009f,wing*Quaternion.Euler(0,0,-23),new Vector3(.82f,.65f,.77f),ivory,false,Surface.Silver);
                Append(plume,grip+face*.01f,wing,new Vector3(.84f,.73f,.32f),clasp,false,Surface.Silver);
            }
            Append(setting,grip+axis*.009f,rotation*FaceFront,new Vector3(.031f,.046f,GuardDepth-.009f),trim);
            Append(setting,grip+axis*.009f+face*.015f,rotation*FaceFront,new Vector3(.024f,.023f,GuardDepth-.009f),silver,false,Surface.Silver);
            Append(smallSphere,grip+axis*.009f+face*.027f,rotation,new Vector3(.013f,.020f,.008f),ice,false,Surface.Jade);
            Vector3 pom = grip-axis*.238f;
            Append(setting,pom,rotation*FaceFront,new Vector3(.022f,.031f,.026f),silver,false,Surface.Silver);
            Append(smallSphere,pom+face*.015f,rotation,new Vector3(.011f,.014f,.005f),jade,false,Surface.Jade);
        }
        void Scabbard(Vector3 socket, Vector3 axis, float mounted)
        {
            // Short leather suspension loop, folding back onto the belt at draw.
            Vector3 anchor = HipLift + new Vector3(-.13f,.788f,.018f);
            Vector3 fastener = Vector3.Lerp(anchor-Vector3.up*.018f,socket+axis*(.065f*SwordMotion.CarryLength),mounted);
            Segment(anchor+Vector3.forward*.027f,fastener,.008f,trim);
            Segment(anchor-Vector3.forward*.027f,fastener,.008f,trim);
            Small(anchor,new Vector3(.012f,.016f,.017f),clasp);
            const float length = SwordMotion.CarryLength;
            Quaternion orientation = CaseRotation(axis);
            Append(cover,socket,orientation,new Vector3(1,length,1),ice,false,Surface.Lacquer);
            foreach(float t in caseBands)
            {
                float w = Mathf.Lerp(.045f,.035f,t*t);
                Append(cylinder,socket+axis*(length*t),orientation,new Vector3(w,t==.019f?.023f:.009f,w*.58f),
                    t==.065f || t==.94f ? clasp : silver,false,Surface.Silver);
            }
            Append(setting,socket+axis*(length-.5f*CapLength),orientation,new Vector3(.033f,CapLength,.018f),silver,false,Surface.Silver);
        }
        void Small(Vector3 center, Vector3 radius, Color color)
            => Append(smallSphere, center, Quaternion.identity, radius, color);
        // Share the same rounded shading surface across both overlapping
        // pieces of silk. Keep the inner lining and the lower arm independent.
        static Vector3 ShoulderNormal(Vector3 point,Vector3 normal,Vector3 joint,int side,Quaternion turn,Quaternion undo,out float detail)
        {
            Vector3 delta = point-joint;
            detail = 1;
            if (delta.sqrMagnitude >= .0121f) return normal;
            Vector3 local = undo*delta;
            Vector3 cap = turn*new Vector3(side*.074f+local.x,local.y+.012f,local.z+.005f).normalized;
            float facing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.6f,.12f,Vector3.Dot(normal,cap)));
            // Fade both atlas patches to the same plain silk at the armhole.
            detail = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.11f,delta.magnitude));
            return Vector3.Lerp(normal,cap,(1-detail)*facing).normalized;
        }
        void BlendSleeveCap(Vector3 shoulder,int side)
        {
            int start = vertexCount - armSleeve.points.Length;
            if (side > 0) rightSleeveStart = start;
            else leftSleeveStart = start;
            Quaternion turn = Quaternion.Euler(0,chestTurn,0);
            Quaternion undo = Quaternion.Inverse(turn);
            int i;
            for (i=0; i<armSleeve.points.Length; i++)
            {
                float t = armSleeve.points[i].y;
                if (t >= .28f) break;
                int k = start+i;
                Vertex vertex = vertices[k];
                vertex.normal = ShoulderNormal(vertex.position,vertex.normal,shoulder,side,turn,undo,out float detail);
                vertices[k] = vertex;
                Vector4 surface = surfaceUV[k];
                surface.x = SleeveEmbroidery(t)*detail;
                surfaceUV[k] = surface;
            }
            sleeveCapCount = i;
        }
        static float SleeveEmbroidery(float t) => .77f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.24f,t));
        static Shape TailoredSleeve()
        {
            var sleeve = Profile(new[] { 0f,.07f,.15f,.34f,.52f,.68f,.86f,.91f,.93f,.95f,.98f,1f },
                new[] { .036f,.049f,.048f,.043f,.045f,.061f,.08f,.083f,.082f,.083f,.084f,.082f },
                new[] { .033f,.046f,.045f,.041f,.041f,.054f,.068f,.071f,.070f,.071f,.072f,.070f },36,4);
            // Fold the silk lengthwise, tapering into the reinforced cuff.
            for (int i=0;i<sleeve.points.Length;i++)
            {
                Vector3 p = sleeve.points[i];
                float a = sleeve.uv[i].x * 2*Mathf.PI;
                float ripple = .034f*Mathf.Sin(7*a+4*p.y) + .018f*Mathf.Sin(11*a-6*p.y);
                float fold = 1 + ripple*Mathf.SmoothStep(0,1,p.y/.26f)*Mathf.SmoothStep(0,1,(.95f-p.y)/.27f);
                sleeve.points[i] = new Vector3(p.x*fold,p.y,p.z*fold);
            }
            return sleeve;
        }
        [BurstCompile]
        static void ShapeSleeve(ref Vertex output, ref Vector3 points, ref Vector3 normals, int count,
            ref Vector3 path, int pathLength)
        {
            float length = 0;
            for (int i = 1; i < pathLength; i++) length += Vector3.Distance(Unsafe.Add(ref path, i - 1), Unsafe.Add(ref path, i));
            float inverseLength = 1 / Mathf.Max(.05f, length);
            float lastT = -1, radiusLimit = float.PositiveInfinity;
            Vector3 center = default, tangent = default, across = default, depth = default;
            SleeveSection first = default, previous = default;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Unsafe.Add(ref points, i); float t = Mathf.Clamp01(v.y);
                // One frame calculation per axial ring, shared by all its circumferential vertices.
                if (t != lastT)
                {
                    SleeveSection section;
                    bool reuseStart = t == 0 && i > 0;
                    bool reuseEnd = t == 1 && i > 0 && previous.t == 1;
                    if (reuseStart || reuseEnd) section = reuseStart ? first : previous;
                    else
                    {
                        center = Curve(ref path, pathLength, t);
                        Vector3 before = center - Curve(ref path, pathLength, Mathf.Max(0, t - 0.005f));
                        Vector3 after = Curve(ref path, pathLength, Mathf.Min(1, t + 0.005f)) - center;
                        tangent = (before + after).normalized;
                        if (i == 0)
                        {
                            // Transport the weave from one rest direction rather
                            // than switching reference axes during a forward reach.
                            Vector3 rest = new Vector3(Mathf.Sign(path.x),-1,0).normalized;
                            Vector3 ortho = Vector3.Cross(rest,Vector3.forward);
                            across = (ortho - (rest+tangent)*(Vector3.Dot(ortho,tangent) /
                                Mathf.Max(.0001f,1+Vector3.Dot(rest,tangent)))).normalized;
                        }
                        else
                        {
                            across = previous.across - tangent * Vector3.Dot(previous.across, tangent);
                            if (across.sqrMagnitude < 0.000001f) across = previous.depth - tangent * Vector3.Dot(previous.depth, tangent);
                            across.Normalize();
                        }
                        depth = Vector3.Cross(across, tangent).normalized;
                        float lo = Mathf.Max(0, t - 0.005f), hi = Mathf.Min(1, t + 0.005f);
                        Vector3 tangentBefore = (Curve(ref path, pathLength, Mathf.Min(1, lo + 0.001f)) - Curve(ref path, pathLength, Mathf.Max(0, lo - 0.001f))).normalized;
                        Vector3 tangentAfter = (Curve(ref path, pathLength, Mathf.Min(1, hi + 0.001f)) - Curve(ref path, pathLength, Mathf.Max(0, hi - 0.001f))).normalized;
                        float curvature = (tangentAfter - tangentBefore).magnitude / Mathf.Max(0.0001f, Vector3.Distance(Curve(ref path, pathLength, lo), Curve(ref path, pathLength, hi)));
                        radiusLimit = curvature > 0.001f ? 0.60f / curvature : float.PositiveInfinity;
                        section = new SleeveSection { t = t, center = center, tangent = tangent, across = across, depth = depth, radiusLimit = radiusLimit };
                        if (i == 0) first = section;
                        previous = section;
                    }
                    center = section.center; tangent = section.tangent; across = section.across; depth = section.depth; radiusLimit = section.radiusLimit;
                    lastT = t;
                }
                float radial = new Vector2(v.x, v.z).magnitude;
                float radialScale = Mathf.Min(1, radiusLimit / Mathf.Max(0.0001f, radial));
                Vector3 n = Unsafe.Add(ref normals, i);
                bool lining = n.y > .99f && t == 1;
                float inset = lining && radial < .001f ? .037f : 0;
                Unsafe.Add(ref output, i) = new Vertex(center + (across * v.x + depth * v.z) * radialScale - tangent*inset,
                    (across * n.x + tangent * (n.y * inverseLength) + depth * n.z).normalized);
            }
        }

        void AppendSleeve(Vector3[] path)
        {
            int offset = ReserveVertices(armSleeve.points.Length);
            ShapeSleeve(ref vertices[offset], ref armSleeve.points[0], ref armSleeve.normals[0],
                armSleeve.points.Length, ref path[0], path.Length);
            if (rebuildLayout)
            {
                for (int i = 0; i < armSleeve.points.Length; i++)
                {
                    Vector3 v = armSleeve.points[i];
                    float t = Mathf.Clamp01(v.y);
                    bool lining = armSleeve.normals[i].y > .99f && t == 1;
                    bool recessed = v.x*v.x + v.z*v.z < .000001f;
                    Vector2 uv = armSleeve.uv[i];
                    colors.Add(lining ? (recessed ? trim*.44f : trim) : t >= .95f ? blue : t >= .93f ? silver : ivory);
                    detailUV.Add(AtlasUV(uv, Surface.Sleeve));
                    surfaceUV[offset+i] = new Vector4(lining ? 0 : SleeveEmbroidery(t),(int)Surface.Sleeve,uv.x,t);
                }
            }
            // Bending and local radius protection change the taper; shade the resulting surface itself.
            RecalculateSleeveNormals(ref vertices[offset], ref sleeveNormalSums[0], sleeveNormalSums.Length,
                ref armSleeve.indices[0], armSleeve.indices.Length);
            AddIndices(armSleeve, offset);
        }

        [BurstCompile]
        static void RecalculateSleeveNormals(ref Vertex first, ref Vector3 sums, int count,
            ref int triangles, int indexCount)
        {
            for (int i = 0; i < count; i++) Unsafe.Add(ref sums, i) = Vector3.zero;
            for (int i = 0; i < indexCount; i += 3)
            {
                int a = Unsafe.Add(ref triangles, i);
                int b = Unsafe.Add(ref triangles, i + 1);
                int c = Unsafe.Add(ref triangles, i + 2);
                Vector3 p = Unsafe.Add(ref first, a).position;
                Vector3 normal = Vector3.Cross(Unsafe.Add(ref first, b).position - p, Unsafe.Add(ref first, c).position - p);
                Unsafe.Add(ref sums, a) += normal;
                Unsafe.Add(ref sums, b) += normal;
                Unsafe.Add(ref sums, c) += normal;
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 n = Unsafe.Add(ref sums, i);
                if (n.sqrMagnitude > 1e-20f) Unsafe.Add(ref first, i).normal = n / Mathf.Sqrt(n.sqrMagnitude);
            }
        }
        void Segment(Vector3 a, Vector3 b, float radius, Color color, Surface surface = Surface.Plain)
        {
            Vector3 axis = b - a;
            Append(cylinder, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, axis.normalized),
                new Vector3(radius, Mathf.Max(0.0001f, axis.magnitude), radius), color, false, surface);
        }
        static Vector2 AtlasUV(Vector2 uv, Surface surface)
        {
            // Sample the matching painted silk, cuff and crane embroidery from the original 2D sheet.
            float u = uv.x, v = uv.y;
            if (surface == Surface.Embroidery)
            {
                float y = Mathf.Lerp(734,326,v);
                float x = Mathf.Lerp(541,412,v) + (u-.5f)*Mathf.Lerp(122,31,v);
                return new Vector2(x,1254-y)/1254;
            }
            if (surface == Surface.Brocade)
                return new Vector2(354 + 31*Mathf.Cos(6*Mathf.PI*u),1254 - (308-25*v))/1254;
            if (surface == Surface.BlueCloth || surface == Surface.Sash)
                return new Vector2(326 + 15*(1-v) + 27*u,1254 - (324+206*(1-v)))/1254;
            if (surface == Surface.Sleeve)
                return new Vector2(127+342*v,1254 - (985+80*v+(Mathf.Abs(u-.5f)*2-.5f)*(49+81*v)))/1254;
            if (surface == Surface.Azure)
                return new Vector2(852+373*v,1254-(1064+Mathf.Cos(2*Mathf.PI*u)*14*(1-Mathf.Pow(v,7))))/1254;
            if (surface == Surface.BootLeather)
                return new Vector2(426+Mathf.Cos(2*Mathf.PI*u)*14,1254-(770-49*v))/1254;
            Rect patch = surface == Surface.WhiteCloth || surface == Surface.Lapel ? new Rect(.758f,.56f,.035f,.12f)
                : surface == Surface.Hair ? new Rect(.747f,.82f,.043f,.10f)
                : new Rect(.26f,.755f,.047f,.02f);
            return new Vector2(patch.x + Mathf.Clamp01(u) * patch.width, patch.y + Mathf.Clamp01(v) * patch.height);
        }
        // Burst receives the first element of each contiguous range. ReserveVertices
        // ensures the destination fits before any reference is passed to a kernel.
        [BurstCompile]
        static void TransformPart(ref Vertex output, ref Vector3 points, ref Vector3 normals,
            int count, in Vector3 position, in Matrix4x4 rotation, in Vector3 scale, in Vector3 inverseScale)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = position + rotation.MultiplyVector(Vector3.Scale(Unsafe.Add(ref points, i), scale));
                Vector3 n = rotation.MultiplyVector(Vector3.Scale(Unsafe.Add(ref normals, i), inverseScale).normalized);
                Unsafe.Add(ref output, i) = new Vertex(p, n);
            }
        }

        [BurstCompile]
        static void TranslatePart(ref Vertex output, ref Vertex basis, int count, in Vector3 position)
        {
            for (int i = 0; i < count; i++)
            {
                ref Vertex source = ref Unsafe.Add(ref basis, i);
                Unsafe.Add(ref output, i) = new Vertex(position + source.position, source.normal);
            }
        }

        void Append(Shape shape, Vector3 position, Quaternion rotation, Vector3 scale, Color color,
            bool deform = false, Surface surface = Surface.Plain, bool fixedBasis = false)
        {
            int offset = ReserveVertices(shape.points.Length);
            color.a = 1;
            if (fixedBasis)
            {
                // Cache the local basis for parts whose scale and rotation stay
                // fixed here. Their animated offsets and bends are applied below.
                if (shape.fixedVertices == null)
                {
                    shape.fixedVertices = new Vertex[shape.points.Length];
                    for (int i = 0; i < shape.points.Length; i++)
                    {
                        Vector3 p = rotation * Vector3.Scale(shape.points[i], scale);
                        Vector3 n = shape.normals[i];
                        n = rotation * new Vector3(n.x / scale.x, n.y / scale.y, n.z / scale.z).normalized;
                        shape.fixedVertices[i] = new Vertex(p, n);
                    }
                }
                TranslatePart(ref vertices[offset], ref shape.fixedVertices[0], shape.points.Length, position);
            }
            else
            {
                Matrix4x4 partRotation = Matrix4x4.Rotate(rotation);
                Vector3 inverseScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
                TransformPart(ref vertices[offset], ref shape.points[0], ref shape.normals[0], shape.points.Length,
                    position, partRotation, scale, inverseScale);
            }
            if (rebuildLayout) AppendSurface(shape, offset, color, surface);
            else if (surface == Surface.Azure && colorsChanged)
                for (int i = offset; i < vertexCount; i++) colors[i] = color;

            bool moving = deform && (combat || walking > 0);
            bool shoulderCloth = shape == coatUpper || shape == torso;
            if (moving || shoulderCloth)
            {
                Quaternion turn = moving ? Quaternion.Euler(0,chestTurn,0) : Quaternion.identity;
                var chest = new ChestPose
                {
                    turn = turn, undo = Quaternion.Inverse(turn), rotation = Matrix4x4.Rotate(turn),
                    rightClavicle = rightClavicle, leftClavicle = leftClavicle,
                    shear = combat ? pose.torsoShear * .45f : 0, lean = forwardLean,
                    right = TorsoPoint(ShoulderJoint(1)+rightClavicle,turn),
                    left = TorsoPoint(ShoulderJoint(-1)+leftClavicle,turn),
                    moving = moving, shoulderCloth = shoulderCloth, coat = shape == coatUpper
                };
                DeformChest(ref vertices[offset], ref surfaceUV[offset], shape.points.Length, chest);
            }
            AddIndices(shape, offset);
        }

        struct ChestPose
        {
            public Quaternion turn, undo;
            public Matrix4x4 rotation;
            public Vector3 rightClavicle, leftClavicle, right, left;
            public float shear, lean;
            [MarshalAs(UnmanagedType.U1)] public bool moving, shoulderCloth, coat;
        }

        [BurstCompile]
        static void DeformChest(ref Vertex first, ref Vector4 surface, int count, in ChestPose chest)
        {
            for (int i = 0; i < count; i++)
            {
                ref Vertex vertex = ref Unsafe.Add(ref first, i);
                ref Vector3 p = ref vertex.position;
                ref Vector3 n = ref vertex.normal;
                bool onRight = p.x > 0;
                if (chest.shoulderCloth)
                    DrapeShoulder(ref p, ref n, onRight ? chest.rightClavicle : chest.leftClavicle);
                if (chest.moving)
                {
                    Vector3 waist = new Vector3(0, ExtraLegLength + .78f, 0);
                    p = chest.turn * (p - waist) + waist;
                    p.x += chest.shear * (p.y - waist.y);
                    p.z += chest.lean * (p.y - waist.y);
                    n = chest.rotation.MultiplyVector(n);
                    n.y -= chest.shear * n.x + chest.lean * n.z;
                }
                n.Normalize();
                if (!chest.coat) continue;
                ref Vector4 attributes = ref Unsafe.Add(ref surface, i);
                if (attributes.y == (int)Surface.BlueCloth) continue;
                n = ShoulderNormal(p, n, onRight ? chest.right : chest.left, onRight ? 1 : -1,
                    chest.turn, chest.undo, out float detail);
                attributes.x = .75f * detail;
            }
        }

        void AppendSurface(Shape shape, int offset, Color color, Surface surface)
        {
            for (int i = 0; i < shape.points.Length; i++)
            {
                bool lining = shape.lining != null && shape.lining[i];
                Vector2 uv = shape.uv != null ? shape.uv[i] : Vector2.one * .5f;
                Surface sampled = lining ? Surface.BlueCloth : surface;
                Color vertexColor = lining ? blue * .86f : color;
                if (shape.lining != null && !lining && (uv.x < .01f || uv.x > .99f || uv.y < .01f)) vertexColor = trim;
                if (surface == Surface.Lapel && Mathf.Abs(Mathf.Sin(uv.x * Mathf.PI * 2)) < .18f)
                    vertexColor = silver;
                if (shape == neckband && uv.y > .94f) vertexColor = ivory;
                if (shape == tabard || shape == torso)
                {
                    Vector3 v = shape.points[i];
                    float u = v.x + v.y * (shape == tabard ? -.32f : .6f);
                    float fold = .94f + .066f * Mathf.Sin(u * 87 + Mathf.Sin(17*v.y)) + .025f * Mathf.Cos(u * 148);
                    vertexColor *= fold;
                }
                if (shape.tint != null) vertexColor *= shape.tint[i];
                vertexColor.a = 1;
                colors.Add(vertexColor);
                float weight = sampled == Surface.Plain ? 0 : sampled == Surface.WhiteCloth ? .75f : .5f;
                if (sampled == Surface.Face)
                {
                    Vector3 local = shape.points[i];
                    // Keep the painted complexion subtle. The features themselves are modelled.
                    uv = new Vector2((261 - local.x * 399)/2048, 1 - (124 - (local.y - .087f)*292)/1280);
                    weight = .15f * Mathf.SmoothStep(0,1,(local.z-.042f)/.021f) *
                        Mathf.SmoothStep(0,1,(local.y-.012f)/.02f) * Mathf.SmoothStep(0,1,(.124f-local.y)/.02f);
                }
                else uv = AtlasUV(uv, sampled);
                detailUV.Add(uv);
                Vector2 localUV = shape.uv != null ? shape.uv[i] : Vector2.zero;
                surfaceUV[offset+i] = new Vector4(weight,(int)sampled,localUV.x,localUV.y);
            }
        }
        int ReserveVertices(int count)
        {
            int start = vertexCount;
            vertexCount += count;
            if (vertexCount > vertices.Length)
            {
                Array.Resize(ref vertices, Mathf.Max(vertexCount, vertices.Length * 2));
                Array.Resize(ref surfaceUV, vertices.Length);
            }
            return start;
        }

        void AddIndices(Shape shape, int offset, bool flipWinding = false)
        {
            indexCursor += shape.indices.Length;
            if (!rebuildLayout) return;
            int second = flipWinding ? 2 : 1;
            int third = flipWinding ? 1 : 2;
            for (int i = 0; i < shape.indices.Length; i += 3)
            {
                indices.Add(offset + shape.indices[i]);
                indices.Add(offset + shape.indices[i + second]);
                indices.Add(offset + shape.indices[i + third]);
            }
        }
        void Upload(bool caseVisible, int bodyIndices, int bodyVertices)
        {
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds;
            if (rebuildLayout)
            {
                mesh.Clear();
                mesh.SetVertexBufferParams(vertexCount, VertexLayout);
                mesh.SetVertexBufferData(detailUV, 0, 0, detailUV.Count, 2, flags);
                mesh.SetVertexBufferData(surfaceUV, 0, 0, vertexCount, 3, flags);
                mesh.SetTriangles(indices, 0, false);
            }
            else
            {
                // Only the fabric near the shoulders changes its embroidery weight.
                mesh.SetVertexBufferData(surfaceUV, coatStart, coatStart, coatUpper.points.Length, 3, flags);
                mesh.SetVertexBufferData(surfaceUV, rightSleeveStart, rightSleeveStart, sleeveCapCount, 3, flags);
                mesh.SetVertexBufferData(surfaceUV, leftSleeveStart, leftSleeveStart, sleeveCapCount, 3, flags);
            }
            if (rebuildLayout || caseVisible != lastFrame.caseVisible)
            {
                var range = mesh.GetSubMesh(0);
                range.indexCount = caseVisible ? indices.Count : bodyIndices;
                range.vertexCount = caseVisible ? vertexCount : bodyVertices;
                mesh.SetSubMesh(0, range, flags);
                if (!caseVisible)
                {
                    // Clear unused positions once to keep the bounds tight after the draw.
                    vertexCount = mesh.vertexCount;
                    Array.Clear(vertices, bodyVertices, vertexCount - bodyVertices);
                }
            }
            mesh.SetVertexBufferData(vertices, 0, 0, vertexCount, 0, flags);
            if (colorsChanged) mesh.SetVertexBufferData(colors, 0, 0, colors.Count, 1, flags);
            mesh.RecalculateBounds();
        }

        static Shape StandingCollar()
        {
            Shape band = Profile(new[] { 1.04f,1.057f,1.07f,1.082f },
                new[] { .068f,.059f,.053f,.051f }, new[] { .067f,.058f,.053f,.051f }, 32, 2);
            for (int i = 0; i < band.points.Length; i++)
            {
                float front = Mathf.Max(0,band.points[i].z/.068f);
                band.points[i].y -= .045f * front * front;
                band.normals[i].z += band.normals[i].y * .09f * front/.068f;
                band.normals[i].Normalize();
            }
            return band;
        }

        static Shape SculptNeck()
        {
            // Flare into the collar and widen again behind the jaw.
            Shape shape = Profile(new[] { 1.017f, 1.044f, 1.064f, 1.093f, 1.13f, NeckJoint },
                new[] { .078f, .060f, .044f, .038f, .039f, .045f },
                new[] { .076f, .064f, .049f, .042f, .041f, .043f }, 32, 3);
            shape.tint = new Color[shape.points.Length];
            for (int i = 0; i < shape.points.Length; i++)
            {
                float t = Mathf.InverseLerp(1.037f, NeckJoint, shape.points[i].y);
                shape.points[i].z += HeadForward * t*t*(3-2*t);
                shape.normals[i].y -= shape.normals[i].z * HeadForward * 6*t*(1-t) / (NeckJoint-1.037f);
                shape.normals[i].Normalize();
                float shade = Mathf.SmoothStep(0, 1, (shape.points[i].y - 1.064f) / .042f);
                shape.tint[i] = Color.Lerp(new Color(.94f,.87f,.83f), new Color(.68f,.51f,.47f), shade);
            }
            return shape;
        }

        // Horizontal sections sweep from the chin, around the mandibular angle, to the crown.
        static class Skull
        {
            public static readonly float[] Y = { 0, .004f,.014f,.028f,.046f,.068f,.086f,.104f,.124f,.148f,.167f,.179f };
            public static readonly float[] Width = { .006f,.017f,.032f,.045f,.053f,.061f,.062f,.063f,.064f,.057f,.037f,.008f };
            public static readonly float[] Depth = { .006f,.013f,.025f,.044f,.058f,.071f,.078f,.081f,.079f,.07f,.047f,.012f };
            public static readonly float[] Center = { .046f,.046f,.037f,.022f,.008f,-.005f,-.011f,-.012f,-.011f,-.009f,-.008f,-.008f };
        }

        static float Bump(float x, float y, float w, float h) => Mathf.Exp(-x*x/(w*w) - y*y/(h*h));

        static float Relief(float x, float y)
        {
            x = Mathf.Abs(x);
            float bridge = .0095f*Bump(x,y-.079f,.009f,.027f);
            float nose = .014f*Bump(x,y-.058f,.0085f,.011f) + .005f*Bump(x-.009f,y-.054f,.005f,.005f);
            float cheeks = .005f*Bump(x-.034f,y-.068f,.022f,.019f);
            float orbit = -.004f*Bump(x-.026f,y-.087f,.016f,.009f) + .003f*Bump(x-.024f,y-.102f,.024f,.009f);
            float lips = .004f*Bump(x,y-.033f,.018f,.011f) - .001f*Bump(x,y-.021f,.014f,.006f);
            return bridge + nose + cheeks + orbit + lips;
        }

        static float FaceZ(float x, float y)
        {
            float u = x / SmoothValue(Skull.Y, Skull.Width, y);
            return SmoothValue(Skull.Y, Skull.Center, y) + SmoothValue(Skull.Y, Skull.Depth, y)
                * Mathf.Sqrt(Mathf.Max(0,1-u*u)) + Relief(x,y);
        }

        static Shape SculptHead()
        {
            const int slices = 104, sections = 7;
            Shape shape = Profile(Skull.Y, Skull.Width, Skull.Depth, slices, sections);
            int rows = (Skull.Y.Length-1)*sections+1;
            shape.tint = new Color[shape.points.Length];
            for (int i = 0; i < shape.points.Length; i++)
            {
                Vector3 p = shape.points[i];
                float front = Mathf.SmoothStep(0,1,p.z/.021f);
                float x = Mathf.Abs(p.x);
                shape.points[i].z += SmoothValue(Skull.Y, Skull.Center, p.y) + front*Relief(p.x,p.y);
                float eyes = Bump(x-.027f,p.y-.09f,.022f,.011f);
                float cheek = Bump(x-.039f,p.y-.064f,.018f,.015f);
                float nostril = Bump(x-.006f,p.y-.052f,.004f,.002f);
                Color tint = Color.Lerp(Color.white, new Color(.53f,.32f,.30f), front*(eyes*.39f + nostril*.91f));
                shape.tint[i] = Color.Lerp(tint, new Color(1,.69f,.68f), front*cheek*.55f);
            }
            // Derive normals from the displaced surface, including the underside of the jaw.
            for (int r = 0; r < rows; r++) for (int k = 0; k < slices; k++)
            {
                int i = r*slices + k;
                Vector3 y = shape.points[Math.Min(rows-1,r+1)*slices+k] - shape.points[Math.Max(0,r-1)*slices+k];
                Vector3 a = shape.points[r*slices+(k+1)%slices] - shape.points[r*slices+(k+slices-1)%slices];
                shape.normals[i] = Vector3.Cross(y.normalized,a.normalized).normalized;
            }
            return shape;
        }

        static readonly Shape features = FacialFeatures();
        static Shape FacialFeatures()
        {
            // Sample the same face surface for the lids, irises, brows and lips. Each
            // ribbon is tapered at its corners and has its own curvature and colour.
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            Color ink = new Color(.033f,.026f,.045f);
            void Ribbon(int side, int columns, int rows, Func<float,float,(float x,float y,float depth,Color color)> sample)
            {
                int first = points.Count;
                for (int j=0; j<=rows; j++) for (int i=0; i<=columns; i++)
                {
                    var v = sample(i/(float)columns,j/(float)rows);
                    float x = side*v.x, y = v.y;
                    points.Add(new Vector3(x,y,FaceZ(x,y)+v.depth));
                    const float h = .0002f;
                    normals.Add(new Vector3(FaceZ(x-h,y)-FaceZ(x+h,y),FaceZ(x,y-h)-FaceZ(x,y+h),2*h).normalized);
                    colors.Add(v.color);
                    if (i == 0 || j == 0) continue;
                    int d = first+j*(columns+1)+i, a = d-columns-2;
                    int b = side > 0 ? a+1 : d-1, c = side > 0 ? d-1 : a+1;
                    indices.Add(a); indices.Add(b); indices.Add(c);
                    indices.Add(c); indices.Add(b); indices.Add(d);
                }
            }
            float Arc(float u) => .025f + .975f*Mathf.Sin(Mathf.PI*u);
            // The temples recede under the head's forward pitch. Lower the outer
            // corners in head space so both ends of each eye read level from the front.
            float EyeX(float u) => .012f + .030f*u;
            float LidArc(float u) => .025f + .975f*4*u*(1-u);
            float LidAxis(float u) => .0873f - .0016f*u;
            float Top(float u) => LidAxis(u) + .0048f*LidArc(u)*(1.08f-.16f*u);
            float Bottom(float u) => LidAxis(u) - .0041f*LidArc(u);
            for (int side=-1; side<=1; side+=2)
            {
                Ribbon(side,56,20,(u,v) => {
                    float x = EyeX(u), y = Mathf.Lerp(Bottom(u),Top(u),v);
                    float dx = x-.0258f, dy = y-.0874f;
                    float r = Mathf.Sqrt(dx*dx+dy*dy);
                    float fiber = .9f + .1f*Mathf.Sin(Mathf.Atan2(dy,dx)*19);
                    Color iris = Color.Lerp(new Color(.155f,.43f,.55f)*fiber,ink,v);
                    iris = Color.Lerp(iris,ink,Mathf.SmoothStep(0,1,(r-.0048f)/.0011f));
                    Color color = Color.Lerp(iris,new Color(.985f,.955f,.91f),Mathf.SmoothStep(0,1,(r-.0059f)/.0008f));
                    color = Color.Lerp(ink,color,Mathf.SmoothStep(0,1,(r-.0028f)/.00065f));
                    color = Color.Lerp(color,new Color(.67f,.91f,1f),.56f*Bump(dx+side*.0029f,dy+.0023f,.0014f,.00073f));
                    color = Color.Lerp(color,Color.white,Mathf.SmoothStep(0,1,(Bump(dx-side*.0018f,dy-.0013f,.0014f,.0013f)-.25f)*2));
                    return (x,y,.00065f+.0016f*LidArc(u)*Mathf.Sin(v*Mathf.PI),color);
                });
                Ribbon(side,36,3,(u,v) => (EyeX(u),Top(u)+(v-.30f)*(.0004f+.0021f*LidArc(u)),
                    .00155f,ink));
                Ribbon(side,32,2,(u,v) => {
                    float t = .09f+.85f*u;
                    float y = Top(t)+.0016f+.0021f*LidArc(u)+v*(.00012f+.00045f*LidArc(u));
                    return (EyeX(t),y,.0007f,Color.Lerp(new Color(.72f,.44f,.36f),new Color(.49f,.27f,.24f),Arc(u)));
                });
                Ribbon(side,36,4,(u,v) => {
                    float arch = .0021f*Mathf.SmoothStep(0,1,u/.63f) - .0026f*Mathf.SmoothStep(0,1,(u-.63f)/.37f);
                    float width = .00025f + (.0041f+.0007f*Arc(u))*Mathf.SmoothStep(0,1,u/.18f)
                        * (1-Mathf.SmoothStep(0,1,(u-.47f)/.53f));
                    float y = .1001f-.0017f*u+arch+(v-.5f)*width;
                    return (.012f+.035f*u,y,.00085f,Color.Lerp(new Color(.096f,.074f,.085f),new Color(.26f,.205f,.205f),v));
                });
                Ribbon(side,36,2,(u,v) => (EyeX(u),Bottom(u)+(v-.55f)*(.0003f+.0005f*LidArc(u)),
                    .0011f,new Color(.42f,.245f,.225f)));
            }
            Ribbon(1,44,10,(u,v) => {
                float x = (u-.5f)*.038f;
                float y = .034f-.0018f*Arc(u)+(v-.5f)*.0065f*Arc(u);
                Color lip = Color.Lerp(new Color(.945f,.52f,.43f),new Color(.68f,.31f,.265f),v);
                lip = Color.Lerp(lip,new Color(1,.76f,.64f),.48f*Bump(u-.46f,v-.26f,.13f,.13f));
                if (Mathf.Abs(v-.5f) < .08f) lip = new Color(.23f,.094f,.087f);
                return (x,y,.00032f+.001f*Arc(u)*Mathf.Sin(v*Mathf.PI),lip);
            });
            return new Shape { points=points.ToArray(), normals=normals.ToArray(), tint=colors.ToArray(), indices=indices.ToArray() };
        }

        static Shape HairCap()
        {
            var cap = Profile(new[] { .037f,.062f,.097f,.136f,.162f,.18f,.19f,.193f },
                new[] { .023f,.053f,.066f,.071f,.061f,.042f,.021f,.004f },
                new[] { .024f,.054f,.076f,.088f,.078f,.054f,.028f,.006f },48,4);
            for (int i=0;i<cap.points.Length;i++)
            {
                var v = cap.points[i];
                // Recede over the temples, leaving the forehead and ears exposed.
                float t = Mathf.SmoothStep(0,1,(.15f-v.y)/.10f);
                float slope = .031f*t;
                cap.points[i].z -= .012f + slope;
                if (v.y > .05f && v.y < .15f)
                {
                    float u = (.15f-v.y)/.1f;
                    cap.normals[i].y -= cap.normals[i].z * 1.86f*u*(1-u);
                    cap.normals[i].Normalize();
                }
            }
            return cap;
        }
        // A single quad cage from forearm to fingertips. Each digit grows out of
        // a boundary of the palm, so the webs stay closed throughout the pose blend.
        static class HandSculpt
        {
            public static Shape[] Poses()
            {
                var poses = new Shape[9];
                for (int i=0;i<poses.Length;i++) poses[i] = new Cage().Build(i/(poses.Length-1f));
                return poses;
            }

            sealed class Cage
            {
                readonly List<Vector3> points = new List<Vector3>();
                readonly List<float> warmth = new List<float>();
                readonly List<int[]> faces = new List<int[]>();
                int Add(Vector3 p,float shade=0)
                {
                    points.Add(p); warmth.Add(shade); return points.Count-1;
                }
                void Join(int[] a,int[] b,bool thumbOpening=false)
                {
                    for(int j=0;j<a.Length;j++)
                    {
                        if(thumbOpening && (j==8 || j==9)) continue;
                        int k=(j+1)%a.Length;
                        faces.Add(new[]{a[j],b[j],b[k],a[k]});
                    }
                }
                void Cap(int[] loop,Vector3 center,bool reverse=false)
                {
                    int c=Add(center,.16f);
                    for (int i=0;i<loop.Length;i+=2)
                    {
                        int a=loop[i],b=loop[i+1],d=loop[(i+2)%loop.Length];
                        faces.Add(reverse ? new[]{c,a,b,d} : new[]{c,d,b,a});
                    }
                }
                int[] Palm(float x,float w,float z,float h,float round,float slope=0,bool openSide=false)
                {
                    int[] r=new int[20];
                    for (int i=0;i<=8;i++)
                    {
                        float v=i*.25f-1;
                        float a=Mathf.Lerp(v,Mathf.Sin(v*1.3f),round);
                        float d=h*Mathf.Lerp(1-.17f*v*v,Mathf.Cos(v*1.3f),round);
                        float ridge=x>0 && (i&1)==1 ? 1.5f : 0;
                        float px=x+slope*v;
                        r[i]=Add(new Vector3(px,a*w,z+d+ridge),ridge*.14f);
                        r[18-i]=Add(new Vector3(px,a*w,z-d),.25f);
                    }
                    if(!openSide) r[9]=Add(new Vector3(x+slope,w,z),.12f);
                    r[19]=Add(new Vector3(x-slope,-w,z),.15f);
                    return r;
                }
                static readonly float[] across={-.71f,0,.71f,1,.71f,0,-.71f,-1};
                static readonly float[] depth={.71f,1,.71f,0,-.71f,-1,-.71f,0};
                int[] Section(Vector3 center,Vector3 right,Vector3 back,float shade)
                {
                    int[] r = new int[8];
                    for(int i=0;i<8;i++)
                        r[i]=Add(center+right*across[i]+back*depth[i],shade+.12f*(1-depth[i]));
                    return r;
                }

                public Shape Build(float open)
                {
                    var arm=Palm(-115,24,28,22,1);
                    Cap(arm,new Vector3(-116,0,28),true);
                    var lower=Palm(-78,20,28,17,1);
                    var wrist=Palm(-53,20,28,16.4f,.96f);
                    var heel=Palm(-39,24,28,15,.65f);
                    var baseThumb=Palm(-27,28,28.5f,14.5f,.46f,openSide:true);
                    var thenar=Palm(-14,30,29.5f,12.6f,.32f);
                    var palm=Palm(-3,30,29,10.6f,.12f,1.6f);
                    var ends=Palm(8,30,27,8.6f,0,1.8f);
                    Join(arm,lower); Join(lower,wrist); Join(wrist,heel);
                    Join(heel,baseThumb,true); Join(baseThumb,thenar,true);
                    Join(thenar,palm); Join(palm,ends);
                    Thumb(new[]{thenar[8],baseThumb[8],heel[8],heel[9],heel[10],baseThumb[10],thenar[10],thenar[9]},open);
                    var webs=new[]{ends[19],Add(new Vector3(7,-15,27),.65f),Add(new Vector3(8,0,27),.65f),
                        Add(new Vector3(9,15,27),.65f),ends[9]};
                    for(int i=0;i<4;i++)
                    {
                        int j=2*i;
                        Finger(new[]{ends[j],ends[j+1],ends[j+2],webs[i+1],
                            ends[16-j],ends[17-j],ends[18-j],webs[i]},i,Mathf.Min(1,open*1.6f));
                    }
                    return Subdivide();
                }
                static readonly float[] lengths={.84f,.96f,1,.947f};
                static readonly float[] widths={.955f,1.03f,1.06f,1.055f};
                void Finger(int[] ring,int i,float open)
                {
                    // Stagger the knuckles and vary the phalanx lengths and flexion.
                    float y=(i-1.5f)*15;
                    float[] bend={31,46,65,82,98,119,142,160,180,198,211};
                    float[] radii={8.2f,8f,7.65f,7.65f,8.35f,7.45f,7.2f,7.65f,6.9f,6.68f,5.3f};
                    float[] radial={27.2f,26.1f,25.2f,25.6f,27.3f,25.4f,24.7f,26.3f,25.1f,24.3f,24.3f};
                    Vector3 center = new Vector3(8+y*.06f,y,27);
                    Vector3 previous=center;
                    float angle=0, lastCurl=0;
                    for(int j=0;j<bend.Length;j++)
                    {
                        float t=(j+1f)/bend.Length;
                        float curl=(17+(bend[j]-17)*lengths[i]+(i-1.5f)*1.8f)*Mathf.Deg2Rad;
                        var closed=new Vector3(radial[j]*Mathf.Sin(curl),y*(1-.045f*t),radial[j]*Mathf.Cos(curl));
                        float a=Mathf.Lerp(curl,(7+(71-i*12)*t*t)*Mathf.Deg2Rad,open);
                        float mid=(angle+a)*.5f;
                        // Blend segment directions, not fingertip positions.
                        float turn=mid-(lastCurl+curl)*.5f;
                        Vector3 delta=closed-previous;
                        float c=Mathf.Cos(turn),s=Mathf.Sin(turn);
                        center+=new Vector3(c*delta.x+s*delta.z,delta.y+open*(i-1.5f)*.24f,
                            c*delta.z-s*delta.x)*(1-.16f*open);
                        previous=closed; lastCurl=curl;
                        float r=radii[j]*widths[i];
                        var next=Section(center,Vector3.up*r,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*r,
                            j==4 || j==7 ? .49f : j>=9 ? .29f : .08f);
                        if(j>=8) warmth[next[1]]=-1;
                        Join(ring,next); ring=next; angle=a;
                    }
                    Cap(ring,center+new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle))*3.3f);
                }
                void Thumb(int[] ring,float open)
                {
                    Vector3[] closed={new Vector3(-26,32,25),new Vector3(-27,34,16),new Vector3(-28,32,7),
                        new Vector3(-28,29,-4),new Vector3(-26,25,-16),new Vector3(-21,20,-26),
                        new Vector3(-13,13,-33),new Vector3(-7,8,-35)};
                    Vector3[] free={new Vector3(-26,33,26),new Vector3(-22,38,22),new Vector3(-16,40,17),
                        new Vector3(-8,40,12),new Vector3(0,40,9),new Vector3(8,39,7),
                        new Vector3(14,38,6),new Vector3(19,36,6)};
                    float[] radius={11,11.8f,11.1f,10.3f,10.5f,9.8f,9.3f,6.6f};
                    Vector3 axis=Vector3.left, tangent=Vector3.up;
                    // The thumb clears the index finger to the side before unfolding.
                    Vector3[] lifted={new Vector3(-27,31,25),new Vector3(-28,36,17),new Vector3(-29,39,7),
                        new Vector3(-30,40,-3),new Vector3(-31,40,-13),new Vector3(-31,39,-22),
                        new Vector3(-30,37,-30),new Vector3(-28,35,-36)};
                    for(int i=0;i<closed.Length;i++)
                        closed[i]=Vector3.Lerp(Vector3.Lerp(closed[i],lifted[i],Mathf.Min(1,open*2)),free[i],
                            Mathf.InverseLerp(.625f,1,open));
                    for(int i=0;i<closed.Length;i++)
                    {
                        Vector3 prev=i==0 ? new Vector3(-27,21,28) : closed[i-1];
                        tangent=(closed[Math.Min(i+1,closed.Length-1)]-prev).normalized;
                        axis=Vector3.ProjectOnPlane(axis,tangent).normalized;
                        Vector3 back=Vector3.Cross(tangent,axis);
                        var next=Section(closed[i],axis*radius[i],back*(radius[i]*.9f),i==3?.38f:.17f);
                        if(i>=5) warmth[next[1]]=-1;
                        Join(ring,next); ring=next;
                    }
                    Cap(ring,closed[closed.Length-1]+tangent*3.8f);
                }

                // Catmull-Clark on the shared quad cage, once per key pose.
                Shape Subdivide()
                {
                    int count=points.Count;
                    var edges=new Dictionary<(int,int),int>();
                    var average=new Vector3[count];
                    var degree=new int[count];
                    var tris=new List<int>(faces.Count*24);
                    foreach(var face in faces)
                    {
                        Vector3 mid=Vector3.zero; float shade=0;
                        foreach(int v in face){mid+=points[v]*.25f;shade+=warmth[v]*.25f;}
                        int center=Add(mid,shade);
                        int[] half=new int[4];
                        for(int k=0;k<4;k++)
                        {
                            int a=face[k],b=face[(k+1)%4];
                            var key=a<b?(a,b):(b,a);
                            if(!edges.TryGetValue(key,out int idx))
                            {
                                idx=Add((points[a]+points[b])*.25f,(warmth[a]+warmth[b])*.25f);
                                edges.Add(key,idx);
                            }
                            half[k]=idx;
                            points[idx]+=mid*.25f; warmth[idx]+=shade*.25f;
                            degree[a]++; average[a]+=mid+points[a]+points[b];
                        }
                        for(int k=0;k<4;k++)
                        {
                            int a=face[k],b=half[k],d=half[(k+3)%4];
                            tris.Add(a);tris.Add(b);tris.Add(center);
                            tris.Add(a);tris.Add(center);tris.Add(d);
                        }
                    }
                    for(int i=0;i<count;i++)
                    {
                        float n=degree[i];
                        points[i]=((n-3)*points[i]+average[i]/n)/n;
                    }
                    var normals=new Vector3[points.Count];
                    for(int i=0;i<tris.Count;i+=3)
                    {
                        int a=tris[i],b=tris[i+1],c=tris[i+2];
                        Vector3 n=Vector3.Cross(points[b]-points[a],points[c]-points[a]).normalized;
                        normals[a]+=n;normals[b]+=n;normals[c]+=n;
                    }
                    var uv=new Vector2[points.Count];
                    var tint=new Color[points.Count];
                    for(int i=0;i<points.Count;i++)
                    {
                        normals[i].Normalize();
                        uv[i]=new Vector2(Mathf.SmoothStep(0,1,(-points[i].x-35)/35f),0);
                        points[i]*=.001f;
                        tint[i]=warmth[i]<0 ? Color.Lerp(Color.white,new Color(1,.89f,.84f),-warmth[i])
                            : Color.Lerp(Color.white,new Color(.87f,.62f,.56f),warmth[i]);
                    }
                    return new Shape { points=points.ToArray(), normals=normals, indices=tris.ToArray(),uv=uv,tint=tint };
                }
            }
        }
        static Shape Boot()
        {
            float[] y = { -.049f,-.038f,-.023f,-.006f,.008f,.026f,.05f,.074f };
            float[] forward = { .039f,.039f,.041f,.038f,.025f,.014f,.004f,0f };
            Shape shape = Profile(y,new[] { .052f,.059f,.060f,.058f,.054f,.05f,.048f,.046f },
                new[] { .099f,.11f,.112f,.109f,.088f,.067f,.056f,.05f },40,4);
            shape.tint = new Color[shape.points.Length];
            for (int i = 0; i < shape.points.Length; i++)
            {
                Vector3 p = shape.points[i], n = shape.normals[i];
                float slope = (SmoothValue(y, forward, p.y + 0.0001f) - SmoothValue(y, forward, p.y - 0.0001f)) / 0.0002f;
                p.z += SmoothValue(y, forward, p.y); shape.points[i] = p;
                shape.normals[i] = new Vector3(n.x, n.y - slope * n.z, n.z).normalized;
                float sole = 1 - Mathf.SmoothStep(0, 1, (p.y + 0.045f) / 0.012f);
                shape.tint[i] = Color.Lerp(Color.white, new Color(0.60f, 0.66f, 0.74f), sole);
            }
            return shape;
        }
        static Shape Sphere(int rings = 12, int slices = 24)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float a = ring * Mathf.PI / rings;
                for (int i = 0; i < slices; i++)
                {
                    float angle = i * Mathf.PI * 2 / slices;
                    Vector3 v = new Vector3(Mathf.Sin(a) * Mathf.Cos(angle), -Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(angle));
                    p.Add(v); n.Add(v); uv.Add(new Vector2(i / (float)slices, ring / (float)rings));
                }
            }
            Connect(rings + 1, slices, t);
            return new Shape { points = p.ToArray(), normals = n.ToArray(), indices = t.ToArray(), uv = uv.ToArray() };
        }
        static float SmoothValue(float[] times, float[] values, float time)
        {
            int last = times.Length - 1;
            if (time <= times[0]) return values[0];
            if (time >= times[last]) return values[last];
            int segment = 0;
            while (segment < last - 1 && time > times[segment + 1]) segment++;
            float Slope(int i)
            {
                if (i == 0) return (values[1] - values[0]) / (times[1] - times[0]);
                if (i == last) return (values[last] - values[last - 1]) / (times[last] - times[last - 1]);
                float a = (values[i] - values[i - 1]) / (times[i] - times[i - 1]);
                float b = (values[i + 1] - values[i]) / (times[i + 1] - times[i]);
                return a * b <= 0 ? 0 : 2 * a * b / (a + b);
            }
            float span = times[segment + 1] - times[segment], u = (time - times[segment]) / span, u2 = u * u, u3 = u2 * u;
            float value = (2 * u3 - 3 * u2 + 1) * values[segment] + (u3 - 2 * u2 + u) * span * Slope(segment)
                + (-2 * u3 + 3 * u2) * values[segment + 1] + (u3 - u2) * span * Slope(segment + 1);
            return Mathf.Clamp(value, Mathf.Min(values[segment], values[segment + 1]), Mathf.Max(values[segment], values[segment + 1]));
        }
        static Vector3 Curve(ref Vector3 points, int length, float progress)
        {
            float time = Mathf.Clamp01(progress) * (length - 1);
            int i = Mathf.Min(length - 2, Mathf.FloorToInt(time)); float t = time - i;
            Vector3 a = Unsafe.Add(ref points, Mathf.Max(0, i - 1));
            Vector3 b = Unsafe.Add(ref points, i);
            Vector3 c = Unsafe.Add(ref points, i + 1);
            Vector3 d = Unsafe.Add(ref points, Mathf.Min(length - 1, i + 2));
            return 0.5f * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t);
        }
        static Shape Profile(float[] controls, float[] controlX, float[] controlZ, int slices = 40, int subdivisions = 4)
        {
            int rows = (controls.Length - 1) * subdivisions + 1;
            var heights = new float[rows]; var rx = new float[rows]; var rz = new float[rows];
            for (int i = 0; i < rows; i++)
            {
                int segment = Mathf.Min(controls.Length - 2, i / subdivisions);
                heights[i] = Mathf.Lerp(controls[segment], controls[segment + 1], (i - segment * subdivisions) / (float)subdivisions);
                rx[i] = SmoothValue(controls, controlX, heights[i]); rz[i] = SmoothValue(controls, controlZ, heights[i]);
            }
            var p = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int ring = 0; ring < heights.Length; ring++)
            {
                int lo = Mathf.Max(0, ring - 1), hi = Mathf.Min(heights.Length - 1, ring + 1);
                float dx = (rx[hi] - rx[lo]) / Mathf.Max(0.000001f, heights[hi] - heights[lo]);
                float dz = (rz[hi] - rz[lo]) / Mathf.Max(0.000001f, heights[hi] - heights[lo]);
                for (int i = 0; i < slices; i++)
                {
                    float a = i * Mathf.PI * 2 / slices;
                    p.Add(new Vector3(rx[ring] * Mathf.Cos(a), heights[ring], rz[ring] * Mathf.Sin(a)));
                    Vector3 normal = new Vector3(rz[ring] * Mathf.Cos(a), -(dx * rz[ring] * Mathf.Cos(a) * Mathf.Cos(a)
                        + dz * rx[ring] * Mathf.Sin(a) * Mathf.Sin(a)), rx[ring] * Mathf.Sin(a));
                    n.Add(normal.sqrMagnitude > 0.000000001f ? normal.normalized : new Vector3(Mathf.Cos(a), -(dx + dz) * 0.5f, Mathf.Sin(a)).normalized);
                    uv.Add(new Vector2(i / (float)slices, Mathf.InverseLerp(heights[0], heights[heights.Length - 1], heights[ring])));
                }
            }
            Connect(heights.Length, slices, t);
            for (int cap = 0; cap < 2; cap++)
            {
                int ring = cap == 0 ? 0 : heights.Length - 1, center = p.Count;
                p.Add(new Vector3(0, heights[ring], 0)); n.Add(cap == 0 ? Vector3.down : Vector3.up); uv.Add(Vector2.one * 0.5f);
                int rim = p.Count;
                for (int i = 0; i < slices; i++) { p.Add(p[ring * slices + i]); n.Add(cap == 0 ? Vector3.down : Vector3.up); uv.Add(new Vector2(i / (float)slices, cap)); }
                for (int i = 0; i < slices; i++)
                { t.Add(center); t.Add(rim + (cap == 0 ? i : (i + 1) % slices)); t.Add(rim + (cap == 0 ? (i + 1) % slices : i)); }
            }
            return new Shape { points = p.ToArray(), normals = n.ToArray(), indices = t.ToArray(), uv = uv.ToArray() };
        }
        static Vector3 CoatPoint(float angle, float t, bool upper)
        {
            t = Mathf.Clamp01(t);
            float a = angle * Mathf.Deg2Rad;
            float fold = Mathf.Cos(a * 12 + t*1.7f);
            if (upper)
            {
                float height = Mathf.Lerp(chestY[0],chestY[chestY.Length-1],t);
                float width = SmoothValue(chestY,robeWidth,height);
                float front = SmoothValue(chestY,robeFront,height);
                float back = SmoothValue(chestY,robeBack,height);
                float ripple = .0015f * fold * (1 - Mathf.SmoothStep(0,1,t));
                return new Vector3(-(width+ripple)*Mathf.Sin(a),height,
                    (front-back)*.5f + ((front+back)*.5f+ripple)*Mathf.Cos(a));
            }
            float flare = Mathf.Pow(1-t,1.24f);
            float xRadius = Mathf.Lerp(.121f,.481f,flare);
            float zRadius = Mathf.Lerp(.099f,.320f,flare);
            float pleat = .035f * flare * fold;
            float y = Mathf.Lerp(.165f,.783f + ExtraLegLength,t) + flare * (.051f * Mathf.Cos(a*4) + .023f * Mathf.Sin(a*9));
            return new Vector3(-(xRadius + pleat) * Mathf.Sin(a), y, (zRadius + pleat) * Mathf.Cos(a));
        }
        static Shape CoatPanel(float start, float end, bool upper = false)
        {
            int rings = upper ? 33 : 23;
            int slices = Mathf.CeilToInt((end - start) / 4), columns = slices + 1;
            var p = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var lining = new List<bool>(); var tri = new List<int>();
            for (int inside = 0; inside < 2; inside++) for (int ring = 0; ring < rings; ring++) for (int i = 0; i <= slices; i++)
            {
                float t = ring / (rings - 1f), angle = Mathf.Lerp(start, end, i / (float)slices);
                Vector3 vertical = CoatPoint(angle, t + 0.001f, upper) - CoatPoint(angle, t - 0.001f, upper);
                Vector3 angular = CoatPoint(angle + 0.01f, t, upper) - CoatPoint(angle - 0.01f, t, upper);
                Vector3 normal = Vector3.Cross(vertical.normalized, angular.normalized).normalized;
                p.Add(CoatPoint(angle, t, upper) - normal * (inside * 0.007f));
                n.Add(inside == 0 ? normal : -normal); uv.Add(new Vector2(i / (float)slices, t)); lining.Add(inside != 0);
            }
            int layer = rings * columns;
            for (int inside = 0; inside < 2; inside++) for (int r = 0; r < rings - 1; r++) for (int i = 0; i < slices; i++)
            {
                int a = inside * layer + r * columns + i, b = a + columns, c = a + 1, d = b + 1;
                if (inside == 0) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(c); tri.Add(b); tri.Add(d); }
                else { tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(c); tri.Add(d); tri.Add(b); }
            }
            void Cap(int a, int b, Vector3 expected)
            {
                Vector3 pa = p[a], pb = p[b], pc = p[a + layer], pd = p[b + layer];
                Vector3 normal = Vector3.Cross(pb - pa, pc - pa).normalized;
                bool reverse = Vector3.Dot(normal, expected) < 0;
                if (reverse) normal = -normal;
                int offset = p.Count;
                foreach (Vector3 v in new[] { pa, pb, pc, pd }) { p.Add(v); n.Add(normal); uv.Add(Vector2.one * 0.5f); lining.Add(true); }
                int[] order = reverse ? new[] { 0, 2, 1, 2, 3, 1 } : new[] { 0, 1, 2, 2, 1, 3 };
                foreach (int index in order) tri.Add(offset + index);
            }
            for (int i = 0; i < slices; i++)
            { Cap(i, i + 1, Vector3.down); Cap((rings - 1) * columns + i, (rings - 1) * columns + i + 1, Vector3.up); }
            for (int r = 0; r < rings - 1; r++)
            {
                Vector3 a = CoatPoint(start + 0.01f, 0.5f, upper) - CoatPoint(start - 0.01f, 0.5f, upper);
                Vector3 b = CoatPoint(end + 0.01f, 0.5f, upper) - CoatPoint(end - 0.01f, 0.5f, upper);
                Cap(r * columns, (r + 1) * columns, -a);
                Cap(r * columns + slices, (r + 1) * columns + slices, b);
            }
            return new Shape { points = p.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), lining = lining.ToArray(), indices = tri.ToArray() };
        }
        static Shape[] HairLocks(bool front)
        {
            var result = new List<Shape>();
            if (front)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    // Small parting over the brow and tapered locks in front of the ear.
                    result.Add(Swept(new[] {
                        new Vector3(side*.016f,.183f,.016f), new Vector3(side*.008f-.003f,.161f,.055f),
                        new Vector3(side*.009f-.004f,.136f,.078f), new Vector3(side*.018f-.002f,.119f+side*.003f,.081f),
                        new Vector3(side*.032f,.111f+side*.004f,.07f) },
                        new[] { .009f,.014f,.011f,.006f,.0006f }, new[] { .006f,.009f,.009f,.006f,.0005f }));
                    result.Add(Swept(new[] {
                        new Vector3(side*.05f,.152f,.035f), new Vector3(side*.062f,.131f,.043f),
                        new Vector3(side*.066f,.108f,.036f), new Vector3(side*.065f,.086f,.024f),
                        new Vector3(side*.071f,.068f,.013f) },
                        new[] { .012f,.013f,.01f,.005f,.0005f }, new[] { .008f,.009f,.008f,.005f,.0005f }));
                    // Comb the side layers back from the temple towards the hair tie.
                    for (int i=-1; i<3; i++)
                        result.Add(Swept(new[] {
                            new Vector3(side*.048f,.128f-i*.012f,.040f),
                            new Vector3(side*(i<0?.061f:.067f),.134f-i*.014f,.009f),
                            new Vector3(side*(i<0?.054f:.064f),.146f-i*.016f,-.031f),
                            new Vector3(side*(i<0?.035f:.044f),.161f-i*.013f,-.063f),
                            new Vector3(side*.018f,.174f-i*.004f,-.070f) },
                            new[] { .008f,.013f,.015f,.012f,.003f },new[] { .006f,.009f,.01f,.009f,.003f }));
                    // Narrow flyaways break up the heavy outer fringe without obscuring the eye.
                    result.Add(Swept(new[] {
                        new Vector3(side*.023f,.17f,.043f),new Vector3(side*.034f,.147f,.072f),
                        new Vector3(side*.042f,.128f,.077f),new Vector3(side*.057f,.109f,.066f),
                        new Vector3(side*.061f,.086f+side*.009f,.055f),new Vector3(side*.056f,.067f+side*.009f,.047f) },
                        new[] { .004f,.0055f,.005f,.003f,.0017f,.00024f },new[] { .003f,.0035f,.003f,.002f,.0012f,.00021f }));
                    result.Add(Swept(new[] {
                        new Vector3(side*.048f,.14f,-.012f),new Vector3(side*.063f,.108f,-.019f),
                        new Vector3(side*.077f,.065f,-.026f),new Vector3(side*.074f,.024f,-.012f),
                        new Vector3(side*.079f,-.018f,.009f),new Vector3(side*.068f,-.046f+side*.011f,.022f) },
                        new[] { .007f,.009f,.007f,.005f,.0024f,.00035f },new[] { .008f,.010f,.006f,.004f,.002f,.00025f }));
                }
                for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 4; i++)
                    result.Add(Swept(new[] {
                        new Vector3(side*(.009f+i*.007f),.181f,-.035f),
                        new Vector3(side*(.017f+i*.01f),.175f,.029f-i*.006f),
                        new Vector3(side*(.025f+i*.011f),.15f,.063f-i*.011f),
                        new Vector3(side*(.043f+i*.009f),.122f-i*.004f,.066f-i*.016f),
                        new Vector3(side*(.06f+i*.005f),.105f-i*.006f,.045f-i*.016f),
                        new Vector3(side*(.079f+i*.002f),.112f-i*.014f,.021f-i*.02f) },
                        new[] { .015f,.017f,.019f,.012f,.008f,.0005f }, new[] { .009f,.012f,.015f,.01f,.006f,.0006f }));
            }
            else
            {
                for (int i = 0; i < 22; i++)
                {
                    bool fine = i>=16;
                    float x = fine ? (i%2==0?-1:1)*(.131f+.009f*((i-16)/2)) : (i%8-3.5f)*.035f;
                    float wave = Mathf.Sin(i*2.41f);
                    float layer = (i%16 / 8) * .67f + .27f * ((i%8)/7f) + .07f * wave;
                    float loose = fine ? .057f*Mathf.Cos(i*3.31f) : .009f*wave;
                    result.Add(Swept(new[] { new Vector3(x*.145f,0,0),
                        new Vector3(x*.28f,.043f+wave*.009f,-.068f),
                        new Vector3(x*.46f,.009f,-.118f - layer*.031f),
                        new Vector3(x*.62f + .014f*wave,-.097f,-.106f - layer*.066f),
                        new Vector3(x*.84f+loose - .012f*wave-.026f,-.204f,-.111f-layer*.081f),
                        new Vector3(x*.93f-loose*.45f + .015f*wave-.008f,-.328f,-.131f-layer*.074f),
                        new Vector3(x*.88f-loose + .024f*wave+.034f,-.448f,-.136f-layer*.069f),
                        new Vector3(x*.71f+loose*.3f + .021f*wave+.053f,-.535f + .034f*wave,-.161f-layer*.059f),
                        new Vector3(x*.59f+loose - .008f*wave+.033f,-.607f + .067f*wave,-.154f-layer*.071f) },
                        fine ? new[] { .004f,.008f,.007f,.006f,.006f,.005f,.004f,.002f,.00035f } : new[] { .014f,.027f,.029f,.032f,.030f,.029f,.024f,.012f,.00055f },
                        fine ? new[] { .004f,.006f,.005f,.005f,.004f,.004f,.003f,.0016f,.0003f } : new[] { .01f,.022f,.027f,.032f,.037f,.034f,.027f,.014f,.0005f }));
                }
            }
            return result.ToArray();
        }
        static Shape Swept(Vector3[] centers, float[] widths, float[] depths)
        {
            const int slices = HairSides, subdivisions = 6;
            var times = new float[centers.Length];
            for (int i = 0; i < times.Length; i++) times[i] = i;
            int rows = (centers.Length - 1) * subdivisions + 1;
            var refinedCenters = new Vector3[rows]; var refinedWidths = new float[rows]; var refinedDepths = new float[rows];
            for (int i = 0; i < rows; i++)
            {
                refinedCenters[i] = Curve(ref centers[0], centers.Length, i / (rows - 1f));
                refinedWidths[i] = SmoothValue(times, widths, i / (float)subdivisions);
                refinedDepths[i] = SmoothValue(times, depths, i / (float)subdivisions);
            }
            centers = refinedCenters; widths = refinedWidths; depths = refinedDepths;
            // Keep offset rings inside the bend radius so a dense curl cannot fold inside out.
            for (int ring = 1; ring < centers.Length - 1; ring++)
            {
                Vector3 before = centers[ring] - centers[ring - 1], after = centers[ring + 1] - centers[ring];
                float curvature = (after.normalized - before.normalized).magnitude / Mathf.Max(0.0001f, (before.magnitude + after.magnitude) * 0.5f);
                float scale = Mathf.Min(1, 0.43f / Mathf.Max(0.0001f, curvature * Mathf.Max(widths[ring], depths[ring])));
                widths[ring] *= scale; depths[ring] *= scale;
            }
            // Limit sudden changes along tapered locks, leaving broad fabric panels intact.
            float growth = widths[rows-1] < .002f ? .016f/subdivisions : float.PositiveInfinity;
            for (int i=1; i<rows; i++)
            {
                widths[i] = Mathf.Min(widths[i], widths[i-1] + growth);
                depths[i] = Mathf.Min(depths[i], depths[i-1] + growth);
            }
            for (int i=rows-2; i>=0; i--)
            {
                widths[i] = Mathf.Min(widths[i], widths[i+1] + growth);
                depths[i] = Mathf.Min(depths[i], depths[i+1] + growth);
            }
            var p = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 Tangent(int ring) => (centers[Mathf.Min(centers.Length - 1, ring + 1)] - centers[Mathf.Max(0, ring - 1)]).normalized;
            // Transport the ribbon frame along the curve, including where the hair bends through local Z.
            Vector3 across = Vector3.Cross(Tangent(0), Mathf.Abs(Tangent(0).z) > .86f ? Vector3.up : Vector3.forward).normalized;
            for (int ring = 0; ring < centers.Length; ring++)
            {
                Vector3 tangent = Tangent(ring);
                across = (across - tangent * Vector3.Dot(tangent,across)).normalized;
                Vector3 depth = Vector3.Cross(across, tangent).normalized;
                for (int i = 0; i < slices; i++)
                {
                    float a = i * Mathf.PI * 2 / slices;
                    p.Add(centers[ring] + across * (Mathf.Cos(a) * widths[ring]) + depth * (Mathf.Sin(a) * depths[ring]));
                    n.Add((across * (Mathf.Cos(a) / widths[ring]) + depth * (Mathf.Sin(a) / depths[ring])).normalized);
                    uv.Add(new Vector2(i / (float)slices, 1 - ring / (centers.Length - 1f)));
                }
            }
            // Derive the smooth normal from the actual curved surface, including its taper.
            for (int ring = 0; ring < centers.Length; ring++) for (int i = 0; i < slices; i++)
            {
                Vector3 along = p[Mathf.Min(centers.Length - 1, ring + 1) * slices + i] - p[Mathf.Max(0, ring - 1) * slices + i];
                Vector3 around = p[ring * slices + (i + 1) % slices] - p[ring * slices + (i + slices - 1) % slices];
                Vector3 normal = Vector3.Cross(along.normalized, around.normalized).normalized;
                if (Vector3.Dot(normal, n[ring * slices + i]) < 0) normal = -normal;
                n[ring * slices + i] = normal;
            }
            Connect(centers.Length, slices, tri);
            for (int cap = 0; cap < 2; cap++)
            {
                int ring = cap == 0 ? 0 : centers.Length - 1, center = p.Count;
                Vector3 normal = Tangent(ring) * (cap == 0 ? -1 : 1);
                p.Add(centers[ring]); n.Add(normal); uv.Add(new Vector2(0.5f, 1 - cap));
                int rim = p.Count;
                for (int i = 0; i < slices; i++) { p.Add(p[ring * slices + i]); n.Add(normal); uv.Add(new Vector2(i / (float)slices, 1 - cap)); }
                for (int i = 0; i < slices; i++)
                { tri.Add(center); tri.Add(rim + (cap == 0 ? i : (i + 1) % slices)); tri.Add(rim + (cap == 0 ? (i + 1) % slices : i)); }
            }
            return new Shape { points = p.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), indices = tri.ToArray() };
        }
        static void Connect(int rings, int slices, List<int> triangles)
        {
            for (int y = 0; y < rings - 1; y++) for (int i = 0; i < slices; i++)
            {
                int a = y * slices + i, b = (y + 1) * slices + i, c = y * slices + (i + 1) % slices, d = (y + 1) * slices + (i + 1) % slices;
                triangles.Add(a); triangles.Add(b); triangles.Add(c); triangles.Add(c); triangles.Add(b); triangles.Add(d);
            }
        }
        static void Release(UnityEngine.Object obj)
        { if (obj == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(obj); else UnityEngine.Object.DestroyImmediate(obj); }
        public void Dispose() { Release(Root != null ? Root.gameObject : null); Release(mesh); Release(material); }
    }
}
