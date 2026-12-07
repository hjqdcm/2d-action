using UnityEngine;

namespace SlashDemo
{
    sealed class FoxSkillTrails
    {
        internal enum StrikeStyle { Pounce, Mirage, Counter }

        const int TrailSamples = 10;
        const float StrikeLife = .32f, CounterClawLife = .42f, FireFade = .26f, WakeDuration = .19f;
        const float FireWidth = .175f;
        internal const int SealWake = FoxCombat.FireCount;
        internal const int SidestepWake = SealWake + 1;
        const int FireWakes = SidestepWake + 1;
        static readonly Color Amber = new Color(1, .39f, .13f, .88f);
        static readonly Color Violet = new Color(.76f, .42f, 1, .83f);
        static readonly Color Ivory = new Color(1, .87f, .56f, .94f);
        static readonly Color MirageTip = new Color(.94f, .80f, 1);
        readonly ObliqueView view;
        readonly Material material;
        readonly RibbonPair[] claws = new RibbonPair[3], curls = new RibbonPair[3], fire = new RibbonPair[FireWakes];
        readonly RibbonPair[] echoClaws = new RibbonPair[FoxCombat.MirageEchoCount], echoAccents = new RibbonPair[FoxCombat.MirageEchoCount];
        readonly LineRenderer rebirthCrest;
        readonly (Vector2 point, Vector2 facing)[] echoStrikes = new (Vector2, Vector2)[FoxCombat.MirageEchoCount];
        readonly Vector3[,] fireSamples = new Vector3[FireWakes, TrailSamples];
        readonly float[,] fireTimes = new float[FireWakes, TrailSamples];
        readonly int[] fireCounts = new int[FireWakes];
        readonly float[] fireWidths = new float[FireWakes], fireFadeAges = new float[FireWakes];
        readonly Color[] fireTints = new Color[FireWakes];
        Vector2 strikeOrigin, strikeAim, mirageOrigin, mirageEcho, mirageReal;
        float strikeAge = StrikeLife, strikeReach, strikeArc, clock;
        StrikeStyle strikeStyle;
        float StrikeDuration => strikeStyle == StrikeStyle.Counter ? CounterClawLife : StrikeLife;

        readonly struct RibbonPair
        {
            internal readonly LineRenderer Core, Halo;

            internal RibbonPair(LineRenderer core, LineRenderer halo) { Core = core; Halo = halo; }

            internal void SetPoint(int index, Vector3 point)
            {
                Core.SetPosition(index, point);
                Halo.SetPosition(index, point);
            }

            internal void Show(bool visible) => Core.enabled = Halo.enabled = visible;
        }

        internal FoxSkillTrails(Transform parent, ObliqueView view)
        {
            this.view = view;
            material = new Material(Resources.Load<Shader>("SlashDemo/BladeTrailAdditive")) { hideFlags = HideFlags.DontSave };
            material.SetFloat("_Intensity", 1.65f);
            material.SetFloat("_GlowIntensity", 1.15f);
            material.SetFloat("_SoftEdge", .86f);
            rebirthCrest = Ribbon("Rebirth flame crest", parent, 96, -60);
            rebirthCrest.loop = true;
            rebirthCrest.widthCurve = AnimationCurve.Constant(0, 1, 1);
            for (int i = 0; i < claws.Length; i++)
            {
                claws[i] = CreateRibbon("Fox strike trace " + i, parent, 21, 6000 + i * 2);
                curls[i] = CreateRibbon("Fox tail energy " + i, parent, 21, 5950 + i * 2);
            }
            for (int i = 0; i < SealWake; i++)
                fire[i] = CreateRibbon("Orbiting foxfire wake " + i, parent, TrailSamples, 5990 + i * 2);
            fire[SealWake] = CreateRibbon("Fox seal wake", parent, TrailSamples, 5996);
            fire[SidestepWake] = CreateRibbon("Fox sidestep wake", parent, TrailSamples, 5987);
            for (int i = 0; i < echoClaws.Length; i++)
            {
                echoAccents[i] = CreateRibbon("Fox mirage strike accent " + i, parent, 21, 5979 + i * 4);
                echoClaws[i] = CreateRibbon("Fox mirage strike trace " + i, parent, 21, 5981 + i * 4);
            }
        }

        RibbonPair CreateRibbon(string name, Transform parent, int points, int order)
            => new RibbonPair(Ribbon(name, parent, points, order), Ribbon(name + " halo", parent, points, order - 1));

        LineRenderer Ribbon(string name, Transform parent, int points, int order)
        {
            var line = DemoArt.Line(name, parent, new Vector3[points], Color.white, 1, order);
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.widthCurve = new AnimationCurve(new Keyframe(0, .05f), new Keyframe(.37f, .76f),
                new Keyframe(.78f, 1), new Keyframe(1, .22f));
            line.enabled = false;
            return line;
        }

        static void ColorRibbon(RibbonPair line, Color tint, float brightness, float width)
        {
            Color core = Color.Lerp(tint, Color.white, .27f);
            core.a = tint.a * brightness * .66f;
            tint.a *= brightness * .22f;
            line.Core.startColor = new Color(core.r, core.g, core.b, core.a * .13f);
            line.Core.endColor = core;
            line.Core.widthMultiplier = width;
            line.Halo.startColor = new Color(tint.r, tint.g, tint.b, 0);
            line.Halo.endColor = tint;
            line.Halo.widthMultiplier = width * 2.7f;
        }

        internal void Strike(Vector2 point, Vector2 aim, float reach, float arc, StrikeStyle style)
        {
            strikeOrigin = point;
            strikeAim = aim;
            strikeReach = reach;
            strikeArc = arc;
            strikeStyle = style;
            strikeAge = 0;
            DrawMainClaws();
        }

        internal void EchoStrike(int index, Vector2 point, Vector2 aim)
        {
            echoStrikes[index] = (point, aim);
            DrawEchoClaws(index);
        }

        void DrawEchoClaws(int index)
        {
            var (point, facing) = echoStrikes[index];
            DrawCrescentClaw(echoAccents[index], 1, point, facing, .63f);
            DrawCrescentClaw(echoClaws[index], 2, point, facing, .74f);
        }

        void DrawMainClaws()
        {
            for (int i = 0; i < claws.Length; i++)
            {
                if (strikeStyle == StrikeStyle.Counter) DrawCounterClaw(claws[i], i);
                else DrawCrescentClaw(claws[i], i, strikeOrigin, strikeAim);
            }
        }

        void DrawCrescentClaw(RibbonPair line, int index, Vector2 origin, Vector2 facing, float strength = 1)
        {
            bool outer = index == 2;
            bool mirage = strikeStyle == StrikeStyle.Mirage;
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, StrikeLife, strikeAge));
            float alpha = fade * strength;
            float width = (outer ? .26f : .16f) * Mathf.Lerp(.6f, 1, fade) * strength;
            Color tip = outer ? (mirage ? MirageTip : Ivory) : (mirage ? Violet : Amber);
            tip.a = alpha * (outer ? .98f : .86f);
            float coreAlpha = alpha * (outer ? .74f : .52f);
            line.Core.startColor = mirage ? new Color(.66f, .32f, 1, coreAlpha) : new Color(1, .45f, .15f, coreAlpha);
            line.Core.endColor = tip;
            line.Halo.startColor = mirage ? new Color(.49f, .14f, .94f, alpha * .25f) : new Color(1, .19f, .04f, alpha * .25f);
            line.Halo.endColor = mirage ? new Color(.73f, .31f, 1, alpha * .57f) : new Color(1, .36f, .10f, alpha * .57f);
            line.Core.widthMultiplier = width;
            line.Halo.widthMultiplier = width * 1.9f;
            line.Show(strikeAge < StrikeLife);

            float advance = Mathf.SmoothStep(0, 1, strikeAge / .11f);
            float head = Mathf.Lerp(.85f, 1, advance);
            float tail = .22f * Mathf.InverseLerp(.12f, StrikeLife, strikeAge);
            float distance = strikeReach * (.56f + .203f * index) * Mathf.Lerp(.88f, 1, advance);
            Vector2 side = Vector2.Perpendicular(facing);
            for (int j = 0; j < line.Core.positionCount; j++)
            {
                float s = Mathf.Lerp(tail, head, j / (float)(line.Core.positionCount - 1));
                float angle = strikeArc * Mathf.Deg2Rad * Mathf.Lerp(-.49f, .49f, s);
                Vector2 direction = facing * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                line.SetPoint(j, view.LiftPoint(origin + direction * distance, .28f + .17f * index + .19f * Mathf.Sin(s * Mathf.PI)));
            }
        }

        void DrawCounterClaw(RibbonPair line, int index)
        {
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, CounterClawLife, strikeAge));
            float width = (index == 1 ? .28f : .23f) * Mathf.Lerp(.55f, 1, fade);
            line.Core.startColor = new Color(1, .55f, .24f, fade * .64f);
            line.Core.endColor = new Color(1, .94f, .68f, fade * .96f);
            line.Halo.startColor = new Color(.92f, .12f, .035f, fade * .32f);
            line.Halo.endColor = new Color(1, .36f, .09f, fade * .64f);
            line.Core.widthMultiplier = width;
            line.Halo.widthMultiplier = width * 1.9f;
            line.Show(strikeAge < CounterClawLife);

            float head = Mathf.SmoothStep(.84f, 1, Mathf.InverseLerp(0, .085f, strikeAge));
            float tail = .26f * Mathf.InverseLerp(.12f, CounterClawLife, strikeAge);
            float lane = index - 1;
            Vector2 side = Vector2.Perpendicular(strikeAim);
            for (int j = 0; j < line.Core.positionCount; j++)
            {
                float s = Mathf.Lerp(tail, head, j / (float)(line.Core.positionCount - 1));
                float curve = Mathf.Sin(s * Mathf.PI);
                float forward = Mathf.Lerp(.31f, .87f, s) + .12f * curve + .075f * lane;
                float lateral = Mathf.Lerp(-.19f, .14f, s) + .13f * curve + .155f * lane;
                Vector2 ground = strikeOrigin + (strikeAim * forward + side * lateral) * strikeReach;
                line.SetPoint(j, view.LiftPoint(ground, .49f + .20f * curve + .10f * lane));
            }
        }

        internal void Guard(Vector2 point, Vector2 aim, float progress, Color accent)
        {
            Vector2 side = Vector2.Perpendicular(aim);
            for (int i = 0; i < curls.Length; i++)
            {
                var line = curls[i];
                float start = 112 + i * 27 + progress * 33;
                float radius = .64f + i * .16f;
                ColorRibbon(line, i == 1 ? Ivory : accent, .79f + .22f * progress, .073f + progress * .050f);
                for (int j = 0; j < line.Core.positionCount; j++)
                {
                    float s = j / (float)(line.Core.positionCount - 1);
                    Vector2 circle = DemoArt.Direction(start + s * (95 + i * 16));
                    Vector2 offset = (aim * circle.x + side * circle.y) * radius;
                    line.SetPoint(j, view.LiftPoint(point + offset, .11f + i * .11f + s * (.22f + .16f * progress)));
                }
                line.Show(true);
            }
        }

        internal void StartMirage(Vector2 from, Vector2 echo, Vector2 real)
        {
            mirageOrigin = from;
            mirageEcho = echo;
            mirageReal = real;
            Mirage(0);
        }

        internal void Mirage(float progress)
        {
            float reveal = Mathf.InverseLerp(.20f, .64f, progress);
            for (int i = 0; i < curls.Length; i++)
            {
                var line = curls[i];
                Vector2 start = i == 1 ? mirageEcho : mirageOrigin;
                Vector2 bend = Vector2.Perpendicular((mirageReal - start).normalized) * (i == 2 ? -.55f : .56f);
                for (int j = 0; j < line.Core.positionCount; j++)
                {
                    float u = j / (float)(line.Core.positionCount - 1);
                    float s = Mathf.Lerp(reveal * .78f, 1, u);
                    float arch = Mathf.Sin(s * Mathf.PI);
                    Vector2 point = Vector2.Lerp(start, mirageReal, s) + bend * arch;
                    line.SetPoint(j, view.LiftPoint(point, .22f + arch * (.53f + i * .16f)));
                }
                ColorRibbon(line, i == 2 ? Ivory : Violet, .90f * (1 - reveal), .10f - reveal * .048f);
                line.Show(reveal < 1);
            }
        }

        internal void StartFire(int index, Color tint, float width = FireWidth)
        {
            ResetFire(index);
            fireTints[index] = tint;
            fireWidths[index] = width;
        }

        void ResetFire(int index)
        {
            fireFadeAges[index] = FireFade;
            fireCounts[index] = 0;
            fire[index].Show(false);
        }

        internal void Fire(int index, Vector2 point, float height)
        {
            Vector3 world = view.LiftPoint(point, height + .18f);
            int count = fireCounts[index];
            int expired = count == TrailSamples ? 1 : 0;
            while (expired < count && clock - fireTimes[index, expired] >= WakeDuration) expired++;
            if (expired > 0)
            {
                for (int j = expired; j < count; j++)
                {
                    fireSamples[index, j - expired] = fireSamples[index, j];
                    fireTimes[index, j - expired] = fireTimes[index, j];
                }
                count -= expired;
            }
            if (count == 0 || (fireSamples[index, count - 1] - world).sqrMagnitude >= .0036f)
            {
                fireSamples[index, count] = world;
                fireTimes[index, count++] = clock;
            }
            fireCounts[index] = count;
            var line = fire[index];
            line.Core.positionCount = line.Halo.positionCount = count;
            for (int j = 0; j < count; j++) line.SetPoint(j, fireSamples[index, j]);
            ColorRibbon(line, fireTints[index], .92f, fireWidths[index]);
            line.Show(count > 1);
        }

        internal void EndFire(int index) => fireFadeAges[index] = 0;

        internal void DrawRebirthCrest(Vector2 center, float radius, float progress, float opacity)
        {
            rebirthCrest.enabled = opacity > 0;
            rebirthCrest.widthMultiplier = Mathf.Lerp(.30f, .18f, progress);
            rebirthCrest.startColor = rebirthCrest.endColor = new Color(1, .32f, .09f, .72f * opacity);
            for (int i = 0; i < rebirthCrest.positionCount; i++)
            {
                float fraction = i / (float)rebirthCrest.positionCount;
                float angle = fraction * 2 * Mathf.PI;
                float flame = .5f + .5f * Mathf.Sin(angle * 13 - progress * 10 + .8f * Mathf.Sin(angle * 5));
                float crest = flame * flame;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                rebirthCrest.SetPosition(i, view.LiftPoint(center + direction * (radius - .07f - .23f * crest),
                    .06f + .34f * crest));
            }
        }

        internal void Tick(float dt)
        {
            clock += dt;
            if (strikeAge < StrikeDuration)
            {
                strikeAge = Mathf.Min(StrikeDuration, strikeAge + dt);
                DrawMainClaws();
                if (strikeStyle == StrikeStyle.Mirage)
                {
                    for (int i = 0; i < echoClaws.Length; i++) DrawEchoClaws(i);
                }
            }
            for (int i = 0; i < fire.Length; i++)
            {
                if (fireFadeAges[i] >= FireFade) continue;
                fireFadeAges[i] = Mathf.Min(FireFade, fireFadeAges[i] + dt);
                float opacity = 1 - fireFadeAges[i] / FireFade;
                if (!fire[i].Core.enabled) continue;
                ColorRibbon(fire[i], fireTints[i], opacity, fireWidths[i] * opacity);
                if (opacity <= 0) fire[i].Show(false);
            }
        }

        internal void ClearCurls()
        {
            foreach (var line in curls) line.Show(false);
        }

        internal void Clear()
        {
            ClearCurls();
            rebirthCrest.enabled = false;
            for (int i = 0; i < fire.Length; i++) ResetFire(i);
            strikeAge = StrikeDuration;
            foreach (var line in claws) line.Show(false);
            foreach (var line in echoClaws) line.Show(false);
            foreach (var line in echoAccents) line.Show(false);
        }

        internal void Destroy() => Object.Destroy(material);
    }
}

