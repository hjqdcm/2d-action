using System;
using SlashDemo;
using UnityEngine;

static class KineticChecks
{
    static int count;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        count++;
    }
    static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.00001f;
    static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsNaN(value.y)
        && !float.IsInfinity(value.x) && !float.IsInfinity(value.y);
    static void Main()
    {
        var first = SwordMotion.Defaults()[0];
        var combo = SwordMotion.Defaults();
        foreach (var cut in new[] { first, combo[1] })
        {
            Check(cut.damage == 24 && Near(cut.arc,117.5f) && Near(cut.reach,2)
                && Near(cut.duration,.29f) && Near(cut.windupRatio,.23f) && Near(cut.activeRatio,.39f)
                && Near(cut.knockback,5.5f) && Near(cut.bladeWidth,.1f), "diagonal attacks share mean settings");
            foreach (float sign in new[] { -1f, 1f })
            {
                bool Hit(float degrees, float distance) => SwordMotion.SweptHit(cut,0,1,Vector2.zero,Vector2.zero,
                    Vector2.right,DemoArt.Direction(sign*degrees)*distance,0,out _);
                Check(Hit(58,1.98f) && !Hit(61,1.98f) && !Hit(0,2.06f), "both diagonal arcs cover the same sector");
            }
        }
        for (int i = 0; i <= 100; i++)
        {
            float t = Mathf.Lerp(SwordMotion.SwingStart(first),first.windupRatio + first.activeRatio,i/100f);
            var a = SwordMotion.EvaluateAttack(first,t);
            var b = SwordMotion.EvaluateAttack(combo[1],t);
            Check(Near(a.tip.x,b.tip.x) && Near(a.tip.y,-b.tip.y) && Near(a.tip.magnitude,2)
                && a.grip == b.grip && Near(a.angle,-b.angle), "sword light follows mirrored samples at the same radius");
        }
        for (int i = 1; i < combo.Length; i++)
            foreach (float weight in new[] { 0f, .25f, .75f, 1f })
            {
                var finish = SwordMotion.EvaluateCombo(combo[i-1],1,0,weight);
                var start = SwordMotion.EvaluateCombo(combo[i],0,weight,0);
                Check(Vector2.Distance(finish.grip,start.grip)<.00001f && Vector2.Distance(finish.tip,start.tip)<.00001f
                    && Near(finish.handLift,start.handLift) && Near(finish.bladePitch,start.bladePitch)
                    && Near(finish.cutWeight,start.cutWeight) && Near(start.cutWeight,weight)
                    && Near(finish.cutTilt,start.cutTilt)
                    && Near(finish.sink,start.sink) && Near(finish.torsoTurn,start.torsoTurn)
                    && Near(finish.shoulderTurn,start.shoulderTurn), "queued cuts meet without snapping to idle");
            }
        var hipFrame = SwordMotion.Evaluate(first, 0.26f);
        Check(hipFrame.hipPhase > 0 && hipFrame.torsoPhase == 0 && hipFrame.shoulderPhase == 0
            && hipFrame.swordPhase == 0, "hip drive begins before torso in the first active phase");
        var torsoFrame = SwordMotion.Evaluate(first, 0.31f);
        Check(torsoFrame.hipPhase > torsoFrame.torsoPhase && torsoFrame.torsoPhase > 0
            && torsoFrame.shoulderPhase == 0 && torsoFrame.swordPhase == 0, "torso begins after hips before shoulders");
        var shoulderFrame = SwordMotion.Evaluate(first, 0.36f);
        Check(shoulderFrame.shoulderPhase > 0 && shoulderFrame.torsoPhase > shoulderFrame.shoulderPhase
            && shoulderFrame.swordPhase == 0, "shoulders begin before the sword");
        Check(SwordMotion.Evaluate(first, 0.42f).swordPhase > 0, "sword drive follows the body phases");

        var waist = new Vector2(0, 0.52f);
        foreach (var strike in SwordMotion.Defaults())
        {
            float stroke = strike.action == SwordAction.ReverseCleave ? -1 : 1;
            float endTime = strike.windupRatio + strike.activeRatio;
            var load = SwordMotion.Evaluate(strike, strike.windupRatio);
            var end = SwordMotion.Evaluate(strike, endTime);
            float expectedStart = strike.action == SwordAction.WideCleave ? 80 : stroke * 58.75f;
            Check(Near(load.angle, expectedStart) && Near(end.angle, -expectedStart),
                "the three attack arcs span 117.5, 117.5 and 160 degrees");
            Check(Near(load.bodyOffset.x, -0.06f) && Near(load.sink, -0.04f), "windup shifts hips back and sinks");
            Check(Near(load.torsoShear, -0.10f * stroke), "windup twists back around waist");
            Check(Near(end.bodyOffset.x, 0.08f) && Near(end.sink, -0.12f), "release drives hips forward and presses down");
            Check(Near(end.torsoShear, 0.16f * stroke), "release twists through the target");
            Check(Near(end.torsoTurn * stroke - 6, 7), "torso overshoots target by seven degrees");
            var settled = SwordMotion.Evaluate(strike, 1);
            Check(settled.bodyOffset == Vector2.zero && Near(settled.sink, 0) && Near(settled.torsoShear, 0)
                && Near(settled.shoulderShear, 0) && Near(settled.torsoTurn, 0) && Near(settled.shoulderTurn, 0),
                "all primary deformation returns exactly to rest");
            var rebound = SwordMotion.Evaluate(strike, endTime + (1 - endTime) * 0.4f);
            Check(Mathf.Abs(rebound.torsoTurn) < 6 && Mathf.Abs(rebound.shoulderTurn - rebound.torsoTurn) > 0.01f,
                "torso rebounds through target while shoulders follow later");

            foreach (float boundary in new[] { strike.windupRatio, SwordMotion.SwingStart(strike), endTime })
            {
                var before = SwordMotion.Evaluate(strike, boundary - 0.00001f);
                var after = SwordMotion.Evaluate(strike, boundary + 0.00001f);
                Check(Vector2.Distance(before.grip, after.grip) < 0.001f && Mathf.Abs(before.torsoTurn - after.torsoTurn) < 0.01f
                    && Mathf.Abs(before.sink - after.sink) < 0.001f,
                    "phase boundaries have no pose discontinuity");
            }
            for (int frame = 0; frame <= 100; frame++)
            {
                var pose = SwordMotion.Evaluate(strike, frame / 100f);
                Check(pose.hipPhase >= pose.torsoPhase && pose.torsoPhase >= pose.shoulderPhase
                    && pose.shoulderPhase >= pose.swordPhase, "power flows from hips through torso and shoulders to sword");
                for (int y = 0; y <= 20; y++)
                    for (int x = 0; x <= 10; x++)
                    {
                        var uv = new Vector2(x / 10f, y / 20f);
                        var point = new Vector3(uv.x - 0.5f, uv.y);
                        var deformed = HeroLayerMath.KineticDeform(point, uv, waist,
                            new Vector2(pose.bodyOffset.x, pose.sink), pose.torsoShear, pose.shoulderShear,
                            pose.torsoTurn, pose.shoulderTurn, 0);
                        Check(Finite(deformed), "all body layers remain finite throughout cuts");
                        if (y == 0) Check(Vector3.Distance(point, deformed) < 0.000001f, "feet stay planted during weight transfer");
                        if (frame == 100) Check(Vector3.Distance(point, deformed) < 0.000001f, "every vertex restores on recovery");
                    }
            }
            foreach (Vector2 facing in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down })
            {
                Check(SwordMotion.SweptHit(strike, 0, 1, Vector2.zero, Vector2.zero, facing, facing * 1.2f, 0.2f, out _),
                    "delayed blade still hits forward targets with shared collision pose");
                Check(!SwordMotion.SweptHit(strike, 0, 1, Vector2.zero, Vector2.zero, facing, -facing * 1.2f, 0.2f, out _),
                    "delayed blade excludes targets behind player");
                Check(!SwordMotion.SweptHit(strike, 0, SwordMotion.SwingStart(strike) - 0.001f,
                    Vector2.zero, Vector2.zero, facing, facing, 0.2f, out _), "body loading cannot damage before sword starts");
            }
        }
        var low = new Vector3(0, 0.6f);
        var high = new Vector3(0, 0.75f);
        var lowShear = HeroLayerMath.KineticDeform(low, new Vector2(0.5f, 0.6f), waist, Vector2.zero, 0.16f, 0.16f, 0, 0, 0);
        var highShear = HeroLayerMath.KineticDeform(high, new Vector2(0.5f, 0.75f), waist, Vector2.zero, 0.16f, 0.16f, 0, 0, 0);
        Check(Near(lowShear.x, 0.16f * (low.y - waist.y)) && Near(highShear.x, 0.16f * (high.y - waist.y)),
            "shear uses height relative to waist rather than whole-body translation");
        foreach (Vector2 uv in new[] { new Vector2(0.9f, 0.4f), new Vector2(0.9f, 0.9f) })
        {
            var point = new Vector3(uv.x - 0.5f, uv.y);
            var inherited = HeroLayerMath.KineticDeform(point, uv, waist, new Vector2(0.08f, -0.12f), 0.16f, 0.16f, 13, 13, 0);
            var dragged = HeroLayerMath.KineticDeform(point, uv, waist, new Vector2(0.08f, -0.12f), 0.16f, 0.16f, 13, 13, 0.02f);
            Check(Vector3.Distance(point, inherited) > 0.01f && Vector3.Distance(inherited, dragged) > 0.0001f,
                "hem and hair inherit torso deformation before their secondary drag");
        }
        foreach (float active in new[] { 0.15f, 0.3f, 0.55f })
        {
            var tuned = first.Clone();
            tuned.activeRatio = active;
            Check(SwordMotion.SwingStart(tuned) < tuned.windupRatio + active, "tuning always leaves a valid sword swing window");
        }
        var oldThird = SwordMotion.Defaults()[2];
        oldThird.arc = 190; oldThird.motionVersion = 4;
        SwordMotion.UpgradeLegacy(oldThird, 2);
        Check(oldThird.arc == 160 && oldThird.motionVersion == SwordMotion.MotionVersion, "discarded combo saves restore the default horizontal sweep");
        oldThird.arc = 170; oldThird.motionVersion = 5;
        SwordMotion.UpgradeLegacy(oldThird, 2);
        Check(oldThird.arc == 160, "previous third strike defaults migrate to 160 degrees");
        oldThird.arc = 150;
        SwordMotion.UpgradeLegacy(oldThird, 2);
        Check(oldThird.arc == 150, "newly tuned arcs survive repeated migration");
        var custom = SwordMotion.Defaults()[2]; custom.arc = 145; custom.motionVersion = 4;
        SwordMotion.UpgradeLegacy(custom, 2);
        Check(custom.arc == 145, "old custom arcs remain intact");
        var settings = new SlashTuningSettings();
        settings.strikes[0] = new SlashPlayer.Strike(22,2,90,.28f,5,SwordAction.Cleave,.24f,.38f,0,.10f) { motionVersion = 6 };
        settings.strikes[1] = new SlashPlayer.Strike(26,2,145,.30f,6,SwordAction.ReverseCleave,.22f,.40f,0,.10f) { motionVersion = 6 };
        settings.Validate(new SlashTuningSettings());
        Check(settings.strikes[0].damage == 24 && settings.strikes[1].damage == 24
            && Near(settings.strikes[0].arc,117.5f) && Near(settings.strikes[1].arc,117.5f), "old profiles average both cuts");
        settings.strikes[0].damage = 51;
        settings.strikes[0].arc = 133.5f;
        settings.Validate(new SlashTuningSettings());
        Check(settings.strikes[1].damage == 51 && Near(settings.strikes[1].arc,133.5f)
            && settings.strikes[1].action == SwordAction.ReverseCleave,"shared tuning propagates without averaging again");
        Check(settings.strikes[2].arc == 160, "tuning validation retains the synchronized finisher default");
        foreach (float arc in new[] { 30f, 110f, 160f, 170f })
        {
            var sweep = combo[2].Clone();
            sweep.arc = arc;
            Vector2 aim = DemoArt.Direction(38);
            for (int i = 0; i <= 40; i++)
            {
                float t = sweep.windupRatio + sweep.activeRatio * (i / 40f);
                var motion = SwordMotion.EvaluateCombo(sweep,t,1,0);
                var hit = SwordMotion.EvaluateAttack(sweep,t);
                Check(Near(motion.cutTilt,0) && Near(motion.cutWeight,1), "finish stays on a flat plane");
                Check(Near(motion.angle,hit.angle) && Near(hit.tip.magnitude,sweep.reach), "effect tracks hit radius and angle");
                if (i % 20 == 0) Check(Mathf.Abs(hit.angle - arc * (.5f - i / 40f)) < .001f, "symmetric forward sweep");
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 Point(float angle) => DemoArt.Direction(38 + side * angle) * (sweep.reach - .01f);
                bool Hits(float angle) => SwordMotion.SweptHit(sweep, 0, 1, Vector2.zero, Vector2.zero, aim, Point(angle), 0, out _);
                Check(Hits(0) && Hits(arc/2) && Hits(arc/4), "one long frame covers the full sector");
                Check(!Hits(arc/2 + 5) && !Hits(180), "outside and rear points stay clear");
            }
        }
        Console.WriteLine("KINETIC_PASS: " + count + " assertions");
    }
}
