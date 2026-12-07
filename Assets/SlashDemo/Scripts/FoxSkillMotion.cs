using UnityEngine;

namespace SlashDemo
{
    internal readonly struct FoxSkillPose
    {
        internal readonly Vector3 Body, Tails, Support;
        internal readonly Vector2 NearFore, FarFore, Rear, FarRear;
        internal readonly float Fade;

        internal FoxSkillPose(Vector3 body, Vector3 tails, Vector2 nearFore = default, Vector2 farFore = default,
            Vector2 rear = default, float fade = 0, Vector3 support = default, Vector2? farRear = null)
        {
            Body = body;
            Tails = tails;
            NearFore = nearFore;
            FarFore = farFore;
            Rear = rear;
            FarRear = farRear ?? rear * .82f;
            Fade = fade;
            Support = support;
        }

        internal FoxSkillPose BlendTo(FoxSkillPose target, float progress)
        {
            float t = Mathf.SmoothStep(0, 1, progress);
            return new FoxSkillPose(Vector3.LerpUnclamped(Body, target.Body, t), Vector3.LerpUnclamped(Tails, target.Tails, t),
                Vector2.LerpUnclamped(NearFore, target.NearFore, t), Vector2.LerpUnclamped(FarFore, target.FarFore, t),
                Vector2.LerpUnclamped(Rear, target.Rear, t), Mathf.LerpUnclamped(Fade, target.Fade, t),
                Vector3.LerpUnclamped(Support, target.Support, t), Vector2.LerpUnclamped(FarRear, target.FarRear, t));
        }
    }

    internal static class FoxSkillMotion
    {
        // Body channels are forward shift, lift and pitch. Paw offsets are in sprite space.
        // Support channels weight the near hind, near fore and far fore paw contacts.
        static readonly Vector3 OnHind = Vector3.right, OnLandingPaw = Vector3.up, OnFarFore = Vector3.forward;
        static readonly FoxSkillPose HopGather = new FoxSkillPose(new Vector3(-.19f, -.26f, 9), new Vector3(-9, 6, 12),
            new Vector2(-.10f, .04f), new Vector2(-.05f, .11f), new Vector2(.08f, -.03f), support: OnHind * .55f);
        static readonly FoxSkillPose HopAir = new FoxSkillPose(new Vector3(.05f, .57f, 1), new Vector3(-13, 4, -11),
            new Vector2(-.18f, .23f), new Vector2(-.12f, .19f), new Vector2(.12f, .11f), farRear: new Vector2(-.02f, .17f));
        static readonly FoxSkillPose HopLand = new FoxSkillPose(new Vector3(.14f, -.21f, -8), new Vector3(8, -6, -12),
            new Vector2(.08f, .005f), new Vector2(.14f, .045f), new Vector2(-.06f, .09f), support: OnLandingPaw * .68f);
        static readonly FoxSkillPose PounceReady = new FoxSkillPose(new Vector3(-.32f, -.28f, -1), new Vector3(-10, 8, 14),
            new Vector2(-.11f, .09f), new Vector2(-.09f, .13f), new Vector2(.10f, -.04f), support: OnHind * .47f);
        static readonly FoxSkillPose PounceRelease = new FoxSkillPose(new Vector3(.59f, .22f, -12), new Vector3(15, -7, -15),
            new Vector2(.22f, .10f), new Vector2(.18f, .035f), new Vector2(-.15f, .07f), farRear: new Vector2(-.10f, .13f));
        internal static readonly FoxSkillPose PounceLand = new FoxSkillPose(new Vector3(.27f, -.22f, -7), new Vector3(5, -5, -11),
            new Vector2(.12f, -.035f), new Vector2(.055f, .06f), new Vector2(-.08f, .08f), support: OnLandingPaw * .75f);

        static readonly FoxSkillPose SealGather = new FoxSkillPose(new Vector3(-.27f, -.12f, 11), new Vector3(-10, 10, 15),
            new Vector2(-.12f, .25f), new Vector2(.03f, -.02f), new Vector2(.07f, .025f), support: OnFarFore * .55f);
        static readonly FoxSkillPose SealRelease = new FoxSkillPose(new Vector3(.38f, .10f, -10), new Vector3(16, -6, -11),
            new Vector2(.21f, .15f), new Vector2(.025f, -.02f), new Vector2(-.08f, .02f), support: OnFarFore * .28f);
        static readonly FoxSkillPose SealTrack = new FoxSkillPose(new Vector3(.09f, -.04f, -3), new Vector3(6, -8, -4),
            new Vector2(.11f, .08f), new Vector2(.035f, -.02f), new Vector2(-.02f, .035f), support: OnFarFore * .55f);
        static readonly FoxSkillPose SealReach = new FoxSkillPose(new Vector3(.25f, .11f, 4), new Vector3(-4, 3, 8),
            new Vector2(.15f, .19f), new Vector2(.025f, .03f), new Vector2(-.055f, .02f), support: OnFarFore * .40f);
        static readonly FoxSkillPose SealReceive = new FoxSkillPose(new Vector3(-.24f, -.19f, 8), new Vector3(-13, 7, 11),
            new Vector2(-.10f, .15f), new Vector2(.015f, -.02f), new Vector2(.08f, .035f), support: OnHind * .44f);
        internal static readonly FoxSkillPose SealBrace = new FoxSkillPose(new Vector3(-.09f, -.16f, 2), new Vector3(-5, 3, 7),
            new Vector2(-.055f, .015f), new Vector2(.035f, .01f), new Vector2(.04f, .03f), support: OnFarFore * .55f);

        static readonly FoxSkillPose Ghost = new FoxSkillPose(new Vector3(-.12f, .39f, 12), new Vector3(-15, 5, 12),
            new Vector2(-.17f, .19f), new Vector2(-.07f, .14f), new Vector2(.11f, .14f), .76f);
        static readonly FoxSkillPose Arrive = new FoxSkillPose(new Vector3(-.20f, -.19f, -5), new Vector3(7, -4, -12),
            new Vector2(.07f, .02f), new Vector2(-.025f, .10f), new Vector2(.07f, .045f), support: OnLandingPaw * .57f);
        static readonly FoxSkillPose MirageGather = new FoxSkillPose(new Vector3(-.26f, -.17f, 3), new Vector3(-8, 11, 14),
            new Vector2(-.08f, .13f), new Vector2(-.09f, .07f), new Vector2(.085f, .02f), support: OnHind * .55f);
        static readonly FoxSkillPose MirageRelease = new FoxSkillPose(new Vector3(.49f, .31f, -12), new Vector3(15, -8, -14),
            new Vector2(.18f, .17f), new Vector2(.24f, .08f), new Vector2(-.14f, .12f), farRear: new Vector2(-.04f, .12f));
        internal static readonly FoxSkillPose MirageLand = new FoxSkillPose(new Vector3(.26f, -.17f, -5), new Vector3(6, -4, -10),
            new Vector2(.095f, .005f), new Vector2(.13f, .07f), new Vector2(-.09f, .08f), support: OnLandingPaw * .63f);

        static readonly FoxSkillPose Curled = new FoxSkillPose(new Vector3(-.22f, -.29f, -8), new Vector3(13, 8, -15),
            new Vector2(-.09f, .12f), new Vector2(-.08f, .09f), new Vector2(.075f, -.03f), support: OnHind * .49f);
        static readonly FoxSkillPose GuardPulse = new FoxSkillPose(new Vector3(-.27f, -.33f, -10), new Vector3(16, 3, -17),
            new Vector2(-.12f, .15f), new Vector2(-.04f, .085f), new Vector2(.09f, -.03f), support: OnHind * .49f);
        static readonly FoxSkillPose Flinch = new FoxSkillPose(new Vector3(-.35f, -.17f, 13), new Vector3(-12, 8, 15),
            new Vector2(-.17f, .19f), new Vector2(-.08f, .12f), new Vector2(.11f, -.04f), support: OnHind * .54f);
        static readonly FoxSkillPose CounterRelease = new FoxSkillPose(new Vector3(.59f, .12f, -12), new Vector3(17, -6, -16),
            new Vector2(.24f, .16f), new Vector2(.12f, .04f), new Vector2(-.10f, .05f), support: OnFarFore * .18f);
        internal static readonly FoxSkillPose CounterBrace = new FoxSkillPose(new Vector3(.25f, -.24f, -9), new Vector3(7, -7, -12),
            new Vector2(.12f, -.045f), new Vector2(.095f, .015f), new Vector2(-.07f, .07f), support: OnLandingPaw * .65f);
        internal static readonly FoxSkillPose GuardRise = new FoxSkillPose(new Vector3(-.06f, .06f, 5), new Vector3(-4, 5, 8),
            new Vector2(.06f, .11f), new Vector2(.035f, .04f), new Vector2(.045f, .04f), support: OnHind * .42f);

        static readonly FoxSkillPose Fan = new FoxSkillPose(new Vector3(-.17f, .04f, 7), new Vector3(16, -5, -17),
            new Vector2(-.09f, .11f), new Vector2(-.035f, .07f), new Vector2(.06f, -.02f), support: OnHind * .47f);
        static readonly FoxSkillPose FireGather = new FoxSkillPose(new Vector3(-.27f, -.23f, 10), new Vector3(18, 5, -17),
            new Vector2(-.11f, .055f), new Vector2(-.05f, .055f), new Vector2(.085f, .015f), support: OnHind * .42f);
        static readonly FoxSkillPose Whip = new FoxSkillPose(new Vector3(.25f, .13f, -6), new Vector3(-18, 10, 17),
            new Vector2(.13f, .065f), new Vector2(.055f, .12f), new Vector2(-.06f, .025f), support: OnFarFore * .29f);
        static readonly FoxSkillPose FireSettle = new FoxSkillPose(new Vector3(.10f, -.12f, -3), new Vector3(-7, 10, 12),
            new Vector2(.105f, -.005f), new Vector2(.025f, .065f), new Vector2(-.05f, .03f), support: OnLandingPaw * .53f);

        internal static FoxSkillPose SideHop(float progress)
        {
            if (progress < .22f) return default(FoxSkillPose).BlendTo(HopGather, progress / .22f);
            if (progress < .55f) return HopGather.BlendTo(HopAir, Mathf.InverseLerp(.22f, .55f, progress));
            return HopAir.BlendTo(HopLand, Mathf.InverseLerp(.55f, 1, progress));
        }

        internal static FoxSkillPose Pounce(float progress)
        {
            if (progress < .53f) return HopLand.BlendTo(PounceReady, progress / .53f);
            return PounceReady.BlendTo(PounceRelease, Mathf.InverseLerp(.68f, 1, progress));
        }

        internal static FoxSkillPose SealReady(float progress)
        {
            if (progress < .74f) return default(FoxSkillPose).BlendTo(SealGather, progress / .74f);
            return SealGather.BlendTo(SealRelease, Mathf.InverseLerp(.74f, 1, progress));
        }

        internal static FoxSkillPose SealThrow(float progress)
            => SealRelease.BlendTo(SealTrack, Mathf.InverseLerp(.12f, .77f, progress));

        internal static FoxSkillPose SealCatch(float progress)
        {
            if (progress < .60f) return SealTrack.BlendTo(SealReach, progress / .60f);
            return SealReach.BlendTo(SealReceive, Mathf.InverseLerp(.60f, 1, progress));
        }

        internal static FoxSkillPose Mirage(float progress)
        {
            if (progress < .39f) return Ghost.BlendTo(Arrive, progress / .39f);
            if (progress < .69f) return Arrive.BlendTo(MirageGather, Mathf.InverseLerp(.39f, .69f, progress));
            return MirageGather.BlendTo(MirageRelease, Mathf.InverseLerp(.69f, 1, progress));
        }

        internal static FoxSkillPose Feint(float age)
        {
            if (age < .24f) return default(FoxSkillPose).BlendTo(Curled, age / .24f);
            return Curled.BlendTo(GuardPulse, .5f - .5f * Mathf.Cos((age - .24f) * 12f));
        }

        internal static FoxSkillPose Counter(FoxSkillPose from, float progress)
        {
            if (progress < .44f) return from.BlendTo(Flinch, progress / .44f);
            return Flinch.BlendTo(CounterRelease, Mathf.InverseLerp(.59f, 1, progress));
        }

        internal static FoxSkillPose FireTell(float progress)
        {
            if (progress < .48f) return default(FoxSkillPose).BlendTo(Fan, progress / .48f);
            if (progress < .82f) return Fan.BlendTo(FireGather, Mathf.InverseLerp(.48f, .82f, progress));
            return FireGather.BlendTo(Whip, Mathf.InverseLerp(.82f, 1, progress));
        }

        internal static FoxSkillPose FireLaunch(float progress)
        {
            if (progress < .48f) return Whip.BlendTo(FireSettle, Mathf.InverseLerp(.07f, .48f, progress));
            return FireSettle.BlendTo(default, Mathf.InverseLerp(.48f, 1, progress));
        }

        internal static FoxSkillPose Recover(FoxSkillPose from, FoxSkillPose braced, float progress)
        {
            if (progress < .35f) return from.BlendTo(braced, progress / .35f);
            return braced.BlendTo(default, Mathf.InverseLerp(.35f, 1, progress));
        }
    }
}

