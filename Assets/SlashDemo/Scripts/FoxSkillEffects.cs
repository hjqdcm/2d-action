using UnityEngine;

namespace SlashDemo
{
    sealed class FoxSkillEffects
    {
        static readonly Color Ember = new Color(1, .44f, .15f, .95f);
        static readonly Color Gold = new Color(1, .82f, .37f, 1);
        static readonly Color Illusion = new Color(.70f, .38f, 1, .58f);
        static readonly Color OrbitRed = new Color(1, .115f, .18f, .96f);
        static readonly Color SealOut = new Color(1, .36f, .12f, .98f);
        static readonly Color SealBack = new Color(1, .22f, .52f, .98f);
        static readonly Color GuardGold = new Color(1, .64f, .16f, 1);
        static readonly Color GuardViolet = new Color(.78f, .42f, 1, 1);
        static readonly Color RebirthFire = new Color(1, .21f, .08f, 1);
        const float SealHeight = .54f;
        const float SealFaceOpacity = .56f;
        const int RebirthEmberSteps = 8;
        readonly Transform ground;
        readonly Transform guardRing, guardEmblem;
        readonly ObliqueView view;
        readonly BeastAttackParticles particles;
        readonly LineRenderer arc, seal, sealTell;
        readonly LineRenderer[] echoArcs = new LineRenderer[FoxCombat.MirageEchoCount];
        readonly LineRenderer[] flameContacts = new LineRenderer[FoxCombat.FireCount];
        readonly LineRenderer[] guardBrackets = new LineRenderer[4];
        readonly LineRenderer guardOutline;
        readonly LineRenderer rebirthWarning, rebirthHalo, rebirthCore;
        readonly Renderer[] echoes = new Renderer[FoxCombat.MirageEchoCount];
        readonly Material echoMaterial;
        readonly SpriteRenderer[] wisps = new SpriteRenderer[FoxDemon.TotalLives], orbitFlames = new SpriteRenderer[FoxCombat.FireCount];
        readonly SpriteRenderer[] rebirthFlames = new SpriteRenderer[28];
        readonly Vector2[] echoGround = new Vector2[FoxCombat.MirageEchoCount], echoFacing = new Vector2[FoxCombat.MirageEchoCount];
        readonly Vector2[] fireOrigins = new Vector2[FoxCombat.FireCount], lastFire = new Vector2[FoxCombat.FireCount];
        readonly float[] fireHeights = new float[FoxCombat.FireCount], emberTimers = new float[FoxCombat.FireCount];
        readonly SpriteRenderer trueMark, sealFlame;
        readonly Sprite flameSprite;
        readonly FoxSkillTrails trails;
        Vector2 realMirage;
        float wakeTime, chargeTime, sealSparkTime;
        float rebirthLastRadius, rebirthLastProgress;
        int rebirthEmberStep;

        public FoxSkillEffects(SlashArena arena, Transform owner, Sprite fox, FoxModel model)
        {
            view = arena.View;
            particles = BeastAttackParticles.For(arena, owner);
            ground = new GameObject("Fox skill ground marks").transform;
            ground.SetParent(view.GroundMarks, false);
            trails = new FoxSkillTrails(ground, view);
            arc = DemoArt.Line("Fox bite tell", ground, new Vector3[26], DemoArt.AttackWarningColor, .035f, -66);
            seal = DemoArt.Ring("Fox tail seal", ground, 1, Gold, .038f, -65);
            trueMark = DemoArt.Shape("True fox mark", ground, "Square", Vector2.zero, Vector2.one * .20f, Gold, -63, 45);
            flameSprite = CreateFlame();
            rebirthWarning = DemoArt.Ring("Rebirth fire warning", ground, 1, RebirthFire, .055f, -64, 72);
            rebirthHalo = DemoArt.Ring("Rebirth fire halo", ground, 1, RebirthFire, .42f, -62, 72);
            rebirthCore = DemoArt.Ring("Rebirth fire ring", ground, 1, RebirthFire, .14f, -61, 72);
            sealFlame = DemoArt.Shape("Fox seal projectile", ground, "Disk", Vector2.zero, Vector2.one, SealOut, 5000);
            sealFlame.sprite = flameSprite;
            sealTell = DemoArt.Line("Fox seal aim", ground, new Vector3[2], Gold, .10f, -65);

            guardRing = new GameObject("Fox guard brackets").transform;
            guardRing.SetParent(ground, false);
            for (int i = 0; i < guardBrackets.Length; i++)
            {
                var points = new Vector3[14];
                for (int j = 0; j < points.Length; j++)
                {
                    float fraction = Mathf.Clamp01((j - 1f) / (points.Length - 3));
                    bool tip = j == 0 || j == points.Length - 1;
                    points[j] = DemoArt.Direction(16 + i * 90 + 58 * fraction) * (tip ? 1.29f : 1.51f);
                }
                guardBrackets[i] = DemoArt.Line("Guard bracket " + i, guardRing, points, GuardGold, .084f, -64);
                guardBrackets[i].numCornerVertices = 3;
            }

            guardEmblem = new GameObject("Fox guard emblem").transform;
            guardEmblem.SetParent(ground, false);
            var shield = new Vector3[]
            {
                new(-.27f, .17f), new(0, .26f), new(.27f, .17f), new(.22f, -.08f), new(0, -.28f), new(-.22f, -.08f)
            };
            DemoArt.Line("Dark shield rim", guardEmblem, shield, new Color(.14f, .07f, .11f, .97f), .13f, 6007, true);
            guardOutline = DemoArt.Line("Shield rim", guardEmblem, shield, GuardGold, .050f, 6008, true);

            // Both illusions draw the same rest mesh. Only the real fox needs a skeleton.
            if (model != null)
            {
                echoMaterial = new Material(model.Renderer.sharedMaterial) { hideFlags = HideFlags.DontSave };
                echoMaterial.SetColor("_Tint", Illusion);
            }
            for (int i = 0; i < echoes.Length; i++)
            {
                echoArcs[i] = DemoArt.Line("Fox mirage strike tell " + i, ground, new Vector3[arc.positionCount], Illusion, .027f, -66);
                var echo = new GameObject("Fox mirage");
                echo.transform.SetParent(ground, false);
                if (model != null)
                {
                    echo.AddComponent<MeshFilter>().sharedMesh = model.Renderer.sharedMesh;
                    echoes[i] = echo.AddComponent<MeshRenderer>();
                    echoes[i].sharedMaterial = echoMaterial;
                    echoes[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    echoes[i].receiveShadows = false;
                }
                else
                {
                    var sprite = echo.AddComponent<SpriteRenderer>();
                    sprite.sprite = fox;
                    sprite.sharedMaterial = DemoArt.Material;
                    sprite.color = Illusion;
                    echoes[i] = sprite;
                }
            }
            for (int i = 0; i < orbitFlames.Length; i++)
            {
                flameContacts[i] = DemoArt.Ring("Foxfire contact " + i, ground, 1, OrbitRed, .033f, -65, 32);
                orbitFlames[i] = DemoArt.Shape("Foxfire flame", ground, "Disk", Vector2.zero, Vector2.one * .85f, OrbitRed, 5000);
                orbitFlames[i].sprite = flameSprite;
            }
            for (int i = 0; i < wisps.Length; i++)
            {
                wisps[i] = DemoArt.Shape("Fox spirit wisp", ground, "Disk", Vector2.zero, Vector2.one * .85f, Gold, 5000);
                wisps[i].sprite = flameSprite;
            }
            for (int i = 0; i < rebirthFlames.Length; i++)
            {
                rebirthFlames[i] = DemoArt.Shape("Rebirth flame", ground, "Disk", Vector2.zero, Vector2.one, RebirthFire, 5000);
                rebirthFlames[i].sprite = flameSprite;
            }
            Clear();
        }

        static Sprite CreateFlame()
        {
            const int width = 48, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = "Foxfire flame", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float h = y / (height - 1f), horizontal = x / (width - 1f) * 2 - 1;
                float curl = Mathf.Sin(h * 7) * h * .34f;
                float breadth = Mathf.Lerp(.68f, .11f, h) * Mathf.SmoothStep(.43f, 1, h * 4);
                float shape = Mathf.Abs(horizontal - curl) / breadth;
                float fade = Mathf.SmoothStep(0, 1, h * 9) * (1 - Mathf.SmoothStep(0, 1, (h - .82f) / .17f));
                float flame = (1 - Mathf.SmoothStep(0, 1, (shape - .53f) / .53f)) * fade;
                float glow = Mathf.Exp(-5.5f * horizontal * horizontal - 12 * (h - .32f) * (h - .32f)) * .27f;
                glow *= Mathf.Clamp01(Mathf.Min(h, 1 - h) * 12) * Mathf.Clamp01((1 - Mathf.Abs(horizontal)) * 9);
                float heart = Mathf.Clamp01(1.15f - shape - h * .68f);
                Color color = Color.Lerp(new Color(.90f, .63f, .26f), Color.white, heart);
                color.a = Mathf.Max(glow, flame);
                pixels[y * width + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .31f), width, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static Vector3 AtGround(Vector2 point) => new Vector3(point.x, point.y, -.035f);
        static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        public void Arc(Vector2 point, Vector2 aim, float radius, float degrees, bool emphasize = false)
        {
            arc.startWidth = arc.endWidth = emphasize ? .074f : .035f;
            DrawArc(arc, point, aim, radius, degrees, DemoArt.AttackWarningColor);
        }

        public void EchoArc(int index, Vector2 point, Vector2 aim, float radius, float degrees)
            => DrawArc(echoArcs[index], point, aim, radius, degrees, Illusion);

        static void DrawArc(LineRenderer arc, Vector2 point, Vector2 aim, float radius, float degrees, Color color)
        {
            arc.transform.SetPositionAndRotation(AtGround(point), Quaternion.Euler(0, 0, Angle(aim)));
            arc.SetPosition(0, Vector3.zero);
            for (int i = 1; i < arc.positionCount - 1; i++)
                arc.SetPosition(i, DemoArt.Direction(Mathf.Lerp(-degrees * .5f, degrees * .5f, (i - 1f) / (arc.positionCount - 3))) * radius);
            arc.SetPosition(arc.positionCount - 1, Vector3.zero);
            arc.startColor = arc.endColor = color;
            arc.enabled = true;
        }

        public void ChargeSeal(Vector2 muzzle, Vector2 end, Vector2 direction, float progress)
        {
            sealTell.SetPosition(0, AtGround(muzzle));
            sealTell.SetPosition(1, AtGround(end));
            Color warning = DemoArt.AttackWarningColor;
            warning.a *= Mathf.Lerp(.55f, 1, progress);
            sealTell.startColor = warning;
            warning.a *= .36f;
            sealTell.endColor = warning;
            sealTell.enabled = true;
            Color charge = SealOut;
            charge.a *= SealFaceOpacity;
            DrawSeal(muzzle, direction, charge, Mathf.Lerp(.27f, .78f, progress));
        }

        public void ReleaseSeal(Vector2 point, Vector2 direction)
        {
            sealTell.enabled = false;
            trails.StartFire(FoxSkillTrails.SealWake, SealOut, .23f);
            trails.Fire(FoxSkillTrails.SealWake, point, SealHeight - .18f);
            Glint(point, SealHeight, direction * 1.8f, SealOut, .32f, opacity: SealFaceOpacity);
            sealSparkTime = 0;
        }

        public void TurnSeal(Vector2 point, Vector2 direction)
        {
            trails.StartFire(FoxSkillTrails.SealWake, SealBack, .20f);
            trails.Fire(FoxSkillTrails.SealWake, point, SealHeight - .18f);
            Glint(point, SealHeight, direction * 1.2f, SealBack, .38f);
            Scatter(point, .26f, 7, SealBack, .75f, highlight: SealBack);
            sealSparkTime = 0;
        }

        public void MoveSeal(Vector2 point, Vector2 direction, Vector2 muzzle, bool returning)
        {
            Color tint = returning ? SealBack : SealOut;
            float clearance = Mathf.InverseLerp(0, .65f, Vector2.Distance(point, muzzle));
            tint.a *= Mathf.SmoothStep(SealFaceOpacity, 1, clearance);
            DrawSeal(point, direction, tint, 1f);
            trails.Fire(FoxSkillTrails.SealWake, point, SealHeight - .18f);
            if (sealSparkTime > 0) return;
            sealSparkTime = .037f;
            particles.SkillMote(point, SealHeight, -direction * 1.8f, .26f, BeastAttackParticles.SkillParticle.Spark, tint, .14f, .22f);
        }

        void DrawSeal(Vector2 point, Vector2 direction, Color tint, float size)
        {
            Vector3 position = view.LiftPoint(point, SealHeight);
            Vector3 tangent = view.LiftPoint(point + direction, SealHeight) - position;
            float angle = Mathf.Atan2(Vector3.Dot(tangent, view.Up), Vector3.Dot(tangent, view.Rotation * Vector3.right)) * Mathf.Rad2Deg;
            sealFlame.transform.SetPositionAndRotation(position, view.Rotation * Quaternion.Euler(0, 0, angle + 90));
            sealFlame.transform.localScale = new Vector3(size, size * 1.23f, 1);
            sealFlame.color = tint;
            sealFlame.enabled = true;
        }

        public void CatchSeal(Vector2 point, Vector2 direction)
            => Glint(point, SealHeight, direction * .45f, SealBack, .29f, opacity: SealFaceOpacity);

        public void EndSeal()
        {
            sealFlame.enabled = false;
            trails.EndFire(FoxSkillTrails.SealWake);
        }

        public void Mirage(Vector2 origin, Vector2 echo, Vector2 real, Vector2 target)
        {
            realMirage = real;
            ShowEcho(0, origin, target);
            ShowEcho(1, echo, target);
            trails.StartMirage(origin, echo, real);
            trueMark.transform.position = AtGround(real);
            trueMark.enabled = true;
            Scatter(origin, .44f, 10, Illusion, .5f);
            Scatter(echo, .44f, 8, Illusion, .5f);
        }

        public void PresentMirage(float progress)
        {
            trails.Mirage(progress);
            float leap = Mathf.InverseLerp(.65f, 1, progress);
            float lunge = Mathf.SmoothStep(-.16f, .43f, Mathf.InverseLerp(.65f, .94f, progress));
            float lift = .21f * Mathf.Sin(leap * Mathf.PI);
            for (int i = 0; i < echoes.Length; i++)
            {
                var image = echoes[i];
                Vector2 point = echoGround[i] + echoFacing[i] * (lunge * Mathf.SmoothStep(0, 1, progress * 3));
                image.transform.position = view.LiftPoint(point, lift + .065f * Mathf.Sin(progress * Mathf.PI * 2 + i)) + Vector3.back * .035f;
            }
            Color light = Gold;
            light.a = Mathf.Lerp(.48f, .92f, Mathf.Sin(progress * Mathf.PI));
            Seal(realMirage, .27f + .16f * Mathf.Sin(progress * Mathf.PI), light);
        }

        public void RevealMirage()
        {
            Glint(realMirage, .49f, Vector2.zero, Illusion, .32f);
            Scatter(realMirage, .26f, 6, Illusion, .48f);
        }

        void ShowEcho(int index, Vector2 point, Vector2 target)
        {
            echoGround[index] = point;
            echoFacing[index] = (target - point).normalized;
            var image = echoes[index];
            image.transform.SetPositionAndRotation(AtGround(point), view.Rotation);
            image.transform.localScale = Vector3.one * view.characterScale;
            if (image is SpriteRenderer sprite) sprite.flipX = target.x < point.x;
            else
            {
                image.transform.rotation = Hero360Model.FacingRotation(echoFacing[index]);
                echoMaterial.SetVector("_ViewDirection", -ObliqueProjection.Forward(view.elevation));
            }
            image.sortingOrder = ObliqueProjection.DepthOrder(point.y);
            image.enabled = true;
        }

        public void Guard(Vector2 point, Vector2 aim, float progress, float age, bool causesConfusion)
        {
            Color accent = causesConfusion ? GuardViolet : GuardGold;
            float pulse = .5f - .5f * Mathf.Cos(age * 19);
            float flash = 1 - Mathf.Clamp01(age / .20f);
            Color ringColor = Gold;
            ringColor.a = .66f + .24f * pulse;
            Seal(point, 1.08f + .14f * progress + .09f * flash, ringColor);

            guardRing.position = AtGround(point);
            guardRing.localScale = Vector3.one * (1 + .11f * flash + .045f * pulse);
            Color edge = Color.Lerp(accent, Gold, .2f * pulse);
            edge.a = .86f + .14f * pulse;
            foreach (var bracket in guardBrackets) bracket.startColor = bracket.endColor = edge;
            guardRing.gameObject.SetActive(true);

            guardEmblem.SetPositionAndRotation(view.LiftPoint(point, view.characterScale * (2.15f + .065f * pulse)), view.Rotation);
            guardEmblem.localScale = Vector3.one * (1 + .24f * flash + .05f * pulse);
            guardOutline.startColor = guardOutline.endColor = edge;
            if (!guardEmblem.gameObject.activeSelf)
                Glint(point, view.characterScale * 2.15f, Vector2.zero, accent, .31f);
            guardEmblem.gameObject.SetActive(true);

            trails.Guard(point, aim, progress, accent);
            for (int i = 0; i < wisps.Length; i++)
            {
                Vector2 angle = DemoArt.Direction(130 + 50 * i);
                Vector2 offset = aim * angle.x + Vector2.Perpendicular(aim) * angle.y;
                Wisp(wisps[i], i, point + offset * (.82f + .09f * progress), .22f + .36f * progress, i == 1 ? Gold : accent, .72f);
            }
        }

        public void TriggerCounter(Vector2 point, Vector2 aim)
        {
            Glint(point + aim * .52f, .44f, aim * .34f, Gold, .44f);
            Scatter(point, .74f, 11, Gold, .92f);
        }

        public void StartSidestep(Vector2 point)
        {
            trails.StartFire(FoxSkillTrails.SidestepWake, Gold, .23f);
            trails.Fire(FoxSkillTrails.SidestepWake, point, .14f);
            Puff(point, 7);
        }

        public void Sidestep(Vector2 point, Vector2 direction, float progress)
        {
            trails.Fire(FoxSkillTrails.SidestepWake, point, .14f + .28f * Mathf.Sin(progress * Mathf.PI));
            if (progress < .10f || wakeTime > 0) return;
            wakeTime = .065f;
            Vector2 back = point - direction * .48f;
            particles.DustBurst(back, 3, .8f);
            particles.SkillMote(back, .26f + .18f * Mathf.Sin(progress * Mathf.PI), -direction * .65f, .24f,
                BeastAttackParticles.SkillParticle.Mist, new Color(1, .40f, .16f, .34f), .26f, .34f);
        }

        public void LandSidestep(Vector2 point)
        {
            trails.EndFire(FoxSkillTrails.SidestepWake);
            particles.DustBurst(point, 6, .72f);
            Glint(point, .24f, Vector2.zero, Gold, .29f);
        }

        public void ChargeBite(Vector2 point, Vector2 aim, float progress, bool mirage)
        {
            if (arc.enabled)
            {
                Color warning = DemoArt.AttackWarningColor;
                warning.a *= Mathf.Lerp(.78f, 1.32f, progress);
                arc.startColor = arc.endColor = warning;
            }
            if (progress < .45f || chargeTime > 0) return;
            chargeTime = .083f;
            Vector2 muzzle = point + aim * Mathf.Lerp(.76f, .97f, progress);
            particles.SkillMote(muzzle, .74f, aim * .24f, .17f, BeastAttackParticles.SkillParticle.Mote,
                mirage ? Illusion : Gold, Mathf.Lerp(.075f, .16f, progress), .20f);
        }

        public void Bite(Vector2 point, Vector2 aim, float reach, float arc, FoxSkillTrails.StrikeStyle style)
        {
            trails.Strike(point, aim, reach, arc, style);
            if (style == FoxSkillTrails.StrikeStyle.Pounce)
            {
                Vector2 impact = point + aim * (reach * .76f);
                Scatter(impact, reach * .30f, 18, Ember, 1.15f);
                Glint(impact, .36f, aim * .68f, Gold, .32f);
                particles.DustBurst(impact, 7, .85f);
                return;
            }
            bool counter = style == FoxSkillTrails.StrikeStyle.Counter;
            Color tint = style == FoxSkillTrails.StrikeStyle.Mirage ? Illusion : Ember;
            Vector2 contact = point + aim * (reach * (counter ? .69f : .59f));
            Scatter(contact, reach * (counter ? .34f : .29f), 15, tint, counter ? 1.20f : 1.05f);
            Glint(contact, .46f, aim * .52f, style == FoxSkillTrails.StrikeStyle.Mirage ? Illusion : Gold, counter ? .34f : .27f);
            particles.DustBurst(contact, 5, .85f);
        }

        public void EchoBite(int index, Vector2 point, Vector2 aim, float reach)
        {
            trails.EchoStrike(index, point, aim);
            Vector2 contact = point + aim * (reach * .59f);
            Scatter(contact, reach * .24f, 7, Illusion, .75f, highlight: Illusion);
            Glint(contact, .46f, aim * .42f, Illusion, .20f);
        }

        public void Reform(Vector2 point, float progress, int count)
        {
            Seal(point, 1.1f + .41f * Mathf.Sin(progress * Mathf.PI), Gold);
            for (int i = 0; i < wisps.Length; i++)
            {
                Vector2 offset = DemoArt.Direction(120 * i + 180 * progress) * (1.2f - .66f * progress);
                Wisp(wisps[i], i, point + offset, .23f + .75f * Mathf.Sin(progress * Mathf.PI), i < count ? Gold : Illusion);
            }
        }

        void Seal(Vector2 point, float radius, Color tint)
            => DrawGroundRing(seal, point, radius, tint);

        public void WarnRebirthFire(Vector2 point, float reach, float progress)
        {
            Color tint = Color.Lerp(RebirthFire, Ember, progress * .45f);
            tint.a = Mathf.Lerp(.38f, .84f, progress) * (.87f + .13f * Mathf.Cos(progress * Mathf.PI * 4));
            rebirthWarning.startWidth = rebirthWarning.endWidth = Mathf.Lerp(.055f, .085f, progress);
            DrawGroundRing(rebirthWarning, point, reach, tint);
        }

        public void ReleaseRebirthFire(Vector2 point, float startRadius)
        {
            rebirthWarning.enabled = false;
            rebirthLastRadius = startRadius;
            rebirthLastProgress = 0;
            rebirthEmberStep = 0;
            Glint(point, .63f, Vector2.zero, RebirthFire, .82f);
            for (int i = 0; i < 20; i++)
            {
                Vector2 outward = DemoArt.Direction(i * 18);
                float heat = (i % 4) / 3f;
                particles.SkillMote(point + outward * startRadius, .18f, outward * Mathf.Lerp(2.8f, 5.4f, heat),
                    .35f + .45f * heat, BeastAttackParticles.SkillParticle.Spark, Color.Lerp(RebirthFire, Ember, heat),
                    .09f + .07f * heat, .23f + .15f * heat);
            }
        }

        public void DrawRebirthFire(Vector2 point, float radius, float progress, float opacity)
        {
            var glow = new Color(1, .10f, .03f, .44f * opacity);
            var edge = new Color(1, .70f, .31f, .93f * opacity);
            rebirthHalo.startWidth = rebirthHalo.endWidth = Mathf.Lerp(.54f, .35f, progress);
            rebirthCore.startWidth = rebirthCore.endWidth = Mathf.Lerp(.13f, .09f, progress);
            DrawGroundRing(rebirthHalo, point, radius, glow);
            DrawGroundRing(rebirthCore, point, radius, edge);
            trails.DrawRebirthCrest(point, radius, progress, opacity);
            for (int i = 0; i < rebirthFlames.Length; i++)
            {
                float flicker = .5f + .5f * Mathf.Sin(i * 2.39f + progress * 24);
                Vector2 outward = DemoArt.Direction(i * (360f / rebirthFlames.Length) + 4 * Mathf.Sin(i * 5.3f) + progress * 9);
                Vector2 flamePoint = point + outward * (radius - .16f * flicker);
                Color tint = Color.Lerp(RebirthFire, Ember, flicker * .72f);
                tint.a = opacity * Mathf.Lerp(.68f, .98f, flicker);
                var flame = rebirthFlames[i];
                float height = Mathf.Lerp(.17f, .36f, flicker);
                float lean = -outward.x * Mathf.Lerp(9, 32, flicker);
                flame.transform.SetPositionAndRotation(view.LiftPoint(flamePoint, height), view.Rotation * Quaternion.Euler(0, 0, lean));
                flame.transform.localScale = new Vector3(.32f + .18f * flicker, .40f + .38f * flicker, 1);
                flame.color = tint;
                flame.enabled = opacity > 0;
            }
            EmitRebirthEmbers(point, radius, progress);
        }

        void EmitRebirthEmbers(Vector2 point, float radius, float progress)
        {
            int currentStep = Mathf.FloorToInt(progress * RebirthEmberSteps);
            while (rebirthEmberStep < currentStep)
            {
                float stepProgress = ++rebirthEmberStep / (float)RebirthEmberSteps;
                float sweptRadius = Mathf.Lerp(rebirthLastRadius, radius, Mathf.InverseLerp(rebirthLastProgress, progress, stepProgress));
                for (int i = 0; i < 12; i++)
                {
                    float heat = (i % 4) / 3f;
                    Vector2 outward = DemoArt.Direction(i * 30 + rebirthEmberStep * 17);
                    Vector2 sparkPoint = point + outward * Mathf.Max(0, sweptRadius - .25f - heat * .25f);
                    Color tint = Color.Lerp(RebirthFire, new Color(1, .77f, .33f), heat);
                    particles.SkillMote(sparkPoint, .14f, outward * (1.4f + heat * 2), .4f + .6f * heat,
                        BeastAttackParticles.SkillParticle.Spark, tint, .09f + heat * .055f, .23f + heat * .13f);
                    if (i % 3 == 0)
                        particles.SkillMote(sparkPoint, .08f, outward * .78f, .18f, BeastAttackParticles.SkillParticle.Mist,
                            new Color(.84f, .20f, .09f, .23f), .20f + heat * .12f, .32f);
                }
            }
            rebirthLastRadius = radius;
            rebirthLastProgress = progress;
        }

        void MarkFlame(int index, Vector2 point, float radius, Color tint)
            => DrawGroundRing(flameContacts[index], point, radius, tint);

        static void DrawGroundRing(LineRenderer ring, Vector2 point, float radius, Color tint)
        {
            ring.transform.position = AtGround(point);
            ring.transform.localScale = new Vector3(radius, radius, 1);
            ring.startColor = ring.endColor = tint;
            ring.enabled = true;
        }

        public void GatherOrbitFlame(int index, Vector2 origin, Vector2 aim, Vector2 destination, float radius, float progress)
        {
            float spread = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1, progress));
            Vector2 tail = origin - aim * (.70f + index * .17f) + Vector2.Perpendicular(aim) * ((index - 1) * .42f);
            fireOrigins[index] = Vector2.LerpUnclamped(tail, destination, spread);
            fireHeights[index] = Mathf.Lerp(.42f + index * .15f, .34f, spread);
            Color flame = OrbitRed;
            flame.a *= Mathf.Lerp(.43f, 1, progress);
            Wisp(orbitFlames[index], index, fireOrigins[index], fireHeights[index], flame, Mathf.Lerp(.43f, .85f, progress));
            Color preview = OrbitRed;
            preview.a = Mathf.Lerp(.32f, .72f, progress);
            MarkFlame(index, destination, radius, preview);
        }

        public void ReleaseOrbit(Vector2 aim)
        {
            for (int i = 0; i < orbitFlames.Length; i++)
            {
                trails.StartFire(i, OrbitRed);
                trails.Fire(i, fireOrigins[i], fireHeights[i]);
                Glint(fireOrigins[i], fireHeights[i], aim * .28f, OrbitRed, .24f);
                lastFire[i] = fireOrigins[i];
                emberTimers[i] = 0;
            }
        }

        public void ShiftOrbit(Vector2 displacement)
        {
            for (int i = 0; i < orbitFlames.Length; i++)
            {
                lastFire[i] += displacement;
                trails.StartFire(i, OrbitRed);
            }
        }

        public void OrbitFlame(int index, Vector2 point, float radius)
        {
            float height = .34f;
            Color tint = OrbitRed;
            Color contact = tint;
            contact.a = .76f;
            MarkFlame(index, point, radius, contact);
            Wisp(orbitFlames[index], index, point, height, tint);
            trails.Fire(index, point, height);
            Vector2 movement = point - lastFire[index];
            lastFire[index] = point;
            if (emberTimers[index] > 0 || movement.sqrMagnitude < .0001f) return;
            emberTimers[index] = .071f;
            Vector2 wind = -movement.normalized * .70f;
            particles.SkillMote(point, height, wind, .35f, BeastAttackParticles.SkillParticle.Spark, tint, .085f, .37f);
            tint.a *= .24f;
            particles.SkillMote(point, height, wind * .43f, .19f, BeastAttackParticles.SkillParticle.Mist, tint, .24f, .47f);
        }

        public void EndOrbit(Vector2 center)
        {
            HideOrbitFlames();
            for (int i = 0; i < lastFire.Length; i++)
            {
                trails.EndFire(i);
                Vector2 flame = lastFire[i];
                Glint(flame, .34f, (center - flame).normalized * .56f, OrbitRed, .22f);
                Scatter(flame, .20f, 6, OrbitRed, .54f, highlight: OrbitRed);
            }
        }

        void HideOrbitFlames()
        {
            for (int i = 0; i < orbitFlames.Length; i++) orbitFlames[i].enabled = flameContacts[i].enabled = false;
        }

        void Wisp(SpriteRenderer wisp, int index, Vector2 point, float height, Color color, float size = .85f)
        {
            float sway = Mathf.Sin(Time.time * 12 + index * 2) * 10;
            wisp.transform.SetPositionAndRotation(view.LiftPoint(point, height), view.Rotation * Quaternion.Euler(0, 0, sway));
            wisp.transform.localScale = Vector3.one * size;
            wisp.color = color;
            wisp.enabled = true;
        }

        public void Puff(Vector2 point, int count) => Scatter(point, .21f, count, Ember, 1);

        void Glint(Vector2 point, float height, Vector2 velocity, Color tint, float size, float opacity = 1)
        {
            Color core = Color.Lerp(tint, Color.white, .57f);
            core.a = .92f * opacity;
            particles.SkillMote(point, height, velocity, .18f, BeastAttackParticles.SkillParticle.Star, core, size, .17f);
            tint.a = .38f * opacity;
            particles.SkillMote(point, height, velocity * .7f, .30f, BeastAttackParticles.SkillParticle.Mote, tint, size * 1.25f, .23f);
        }

        void Scatter(Vector2 point, float radius, int count, Color color, float power, Color? highlight = null)
        {
            Color core = highlight ?? Gold;
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = DemoArt.Direction(i * 360f / count);
                float spread = radius * (.28f + (i % 3) * .27f);
                particles.SkillMote(point + direction * spread, .12f, direction * ((.78f + (i % 3) * .39f) * power),
                    .52f + (i % 4) * .24f, BeastAttackParticles.SkillParticle.Spark, i % 3 == 0 ? core : color,
                    .079f + (i % 3) * .028f, .31f + (i % 3) * .083f);
            }
        }

        public void Tick(float dt)
        {
            trails.Tick(dt);
            wakeTime -= dt;
            chargeTime -= dt;
            sealSparkTime -= dt;
            for (int i = 0; i < emberTimers.Length; i++) emberTimers[i] -= dt;
        }

        public void ClearTelegraphs()
        {
            if (ground == null) return;
            arc.enabled = seal.enabled = trueMark.enabled = false;
            sealFlame.enabled = sealTell.enabled = false;
            rebirthWarning.enabled = rebirthHalo.enabled = rebirthCore.enabled = false;
            guardRing.gameObject.SetActive(false);
            guardEmblem.gameObject.SetActive(false);
            trails.ClearCurls();
            wakeTime = chargeTime = sealSparkTime = 0;
            foreach (var echo in echoes) echo.enabled = false;
            foreach (var warning in echoArcs) warning.enabled = false;
            foreach (var wisp in wisps) wisp.enabled = false;
            foreach (var flame in rebirthFlames) flame.enabled = false;
        }

        public void Clear()
        {
            ClearTelegraphs();
            if (ground == null) return;
            HideOrbitFlames();
            trails.Clear();
        }

        public void Destroy()
        {
            if (ground != null) UnityEngine.Object.Destroy(ground.gameObject);
            trails.Destroy();
            if (echoMaterial != null) UnityEngine.Object.Destroy(echoMaterial);
            if (flameSprite != null)
            {
                UnityEngine.Object.Destroy(flameSprite.texture);
                UnityEngine.Object.Destroy(flameSprite);
            }
        }
    }
}

