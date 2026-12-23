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
    public partial class ElementalAwakeningProcessor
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
                        DealAoEFire(player, target.Position, 2.5f * player.Stats.AreaMultiplier, 45f * ap, 4.0f, enemyGrid, eventBus);
                    }
                    else
                    {
                        // Backoff 0.25s on empty range to avoid scanning 400+ spatial grid cells every single frame
                        _autoMeteorTimer = Math.Max(0f, interval - 0.25f);
                    }
                }
            }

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
                else
                {
                    _chainExplosionCooldown = 0.25f;
                }
            }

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
                else
                {
                    _empCooldown = 0.25f;
                }
            }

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
                    else
                    {
                        _autoTurretTimer = Math.Max(0f, interval - 0.25f);
                    }
                }
            }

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

        public void OnMonsterKilled(
            PlayerEntity caster, Vector2D deadPos, int deadMonsterId,
            bool wasBurning, bool wasChilled, bool wasShocked,
            ISpatialGrid2D grid, EventBus eventBus)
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

        public void OnMonsterThawed(PlayerEntity caster, Vector2D pos, ISpatialGrid2D grid, EventBus eventBus)
        {
            if (caster == null || grid == null || !caster.ProgressionFlags.MIceShardOnThaw) return;
            DealAoEIceShards(caster, pos, 3.0f, 25f * caster.Stats.AttackPowerMultiplier, grid, eventBus, -1);
        }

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
    }
}
