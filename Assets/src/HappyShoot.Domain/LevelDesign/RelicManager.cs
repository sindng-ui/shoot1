using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# Ancient Relic system (12 rule-bending relics, 3 active in-run slots, progressive unlocks).
    /// Zero-GC during gameplay via pre-allocated query buffers and boolean flag cache.
    /// </summary>
    public sealed class RelicManager
    {
        public const int MaxEquippedSlots = 3;
        public const float ElementalConduitFeverGain = 2.5f;
        public const float ElementalConduitIcdSeconds = 1.0f;

        private readonly Dictionary<string, RelicDefinition> _catalog = new Dictionary<string, RelicDefinition>(24);
        private readonly List<RelicDefinition> _catalogList = new List<RelicDefinition>(24);
        private readonly HashSet<string> _unlockedIds = new HashSet<string>();
        private readonly List<RelicDefinition> _equipped = new List<RelicDefinition>(MaxEquippedSlots);
        private readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(32);
        private readonly List<ISpatialEntity> _corpseQueryBuffer = new List<ISpatialEntity>(32);
        private readonly List<Vector2D> _chainLineBuffer = new List<Vector2D>(6);
        private readonly EventBus _eventBus;
        private readonly Random _random;

        private float _chronoWatchTimer = 25.0f;
        private int _vampiricKillCounter;
        private float _echoPulseTimer = 9.0f;
        private float _overclockCoilTimer = 15.0f;
        private float _elementalConduitIcd;
        private bool _isResolvingCorpseBlast;

        public IReadOnlyList<RelicDefinition> AllRelics => _catalogList;
        public IReadOnlyList<RelicDefinition> EquippedRelics => _equipped;
        public int EquippedCount => _equipped.Count;
        public bool HasFreeSlot => _equipped.Count < MaxEquippedSlots;
        public int UnlockedCount => _unlockedIds.Count;

        public RelicManager(EventBus eventBus = null, int? seed = null)
        {
            _eventBus = eventBus;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            RegisterAllRelics();
            EnsureStarterUnlocks();
        }

        private void RegisterAllRelics()
        {
            Add(new RelicDefinition(RelicIds.FlameDashBoots, "화염 질주 부츠", "대시할 때마다 화염 충격파로 주변 적을 불태웁니다.", "기본 해금", true));
            Add(new RelicDefinition(RelicIds.PrismCounterCharm, "프리즘 반사 부적", "10초마다 다가오는 적 투사체 1발을 자동 역반사합니다.", "기본 해금", true));
            Add(new RelicDefinition(RelicIds.BerserkerHeart, "광전사의 심장", "HP 50% 이하일 때 치명타율 2배 & 공격력 +25%!", "기본 해금", true));
            Add(new RelicDefinition(RelicIds.VolatileCorpses, "연쇄 화약 시체", "적 처치 시 20% 확률로 최대 체력 15% 폭발!", "기본 해금", true));

            Add(new RelicDefinition(RelicIds.ChronoPocketwatch, "크로노 회중시계", "25초마다 주변 8m 적을 2.5초간 60% 감속시킵니다.", "Act 1 클리어 시 해금", false));
            Add(new RelicDefinition(RelicIds.VampiricChalice, "흡혈의 성배", "적 15체 처치마다 최대 체력 6% 즉시 회복!", "누적 처치 1,000회 달성", false));
            Add(new RelicDefinition(RelicIds.FeverCatalyst, "피버 촉매 코어", "피버 충전 속도 +25% & 피버 지속시간 +2초!", "Act 1 클리어 시 해금", false));
            Add(new RelicDefinition(RelicIds.GreedyCrown, "탐욕의 황금관", "골드 획득 +40% & 레벨업 카드 희귀도 행운 대폭 증가!", "재앙 1단계 클리어", false));
            Add(new RelicDefinition(RelicIds.MirrorCrown, "거울 군주의 왕관", "거울 반사 지속시간 +4초 & 반사 데미지 +50%!", "적 투사체 30발 반사 달성", false));
            Add(new RelicDefinition(RelicIds.TitanSlayerSigil, "거인 학살 인장", "엘리트 및 보스에게 주는 피해 +35%!", "보스 5체 처치 달성", false));
            Add(new RelicDefinition(RelicIds.ShrinePactSeal, "성소 계약의 인장", "제단·필드 오브젝트 발동 시 20% 체력 회복!", "원정 현상금 3회 완료", false));
            Add(new RelicDefinition(RelicIds.VoidEchoPrism, "공허 메아리 프리즘", "9초마다 영웅 주변 7m에 무료 공허 메아리 폭발!", "재앙 3단계 클리어", false));

            // Phase 19: 6 New Ancient Relics (Total 18)
            Add(new RelicDefinition(RelicIds.ElementalConduit, "원소 공명 도관", "원소 반응 피해 +35% & 반응 발동 시 피버 +2.5 충전 (1초 쿨)!", "누적 원소 반응 150회 달성", false));
            Add(new RelicDefinition(RelicIds.TagResonanceBell, "교대 공명의 종", "영웅 교대 쿨타임 -0.8초 & 교대 후 4초간 공격력 +22%!", "영웅 교대 30회 달성", false));
            Add(new RelicDefinition(RelicIds.ShatterCoreRing, "파쇄핵 반지", "보스 브레이크 축적 +35% & 그로기 보스 추가 피해 +20%!", "Act 2 클리어 시 해금", false));
            Add(new RelicDefinition(RelicIds.PhoenixEmberFeather, "불사조 잿빛 깃털", "치명 피해 시 런당 1회 HP 45% 부활 + 6m 화염 충격파!", "Act 3 클리어 시 해금", false, RelicRarity.Legendary));
            Add(new RelicDefinition(RelicIds.ArcaneOverclockCoil, "비전 과부하 코일", "쿨타임 감소 +12% & 15초마다 주변 5체 무료 연쇄 번개!", "Act 4 클리어 시 해금", false));
            Add(new RelicDefinition(RelicIds.CalamitySovereignCrown, "종말 군주의 왕관", "공격력 +18% · 이속 +10% · 최대 HP +20% · 보석 드랍 +2%!", "재앙 5단계 클리어", false, RelicRarity.Legendary));
        }

        private void Add(RelicDefinition def)
        {
            _catalog[def.Id] = def;
            _catalogList.Add(def);
        }

        public void EnsureStarterUnlocks()
        {
            for (int i = 0; i < RelicIds.StarterIds.Length; i++)
            {
                _unlockedIds.Add(RelicIds.StarterIds[i]);
            }
        }

        public void SyncUnlocksFromSave(UnifiedSaveData save)
        {
            EnsureStarterUnlocks();
            if (save == null) return;
            if (save.UnlockedRelicIds != null)
            {
                for (int i = 0; i < save.UnlockedRelicIds.Count; i++)
                {
                    if (_catalog.ContainsKey(save.UnlockedRelicIds[i]))
                    {
                        _unlockedIds.Add(save.UnlockedRelicIds[i]);
                    }
                }
            }
            EvaluateAndPersistUnlocks(save);
        }

        public int EvaluateAndPersistUnlocks(UnifiedSaveData save)
        {
            if (save == null) return 0;
            if (save.UnlockedRelicIds == null) save.UnlockedRelicIds = new List<string>();

            int newlyUnlocked = 0;
            void TryUnlock(string id, bool condition)
            {
                if (!condition) return;
                if (_unlockedIds.Add(id)) newlyUnlocked++;
                if (!save.UnlockedRelicIds.Contains(id)) save.UnlockedRelicIds.Add(id);
            }

            for (int i = 0; i < RelicIds.StarterIds.Length; i++) TryUnlock(RelicIds.StarterIds[i], true);
            TryUnlock(RelicIds.ChronoPocketwatch, save.HighestClearedAct >= 1);
            TryUnlock(RelicIds.FeverCatalyst, save.HighestClearedAct >= 1);
            TryUnlock(RelicIds.VampiricChalice, save.TotalKillsLifetime >= 1000);
            TryUnlock(RelicIds.GreedyCrown, save.HighestAscensionCleared >= 1);
            TryUnlock(RelicIds.MirrorCrown, save.TotalProjectilesReflected >= 30);
            TryUnlock(RelicIds.TitanSlayerSigil, save.TotalBossesDefeated >= 5);
            TryUnlock(RelicIds.ShrinePactSeal, save.TotalBountiesCompleted >= 3);
            TryUnlock(RelicIds.VoidEchoPrism, save.HighestAscensionCleared >= 3);
            TryUnlock(RelicIds.ElementalConduit, save.TotalReactionsLifetime >= 150);
            TryUnlock(RelicIds.TagResonanceBell, save.TotalSwitchCount >= 30);
            TryUnlock(RelicIds.ShatterCoreRing, save.HighestClearedAct >= 2);
            TryUnlock(RelicIds.PhoenixEmberFeather, save.HighestClearedAct >= 3);
            TryUnlock(RelicIds.ArcaneOverclockCoil, save.HighestClearedAct >= 4);
            TryUnlock(RelicIds.CalamitySovereignCrown, save.HighestAscensionCleared >= 5);

            return newlyUnlocked;
        }

        public void ResetRun()
        {
            _equipped.Clear();
            _chronoWatchTimer = 25.0f;
            _vampiricKillCounter = 0;
            _echoPulseTimer = 9.0f;
            _overclockCoilTimer = 15.0f;
            _elementalConduitIcd = 0f;
        }

        public bool TryEquipLegendaryRelic(PlayerEntity player = null, FeverGaugeSystem fever = null)
        {
            if (!HasFreeSlot) return false;
            if (!HasEquipped(RelicIds.CalamitySovereignCrown))
                return TryEquipRelic(RelicIds.CalamitySovereignCrown, player, fever);
            if (!HasEquipped(RelicIds.PhoenixEmberFeather))
                return TryEquipRelic(RelicIds.PhoenixEmberFeather, player, fever);
            return false;
        }

        public bool IsUnlocked(string relicId) => !string.IsNullOrEmpty(relicId) && _unlockedIds.Contains(relicId);

        public bool HasEquipped(string relicId)
        {
            for (int i = 0; i < _equipped.Count; i++)
            {
                if (_equipped[i].Id == relicId) return true;
            }
            return false;
        }

        public bool TryEquipRelic(string relicId, PlayerEntity player = null, FeverGaugeSystem fever = null)
        {
            if (!HasFreeSlot || string.IsNullOrEmpty(relicId) || HasEquipped(relicId)) return false;
            if (!_catalog.TryGetValue(relicId, out var def)) return false;

            _equipped.Add(def);
            ApplyModifiersTo(player, fever);
            _eventBus?.Publish(new RelicAcquiredEvent(def.Id, def.DisplayName, _equipped.Count));
            return true;
        }

        public RelicDefinition RollAvailableRelic()
        {
            if (!HasFreeSlot) return null;
            var pool = new List<RelicDefinition>(12);
            for (int i = 0; i < _catalogList.Count; i++)
            {
                var def = _catalogList[i];
                if (_unlockedIds.Contains(def.Id) && !HasEquipped(def.Id))
                {
                    pool.Add(def);
                }
            }
            if (pool.Count == 0) return null;
            return pool[_random.Next(pool.Count)];
        }

        public float GetRarityLuckBonus() => HasEquipped(RelicIds.GreedyCrown) ? 0.15f : 0f;
        public float GetGoldMultiplier() => HasEquipped(RelicIds.GreedyCrown) ? 1.40f : 1.0f;
        public float GetReactionDamageMultiplier() => HasEquipped(RelicIds.ElementalConduit) ? 1.35f : 1.0f;
        public float GetBossBreakGainMultiplier() => HasEquipped(RelicIds.ShatterCoreRing) ? 1.35f : 1.0f;
        public float GetGroggyDamageBonus() => HasEquipped(RelicIds.ShatterCoreRing) ? 0.20f : 0f;
        public float GetTagSwitchCooldownReduction() => HasEquipped(RelicIds.TagResonanceBell) ? 0.80f : 0f;
        public float GetRelicGemDropBonus() => HasEquipped(RelicIds.CalamitySovereignCrown) ? 0.02f : 0f;

        public void ApplyModifiersTo(PlayerEntity player, FeverGaugeSystem fever = null)
        {
            if (player != null)
            {
                bool berserker = HasEquipped(RelicIds.BerserkerHeart);
                bool prism = HasEquipped(RelicIds.PrismCounterCharm);
                bool mirrorCrown = HasEquipped(RelicIds.MirrorCrown);
                bool titan = HasEquipped(RelicIds.TitanSlayerSigil);
                bool crown = HasEquipped(RelicIds.CalamitySovereignCrown);
                bool coil = HasEquipped(RelicIds.ArcaneOverclockCoil);

                player.ApplyRelicStatProfile(
                    attackBonus: crown ? 0.18f : 0f,
                    moveSpeedBonus: crown ? 0.10f : 0f,
                    bossDamageMultiplier: titan ? 1.35f : 1.0f,
                    hasBerserkerHeart: berserker,
                    hasPrismCounter: prism,
                    mirrorDurationBonus: mirrorCrown ? 4.0f : 0f,
                    mirrorDamageBonus: mirrorCrown ? 1.25f : 0f);

                player.ApplyPhase19RelicProfile(
                    cdrBonus: coil ? 0.12f : 0f,
                    reactionDamageMult: GetReactionDamageMultiplier(),
                    bossBreakGainMult: GetBossBreakGainMultiplier(),
                    groggyDamageBonus: GetGroggyDamageBonus(),
                    tagSwitchCdReduction: GetTagSwitchCooldownReduction(),
                    hasPhoenixFeather: HasEquipped(RelicIds.PhoenixEmberFeather),
                    maxHpMultiplier: crown ? 1.20f : 1.0f);
            }

            if (fever != null)
            {
                bool hasCatalyst = HasEquipped(RelicIds.FeverCatalyst);
                fever.ChargeRateMultiplier = hasCatalyst ? 1.25f : 1.0f;
                fever.BonusDurationSeconds = hasCatalyst ? 2.0f : 0f;
            }
        }

        public void OnElementalReactionTriggered(PlayerEntity leader, FeverGaugeSystem fever)
        {
            if (leader == null || leader.IsDead || fever == null) return;
            if (HasEquipped(RelicIds.ElementalConduit) && _elementalConduitIcd <= 0f)
            {
                _elementalConduitIcd = ElementalConduitIcdSeconds;
                fever.AddBonusCharge(ElementalConduitFeverGain, leader);
            }
        }

        public void OnHeroSwitched(PlayerEntity newLeader, ExpeditionParty party = null)
        {
            if (newLeader == null || newLeader.IsDead || !HasEquipped(RelicIds.TagResonanceBell)) return;
            newLeader.SetRelicTagBurstBuff(4.0f, 0.22f);
            party?.ReduceSwitchCooldown(GetTagSwitchCooldownReduction());
        }

        public void OnPhoenixReviveTriggered(PlayerEntity leader, ISpatialGrid2D monsterGrid)
        {
            if (leader == null || monsterGrid == null) return;
            float dmg = 240f * leader.Stats.AttackPowerMultiplier;
            int count = monsterGrid.QueryRadiusNonAlloc(leader.Position, 6.0f, _queryBuffer);
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                {
                    CombatHitResolver.ResolveHit(
                        leader, m, dmg, DamageType.Fireball, leader.Position,
                        monsterGrid, _eventBus, RuneModifiers.None, "relic_phoenix_nova", isBonusProc: true);
                    if (m.IsActive && !m.IsDead) m.ApplyBurn(4.0f, 14f);
                }
            }
            _eventBus?.Publish(new FireballExplodedEvent(leader.Position, 6.0f, dmg));
        }

        public void OnPlayerDashed(PlayerEntity leader, ISpatialGrid2D monsterGrid)
        {
            if (leader == null || monsterGrid == null || !HasEquipped(RelicIds.FlameDashBoots)) return;
            int count = monsterGrid.QueryRadiusNonAlloc(leader.Position, 3.2f, _queryBuffer);
            float dmg = 45f * leader.Stats.AttackPowerMultiplier;
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                {
                    CombatHitResolver.ResolveHit(
                        leader, m, dmg, DamageType.Fireball, leader.Position,
                        monsterGrid, _eventBus, RuneModifiers.None, "relic_flame_dash", isBonusProc: true);
                    if (m.IsActive && !m.IsDead) m.ApplyBurn(4.0f, 10f);
                }
            }
        }

        public void OnMonsterKilled(PlayerEntity leader, Vector2D deathPos, float killedMaxHp, ISpatialGrid2D monsterGrid)
        {
            if (leader == null || leader.IsDead) return;

            if (HasEquipped(RelicIds.VampiricChalice))
            {
                _vampiricKillCounter++;
                if (_vampiricKillCounter >= 15)
                {
                    _vampiricKillCounter = 0;
                    leader.Heal(leader.Stats.MaxHealth * 0.06f);
                }
            }

            if (!_isResolvingCorpseBlast && HasEquipped(RelicIds.VolatileCorpses) && monsterGrid != null && _random.NextDouble() < 0.20)
            {
                _isResolvingCorpseBlast = true;
                try
                {
                    float dmg = Math.Max(18f, killedMaxHp * 0.15f);
                    int count = monsterGrid.QueryRadiusNonAlloc(deathPos, 2.8f, _corpseQueryBuffer);
                    for (int i = 0; i < count; i++)
                    {
                        if (_corpseQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            CombatHitResolver.ResolveHit(
                                leader, m, dmg, DamageType.Fireball, deathPos,
                                monsterGrid, _eventBus, RuneModifiers.None, "relic_corpse_blast", isBonusProc: true);
                        }
                    }
                }
                finally
                {
                    _isResolvingCorpseBlast = false;
                }
            }
        }

        public void OnFieldOrShrineActivated(PlayerEntity leader)
        {
            if (leader != null && !leader.IsDead && HasEquipped(RelicIds.ShrinePactSeal))
            {
                leader.Heal(leader.Stats.MaxHealth * 0.20f);
            }
        }

        public void Update(float deltaTime, PlayerEntity leader, ISpatialGrid2D monsterGrid)
        {
            if (deltaTime <= 0f) return;
            if (_elementalConduitIcd > 0f)
            {
                _elementalConduitIcd = Math.Max(0f, _elementalConduitIcd - deltaTime);
            }
            if (leader == null || leader.IsDead || monsterGrid == null) return;

            if (HasEquipped(RelicIds.ChronoPocketwatch))
            {
                _chronoWatchTimer -= deltaTime;
                if (_chronoWatchTimer <= 0f)
                {
                    _chronoWatchTimer = 25.0f;
                    int count = monsterGrid.QueryRadiusNonAlloc(leader.Position, 8.0f, _queryBuffer);
                    for (int i = 0; i < count; i++)
                    {
                        if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            m.ApplyChill(2.5f, 0.60f);
                        }
                    }
                }
            }

            if (HasEquipped(RelicIds.VoidEchoPrism))
            {
                _echoPulseTimer -= deltaTime;
                if (_echoPulseTimer <= 0f)
                {
                    _echoPulseTimer = 9.0f;
                    float dmg = 95f * leader.Stats.AttackPowerMultiplier;
                    int count = monsterGrid.QueryRadiusNonAlloc(leader.Position, 7.0f, _queryBuffer);
                    for (int i = 0; i < count; i++)
                    {
                        if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            CombatHitResolver.ResolveHit(
                                leader, m, dmg, DamageType.Lightning, leader.Position,
                                monsterGrid, _eventBus, RuneModifiers.None, "relic_void_echo", isBonusProc: true);
                        }
                    }
                }
            }

            if (HasEquipped(RelicIds.ArcaneOverclockCoil))
            {
                _overclockCoilTimer -= deltaTime;
                if (_overclockCoilTimer <= 0f)
                {
                    _overclockCoilTimer = 15.0f;
                    float dmg = 85f * leader.Stats.AttackPowerMultiplier;
                    int count = monsterGrid.QueryRadiusNonAlloc(leader.Position, 8.0f, _queryBuffer);
                    _chainLineBuffer.Clear();
                    _chainLineBuffer.Add(leader.Position);
                    int struck = 0;
                    for (int i = 0; i < count && struck < 5; i++)
                    {
                        if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            CombatHitResolver.ResolveHit(
                                leader, m, dmg, DamageType.Lightning, leader.Position,
                                monsterGrid, _eventBus, RuneModifiers.None, "relic_overclock_coil", isBonusProc: true);
                            if (m.IsActive && !m.IsDead) m.ApplyShock(3.0f, dmg * 0.10f, 0.15f);
                            _chainLineBuffer.Add(m.Position);
                            struck++;
                        }
                    }
                    if (_chainLineBuffer.Count > 1)
                    {
                        _eventBus?.Publish(new ChainLightningExecutedEvent(leader.Position, _chainLineBuffer, dmg));
                    }
                }
            }
        }
    }
}
