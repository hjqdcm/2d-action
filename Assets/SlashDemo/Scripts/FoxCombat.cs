using UnityEngine;

namespace SlashDemo
{
    [DisallowMultipleComponent]
    sealed class FoxCombat : MonoBehaviour
    {
        enum Skill { SidePounce, Seal, Mirage, Feint, ReturningFire }
        enum State { Idle, Sidestep, Strike, Seal, Feint, FireTell, FireRelease, Recovery, ChangingLife }
        enum StrikeAction { Pounce, Mirage, Counter }

        const float PlayerRadius = .29f, SealRadius = .43f, FireRadius = .37f;
        const float SealWindup = .29f, SealOutSpeed = 14.8f, SealBackSpeed = 18.4f;
        const float SealRange = 7.32f, SealRangePerLife = .30f;
        const float SealOutDamage = .90f, SealBackDamage = 1.10f;
        internal const float FeintDuration = 2.10f;
        const float SidePounceCooldown = 2f;
        const float PounceCastRange = 7.8f, PounceForwardLeapBonus = .9f;
        const float FlankAdvance = .95f;
        const float MirageEchoSpread = .42f;
        const float OrbitRadius = 2.834f, OrbitReleaseTime = .24f;
        internal const float OrbitDuration = 6.1f, OrbitCooldown = 4f;
        const float CastDelay = 1.33f;
        internal const int FireCount = 3;
        internal const int MirageEchoCount = 2;
        public const float LifeChangeDuration = 1.15f;
        internal const float FirstRebirthRingRadius = 3.6f, FinalRebirthRingRadius = 5f;
        const float RebirthRingWindup = .38f, RebirthRingEnd = .96f, RebirthRingStart = .45f, RebirthRingHalfWidth = .28f;
        static readonly Vector2 PounceDiagonal = DemoArt.Direction(40);
        readonly float[] cooldowns = new float[5];
        readonly (Vector2 point, Vector2 facing)[] mirageEchoes = new (Vector2, Vector2)[MirageEchoCount];
        FoxDemon fox;
        SlashEnemy enemy;
        SlashArena arena;
        ObliqueActor actor;
        FoxAnimation animationMesh;
        FoxSkillEffects effects;
        Rigidbody2D body;
        WildernessNavigation navigation;
        State state;
        StrikeAction strikeAction;
        FoxSkillPose pose, strikeStart, recoveryPose, recoveryBrace;
        Vector2 aim = Vector2.right, origin, target, landing;
        Vector2 orbitAim, previousOrbitCenter, previousOrbitPlayer;
        Vector2 sealMuzzle, sealEnd, sealPreviousPlayer;
        Vector2 rebirthPreviousPlayer;
        float age, nextCast, strikeTime, strikeReach, strikeArc, strikeDamage, revealAt;
        float sealTurnTime, sealCatchTime, orbitAge;
        bool sealHitOut, sealHitBack, orbitActive;
        bool rebirthRingContact;
        int nextSkill = (int)Skill.Seal, flankSide = 1;

        internal bool Busy => HoldsPosition || orbitActive;
        internal bool HoldsPosition => state != State.Idle;
        internal float PursuitSpeedScale => orbitActive ? .52f : 1;
        internal bool IsChangingLife => state == State.ChangingLife;
        internal CombatBuffView? FeintBuff => state == State.Feint
            ? new CombatBuffView("fox-feint", "伏尾", 0, iconResource: "SlashDemo/FoxFeintIcon",
                description: fox.Life >= 2 ? "抵消伏尾期间的第一击并反击，使攻击者混乱 3 秒。" : "抵消伏尾期间的第一击并反击。",
                timeLeft: FeintDuration - age, duration: FeintDuration)
            : null;
        float Tempo => 1 - .09f * (fox.Life - 1);
        float OrbitSpeed => 360 / (1.95f * Tempo);
        float FlankWidth => 1.60f + .20f * (fox.Life - 1);
        float PounceReach => 3.05f + .12f * (fox.Life - 1);
        float RebirthRingRadius => fox.Life == FoxDemon.TotalLives ? FinalRebirthRingRadius : FirstRebirthRingRadius;

        internal FoxCombat Initialize(FoxDemon owner, SlashEnemy combatant, SlashArena world,
            ObliqueActor presentation, Rigidbody2D physicsBody, WildernessNavigation groundNavigation)
        {
            fox = owner;
            enemy = combatant;
            arena = world;
            actor = presentation;
            body = physicsBody;
            navigation = groundNavigation;
            animationMesh = GetComponent<FoxAnimation>();
            var sprite = transform.Find("Visual/Fox skin").GetComponent<SpriteRenderer>().sprite;
            effects = new FoxSkillEffects(world, transform, sprite, fox.Model);
            nextCast = Time.time + 1.1f;
            return this;
        }

        internal void Tick(float dt)
        {
            effects.Tick(dt);
            if (arena.Player == null || !arena.Player.IsAlive)
            {
                if (Busy) Stop();
                return;
            }
            Vector2 player = arena.Player.transform.position;
            bool wasOrbiting = orbitActive;
            if (state == State.Idle) TryCast(player);
            else TickAction(player, dt);
            if (wasOrbiting && orbitActive)
            {
                if (arena.Player.IsAlive) MoveOrbit(player, dt);
                else Stop();
            }
        }

        void TickAction(Vector2 player, float dt)
        {
            float previousAge = age;
            age += dt;
            switch (state)
            {
                case State.Sidestep:
                    float hop = Mathf.Clamp01(age / (.30f * Tempo));
                    Present(FoxSkillMotion.SideHop(hop));
                    effects.Sidestep(body.position, (landing - origin).normalized, hop);
                    if (hop >= 1)
                    {
                        effects.LandSidestep(body.position);
                        StartStrike(StrikeAction.Pounce, target, .44f, PounceReach, 68, 1.05f);
                    }
                    break;
                case State.Strike:
                    float pounce = Mathf.Clamp01(age / strikeTime);
                    Present(StrikePose(pounce));
                    if (strikeAction == StrikeAction.Mirage) effects.PresentMirage(pounce);
                    if (revealAt > 0 && age >= revealAt)
                    {
                        effects.Arc(origin, aim, strikeReach, strikeArc);
                        for (int i = 0; i < mirageEchoes.Length; i++)
                        {
                            var (point, facing) = mirageEchoes[i];
                            effects.EchoArc(i, point, facing, strikeReach, strikeArc);
                        }
                        effects.RevealMirage();
                        revealAt = 0;
                    }
                    effects.ChargeBite(origin, aim, pounce, strikeAction == StrikeAction.Mirage);
                    if (pounce >= 1) Strike(player);
                    break;
                case State.Seal:
                    TickSeal(player, previousAge);
                    break;
                case State.Feint:
                    float curl = Mathf.Clamp01(age / .24f);
                    Present(FoxSkillMotion.Feint(age));
                    effects.Guard(body.position, aim, curl, age, fox.Life >= 2);
                    if (age >= FeintDuration) Recover(FoxSkillMotion.GuardRise);
                    break;
                case State.FireTell:
                    float kindle = Mathf.Clamp01(age / (.72f * Tempo));
                    Present(FoxSkillMotion.FireTell(kindle));
                    GatherOrbit(kindle);
                    if (kindle >= 1)
                    {
                        state = State.FireRelease;
                        age = 0;
                        orbitActive = true;
                        orbitAge = 0;
                        previousOrbitCenter = transform.position;
                        previousOrbitPlayer = player;
                        effects.ReleaseOrbit(orbitAim);
                        nextCast = Time.time + CastDelay * Tempo;
                    }
                    break;
                case State.FireRelease:
                    if (age < OrbitReleaseTime) Present(FoxSkillMotion.FireLaunch(age / OrbitReleaseTime));
                    else FinishAction();
                    break;
                case State.Recovery:
                    float settle = Mathf.Clamp01(age / (.46f * Tempo));
                    Present(FoxSkillMotion.Recover(recoveryPose, recoveryBrace, settle));
                    if (settle >= 1) FinishAction();
                    break;
                case State.ChangingLife:
                    float rebirth = Mathf.Clamp01(age / LifeChangeDuration);
                    float lift = Mathf.Sin(rebirth * Mathf.PI);
                    if (fox.Model != null) fox.Model.Rebirth = lift;
                    else actor.SetPose(Vector2.zero, lift * .36f, 0);
                    effects.Reform(body.position, rebirth, FoxDemon.TotalLives - fox.Life + 1);
                    TickRebirthRing(player, previousAge);
                    if (!arena.Player.IsAlive) { Stop(); break; }
                    if (rebirth >= 1)
                    {
                        state = State.Idle;
                        effects.Clear();
                        actor.SetPose(Vector2.zero, 0, 0);
                    }
                    break;
            }
        }

        void FinishAction()
        {
            state = State.Idle;
            pose = default;
            animationMesh.ClearSkillPose();
        }

        void TryCast(Vector2 player)
        {
            float now = Time.time;
            if (now < nextCast) return;
            const int first = (int)Skill.Seal;
            int limit = fox.Life == 1 ? (int)Skill.ReturningFire : cooldowns.Length;
            int count = limit - first;
            for (int i = 0; i < count; i++)
            {
                int index = first + (nextSkill - first + i) % count;
                if (now < cooldowns[index] || !TryStart((Skill)index, player)) continue;
                if (index != (int)Skill.ReturningFire)
                    cooldowns[index] = now + (index == (int)Skill.Feint ? 8.5f : 6.7f) * Tempo;
                nextSkill = index + 1 < limit ? index + 1 : first;
                return;
            }
            int pounce = (int)Skill.SidePounce;
            if (now >= cooldowns[pounce] && TryStart(Skill.SidePounce, player))
            {
                cooldowns[pounce] = now + SidePounceCooldown;
                return;
            }
            nextCast = now + .16f;
        }

        bool TryStart(Skill skill, Vector2 player)
        {
            Vector2 delta = player - body.position;
            float distance = delta.magnitude;
            switch (skill)
            {
                case Skill.SidePounce:
                    if (distance < 1.8f || distance > PounceCastRange || !TryPounceLeap(player, delta / distance, distance, out landing)) return false;
                    Begin(State.Sidestep, delta);
                    target = player;
                    effects.StartSidestep(origin);
                    return true;
                case Skill.Seal:
                    return StartSeal(player, delta, distance);
                case Skill.Mirage:
                    return TryStartMirage(player, delta, distance);
                case Skill.Feint:
                    if (distance > 2.9f) return false;
                    Begin(State.Feint, delta);
                    effects.Guard(body.position, aim, 0, 0, fox.Life >= 2);
                    return true;
                case Skill.ReturningFire:
                    if (orbitActive) return false;
                    Begin(State.FireTell, delta);
                    orbitAim = aim;
                    GatherOrbit(0);
                    return true;
                default:
                    return false;
            }
        }

        bool TryStartMirage(Vector2 player, Vector2 delta, float distance)
        {
            if (distance < 1.75f || distance > 4.5f || !TryFlank(player, flankSide, out var real)
                || !TryFlank(player, -flankSide, out var sideEcho) || Vector2.Distance(real, sideEcho) < 1.4f) return false;

            float reach = fox.Life == 3 ? 3.60f : 3.45f;
            Vector2 forward = delta / distance;
            Vector2 lateral = Vector2.Perpendicular(forward) * flankSide;
            Vector2 rearEcho = SpreadMirageEcho(body.position, -forward, player, reach);
            sideEcho = SpreadMirageEcho(sideEcho, -lateral, player, reach);

            body.position = real;
            transform.position = real;
            if (orbitActive) RecenterOrbit(real);
            navigation.InvalidateRoute();
            flankSide = -flankSide;
            mirageEchoes[0] = (rearEcho, (player - rearEcho).normalized);
            mirageEchoes[1] = (sideEcho, (player - sideEcho).normalized);
            StartStrike(StrikeAction.Mirage, player, .85f, reach, 78, 1.12f, .30f);
            effects.Mirage(rearEcho, sideEcho, real, player);
            return true;
        }

        Vector2 SpreadMirageEcho(Vector2 point, Vector2 direction, Vector2 player, float reach)
        {
            Vector2 wider = point + direction * MirageEchoSpread;
            float hitRange = reach + PlayerRadius;
            if (Vector2.Distance(point, player) <= hitRange && Vector2.Distance(wider, player) > hitRange)
                return point;
            return navigation.Walkable(wider) && navigation.Clear(point, wider) && navigation.Clear(wider, player)
                ? wider : point;
        }

        bool TryPounceLeap(Vector2 player, Vector2 forward, float distance, out Vector2 point)
        {
            float maxSideLeap = 2 * new Vector2(FlankAdvance, FlankWidth).magnitude;
            float clearance = enemy.Radius + PlayerRadius + .12f;
            float forwardLeap = Mathf.Min(maxSideLeap + PounceForwardLeapBonus, distance - clearance);
            if (distance > PounceReach && TryPounceLanding(player, forward, forwardLeap, clearance, out point)) return true;

            Vector2 advance = forward * PounceDiagonal.x;
            Vector2 lateral = Vector2.Perpendicular(forward) * (PounceDiagonal.y * flankSide);
            if (TryPounceLanding(player, advance + lateral, maxSideLeap, clearance, out point))
            {
                flankSide = -flankSide;
                return true;
            }
            if (TryPounceLanding(player, advance - lateral, maxSideLeap, clearance, out point)) return true;
            return TryPounceLanding(player, forward, forwardLeap, clearance, out point);
        }

        bool TryPounceLanding(Vector2 player, Vector2 direction, float distance, float clearance, out Vector2 point)
        {
            Vector2 start = body.position;
            Vector2 displacement = navigation.ConstrainVelocity(direction * distance, 1, false);
            point = start + displacement;
            if (!navigation.Walkable(point)) point = start + direction * Mathf.Max(0, displacement.magnitude - .12f);
            return (point - start).sqrMagnitude >= .55f * .55f && navigation.Walkable(point)
                && SwordMotion.DistanceToBlade(player, start, point, out _) >= clearance - .001f
                && Vector2.Distance(point, player) <= PounceReach + PlayerRadius && navigation.Clear(point, player);
        }

        bool TryFlank(Vector2 player, int side, out Vector2 point)
        {
            Vector2 start = body.position;
            Vector2 forward = (player - start).normalized;
            Vector2 lateral = Vector2.Perpendicular(forward) * side;
            point = start + forward * FlankAdvance + lateral * FlankWidth;
            return Vector2.Distance(point, player) >= enemy.Radius + PlayerRadius + .12f
                && navigation.Walkable(point) && navigation.Clear(start, point);
        }

        void Begin(State cast, Vector2 direction)
        {
            state = cast;
            age = 0;
            body.linearVelocity = Vector2.zero;
            origin = body.position;
            if (direction.sqrMagnitude > .001f) aim = direction.normalized;
            animationMesh.Face(aim);
        }

        void Present(FoxSkillPose frame)
        {
            pose = frame;
            animationMesh.SetSkillPose(frame, aim);
        }

        FoxSkillPose StrikePose(float progress) => strikeAction switch
        {
            StrikeAction.Mirage => FoxSkillMotion.Mirage(progress),
            StrikeAction.Counter => FoxSkillMotion.Counter(strikeStart, progress),
            _ => FoxSkillMotion.Pounce(progress)
        };

        void StartStrike(StrikeAction action, Vector2 position, float delay, float reach, float arc, float damageScale, float reveal = 0)
        {
            Begin(State.Strike, position - body.position);
            strikeAction = action;
            strikeStart = pose;
            strikeTime = delay * Tempo;
            strikeReach = reach;
            strikeArc = arc;
            strikeDamage = damageScale;
            revealAt = reveal * Tempo;
            Present(StrikePose(0));
            if (revealAt == 0) effects.Arc(origin, aim, reach, arc, emphasize: action == StrikeAction.Pounce);
        }

        void Strike(Vector2 player)
        {
            var (style, brace) = strikeAction switch
            {
                StrikeAction.Mirage => (FoxSkillTrails.StrikeStyle.Mirage, FoxSkillMotion.MirageLand),
                StrikeAction.Counter => (FoxSkillTrails.StrikeStyle.Counter, FoxSkillMotion.CounterBrace),
                _ => (FoxSkillTrails.StrikeStyle.Pounce, FoxSkillMotion.PounceLand)
            };
            effects.Bite(origin, aim, strikeReach, strikeArc, style);
            float hitMultiplier = HitsStrike(origin, aim, player) ? 1 : 0;
            Vector2 hitDirection = aim;
            if (strikeAction == StrikeAction.Mirage)
            {
                for (int i = 0; i < mirageEchoes.Length; i++)
                {
                    var (point, facing) = mirageEchoes[i];
                    effects.EchoBite(i, point, facing, strikeReach);
                    if (!HitsStrike(point, facing, player)) continue;
                    if (hitMultiplier == 0) hitDirection = facing;
                    hitMultiplier += .5f;
                }
            }
            // Resolve simultaneous contacts together so the first hit's brief invulnerability cannot cancel the rest.
            if (hitMultiplier > 0) Damage(strikeDamage * hitMultiplier, hitDirection);
            Recover(brace);
        }

        bool HitsStrike(Vector2 point, Vector2 facing, Vector2 player)
            => SlashPlayer.InsideArc(point, facing, player, strikeReach, strikeArc, PlayerRadius)
                && navigation.Clear(point, player);

        internal bool TryGuardHit(SlashPlayer attacker)
        {
            if (state != State.Feint) return false;
            if (fox.Life >= 2 && attacker != null && attacker.IsAlive) attacker.ApplyConfusion();

            if (arena.Player != null && arena.Player.IsAlive)
            {
                effects.ClearTelegraphs();
                StartStrike(StrikeAction.Counter, arena.Player.transform.position, .53f, fox.Life == 3 ? 3.85f : 3.50f, 115, 1.24f);
                effects.TriggerCounter(origin, aim);
            }
            else Stop();
            return true;
        }

        bool StartSeal(Vector2 player, Vector2 delta, float distance)
        {
            float range = SealRange + SealRangePerLife * (fox.Life - 1);
            if (distance < .9f || distance > range) return false;
            Vector2 direction = delta / distance;
            float reach = navigation.ProjectileReach(body.position, direction, range, SealRadius);
            if (distance > reach + SealRadius + PlayerRadius || reach <= 1.1f) return false;
            Begin(State.Seal, direction);
            sealMuzzle = origin + aim * .91f;
            sealEnd = origin + aim * reach;
            sealPreviousPlayer = player;
            sealHitOut = sealHitBack = false;
            float flight = reach - .91f;
            sealTurnTime = (SealWindup + flight / SealOutSpeed) * Tempo;
            sealCatchTime = sealTurnTime + (flight / SealBackSpeed) * Tempo;
            Present(FoxSkillMotion.SealReady(0));
            effects.ChargeSeal(sealMuzzle, sealEnd, aim, 0);
            return true;
        }

        void TickSeal(Vector2 player, float previousAge)
        {
            float release = SealWindup * Tempo;
            if (age < release)
            {
                float progress = age / release;
                Present(FoxSkillMotion.SealReady(progress));
                effects.ChargeSeal(sealMuzzle, sealEnd, aim, progress);
                sealPreviousPlayer = player;
                return;
            }
            if (previousAge < release) effects.ReleaseSeal(sealMuzzle, aim);
            if ((player - sealPreviousPlayer).sqrMagnitude > 16) sealPreviousPlayer = player;
            if (!sealHitOut) sealHitOut = SweepSeal(player, previousAge, release, sealTurnTime, false);
            if (age >= sealTurnTime && previousAge < sealTurnTime) effects.TurnSeal(sealEnd, -aim);
            if (!sealHitBack && arena.Player.IsAlive)
                sealHitBack = SweepSeal(player, previousAge, sealTurnTime, sealCatchTime, true);
            sealPreviousPlayer = player;

            bool returning = age >= sealTurnTime;
            if (returning)
            {
                float progress = Mathf.InverseLerp(sealTurnTime, sealCatchTime, age);
                Present(FoxSkillMotion.SealCatch(progress));
                effects.MoveSeal(Vector2.LerpUnclamped(sealEnd, sealMuzzle, progress), -aim, sealMuzzle, true);
            }
            else
            {
                Present(FoxSkillMotion.SealThrow(Mathf.InverseLerp(release, sealTurnTime, age)));
                effects.MoveSeal(Vector2.LerpUnclamped(sealMuzzle, sealEnd, Mathf.InverseLerp(release, sealTurnTime, age)), aim, sealMuzzle, false);
            }

            if (age < sealCatchTime && arena.Player.IsAlive) return;
            if (age >= sealCatchTime) effects.CatchSeal(sealMuzzle, -aim);
            effects.EndSeal();
            Recover(FoxSkillMotion.SealBrace);
        }

        bool SweepSeal(Vector2 player, float previousAge, float legStart, float legEnd, bool returning)
        {
            float fromTime = Mathf.Max(previousAge, legStart);
            float toTime = Mathf.Min(age, legEnd);
            if (fromTime >= toTime) return false;
            Vector2 start = returning ? sealEnd : sealMuzzle;
            Vector2 end = returning ? sealMuzzle : sealEnd;
            Vector2 from = Vector2.LerpUnclamped(start, end, Mathf.InverseLerp(legStart, legEnd, fromTime));
            Vector2 to = Vector2.LerpUnclamped(start, end, Mathf.InverseLerp(legStart, legEnd, toTime));
            Vector2 fromPlayer = Vector2.LerpUnclamped(sealPreviousPlayer, player, Mathf.InverseLerp(previousAge, age, fromTime));
            Vector2 toPlayer = Vector2.LerpUnclamped(sealPreviousPlayer, player, Mathf.InverseLerp(previousAge, age, toTime));
            if (SwordMotion.DistanceToBlade(Vector2.zero, from - fromPlayer, to - toPlayer, out _) > SealRadius + PlayerRadius)
                return false;
            Vector2 direction = returning ? -aim : aim;
            float scale = returning ? SealBackDamage : SealOutDamage;
            int damage = Mathf.Max(1, Mathf.RoundToInt(enemy.damage * scale));
            return arena.Player.TakeDamage(damage, direction, this);
        }

        Vector2 OrbitOffset(int index, float time)
        {
            Vector2 phase = DemoArt.Direction(50 + index * (360f / FireCount) + time * OrbitSpeed);
            return (orbitAim * phase.x + Vector2.Perpendicular(orbitAim) * phase.y) * OrbitRadius;
        }

        void GatherOrbit(float progress)
        {
            Vector2 center = transform.position;
            for (int i = 0; i < FireCount; i++)
                effects.GatherOrbitFlame(i, center, orbitAim, center + OrbitOffset(i, 0), FireRadius, progress);
        }

        void RecenterOrbit(Vector2 center)
        {
            effects.ShiftOrbit(center - previousOrbitCenter);
            previousOrbitCenter = center;
        }

        void MoveOrbit(Vector2 player, float dt)
        {
            Vector2 center = transform.position;
            float start = orbitAge;
            orbitAge = Mathf.Min(start + dt, OrbitDuration);
            float portion = Mathf.InverseLerp(start, start + dt, orbitAge);
            if ((center - previousOrbitCenter).sqrMagnitude > 16) RecenterOrbit(center);
            Vector2 fromCenter = previousOrbitCenter;
            Vector2 fromPlayer = (player - previousOrbitPlayer).sqrMagnitude > 16 ? player : previousOrbitPlayer;
            Vector2 toCenter = Vector2.LerpUnclamped(fromCenter, center, portion);
            Vector2 toPlayer = Vector2.LerpUnclamped(fromPlayer, player, portion);
            Vector2 playerFrom = fromPlayer - fromCenter, playerTo = toPlayer - toCenter;
            bool damaged = false;
            for (int i = 0; i < FireCount; i++)
            {
                Vector2 point = toCenter + OrbitOffset(i, orbitAge);
                effects.OrbitFlame(i, point, FireRadius);
                if (!damaged && TouchesOrbit(i, start, orbitAge, playerFrom, playerTo, out var away))
                    damaged = Damage(.93f, away);
            }
            previousOrbitCenter = center;
            previousOrbitPlayer = player;
            if (orbitAge >= OrbitDuration || !arena.Player.IsAlive)
            {
                FinishOrbit();
                effects.EndOrbit(toCenter);
            }
        }

        void FinishOrbit()
        {
            orbitActive = false;
            cooldowns[(int)Skill.ReturningFire] = Time.time + OrbitCooldown;
        }

        bool TouchesOrbit(int index, float start, float end, Vector2 fromPlayer, Vector2 toPlayer, out Vector2 away)
        {
            // Subdivide the arc so a dropped frame still tests the rotating flames rather than their long chords.
            int steps = Mathf.Max(1, Mathf.CeilToInt((end - start) * OrbitSpeed / 8));
            Vector2 previous = OrbitOffset(index, start) - fromPlayer;
            for (int step = 1; step <= steps; step++)
            {
                float fraction = step / (float)steps;
                Vector2 player = Vector2.LerpUnclamped(fromPlayer, toPlayer, fraction);
                Vector2 relative = OrbitOffset(index, Mathf.LerpUnclamped(start, end, fraction)) - player;
                if (SwordMotion.DistanceToBlade(Vector2.zero, previous, relative, out var closest) <= FireRadius + PlayerRadius)
                {
                    away = closest.sqrMagnitude > .0001f ? -closest.normalized : player.normalized;
                    return true;
                }
                previous = relative;
            }
            away = Vector2.zero;
            return false;
        }

        bool Damage(float scale, Vector2 direction)
            => arena.Player.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(enemy.damage * scale)), direction);

        internal void FixedTick(float dt)
        {
            body.linearVelocity = Vector2.zero;
            if (state != State.Sidestep) return;
            Vector2 displacement = landing - body.position;
            float left = Mathf.Max(dt, .30f * Tempo - age);
            body.linearVelocity = navigation.ConstrainVelocity(displacement / left, dt, false);
        }

        void Recover(FoxSkillPose brace)
        {
            recoveryPose = pose;
            recoveryBrace = brace;
            Begin(State.Recovery, aim);
            effects.ClearTelegraphs();
            nextCast = Time.time + CastDelay * Tempo;
        }

        internal void ChangeLife()
        {
            Stop();
            navigation.InvalidateRoute();
            System.Array.Clear(cooldowns, 0, cooldowns.Length);
            nextSkill = (int)Skill.ReturningFire;
            Begin(State.ChangingLife, aim);
            nextCast = Time.time + LifeChangeDuration + .15f;
            rebirthRingContact = false;
            rebirthPreviousPlayer = arena.Player != null ? (Vector2)arena.Player.transform.position : origin;
            effects.Reform(origin, 0, FoxDemon.TotalLives - fox.Life + 1);
            effects.WarnRebirthFire(origin, RebirthRingRadius, 0);
            effects.Puff(origin, 22);
        }

        void TickRebirthRing(Vector2 player, float previousAge)
        {
            if (age < RebirthRingWindup)
            {
                effects.WarnRebirthFire(origin, RebirthRingRadius, age / RebirthRingWindup);
                rebirthPreviousPlayer = player;
                return;
            }

            if (previousAge < RebirthRingWindup) effects.ReleaseRebirthFire(origin, RebirthRingStart);
            float progress = Mathf.InverseLerp(RebirthRingWindup, RebirthRingEnd, age);
            float radius = Mathf.Lerp(RebirthRingStart, RebirthRingRadius, progress);
            effects.DrawRebirthFire(origin, radius, progress, 1 - Mathf.InverseLerp(RebirthRingEnd, LifeChangeDuration, age));

            float fromAge = Mathf.Max(previousAge, RebirthRingWindup);
            float toAge = Mathf.Min(age, RebirthRingEnd);
            if (!rebirthRingContact && toAge >= fromAge)
            {
                Vector2 previousPlayer = (player - rebirthPreviousPlayer).sqrMagnitude > 16 ? player : rebirthPreviousPlayer;
                Vector2 from = Vector2.Lerp(previousPlayer, player, Mathf.InverseLerp(previousAge, age, fromAge)) - origin;
                Vector2 to = Vector2.Lerp(previousPlayer, player, Mathf.InverseLerp(previousAge, age, toAge)) - origin;
                float fromRadius = Mathf.Lerp(RebirthRingStart, RebirthRingRadius, Mathf.InverseLerp(RebirthRingWindup, RebirthRingEnd, fromAge));
                rebirthRingContact = TouchesRebirthRing(from, to, fromRadius, radius);
                if (rebirthRingContact) Damage(1, to.sqrMagnitude > .0001f ? to.normalized : aim);
            }
            rebirthPreviousPlayer = player;
        }

        static bool TouchesRebirthRing(Vector2 from, Vector2 to, float fromRadius, float toRadius)
        {
            const float padding = RebirthRingHalfWidth + PlayerRadius;
            float fromGap = from.magnitude - fromRadius, toGap = to.magnitude - toRadius;
            if (Mathf.Max(fromGap, toGap) < -padding) return false;
            if (Mathf.Min(fromGap, toGap) <= padding) return true;

            // Both samples are outside. A fast sideways dash can still cross the outer edge between them.
            Vector2 travel = to - from;
            float expansion = toRadius - fromRadius;
            float curvature = travel.sqrMagnitude - expansion * expansion;
            if (curvature <= 0) return false;
            float outerRadius = fromRadius + padding;
            float t = Mathf.Clamp01((outerRadius * expansion - Vector2.Dot(from, travel)) / curvature);
            float edge = outerRadius + expansion * t;
            return (from + travel * t).sqrMagnitude <= edge * edge;
        }

        internal void Stop()
        {
            state = State.Idle;
            if (orbitActive) FinishOrbit();
            pose = strikeStart = recoveryPose = recoveryBrace = default;
            if (animationMesh != null) animationMesh.ClearSkillPose();
            if (body != null) body.linearVelocity = Vector2.zero;
            if (actor != null) actor.SetPose(Vector2.zero, 0, 0);
            effects?.Clear();
        }

        void OnDisable() => Stop();
        void OnDestroy() => effects?.Destroy();
    }
}

