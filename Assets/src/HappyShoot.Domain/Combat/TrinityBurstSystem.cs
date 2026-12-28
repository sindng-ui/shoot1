using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// OCP policy interface defining trigger thresholds, cooldown, radii, multipliers, and party reward
    /// for the 3-hero Trinity Burst combo ultimate.
    /// </summary>
    public interface ITrinityBurstPolicy
    {
        int RequiredResonanceChain { get; }
        float ChainWindowSeconds { get; }
        float CooldownSeconds { get; }
        float VortexRadius { get; }
        float CataclysmRadius { get; }
        float VolleyRadius { get; }
        float WarriorVortexBaseDamage { get; }
        float WizardCataclysmBaseDamage { get; }
        float RangerVolleyBaseDamage { get; }
        float BossEliteVolleyBonusMultiplier { get; }
        float PartyHealRatio { get; }
    }

    public sealed class DefaultTrinityBurstPolicy : ITrinityBurstPolicy
    {
        public int RequiredResonanceChain => 3;
        public float ChainWindowSeconds => 8.0f;
        public float CooldownSeconds => 18.0f;
        public float VortexRadius => 8.5f;
        public float CataclysmRadius => 7.5f;
        public float VolleyRadius => 8.5f;
        public float WarriorVortexBaseDamage => 160f;
        public float WizardCataclysmBaseDamage => 260f;
        public float RangerVolleyBaseDamage => 180f;
        public float BossEliteVolleyBonusMultiplier => 1.35f;
        public float PartyHealRatio => 0.15f;
    }

    /// <summary>
    /// Zero-GC Pure C# 3-Hero Ultimate ("Trinity Burst") orchestrator (SOLID SRP/OCP/DIP).
    /// Triggered by either:
    ///   (0) 3 consecutive Tag-In Elemental Resonances within the chain window (2+ unlocked heroes), or
    ///   (1) Tag-In leader swap while Awakening Fever is active (2+ unlocked heroes).
    /// Executes a 3-stage combo:
    ///   1. Warrior Gravity Vortex (8.5m pull + 1.5s freeze + physical slam)
    ///   2. Wizard Arcane Cataclysm (7.5m Fire + Burn + Shock explosion)
    ///   3. Ranger Astral Volley (8.5m Lightning barrage with +35% vs Boss/Elite)
    ///   + 15% MaxHP heal for all unlocked living heroes & full Tag-In cooldown reset.
    /// </summary>
    public sealed class TrinityBurstSystem
    {
        public const int TriggerSourceResonanceChain = 0;
        public const int TriggerSourceFeverTagIn = 1;

        private readonly ITrinityBurstPolicy _policy;
        private readonly EventBus _eventBus;
        private readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(96);
        private readonly HashSet<int> _affectedIds = new HashSet<int>(96);

        public float CooldownRemaining { get; private set; }
        public int ResonanceChainCount { get; private set; }
        public float ChainWindowRemaining { get; private set; }
        public int ExecutionCount { get; private set; }
        public bool IsReady => CooldownRemaining <= 0f;
        public ITrinityBurstPolicy Policy => _policy;

        public TrinityBurstSystem(ITrinityBurstPolicy policy = null, EventBus eventBus = null)
        {
            _policy = policy ?? new DefaultTrinityBurstPolicy();
            _eventBus = eventBus;
        }

        public void Reset()
        {
            CooldownRemaining = 0f;
            ResonanceChainCount = 0;
            ChainWindowRemaining = 0f;
            ExecutionCount = 0;
            _affectedIds.Clear();
        }

        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaTime);
            }

            if (ChainWindowRemaining > 0f)
            {
                ChainWindowRemaining = Math.Max(0f, ChainWindowRemaining - deltaTime);
                if (ChainWindowRemaining <= 0f)
                {
                    ResonanceChainCount = 0;
                }
            }
        }

        public bool NotifyTagResonance(ExpeditionParty party, ISpatialGrid2D grid)
        {
            if (party == null || CountUnlockedMembers(party) < 2) return false;

            ResonanceChainCount++;
            ChainWindowRemaining = _policy.ChainWindowSeconds;

            if (ResonanceChainCount >= _policy.RequiredResonanceChain && IsReady)
            {
                ResonanceChainCount = 0;
                ChainWindowRemaining = 0f;
                return ExecuteTrinityBurst(party, grid, TriggerSourceResonanceChain);
            }

            return false;
        }

        public bool TryTriggerOnFeverTagIn(ExpeditionParty party, ISpatialGrid2D grid, bool isFeverActive)
        {
            if (!isFeverActive || !IsReady || party == null || CountUnlockedMembers(party) < 2)
            {
                return false;
            }

            ResonanceChainCount = 0;
            ChainWindowRemaining = 0f;
            return ExecuteTrinityBurst(party, grid, TriggerSourceFeverTagIn);
        }

        public bool ExecuteTrinityBurst(ExpeditionParty party, ISpatialGrid2D grid, int triggerSource)
        {
            if (party == null || party.ActiveLeader == null) return false;

            PlayerEntity leader = party.ActiveLeader;
            float ap = Math.Max(0.5f, leader.Stats.AttackPowerMultiplier);
            float area = Math.Max(0.75f, leader.Stats.AreaMultiplier);
            Vector2D center = leader.Position;
            var typedGrid = grid as SpatialGrid2D<MonsterEntity>;

            _affectedIds.Clear();
            float totalDamage = 0f;

            if (grid != null)
            {
                // Stage 1 — Warrior Gravity Vortex: 8.5m inward pull + 1.5s deep freeze + physical slam
                float vortexRadius = _policy.VortexRadius * area;
                float vortexDmg = _policy.WarriorVortexBaseDamage * ap;
                int count1 = grid.QueryRadiusNonAlloc(center, vortexRadius, _queryBuffer);
                for (int i = 0; i < count1; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        Vector2D toCenter = center - m.Position;
                        float dist = toCenter.Magnitude;
                        if (dist > 0.65f)
                        {
                            Vector2D pullDir = toCenter / dist;
                            float pullAmount = Math.Min(dist * 0.55f, 3.2f);
                            m.ApplyDisplacement(pullDir * pullAmount);
                            typedGrid?.UpdatePosition(m);
                        }
                        m.ApplyFreeze(1.5f);
                        totalDamage += CombatHitResolver.ResolveHit(
                            leader, m, vortexDmg, DamageType.Default,
                            center, grid, _eventBus, RuneModifiers.None, SkillIds.TrinityBurst);
                        _affectedIds.Add(m.Id);
                    }
                }

                // Stage 2 — Wizard Arcane Cataclysm: 7.5m Fireball detonation + Burn & Shock priming
                float cataclysmRadius = _policy.CataclysmRadius * area;
                float cataclysmDmg = _policy.WizardCataclysmBaseDamage * ap;
                float statusDot = 18f * ap;
                int count2 = grid.QueryRadiusNonAlloc(center, cataclysmRadius, _queryBuffer);
                for (int i = 0; i < count2; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        m.ApplyBurn(4.0f, statusDot);
                        m.ApplyShock(4.0f, statusDot, 0.20f);
                        totalDamage += CombatHitResolver.ResolveHit(
                            leader, m, cataclysmDmg, DamageType.Fireball,
                            center, grid, _eventBus, RuneModifiers.None, SkillIds.TrinityBurst);
                        _affectedIds.Add(m.Id);
                    }
                }

                // Stage 3 — Ranger Astral Volley: 8.5m Lightning barrage (+35% vs Boss/Elite, detonates reactions)
                float volleyRadius = _policy.VolleyRadius * area;
                float baseVolleyDmg = _policy.RangerVolleyBaseDamage * ap;
                int count3 = grid.QueryRadiusNonAlloc(center, volleyRadius, _queryBuffer);
                for (int i = 0; i < count3; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        bool isHighValue = m.IsBoss || m.IsElite;
                        float volleyDmg = isHighValue
                            ? baseVolleyDmg * _policy.BossEliteVolleyBonusMultiplier
                            : baseVolleyDmg;
                        totalDamage += CombatHitResolver.ResolveHit(
                            leader, m, volleyDmg, DamageType.Lightning,
                            center, grid, _eventBus, RuneModifiers.None, SkillIds.TrinityBurst);
                        _affectedIds.Add(m.Id);
                    }
                }
            }

            // Party-wide 15% MaxHP heal + full Tag-In cooldown reset
            var slots = party.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.IsUnlocked && slot.Hero != null && !slot.Hero.IsDead)
                {
                    slot.Hero.Heal(slot.Hero.Stats.MaxHealth * _policy.PartyHealRatio);
                }
            }
            party.ResetAllTagInCooldowns();

            CooldownRemaining = _policy.CooldownSeconds;
            ExecutionCount++;

            float visualRadius = _policy.VortexRadius * area;
            _eventBus?.Publish(new TrinityBurstExecutedEvent(
                center,
                visualRadius,
                totalDamage,
                _affectedIds.Count,
                triggerSource,
                party.ActiveLeaderClass));
            _eventBus?.Publish(new BattleBannerEvent(
                "트라이니티 버스트!",
                "3영웅 합동 필살기 작렬! 파티 체력 15% 회복 & 태그 쿨 초기화!",
                "star",
                duration: 2.4f,
                colorTheme: 4));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, volume: 1.0f));
            return true;
        }

        private static int CountUnlockedMembers(ExpeditionParty party)
        {
            var slots = party.Slots;
            int unlocked = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].IsUnlocked) unlocked++;
            }
            return unlocked;
        }
    }
}
