using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Entities
{
    public partial class MonsterEntity
    {
        public void ApplyChill(float duration, float slowFactor = 0.40f)
        {
            ChillTimer = Math.Max(ChillTimer, duration);
            ChillSlowFactor = Math.Max(ChillSlowFactor, slowFactor);
        }

        public void ApplyFreeze(float duration)
        {
            if (duration <= 0f) return;
            float effectiveDuration = IsBoss ? duration * 0.40f : duration;
            FreezeTimer = Math.Max(FreezeTimer, effectiveDuration);
            TryInterruptTacticalWindup(fromPoiseBreak: false);
        }

        public void ApplyBurn(float duration = 7.0f, float damagePerTick = 4.0f)
        {
            BurnTimer = Math.Max(BurnTimer, duration);
            BurnDamagePerTick = Math.Max(BurnDamagePerTick, damagePerTick);
        }

        public void ApplyShock(float duration = 7.0f, float damagePerTick = 5.0f, float damageAmplify = 0f)
        {
            ShockTimer = Math.Max(ShockTimer, duration);
            ShockDamagePerTick = Math.Max(ShockDamagePerTick, damagePerTick);
            if (damageAmplify > ShockDamageAmplify)
            {
                ShockDamageAmplify = damageAmplify;
            }
        }

        public void SetReactionCooldown(float duration = 1.0f)
        {
            if (duration > ReactionCooldownTimer) ReactionCooldownTimer = duration;
        }

        public void ApplyVulnerability(float duration, float amplify)
        {
            if (duration <= 0f || amplify <= 0f) return;
            VulnerabilityTimer = Math.Max(VulnerabilityTimer, duration);
            VulnerabilityAmplify = Math.Max(VulnerabilityAmplify, amplify);
        }

        public void ApplyTaunt(Vector2D targetPos, float duration)
        {
            if (duration <= 0f) return;
            TauntTargetPosition = targetPos;
            TauntTimer = Math.Max(TauntTimer, IsBoss ? duration * 0.50f : duration);
        }

        public void ApplyMark(float duration, float damageAmplify = 0.25f)
        {
            if (duration <= 0f || damageAmplify <= 0f) return;
            MarkedTimer = Math.Max(MarkedTimer, duration);
            MarkedDamageAmplify = Math.Max(MarkedDamageAmplify, damageAmplify);
        }

        public void ApplyGuardBreak(float duration)
        {
            if (duration <= 0f) return;
            GuardBrokenTimer = Math.Max(GuardBrokenTimer, duration);
        }

        public void UpdateStatusEffects(float deltaTime)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            if (ChillTimer > 0f)
            {
                ChillTimer -= deltaTime;
                if (ChillTimer <= 0f) ChillSlowFactor = 0f;
            }

            if (FreezeTimer > 0f)
            {
                FreezeTimer -= deltaTime;
                if (FreezeTimer <= 0f)
                {
                    FreezeTimer = 0f;
                    _eventBus?.Publish(new MonsterThawedEvent(Id, Position));
                }
            }

            if (BurnTimer > 0f)
            {
                BurnTimer -= deltaTime;
                _burnTickTimer += deltaTime;
                if (_burnTickTimer >= 0.5f)
                {
                    _burnTickTimer = 0f;
                    TakeDamage(BurnDamagePerTick, false, DamageType.BurnDot);
                }
            }

            if (ShockTimer > 0f)
            {
                ShockTimer -= deltaTime;
                if (ShockTimer <= 0f)
                {
                    ShockDamageAmplify = 0f;
                }
                _shockTickTimer += deltaTime;
                if (_shockTickTimer >= 0.7f)
                {
                    _shockTickTimer = 0f;
                    TakeDamage(ShockDamagePerTick, false, DamageType.ShockDot);
                }
            }

            if (ReactionCooldownTimer > 0f)
            {
                ReactionCooldownTimer = Math.Max(0f, ReactionCooldownTimer - deltaTime);
            }

            if (VulnerabilityTimer > 0f)
            {
                VulnerabilityTimer -= deltaTime;
                if (VulnerabilityTimer <= 0f)
                {
                    VulnerabilityTimer = 0f;
                    VulnerabilityAmplify = 0f;
                }
            }

            if (TauntTimer > 0f)
            {
                TauntTimer = Math.Max(0f, TauntTimer - deltaTime);
            }

            if (MarkedTimer > 0f)
            {
                MarkedTimer -= deltaTime;
                if (MarkedTimer <= 0f)
                {
                    MarkedTimer = 0f;
                    MarkedDamageAmplify = 0f;
                }
            }

            if (GuardBrokenTimer > 0f)
            {
                GuardBrokenTimer = Math.Max(0f, GuardBrokenTimer - deltaTime);
            }

            TickAegisShield(deltaTime);
            TickBossPhaseAndBreak(deltaTime);
        }

        public void UpdateAI(PlayerEntity player, float deltaTime)
        {
            UpdateAI(player, null, deltaTime);
        }

        public void UpdateAI(PlayerEntity player, ArcaneCoreEntity core, float deltaTime)
        {
            UpdateAI(player, core, deltaTime, 1.0f);
        }

        public void UpdateAI(PlayerEntity player, ArcaneCoreEntity core, float deltaTime, float aiTimeScale)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            float scaledDt = deltaTime * Math.Clamp(aiTimeScale, 0.05f, 3.0f);
            bool hasValidPlayer = player != null && !player.IsDead;
            bool hasValidCore = core != null && !core.IsDestroyed;
            if (!hasValidPlayer && !hasValidCore) return;

            Vector2D targetPos = ResolveTargetPosition(player, core, hasValidPlayer, hasValidCore);

            // Fleeing Treasure Goblin: runs away from player instead of attacking!
            if (IsFleeingGoblin && hasValidPlayer)
            {
                Vector2D away = Position - player.Position;
                Vector2D fleeDir = away.SqrMagnitude > 0.001f ? away.Normalized : Vector2D.Right;
                FacingDirection = fleeDir;
                UpdateStatusEffects(scaledDt);
                UpdateKnockbackPhysics(deltaTime);
                if (!IsDead && !IsFrozen)
                {
                    float fleeSpeed = MoveSpeed * (IsChilled ? Math.Max(0.25f, 1f - ChillSlowFactor) : 1f);
                    Position += fleeDir * (fleeSpeed * scaledDt);
                }
                return;
            }

            // Suicide Bomber Archetype Logic
            ref readonly MonsterArchetypeSpec archetype = ref MonsterArchetypeCatalog.Get(Type);
            if (archetype.IsSuicideBomber)
            {
                if (!IsPrimingExplosion)
                {
                    float distCoreSqr = hasValidCore ? (core.Position - Position).SqrMagnitude : 9999f;
                    float distPlayerSqr = hasValidPlayer ? (player.Position - Position).SqrMagnitude : 9999f;
                    if (distCoreSqr <= 2.5f * 2.5f || distPlayerSqr <= 1.8f * 1.8f)
                    {
                        IsPrimingExplosion = true;
                    }
                }

                if (IsPrimingExplosion)
                {
                    ExplosionCountdown -= deltaTime;
                    if (ExplosionCountdown <= 0f && !HasExploded)
                    {
                        HasExploded = true;
                        float expR2 = ExplosionRadius * ExplosionRadius;
                        if (hasValidCore && (core.Position - Position).SqrMagnitude <= expR2)
                        {
                            core.TakeDamage(ExplosionDamage);
                        }
                        if (hasValidPlayer && (player.Position - Position).SqrMagnitude <= expR2)
                        {
                            player.TakeDamage(ExplosionDamage);
                        }
                        TakeDamage(99999f);
                        return;
                    }
                    return;
                }
            }

            Vector2D moveDiff = targetPos - Position;
            if (moveDiff.SqrMagnitude > 1e-4f)
            {
                FacingDirection = moveDiff.Normalized;
            }

            UpdateAI(targetPos, scaledDt);

            // Contact Damage Checks (Core vs Player)
            if (hasValidCore)
            {
                float coreContactDist = Radius + core.Radius;
                if ((core.Position - Position).SqrMagnitude <= coreContactDist * coreContactDist)
                {
                    _coreContactAttackTimer += scaledDt;
                    if (_coreContactAttackTimer >= ContactAttackInterval)
                    {
                        _coreContactAttackTimer = 0f;
                        float dmg = ContactDamage * archetype.CoreDamageMultiplier;
                        core.TakeDamage(dmg);
                    }
                }
                else
                {
                    _coreContactAttackTimer = ContactAttackInterval;
                }
            }

            if (hasValidPlayer)
            {
                float playerContactDist = Radius + player.Radius;
                if ((player.Position - Position).SqrMagnitude <= playerContactDist * playerContactDist)
                {
                    _contactAttackTimer += scaledDt;
                    if (_contactAttackTimer >= ContactAttackInterval)
                    {
                        _contactAttackTimer = 0f;
                        player.TakeDamage(ContactDamage);
                    }
                }
                else
                {
                    _contactAttackTimer = ContactAttackInterval;
                }
            }
        }

        private Vector2D ResolveTargetPosition(PlayerEntity player, ArcaneCoreEntity core, bool hasValidPlayer, bool hasValidCore)
        {
            if (IsTaunted)
            {
                return TauntTargetPosition;
            }
            if (hasValidCore && hasValidPlayer)
            {
                if (TargetMode == MonsterTargetType.Core) return core.Position;
                if (TargetMode == MonsterTargetType.HybridClosest)
                {
                    float distToCore = (core.Position - Position).SqrMagnitude;
                    float distToPlayer = (player.Position - Position).SqrMagnitude;
                    return distToCore < distToPlayer ? core.Position : player.Position;
                }
                return player.Position;
            }
            return hasValidCore ? core.Position : player.Position;
        }

        public void UpdateAI(Vector2D targetPosition, float deltaTime)
        {
            if (!IsActive || IsDead || deltaTime <= 0f) return;

            UpdateStatusEffects(deltaTime);
            UpdateKnockbackPhysics(deltaTime);
            if (IsDead || IsFrozen || IsBossGroggy) return;

            float hitstunScale = IsHitstunned ? 0.25f : 1.0f;
            float effectiveMoveSpeed = MoveSpeed * hitstunScale * (IsChilled ? Math.Max(0.1f, 1f - ChillSlowFactor) : 1f);

            if (IsSideScrollMode)
            {
                _sideScrollTimer += deltaTime;
                float newX = Position.X - effectiveMoveSpeed * deltaTime;
                float newY = SideScrollBaseY;
                if (SideScrollWaveAmplitude > 0.001f)
                {
                    newY = SideScrollBaseY + (float)Math.Sin(_sideScrollTimer * SideScrollWaveSpeed) * SideScrollWaveAmplitude;
                }
                Position = new Vector2D(newX, newY);
                return;
            }

            // Phase 16: Tactical role behaviors (Charger dash, VoidStalker/PhaseBlink, RiftWeaver evade, Poison trail, Necro summon)
            if (TickTacticalBehavior(targetPosition, deltaTime, effectiveMoveSpeed))
            {
                return;
            }

            Vector2D diff = targetPosition - Position;
            float distSqr = diff.SqrMagnitude;

            if (IsRanged)
            {
                float prefDistSqr = PreferredDistance * PreferredDistance;
                if (distSqr > prefDistSqr + 0.5f)
                {
                    float invDist = 1.0f / (float)Math.Sqrt(distSqr);
                    Position += new Vector2D(diff.X * invDist * (effectiveMoveSpeed * deltaTime), diff.Y * invDist * (effectiveMoveSpeed * deltaTime));
                }
                else if (distSqr < prefDistSqr - 1.0f && distSqr > 0.01f)
                {
                    float invDist = 1.0f / (float)Math.Sqrt(distSqr);
                    Position -= new Vector2D(diff.X * invDist * (effectiveMoveSpeed * 0.7f * deltaTime), diff.Y * invDist * (effectiveMoveSpeed * 0.7f * deltaTime));
                }

                ref readonly MonsterArchetypeSpec rangedSpec = ref MonsterArchetypeCatalog.Get(Type);
                float maxFireDist = rangedSpec.RangedProfile.MaxFireDistance > 0f
                    ? rangedSpec.RangedProfile.MaxFireDistance
                    : (rangedSpec.IsBoss ? BossOrMortarMaxRangedFireDistance : DefaultMaxRangedFireDistance);
                IsInRangedFireDistance = distSqr <= (maxFireDist * maxFireDist);
                if (IsInRangedFireDistance)
                {
                    AttackTimer += deltaTime;
                    if (AttackTimer >= AttackInterval)
                    {
                        AttackTimer = 0f;
                        HasPendingRangedAttack = true;
                    }
                }
                else
                {
                    float holdCap = Math.Max(0f, AttackInterval - RangedWindupTelegraphDuration - 0.1f);
                    if (AttackTimer > holdCap) AttackTimer = holdCap;
                }
            }
            else if (MonsterArchetypeCatalog.Get(Type).MovementArchetype == MonsterMovementArchetype.SmoothSteer)
            {
                Vector2D desiredDir = diff.Normalized;
                Vector2D currentDir = Velocity.SqrMagnitude > 0.01f ? Velocity.Normalized : desiredDir;

                float steerSpeed = 6.0f;
                float t = Math.Min(1.0f, steerSpeed * deltaTime);
                Vector2D newDir = (currentDir + (desiredDir - currentDir) * t).Normalized;

                Velocity = newDir * effectiveMoveSpeed;
                Position += Velocity * deltaTime;
            }
            else if (distSqr > 0.0001f)
            {
                float dist = (float)Math.Sqrt(distSqr);
                float step = effectiveMoveSpeed * deltaTime;
                if (step >= dist)
                {
                    Position = targetPosition;
                }
                else
                {
                    float invDist = 1.0f / dist;
                    Position += new Vector2D(diff.X * invDist * step, diff.Y * invDist * step);
                }
            }
        }

        public void ConsumePendingAttack()
        {
            HasPendingRangedAttack = false;
        }
    }
}
