using UnityEngine;

namespace SlashDemo
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class SlashEnemy : MonoBehaviour
    {
        const double TrainingIdleSeconds = 5;

        public bool trainingDummy;
        public int maxHealth = 60;
        public float moveSpeed = 1.9f;
        double treasureSlowUntil;
        double stunnedUntil;
        float treasureSlow;
        internal float EffectiveMoveSpeed => moveSpeed * (Time.timeAsDouble < treasureSlowUntil ? 1 - treasureSlow : 1);
        internal void ApplyTreasureSlow(float amount)
        {
            treasureSlow = amount;
            treasureSlowUntil = Time.timeAsDouble + 2;
        }
        public float windupTime = 0.58f;
        public int damage = 12;
        public float attackRange = 1.15f;
        public bool rockBear;
        public int Health { get; private set; }
        public bool Alive => Health > 0;
        internal bool CanTakeHit => Alive && (apeCombat == null || !apeCombat.IsAirborne)
            && foxCombat?.IsChangingLife != true
            && finalBoss?.IsTransitionInvulnerable != true;
        internal bool IsStunned => Time.timeAsDouble < stunnedUntil;
        public bool IsChasing => Alive && !trainingDummy && !IsStunned && foxCombat?.HoldsPosition != true && (bearCombat?.IsChasing ?? snakeCombat?.IsChasing
            ?? apeCombat?.IsChasing ?? cultivator?.IsChasing ?? finalBoss?.IsChasing ?? phase == Phase.Chase);
        CircleCollider2D hitCircle;
        public float Radius => (hitCircle ? hitCircle : hitCircle = GetComponent<CircleCollider2D>()).radius;
        internal Vector2 BodyPosition => body.position;

        internal void Stun(float duration)
        {
            if (!Alive || foxCombat?.IsChangingLife == true) return;
            stunnedUntil = System.Math.Max(stunnedUntil, Time.timeAsDouble + duration);
            body.linearVelocity = Vector2.zero;
            if (foxCombat?.Busy == true) foxCombat.Stop();
        }

        enum Phase { Chase, Windup, Recover, Dead }
        Phase phase;
        SlashArena arena;
        Rigidbody2D body;
        Transform visual, warning;
        ObliqueActor presentation;
        WildernessNavigation navigation;
        SpriteRenderer[] sprites;
        Color[] colors;
        Vector2 lockedAim;
        float timer, flash;
        float deathAge;
        const float DeathDuration = 0.26f;
        internal float DeathProgress => Mathf.Clamp01(deathAge / DeathDuration);
        internal float HitFlash => Alive ? Mathf.Clamp01(flash * 10) : 0;
        int baseHealth;
        float baseSpeed;
        BearDemon bear;
        BearCombat bearCombat;
        SnakeDemon snake;
        SnakeCombat snakeCombat;
        ApeDemon ape;
        ApeCombat apeCombat;
        FoxDemon fox;
        FoxCombat foxCombat;
        AscensionCultivator cultivator;
        EvilCultivatorBoss finalBoss;
        CultivatorRig cultivatorRig;
        long trainingDamage;
        double trainingFirstHit, trainingLastHit;

        void Awake()
        {
            arena = GetComponentInParent<SlashArena>();
            body = GetComponent<Rigidbody2D>();
            bear = GetComponent<BearDemon>();
            snake = GetComponent<SnakeDemon>();
            ape = GetComponent<ApeDemon>();
            fox = GetComponent<FoxDemon>();
            navigation = GetComponent<WildernessNavigation>();
            cultivator = GetComponent<AscensionCultivator>();
            finalBoss = GetComponent<EvilCultivatorBoss>();
            cultivatorRig = (CultivatorRig)finalBoss?.Model ?? cultivator?.Model;
            visual = transform.Find("Visual");
            Health = maxHealth;
            presentation = GetComponent<ObliqueActor>();
            if (presentation == null) presentation = gameObject.AddComponent<ObliqueActor>();
            presentation.Initialize(arena, trainingDummy);
            warning = presentation.GroundWarning;
            if (warning != null)
            {
                float baseWidth = rockBear || snake != null || ape != null ? DemoArt.BeastAttackWarningBaseWidth : .045f;
                foreach (var line in warning.GetComponentsInChildren<LineRenderer>(true))
                    DemoArt.StyleAttackWarning(line, baseWidth);
            }
            sprites = visual.GetComponentsInChildren<SpriteRenderer>();
            colors = new Color[sprites.Length];
            for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;
            if (warning != null) warning.gameObject.SetActive(false);
            if (rockBear)
            {
                bearCombat = GetComponent<BearCombat>();
                if (bearCombat == null) bearCombat = gameObject.AddComponent<BearCombat>();
                bearCombat.Initialize(this, arena, presentation, warning);
            }
            if (snake != null)
            {
                snakeCombat = GetComponent<SnakeCombat>();
                if (snakeCombat == null) snakeCombat = gameObject.AddComponent<SnakeCombat>();
                snakeCombat.Initialize(this, arena, presentation, warning);
            }
            if (ape != null)
            {
                apeCombat = GetComponent<ApeCombat>();
                if (apeCombat == null) apeCombat = gameObject.AddComponent<ApeCombat>();
                apeCombat.Initialize(this, arena, presentation, warning);
            }
            if (fox != null)
                foxCombat = gameObject.AddComponent<FoxCombat>().Initialize(fox, this, arena, presentation, body, navigation);
            if (cultivator != null) cultivator.InitializeCombat(arena, presentation, warning);
            if (finalBoss != null) finalBoss.InitializeCombat(arena, presentation, warning);
        }

        void Update()
        {
            if (arena.Paused || Time.deltaTime <= 0) return;
            if (!Alive)
            {
                deathAge += Time.deltaTime;
                float t = Mathf.Clamp01(deathAge / DeathDuration);
                for (int i = 0; i < sprites.Length; i++)
                {
                    Color color = colors[i];
                    color.a *= (1 - t) * (1 - t);
                    sprites[i].color = color;
                }
                presentation.SetPose(Vector2.zero, 0, t * -25);
                cultivatorRig?.Death(t);
                if (fox != null && fox.Model != null) fox.Model.DeathProgress = t;
                presentation.SetDeathProgress(t);
                if (t >= 1) Destroy(gameObject);
                return;
            }
            flash = Mathf.Max(0, flash - Time.deltaTime);
            cultivatorRig?.Flash(flash * 10);
            if (fox != null && fox.Model != null) fox.Model.Flash = flash * 10;
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i].color = flash > 0 ? Color.white : colors[i];
                sprites[i].sortingOrder = i;
            }
            if (IsStunned) return;
            timer -= Time.deltaTime;
            if (bearCombat != null) { bearCombat.Tick(Time.deltaTime); return; }
            if (snakeCombat != null) { snakeCombat.Tick(Time.deltaTime); return; }
            if (apeCombat != null) { apeCombat.Tick(Time.deltaTime); return; }
            if (cultivator != null) { cultivator.Tick(Time.deltaTime); return; }
            if (finalBoss != null) { finalBoss.Tick(Time.deltaTime); return; }
            if (foxCombat != null) { foxCombat.Tick(Time.deltaTime); return; }
            if (trainingDummy || arena.Player == null || !arena.Player.IsAlive) return;
            Vector2 toPlayer = arena.Player.transform.position - transform.position;
            if (phase == Phase.Recover)
            {
                float recover = phase == Phase.Recover ? Mathf.Clamp01(timer / 0.75f) : 0;
                presentation.SetPose(lockedAim * (0.15f * recover), 0, -8 * recover * lockedAim.x);
                if (timer <= 0) { phase = Phase.Chase; presentation.SetPose(Vector2.zero, 0, 0); }
                return;
            }
            if (phase == Phase.Windup)
            {
                float t = Mathf.Clamp01(1 - timer / windupTime);
                presentation.SetPose(-lockedAim * (0.10f * t), -0.035f * t, 7 * t * lockedAim.x);
                warning.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, t) * (attackRange / 1.15f);
                if (timer <= 0)
                {
                    warning.gameObject.SetActive(false);
                    if (SlashPlayer.InsideArc(transform.position, lockedAim, arena.Player.transform.position, attackRange, 105, 0.29f))
                        arena.Player.TakeDamage(damage, toPlayer.normalized);
                    arena.Effects.Burst((Vector2)transform.position + lockedAim * 0.65f, DemoArt.Red, 5, 0.5f);
                    if (rockBear) arena.Effects.Burst((Vector2)transform.position + lockedAim * 0.9f, DemoArt.Gold, 12, 0.8f);
                    phase = Phase.Recover;
                    timer = 0.75f;
                    presentation.SetPose(lockedAim * 0.15f, 0, -8 * lockedAim.x);
                }
            }
            else if (toPlayer.magnitude <= attackRange)
            {
                phase = Phase.Windup;
                timer = windupTime;
                lockedAim = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Vector2.right;
                warning.gameObject.SetActive(true);
                warning.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(lockedAim.y, lockedAim.x) * Mathf.Rad2Deg);
            }
            else presentation.SetPose(Vector2.zero, 0, 0);
        }

        void FixedUpdate()
        {
            if (!Alive || IsStunned || arena == null || arena.Paused) { body.linearVelocity = Vector2.zero; return; }
            if (bearCombat != null) { bearCombat.FixedTick(Vector2.zero); return; }
            if (cultivator != null) { cultivator.FixedTick(Time.fixedDeltaTime); return; }
            if (finalBoss != null) { finalBoss.FixedTick(Time.fixedDeltaTime); return; }
            if (foxCombat?.HoldsPosition == true) { foxCombat.FixedTick(Time.fixedDeltaTime); return; }
            Vector2 velocity = Vector2.zero;
            if (IsChasing && arena.Player != null && arena.Player.IsAlive)
            {
                Vector2 toward = ((Vector2)arena.Player.transform.position - body.position).normalized;
                if (bear != null) toward = bear.ChaseDirection(body.position, arena.Player.transform.position);
                if (navigation != null) toward = navigation.ChaseDirection(body.position, arena.Player.transform.position);
                Vector2 separation = Vector2.zero;
                for (int i = 0; i < arena.Enemies.Count; i++)
                {
                    var other = arena.Enemies[i];
                    if (other == this || other == null || !other.Alive || (other.apeCombat != null && other.apeCombat.IsAirborne)) continue;
                    Vector2 away = body.position - (Vector2)other.transform.position;
                    float gap = snake != null || ape != null ? Radius + other.Radius + .65f : 1.1f;
                    if (away.magnitude < gap && away.sqrMagnitude > 0.001f) separation += away.normalized * (gap - away.magnitude);
                }
                velocity += (toward + separation * 1.8f).normalized * (EffectiveMoveSpeed * (foxCombat?.PursuitSpeedScale ?? 1));
            }
            body.linearVelocity = navigation != null ? navigation.ConstrainVelocity(velocity, Time.fixedDeltaTime) : velocity;
        }

        public void TakeHit(int amount, Vector2 direction, float force, bool heavy = false, bool interrupt = true, bool critical = false,
            SlashPlayer attacker = null)
            => TryTakeHit(amount, direction, force, heavy, interrupt, critical, attacker);

        internal bool TryTakeHit(int amount, Vector2 direction, float force, bool heavy = false, bool interrupt = true,
            bool critical = false, SlashPlayer attacker = null)
            => TryTakeHitAndGetHealthLost(amount, direction, force, out _, heavy, interrupt, critical, attacker);

        internal bool TryTakeHitAndGetHealthLost(int amount, Vector2 direction, float force, out int healthLost,
            bool heavy = false, bool interrupt = true, bool critical = false, SlashPlayer attacker = null)
        {
            healthLost = 0;
            if (!CanTakeHit) return false;
            if (amount > 0 && foxCombat?.TryGuardHit(attacker) == true)
            {
                arena.Effects.Number(transform.position, "格挡", DemoArt.Gold);
                return false;
            }
            if (amount > 0 && cultivator != null) amount = cultivator.MitigateHit(amount);
            int previousHealth = Health;
            int remaining = Mathf.Max(0, Health - amount);
            if (remaining == 0 && foxCombat != null && fox.AdvanceLife())
            {
                healthLost = previousHealth;
                maxHealth = Health = fox.LifeHealth;
                flash = 0;
                stunnedUntil = 0;
                foxCombat.ChangeLife();
                return true;
            }
            Health = finalBoss?.LimitHealthForTransition(remaining) ?? remaining;
            healthLost = Mathf.Max(0, previousHealth - Health);
            if (trainingDummy && healthLost > 0)
                RecordTrainingHit(healthLost, Time.timeAsDouble);
            flash = 0.10f;
            // All enemies take damage without resetting attacks, poses or movement.
            // Keep force/interrupt arguments compatible with existing sword and skill callers.
            if (amount > 0)
                arena.Effects.DamageImpact(presentation, direction, DemoArt.Gold, heavy, !Alive);
            arena.Effects.Number(transform.position, critical ? $"暴击 {amount}" : amount.ToString(),
                critical || amount >= 40 ? DemoArt.Gold : Color.white);
            arena.Effects.PlayHit(heavy, !Alive);
            arena.CameraRig.Punch(heavy || !Alive ? 1 : .35f);
            if (Alive)
            {
                if (amount > 0)
                {
                    cultivator?.OnSurvivedHit();
                    finalBoss?.AdvanceBloodSaberStage();
                }
                return true;
            }
            if (warning != null) warning.gameObject.SetActive(false);
            phase = Phase.Dead;
            if (bearCombat != null) bearCombat.Stop();
            if (snakeCombat != null) snakeCombat.Stop();
            if (apeCombat != null) apeCombat.Stop();
            if (foxCombat != null) foxCombat.Stop();
            if (cultivator != null) cultivator.Stop();
            if (finalBoss != null) finalBoss.Stop();
            GetComponent<Collider2D>().enabled = false;
            body.linearVelocity = Vector2.zero;
            arena.Effects.Burst(transform.position, DemoArt.Gold, 18, 1.2f);
            arena.EnemyKilled(this);
            deathAge = 0;
            presentation.SetDeathProgress(0);
            return true;
        }

        void RecordTrainingHit(int damageDealt, double now)
        {
            if (trainingDamage == 0 || TrainingSessionExpired(now))
            {
                trainingDamage = 0;
                trainingFirstHit = now;
            }
            trainingDamage += damageDealt;
            trainingLastHit = now;
        }

        internal (long totalDamage, double dps) GetTrainingStats(double now)
        {
            if (trainingDamage == 0 || TrainingSessionExpired(now)) return default;
            double duration = System.Math.Max(1, trainingLastHit - trainingFirstHit);
            return (trainingDamage, trainingDamage / duration);
        }

        bool TrainingSessionExpired(double now) => now - trainingLastHit >= TrainingIdleSeconds;

        internal bool TrySpendHealth(int amount)
        {
            if (amount <= 0 || amount >= Health) return false;
            Health -= amount;
            return true;
        }

        internal void Heal(int amount)
        {
            if (Alive && amount > 0) Health = Mathf.Min(maxHealth, Health + amount);
        }

        public void ApplyTuning(SlashTuningSettings settings)
        {
            if (fox != null) { fox.ApplyAttackTuning(settings); return; }
            // Record each enemy's wave-scaled baseline once, rather than multiplying it repeatedly.
            if (baseHealth == 0) { baseHealth = maxHealth; baseSpeed = moveSpeed; }
            int nextMax = cultivator != null ? cultivator.TunedMaxHealth(settings)
                : trainingDummy ? settings.dummyHealth : Mathf.Max(1, Mathf.RoundToInt(baseHealth * settings.enemyHealthMultiplier));
            if (Health > 0 && maxHealth != nextMax)
                Health = Mathf.Clamp(Mathf.RoundToInt(Health / (float)Mathf.Max(1, maxHealth) * nextMax), 1, nextMax);
            maxHealth = nextMax;
            moveSpeed = snake != null ? settings.moveSpeed * SnakeDemon.MoveSpeedScale
                : ape != null ? settings.moveSpeed * ApeDemon.MoveSpeedScale : baseSpeed * settings.enemySpeedMultiplier;
            if (cultivator != null) { cultivator.ApplyAttackTuning(settings); return; }
            if (finalBoss != null) { finalBoss.ApplyAttackTuning(settings); return; }
            windupTime = settings.enemyWindup * (rockBear ? 1.45f : snake != null ? SnakeDemon.WindupScale : ape != null ? ApeDemon.WindupScale : 1);
            damage = snake != null ? SnakeDemon.BaseDamage : ape != null ? ApeDemon.BaseDamage : settings.enemyDamage;
            attackRange = settings.enemyRange * (rockBear ? BearDemon.RangeScale : snake != null ? SnakeDemon.RangeScale : ape != null ? ApeDemon.RangeScale : 1);
        }
    }
}
