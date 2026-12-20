using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Progression
{
    /// <summary>
    /// Zero-GC pure C# processor that executes all 36 elemental awakening branch nodes
    /// (Wizard 12 + Warrior 12 + Ranger 12) and elemental passive DoT bonuses in combat.
    /// Uses preallocated buffers and internal recursion-guard cooldowns to guarantee O(1) cost.
    /// </summary>
    public class ElementalAwakeningProcessor
    {
        private struct LavaZone
        {
            public Vector2D Position;
            public float Radius;
            public float RemainingDuration;
            public float TickTimer;
            public float DamagePerTick;
        }

        private readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(64);
        private readonly List<MonsterEntity> _secondaryBuffer = new List<MonsterEntity>(16);
        private readonly List<Vector2D> _chainPosBuffer = new List<Vector2D>(8);
        private readonly HashSet<int> _chainVisited = new HashSet<int>();
        private readonly LavaZone[] _lavaZones = new LavaZone[4];
        private int _activeLavaCount;

        private Random _random;

        // Periodic timers & anti-recursion cooldowns
        private float _autoMeteorTimer;
        private float _frostAuraTimer;
        private float _autoTurretTimer;
        private float _chainExplosionCooldown;
        private float _elecKillCooldown;
        private float _elecHitCooldown;
        private float _empCooldown;
        private float _phoenixRemaining;
        private float _phoenixTickTimer;
        private int _warriorHitCounter;
        private int _rangerHitCounter;

        public ElementalAwakeningProcessor(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public void SetRandom(Random random)
        {
            if (random != null) _random = random;
        }

        private bool RollChance(float chance)
        {
            if (chance <= 0f) return false;
            if (chance >= 1f) return true;
            return _random.NextDouble() < chance;
        }

        /// <summary>
        /// Computes Burn DoT damage per tick including Wizard m_fire1 (+50%) and passive_ignition (+15%/lv).
        /// </summary>
        public static float ComputeBurnDot(PlayerEntity caster, float baseDot)
        {
            if (caster == null) return baseDot;
            float mult = 1f;
            if (caster.ProgressionFlags.MFireDotBoost && caster.ProgressionFlags.MFireDotMultiplier > 0f)
            {
                mult += caster.ProgressionFlags.MFireDotMultiplier;
            }
            int ignitionLv = caster.GetPassiveLevel("passive_ignition");
            if (ignitionLv > 0)
            {
                mult += ignitionLv * 0.15f;
            }
            return baseDot * mult;
        }

        /// <summary>
        /// Computes Shock DoT damage per tick including passive_overcharge (+15%/lv).
        /// </summary>
        public static float ComputeShockDot(PlayerEntity caster, float baseDot)
        {
            if (caster == null) return baseDot;
            int overchargeLv = caster.GetPassiveLevel("passive_overcharge");
            if (overchargeLv > 0)
            {
                return baseDot * (1f + overchargeLv * 0.15f);
            }
            return baseDot;
        }

        /// <summary>
        /// Per-frame tick for periodic elemental awakening effects (auto meteor, frost aura,
        /// burning chain explosion, EMP storm, lava zones, ice turret, phoenix).
        /// </summary>
        public void Tick(
            PlayerEntity player,
            float deltaTime,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr,
            EventBus eventBus)
        {
            if (player == null || player.IsDead || deltaTime <= 0f) return;

            if (_chainExplosionCooldown > 0f) _chainExplosionCooldown -= deltaTime;
            if (_elecKillCooldown > 0f) _elecKillCooldown -= deltaTime;
            if (_elecHitCooldown > 0f) _elecHitCooldown -= deltaTime;
            if (_empCooldown > 0f) _empCooldown -= deltaTime;

            if (enemyGrid == null) return;

            var f = player.ProgressionFlags;
            float ap = player.Stats.AttackPowerMultiplier;

            // ── Wizard Fire 3: Auto Small Meteor every N seconds ──
            if (f.MFireAutoMeteor)
            {
                float interval = f.MFireAutoMeteorInterval > 0.1f ? f.MFireAutoMeteorInterval : 10f;
                _autoMeteorTimer += deltaTime;
                if (_autoMeteorTimer >= interval)
                {
                    var target = FindClosestAlive(enemyGrid, player.Position, 10.5f, -1);
                    if (target != null)
                    {
                        _autoMeteorTimer = 0f;
                        float dmg = 45f * ap;
                        float radius = 2.5f * player.Stats.AreaMultiplier;
                        DealAoEFire(player, target.Position, radius, dmg, 4.0f, enemyGrid, eventBus);
                    }
                }
            }

            // ── Wizard Fire 4: 3+ burning enemies -> spontaneous chain explosion ──
            if (f.MFireChainExplosion && _chainExplosionCooldown <= 0f)
            {
                _secondaryBuffer.Clear();
                int count = enemyGrid.QueryRadiusNonAlloc(player.Position, 7.5f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.IsBurning)
                    {
                        _secondaryBuffer.Add(m);
                    }
                }
                if (_secondaryBuffer.Count >= 3)
                {
                    _chainExplosionCooldown = 1.5f;
                    float blastDmg = 35f * ap;
                    int maxBlasts = Math.Min(_secondaryBuffer.Count, 5);
                    for (int i = 0; i < maxBlasts; i++)
                    {
                        var burningTarget = _secondaryBuffer[i];
                        if (burningTarget.IsActive && !burningTarget.IsDead)
                        {
                            DealAoEFire(player, burningTarget.Position, 2.2f, blastDmg, 3.0f, enemyGrid, eventBus);
                        }
                    }
                }
            }

            // ── Wizard Ice 4: Passive Frost Aura (5m slow every 0.5s) ──
            if (f.MIceFrostAura)
            {
                _frostAuraTimer += deltaTime;
                if (_frostAuraTimer >= 0.5f)
                {
                    _frostAuraTimer = 0f;
                    int count = enemyGrid.QueryRadiusNonAlloc(player.Position, 5.0f, _queryBuffer);
                    for (int i = 0; i < count; i++)
                    {
                        if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                        {
                            m.ApplyChill(1.0f, 0.35f);
                        }
                    }
                }
            }

            // ── Warrior Lightning 2: 5+ shocked enemies -> EMP Storm Overload ──
            if (f.WElecStormOverload && _empCooldown <= 0f)
            {
                _secondaryBuffer.Clear();
                int count = enemyGrid.QueryRadiusNonAlloc(player.Position, 7.0f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.IsShocked)
                    {
                        _secondaryBuffer.Add(m);
                    }
                }
                if (_secondaryBuffer.Count >= 5)
                {
                    _empCooldown = 2.0f;
                    float empDmg = 45f * ap;
                    _chainPosBuffer.Clear();
                    for (int i = 0; i < _secondaryBuffer.Count; i++)
                    {
                        var m = _secondaryBuffer[i];
                        if (m.IsActive && !m.IsDead)
                        {
                            m.TakeDamage(empDmg, false, DamageType.Lightning, player.Position);
                            if (_chainPosBuffer.Count < 8) _chainPosBuffer.Add(m.Position);
                        }
                    }
                    if (_chainPosBuffer.Count > 0)
                    {
                        eventBus?.Publish(new ChainLightningExecutedEvent(player.Position, _chainPosBuffer, empDmg));
                    }
                }
            }

            // ── Warrior Fire 4: Active Lava Zones ──
            if (_activeLavaCount > 0)
            {
                for (int i = _activeLavaCount - 1; i >= 0; i--)
                {
                    _lavaZones[i].RemainingDuration -= deltaTime;
                    _lavaZones[i].TickTimer += deltaTime;
                    if (_lavaZones[i].TickTimer >= 0.5f)
                    {
                        _lavaZones[i].TickTimer = 0f;
                        int hit = enemyGrid.QueryRadiusNonAlloc(_lavaZones[i].Position, _lavaZones[i].Radius, _queryBuffer);
                        for (int j = 0; j < hit; j++)
                        {
                            if (_queryBuffer[j] is MonsterEntity m && m.IsActive && !m.IsDead)
                            {
                                m.ApplyBurn(3.0f, ComputeBurnDot(player, _lavaZones[i].DamagePerTick * 0.25f));
                                m.TakeDamage(_lavaZones[i].DamagePerTick, false, DamageType.BurnDot, _lavaZones[i].Position);
                            }
                        }
                    }

                    if (_lavaZones[i].RemainingDuration <= 0f)
                    {
                        _lavaZones[i] = _lavaZones[_activeLavaCount - 1];
                        _activeLavaCount--;
                    }
                }
            }

            // ── Ranger Ice 4: Auto Ice Arrow Turret every N seconds ──
            if (f.RIceAutoTurret)
            {
                float interval = f.RIceAutoTurretInterval > 0.1f ? f.RIceAutoTurretInterval : 10f;
                _autoTurretTimer += deltaTime;
                if (_autoTurretTimer >= interval)
                {
                    var target = FindClosestAlive(enemyGrid, player.Position, 11.0f, -1);
                    if (target != null)
                    {
                        _autoTurretTimer = 0f;
                        float dmg = 30f * ap;
                        if (projMgr != null)
                        {
                            Vector2D dir = (target.Position - player.Position).Normalized;
                            projMgr.LaunchProjectile(player.Position, dir, 18f, dmg, 4, 2.0f, 0f, 0f,
                                player.Stats.CritChance, player.Stats.CritDamageMultiplier, player, default, "r_ice4_turret");
                        }
                        else
                        {
                            target.ApplyChill(2.5f, 0.40f);
                            target.TakeDamage(dmg, false, DamageType.Ice, player.Position);
                        }
                    }
                }
            }

            // ── Ranger Fire 4: Active Phoenix Flame Sweeps ──
            if (_phoenixRemaining > 0f)
            {
                _phoenixRemaining -= deltaTime;
                _phoenixTickTimer += deltaTime;
                if (_phoenixTickTimer >= 0.8f)
                {
                    _phoenixTickTimer = 0f;
                    var target = FindClosestAlive(enemyGrid, player.Position, 9.0f, -1);
                    if (target != null)
                    {
                        DealAoEFire(player, target.Position, 2.2f, 32f * ap, 3.0f, enemyGrid, eventBus);
                    }
                }
            }
        }

        /// <summary>
        /// Processes all on-hit / on-crit awakening procs for Wizard, Warrior, and Ranger.
        /// Called once per primary skill hit (never on secondary bonus procs).
        /// </summary>
        public void OnSkillHit(
            PlayerEntity caster,
            MonsterEntity target,
            float dealtDamage,
            bool isCrit,
            DamageType damageType,
            string skillId,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (caster == null || target == null) return;

            var f = caster.ProgressionFlags;
            float ap = caster.Stats.AttackPowerMultiplier;
            bool isMagic = damageType == DamageType.Fireball || damageType == DamageType.Ice || damageType == DamageType.Lightning
                || skillId == "fireball" || skillId == "meteor_strike" || skillId == "blizzard"
                || skillId == "glacial_cataclysm" || skillId == "chain_lightning" || skillId == "gigastorm_lightning"
                || skillId == "frost_nova";

            // ── Wizard Ice 3: All magic 10% chance freeze ──
            if (f.MIceChanceFreeze && isMagic && !target.IsDead && RollChance(f.MIceFreezeChance))
            {
                target.ApplyFreeze(1.5f);
            }

            // ── Wizard Lightning 3: All magic 10% auto mini chain lightning ──
            if (f.MElecChainOnHit && isMagic && _elecHitCooldown <= 0f && grid != null && RollChance(f.MElecChainOnHitChance))
            {
                _elecHitCooldown = 0.25f;
                FireBonusChain(caster, target.Position, 2, 22f * ap, 4.5f, grid, eventBus, target.Id);
            }

            // ══ Warrior Elemental Nodes ══
            bool isSlash = skillId == "slash" || skillId == "blood_eater";
            bool isWhirlwind = skillId == "whirlwind" || skillId == "tempest_whirlwind";
            bool isStomp = skillId == "ground_stomp" || skillId == "earthshaker";

            if (isSlash)
            {
                if (f.WFireBurnOnHit && !target.IsDead)
                {
                    target.ApplyBurn(f.WFireBurnDuration > 0f ? f.WFireBurnDuration : 3.0f, ComputeBurnDot(caster, dealtDamage * 0.15f));
                }
                if (f.WIceChillOnHit && !target.IsDead)
                {
                    target.ApplyChill(3.0f, f.WIceChillSlowFactor > 0f ? f.WIceChillSlowFactor : 0.40f);
                }
                if (f.WElecShockOnHit && !target.IsDead)
                {
                    target.ApplyShock(4.0f, ComputeShockDot(caster, dealtDamage * 0.12f), f.WElecShockAmplify > 0f ? f.WElecShockAmplify : 0.15f);
                }
            }

            if (isWhirlwind)
            {
                if (f.WFireWhirlwindAura && !target.IsDead)
                {
                    target.ApplyBurn(3.0f, ComputeBurnDot(caster, dealtDamage * 0.14f));
                }
                if (f.WElecWhirlwindDischarge && _elecHitCooldown <= 0f && grid != null)
                {
                    _elecHitCooldown = 0.35f;
                    FireBonusChain(caster, target.Position, 3, 20f * ap, 4.5f, grid, eventBus, target.Id);
                }
            }

            if (isStomp)
            {
                if (f.WFireGroundLava)
                {
                    SpawnLavaZone(target.Position, 2.2f, 5.0f, 18f * ap);
                }
                if (f.WIceStompFreeze && !target.IsDead)
                {
                    target.ApplyFreeze(f.WIceFreezeDuration > 0f ? f.WIceFreezeDuration : 1.5f);
                }
            }

            if (f.WIceShatterExecute && !target.IsDead && (target.IsChilled || target.IsFrozen) && RollChance(f.WIceShatterChance))
            {
                float execDmg = target.IsBoss ? dealtDamage : target.CurrentHealth + 10f;
                target.TakeDamage(execDmg, true, DamageType.Ice, caster.Position);
            }

            if (f.WElecThunderStrike && (isSlash || isWhirlwind || isStomp))
            {
                _warriorHitCounter++;
                if (_warriorHitCounter >= 4)
                {
                    _warriorHitCounter = 0;
                    if (!target.IsDead)
                    {
                        float boltDmg = 40f * ap;
                        target.ApplyShock(4.0f, ComputeShockDot(caster, boltDmg * 0.12f), f.WElecShockAmplify);
                        target.TakeDamage(boltDmg, false, DamageType.Lightning, caster.Position);
                        _chainPosBuffer.Clear();
                        _chainPosBuffer.Add(target.Position);
                        eventBus?.Publish(new ChainLightningExecutedEvent(caster.Position, _chainPosBuffer, boltDmg));
                    }
                }
            }

            // ══ Ranger Elemental Nodes ══
            bool isArrow = damageType == DamageType.Arrow || skillId == "bow" || skillId == "storm_bow" || skillId == "r_ice4_turret";
            bool isGlaive = damageType == DamageType.WindGlaive || skillId == "glaive" || skillId == "phantom_glaive";
            bool isRain = damageType == DamageType.StellarRain || skillId == "arrow_rain" || skillId == "stellar_rain";

            if (isArrow)
            {
                if (f.RFireBurnOnHit && !target.IsDead)
                {
                    target.ApplyBurn(f.RFireBurnDuration > 0f ? f.RFireBurnDuration : 3.0f, ComputeBurnDot(caster, dealtDamage * 0.15f));
                }
                if (f.RIceChillOnHit && !target.IsDead)
                {
                    target.ApplyChill(3.0f, f.RIceChillSlowFactor > 0f ? f.RIceChillSlowFactor : 0.40f);
                }
                if ((f.RElecShockOnHit || f.RElecFullPierce) && !target.IsDead)
                {
                    target.ApplyShock(4.0f, ComputeShockDot(caster, dealtDamage * 0.12f), f.RElecShockAmplify > 0f ? f.RElecShockAmplify : 0.15f);
                }
            }

            if (isGlaive && f.RIceGlaiveFrost && !target.IsDead)
            {
                target.ApplyFreeze(f.RIceGlaiveFreezeDuration > 0f ? f.RIceGlaiveFreezeDuration : 0.8f);
            }

            if (isRain && f.RFireMeteorRain && !target.IsDead)
            {
                target.ApplyBurn(2.5f, ComputeBurnDot(caster, dealtDamage * 0.16f));
            }

            if (f.RFireCritExplosion && isCrit && target.IsBurning && grid != null)
            {
                DealAoEFire(caster, target.Position, 1.8f, dealtDamage * 0.60f, 3.0f, grid, eventBus, target.Id);
            }

            if (f.RFirePhoenixSummon && (isArrow || isGlaive || isRain))
            {
                _rangerHitCounter++;
                int threshold = f.RFirePhoenixHitThreshold > 0 ? f.RFirePhoenixHitThreshold : 5;
                if (_rangerHitCounter >= threshold)
                {
                    _rangerHitCounter = 0;
                    _phoenixRemaining = Math.Max(_phoenixRemaining, 8.0f);
                }
            }

            if (f.RElecChainJump && target.IsShocked && _elecHitCooldown <= 0f && grid != null)
            {
                _elecHitCooldown = 0.25f;
                int jumpCount = f.RElecChainCount > 0 ? f.RElecChainCount : 2;
                FireBonusChain(caster, target.Position, jumpCount, dealtDamage * 0.55f, 4.5f, grid, eventBus, target.Id);
            }

            if (f.RElecCritThunder && isCrit && !target.IsDead)
            {
                float mult = target.IsShocked ? 3.0f : 1.0f;
                float boltDmg = 25f * ap * mult;
                target.TakeDamage(boltDmg, false, DamageType.Lightning, caster.Position);
                _chainPosBuffer.Clear();
                _chainPosBuffer.Add(target.Position);
                eventBus?.Publish(new ChainLightningExecutedEvent(caster.Position, _chainPosBuffer, boltDmg));
            }
        }

        /// <summary>
        /// Processes kill-triggered elemental awakenings (m_elec2, w_fire2, r_ice2).
        /// </summary>
        public void OnMonsterKilled(
            PlayerEntity caster,
            Vector2D deadPos,
            int deadMonsterId,
            bool wasBurning,
            bool wasChilled,
            bool wasShocked,
            ISpatialGrid2D grid,
            EventBus eventBus)
        {
            if (caster == null || grid == null) return;
            var f = caster.ProgressionFlags;
            float ap = caster.Stats.AttackPowerMultiplier;

            if (f.MElecChainOnKill && wasShocked && _elecKillCooldown <= 0f)
            {
                _elecKillCooldown = 0.35f;
                FireBonusChain(caster, deadPos, 3, 28f * ap, 5.0f, grid, eventBus, deadMonsterId);
            }

            if (f.WFireDeathExplosion && wasBurning)
            {
                float radius = f.WFireExplosionRadius > 0f ? f.WFireExplosionRadius : 1.8f;
                DealAoEFire(caster, deadPos, radius, 32f * ap, 3.0f, grid, eventBus, deadMonsterId);
            }

            if (f.RIceShardBurst && wasChilled)
            {
                DealAoEIceShards(caster, deadPos, 2.5f, 26f * ap, grid, eventBus, deadMonsterId);
            }
        }

        /// <summary>
        /// Processes Wizard Ice 2 (m_ice2): 4-direction ice shards burst when a frozen monster thaws.
        /// </summary>
        public void OnMonsterThawed(PlayerEntity caster, Vector2D pos, ISpatialGrid2D grid, EventBus eventBus)
        {
            if (caster == null || grid == null || !caster.ProgressionFlags.MIceShardOnThaw) return;
            DealAoEIceShards(caster, pos, 3.0f, 25f * caster.Stats.AttackPowerMultiplier, grid, eventBus, -1);
        }

        /// <summary>
        /// Processes damage-taken counter awakenings (Wizard m_elec4 shock shield, Warrior w_ice4 frost counter).
        /// </summary>
        public void OnPlayerDamaged(PlayerEntity player, ISpatialGrid2D grid, EventBus eventBus)
        {
            if (player == null || grid == null) return;
            var f = player.ProgressionFlags;
            float ap = player.Stats.AttackPowerMultiplier;

            if (f.MElecShockShield && RollChance(f.MElecShockShieldChance))
            {
                float dmg = 30f * ap;
                _chainPosBuffer.Clear();
                int count = grid.QueryRadiusNonAlloc(player.Position, 4.5f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        m.ApplyShock(5.0f, ComputeShockDot(player, dmg * 0.15f));
                        m.TakeDamage(dmg, false, DamageType.Lightning, player.Position);
                        if (_chainPosBuffer.Count < 8) _chainPosBuffer.Add(m.Position);
                    }
                }
                if (_chainPosBuffer.Count > 0)
                {
                    eventBus?.Publish(new ChainLightningExecutedEvent(player.Position, _chainPosBuffer, dmg));
                    eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.75f));
                }
            }

            if (f.WIceFrostCounter && RollChance(f.WIceCounterChance))
            {
                float dmg = 30f * ap;
                int count = grid.QueryRadiusNonAlloc(player.Position, 4.0f, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        m.ApplyChill(3.0f, 0.40f);
                        m.TakeDamage(dmg, false, DamageType.Ice, player.Position);
                    }
                }
                eventBus?.Publish(new FrostNovaExecutedEvent(player.Position, 4.0f, dmg));
                eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.75f));
            }
        }

        private void SpawnLavaZone(Vector2D pos, float radius, float duration, float dmgPerTick)
        {
            int slot = _activeLavaCount < _lavaZones.Length ? _activeLavaCount++ : 0;
            _lavaZones[slot] = new LavaZone
            {
                Position = pos,
                Radius = radius,
                RemainingDuration = duration,
                TickTimer = 0f,
                DamagePerTick = dmgPerTick
            };
        }

        private void DealAoEFire(
            PlayerEntity caster, Vector2D center, float radius, float damage, float burnDuration,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId = -1)
        {
            int count = grid.QueryRadiusNonAlloc(center, radius, _queryBuffer);
            float burnDot = ComputeBurnDot(caster, damage * 0.12f);
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    m.ApplyBurn(burnDuration, burnDot);
                    m.TakeDamage(damage, false, DamageType.Fireball, center);
                }
            }
            eventBus?.Publish(new FireballExplodedEvent(center, radius, damage));
        }

        private void DealAoEIceShards(
            PlayerEntity caster, Vector2D center, float radius, float damage,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId)
        {
            int count = grid.QueryRadiusNonAlloc(center, radius, _queryBuffer);
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    m.ApplyChill(2.0f, 0.40f);
                    m.TakeDamage(damage, false, DamageType.Ice, center);
                }
            }
            eventBus?.Publish(new MonsterShatteredEvent(excludeId, center, radius));
        }

        private void FireBonusChain(
            PlayerEntity caster, Vector2D origin, int maxJumps, float damage, float jumpRadius,
            ISpatialGrid2D grid, EventBus eventBus, int excludeId)
        {
            _chainVisited.Clear();
            _chainPosBuffer.Clear();
            if (excludeId >= 0) _chainVisited.Add(excludeId);

            Vector2D cur = origin;
            for (int j = 0; j < maxJumps; j++)
            {
                var next = FindClosestAlive(grid, cur, jumpRadius, -1, _chainVisited);
                if (next == null) break;

                _chainVisited.Add(next.Id);
                next.ApplyShock(5.0f, ComputeShockDot(caster, damage * 0.12f));
                next.TakeDamage(damage, false, DamageType.Lightning, cur);
                _chainPosBuffer.Add(next.Position);
                cur = next.Position;
            }

            if (_chainPosBuffer.Count > 0)
            {
                eventBus?.Publish(new ChainLightningExecutedEvent(origin, _chainPosBuffer, damage));
            }
        }

        private MonsterEntity FindClosestAlive(
            ISpatialGrid2D grid, Vector2D origin, float radius, int excludeId, HashSet<int> visited = null)
        {
            int count = grid.QueryRadiusNonAlloc(origin, radius, _queryBuffer);
            MonsterEntity closest = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead && m.Id != excludeId)
                {
                    if (visited != null && visited.Contains(m.Id)) continue;
                    float dSq = (m.Position - origin).SqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        closest = m;
                    }
                }
            }
            return closest;
        }
    }
}
