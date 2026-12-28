using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Simulation
{
    public interface IBalanceActorBrain
    {
        void Initialize(BalanceScenarioContext ctx, int seed);
        void Tick(BalanceScenarioContext ctx, float dt);
    }

    /// <summary>
    /// Zero-GC realistic human-skill actor brain for HeadlessBalanceSimulator v2.
    /// Drives arena-leashed kiting, projectile/hazard evasion with subtle seeded reaction jitter,
    /// 2-charge Dash with projectile clear &amp; CD refund, and full 3-Hero Party Tag-In + 2 AI Companions.
    /// </summary>
    public sealed class DefaultBalanceActorBrain : IBalanceActorBrain
    {
        private readonly CompanionEntity[] _companions = new CompanionEntity[2];
        private readonly float[] _companionAttackTimers = new float[2];
        private int _companionCount;
        private CharacterClassType _lastLeaderClass;

        private int _dashCharges;
        private int _maxDashCharges;
        private float _dashCooldown;
        private float _dashRechargeTimer;
        private float _dashDistance;
        private float _dashInvincibility;

        private float _tagRotationTimer;
        private float _evasionEfficiency;
        private float _jitterPhase;
        private float _jitterAmp;
        private float _arenaLeashRadius;

        public void Initialize(BalanceScenarioContext ctx, int seed)
        {
            var dashCfg = ctx.Config?.Dash ?? new DashConfigData();
            _maxDashCharges = Math.Max(1, dashCfg.MaxCharges);
            _dashCharges = _maxDashCharges;
            _dashCooldown = Math.Max(1.0f, dashCfg.Cooldown);
            _dashDistance = Math.Max(2.0f, dashCfg.Distance);
            _dashInvincibility = Math.Max(0.15f, dashCfg.InvincibleDuration);
            _dashRechargeTimer = 0f;
            _tagRotationTimer = 4.2f;
            _arenaLeashRadius = ctx.ActiveCore != null ? 7.2f : 18.0f;

            // Deterministic per-seed human skill variance (realistic survival distribution across seeds)
            uint h = (uint)(seed * 1103515245 + 12345);
            h ^= h >> 16;
            float roll = (h & 0xFFFF) / 65535f;
            _evasionEfficiency = 0.62f + roll * 0.34f; // 0.62 .. 0.96 realistic human evasion skill
            _jitterPhase = ((h >> 8) & 0xFF) * 0.025f;
            _jitterAmp = 0.38f - roll * 0.24f;         // Higher skill -> less movement jitter

            _companionCount = 0;
            _lastLeaderClass = ctx.ActiveLeader.ClassType;
            if (ctx.Party != null && ctx.Options.EnablePartyTriad)
            {
                RebuildCompanions(ctx);
            }
        }

        public void Tick(BalanceScenarioContext ctx, float dt)
        {
            var leader = ctx.ActiveLeader;
            if (leader == null || leader.IsDead || dt <= 0f) return;

            TickDashRecharge(dt);
            UpdateAimMoveAndDash(ctx, leader, dt);

            if (ctx.Party != null && ctx.Options.EnablePartyTriad)
            {
                TickPartyAndCompanions(ctx, dt);
            }
        }

        private void TickDashRecharge(float dt)
        {
            if (_dashCharges >= _maxDashCharges)
            {
                _dashRechargeTimer = 0f;
                return;
            }
            _dashRechargeTimer += dt;
            if (_dashRechargeTimer >= _dashCooldown)
            {
                _dashRechargeTimer -= _dashCooldown;
                _dashCharges++;
            }
        }

        private void UpdateAimMoveAndDash(BalanceScenarioContext ctx, PlayerEntity leader, float dt)
        {
            var monsters = ctx.Spawner.ActiveMonsters;
            Vector2D pos = leader.Position;

            MonsterEntity nearest = null;
            MonsterEntity nearestBoss = null;
            float bestDistSq = float.MaxValue;
            float bestBossDistSq = float.MaxValue;
            Vector2D repulsion = Vector2D.Zero;
            int closeThreats = 0;

            for (int i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                Vector2D toM = m.Position - pos;
                float dSq = toM.SqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    nearest = m;
                }
                if (m.IsBoss && dSq < bestBossDistSq)
                {
                    bestBossDistSq = dSq;
                    nearestBoss = m;
                }
                if (dSq < 18.0f && dSq > 0.0001f)
                {
                    float dist = (float)Math.Sqrt(dSq);
                    bool warriorBossEngage = leader.ClassType == CharacterClassType.Warrior && m.IsBoss && dist > 2.2f;
                    if (!warriorBossEngage)
                    {
                        float weight = m.IsBoss ? 2.1f : (m.IsElite ? 1.5f : 1.0f);
                        repulsion -= (toM / dist) * (weight / Math.Max(0.6f, dist));
                    }
                    if (dist < 2.2f) closeThreats++;
                }
            }

            // Enemy projectile avoidance
            bool incomingBulletDanger = false;
            var projIndices = ctx.EnemyProjectiles.ActiveIndices;
            for (int i = 0; i < projIndices.Count; i++)
            {
                ref readonly var slot = ref ctx.EnemyProjectiles.GetSlot(projIndices[i]);
                if (!slot.IsActive || slot.IsReflected) continue;

                Vector2D fromProj = pos - slot.Position;
                float dSq = fromProj.SqrMagnitude;
                if (dSq < 12.25f && dSq > 0.0001f)
                {
                    float dist = (float)Math.Sqrt(dSq);
                    // Sidestep perpendicular to bullet velocity
                    Vector2D vel = slot.Velocity;
                    Vector2D perp = vel.SqrMagnitude > 0.01f ? new Vector2D(-vel.Y, vel.X).Normalized : (fromProj / dist);
                    if (Vector2D.Dot(perp, fromProj) < 0f) perp = new Vector2D(-perp.X, -perp.Y);
                    repulsion += perp * (_evasionEfficiency * 2.2f / Math.Max(0.7f, dist));
                    if (dist < 1.65f) incomingBulletDanger = true;
                }
            }

            // Active hazard zone avoidance
            bool insideHazard = false;
            for (int i = 0; i < ctx.ActiveHazardCount; i++)
            {
                ref readonly var hz = ref ctx.ActiveHazards[i];
                if (!hz.IsActive) continue;
                Vector2D away = pos - hz.Center;
                float dSq = away.SqrMagnitude;
                float safeR = hz.Radius + 0.9f;
                if (dSq < safeR * safeR)
                {
                    insideHazard = true;
                    Vector2D dir = dSq > 0.0001f ? away.Normalized : Vector2D.Right;
                    repulsion += dir * (3.2f * _evasionEfficiency);
                }
            }

            // Aim priority: boss within 10.5m, else nearest threat
            MonsterEntity aimTarget = (nearestBoss != null && bestBossDistSq <= 110.25f) ? nearestBoss : nearest;
            if (aimTarget != null)
            {
                Vector2D aim = aimTarget.Position - pos;
                leader.AimDirection = aim.SqrMagnitude > 0.0001f ? aim.Normalized : Vector2D.Right;
                leader.AimTargetPosition = aimTarget.Position;
            }
            else
            {
                leader.AimDirection = Vector2D.Right;
                leader.AimTargetPosition = pos + new Vector2D(5f, 0f);
            }

            // Soft leash toward arena center or Arcane Core
            Vector2D anchor = ctx.ActiveCore != null ? ctx.ActiveCore.Position : Vector2D.Zero;
            Vector2D toAnchor = anchor - pos;
            float anchorDistSq = toAnchor.SqrMagnitude;
            if (anchorDistSq > _arenaLeashRadius * _arenaLeashRadius)
            {
                repulsion += toAnchor.Normalized * 2.8f;
            }

            // Subtle seeded human movement jitter
            float jitAngle = ctx.ElapsedSeconds * 1.85f + _jitterPhase;
            Vector2D jitter = new Vector2D((float)Math.Cos(jitAngle), (float)Math.Sin(jitAngle)) * _jitterAmp;

            // Melee Warrior closes to ~2.5m on bosses to keep Slash/Whirlwind/Orbital connected safely
            if (leader.ClassType == CharacterClassType.Warrior && nearestBoss != null && closeThreats <= 1 && !insideHazard && bestBossDistSq > 6.25f)
            {
                repulsion += (nearestBoss.Position - pos).Normalized * 2.2f;
            }

            Vector2D desiredDir;
            Vector2D combined = repulsion + jitter;
            if (combined.SqrMagnitude > 0.04f)
            {
                desiredDir = combined.Normalized;
            }
            else
            {
                float orbit = ctx.ElapsedSeconds * 0.65f + _jitterPhase;
                desiredDir = new Vector2D((float)Math.Cos(orbit), (float)Math.Sin(orbit));
            }

            // Opportunistic 2-charge Dash with bullet clear & 0.8s CD refund
            bool needDash = (closeThreats >= 2 || (incomingBulletDanger && _evasionEfficiency > 0.72f) || insideHazard)
                            && _dashCharges > 0 && !leader.IsInvincible;
            if (needDash)
            {
                _dashCharges--;
                Vector2D dashTarget = pos + desiredDir * (_dashDistance * 0.72f);
                leader.SetPosition(dashTarget);
                leader.GrantInvincibility(_dashInvincibility);
                int cleared = ctx.EnemyProjectiles.ClearEnemyProjectilesInRadius(dashTarget, 2.2f, ctx.EventBus);
                if (cleared > 0)
                {
                    _dashRechargeTimer += 0.80f;
                    ctx.BulletsClearedByDash += cleared;
                }
                ctx.Relics.OnPlayerDashed(leader, ctx.MonsterGrid);
                ctx.DashCount++;
                return;
            }

            leader.Move(desiredDir, dt);
        }

        private void TickPartyAndCompanions(BalanceScenarioContext ctx, float dt)
        {
            var party = ctx.Party;
            var leader = party.ActiveLeader;
            if (leader == null) return;

            if (leader.ClassType != _lastLeaderClass)
            {
                _lastLeaderClass = leader.ClassType;
                RebuildCompanions(ctx);
            }

            // Periodic Tag-In rotation (6.5s) or emergency swap below 38% HP
            _tagRotationTimer -= dt;
            bool lowHp = leader.Stats.MaxHealth > 0f && (leader.CurrentHealth / leader.Stats.MaxHealth) < 0.38f;
            if ((_tagRotationTimer <= 0f || lowHp) && party.CanSwitchNow)
            {
                if (party.CycleNextLeader(ctx.MonsterGrid, ctx.Projectiles))
                {
                    ctx.TagSwitchCount++;
                    _tagRotationTimer = 6.5f;
                    _lastLeaderClass = party.ActiveLeaderClass;
                    ctx.Relics.OnHeroSwitched(party.ActiveLeader, party);
                    ctx.TrinityBurst.TryTriggerOnFeverTagIn(party, ctx.MonsterGrid, ctx.Fever.IsFeverActive);
                    RebuildCompanions(ctx);
                }
            }

            // Update 2 AI companions (position, role ability, basic combat attacks)
            var currentLeader = party.ActiveLeader;
            if (currentLeader == null || currentLeader.IsDead) return;

            float compDmgScale = ctx.Config?.Companion?.FinalDamageScale ?? 0.50f;
            for (int i = 0; i < _companionCount; i++)
            {
                var comp = _companions[i];
                if (comp == null) continue;

                comp.FinalDamageScale = compDmgScale;
                comp.Update(dt);

                float orbitAngle = ctx.ElapsedSeconds * 0.9f + (i == 0 ? 1.57f : -1.57f);
                Vector2D anchor = ctx.ActiveCore != null ? ctx.ActiveCore.Position : currentLeader.Position;
                Vector2D desiredPos = anchor + new Vector2D((float)Math.Cos(orbitAngle) * 2.4f, (float)Math.Sin(orbitAngle) * 2.4f);
                Vector2D move = desiredPos - comp.Position;
                float moveDist = move.Magnitude;
                if (moveDist > 0.2f)
                {
                    float step = Math.Min(moveDist, 5.2f * dt);
                    comp.Position += (move / moveDist) * step;
                }

                CompanionRoleResolver.TickRoleAbility(comp, currentLeader, ctx.MonsterGrid, ctx.EventBus);

                _companionAttackTimers[i] -= dt;
                if (_companionAttackTimers[i] <= 0f)
                {
                    var target = CompanionCombatResolver.FindBestTarget(
                        comp, currentLeader.Position, ctx.ActiveCore,
                        comp.Type == CompanionType.Warrior ? 5.5f : 11.5f, false, ctx.MonsterGrid);
                    if (target != null)
                    {
                        ExecuteCompanionAttack(comp, target, ctx);
                        _companionAttackTimers[i] = comp.CalculateEffectiveCooldown(comp.Type == CompanionType.Ranger ? 1.05f : 1.55f);
                    }
                    else
                    {
                        _companionAttackTimers[i] = 0.25f;
                    }
                }
            }
        }

        private static void ExecuteCompanionAttack(CompanionEntity comp, MonsterEntity target, BalanceScenarioContext ctx)
        {
            Vector2D dir = target.Position - comp.Position;
            if (dir.SqrMagnitude < 0.0001f) dir = Vector2D.Right;
            else dir = dir.Normalized;

            switch (comp.Type)
            {
                case CompanionType.Warrior:
                    CompanionCombatResolver.ResolveSlash(comp, dir, 40f, 3.2f, 160f, ctx.MonsterGrid, ctx.EventBus);
                    break;
                case CompanionType.Wizard:
                    CompanionCombatResolver.ResolveWizardChainLightning(comp, 34f, 4, 5.5f, ctx.MonsterGrid, ctx.EventBus);
                    break;
                case CompanionType.Ranger:
                    float dmg = comp.CalculateFinalDamage(38f);
                    ctx.Projectiles.LaunchProjectile(
                        comp.Position, dir, 17f, dmg, pierceCount: 4, lifetime: 1.6f,
                        explosionRadius: 0f, explosionDamage: 0f, critChance: 0.15f, critDamageMultiplier: 1.6f,
                        caster: comp.Owner, activeRune: RuneModifiers.None, skillId: "companion_ranger");
                    break;
            }
        }

        private void RebuildCompanions(BalanceScenarioContext ctx)
        {
            _companionCount = 0;
            var party = ctx.Party;
            var leader = party?.ActiveLeader;
            if (party == null || leader == null) return;

            var slots = party.Slots;
            for (int i = 0; i < slots.Count && _companionCount < 2; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.IsUnlocked || slot.Hero == null || ReferenceEquals(slot.Hero, leader)) continue;

                CompanionType cType = slot.ClassType switch
                {
                    CharacterClassType.Warrior => CompanionType.Warrior,
                    CharacterClassType.Ranger => CompanionType.Ranger,
                    _ => CompanionType.Wizard
                };
                var comp = new CompanionEntity(cType, leader, leader.Position + new Vector2D(_companionCount == 0 ? 1.8f : -1.8f, 0f), ctx.EventBus);
                comp.SyncSkillsFromPlayer(slot.Hero);
                comp.FinalDamageScale = ctx.Config?.Companion?.FinalDamageScale ?? 0.50f;
                comp.PassiveScale = ctx.Config?.Companion?.PassiveScale ?? 0.50f;
                if (ctx.ActiveCore != null) comp.SetTacticsMode(CompanionTacticsMode.DefendCore);

                _companions[_companionCount] = comp;
                _companionAttackTimers[_companionCount] = 0.5f + _companionCount * 0.35f;
                _companionCount++;
            }
        }
    }
}
