using System.Collections.Generic;
using UnityEngine;
using Shape = SlashDemo.EvilCultivatorBoss.Shape;
using Particle = SlashDemo.BeastAttackParticles.SkillParticle;

namespace SlashDemo
{
    sealed class FinalBossSkillEffects
    {
        enum Form { Arc, Sweep, Glint, BloodCut, BloodScar, BloodTide, Vortex, FlyingCrescent, Beam, Ring, Seal }
        const int Samples = 40, TraceBudget = 36;
        const float SaberTrailLife = .115f;
        const int SaberTrailSamples = 18;
        static readonly float[] CrackOffsets = { 0, -.53f, .37f, -.79f, .31f, -.38f, 0 };
        static readonly AnimationCurve StrokeWidth = new AnimationCurve(
            new Keyframe(0, .10f), new Keyframe(.24f, .88f), new Keyframe(.65f, 1), new Keyframe(1, .08f));
        static readonly AnimationCurve CrescentWidth = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(.25f, .65f), new Keyframe(.52f, 1),
            new Keyframe(.8f, .48f), new Keyframe(1, 0));
        static readonly AnimationCurve EvenWidth = AnimationCurve.Constant(0, 1, 1);
        static readonly Color CrescentCore = new Color(.73f, .022f, .045f);
        static readonly Color CrescentGlow = new Color(.60f, .008f, .024f);
        static readonly Color BloodCutCore = new Color(.93f, .035f, .075f);
        static readonly Color BloodCutGlow = new Color(.78f, .012f, .050f);
        static readonly Color BloodTideCore = new Color(.74f, .037f, .068f);
        static readonly Color BloodTideGlow = new Color(.47f, .014f, .045f);
        static readonly Color BloodScarCore = new Color(.43f, .014f, .042f);
        static readonly int EdgeHighlight = Shader.PropertyToID("_EdgeHighlight");
        static readonly int SoftEdge = Shader.PropertyToID("_SoftEdge");
        const float CrescentStart = .32f;

        sealed class Trace
        {
            public readonly Vector3[] Points = new Vector3[Samples];
            public LineRenderer Core, Halo;
            public Form Form;
            public Vector2 Origin, Direction;
            public Vector3 LaunchOffset;
            public float Size, Detail, Height, Width, Age, Duration;
            public bool Active;

            public void UploadPoints()
            {
                Core.SetPositions(Points);
                Halo.SetPositions(Points);
            }

            public void Hide()
            {
                Active = false;
                if (Core != null) Core.enabled = false;
                if (Halo != null) Halo.enabled = false;
            }
        }

        readonly bool bell;
        readonly Color coreColor, glowColor;
        readonly ObliqueView view;
        readonly BeastAttackParticles particles;
        readonly Transform root;
        readonly Material material;
        readonly MaterialPropertyBlock traceProperties = new MaterialPropertyBlock();
        readonly List<Trace> traces = new List<Trace>(TraceBudget);
        readonly Trace charge;
        readonly Trace saberTrail;
        readonly BloodSaberModel saber;
        readonly Mesh sweptBlade;
        readonly MeshRenderer sweptRenderer;
        const int BladeColumns = 4;
        readonly Vector3[] bladeVertices;
        readonly Color[] bladeColors;
        readonly SpriteRenderer bloodTideMist, bloodDaggerMist;
        readonly Transform bloodDagger;
        readonly Mesh bloodDaggerMesh;
        readonly Material bloodTideMistMaterial, bloodDaggerMistMaterial;
        readonly List<(Vector3 point, Vector3 inner, Vector3 mid, Vector3 outer, float time)> saberTrailPoints = new(SaberTrailSamples);
        float saberTrailTime;
        readonly Trace daggerWake;
        Vector3 daggerBend, daggerTail;
        bool chargingBloodDagger;
        Vector3 daggerReleaseHand, daggerLaunchOffset;
        float daggerFlightHeight;

        public FinalBossSkillEffects(SlashArena arena, Transform owner, bool bell, BloodSaberModel saber)
        {
            view = arena.View;
            this.saber = saber;
            this.bell = bell;
            coreColor = bell ? new Color(.64f, 1, .90f) : new Color(1, .52f, .43f);
            glowColor = bell ? new Color(.18f, .95f, .67f) : new Color(1, .07f, .11f);
            // Blood Saber uses continuous strokes and fog. Keep loose particles exclusive to the bell.
            if (bell) particles = BeastAttackParticles.For(arena, owner);
            root = new GameObject("Final boss skill effects").transform;
            root.SetParent(owner.parent, false);
            material = new Material(Resources.Load<Shader>("SlashDemo/BladeTrailAdditive")) { hideFlags = HideFlags.DontSave };
            charge = CreateTrace();
            charge.Core.positionCount = charge.Halo.positionCount = bell ? 20 : saber != null ? 12 : 3;
            charge.Core.widthCurve = charge.Halo.widthCurve = StrokeWidth;
            charge.Core.sortingOrder = 15003;
            charge.Halo.sortingOrder = 15002;
            if (!bell)
            {
                saberTrail = CreateTrace();
                saberTrail.Core.name = "Saber swing trail";
                saberTrail.Core.sortingOrder = 15002;
                saberTrail.Halo.sortingOrder = 15001;
                saberTrail.Core.widthCurve = saberTrail.Halo.widthCurve = StrokeWidth;
                if (saber != null)
                {
                    traceProperties.SetFloat(SoftEdge, 1);
                    charge.Halo.SetPropertyBlock(traceProperties);
                    saberTrail.Halo.SetPropertyBlock(traceProperties);
                    var surface = new GameObject("Blood saber afterimage");
                    surface.transform.SetParent(root, false);
                    sweptBlade = new Mesh { name = "Blood saber sweep", hideFlags = HideFlags.DontSave };
                    sweptBlade.MarkDynamic();
                    bladeVertices = new Vector3[BladeColumns * SaberTrailSamples];
                    bladeColors = new Color[bladeVertices.Length];
                    sweptBlade.vertices = bladeVertices;
                    sweptBlade.colors = bladeColors;
                    var indices = new int[(SaberTrailSamples - 1) * (BladeColumns - 1) * 6];
                    int n = 0;
                    for (int row = 1; row < SaberTrailSamples; row++)
                    for (int column = 1; column < BladeColumns; column++)
                    {
                        int i = row * BladeColumns + column;
                        indices[n++] = i - BladeColumns - 1; indices[n++] = i - 1; indices[n++] = i;
                        indices[n++] = i - BladeColumns - 1; indices[n++] = i; indices[n++] = i - BladeColumns;
                    }
                    sweptBlade.triangles = indices;
                    surface.AddComponent<MeshFilter>().sharedMesh = sweptBlade;
                    sweptRenderer = surface.AddComponent<MeshRenderer>();
                    sweptRenderer.sharedMaterial = material;
                    sweptRenderer.sortingOrder = 15000;
                    sweptRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    sweptRenderer.receiveShadows = sweptRenderer.enabled = false;
                }
                var mistShader = Resources.Load<Shader>("SlashDemo/BloodTideMist");
                bloodTideMistMaterial = new Material(mistShader) { hideFlags = HideFlags.DontSave };
                bloodTideMist = DemoArt.Shape("Blood tide mist", root, "Square", Vector2.zero, Vector2.one, Color.white, -65);
                bloodTideMist.sharedMaterial = bloodTideMistMaterial;
                bloodTideMist.enabled = false;

                bloodDagger = new GameObject("Homing blood dagger").transform;
                bloodDagger.SetParent(root, false);
                bloodDaggerMesh = CreateBloodDaggerMesh();
                bloodDagger.gameObject.AddComponent<MeshFilter>().sharedMesh = bloodDaggerMesh;
                var daggerRenderer = bloodDagger.gameObject.AddComponent<MeshRenderer>();
                daggerRenderer.sharedMaterial = DemoArt.LineMaterial;
                daggerRenderer.sortingOrder = 15003;
                bloodDagger.gameObject.SetActive(false);

                daggerWake = CreateTrace();
                daggerWake.Core.name = "Blood dagger trail";
                daggerWake.Core.positionCount = daggerWake.Halo.positionCount = 12;
                daggerWake.Core.sortingOrder = 15002;
                daggerWake.Halo.sortingOrder = 15001;
                daggerWake.Core.widthCurve = daggerWake.Halo.widthCurve = CrescentWidth;
                traceProperties.SetFloat(SoftEdge, 1);
                daggerWake.Halo.SetPropertyBlock(traceProperties);

                bloodDaggerMistMaterial = new Material(mistShader) { hideFlags = HideFlags.DontSave };
                bloodDaggerMist = DemoArt.Shape("Blood dagger mist", root, "Square", Vector2.zero, Vector2.one, Color.white, -64);
                bloodDaggerMist.sharedMaterial = bloodDaggerMistMaterial;
                bloodDaggerMist.enabled = false;

                // The tide uses six crests and five fissures. Allocate them on entry, not at impact.
                for (int i = 0; i < 11; i++) traces.Add(CreateTrace());
            }
        }

        static Mesh CreateBloodDaggerMesh()
        {
            var points = new[]
            {
                new Vector3(-.57f, 0), new Vector3(-.48f, .085f), new Vector3(-.48f, -.085f),
                new Vector3(-.49f, .052f), new Vector3(-.49f, -.052f),
                new Vector3(-.14f, .052f), new Vector3(-.14f, -.052f),
                new Vector3(-.19f, .19f), new Vector3(-.19f, -.19f), new Vector3(-.035f, 0),
                new Vector3(-.055f, .135f), new Vector3(-.055f, -.135f), new Vector3(-.025f, 0),
                new Vector3(.22f, .09f), new Vector3(.22f, -.09f), new Vector3(.66f, 0)
            };
            var colors = new[]
            {
                new Color(.43f, .14f, .13f), new Color(.71f, .30f, .22f), new Color(.24f, .06f, .09f),
                new Color(.27f, .11f, .13f), new Color(.085f, .032f, .052f),
                new Color(.34f, .13f, .14f), new Color(.095f, .034f, .06f),
                new Color(.64f, .19f, .15f), new Color(.51f, .10f, .14f), new Color(.33f, .07f, .105f),
                new Color(.86f, .21f, .25f), new Color(.77f, .11f, .16f), new Color(.37f, .028f, .080f),
                new Color(.89f, .16f, .21f), new Color(.75f, .075f, .12f), new Color(.94f, .31f, .30f)
            };
            return new Mesh
            {
                name = "Blood dagger blade and hilt", hideFlags = HideFlags.DontSave,
                vertices = points, colors = colors,
                triangles = new[] { 0, 1, 2, 3, 5, 4, 4, 5, 6, 7, 9, 8,
                    10, 12, 11, 10, 13, 12, 12, 13, 15, 12, 14, 11, 12, 15, 14 }
            };
        }

        Trace CreateTrace()
        {
            var trace = new Trace();
            trace.Core = DemoArt.Line("Skill core", root, trace.Points, coreColor, .05f, -72);
            trace.Halo = DemoArt.Line("Skill glow", root, trace.Points, glowColor, .12f, -73);
            trace.Core.useWorldSpace = trace.Halo.useWorldSpace = true;
            trace.Core.sharedMaterial = trace.Halo.sharedMaterial = material;
            trace.Hide();
            return trace;
        }

        public void Charge(Vector3 grip, Vector3 tip, float progress)
        {
            float energy = Mathf.SmoothStep(0, 1, progress);
            int count = charge.Core.positionCount;
            for (int i = 0; i < count; i++)
            {
                float u = i / (count - 1f);
                Vector3 point;
                if (bell)
                {
                    Vector2 orbit = DemoArt.Direction(progress * 450 + u * 275);
                    float radius = Mathf.Lerp(.27f, .16f, energy);
                    point = tip + Vector3.right * (orbit.x * radius)
                        + view.Up * ((orbit.y * .53f + (u - .5f) * .5f) * radius);
                }
                else if (saber != null)
                {
                    point = saber.EdgePoint(Mathf.Lerp(.05f, Mathf.Lerp(.38f, 1, energy), u));
                }
                else
                {
                    // Light gathers along the blade from the guard to the tip.
                    point = Vector3.Lerp(grip, tip, Mathf.Lerp(.24f, .46f, energy) + u * Mathf.Lerp(.42f, .54f, energy));
                }
                charge.Points[i] = point;
            }
            charge.UploadPoints();
            if (saber != null)
            {
                Style(charge, Mathf.Lerp(.012f, .031f, energy), Mathf.Lerp(.19f, .78f, energy));
                return;
            }
            Style(charge, bell ? Mathf.Lerp(.026f, .054f, energy) : .020f,
                bell ? Mathf.Lerp(.21f, .79f, energy) : Mathf.Lerp(.16f, .37f, energy));
        }

        public void EndCharge()
        {
            charge.Hide();
            if (!chargingBloodDagger) return;
            chargingBloodDagger = false;
            bloodDagger.gameObject.SetActive(false);
        }

        public void ChargeBloodDagger(Vector3 hand, Vector2 direction, float radius, float progress)
        {
            chargingBloodDagger = true;
            daggerReleaseHand = hand;
            float energy = Mathf.SmoothStep(0, 1, progress);
            float size = radius * Mathf.Lerp(.28f, 1, energy);
            Quaternion rotation = DaggerRotation(direction) * Quaternion.Euler(0, 0, (1 - energy) * 32);
            PlaceBloodDagger(hand + rotation * Vector3.right * (.8f * size), size, rotation);
        }

        public void ShowBloodDagger(Vector2 position, Vector2 direction, float radius, float age, float dt)
        {
            if (age == 0)
            {
                daggerFlightHeight = Vector3.Dot(daggerReleaseHand - (Vector3)position, view.Up) + .04f;
                daggerLaunchOffset = bloodDagger.position - view.LiftPoint(position, daggerFlightHeight);
            }
            float height = daggerFlightHeight + Mathf.Sin(age * 6) * .065f;
            Vector3 point = view.LiftPoint(position, height);
            float release = Mathf.SmoothStep(0, 1, age / .25f);
            PlaceBloodDagger(point + daggerLaunchOffset * (1 - release), radius, DaggerRotation(direction));
            // Two damped points keep the wake curved as the projectile changes direction.
            Vector3 anchor = bloodDagger.position - bloodDagger.right * (.88f * radius);
            if (age == 0)
            {
                daggerTail = daggerBend = anchor;
                daggerWake.Hide();
                return;
            }
            daggerBend = Vector3.Lerp(daggerBend, anchor, 1 - Mathf.Exp(-9 * dt));
            daggerTail = Vector3.Lerp(daggerTail, daggerBend, 1 - Mathf.Exp(-5 * dt));
            int count = daggerWake.Core.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                daggerWake.Points[i] = Vector3.Lerp(Vector3.Lerp(daggerTail, daggerBend, t),
                    Vector3.Lerp(daggerBend, anchor, t), t);
            }
            daggerWake.UploadPoints();
            Style(daggerWake, .075f, .76f * Mathf.Clamp01(Vector3.Distance(daggerTail, anchor) / .46f));
        }

        Quaternion DaggerRotation(Vector2 direction)
        {
            Vector2 facing = ObliqueProjection.ProjectGround(direction, view.elevation);
            return view.Rotation * Quaternion.Euler(0, 0, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
        }

        void PlaceBloodDagger(Vector3 position, float radius, Quaternion rotation)
        {
            bloodDagger.SetPositionAndRotation(position, rotation);
            bloodDagger.localScale = new Vector3(2 * radius, 2 * radius, 1);
            bloodDagger.gameObject.SetActive(true);
        }

        public void BurstBloodDagger(Vector2 center, float blastRadius, float mistRadius)
        {
            bloodDagger.gameObject.SetActive(false);
            daggerWake.Hide();
            Add(Form.BloodTide, center, Vector2.right, blastRadius, 192, .13f, .09f, .32f);
            Add(Form.BloodTide, center, Vector2.left, blastRadius, 192, .10f, .07f, .36f);
            bloodDaggerMist.transform.position = new Vector3(center.x, center.y, -.035f);
            bloodDaggerMist.transform.localScale = new Vector3(mistRadius * 2, mistRadius * 2, 1);
            UpdateBloodDaggerMist(0, 1);
        }

        public void UpdateBloodDaggerMist(float age, float fade)
        {
            bloodDaggerMist.enabled = fade > 0;
            bloodDaggerMistMaterial.SetFloat("_Age", age);
            bloodDaggerMistMaterial.SetFloat("_Fade", fade);
        }

        public void BloodFrenzy(Vector2 origin)
        {
            // Wind the seal up the body toward the raised blade.
            Vector3 peak = saber?.Tip ?? view.LiftPoint(origin, 2.6f);
            for (int i = 0; i < 2; i++)
                Add(Form.Vortex, origin, i == 0 ? Vector2.right : Vector2.left,
                    1.08f, 320, .135f, 2.1f, .54f, launchOffset: peak - (Vector3)origin);
        }

        public void BloodMist(Vector2 origin, Vector2 drift, bool arriving = false)
        {
            // The outgoing spirals close around the body. The arriving ones unfurl in reverse.
            for (int i = 0; i < 2; i++)
                Add(Form.Vortex, origin, i == 0 ? drift : -drift, .88f,
                    arriving ? -245 : 245, .24f, 1.85f, arriving ? .32f : .42f);
        }

        public void TrackSaberTip(Vector3 tip)
        {
            if (saberTrail == null) return;
            int count = saberTrailPoints.Count;
            if (count != 0 && (tip - saberTrailPoints[count - 1].point).sqrMagnitude < .0004f) return;
            if (count == SaberTrailSamples) saberTrailPoints.RemoveAt(0);
            saberTrailPoints.Add((tip, saber?.EdgePoint(.16f) ?? default, saber?.EdgePoint(.65f) ?? default,
                saber?.EdgePoint(.91f) ?? default, saberTrailTime));
        }

        // Submit once, after the pose and all samples for this tick are final.
        public void DrawSaberTrail()
        {
            int count = saberTrailPoints.Count;
            if (count < 2)
            {
                if (saberTrail == null || !saberTrail.Core.enabled) return;
                saberTrail.Hide();
                if (sweptRenderer != null) sweptRenderer.enabled = false;
                return;
            }
            saberTrail.Core.positionCount = saberTrail.Halo.positionCount = count;
            for (int i = 0; i < count; i++) saberTrail.Points[i] = saberTrailPoints[i].point;
            saberTrail.UploadPoints();
            float age = saberTrailTime - saberTrailPoints[count - 1].time;
            float fade = 1 - Mathf.Clamp01(age / SaberTrailLife);
            if (saber == null) { Style(saberTrail, .026f, .58f * fade); return; }
            float span = Vector3.Distance(saberTrailPoints[0].point, saberTrailPoints[count - 1].point);
            float strength = Mathf.SmoothStep(0, 1, span / .75f);
            Style(saberTrail, Mathf.Lerp(.016f, .048f, strength), .81f * fade * strength);
            // Reuse one strip. Age controls the tail, distance from the hilt controls its brightness.
            Matrix4x4 local = root.worldToLocalMatrix;
            for (int i = 0; i < count; i++)
            {
                var sample = saberTrailPoints[i];
                int j = i * BladeColumns;
                float a = (1 - (saberTrailTime - sample.time) / SaberTrailLife) * strength;
                if (i == 0) a = 0;
                bladeVertices[j] = local.MultiplyPoint3x4(sample.inner);
                bladeVertices[j+1] = local.MultiplyPoint3x4(sample.mid);
                bladeVertices[j+2] = local.MultiplyPoint3x4(sample.outer);
                bladeVertices[j+3] = local.MultiplyPoint3x4(sample.point);
                bladeColors[j] = Color.clear;
                bladeColors[j+1] = new Color(.62f,.008f,.032f,.14f*a);
                bladeColors[j+2] = new Color(.92f,.015f,.048f,.35f*a);
                bladeColors[j+3] = new Color(1,.14f,.09f,.44f*a);
            }
            // Collapse unused rows onto the last live sample without rebuilding the index buffer.
            for (int j = count * BladeColumns; j < bladeVertices.Length; j++)
                bladeVertices[j] = bladeVertices[j - BladeColumns];
            sweptBlade.vertices = bladeVertices;
            sweptBlade.colors = bladeColors;
            sweptBlade.RecalculateBounds();
            sweptRenderer.enabled = true;
        }

        public void Impact(Shape shape, Vector2 origin, Vector2 direction, float size, float detail, bool seal, float power)
        {
            if (!bell)
            {
                Vector3 start = (saber?.Tip ?? view.LiftPoint(origin + direction * size * .74f, .72f)) - (Vector3)origin;
                Add(Form.Sweep, origin, direction, size, detail, .17f, .56f, .34f, launchOffset: start, outlined: true);
                Add(Form.Sweep, origin, direction, size * .92f, detail * .91f, .048f, .48f, .32f, .025f, start);
                return;
            }
            switch (shape)
            {
                case Shape.Arc:
                    Add(Form.Arc, origin, direction, size, detail, .17f, .60f, .34f);
                    Add(Form.Arc, origin, direction, size * .88f, detail * .86f, .09f, .91f, .26f);
                    break;
                case Shape.Lane:
                    Add(Form.Beam, origin, direction, size, detail, .17f, .22f, .42f);
                    Add(Form.Beam, origin, direction, size * .94f, detail, .07f, .07f, .34f, .035f);
                    break;
                case Shape.Circle:
                case Shape.Ring:
                    float inner = shape == Shape.Ring ? detail : 0;
                    Add(Form.Ring, origin, direction, size, Mathf.Max(inner, size * .2f), .13f, .06f, .49f);
                    Add(Form.Ring, origin, direction, Mathf.Lerp(inner, size, .83f),
                        Mathf.Max(inner, size * .11f), .074f, .14f, .50f, .07f);
                    if (seal)
                        Add(Form.Seal, origin, direction, size * .76f, 0, .061f, .13f, .60f);
                    break;
            }
            ScatterBellParticles(shape, origin, direction, size, detail, seal, power);
        }

        public void BloodCut(Vector2 origin, Vector2 direction, float length, float halfWidth)
        {
            // The descending edge travels down the center of the same lane the player saw.
            Vector3 launch = saber?.Tip ?? view.LiftPoint(origin, .74f);
            Add(Form.BloodCut, origin, direction, length, halfWidth, halfWidth * .42f, .74f, .28f,
                launchOffset: launch - (Vector3)origin, outlined: true);
            Add(Form.BloodScar, origin, direction, length, halfWidth * .23f, halfWidth * .15f, .035f, .53f);
            // A single crossed highlight stays on the blade, above the ground.
            Add(Form.Glint, origin, new Vector2(.91f, .41f), .33f, 0, .036f, .74f, .115f,
                launchOffset: launch - (Vector3)origin);
            Add(Form.Glint, origin, new Vector2(-.41f, .91f), .19f, 0, .028f, .74f, .10f,
                launchOffset: launch - (Vector3)origin);
        }

        public void FlyingCrescent(Vector3 launch, Vector2 origin, Vector2 direction, float length, float halfWidth)
        {
            float span = halfWidth * 1.88f;
            float height = span + .14f;
            Vector3 offset = launch - view.LiftPoint(origin + direction * CrescentStart, height);
            Add(Form.FlyingCrescent, origin, direction, length, span, .205f, height, .38f,
                launchOffset: offset, outlined: true);
            Add(Form.FlyingCrescent, origin, direction, length, span * .87f, .047f, height,
                .405f, delay: .018f, launchOffset: offset);
        }

        public void BloodTide(Vector2 origin, float radius)
        {
            // Begin the wave at the planted tip and finish on the telegraphed circle.
            Vector2 contact = saber != null ? (Vector2)saber.Tip : origin;
            Vector3 offset = contact - origin;
            for (int i = 0; i < 3; i++)
            {
                Vector2 ray = DemoArt.Direction(19 + 120 * i);
                Add(Form.BloodTide, origin, ray, radius, 134, .265f, .14f, .48f, launchOffset: offset);
                Add(Form.BloodTide, origin, ray, radius * .90f, 112, .055f, .08f, .51f, .026f, offset);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector2 end = origin + DemoArt.Direction(72 * i + 31) * (radius * (.71f + .085f * (i % 3)));
                Vector2 delta = end - contact;
                Add(Form.BloodScar, contact, delta.normalized, delta.magnitude, radius * .036f,
                    i % 2 == 0 ? .068f : .045f, .035f, .47f, .014f * (i % 3));
            }
        }

        public void ShowBloodTideMist(Vector2 center, float radius)
        {
            bloodTideMist.transform.position = new Vector3(center.x, center.y, -.035f);
            bloodTideMist.transform.localScale = new Vector3(radius * 2, radius * 2, 1);
            bloodTideMist.enabled = true;
            UpdateBloodTideMist(0, 1);
        }

        public void UpdateBloodTideMist(float age, float fade)
        {
            bloodTideMist.enabled = fade > 0;
            bloodTideMistMaterial.SetFloat("_Age", age);
            bloodTideMistMaterial.SetFloat("_Fade", fade);
        }

        void ScatterBellParticles(Shape shape, Vector2 origin, Vector2 aim, float size, float detail, bool seal, float power)
        {
            int count = seal ? 9 : 13;
            float heading = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float t = (i + .5f) / count;
                float angle = heading + (t - .5f) * (shape == Shape.Arc ? detail : 360);
                Vector2 outward = DemoArt.Direction(angle);
                float inner = shape == Shape.Ring ? detail : size * .34f;
                Vector2 spot = shape == Shape.Lane
                    ? origin + aim * (size * t) + Vector2.Perpendicular(aim) * (Mathf.Sin(i * 2.4f) * detail * .6f)
                    : origin + outward * Mathf.Lerp(inner, size, i % 2 == 0 ? .68f : .92f);
                Vector2 drift = shape == Shape.Lane ? aim : shape == Shape.Arc ? Vector2.Perpendicular(outward) : outward;
                Particle kind = seal && i % 3 == 0 ? Particle.Paper
                    : i % 2 == 0 ? Particle.Star : Particle.Spark;
                bool airborne = shape == Shape.Arc || shape == Shape.Lane;
                particles.SkillMote(spot, airborne ? .44f : .10f, drift * (.35f + .65f * t) * power,
                    .72f, kind, i % 3 == 0 ? coreColor : glowColor,
                    .053f + .038f * t, .50f);
            }
        }

        void Add(Form form, Vector2 origin, Vector2 direction, float size, float detail,
            float width, float height, float duration, float delay = 0, Vector3 launchOffset = default, bool outlined = false)
        {
            var trace = traces.Find(item => !item.Active);
            if (trace == null)
            {
                if (traces.Count >= TraceBudget) return;
                trace = CreateTrace();
                traces.Add(trace);
            }
            trace.Form = form;
            trace.Origin = origin;
            trace.Direction = direction;
            trace.LaunchOffset = launchOffset;
            trace.Size = size;
            trace.Detail = detail;
            trace.Width = width;
            trace.Height = height;
            trace.Age = -delay;
            trace.Duration = duration;
            trace.Active = true;
            bool loop = form is Form.Ring or Form.Seal;
            int count = form switch
            {
                Form.Seal => 8,
                Form.BloodScar => CrackOffsets.Length,
                Form.Beam or Form.Glint => 3,
                _ => Samples
            };
            trace.Core.loop = trace.Halo.loop = loop;
            trace.Core.positionCount = trace.Halo.positionCount = count;
            trace.Core.widthCurve = trace.Halo.widthCurve = form is Form.FlyingCrescent or Form.BloodTide or Form.Sweep or Form.Vortex or Form.Glint ? CrescentWidth
                : loop ? EvenWidth : StrokeWidth;
            traceProperties.SetFloat(EdgeHighlight, outlined ? 1 : 0);
            traceProperties.SetFloat(SoftEdge, form is Form.BloodTide or Form.Vortex ? 1 : 0);
            trace.Core.SetPropertyBlock(traceProperties);
            traceProperties.SetFloat(EdgeHighlight, 0);
            if (!bell) traceProperties.SetFloat(SoftEdge, 1);
            trace.Halo.SetPropertyBlock(traceProperties);
            trace.Core.sortingOrder = height > .18f ? 15002 : -72;
            trace.Halo.sortingOrder = trace.Core.sortingOrder - 1;
            if (delay == 0) Draw(trace);
        }

        public void Advance(float dt)
        {
            if (saberTrailPoints.Count != 0)
            {
                saberTrailTime += dt;
                while (saberTrailPoints.Count != 0 && saberTrailTime - saberTrailPoints[0].time >= SaberTrailLife)
                    saberTrailPoints.RemoveAt(0);
            }
            foreach (var trace in traces)
            {
                if (!trace.Active) continue;
                trace.Age += dt;
                if (trace.Age >= trace.Duration) trace.Hide();
                else if (trace.Age >= 0) Draw(trace);
            }
        }

        void Draw(Trace trace)
        {
            float t = trace.Age / trace.Duration;
            if (trace.Form == Form.FlyingCrescent)
            {
                DrawFlyingCrescent(trace, t);
                return;
            }
            float travel = 1 - (1 - t) * (1 - t);
            Vector3 cutStart = trace.LaunchOffset;
            if (trace.Form == Form.BloodCut && saber != null)
            {
                // Follow the blade only during the impact, then leave the streak in the lane.
                float detach = Mathf.SmoothStep(0, 1, t / .42f);
                cutStart = Vector3.Lerp(saber.Tip - (Vector3)trace.Origin,
                    (Vector3)(Vector2)trace.LaunchOffset + view.Up * .06f, detach);
            }
            float heading = Mathf.Atan2(trace.Direction.y, trace.Direction.x) * Mathf.Rad2Deg;
            Vector2 side = Vector2.Perpendicular(trace.Direction);
            Vector3 sweep = trace.Form == Form.Sweep
                ? Vector3.Lerp(trace.LaunchOffset, (Vector3)(trace.Direction * trace.Size) +
                    ObliqueProjection.GroundNormal * trace.Height, Mathf.Clamp01(travel * 1.35f)) : default;
            bool risingSeal = trace.Form == Form.Vortex && trace.LaunchOffset != Vector3.zero;
            Vector3 peak = risingSeal ? trace.LaunchOffset : ObliqueProjection.GroundNormal * trace.Height;
            int count = trace.Core.positionCount;
            float segments = trace.Core.loop ? count : count - 1;
            for (int i = 0; i < count; i++)
            {
                float u = i / segments;
                float height = trace.Height;
                Vector2 offset;
                switch (trace.Form)
                {
                    case Form.Arc:
                        offset = DemoArt.Direction(heading + (u - .5f) * trace.Detail)
                            * (trace.Size * Mathf.Lerp(.77f, 1, travel));
                        break;
                    case Form.Glint:
                        Vector3 ray = Vector3.right * trace.Direction.x + view.Up * trace.Direction.y;
                        trace.Points[i] = (saber?.Tip ?? (Vector3)trace.Origin + trace.LaunchOffset)
                            + ray * ((2 * u - 1) * trace.Size * (1 - t));
                        continue;
                    case Form.Sweep:
                        // Peel a tapered crescent off the blade in the same direction as the swing.
                        Vector2 turn = DemoArt.Direction((u - .5f) * trace.Detail * Mathf.Lerp(.55f, 1, travel));
                        Vector2 arc = new Vector2(sweep.x * turn.x - sweep.y * turn.y, sweep.x * turn.y + sweep.y * turn.x);
                        trace.Points[i] = (Vector3)trace.Origin + (Vector3)arc + Vector3.forward * sweep.z
                            + view.Up * ((u - .5f) * .24f * (1 - t));
                        continue;
                    case Form.Vortex:
                        float phase = trace.Detail < 0 ? 1 - t : t;
                        float ascent = risingSeal ? Mathf.Lerp(.42f * u, .82f + .18f * u, travel) : u;
                        float coil = trace.Size * (risingSeal ? 1 - ascent : 1 - .81f * phase);
                        Vector2 spiral = DemoArt.Direction(heading + trace.Detail * (u + .74f * t));
                        trace.Points[i] = (Vector3)trace.Origin + (Vector3)(spiral * coil) + peak * ascent;
                        continue;
                    case Form.BloodCut:
                        Vector2 end = trace.Origin + trace.Direction * (trace.Size * Mathf.Lerp(.76f, 1, Mathf.Clamp01(travel * 1.9f)));
                        trace.Points[i] = Vector3.Lerp((Vector3)trace.Origin + cutStart, view.LiftPoint(end, .06f), u)
                            + view.Up * (trace.Detail * .42f * (1 - travel) * 4 * u * (1 - u));
                        continue;
                    case Form.Beam:
                        offset = trace.Direction * (trace.Size * Mathf.Lerp(u, .5f, .17f * (1 - travel)));
                        break;
                    case Form.BloodTide:
                        float crest = Mathf.Sin(u * Mathf.PI);
                        float expansion = Mathf.Clamp01(travel * 1.34f);
                        float radius = trace.Size * Mathf.Lerp(.08f, 1, expansion);
                        float angle = heading + (u - .5f) * trace.Detail + travel * 19;
                        offset = (Vector2)trace.LaunchOffset * (1 - expansion)
                            + DemoArt.Direction(angle) * (radius * (.85f + .15f * crest));
                        height *= crest * (1 - .58f * t);
                        break;
                    case Form.BloodScar:
                        offset = trace.Direction * (u * trace.Size * Mathf.Lerp(.66f, 1, travel))
                            + side * (trace.Detail * CrackOffsets[i]);
                        break;
                    case Form.Seal:
                        offset = DemoArt.Direction(heading + i * 45) * (trace.Size * (i % 2 == 0 ? 1 : .57f));
                        break;
                    default:
                        offset = DemoArt.Direction(u * 360) * Mathf.Lerp(trace.Detail, trace.Size, travel);
                        break;
                }
                trace.Points[i] = view.LiftPoint(trace.Origin + offset, height);
            }
            trace.UploadPoints();
            float opacity = Mathf.Pow(1 - t, 1.25f);
            if (trace.Form == Form.BloodTide) opacity *= Mathf.Lerp(.57f, .90f, Mathf.Clamp01(t * 7));
            if (trace.Form == Form.Vortex) opacity = Mathf.Sin(Mathf.PI * t) * (risingSeal ? .86f : .56f);
            Style(trace, trace.Width * Mathf.Lerp(1, .46f, t), opacity);
        }

        void DrawFlyingCrescent(Trace trace, float t)
        {
            float spread = Mathf.SmoothStep(0, 1, t / .32f);
            float span = trace.Detail * Mathf.Lerp(.20f, 1, spread);
            Vector3 start = view.LiftPoint(trace.Origin + trace.Direction * CrescentStart, trace.Height) + trace.LaunchOffset;
            Vector3 end = view.LiftPoint(trace.Origin + trace.Direction * trace.Size, trace.Height);
            Vector3 center = Vector3.Lerp(start, end, t * (2 - t));
            float facing = trace.Direction.x < -.12f ? -1 : 1;
            // Keep the crescent upright and readable when its lane points straight at the camera.
            for (int i = 0; i < Samples; i++)
            {
                float vertical = i * 2f / (Samples - 1) - 1;
                float curve = vertical * (.13f - vertical * .64f);
                Vector3 point = center + view.Up * (vertical * span) + Vector3.right * (curve * facing * span);
                trace.Points[i] = point;
            }
            trace.UploadPoints();
            float opacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.39f, 1, t));
            Style(trace, trace.Width * Mathf.Lerp(.42f, 1, spread), opacity * Mathf.Lerp(.28f, 1, spread));
        }

        void Style(Trace trace, float width, float opacity)
        {
            Color core = trace.Form switch
            {
                Form.Glint => new Color(1, .74f, .44f),
                Form.Vortex => BloodTideCore,
                Form.FlyingCrescent or Form.Sweep => trace.Width < .08f ? coreColor : CrescentCore,
                Form.BloodCut => BloodCutCore,
                Form.BloodTide => BloodTideCore,
                Form.BloodScar => BloodScarCore,
                _ => coreColor
            };
            Color glow = trace.Form switch
            {
                Form.Vortex => BloodTideGlow,
                Form.FlyingCrescent or Form.Sweep => CrescentGlow,
                Form.BloodCut => BloodCutGlow,
                Form.BloodTide => BloodTideGlow,
                Form.BloodScar => BloodScarCore,
                _ => glowColor
            };
            core.a = opacity * .74f;
            glow.a = opacity * .20f;
            trace.Core.startColor = trace.Core.endColor = core;
            trace.Halo.startColor = trace.Halo.endColor = glow;
            trace.Core.widthMultiplier = width;
            trace.Halo.widthMultiplier = width * 3;
            trace.Core.enabled = trace.Halo.enabled = true;
        }

        public void Clear()
        {
            EndCharge();
            saberTrail?.Hide();
            if (sweptRenderer != null) sweptRenderer.enabled = false;
            if (bloodTideMist != null) bloodTideMist.enabled = false;
            if (bloodDagger != null) bloodDagger.gameObject.SetActive(false);
            daggerWake?.Hide();
            if (bloodDaggerMist != null) bloodDaggerMist.enabled = false;
            saberTrailPoints.Clear();
            foreach (var trace in traces) trace.Hide();
            if (particles != null) particles.Clear();
        }

        public void Dispose()
        {
            if (root != null) Object.Destroy(root.gameObject);
            Object.Destroy(material);
            if (sweptBlade != null) Object.Destroy(sweptBlade);
            if (bloodTideMistMaterial != null) Object.Destroy(bloodTideMistMaterial);
            if (bloodDaggerMesh != null) Object.Destroy(bloodDaggerMesh);
            if (bloodDaggerMistMaterial != null) Object.Destroy(bloodDaggerMistMaterial);
        }
    }
}
