using UnityEngine;

namespace SlashDemo
{
    [DefaultExecutionOrder(75)]
    [DisallowMultipleComponent]
    public sealed class FoxAnimation : MonoBehaviour
    {
        const int Grid = 64;
        const int Row = Grid + 1;
        const float CycleDistance = .94f;
        const float Stance = .58f;
        const float Tau = 2 * Mathf.PI;
        const float SkillTailWeight = .72f;
        const float TurnTravel = .16f;
        const float MinHorizontalSpeed = .30f;

        SpriteRenderer source;
        SlashEnemy enemy;
        SlashArena arena;
        ObliqueActor actor;
        Mesh mesh;
        MeshRenderer skin;
        Material material;
        MaterialPropertyBlock properties;
        Vector3[] rest, posed;
        Vector4[] pawWeights;
        Vector2[] lowerLegWeights;
        Vector3[] tailWeights;
        Leg farHind, nearFore;
        Vector2 nearHindRoot, nearHindPaw, farForeRoot, farForePaw;
        Vector2 lowTailRoot, middleTailRoot, highTailRoot;
        Vector2 previous, direction = Vector2.right, skillAim, torsoCenter;
        int hindContact, nearForeContact, farForeContact;
        float phase, blend, speed, skillBlend, reverseTravel;
        FoxSkillPose skillPose;
        bool playingSkill;
        float elapsed;
        public FoxModel Model { get; private set; }

        float Facing => source.flipX ? -1 : 1;

        internal void Initialize(SpriteRenderer original, SlashEnemy owner, SlashArena world)
        {
            source = original;
            enemy = owner;
            arena = world;
            actor = GetComponent<ObliqueActor>();
            try
            {
                Model = new FoxModel(transform, world.View, source.sprite.texture);
                if (world.Player != null) Face(world.Player.transform.position - transform.position);
                return;
            }
            catch (System.InvalidOperationException error)
            {
                Debug.LogWarning(error.Message + ". Using painted fox animation.");
            }

            var art = new GameObject("Fox gait mesh");
            art.transform.SetParent(source.transform, false);
            mesh = new Mesh { name = "Three-tailed fox gait", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            art.AddComponent<MeshFilter>().sharedMesh = mesh;
            skin = art.AddComponent<MeshRenderer>();
            material = new Material(Resources.Load<Shader>("SlashDemo/ApeSkin")) { hideFlags = HideFlags.DontSave };
            material.mainTexture = source.sprite.texture;
            skin.sharedMaterial = material;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            properties = new MaterialPropertyBlock();
            BuildMesh(source.sprite.bounds);
        }

        void BuildMesh(Bounds bounds)
        {
            rest = new Vector3[Row * Row];
            posed = new Vector3[rest.Length];
            pawWeights = new Vector4[rest.Length];
            lowerLegWeights = new Vector2[rest.Length];
            tailWeights = new Vector3[rest.Length];
            nearHindRoot = ArtPoint(bounds, new Vector2(.407f, .49f));
            nearHindPaw = ArtPoint(bounds, new Vector2(.281f, .266f));
            farHind = new Leg(bounds, new Vector2(.476f, .442f), new Vector2(.451f, .363f), new Vector2(.488f, .324f));
            nearFore = new Leg(bounds, new Vector2(.638f, .443f), new Vector2(.572f, .275f), new Vector2(.639f, .070f));
            farForeRoot = ArtPoint(bounds, new Vector2(.780f, .221f));
            farForePaw = ArtPoint(bounds, new Vector2(.906f, .126f));
            var uv = new Vector2[rest.Length];
            var triangles = new int[Grid * Grid * 6];
            int triangle = 0;
            for (int y = 0; y <= Grid; y++)
            for (int x = 0; x <= Grid; x++)
            {
                int i = y * Row + x;
                Vector2 point = new Vector2(x / (float)Grid, y / (float)Grid);
                uv[i] = point;
                rest[i] = ArtPoint(bounds, point);
                pawWeights[i] = PawWeights(point);
                lowerLegWeights[i] = new Vector2(farHind.LowerWeight(point.y), nearFore.LowerWeight(point.y));
                tailWeights[i] = TailWeights(point);
                if (x == Grid || y == Grid) continue;
                triangles[triangle++] = i;
                triangles[triangle++] = i + Row + 1;
                triangles[triangle++] = i + 1;
                triangles[triangle++] = i;
                triangles[triangle++] = i + Row;
                triangles[triangle++] = i + Row + 1;
            }
            lowTailRoot = ArtPoint(bounds, new Vector2(.42f, .59f));
            middleTailRoot = ArtPoint(bounds, new Vector2(.43f, .61f));
            highTailRoot = ArtPoint(bounds, new Vector2(.46f, .60f));
            torsoCenter = ArtPoint(bounds, new Vector2(.56f, .47f));
            hindContact = MeshPoint(.281f, .246f);
            nearForeContact = MeshPoint(.632f, .037f);
            farForeContact = MeshPoint(.906f, .113f);
            mesh.vertices = rest;
            mesh.uv = uv;
            mesh.triangles = triangles;
            // Include the entire stride and tail sweep without recalculating bounds every frame.
            bounds.Expand(.8f);
            mesh.bounds = bounds;
        }

        static Vector2 ArtPoint(Bounds bounds, Vector2 uv) => (Vector2)bounds.min + Vector2.Scale(bounds.size, uv);

        static int MeshPoint(float u, float v) => Mathf.RoundToInt(v * Grid) * Row + Mathf.RoundToInt(u * Grid);

        static float Ramp(float from, float to, float value)
            => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        static Vector4 PawWeights(Vector2 p)
        {
            // End the joint transitions below the back and beside the muzzle.
            float hindEdge = .396f + .06f * Ramp(.34f, .46f, p.y);
            float nearHind = Ramp(.125f, .252f, p.x) * (1 - Ramp(hindEdge - .085f, hindEdge + .09f, p.x))
                * Ramp(.08f, .219f, p.y) * (1 - Ramp(.365f, .51f, p.y));
            float chestEdge = .49f - .035f * Ramp(.33f, .43f, p.y);
            float farHind = Ramp(.224f, .446f, p.x) * (1 - Ramp(chestEdge, chestEdge + .21f, p.x))
                * Ramp(.15f, .305f, p.y) * (1 - Ramp(.334f, .49f, p.y));
            // Keep both rear steps out of each other's painted paw.
            farHind *= 1 - (1 - Ramp(.32f, .50f, p.x)) * (1 - Ramp(.30f, .42f, p.y));
            float foreEdge = .739f - .08f * Ramp(.12f, .34f, p.y);
            float nearFore = Ramp(.36f, .585f, p.x) * (1 - Ramp(foreEdge - .035f, foreEdge + .115f, p.x))
                * Ramp(-.06f, .07f, p.y) * (1 - Ramp(.282f, .471f, p.y));
            float muzzleSlope = .10f * (.88f - p.x);
            float foreFade = .202f + muzzleSlope + .024f * Ramp(.901f, .982f, p.x);
            float farFore = Ramp(.717f, .860f, p.x) * Ramp(-.03f, .09f, p.y)
                * (1 - Ramp(.132f + muzzleSlope, foreFade, p.y));
            float remaining = (1 - farHind) / Mathf.Max(1, nearHind + nearFore + farFore);
            return new Vector4(nearHind * remaining, farHind, nearFore * remaining, farFore * remaining);
        }

        static Vector3 TailWeights(Vector2 p)
        {
            // The tails share the rump, then fan into separate lobes on the sprite.
            float split = Mathf.Lerp(.585f, .690f, Ramp(.16f, .42f, p.x));
            float upper = Ramp(.65f, .81f, p.y) * Ramp(.27f, .52f, p.x);
            float fan = (1 - Ramp(.28f, .43f, p.x)) * (1 - upper);
            float middle = Ramp(split - .07f, split + .07f, p.y);
            float lowerEdge = .23f + .65f * p.x;
            float low = Ramp(lowerEdge, lowerEdge + .15f, p.y);
            return new Vector3(fan * (1 - middle) * low, fan * middle, upper);
        }

        static Vector2 PawOffset(float cycle, Vector2 travel, float reach, float lift)
        {
            float t = Mathf.Repeat(cycle, 1);
            if (t < Stance) return travel * Mathf.Lerp(reach, -reach, t / Stance);
            float swing = (t - Stance) / (1 - Stance);
            return travel * Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0, 1, swing))
                + Vector2.up * (lift * Mathf.Sin(swing * Mathf.PI));
        }

        static Vector2 JointTurn(float angle)
        {
            angle *= Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle) - 1, Mathf.Sin(angle));
        }

        static Vector2 RotationOffset(Vector2 local, Vector2 turn)
            => new Vector2(local.x * turn.x - local.y * turn.y, local.x * turn.y + local.y * turn.x);

        static Vector2 HingeTurn(Vector2 root, Vector2 paw, Vector2 offset, float limit)
        {
            Vector2 limb = paw - root;
            return JointTurn(Mathf.Clamp(Vector2.SignedAngle(limb, limb + offset), -limit, limit));
        }

        readonly struct Leg
        {
            readonly Vector2 root, joint, paw;
            readonly float upperLength, lowerLength, bendSide, jointY;

            public Leg(Bounds bounds, Vector2 rootUV, Vector2 jointUV, Vector2 pawUV)
            {
                root = ArtPoint(bounds, rootUV);
                joint = ArtPoint(bounds, jointUV);
                paw = ArtPoint(bounds, pawUV);
                upperLength = Vector2.Distance(root, joint);
                lowerLength = Vector2.Distance(joint, paw);
                bendSide = Mathf.Sign(Vector2.SignedAngle(paw - root, joint - root));
                jointY = jointUV.y;
            }

            public float LowerWeight(float y) => 1 - Ramp(jointY - .053f, jointY + .057f, y);

            public LegPose Pose(Vector2 pawOffset)
            {
                // Solve for the painted bend while keeping the thigh and shin lengths fixed.
                Vector2 target = paw + pawOffset - root;
                Vector2 axis = target.normalized;
                float length = Mathf.Clamp(target.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
                    upperLength + lowerLength - .001f);
                float along = (upperLength * upperLength + length * length - lowerLength * lowerLength) / (2 * length);
                float across = bendSide * Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
                Vector2 bent = axis * along + Vector2.Perpendicular(axis) * across;
                float upperAngle = Mathf.Clamp(Vector2.SignedAngle(joint - root, bent), -18, 18);
                float lowerAngle = Mathf.Clamp(Vector2.SignedAngle(paw - joint, axis * length - bent), -24, 24);
                return new LegPose(root, joint, JointTurn(upperAngle), JointTurn(lowerAngle));
            }
        }

        readonly struct LegPose
        {
            readonly Vector2 root, joint, upperTurn, lowerTurn, jointOffset;

            public LegPose(Vector2 root, Vector2 joint, Vector2 upperTurn, Vector2 lowerTurn)
            {
                this.root = root;
                this.joint = joint;
                this.upperTurn = upperTurn;
                this.lowerTurn = lowerTurn;
                jointOffset = RotationOffset(joint - root, upperTurn);
            }

            public Vector2 Offset(Vector2 point, float lowerWeight) => Vector2.LerpUnclamped(
                RotationOffset(point - root, upperTurn), jointOffset + RotationOffset(point - joint, lowerTurn), lowerWeight);
        }

        void Pose()
        {
            Vector2 travel = ObliqueProjection.ProjectGround(direction, arena.View.elevation);
            if (source.flipX) travel.x = -travel.x;
            float beat = phase * Tau;
            float gait = blend * (1 - skillBlend);
            Vector2 bodyLift = Vector2.up * (.029f * Mathf.Sin(2 * beat - .6f) * gait);
            // Four separate footfalls, one quarter-cycle apart on each side and across the diagonals.
            Vector2 rearTurn = HingeTurn(nearHindRoot, nearHindPaw,
                PawOffset(phase, travel, .124f, .097f) * gait - bodyLift + skillPose.Rear * skillBlend, 15);
            LegPose innerRear = farHind.Pose(PawOffset(phase + .5f, travel, .115f, .114f) * gait - bodyLift
                + skillPose.FarRear * skillBlend);
            LegPose front = nearFore.Pose(PawOffset(phase + .75f, travel, .114f, .082f) * gait - bodyLift
                + skillPose.NearFore * skillBlend);
            Vector2 innerFrontTurn = HingeTurn(farForeRoot, farForePaw,
                PawOffset(phase + .25f, travel, .152f, .110f) * gait - bodyLift + skillPose.FarFore * skillBlend, 14);
            Vector3 tailsPose = skillPose.Tails * (SkillTailWeight * skillBlend);
            Vector2 lowTail = JointTurn(5.5f * Mathf.Sin(beat - 1.6f) * gait + tailsPose.x);
            Vector2 middleTail = JointTurn(5f * Mathf.Sin(beat - .7f) * gait + tailsPose.y);
            Vector2 highTail = JointTurn(6f * Mathf.Sin(beat - 2.4f) * gait + tailsPose.z);
            for (int i = 0; i < rest.Length; i++)
            {
                Vector2 point = rest[i];
                Vector4 paws = pawWeights[i];
                Vector2 joints = lowerLegWeights[i];
                Vector3 tails = tailWeights[i];
                Vector2 offset = bodyLift + RotationOffset(point - nearHindRoot, rearTurn) * paws.x
                    + innerRear.Offset(point, joints.x) * paws.y + front.Offset(point, joints.y) * paws.z
                    + RotationOffset(point - farForeRoot, innerFrontTurn) * paws.w;
                offset += RotationOffset(point - lowTailRoot, lowTail) * tails.x
                    + RotationOffset(point - middleTailRoot, middleTail) * tails.y
                    + RotationOffset(point - highTailRoot, highTail) * tails.z;
                posed[i] = point + offset;
            }
            mesh.vertices = posed;
        }

        void LateUpdate()
        {
            if (source == null) return;
            Vector2 position = transform.position;
            Vector2 displacement = position - previous;
            previous = position;
            float dt = Time.deltaTime;
            if (!arena.Paused && dt > 0)
            {
                bool wasPosed = blend > 0 || skillBlend > 0;
                skillBlend = enemy.Alive ? Mathf.MoveTowards(skillBlend, playingSkill ? 1 : 0, dt * 16) : 0;
                bool chasing = enemy.IsChasing && arena.Player != null && arena.Player.IsAlive;
                float distance = displacement.magnitude;
                bool moving = chasing && distance > .0001f && distance < 1.5f;
                float motionBlend = 1 - Mathf.Exp(-18 * dt);
                speed = Mathf.Lerp(speed, moving ? distance / dt : 0, motionBlend);
                blend = enemy.Alive ? Mathf.MoveTowards(blend, chasing ? Mathf.Clamp01(speed / .75f) : 0, dt * 10) : 0;
                if (moving)
                {
                    direction = Vector2.Lerp(direction, displacement / distance, motionBlend);
                    phase = Mathf.Repeat(phase + distance / (CycleDistance * arena.View.characterScale), 1);
                }
                if (Model != null)
                {
                    elapsed += dt;
                    if (moving && !playingSkill) Model.Face(direction);
                    Model.Pose(elapsed, phase, blend * (1 - skillBlend), skillPose, Model.DeathProgress);
                    return;
                }
                if (chasing) UpdateWalkFacing(moving ? displacement : Vector2.zero, dt);
                else reverseTravel = 0;
                if (blend > 0 || skillBlend > 0) Pose();
                else if (wasPosed) mesh.vertices = rest;
                if (playingSkill && enemy.Alive) PresentSkillPose();
            }
            RefreshRenderer();
        }

        void UpdateWalkFacing(Vector2 displacement, float dt)
        {
            // A wall slide can alternate small sideways corrections. Turn after sustained travel in the new direction.
            float opposite = -Facing * displacement.x;
            float threshold = Mathf.Max(MinHorizontalSpeed * dt, displacement.magnitude * .18f);
            if (opposite > threshold)
            {
                reverseTravel += opposite;
                if (reverseTravel >= TurnTravel) Face(displacement.normalized);
            }
            else if (opposite < -threshold) reverseTravel = 0;
            else reverseTravel = Mathf.MoveTowards(reverseTravel, 0, MinHorizontalSpeed * dt);
        }

        internal void Face(Vector2 aim)
        {
            if (Model != null) { Model.Face(aim); direction = aim; return; }
            reverseTravel = 0;
            if (Mathf.Abs(aim.x) > .12f) source.flipX = aim.x < 0;
        }

        internal void SetSkillPose(FoxSkillPose pose, Vector2 aim)
        {
            skillPose = pose;
            skillAim = aim;
            playingSkill = true;
        }

        internal void ClearSkillPose()
        {
            if (Model != null) Model.Rebirth = 0;
            if (playingSkill) actor.SetPose(Vector2.zero, 0, 0);
            skillPose = default;
            playingSkill = false;
        }

        void PresentSkillPose()
        {
            Vector3 support = skillPose.Support;
            float unplanted = Mathf.Clamp01(1 - support.x - support.y - support.z);
            float pitch = skillPose.Body.z * Facing;
            Vector2 turn = JointTurn(pitch);
            Vector2 center = new Vector2(torsoCenter.x * Facing, torsoCenter.y);
            // Cancel the movement of each weighted contact after both skinning and pitch.
            // Airborne poses rotate about the chest and hips and use the authored trajectory.
            Vector2 correction = ContactOffset(hindContact, turn) * support.x
                + ContactOffset(nearForeContact, turn) * support.y + ContactOffset(farForeContact, turn) * support.z
                - RotationOffset(center, turn) * unplanted;
            correction *= arena.View.characterScale;
            actor.SetPose(skillAim * (skillPose.Body.x * unplanted) + Vector2.right * correction.x,
                skillPose.Body.y * unplanted + correction.y, pitch);
        }

        Vector2 ContactOffset(int vertex, Vector2 turn)
        {
            Vector2 planted = new Vector2(rest[vertex].x * Facing, rest[vertex].y);
            Vector2 current = new Vector2(posed[vertex].x * Facing, posed[vertex].y);
            return planted - current - RotationOffset(current, turn);
        }

        void RefreshRenderer()
        {
            if (Model != null) { Model.Renderer.enabled = source.enabled; return; }
            skin.transform.localScale = new Vector3(source.flipX ? -1 : 1, 1, 1);
            Color tint = source.color;
            tint.a *= 1 - skillPose.Fade;
            properties.SetColor("_Color", tint);
            skin.SetPropertyBlock(properties);
            skin.sortingLayerID = source.sortingLayerID;
            skin.sortingOrder = source.sortingOrder;
            skin.enabled = source.enabled;
        }

        void OnEnable()
        {
            previous = transform.position;
            reverseTravel = 0;
            if (source == null) return;
            source.forceRenderingOff = true;
            RefreshRenderer();
        }

        void OnDisable()
        {
            if (Model != null) Model.Renderer.enabled = false;
            if (source != null) source.forceRenderingOff = false;
            if (skin != null) skin.enabled = false;
        }

        void OnDestroy()
        {
            Model?.Dispose();
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
