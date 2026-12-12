using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlashDemo
{
    internal sealed class SectPlazaVisit
    {
        internal enum Disposition { Positive, Mixed, Negative }

        internal enum Effect
        {
            Heal, GainStones, GainPill, SpendHealthForPill, Wager, Leave, OpenChest,
            SpendStones, SpendHealth, BattleEffect, OfferPill, CraftWithBluePill, SellBluePill, SpendServiceVisit,
            RunStats, RaiseMaxHealth, LoseMaxHealth, GainTreasure, BloodTreasure, TradeTreasure, SellTreasure,
            TestMedicine, BuyPill, SpendFortuneForTreasure, SellFortune
        }

        internal readonly struct Option
        {
            internal readonly string Name, Detail, Pill;
            internal readonly Effect Effect;
            internal readonly int Amount;
            internal readonly SectPlazaBattleEffects.Modifier Modifier;
            internal readonly (AlchemyStat Stat, float Change)[] Stats;
            internal readonly string[] Treasures;
            internal readonly AlchemyQuality TreasureQuality;

            internal Option(string name, string detail, Effect effect, int amount = 0, string pill = null,
                SectPlazaBattleEffects.Modifier modifier = SectPlazaBattleEffects.Modifier.None,
                (AlchemyStat, float)[] stats = null, string[] treasures = null,
                AlchemyQuality treasureQuality = AlchemyQuality.White)
            {
                Name = name;
                Detail = detail;
                Effect = effect;
                Amount = amount;
                Pill = pill;
                Modifier = modifier;
                Stats = stats;
                Treasures = treasures;
                TreasureQuality = treasureQuality;
            }

            internal bool RequiresPill => Effect is Effect.OfferPill or Effect.CraftWithBluePill or Effect.SellBluePill;
            internal bool AcceptsPill(AlchemyEntry pill) => Effect == Effect.OfferPill || pill.Quality == AlchemyQuality.Blue;
            internal bool AcceptsTreasure(AlchemyEntry treasure)
                => treasure.Quality == AlchemyQuality.White || (Effect == Effect.SellTreasure && treasure.Quality == AlchemyQuality.Blue);
        }

        internal sealed class Event
        {
            internal readonly string Npc, Art, Title, Text;
            internal readonly Option[] Options;
            internal readonly Disposition Kind;
            internal readonly bool OncePerRun;

            internal Event(Disposition kind, string npc, string art, string title, string text, params Option[] options)
                : this(kind, npc, art, title, text, false, options) { }

            internal Event(Disposition kind, string npc, string art, string title, string text, bool oncePerRun, params Option[] options)
            {
                Npc = npc;
                Art = art;
                Title = title;
                Text = text;
                Options = options;
                Kind = kind;
                OncePerRun = oncePerRun;
            }
        }

        internal sealed class Npc
        {
            internal const float InteractionRadius = 1.55f;
            internal readonly Event Story;
            internal readonly Sprite Portrait;
            internal readonly Sprite WorldSprite;
            internal Transform Ground, Visual;
            internal bool Completed;

            internal Npc(Event story)
            {
                Story = story;
                Portrait = Resources.Load<Sprite>("SlashDemo/SectNPCs/" + story.Art + "-v1");
                if (Portrait == null) throw new InvalidOperationException("Missing sect NPC portrait: " + story.Art);
                WorldSprite = Resources.Load<Sprite>("SlashDemo/SectNPCs/World/" + story.Art + "-v1");
                if (WorldSprite == null) throw new InvalidOperationException("Missing sect NPC world sprite: " + story.Art);
            }

            internal void Spawn(TravelMapEnvironment map, Vector2 point)
            {
                Ground = new GameObject(Story.Npc).transform;
                Ground.SetParent(map.transform, false);
                Ground.localPosition = map.Definition.Ground(point.x, point.y);
                DemoArt.Shape("NPC shadow", Ground, "Disk", Vector2.zero, new Vector2(1.15f, .70f),
                    new Color(.07f, .10f, .09f, .48f), -87);
                Visual = new GameObject("场景形象").transform;
                Visual.SetParent(Ground, false);
                var renderer = Visual.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = WorldSprite;
                renderer.sharedMaterial = DemoArt.Material;
                renderer.sortingOrder = ObliqueProjection.DepthOrder(Ground.position.y);
            }

            internal void FaceCamera(ObliqueView view)
            {
                // Imports normalize the visible figure to one unit and anchor it between its feet.
                const float bodyHeight = 1.36f;
                Visual.localRotation = view.Rotation;
                Visual.localScale = Vector3.one * (bodyHeight * view.characterScale);
            }
        }

        internal const int WagerWinPercent = 60;
        internal const int WagerProfit = 30;
        static readonly Event[] Pool =
        {
            new Event(Disposition.Positive, "宗门医师", "SectHealer", "廊下温药",
                "医师把一只温热的药碗往桌边推了推。\n「刚给巡山弟子熬的，多了一碗。若赶路，就带颗丹走。」",
                new Option("趁热喝下", "立即回复最大气血的 25%", Effect.Heal, 25),
                new Option("把药带走", "获得生津丹 ×1 · 可回复最大气血的 16%", Effect.GainPill, pill: "生津丹"),
                new Option("替医师送一封药单", "交给路过的药童 · 获得 18 灵石", Effect.GainStones, 18)),
            new Event(Disposition.Positive, "宗门执事", "SectSteward", "多出的一份月例",
                "执事翻到簿子最后一页，抖出一张没人按指印的领条。\n「这位师兄闭关去了，临走说把份例留给过路弟子。你挑一样，我好销账。」",
                new Option("领路费", "获得 30 灵石", Effect.GainStones, 30),
                new Option("领磨剑的份例", "获得锐气丹 ×1", Effect.GainPill, pill: "锐气丹"),
                new Option("领护身的份例", "获得铁衣散 ×1", Effect.GainPill, pill: "铁衣散")),
            new Event(Disposition.Mixed, "剑修弟子", "SectSwordDisciple", "石阶试剑",
                "剑修弟子把木剑横在膝上，指了指石阶上的三道白线。\n「陪我走一遍，我付你陪练钱。肯接第三剑，咱们也可以押一注。」",
                new Option("陪练一轮", "获得 12 灵石", Effect.GainStones, 12),
                new Option("接第三剑", "消耗最大气血的 10% · 获得壮气丹 ×1", Effect.SpendHealthForPill, 10, "壮气丹"),
                new Option("押注接剑", $"需持有 15 灵石 · {WagerWinPercent}% 赢 {WagerProfit}，{100 - WagerWinPercent}% 输 15",
                    Effect.Wager, 15)),
            new Event(Disposition.Mixed, "符修弟子", "SectTalismanDisciple", "符匣第二层",
                "符修弟子把一只铜匣按在石桌上。匣盖每鼓一下，封条就短一截。\n「头一道封我能解。底下那层，你若还想开，就得替我稳住匣盖。」",
                new Option("退出", "合上铜匣", Effect.Leave),
                new Option("解开外封", "支付 12 灵石 · 查看匣内", Effect.OpenChest, 12)),
            new Event(Disposition.Negative, "巡山弟子", "SectPatrolDisciple", "断在脚边的阵桩",
                "你经过石阶时，一根阵桩从地底弹起，擦着靴边断成两截。巡山弟子追过来，先看了你的脚，又看了眼地上碎裂的阵纹。\n「先别踩过去，底下还带着劲。」",
                new Option("出钱换新桩", "支付 20 灵石", Effect.SpendStones, 20),
                new Option("合力拔断桩", "承受反震 · 消耗最大气血的 8%", Effect.SpendHealth, 8),
                new Option("背着备用阵桩稳住余震", $"下一场战斗开场 {SectPlazaBattleEffects.NegativeSeconds} 秒内移速降低 10%",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.Slow)),
            new Event(Disposition.Negative, "术法弟子", "SectSpellDisciple", "钻进袖口的符灰",
                "术法弟子刚把一撮符灰倒进水碗，灰就逆着风钻进你的袖口。你试着运气，指尖慢了半拍。\n「别急着催灵力。它在找东西吃。」",
                new Option("拿丹药引走符灰", "从背包选一枚丹药交出", Effect.OfferPill),
                new Option("逼符灰出体", "消耗最大气血的 12%", Effect.SpendHealth, 12),
                new Option("把符灰压在袖中", $"下一场战斗首次使用主动技能，冷却增加 {SectPlazaBattleEffects.DelaySeconds} 秒",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.TechniqueDelay)),
            new Event(Disposition.Positive, "采药弟子", "SectHerbDisciple", "露重开圃",
                "采药弟子蹲在石阶边，从竹篓里拎出三束草药。\n「昨夜露重，三畦药草一起熟了。趁药性还在，你挑一束，我给你配好。」",
                new Option("取护脉草", "获得涤尘丹 ×1 · 减轻持续伤害，提高受到的治疗", Effect.GainPill, pill: "涤尘丹"),
                new Option("取踏风叶", "获得逐燕丸 ×1 · 提高冲刺距离和移速", Effect.GainPill, pill: "逐燕丸"),
                new Option("取醒神花", "获得澄脉丹 ×1 · 缩短主动技能冷却并提高伤害", Effect.GainPill, pill: "澄脉丹")),
            new Event(Disposition.Positive, "藏经阁守卷人", "SectScriptureKeeper", "经页上的批注",
                "老人指着同一页经书上的三种笔迹。\n「写批注的三个人，后来走了三条路。下一战你打算怎么打？挑一句记住就好。」",
                new Option("记「先声」", $"下一场战斗前 {SectPlazaBattleEffects.PositiveSeconds} 秒普攻伤害 +12%",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.OpeningAttack),
                new Option("记「守隙」", "下一场战斗第一次受到敌方直接伤害时，该次伤害减半",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.FirstHitGuard),
                new Option("记「回锋」", "下场战斗首次主动技能 · 伤害翻倍，无伤害技能持续时间翻倍",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.FirstTechniqueBoost)),
            new Event(Disposition.Mixed, "炼器师", "SectArtifactSmith", "炉火只够一回",
                "炼器师用钳子敲开炉盖，火光一下暗了。\n「还够烧一炉。你出料，我给你炼。要是你手里正缺灵石，我也收现成的丹药。」",
                new Option("添料炼制", "选一枚蓝色丹药并支付 25 灵石 · 获得玄龟护体丹 ×1",
                    Effect.CraftWithBluePill, 25, "玄龟护体丹"),
                new Option("卖掉一枚蓝丹", "选一枚蓝色丹药 · 获得 60 灵石", Effect.SellBluePill, 60),
                new Option("收回丹药", "结束事件", Effect.Leave)),
            new Event(Disposition.Mixed, "炼体弟子", "SectBodyDisciple", "三阶负石",
                "炼体弟子把两块练功石往台阶边一放。\n「背小的走三阶，教你怎么扛下一击。背大的只走一阶，钱多些，但走完腿得抖一阵。」",
                new Option("背小石学卸力", $"消耗最大气血的 8% · 下一场战斗前 {SectPlazaBattleEffects.PositiveSeconds} 秒受到的直接伤害降低 15%",
                    Effect.BattleEffect, 8, modifier: SectPlazaBattleEffects.Modifier.OpeningGuard),
                new Option("背大石领赏", $"立即获得 45 灵石 · 下一场战斗前 {SectPlazaBattleEffects.NegativeSeconds} 秒冲刺冷却延长 30%",
                    Effect.BattleEffect, 45, modifier: SectPlazaBattleEffects.Modifier.DashDelay),
                new Option("只在旁边看", "结束事件", Effect.Leave)),
            new Event(Disposition.Negative, "传功长老", "SectTeachingElder", "钟响之前",
                "晨钟只响了半声，练功阵就把站在阵纹上的人全拦住了。长老低头摸了摸钟座。\n「阵眼缺了块镇石。你站得最近，搭把手。钟响全了，我就放行。」",
                new Option("出钱换镇石", "支付 25 灵石", Effect.SpendStones, 25),
                new Option("让出一次宗门补给", "扣除 1 次医庐与坊市的共用次数", Effect.SpendServiceVisit),
                new Option("以身稳阵", $"下一场战斗前 {SectPlazaBattleEffects.NegativeSeconds} 秒受到的直接伤害增加 15%",
                    Effect.BattleEffect, modifier: SectPlazaBattleEffects.Modifier.OpeningVulnerability)),
            new Event(Disposition.Positive, "守阶弟子", "SectStepDisciple", "石阶留痕",
                "弟子扫开台阶上的松针，露出两行浅刻。\n「师父说，走得快和一步迈得远，是两门本事。你挑一门，我陪你走一遍。」", true,
                new Option("学轻步", "本轮移动速度 +4%", Effect.RunStats, stats: new[] { (AlchemyStat.Move, .04f) }),
                new Option("学跨步", "本轮冲刺距离 +6%", Effect.RunStats, stats: new[] { (AlchemyStat.DashDistance, .06f) })),
            new Event(Disposition.Positive, "记功弟子", "SectMeritDisciple", "旗后余赏",
                "弟子从倒下的旗杆后拖出一只木箱。\n「上一支巡山队留下的份例。东西带着沉，灵石带着轻，你挑一样。」",
                new Option("领磨剑石", "白色法宝 · 普攻伤害 +4%", Effect.GainTreasure, treasures: new[] { "磨剑石" }),
                new Option("领细鳞护符", "白色法宝 · 受到伤害降低 3%", Effect.GainTreasure, treasures: new[] { "细鳞护符" }),
                new Option("领路费", "获得 25 灵石", Effect.GainStones, 25)),
            new Event(Disposition.Positive, "香灯弟子", "SectLampDisciple", "灯芯留火",
                "香灯弟子从铜灯上剪下一截灯芯。\n「这点火能养脉，也能救急。火只够用一回，你坐下，我替你引进去。」", true,
                new Option("温养经脉", "本轮最大气血 +8 点，当前气血同时 +8 点", Effect.RaiseMaxHealth, 8),
                new Option("引火疗伤", "立即回复最大气血的 30%", Effect.Heal, 30)),
            new Event(Disposition.Mixed, "封宝人", "SectTreasureSealer", "血纹认主",
                "朱匣上有深浅两道血纹。封宝人把匣子摆到你面前。\n「浅的认主容易。深的吃血多，你气血若虚，就别揭它。」",
                new Option("揭浅纹", "消耗最大气血的 20% · 随机获得一件蓝色法宝",
                    Effect.BloodTreasure, 20, treasureQuality: AlchemyQuality.Blue),
                new Option("揭深纹", "消耗最大气血的 40% · 随机获得一件紫色法宝",
                    Effect.BloodTreasure, 40, treasureQuality: AlchemyQuality.Purple),
                new Option("合上朱匣", "结束事件", Effect.Leave)),
            new Event(Disposition.Mixed, "库房看守", "SectVaultKeeper", "库中旧佩",
                "看守拨弄了一下秤盘。\n「旧东西也有人收。你若添些灵石，我能给你找件趁手的。若赶路缺钱，直接卖给我也行。」",
                new Option("以旧换新", "交出一件白色法宝和 45 灵石 · 逐风环、鹰瞳玉二选一",
                    Effect.TradeTreasure, 45, treasures: new[] { "逐风环", "鹰瞳玉" }),
                new Option("卖掉旧宝", "出售一件法宝 · 白色 35 灵石，蓝色 70 灵石", Effect.SellTreasure),
                new Option("收回旧宝", "结束事件", Effect.Leave)),
            new Event(Disposition.Mixed, "演武教习", "SectCombatInstructor", "石上两道剑痕",
                "教习把手掌贴到石桩上。一道剑痕又浅又密，另一道深得能卡住指甲。\n「你的发力习惯已经定了七八分。真要改，就挑一头下功夫。」", true,
                new Option("改练快剑", "本轮普攻伤害 +8%，重击伤害 −6%", Effect.RunStats,
                    stats: new[] { (AlchemyStat.NormalDamage, .08f), (AlchemyStat.HeavyDamage, -.06f) }),
                new Option("改练重剑", "本轮重击伤害 +10%，普攻伤害 −6%", Effect.RunStats,
                    stats: new[] { (AlchemyStat.HeavyDamage, .10f), (AlchemyStat.NormalDamage, -.06f) }),
                new Option("照旧练剑", "结束事件", Effect.Leave)),
            new Event(Disposition.Mixed, "丹房学徒", "SectPillApprentice", "一口试药",
                "学徒盯着药勺里迟迟不散的泡沫。\n「这锅要是成了，能分你两枚好丹。你若怕伤身，架子上那包已经验过。」",
                new Option("试一口新药", "60% 获得振元丹和铁骨丸 · 40% 扣除最大气血的 12%", Effect.TestMedicine, 12),
                new Option("买验过的药", "支付 18 灵石 · 获得回元散 ×1", Effect.BuyPill, 18, "回元散"),
                new Option("婉拒试药", "结束事件", Effect.Leave)),
            new Event(Disposition.Mixed, "山门录事", "SectGateRegistrar", "山门路引",
                "录事翻开簿子，又指了指柜后的匣子。\n「一张路引可以换灵石。若交两张，我从库里抽一件蓝色法宝给你。」",
                new Option("用路引换法宝", "消耗 2 点机缘 · 随机获得一件蓝色法宝",
                    Effect.SpendFortuneForTreasure, 2, treasureQuality: AlchemyQuality.Blue),
                new Option("注销路引", "消耗 1 点机缘 · 获得 32 灵石", Effect.SellFortune, 32),
                new Option("留待下次", "结束事件", Effect.Leave)),
            new Event(Disposition.Negative, "墨房弟子", "SectInkDisciple", "袖中沉墨",
                "墨房弟子怀里的镇纸一滑，一团浓墨落到你袖口，转眼渗进手腕。\n「这墨是封灵用的。现在洗还能拔出来，拖久了，药力进经脉时就要打折。」", true,
                new Option("用灵石粉洗墨", "支付 22 灵石", Effect.SpendStones, 22),
                new Option("运气逼墨", "本轮最大生命值降低 10%", Effect.LoseMaxHealth, 10),
                new Option("带着墨痕离开", "本轮受到的治疗量降低 10%", Effect.RunStats,
                    stats: new[] { (AlchemyStat.Healing, -.10f) }))
        };

        const string ChestText = "铜匣应声弹开，露出一包清毒散。药包底下还有一道封条，边缘已烧得发红。\n「取了药现在就能走。再揭一道，我就得借你的气血压住它。」";
        static readonly Option[] ChestOptions =
        {
            new Option("取药合匣", "获得清毒散 ×1", Effect.GainPill, pill: "清毒散"),
            new Option("按住匣盖，解开内封", "额外消耗最大气血的 12% · 获得净莲丹 ×1", Effect.SpendHealthForPill, 12, "净莲丹")
        };

        internal Npc Visitor { get; }
        readonly SectPlazaRun run;
        internal Npc Speaker { get; private set; }
        internal string Result { get; private set; }
        internal bool ChoosingPill => pillOption.HasValue;
        internal bool ChoosingTreasure => treasureOption.HasValue;
        internal bool PickingReward => offeredTreasure.HasValue;
        internal bool SellingTreasure => treasureOption?.Effect == Effect.SellTreasure;
        internal string Text => chestOpen ? ChestText : Speaker.Story.Text;
        internal IReadOnlyList<Option> Options => chestOpen ? ChestOptions : Speaker.Story.Options;
        internal bool CanLeaveDialogue => !chestOpen && Result == null;
        bool chestOpen;
        Option? pillOption;
        readonly List<AlchemyEntry> pillChoices = new List<AlchemyEntry>();
        internal IReadOnlyList<AlchemyEntry> PillChoices => pillChoices;
        internal string PillAction => pillOption.Value.Name;
        Option? treasureOption;
        AlchemyEntry? offeredTreasure;
        readonly List<AlchemyEntry> treasureChoices = new List<AlchemyEntry>();
        internal IReadOnlyList<AlchemyEntry> TreasureChoices => treasureChoices;

        SectPlazaVisit(Event story, SectPlazaRun run)
        {
            Visitor = new Npc(story);
            this.run = run;
        }

        internal static IReadOnlyList<Event> Catalog => Pool;

        internal static List<Event> EligibleEvents(SlashArena arena)
        {
            var eligible = new List<Event>(Pool.Length);
            int fortune = arena.Resources.FortunePoints - SceneTravel.FortuneCost(TravelDestination.SectPlaza);
            foreach (var story in Pool)
                if ((!story.OncePerRun || !arena.Resources.PlazaRun.Settled(story.Art))
                    && HasAvailableAction(story.Options, arena, fortune)) eligible.Add(story);
            return eligible;
        }

        internal static List<Event> DrawCandidates(SlashArena arena)
        {
            var eligible = EligibleEvents(arena);
            var unseen = eligible.FindAll(story => !arena.Resources.PlazaRun.Seen(story.Art));
            return unseen.Count > 0 ? unseen : eligible;
        }

        internal static SectPlazaVisit Roll(SlashArena arena)
        {
            var eligible = DrawCandidates(arena);
            if (eligible.Count == 0) throw new InvalidOperationException("No eligible sect plaza event.");
            return new SectPlazaVisit(eligible[Random.Range(0, eligible.Count)], arena.Resources.PlazaRun);
        }

        internal void MarkSeen() => run.MarkSeen(Visitor.Story.Art);

        internal void Spawn(TravelMapEnvironment map) => Visitor.Spawn(map, TravelMaps.SectPlazaCenter);

        internal Npc Nearby(Vector2 player)
            => !Visitor.Completed && (player - (Vector2)Visitor.Ground.position).sqrMagnitude
                <= Npc.InteractionRadius * Npc.InteractionRadius ? Visitor : null;

        internal void Open(Npc npc) => Speaker = npc;

        internal void Close()
        {
            Speaker = null;
            Result = null;
            chestOpen = false;
            BackFromPills();
            ClearTreasurePicker();
        }

        internal void BackFromPills()
        {
            pillOption = null;
            pillChoices.Clear();
        }

        void ClearTreasurePicker()
        {
            treasureOption = null;
            offeredTreasure = null;
            treasureChoices.Clear();
        }

        internal void BackFromTreasures(GameResources resources)
        {
            if (offeredTreasure.HasValue && treasureOption.HasValue)
                OpenTreasurePicker(treasureOption.Value, resources);
            else ClearTreasurePicker();
        }

        static bool HasAvailableAction(IReadOnlyList<Option> options, SlashArena arena, int fortune)
        {
            foreach (var option in options)
                if (option.Effect != Effect.Leave && Unavailable(option, arena, fortune) == null) return true;
            return false;
        }

        internal bool NeedsUnavailableExit(SlashArena arena)
            => Speaker != null && !Speaker.Completed && !HasAvailableAction(Options, arena, arena.Resources.FortunePoints);

        internal bool LeaveUnavailable(SlashArena arena)
        {
            if (!NeedsUnavailableExit(arena)) return false;
            BackFromPills();
            ClearTreasurePicker();
            Complete("眼下的条件尚未凑齐，你说明情况后告辞。");
            return true;
        }

        internal static string Unavailable(Option option, SlashArena arena)
            => Unavailable(option, arena, arena.Resources.FortunePoints);

        static string Unavailable(Option option, SlashArena arena, int fortune)
        {
            var resources = arena.Resources;
            if (option.RequiresPill)
            {
                bool found = false;
                foreach (var pill in resources.PillOrder)
                    if (option.AcceptsPill(pill)) { found = true; break; }
                if (!found) return option.Effect == Effect.OfferPill ? "背包里没有丹药" : "背包里没有蓝色丹药";
            }
            if ((option.Effect is Effect.Wager or Effect.SpendStones or Effect.OpenChest or Effect.CraftWithBluePill
                or Effect.BuyPill or Effect.TradeTreasure)
                && resources.SpiritStones < option.Amount) return $"灵石不足 · 需要 {option.Amount}";
            if (option.Effect is Effect.TradeTreasure or Effect.SellTreasure)
            {
                bool found = false;
                foreach (var item in resources.Treasures)
                    if (item.Value > 0 && option.AcceptsTreasure(item.Key)) { found = true; break; }
                if (!found) return option.Effect == Effect.TradeTreasure ? "背包里没有白色法宝" : "背包里没有白色或蓝色法宝";
            }
            if (CostsHealth(option))
            {
                int health = HealthAmount(option, arena.Player);
                if (arena.Player.Health <= health) return $"气血不足 · 支付 {health} 后须至少剩 1 点";
            }
            if (option.Effect == Effect.SpendServiceVisit && resources.ServiceVisits <= 0)
                return "没有剩余的共用次数";
            if (option.Effect == Effect.SellFortune && fortune <= 0)
                return "机缘不足 · 需要 1 点";
            if (option.Effect == Effect.SpendFortuneForTreasure && fortune < option.Amount)
                return $"机缘不足 · 需要 {option.Amount} 点";
            if (option.Effect == Effect.LoseMaxHealth && arena.Player.EffectiveMaxHealth <= 1)
                return "最大生命值已是 1 点";
            return null;
        }

        static bool CostsHealth(Option option)
            => option.Effect is Effect.SpendHealthForPill or Effect.SpendHealth or Effect.BloodTreasure or Effect.TestMedicine
                || option.Modifier == SectPlazaBattleEffects.Modifier.OpeningGuard;

        internal bool Choose(int index, SlashArena arena)
        {
            if (Speaker == null || Speaker.Completed || ChoosingPill || ChoosingTreasure || index < 0 || index >= Options.Count) return false;
            var option = Options[index];
            if (Unavailable(option, arena) != null) return false;

            switch (option.Effect)
            {
                case Effect.Heal:
                    int previous = arena.Player.Health;
                    arena.Player.Heal(HealthAmount(option, arena.Player));
                    Complete($"回复 {arena.Player.Health - previous} 点气血。");
                    break;
                case Effect.GainStones:
                    Complete($"获得 {arena.Resources.CreditSpiritStones(option.Amount)} 灵石。");
                    break;
                case Effect.Wager:
                    if (Random.Range(0, 100) < WagerWinPercent)
                        Complete($"木剑碰得一声，落在石阶上。\n你赢了 {arena.Resources.CreditSpiritStones(WagerProfit)} 灵石。");
                    else if (arena.Resources.TryChangeSpiritStones(-option.Amount))
                        Complete($"第三剑从腕下挑了进来。\n你输了 {option.Amount} 灵石。");
                    else return false;
                    break;
                case Effect.GainPill:
                case Effect.SpendHealthForPill:
                    var pill = FindPill(option.Pill);
                    int cost = option.Effect == Effect.SpendHealthForPill ? HealthAmount(option, arena.Player) : 0;
                    if (cost > 0 && !arena.Player.TrySpendEventHealth(cost)) return false;
                    arena.Resources.CollectLoot(pill, isTreasure: false);
                    Complete(cost > 0 ? $"消耗 {cost} 点气血，获得{pill.Name} ×1。" : $"获得{pill.Name} ×1。");
                    break;
                case Effect.Leave:
                    Complete("你向" + Speaker.Story.Npc + "告辞。");
                    break;
                case Effect.OpenChest:
                    if (!arena.Resources.TryChangeSpiritStones(-option.Amount)) return false;
                    chestOpen = true;
                    break;
                case Effect.SpendStones:
                    if (!arena.Resources.TryChangeSpiritStones(-option.Amount)) return false;
                    Complete($"支付 {option.Amount} 灵石。");
                    break;
                case Effect.SpendHealth:
                    int health = HealthAmount(option, arena.Player);
                    if (!arena.Player.TrySpendEventHealth(health)) return false;
                    Complete($"消耗 {health} 点气血。");
                    break;
                case Effect.BattleEffect:
                    if (CostsHealth(option) && !arena.Player.TrySpendEventHealth(HealthAmount(option, arena.Player))) return false;
                    if (option.Modifier == SectPlazaBattleEffects.Modifier.DashDelay)
                        arena.Resources.CreditSpiritStones(option.Amount);
                    arena.Resources.PlazaBattle.Queue(option.Modifier);
                    Complete(option.Detail + "。");
                    break;
                case Effect.OfferPill:
                case Effect.CraftWithBluePill:
                case Effect.SellBluePill:
                    pillOption = option;
                    foreach (var entry in arena.Resources.PillOrder)
                        if (option.AcceptsPill(entry)) pillChoices.Add(entry);
                    break;
                case Effect.SpendServiceVisit:
                    arena.Resources.UseServiceVisit();
                    Complete("你交出一张补给领条。医庐和坊市的共用次数减少 1。");
                    break;
                case Effect.RunStats:
                    foreach (var change in option.Stats) run.AddBonus(change.Stat, change.Change);
                    Complete(option.Detail + "。");
                    break;
                case Effect.RaiseMaxHealth:
                    Complete($"本轮最大气血增加 {arena.Player.ChangePlazaMaxHealth(option.Amount)} 点，当前气血同时提高。");
                    break;
                case Effect.LoseMaxHealth:
                    int loss = -arena.Player.ChangePlazaMaxHealth(-HealthAmount(option, arena.Player));
                    Complete($"你逼出了袖中的墨，本轮最大生命值降低 {loss} 点。");
                    break;
                case Effect.GainTreasure:
                    Complete("获得法宝「" + GrantTreasure(arena, FindTreasure(option.Treasures[0])) + "」。");
                    break;
                case Effect.BloodTreasure:
                    var bloodTreasure = RollTreasure(option.TreasureQuality);
                    int bloodCost = HealthAmount(option, arena.Player);
                    if (!arena.Player.TrySpendEventHealth(bloodCost)) return false;
                    Complete($"消耗 {bloodCost} 点气血，获得法宝「{GrantTreasure(arena, bloodTreasure)}」。");
                    break;
                case Effect.TradeTreasure:
                case Effect.SellTreasure:
                    OpenTreasurePicker(option, arena.Resources);
                    break;
                case Effect.TestMedicine:
                    if (Random.Range(0, 100) < 60)
                    {
                        arena.Resources.CollectLoot(FindPill("振元丹"), isTreasure: false);
                        arena.Resources.CollectLoot(FindPill("铁骨丸"), isTreasure: false);
                        Complete("药汤散去苦味。获得振元丹、铁骨丸各一枚。");
                    }
                    else
                    {
                        int medicineCost = HealthAmount(option, arena.Player);
                        if (!arena.Player.TrySpendEventHealth(medicineCost)) return false;
                        Complete($"药力冲撞经脉，你失去了 {medicineCost} 点气血。");
                    }
                    break;
                case Effect.BuyPill:
                    var verifiedPill = FindPill(option.Pill);
                    if (!arena.Resources.TryChangeSpiritStones(-option.Amount)) return false;
                    arena.Resources.CollectLoot(verifiedPill, isTreasure: false);
                    Complete($"支付 {option.Amount} 灵石，获得{verifiedPill.Name} ×1。");
                    break;
                case Effect.SpendFortuneForTreasure:
                    var passTreasure = RollTreasure(option.TreasureQuality);
                    if (!arena.Resources.TryChangeFortunePoints(-option.Amount)) return false;
                    Complete($"消耗 {option.Amount} 点机缘，获得法宝「{GrantTreasure(arena, passTreasure)}」。");
                    break;
                case Effect.SellFortune:
                    if (!arena.Resources.TryChangeFortunePoints(-1)) return false;
                    Complete($"消耗 1 点机缘，获得 {arena.Resources.CreditSpiritStones(option.Amount)} 灵石。");
                    break;
            }
            return true;
        }

        internal bool OfferPill(AlchemyEntry pill, GameResources resources)
        {
            if (!pillOption.HasValue || Speaker == null || Speaker.Completed) return false;
            var option = pillOption.Value;
            if (!option.AcceptsPill(pill) || !resources.Pills.ContainsKey(pill)
                || (option.Effect == Effect.CraftWithBluePill && resources.SpiritStones < option.Amount)) return false;
            var reward = option.Effect == Effect.CraftWithBluePill ? FindPill(option.Pill) : default;
            if (!resources.TryOfferPill(pill)) return false;
            BackFromPills();
            if (option.Effect == Effect.CraftWithBluePill)
            {
                resources.TryChangeSpiritStones(-option.Amount);
                resources.CollectLoot(reward, isTreasure: false);
                Complete($"交出{pill.Name}和 {option.Amount} 灵石，获得{reward.Name} ×1。");
            }
            else if (option.Effect == Effect.SellBluePill)
                Complete($"卖出{pill.Name}，获得 {resources.CreditSpiritStones(option.Amount)} 灵石。");
            else
                Complete($"你捏碎了一枚{pill.Name}，符灰循着药气钻出了袖口。");
            return true;
        }

        void OpenTreasurePicker(Option option, GameResources resources)
        {
            ClearTreasurePicker();
            treasureOption = option;
            // Follow catalog order so positions do not depend on acquisition or sale order.
            foreach (var item in TreasureCatalog.RandomPool)
                if (option.AcceptsTreasure(item) && resources.Treasures.ContainsKey(item)) treasureChoices.Add(item);
        }

        internal int TreasureSalePrice(AlchemyEntry item) => item.Quality == AlchemyQuality.White ? 35 : 70;

        internal bool ChooseTreasure(AlchemyEntry item, SlashArena arena)
        {
            if (!treasureOption.HasValue || Speaker == null || Speaker.Completed || !treasureChoices.Contains(item))
                return false;
            var option = treasureOption.Value;
            if (Unavailable(option, arena) != null) return false;
            if (option.Effect == Effect.SellTreasure)
            {
                if (!arena.Player.TryRelinquishTreasure(item)) return false;
                int credited = arena.Resources.CreditSpiritStones(TreasureSalePrice(item));
                ClearTreasurePicker();
                Complete($"卖出「{item.Name}」，获得 {credited} 灵石。");
                return true;
            }
            if (offeredTreasure.HasValue)
            {
                var offered = offeredTreasure.Value;
                if (!arena.Player.TryRelinquishTreasure(offered)) return false;
                arena.Resources.TryChangeSpiritStones(-option.Amount);
                ClearTreasurePicker();
                Complete($"交出「{offered.Name}」和 {option.Amount} 灵石，获得法宝「{GrantTreasure(arena, item)}」。");
                return true;
            }
            if (!arena.Resources.Treasures.ContainsKey(item)) return false;
            offeredTreasure = item;
            treasureChoices.Clear();
            foreach (string reward in option.Treasures) treasureChoices.Add(FindTreasure(reward));
            return true;
        }

        static string GrantTreasure(SlashArena arena, AlchemyEntry item)
        {
            arena.Resources.CollectLoot(item, isTreasure: true);
            arena.Player.AcquireTreasure(item);
            return item.Name;
        }

        void Complete(string result)
        {
            Result = result;
            Speaker.Completed = true;
            if (Speaker.Story.OncePerRun) run.MarkSettled(Speaker.Story.Art);
        }

        static int HealthAmount(Option option, SlashPlayer player)
            => Mathf.CeilToInt(player.EffectiveMaxHealth * (option.Amount / 100f));

        static AlchemyEntry FindPill(string name)
        {
            foreach (var pill in PillCatalog.All)
                if (pill.Name == name) return pill;
            throw new InvalidOperationException("Unknown sect event pill: " + name);
        }

        static AlchemyEntry FindTreasure(string name)
        {
            foreach (var item in TreasureCatalog.RandomPool)
                if (item.Name == name) return item;
            throw new InvalidOperationException("Unknown sect event treasure: " + name);
        }

        static AlchemyEntry RollTreasure(AlchemyQuality quality)
        {
            var eligible = new List<AlchemyEntry>();
            foreach (var item in TreasureCatalog.RandomPool)
                if (item.Quality == quality) eligible.Add(item);
            if (eligible.Count == 0) throw new InvalidOperationException("No sect event treasures of quality: " + quality);
            return eligible[Random.Range(0, eligible.Count)];
        }
    }

    internal sealed class SectPlazaRun
    {
        readonly HashSet<string> seen = new HashSet<string>();
        readonly HashSet<string> settled = new HashSet<string>();
        readonly float[] stats = new float[(int)AlchemyStat.Count];
        internal int MaxHealthOffset { get; set; }

        internal bool Seen(string eventId) => seen.Contains(eventId);
        internal bool Settled(string eventId) => settled.Contains(eventId);
        internal void MarkSeen(string eventId) => seen.Add(eventId);
        internal void MarkSettled(string eventId) => settled.Add(eventId);
        internal float Bonus(AlchemyStat stat) => stats[(int)stat];
        internal void AddBonus(AlchemyStat stat, float change) => stats[(int)stat] += change;

        internal void Reset()
        {
            seen.Clear();
            settled.Clear();
            Array.Clear(stats, 0, stats.Length);
            MaxHealthOffset = 0;
        }
    }

    internal sealed class SectPlazaBattleEffects
    {
        [Flags]
        internal enum Modifier
        {
            None = 0, Slow = 1, TechniqueDelay = 2, OpeningAttack = 4, FirstHitGuard = 8,
            FirstTechniqueBoost = 16, OpeningGuard = 32, DashDelay = 64, OpeningVulnerability = 128
        }

        internal const int NegativeSeconds = 20;
        internal const int PositiveSeconds = 30;
        internal const int DelaySeconds = 4;
        Modifier pending, active;
        bool inBattle;
        double battleStartedAt;

        internal void Queue(Modifier modifier) => pending |= modifier;
        internal float MoveMultiplier(double time) => IsTimed(Modifier.Slow, time, NegativeSeconds) ? .90f : 1f;
        internal float DashCooldownMultiplier(double time) => IsTimed(Modifier.DashDelay, time, NegativeSeconds) ? 1.30f : 1f;
        internal float NormalDamageMultiplier(double time) => IsTimed(Modifier.OpeningAttack, time, PositiveSeconds) ? 1.12f : 1f;

        internal float DirectDamageMultiplier(double time)
        {
            float multiplier = IsTimed(Modifier.OpeningGuard, time, PositiveSeconds) ? .85f : 1f;
            if (IsTimed(Modifier.OpeningVulnerability, time, NegativeSeconds)) multiplier *= 1.15f;
            return HasActive(Modifier.FirstHitGuard) ? multiplier * .5f : multiplier;
        }

        internal void ConsumeFirstHitGuard() => active &= ~Modifier.FirstHitGuard;
        internal int ConsumeTechniqueDelay() => Consume(Modifier.TechniqueDelay) ? DelaySeconds : 0;
        internal bool ConsumeFirstTechniqueBoost() => Consume(Modifier.FirstTechniqueBoost);

        bool Consume(Modifier modifier)
        {
            bool applied = HasActive(modifier);
            active &= ~modifier;
            return applied;
        }

        bool HasActive(Modifier modifier) => (active & modifier) != 0;
        bool IsTimed(Modifier modifier, double time, int duration)
            => HasActive(modifier) && time - battleStartedAt < duration;

        internal void UpdateBattle(bool inCombat, double combatTime)
        {
            if (!inCombat)
            {
                if (inBattle) EndBattle();
                return;
            }
            if (inBattle) return;
            inBattle = true;
            battleStartedAt = combatTime;
            active = pending;
            pending = Modifier.None;
        }

        internal IEnumerable<(string Text, bool Harmful)> Notices(double time)
        {
            string slow = Notice(Modifier.Slow, "阵桩 · 减速", time, NegativeSeconds);
            string delay = Notice(Modifier.TechniqueDelay, $"符灰 · 首次主动冷却 +{DelaySeconds} 秒", time);
            string opening = Notice(Modifier.OpeningAttack, "先声 · 普攻伤害 +12%", time, PositiveSeconds);
            string firstGuard = Notice(Modifier.FirstHitGuard, "守隙 · 首次直伤减半", time);
            string firstTechnique = Notice(Modifier.FirstTechniqueBoost, "回锋 · 首次主动技能强化", time);
            string guard = Notice(Modifier.OpeningGuard, "卸力 · 受到直伤 −15%", time, PositiveSeconds);
            string dashDelay = Notice(Modifier.DashDelay, "负石 · 冲刺冷却 +30%", time, NegativeSeconds);
            string vulnerability = Notice(Modifier.OpeningVulnerability, "稳阵 · 受到直伤 +15%", time, NegativeSeconds);
            if (slow != null) yield return (slow, true);
            if (delay != null) yield return (delay, true);
            if (opening != null) yield return (opening, false);
            if (firstGuard != null) yield return (firstGuard, false);
            if (firstTechnique != null) yield return (firstTechnique, false);
            if (guard != null) yield return (guard, false);
            if (dashDelay != null) yield return (dashDelay, true);
            if (vulnerability != null) yield return (vulnerability, true);
        }

        string Notice(Modifier modifier, string text, double time, int duration = 0)
        {
            if ((pending & modifier) != 0) return $"下场战斗 · {text}";
            if (!HasActive(modifier)) return null;
            if (duration == 0) return text;
            double remaining = duration - (time - battleStartedAt);
            return remaining > 0 ? $"{text} · {remaining:0.0} 秒" : null;
        }

        internal void EndBattle()
        {
            inBattle = false;
            active = Modifier.None;
        }

        internal void Reset()
        {
            EndBattle();
            pending = Modifier.None;
        }
    }
}
