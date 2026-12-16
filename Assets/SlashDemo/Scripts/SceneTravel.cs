using System.Collections.Generic;
using UnityEngine;

namespace SlashDemo
{
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    public sealed class SceneTravel : MonoBehaviour
    {
        SlashArena arena;
        Transform manor;
        Color manorBackground;
        bool gateArmed = true, waitingForRelease;
        int releaseAfterFrame;
        string error;
        readonly Queue<AlchemyEntry[]> lootChoices = new Queue<AlchemyEntry[]>();
        WildernessEncounter wildernessEncounter;
        bool requestedWildernessAssets;
        AscensionChallenge ascension;
        TribulationChallenge tribulation;
        Transform tribulationMarker;
        Transform treatmentMarker;
        Transform pillStallMarker, treasureStallMarker;
        readonly MarketStall pillStall = new MarketStall(sellsTreasures: false);
        readonly MarketStall treasureStall = new MarketStall(sellsTreasures: true);
        Transform scriptureDeskMarker;
        internal SectPlazaVisit Plaza { get; private set; }
        internal bool IsPlazaDialogueOpen => Plaza?.Speaker != null;
        internal bool PlazaEventsPending => Plaza != null && !Plaza.Visitor.Completed;
        internal SectPlazaVisit.Npc NearbyPlazaNpc => Plaza != null && CanInteractOnMap
            ? Plaza.Nearby(arena.Player.transform.position) : null;
        bool CanInteractOnMap => arena.Player.IsAlive && !arena.InputBlocked
            && (arena.Tuning == null || !arena.Tuning.IsOpen)
            && (arena.Codex == null || !arena.Codex.ConsumedInputThisFrame)
            && (arena.CharacterPanel == null || !arena.CharacterPanel.ConsumedInputThisFrame);
        readonly List<(SlashEnemy enemy, bool active)> manorEnemies = new List<(SlashEnemy, bool)>();
        public TravelDestination Current { get; private set; } = TravelDestination.Manor;
        public TravelMapEnvironment ActiveMap { get; private set; }
        public TeleportFormation Portal { get; private set; }
        public bool ShowPortalPrompt => Portal != null && arena != null && arena.Player != null
            && arena.Player.IsAlive && !arena.Defeated && !arena.InputBlocked
            && (arena.Tuning == null || !arena.Tuning.IsOpen)
            && Vector2.Distance(arena.Player.transform.position, Portal.transform.position) <= TeleportFormation.InteractionRadius;
        public bool IsSelectionOpen { get; private set; }
        public bool IsChallengeDecisionOpen { get; private set; }
        public bool IsTribulationDecisionOpen { get; private set; }
        public bool IsTribulationActive => tribulation != null && tribulation.isActiveAndEnabled;
        public int TribulationRound => IsTribulationActive ? tribulation.Round : 0;
        public bool TribulationCleared { get; private set; }
        public bool ShowTribulationPrompt => tribulationMarker != null && arena.Player.IsAlive && !arena.InputBlocked
            && (arena.Tuning == null || !arena.Tuning.IsOpen)
            && Vector2.Distance(arena.Player.transform.position, tribulationMarker.position) <= 1.55f;
        public bool IsTreatmentOpen { get; private set; }
        public bool ShowTreatmentPrompt => treatmentMarker != null && arena.Player.IsAlive && !arena.InputBlocked
            && (arena.Tuning == null || !arena.Tuning.IsOpen)
            && Vector2.Distance(arena.Player.transform.position, treatmentMarker.position) <= 1.35f;
        internal MarketStall OpenStall { get; private set; }
        public bool IsShopOpen => OpenStall != null;
        public bool ShowShopPrompt => Current == TravelDestination.Market && arena.Player.IsAlive && !arena.InputBlocked
            && (arena.Tuning == null || !arena.Tuning.IsOpen)
            && (NearInteractionMarker(pillStallMarker) || NearInteractionMarker(treasureStallMarker));
        internal bool NearScriptureDesk => Current == TravelDestination.ScriptureLibrary && arena.Player.IsAlive
            && NearInteractionMarker(scriptureDeskMarker);
        internal bool CanVisitScriptureLibrary => !arena.Resources.LastScriptureLibraryRealm.HasValue
            || arena.Player.Realm > arena.Resources.LastScriptureLibraryRealm.Value;
        public const int TreatmentCost = 0;
        public const int TreatmentHealPercent = 50;
        const int AscensionRefundRound = 3;
        const int BossVictorySpiritStones = 100;
        public bool CanContinueChallenge => IsChallengeDecisionOpen && ascension.HasNext;
        public int ChallengeRound => ascension?.Round ?? 0;
        public int ChallengeCompletedRounds => ascension?.CompletedRounds ?? 0;
        internal int ChallengePendingSpiritStones => ascension?.PendingSpiritStones ?? 0;
        public bool ChallengeEndedByDefeat => ascension != null && Portal != null && ascension.CompletedRounds < ascension.Round;
        public string DefeatedChallenger { get; private set; }
        public bool IsLootChoiceOpen => lootChoices.Count > 0;
        internal int RemainingLootChoices => lootChoices.Count;
        internal IReadOnlyList<AlchemyEntry> LootOptions => lootChoices.Peek();
        internal int LootSpiritStones { get; private set; }
        public bool HasModal => IsSelectionOpen || IsLootChoiceOpen || IsChallengeDecisionOpen
            || IsTribulationDecisionOpen || IsTreatmentOpen || IsShopOpen || IsPlazaDialogueOpen;
        public string Error => error;
        public bool BlocksGameplayInput => HasModal || waitingForRelease;
        public static Rect ManorGate => ManorEnvironment.GroundRect(new Rect(630, 770, 100, 75));

        AscensionCultivator ActiveCultivator
        {
            get
            {
                var opponent = ascension?.Opponent;
                return opponent != null && opponent.Alive ? opponent.GetComponent<AscensionCultivator>() : null;
            }
        }

        internal Vector2 ChallengePull(Vector2 position) => ActiveCultivator?.FieldPull(position) ?? Vector2.zero;
        internal float ChallengeSlowRemaining => ActiveCultivator?.SealSlowRemaining ?? 0;

        public void Initialize(SlashArena owner)
        {
            arena = owner;
            manor = owner.GetComponentInChildren<ManorEnvironment>().transform;
            manorBackground = owner.WorldCamera.backgroundColor;
        }

        void Update()
        {
            if (arena == null || arena.Player == null) return;
            if (waitingForRelease && Time.frameCount > releaseAfterFrame
                && !DemoInput.GameplayHeld)
                waitingForRelease = false;
            // Finish the current encounter before exhaustion sends the player onward.
            if (!arena.InputBlocked && arena.Player.IsAlive && (arena.Tuning == null || !arena.Tuning.IsOpen)
                && arena.Resources.FortunePoints == 0 && !arena.Resources.FinalBattleEnteredOnExhaustion
                && (Current == TravelDestination.Manor || (Portal != null && Current != TravelDestination.ScriptureLibrary
                    && Current != TravelDestination.SectPlaza && Current != TravelDestination.FinalBattle
                    && (Current != TravelDestination.Tribulation || TribulationCleared))))
            {
                if (!EnterDestination(TravelDestination.FinalBattle))
                {
                    IsSelectionOpen = true;
                    PauseForModal();
                }
                return;
            }
            if (Current != TravelDestination.Manor)
            {
                if (IsShopOpen)
                {
                    if (DemoInput.InteractPressed && !DemoInput.PausePressed) CloseShop();
                    return;
                }
                if (DemoInput.InteractPressed && !TryOpenShop() && !TryOpenTreatment() && !TryOpenTribulation()
                    && !TryOpenPlazaDialogue())
                    TryOpenPortal();
                return;
            }
            if (IsSelectionOpen) return;
            Vector2 position = arena.Player.transform.position;
            if (!ManorGate.Contains(position))
            {
                var rearm = ManorGate;
                rearm.xMin -= 0.5f; rearm.xMax += 0.5f;
                rearm.yMin -= 0.5f; rearm.yMax += 0.5f;
                if (!rearm.Contains(position)) gateArmed = true;
                return;
            }
            if (!gateArmed || arena.Paused || !arena.Player.IsAlive
                || (arena.Tuning != null && arena.Tuning.IsOpen)) return;
            gateArmed = false;
            OpenSelection();
        }

        void OpenSelection()
        {
            error = null;
            IsSelectionOpen = true;
            PauseForModal();
            // The first pack is rolled only on entry. Warm the possible meshes while the
            // player is choosing a route, without advancing encounter or random state.
            if (!requestedWildernessAssets && CanSelectDestination(TravelDestination.Wilderness))
            {
                requestedWildernessAssets = true;
                Resources.LoadAsync<Texture2D>(TravelMaps.Get(TravelDestination.Wilderness).resource);
                foreach (WildernessCreature kind in System.Enum.GetValues(typeof(WildernessCreature)))
                    Resources.LoadAsync<Mesh>("SlashDemo/" + kind + "Skin");
            }
        }

        void LateUpdate()
        {
            Plaza?.Visitor.FaceCamera(arena.View);
        }

        internal bool TryOpenPlazaDialogue()
        {
            var npc = NearbyPlazaNpc;
            if (npc == null) return false;
            Plaza.Open(npc);
            PauseForModal();
            return true;
        }

        internal bool TryChoosePlazaOption(int index)
        {
            if (!IsPlazaDialogueOpen || !arena.Player.IsAlive || arena.Defeated
                || !Plaza.Choose(index, arena)) return false;
            UnlockPlazaPortal();
            return true;
        }

        internal bool TryOfferPlazaPill(AlchemyEntry pill)
        {
            if (!IsPlazaDialogueOpen || !arena.Player.IsAlive || arena.Defeated
                || !Plaza.OfferPill(pill, arena.Resources)) return false;
            UnlockPlazaPortal();
            return true;
        }

        internal bool TryChoosePlazaTreasure(AlchemyEntry treasure)
        {
            if (!IsPlazaDialogueOpen || !arena.Player.IsAlive || arena.Defeated
                || !Plaza.ChooseTreasure(treasure, arena)) return false;
            UnlockPlazaPortal();
            return true;
        }

        internal bool TryLeaveUnavailablePlazaEvent()
        {
            if (!IsPlazaDialogueOpen || !arena.Player.IsAlive || arena.Defeated || !Plaza.LeaveUnavailable(arena))
                return false;
            UnlockPlazaPortal();
            return true;
        }

        void UnlockPlazaPortal()
        {
            if (!Plaza.Visitor.Completed || Portal != null) return;
            var exit = TravelMaps.SectPlazaPortal;
            Portal = TeleportFormation.Spawn(ActiveMap, ActiveMap.Definition.Ground(exit.x, exit.y), clearanceRadius: .9f);
        }

        internal void ConfirmPlazaResult()
        {
            if (Plaza?.Result != null) CloseModal();
        }

        internal void BackFromPlazaDialogue()
        {
            if (!IsPlazaDialogueOpen) return;
            if (Plaza.ChoosingPill) Plaza.BackFromPills();
            else if (Plaza.ChoosingTreasure) Plaza.BackFromTreasures(arena.Resources);
            else if (Plaza.CanLeaveDialogue) CloseModal();
        }

        void PauseForModal()
        {
            arena.Player.CancelHeavyAttack();
            if (!arena.Paused) arena.TogglePause();
        }

        public bool TryOpenPortal()
        {
            if (!ShowPortalPrompt || IsSelectionOpen) return false;
            if ((arena.Codex != null && arena.Codex.ConsumedInputThisFrame)
                || (arena.CharacterPanel != null && arena.CharacterPanel.ConsumedInputThisFrame)) return false;
            OpenSelection();
            return true;
        }

        public bool TryOpenTreatment()
        {
            if (!ShowTreatmentPrompt) return false;
            IsTreatmentOpen = true;
            PauseForModal();
            return true;
        }

        bool TryOpenTribulation()
        {
            if (!ShowTribulationPrompt) return false;
            IsTribulationDecisionOpen = true;
            PauseForModal();
            return true;
        }

        public void ResolveTribulation(bool begin)
        {
            if (!IsTribulationDecisionOpen || Current != TravelDestination.Tribulation || !arena.Player.IsAlive) return;
            if (begin)
            {
                if (Portal != null)
                {
                    Portal.gameObject.SetActive(false);
                    Destroy(Portal.gameObject);
                    Portal = null;
                }
                tribulationMarker.gameObject.SetActive(false);
                Destroy(tribulationMarker.gameObject);
                tribulationMarker = null;
                tribulation = TribulationChallenge.Begin(arena, ActiveMap, FinishTribulation);
            }
            else SpawnTribulationPortal();
            CloseModal();
        }

        void SpawnTribulationPortal()
        {
            if (Portal == null) Portal = TeleportFormation.Spawn(ActiveMap, ActiveMap.Definition.Entry, clearanceRadius: 1.1f);
        }

        void FinishTribulation(bool survived)
        {
            tribulation = null;
            if (!survived) return;
            var player = arena.Player;
            if (player.Realm == CultivationRealm.QiRefining)
                player.SetRealm(CultivationRealm.FoundationEstablishment);
            arena.Resources.FoundationTribulationCleared = true;
            arena.FinishPotionBattle();
            TribulationCleared = true;
            SpawnTribulationPortal();
        }

        bool NearInteractionMarker(Transform marker) => marker != null
            && Vector2.Distance(arena.Player.transform.position, marker.position) <= 1.35f;

        bool TryOpenShop()
        {
            if (!ShowShopPrompt) return false;
            OpenStall = NearInteractionMarker(pillStallMarker) ? pillStall : treasureStall;
            PauseForModal();
            return true;
        }

        internal bool TryBuyShopOffer(int index)
        {
            var stall = OpenStall;
            if (stall == null || !arena.Player.IsAlive || arena.Defeated
                || !stall.TryBuy(index, arena.Resources, out var item)) return false;

            CollectAlchemy(item, stall.SellsTreasures);
            return true;
        }

        internal bool TryRefreshShop() => IsShopOpen && arena.Player.IsAlive && !arena.Defeated
            && OpenStall.TryRefresh(arena.Resources, arena.Player.Realm);

        internal void CloseShop()
        {
            if (IsShopOpen) CloseModal();
        }

        public void ResolveTreatment(bool heal)
        {
            var player = arena.Player;
            if (!IsTreatmentOpen || Current != TravelDestination.HealingLodge || !player.IsAlive || arena.Defeated) return;

            // On the courtyard paving just below the treatment room steps.
            Portal = TeleportFormation.Spawn(ActiveMap, ActiveMap.Definition.Ground(965, 574), clearanceRadius: 1.8f);
            if (heal) player.Heal(Mathf.CeilToInt(player.EffectiveMaxHealth * (TreatmentHealPercent / 100f)));
            Destroy(treatmentMarker.gameObject);
            treatmentMarker = null;
            CloseModal();
        }

        void PlaceTreatmentMarker(TravelMapEnvironment map)
        {
            treatmentMarker = DemoArt.InteractionLight("床边疗伤光点", map.transform, map.Definition.Ground(550, 310), 1210);
        }

        public void EnemyDefeated(SlashEnemy defeated)
        {
            if (Current is TravelDestination.Manor or TravelDestination.SectPlaza || ActiveMap == null || Portal != null
                || defeated.trainingDummy || !defeated.transform.IsChildOf(ActiveMap.transform)) return;
            if (ascension != null)
            {
                if (IsChallengeDecisionOpen || !arena.Player.IsAlive || !ascension.RecordVictory(defeated)) return;
                if (ascension.CompletedRounds == AscensionRefundRound) arena.Resources.TryChangeFortunePoints(1);
                if (!ascension.HasNext) HealChallengeVictory();
                DefeatedChallenger = defeated.name;
                IsChallengeDecisionOpen = true;
                PauseForModal();
                return;
            }
            foreach (var enemy in arena.Enemies)
                if (enemy != null && enemy.Alive && !enemy.trainingDummy && enemy.gameObject.activeInHierarchy) return;
            bool bloodSaberVictory = Current == TravelDestination.FinalBattle && !defeated.Alive
                && defeated.TryGetComponent<EvilCultivatorBoss>(out var boss)
                && boss.CombatStyle == EvilCultivatorBoss.Style.BloodSaber;
            if (bloodSaberVictory) arena.Resources.RecordBloodSaberDefeat();
            var venom=ActiveMap.GetComponent<SerpentVenomField>();
            if(venom!=null) venom.Clear();
            ActiveMap.ReleaseCombatGate();
            Portal = TeleportFormation.Spawn(ActiveMap, defeated.transform.position);
            if (bloodSaberVictory) AwardBossVictory(TreasureCatalog.BloodSaberPendant);
            if (Current == TravelDestination.Wilderness && arena.Player.IsAlive && !arena.Defeated)
            {
                lootChoices.Enqueue(AlchemyLoot.RollOptions(PillCatalog.All, arena.Player.Realm));
                LootSpiritStones = CreditSpiritStones(Random.Range(10, 31));
                PauseForModal();
            }
            if (Current == TravelDestination.HiddenCavern && !defeated.Alive
                && defeated.TryGetComponent<FoxDemon>(out var fox) && fox.Life == FoxDemon.TotalLives)
            {
                arena.Resources.ThreeTailFoxDefeated = true;
                AwardBossVictory(TreasureCatalog.ThreeTailPendant);
            }
        }

        void AwardBossVictory(AlchemyEntry treasure)
        {
            if (!arena.Player.IsAlive || arena.Defeated) return;
            LootSpiritStones = CreditSpiritStones(BossVictorySpiritStones);
            if (IsLootChoiceOpen) return;

            lootChoices.Enqueue(new[] { treasure });
            PauseForModal();
        }

        public bool TryClaimLoot(int index)
        {
            if (!lootChoices.TryPeek(out var options) || index < 0 || index >= options.Length
                || !arena.Player.IsAlive || arena.Defeated) return false;

            CollectAlchemy(options[index], isTreasure: Current is TravelDestination.AscensionPlatform
                or TravelDestination.HiddenCavern or TravelDestination.FinalBattle);
            if (Current == TravelDestination.Wilderness) arena.Resources.RefillPotionSlots();
            AdvanceLootChoice();
            return true;
        }

        public bool TrySkipLoot()
        {
            if (!IsLootChoiceOpen || !arena.Player.IsAlive || arena.Defeated) return false;
            AdvanceLootChoice();
            return true;
        }

        void AdvanceLootChoice()
        {
            lootChoices.Dequeue();
            if (!IsLootChoiceOpen) CloseModal();
        }

        void CollectAlchemy(AlchemyEntry item, bool isTreasure)
        {
            arena.Resources.CollectLoot(item, isTreasure);
            if (isTreasure) arena.Player.AcquireTreasure(item);
        }

        public void ResolveChallenge(bool continueChallenge)
        {
            if (!IsChallengeDecisionOpen || !arena.Player.IsAlive || arena.Defeated
                || (continueChallenge && !ascension.HasNext)) return;

            if (continueChallenge)
            {
                arena.Effects.Clear();
                ascension.SpawnNext(arena, ActiveMap);
                HealChallengeVictory();
                CloseModal();
            }
            else
            {
                ActiveMap.ReleaseCombatGate();
                Portal = TeleportFormation.Spawn(ActiveMap, ascension.Opponent.transform.position);
                IsChallengeDecisionOpen = false;
                DefeatedChallenger = null;
                OfferChallengeLoot();
            }
        }

        void OfferChallengeLoot()
        {
            LootSpiritStones = CreditSpiritStones(ascension.TakePendingSpiritStones());
            for (int i = 0; i < ascension.CompletedRounds; i++)
                lootChoices.Enqueue(AlchemyLoot.RollOptions(TreasureCatalog.RandomPool, arena.Player.Realm));
            if (IsLootChoiceOpen) PauseForModal();
        }

        int CreditSpiritStones(int amount)
            => arena.Resources.CreditSpiritStones(amount);

        void HealChallengeVictory()
        {
            var player = arena.Player;
            player.Heal(Mathf.CeilToInt(player.EffectiveMaxHealth * .5f));
        }

        internal bool TrySettleChallengeDefeat(SlashEnemy opponent)
        {
            if (ascension == null || Portal != null || HasModal || opponent == null || ascension.Opponent != opponent || !opponent.Alive)
                return false;

            ActiveMap.ReleaseCombatGate();
            Portal = TeleportFormation.Spawn(ActiveMap, arena.Player.transform.position);
            ascension.RemoveOpponent(arena);
            arena.Effects.Clear();
            OfferChallengeLoot();
            return true;
        }

        public void CancelSelection()
        {
            if (!IsSelectionOpen) return;
            CloseModal();
        }

        public static int FortuneCost(TravelDestination destination) => destination switch
        {
            TravelDestination.Wilderness or TravelDestination.SectPlaza => 1,
            TravelDestination.AscensionPlatform => 4,
            TravelDestination.ScriptureLibrary or TravelDestination.HiddenCavern => 2,
            _ => 0
        };

        public static bool UsesServiceVisit(TravelDestination destination) =>
            destination == TravelDestination.HealingLodge || destination == TravelDestination.Market;

        internal string GetDestinationUnlockRequirement(TravelDestination destination)
        {
            var resources = arena.Resources;
            if (Current == TravelDestination.FinalBattle && Portal != null && resources.BloodSaberDefeated)
                return "关底已通关";
            if (destination == TravelDestination.HiddenCavern && resources.ThreeTailFoxDefeated)
                return "本局已完成讨伐";
            if (destination == TravelDestination.Tribulation)
            {
                if (resources.FoundationTribulationCleared && !resources.BloodSaberDefeated)
                    return "击败关底后可再入";
                if (!resources.TribulationUnlocked)
                    return $"累计消耗 {GameResources.TribulationUnlockSpend} 机缘点后解锁";
            }
            if (destination == TravelDestination.ScriptureLibrary && !CanVisitScriptureLibrary)
                return "突破境界后可再入";
            if (UsesServiceVisit(destination) && !resources.ServicesUnlocked)
                return $"累计消耗 {GameResources.FortunePerServiceVisit} 机缘点后解锁";
            return null;
        }

        public bool CanSelectDestination(TravelDestination destination) => destination != TravelDestination.Manor
            && GetDestinationUnlockRequirement(destination) == null
            && arena.Resources.FortunePoints >= FortuneCost(destination)
            && (!UsesServiceVisit(destination) || arena.Resources.ServiceVisits > 0);

        public void SelectDestination(TravelDestination destination)
        {
            if (IsSelectionOpen && arena.Player.IsAlive && CanSelectDestination(destination)) EnterDestination(destination);
        }

        bool EnterDestination(TravelDestination destination)
        {
            TravelMapEnvironment map = null;
            SectPlazaVisit plaza = null;
            AscensionChallenge nextChallenge = null;
            Texture2D foxArt = null;
            const EvilCultivatorBoss.Style finalBossStyle = EvilCultivatorBoss.Style.BloodSaber;
            try
            {
                if (destination == TravelDestination.AscensionPlatform) nextChallenge = new AscensionChallenge();
                if (destination == TravelDestination.HiddenCavern) foxArt = FoxDemon.LoadArt();
                if (destination == TravelDestination.SectPlaza) plaza = SectPlazaVisit.Roll(arena);
                map = TravelMapEnvironment.Build(manor.parent, TravelMaps.Get(destination));
                plaza?.Spawn(map);
            }
            catch (System.Exception exception)
            {
                if (map != null)
                {
                    map.gameObject.SetActive(false);
                    Destroy(map.gameObject);
                }
                error = "场景暂时无法进入，请重试";
                Debug.LogException(exception);
                return false;
            }
            // Preserve the player object, health, tuning and camera; only transient motion is cleared.
            arena.Effects.Clear();
            arena.Player.ResetAlchemyBattle();
            arena.Resources.PlazaBattle.EndBattle();
            manor.gameObject.SetActive(false);
            if (Current == TravelDestination.Manor)
            {
                manorEnemies.Clear();
                foreach (var enemy in arena.Enemies)
                    if (enemy != null)
                    {
                        manorEnemies.Add((enemy, enemy.gameObject.activeSelf));
                        enemy.gameObject.SetActive(false);
                    }
                foreach (var entry in manorEnemies) arena.UnregisterEnemy(entry.enemy);
            }
            else UnloadMap();
            Current = destination;
            ActiveMap = map;
            ascension = nextChallenge;
            Plaza = plaza;
            arena.WorldCamera.backgroundColor = map.Definition.MistColor;
            arena.Player.Teleport(map.Definition.Entry);
            Physics2D.SyncTransforms();
            if (destination == TravelDestination.Wilderness)
                (wildernessEncounter ??= new WildernessEncounter()).SpawnPack(arena, map);
            if (destination == TravelDestination.HiddenCavern) FoxDemon.Spawn(arena, map, foxArt);
            if (destination == TravelDestination.FinalBattle)
                EvilCultivatorBoss.Spawn(arena, map, finalBossStyle);
            if (destination == TravelDestination.HealingLodge) PlaceTreatmentMarker(map);
            if (destination == TravelDestination.Tribulation)
            {
                var center = TravelMaps.TribulationCenter;
                tribulationMarker = DemoArt.InteractionLight("渡劫光点", map.transform,
                    map.Definition.Ground(center.x, center.y), 1210, roundCore: true);
            }
            if (destination == TravelDestination.Market)
            {
                pillStall.BeginVisit(arena.Player.Realm);
                treasureStall.BeginVisit(arena.Player.Realm);
                var position = TravelMaps.MarketPortal;
                Portal = TeleportFormation.Spawn(map, map.Definition.Ground(position.x, position.y), clearanceRadius: .9f);
                pillStallMarker = DemoArt.InteractionLight("丹药摊光球", map.transform, map.Definition.Ground(421, 305), 1210, roundCore: true);
                treasureStallMarker = DemoArt.InteractionLight("法器摊光球", map.transform, map.Definition.Ground(1130, 612), 1210, roundCore: true);
            }
            if (destination == TravelDestination.ScriptureLibrary)
            {
                var desk = TravelMaps.ScriptureDesk;
                scriptureDeskMarker = DemoArt.InteractionLight("藏经阁抄经桌光点", map.transform,
                    map.Definition.Ground(desk.x, desk.y), 1210, roundCore: true);
                var exit = TravelMaps.ScripturePortal;
                Portal = TeleportFormation.Spawn(map, map.Definition.Ground(exit.x, exit.y), clearanceRadius: .9f);
            }
            if (ascension != null) ascension.SpawnNext(arena, map);
            var resources = arena.Resources;
            resources.TryChangeFortunePoints(-FortuneCost(destination));
            plaza?.MarkSeen();
            if (destination == TravelDestination.ScriptureLibrary) resources.LastScriptureLibraryRealm = arena.Player.Realm;
            if (UsesServiceVisit(destination)) resources.UseServiceVisit();
            if (destination == TravelDestination.FinalBattle && resources.FortunePoints == 0)
                resources.FinalBattleEnteredOnExhaustion = true;
            CloseModal();
            arena.CameraRig.ResetFeedback();
            return true;
        }

        void CloseModal()
        {
            IsSelectionOpen = false;
            IsChallengeDecisionOpen = false;
            IsTribulationDecisionOpen = false;
            IsTreatmentOpen = false;
            Plaza?.Close();
            OpenStall = null;
            lootChoices.Clear();
            LootSpiritStones = 0;
            DefeatedChallenger = null;
            error = null;
            waitingForRelease = true;
            releaseAfterFrame = Time.frameCount;
            if (arena.Paused) arena.TogglePause();
        }

        public void ResetForRestart()
        {
            RestoreManor();
            manorEnemies.Clear();
        }

        public void ReturnHome()
        {
            if (ascension != null && arena.Player.IsAlive)
                CreditSpiritStones(ascension.TakePendingSpiritStones());
            RestoreManor();
            arena.Player.ResetAlchemyBattle();
            arena.Resources.PlazaBattle.EndBattle();
            foreach (var entry in manorEnemies)
                if (entry.enemy != null) entry.enemy.gameObject.SetActive(entry.active);
            manorEnemies.Clear();
            arena.Player.Teleport(ManorEnvironment.SpawnPoint);
            Physics2D.SyncTransforms();
        }

        void RestoreManor()
        {
            if (HasModal) CloseModal();
            UnloadMap();
            foreach (var entry in manorEnemies)
                if (entry.enemy != null) arena.RegisterEnemy(entry.enemy);
            Current = TravelDestination.Manor;
            arena.Player.SetRealm(arena.Resources.FoundationTribulationCleared
                ? CultivationRealm.FoundationEstablishment : CultivationRealm.QiRefining);
            manor.gameObject.SetActive(true);
            arena.WorldCamera.backgroundColor = manorBackground;
            gateArmed = true;
        }

        void UnloadMap()
        {
            if (ActiveMap != null)
            {
                foreach (var enemy in ActiveMap.GetComponentsInChildren<SlashEnemy>(true))
                    arena.UnregisterEnemy(enemy);
                ActiveMap.gameObject.SetActive(false);
                Destroy(ActiveMap.gameObject);
            }
            ActiveMap = null;
            Portal = null;
            tribulation = null;
            tribulationMarker = null;
            TribulationCleared = false;
            treatmentMarker = null;
            pillStallMarker = treasureStallMarker = null;
            scriptureDeskMarker = null;
            ascension = null;
            Plaza = null;
        }
    }
}
