using System.Collections.Generic;
using UnityEngine;

namespace SlashDemo
{
    sealed class FoxPendant
    {
        const float EchoDuration = 2, Reach = 3.2f, PounceDuration = .2f;
        internal const float Cooldown = 3f;
        const float ImpactPadding = .38f, ClawDuration = .24f;
        static readonly Color EchoColor = new Color(1, .35f, .30f, .54f);
        static readonly Color ClawColor = new Color(1, .29f, .17f);
        readonly SlashPlayer owner;
        readonly SlashArena arena;
        readonly Transform root;
        readonly SpriteRenderer echo;
        readonly LineRenderer[] claws = new LineRenderer[3];
        readonly List<RaycastHit2D> sightHits = new List<RaycastHit2D>();
        Vector2 origin, destination, facing;
        SlashEnemy target;
        float echoLeft, pounceLeft, cooldownLeft, clawLeft;
        int damage;

        internal FoxPendant(SlashPlayer player, SlashArena world)
        {
            owner = player;
            arena = world;
            root = new GameObject("Fox pendant effects").transform;
            root.SetParent(arena.Effects.transform, false);
            echo = new GameObject("Fox pendant afterimage").AddComponent<SpriteRenderer>();
            echo.transform.SetParent(root, false);
            echo.sprite = FoxDemon.CreateSprite(FoxDemon.LoadArt(), 1.52f);
            echo.sharedMaterial = DemoArt.Material;
            echo.enabled = false;
            for (int i = 0; i < claws.Length; i++)
            {
                var claw = DemoArt.Line("Fox pendant claw " + i, root, new Vector3[17], ClawColor, .10f, 5979 + i);
                claw.useWorldSpace = true;
                claw.widthCurve = new AnimationCurve(new Keyframe(0, .08f), new Keyframe(.5f, 1), new Keyframe(1, .12f));
                claw.enabled = false;
                claws[i] = claw;
            }
        }

        internal void LeaveAfterimage(Vector2 point, Vector2 direction)
        {
            if (cooldownLeft > 0) return;
            origin = point;
            facing = direction;
            echoLeft = EchoDuration;
            ShowEcho(origin, 0, EchoColor);
        }

        internal void TryPounce(SlashEnemy enemy, int baseDamage)
        {
            if (echoLeft <= 0) return;
            Vector2 point = enemy.transform.position;
            Vector2 delta = point - origin;
            if (delta.sqrMagnitude > Reach * Reach || !ClearPath(origin, point)) return;

            if (delta.sqrMagnitude > .0001f) facing = delta.normalized;
            destination = point;
            target = enemy;
            damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * .5f));
            echoLeft = 0;
            pounceLeft = PounceDuration;
            cooldownLeft = Cooldown;
        }

        internal void Advance(float dt)
        {
            cooldownLeft = Mathf.Max(0, cooldownLeft - dt);
            if (clawLeft > 0)
            {
                clawLeft = Mathf.Max(0, clawLeft - dt);
                DrawClaws();
            }
            if (echoLeft > 0)
            {
                echoLeft = Mathf.Max(0, echoLeft - dt);
                Color tint = EchoColor;
                tint.a *= Mathf.Clamp01(echoLeft / .28f);
                ShowEcho(origin, 0, tint);
                echo.enabled = echoLeft > 0;
            }
            if (pounceLeft <= 0) return;
            pounceLeft = Mathf.Max(0, pounceLeft - dt);
            if (pounceLeft > 0)
            {
                float progress = 1 - pounceLeft / PounceDuration;
                Vector2 end = Vector2.MoveTowards(destination, origin, .40f);
                Vector2 point = Vector2.Lerp(origin, end, progress * progress);
                Color tint = Color.Lerp(EchoColor, new Color(1, .69f, .49f, .83f), progress);
                ShowEcho(point, .24f * Mathf.Sin(progress * Mathf.PI), tint);
                return;
            }

            echo.enabled = false;
            clawLeft = ClawDuration;
            DrawClaws();
            arena.Effects.Burst(destination, ClawColor, 8, .48f);
            var enemy = target;
            target = null;
            if (enemy == null || !enemy.CanTakeHit) return;
            Vector2 position = enemy.transform.position;
            float hitRadius = enemy.Radius + ImpactPadding;
            if ((position - destination).sqrMagnitude <= hitRadius * hitRadius && ClearPath(origin, position))
                enemy.TryTakeHit(damage, facing, 0, interrupt: false, attacker: owner);
        }

        bool ClearPath(Vector2 start, Vector2 end)
        {
            Physics2D.Linecast(start, end, new ContactFilter2D { useTriggers = false }, sightHits);
            foreach (var hit in sightHits)
                if (hit.collider.attachedRigidbody == null) return false;
            return true;
        }

        void ShowEcho(Vector2 point, float lift, Color tint)
        {
            var view = arena.View;
            echo.transform.SetPositionAndRotation(view.LiftPoint(point, lift) + Vector3.back * .035f, view.Rotation);
            echo.transform.localScale = Vector3.one * view.characterScale;
            echo.flipX = facing.x < 0;
            echo.sortingOrder = ObliqueProjection.DepthOrder(point.y) + 1;
            echo.color = tint;
            echo.enabled = true;
        }

        void DrawClaws()
        {
            float opacity = clawLeft / ClawDuration;
            Vector2 side = Vector2.Perpendicular(facing);
            for (int i = 0; i < claws.Length; i++)
            {
                var claw = claws[i];
                claw.enabled = clawLeft > 0;
                if (!claw.enabled) continue;
                claw.widthMultiplier = (.09f + .018f * i) * Mathf.Lerp(.6f, 1, opacity);
                claw.startColor = new Color(1, .17f, .09f, opacity * .38f);
                claw.endColor = new Color(1, .82f, .60f, opacity);
                for (int j = 0; j < claw.positionCount; j++)
                {
                    float t = j / (float)(claw.positionCount - 1);
                    float curve = Mathf.Sin(t * Mathf.PI);
                    Vector2 point = destination + facing * ((curve - .55f) * .9f - .19f * i)
                        + side * Mathf.Lerp(-.78f, .71f, t);
                    claw.SetPosition(j, arena.View.LiftPoint(point, .30f + .12f * i + .22f * curve));
                }
            }
        }

        internal void Clear()
        {
            echoLeft = pounceLeft = clawLeft = 0;
            target = null;
            if (echo != null) echo.enabled = false;
            foreach (var claw in claws)
                if (claw != null) claw.enabled = false;
        }

        internal void Dispose()
        {
            if (echo != null) Object.Destroy(echo.sprite);
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
