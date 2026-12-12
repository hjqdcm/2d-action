using System;
using System.Collections.Generic;

namespace SlashDemo
{
    public sealed class TechniqueStage
    {
        public readonly CultivationRealm realm;
        public readonly string name, effect;
        public TechniqueStage(CultivationRealm realm, string name, string effect)
        { this.realm = realm; this.name = name; this.effect = effect; }
    }

    public sealed class TechniqueDefinition
    {
        public readonly string id, name, focus, intent, activeName, activeEffect, cost;
        public readonly IReadOnlyList<TechniqueStage> stages;
        public TechniqueDefinition(string id, string name, string focus, string intent,
            string activeName, string activeEffect, string cost, params TechniqueStage[] stages)
        {
            this.id = id; this.name = name; this.focus = focus; this.intent = intent;
            this.activeName = activeName; this.activeEffect = activeEffect; this.cost = cost;
            this.stages = Array.AsReadOnly(stages);
        }
    }

    public static class TechniqueCatalog
    {
        public static readonly TechniqueDefinition FlowingCloud = new TechniqueDefinition(
            "flowing-cloud-sword", "流云剑诀", "连段", "以快打慢，连而不绝。",
            "流云疾斩", "消耗全部叠浪，向前突进并造成伤害，每层叠浪会额外增加伤害和突进距离，若消耗了五层叠浪，则会额外释放一次斩击，该斩击不会叠加叠浪层数。释放期间无敌，包含满层追加斩击，技能结束或取消后解除。该技能伤害视为普攻伤害。",
            "闪避扣除一层叠浪，最低为0层；受击打断连招，保留叠浪及其剩余时间；改用重击或传送时清空叠浪。普攻未命中不叠层、不刷新时间，叠浪到期后清空。",
            new TechniqueStage(CultivationRealm.QiRefining, "一式·叠浪", "每次普攻命中后会叠加一层叠浪，每层叠浪使普攻伤害提高8%、普攻移速提高3%，最多叠加5层，持续2秒，当叠浪层数为5层时，额外使普攻伤害提升20%。重击清空叠浪，闪避扣除1层叠浪。"),
            new TechniqueStage(CultivationRealm.FoundationEstablishment, "二式·起风", "每层叠浪会额外提升5%的普攻攻速。释放完流云疾斩后，首次达到满层叠浪时，减少1秒流云疾斩的冷却时间，每次释放仅触发一次。"),
            new TechniqueStage(CultivationRealm.GoldenCore, "三式·风舞", "第3段普攻后继续普攻可释放第4段旋风斩，前三段空挥也可衔接。旋风斩对周围360度的敌人各造成一次伤害，首次命中时叠加两层叠浪。"),
            new TechniqueStage(CultivationRealm.NascentSoul, "四式·剑潮", "旋风斩命中会额外释放一道剑气，剑气伤害视为普攻伤害，若剑气命中敌人，则会减少1秒流云疾斩的冷却时间。"));

        public static readonly TechniqueDefinition IronSword = new TechniqueDefinition(
            "black-iron-sword", "玄铁剑罡", "重击 / 蓄力", "以罡蓄势，择机松手。",
            "剑罡护体", $"3秒内蓄力不会被受击打断，受到的伤害减少{SlashTuningSettings.IronSwordSettings.DefaultBodyDamageReduction * 100:0}%，蓄力速度提升30%，重击伤害提升30%。不消耗罡气，冷却10秒。",
            "松手必定释放重击，罡气随重击清空；练气时冲刺取消蓄力，筑基起蓄力中冲刺会按当前进度立即释放重击。只可修习一本功法，切换时清空旧功法状态。",
            new TechniqueStage(CultivationRealm.QiRefining, "一式·蓄罡", "重击蓄力未满时可以提前释放重击。蓄力时会逐渐积累罡气，释放重击时会消耗全部罡气并根据消耗的罡气数提升伤害和剑气范围。"),
            new TechniqueStage(CultivationRealm.FoundationEstablishment, "二式·聚锋", "蓄力速度提升20%，以至少5层罡气释放时，剑气额外加宽30%。蓄力中使用冲刺时，可以立即释放重击，并消耗罡气触发对应的效果。"),
            new TechniqueStage(CultivationRealm.GoldenCore, "三式·裂地", "以至少5层罡气释放重击时，会沿剑气在地面上留下剑痕，持续1.5秒，每0.25秒对敌人造成一次该次重击伤害10%的伤害。"),
            new TechniqueStage(CultivationRealm.NascentSoul, "四式·万钧", "剑痕会在持续时间结束时炸开，造成该次重击伤害的50%；重击命中站在剑痕上的敌人时，伤害提升50%。"));

        public static IReadOnlyList<TechniqueDefinition> All { get; }
            = Array.AsReadOnly(new[] { FlowingCloud, IronSword });
        public static TechniqueDefinition Find(string id)
        {
            foreach (var technique in All) if (technique.id == id) return technique;
            return FlowingCloud;
        }
    }

    enum ScriptureArt
    {
        None,
        CloudDuration, CloudLastHit, CloudAttackSpeed, CloudMovement,
        CloudWhirlwindRange, CloudWhirlwindCooldown, CloudDoubleWave, CloudWaveHealing,
        IronCharge, IronDamage, IronWidth, IronGuard,
        IronScarDuration, IronScarTicks, IronStun, IronMarkedHit
    }

    sealed class ScriptureStudy
    {
        internal const float IronStunDuration = .20f, IronMarkedHitBonus = .50f;

        static readonly (ScriptureArt Art, string Name, string Description)[,] Options =
        {
            { (ScriptureArt.CloudDuration, "久", "叠浪持续时间由 2 秒延长至 3 秒。"), (ScriptureArt.CloudLastHit, "疾", "普攻最后一段命中时额外叠加 1 层叠浪。") },
            { (ScriptureArt.CloudAttackSpeed, "厉", "每层叠浪的攻速加成由 5% 提升至 8%。"), (ScriptureArt.CloudMovement, "韧", "叠浪满层时，移速额外提高 10%。") },
            { (ScriptureArt.CloudWhirlwindRange, "扩", "旋风斩半径提高 25%。"), (ScriptureArt.CloudWhirlwindCooldown, "续", "旋风斩首次命中时，流云疾斩冷却缩短 0.5 秒。") },
            { (ScriptureArt.CloudDoubleWave, "涌", "旋风斩命中后连续发出两道剑气。"), (ScriptureArt.CloudWaveHealing, "噬", "剑潮剑气命中时，回复该次实际伤害 10% 的生命。") },
            { (ScriptureArt.IronCharge, "凝", "重击蓄力速度提高 15%。"), (ScriptureArt.IronDamage, "锋", "重击剑气伤害提高 15%。") },
            { (ScriptureArt.IronWidth, "阔", "至少 5 层罡气时，重击剑气额外加宽 20%。"), (ScriptureArt.IronGuard, "固", "剑罡护体的减伤提高 10 个百分点。") },
            { (ScriptureArt.IronScarDuration, "留", "剑痕持续时间延长 0.5 秒。"), (ScriptureArt.IronScarTicks, "蚀", "剑痕每跳伤害由重击伤害的 10% 提升至 15%。") },
            { (ScriptureArt.IronStun, "震", $"满层蓄力的重击剑气命中时，晕眩敌人 {IronStunDuration:0.0} 秒。"),
              (ScriptureArt.IronMarkedHit, "合", $"重击命中剑痕上的敌人时，伤害加成由 50% 提升至 {50 + IronMarkedHitBonus * 100:0}%。") }
        };

        const int RealmCount = (int)CultivationRealm.NascentSoul + 1;
        readonly ScriptureArt[] selected = new ScriptureArt[RealmCount * 2];
        CultivationRealm highestRealm;
        internal int Resets { get; private set; }

        static int Row(TechniqueDefinition technique, CultivationRealm realm)
            => (int)realm + (technique == TechniqueCatalog.IronSword ? RealmCount : 0);

        internal static (ScriptureArt Art, string Name, string Description) Option(
            TechniqueDefinition technique, CultivationRealm realm, int index) => Options[Row(technique, realm), index];

        internal ScriptureArt Selected(TechniqueDefinition technique, CultivationRealm realm) => selected[Row(technique, realm)];

        internal bool CanChoose(TechniqueDefinition technique, CultivationRealm current, CultivationRealm realm, int index)
        {
            if ((int)realm < 0 || realm > CultivationRealm.NascentSoul || realm > current || index < 0 || index > 1) return false;
            var previous = Selected(technique, realm);
            return previous != Option(technique, realm, index).Art && (previous == ScriptureArt.None || Resets > 0);
        }

        internal bool TryChoose(TechniqueDefinition technique, CultivationRealm current, CultivationRealm realm, int index)
        {
            if (!CanChoose(technique, current, realm, index)) return false;
            int row = Row(technique, realm);
            if (selected[row] != ScriptureArt.None) Resets--;
            selected[row] = Options[row, index].Art;
            return true;
        }

        internal bool Has(TechniqueDefinition technique, CultivationRealm current, ScriptureArt art)
        {
            int offset = Row(technique, CultivationRealm.QiRefining);
            for (int i = 0; i <= (int)current; i++)
                if (selected[offset + i] == art) return true;
            return false;
        }

        internal void RecordRealm(CultivationRealm realm)
        {
            if (realm <= highestRealm) return;
            Resets += (int)realm - (int)highestRealm;
            highestRealm = realm;
        }

        internal void ClearSelections() => Array.Clear(selected, 0, selected.Length);

        internal void Reset()
        {
            ClearSelections();
            highestRealm = CultivationRealm.QiRefining;
            Resets = 0;
        }
    }

    public static class IronSwordRules
    {
        public const int MaxStacks = 6, EmpoweredStacks = 5;
        static readonly float[] Ranges = { 0.60f, 0.67f, 0.73f, 0.80f, 0.87f, 0.93f, 1 };
        public static int Stacks(float progress) => UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(
            UnityEngine.Mathf.Clamp01(progress) * MaxStacks + 0.00001f), 0, MaxStacks);
        public static float DamageMultiplier(int stacks)
        {
            int layers = Math.Max(0, Math.Min(stacks, MaxStacks));
            float multiplier = 0.20f + 0.135f * layers;
            return layers == MaxStacks ? multiplier * 1.35f : multiplier;
        }
        public static float RangeMultiplier(int stacks) => Ranges[Math.Max(0, Math.Min(stacks, MaxStacks))];
        public static float Recovery(int stacks) => 0.24f;
    }

    public static class FlowingCloudRules
    {
        public const float AttackSpeedPerStack = 0.05f, StackBonus = 0.08f, StackDuration = 2, ActiveCooldown = 6;
        public const float AttackMoveSpeedPerStack = 0.03f;
        public const float SwordTideCooldownReduction = 1;
        public const float RebuildCooldownReduction = 1;
        public const float FullStackDamageBonus = 0.20f;
        public const float RushDistance = 1.4f, RushDuration = 0.12f;
        public const int MaxStacks = 5, PursuitDamage = 48, DodgeStackCost = 1;
        public static int ActiveDamage(CultivationRealm realm) => 28 + 6 * (int)realm;
    }

    // One reward per completed active skill, independent of stack loss and individual attack sequences.
    public sealed class FlowingCloudRebuildReward
    {
        public bool Pending { get; private set; }
        public void Arm(CultivationRealm realm) => Pending = realm >= CultivationRealm.FoundationEstablishment;
        public void Clear() => Pending = false;
        public float OnStacksIncreased(int previous, int current, CultivationRealm realm, int maximum)
        {
            if (!Pending || realm < CultivationRealm.FoundationEstablishment
                || previous >= maximum || current < maximum) return 0;
            Pending = false;
            return FlowingCloudRules.RebuildCooldownReduction;
        }
    }

    // Hit-confirmed state, independent of frame rate, UI and the current enemy count.
    public sealed class FlowingCloudCombo
    {
        public int Stacks { get; private set; }
        public bool StrikeHit { get; private set; }
        public float StackUntil { get; private set; } = float.NegativeInfinity;
        float attackSpeed = FlowingCloudRules.AttackSpeedPerStack, bonus = FlowingCloudRules.StackBonus;
        internal float StackDuration { get; set; } = FlowingCloudRules.StackDuration;
        internal float ScriptureAttackSpeed { get; set; }
        internal float AttackSpeedPerStack => attackSpeed + ScriptureAttackSpeed;
        int maxStacks = FlowingCloudRules.MaxStacks;
        public void Configure(SlashTuningSettings.FlowingCloudSettings settings)
        {
            attackSpeed = settings.attackSpeedPerStack; bonus = settings.stackBonus; maxStacks = settings.maxStacks;
            Stacks = Math.Min(Stacks, maxStacks);
        }
        public void BeginStrike() { StrikeHit = false; }

        public float StackTimeLeft(float now) => Math.Max(0, StackUntil - now);
        public void ExpireStacks(float now)
        {
            if (now >= StackUntil) ClearStacks();
        }
        public void RefreshStacks(float now)
        {
            ExpireStacks(now);
            if (Stacks > 0) StackUntil = now + StackDuration;
        }
        public int ConsumeStacks(float now)
        {
            ExpireStacks(now);
            int consumed = Stacks;
            Clear();
            return consumed;
        }
        public void ApplyDodge(float now)
        {
            ExpireStacks(now);
            Stacks = Math.Max(0, Stacks - FlowingCloudRules.DodgeStackCost);
            if (Stacks == 0) ClearStacks();
            // Surviving layers keep their original deadline; dodging does not refresh the buff.
            ResetSequence();
        }
        void ClearStacks() { Stacks = 0; StackUntil = float.NegativeInfinity; }

        // Normal combo timing can restart the sequence while the two-second buff remains active.
        public void ResetSequence() { StrikeHit = false; }

        public float AttackSpeedMultiplier(CultivationRealm realm)
            => realm >= CultivationRealm.FoundationEstablishment ? 1 + AttackSpeedPerStack * Stacks : 1;

        public float AttackMoveSpeedMultiplier(CultivationRealm realm)
            => realm >= CultivationRealm.QiRefining ? 1 + FlowingCloudRules.AttackMoveSpeedPerStack * Stacks : 1;

        public float DamageMultiplier(CultivationRealm realm)
            => realm >= CultivationRealm.QiRefining
                ? 1 + bonus * Math.Min(Stacks, maxStacks)
                    + (Stacks == FlowingCloudRules.MaxStacks ? FlowingCloudRules.FullStackDamageBonus : 0) : 1;

        public bool RegisterHit(int segment, float now, CultivationRealm realm, int extraStacks = 0)
        {
            if (StrikeHit) return false;
            ExpireStacks(now);
            StrikeHit = true;
            int count = segment == 3 && realm >= CultivationRealm.GoldenCore ? 2 : 1;
            AddStacks(now, realm, count + extraStacks);
            return true;
        }

        // Projectile hit confirmation is independent of whichever sword strike is currently playing.
        public void RegisterSwordTideHit(float now, CultivationRealm realm)
        {
            ExpireStacks(now);
            AddStacks(now, realm, 1);
        }

        internal void GrantStacks(float now, CultivationRealm realm, int count)
        {
            ExpireStacks(now);
            AddStacks(now, realm, count);
        }

        void AddStacks(float now, CultivationRealm realm, int count)
        {
            if (realm >= CultivationRealm.QiRefining)
            {
                Stacks = Math.Min(Stacks + count, maxStacks);
                StackUntil = now + StackDuration;
            }
        }

        public int NextSegment(int previous, bool expired, CultivationRealm realm)
        {
            if (expired || previous < 0 || previous >= 3) return 0;
            if (previous == 2)
                return realm >= CultivationRealm.GoldenCore ? 3 : 0;
            return previous + 1;
        }

        // A miss cannot add layers or restart their timer; only the existing deadline can expire them.
        public void FinishStrike(float now) => ExpireStacks(now);
        public void Clear()
        {
            ClearStacks(); ResetSequence();
        }
    }
}
