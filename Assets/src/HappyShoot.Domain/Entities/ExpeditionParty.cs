using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Stats;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Pure C# domain model for the 3-hero real-time expedition party (Wizard, Warrior, Ranger).
    /// Manages persistent per-hero PlayerEntities, real-time leader switching (1/2/3/Tab),
    /// signature Tag-In entrance skills, 3-second Tag Synergy buffs, off-field HP recovery,
    /// shared passive propagation, and automatic emergency swap on leader KO.
    /// Zero allocations on Update hot path.
    /// </summary>
    public class ExpeditionParty
    {
        public const float SwitchCooldownDuration = 2.5f;
        public const float TagInCooldownDuration = 6.0f;
        public const float TagSynergyDuration = 3.0f;
        public const float OffFieldRegenPercentPerSec = 0.025f; // 2.5% MaxHP/sec
        public const float DownedReviveDuration = 20.0f;

        private readonly PlayerEntity[] _heroes = new PlayerEntity[3]; // 0=Wizard, 1=Warrior, 2=Ranger
        private readonly bool[] _unlocked = new bool[3];
        private readonly float[] _tagInCooldowns = new float[3];
        private readonly float[] _reviveTimers = new float[3];
        private readonly List<ISpatialEntity> _tagQueryBuffer = new List<ISpatialEntity>(48);
        private readonly EventBus _eventBus;

        private int _activeSlotIndex;
        private float _switchCooldownRemaining;
        private bool _partyWipedPublished;

        public CharacterClassType ActiveLeaderClass => IndexToClass(_activeSlotIndex);
        public PlayerEntity ActiveLeader => _heroes[_activeSlotIndex];
        public float SwitchCooldownRemaining => _switchCooldownRemaining;
        public bool CanSwitchNow => _switchCooldownRemaining <= 0f;

        public ExpeditionParty(
            PlayerEntity wizard,
            PlayerEntity warrior,
            PlayerEntity ranger,
            bool warriorUnlocked,
            bool rangerUnlocked,
            CharacterClassType startingLeader = CharacterClassType.Wizard,
            EventBus eventBus = null)
        {
            _heroes[0] = wizard ?? throw new ArgumentNullException(nameof(wizard));
            _heroes[1] = warrior ?? throw new ArgumentNullException(nameof(warrior));
            _heroes[2] = ranger ?? throw new ArgumentNullException(nameof(ranger));
            _unlocked[0] = true;
            _unlocked[1] = warriorUnlocked;
            _unlocked[2] = rangerUnlocked;
            _eventBus = eventBus ?? wizard.EventBus;

            int desiredSlot = ClassToIndex(startingLeader);
            _activeSlotIndex = _unlocked[desiredSlot] ? desiredSlot : 0;

            RefreshDeathSuppressionFlags();
            for (int i = 0; i < 3; i++)
            {
                _heroes[i].OnTagResonanceTriggered += HandleHeroTagResonance;
            }
        }

        private void HandleHeroTagResonance()
        {
            ReduceSwitchCooldown(ElementalReactionResolver.TagResonanceCooldownRefund);
        }

        public void ReduceSwitchCooldown(float seconds)
        {
            if (seconds <= 0f) return;
            _switchCooldownRemaining = Math.Max(0f, _switchCooldownRemaining - seconds);
        }

        public void ResetAllTagInCooldowns()
        {
            for (int i = 0; i < 3; i++) _tagInCooldowns[i] = 0f;
        }

        public void ReduceDownedReviveTimers(float seconds)
        {
            if (seconds <= 0f) return;
            for (int i = 0; i < 3; i++)
            {
                if (_unlocked[i] && _heroes[i] != null && _heroes[i].IsDead)
                {
                    _reviveTimers[i] += seconds;
                    if (_reviveTimers[i] >= DownedReviveDuration)
                    {
                        _reviveTimers[i] = 0f;
                        _heroes[i].Revive(0.35f);
                        RefreshDeathSuppressionFlags();
                        _eventBus?.Publish(new PartyMemberRevivedEvent(IndexToClass(i)));
                    }
                }
            }
        }

        public void UnlockAllAndFullHealForNextAct()
        {
            _unlocked[0] = true;
            _unlocked[1] = true;
            _unlocked[2] = true;
            _partyWipedPublished = false;
            for (int i = 0; i < 3; i++)
            {
                if (_heroes[i] == null) continue;
                if (_heroes[i].IsDead) _heroes[i].Revive(1.0f);
                else _heroes[i].Heal(_heroes[i].Stats.MaxHealth);
                _reviveTimers[i] = 0f;
                _tagInCooldowns[i] = 0f;
            }
            _switchCooldownRemaining = 0f;
            RefreshDeathSuppressionFlags();
        }

        public static int ClassToIndex(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Wizard => 0,
            CharacterClassType.Warrior => 1,
            CharacterClassType.Ranger => 2,
            _ => 0
        };

        public static CharacterClassType IndexToClass(int index) => index switch
        {
            0 => CharacterClassType.Wizard,
            1 => CharacterClassType.Warrior,
            2 => CharacterClassType.Ranger,
            _ => CharacterClassType.Wizard
        };

        public PlayerEntity GetHero(CharacterClassType classType) => _heroes[ClassToIndex(classType)];
        public bool IsUnlocked(CharacterClassType classType) => _unlocked[ClassToIndex(classType)];
        public float GetTagInCooldownRemaining(CharacterClassType classType) => _tagInCooldowns[ClassToIndex(classType)];
        public float GetReviveTimerRemaining(CharacterClassType classType) => _reviveTimers[ClassToIndex(classType)];

        public void SetUnlocked(CharacterClassType classType, bool unlocked)
        {
            int idx = ClassToIndex(classType);
            if (idx == 0) unlocked = true; // Wizard is always unlocked
            _unlocked[idx] = unlocked;
            RefreshDeathSuppressionFlags();
        }

        public int GetAliveUnlockedCount()
        {
            int alive = 0;
            for (int i = 0; i < 3; i++)
            {
                if (_unlocked[i] && _heroes[i] != null && !_heroes[i].IsDead) alive++;
            }
            return alive;
        }

        public bool CanSwitchTo(CharacterClassType targetClass, bool ignoreCooldown = false)
        {
            int idx = ClassToIndex(targetClass);
            if (idx == _activeSlotIndex) return false;
            if (!_unlocked[idx]) return false;
            if (_heroes[idx] == null || _heroes[idx].IsDead) return false;
            if (!ignoreCooldown && _switchCooldownRemaining > 0f) return false;
            return true;
        }

        /// <summary>
        /// Switches the active controllable leader to targetClass, transferring world position,
        /// granting brief invincibility, and firing the hero's Tag-In Skill + 3s Tag Synergy Buff.
        /// </summary>
        public bool TrySwitchLeader(
            CharacterClassType targetClass,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr = null,
            bool isEmergencyAutoSwap = false)
        {
            if (!CanSwitchTo(targetClass, ignoreCooldown: isEmergencyAutoSwap))
                return false;

            int oldIdx = _activeSlotIndex;
            int newIdx = ClassToIndex(targetClass);

            PlayerEntity oldLeader = _heroes[oldIdx];
            PlayerEntity newLeader = _heroes[newIdx];
            CharacterClassType prevClass = IndexToClass(oldIdx);

            // Preserve seamless camera/world position and aim direction
            Vector2D swapPos = oldLeader.Position;
            newLeader.SetPosition(swapPos);
            newLeader.AimDirection = oldLeader.AimDirection;
            newLeader.AimTargetPosition = oldLeader.AimTargetPosition;

            _activeSlotIndex = newIdx;
            _switchCooldownRemaining = isEmergencyAutoSwap ? 0.5f : SwitchCooldownDuration;

            // Brief invincibility window on switch-in (longer on emergency KO rescue)
            newLeader.GrantInvincibility(isEmergencyAutoSwap ? 1.5f : 0.5f);

            // Execute signature Tag-In skill + 3-second Tag Synergy buff if off cooldown
            bool tagInFired = false;
            string tagInName = "";
            if (_tagInCooldowns[newIdx] <= 0f)
            {
                _tagInCooldowns[newIdx] = TagInCooldownDuration;
                tagInFired = true;
                tagInName = ExecuteTagInSkillAndBuff(newLeader, targetClass, enemyGrid, projMgr);
            }

            RefreshDeathSuppressionFlags();
            DamageMeterTracker.ActiveTracker?.RecordLeaderSwitched();
            _eventBus?.Publish(new LeaderSwitchedEvent(prevClass, targetClass, tagInFired, swapPos, tagInName));
            return true;
        }

        /// <summary>
        /// Cycles to the next alive, unlocked hero (Wizard -> Warrior -> Ranger -> Wizard).
        /// </summary>
        public bool CycleNextLeader(ISpatialGrid2D enemyGrid, ProjectileManager projMgr = null)
        {
            for (int offset = 1; offset <= 2; offset++)
            {
                int nextIdx = (_activeSlotIndex + offset) % 3;
                var candidate = IndexToClass(nextIdx);
                if (CanSwitchTo(candidate))
                {
                    return TrySwitchLeader(candidate, enemyGrid, projMgr);
                }
            }
            return false;
        }

        /// <summary>
        /// Per-frame party update: ticks switch/tag-in cooldowns, regenerates off-field hero HP,
        /// revives downed off-field heroes after 20s, and handles automatic emergency swap on leader KO.
        /// </summary>
        public void Update(float deltaTime, ISpatialGrid2D enemyGrid, ProjectileManager projMgr = null)
        {
            if (deltaTime <= 0f) return;

            if (_switchCooldownRemaining > 0f)
            {
                _switchCooldownRemaining = Math.Max(0f, _switchCooldownRemaining - deltaTime);
            }

            for (int i = 0; i < 3; i++)
            {
                if (_tagInCooldowns[i] > 0f)
                {
                    _tagInCooldowns[i] = Math.Max(0f, _tagInCooldowns[i] - deltaTime);
                }

                if (!_unlocked[i] || i == _activeSlotIndex) continue;

                var hero = _heroes[i];
                if (hero == null) continue;

                if (hero.IsDead)
                {
                    _reviveTimers[i] += deltaTime;
                    if (_reviveTimers[i] >= DownedReviveDuration)
                    {
                        _reviveTimers[i] = 0f;
                        hero.Revive(0.35f);
                        RefreshDeathSuppressionFlags();
                        _eventBus?.Publish(new PartyMemberRevivedEvent(IndexToClass(i)));
                    }
                }
                else if (hero.CurrentHealth < hero.Stats.MaxHealth)
                {
                    hero.Heal(hero.Stats.MaxHealth * OffFieldRegenPercentPerSec * deltaTime);
                }
            }

            // Handle active leader KO: emergency swap if another unlocked hero is alive, else party wipe
            var leader = ActiveLeader;
            if (leader != null && leader.IsDead && !_partyWipedPublished)
            {
                _reviveTimers[_activeSlotIndex] = 0f;
                int rescueSlot = FindNextAliveUnlockedSlot(_activeSlotIndex);
                if (rescueSlot >= 0)
                {
                    TrySwitchLeader(IndexToClass(rescueSlot), enemyGrid, projMgr, isEmergencyAutoSwap: true);
                }
                else
                {
                    _partyWipedPublished = true;
                    _eventBus?.Publish(new PlayerDiedEvent(leader.Id));
                }
            }
        }

        /// <summary>
        /// Synchronizes a newly acquired or upgraded passive across all inactive heroes in the expedition.
        /// </summary>
        public void SyncSharedPassiveToAll(string passiveId, PassiveDefinition def)
        {
            if (string.IsNullOrEmpty(passiveId) || def == null) return;

            for (int i = 0; i < 3; i++)
            {
                if (i == _activeSlotIndex) continue;
                var hero = _heroes[i];
                if (hero == null) continue;

                int newLv = hero.AddOrUpgradePassive(def.Id, def.MaxLevel);
                def.ApplyLevel?.Invoke(hero, newLv);
            }
        }

        /// <summary>
        /// Heals all alive unlocked expedition members by a percentage of MaxHealth (e.g. max-build fallback reward).
        /// </summary>
        public void HealAllMembers(float percentOfMaxHp)
        {
            if (percentOfMaxHp <= 0f) return;
            for (int i = 0; i < 3; i++)
            {
                if (_unlocked[i] && _heroes[i] != null && !_heroes[i].IsDead)
                {
                    _heroes[i].Heal(_heroes[i].Stats.MaxHealth * percentOfMaxHp);
                }
            }
        }

        private string ExecuteTagInSkillAndBuff(
            PlayerEntity hero,
            CharacterClassType classType,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr)
        {
            float ap = hero.Stats.AttackPowerMultiplier;
            Vector2D pos = hero.Position;

            switch (classType)
            {
                case CharacterClassType.Wizard:
                {
                    const string skillName = "비전 폭발";
                    float radius = 4.0f * hero.Stats.AreaMultiplier;
                    float dmg = 60f * ap;
                    hero.SetTagSynergyBuff(TagSynergyDuration, cdrBonus: 0.20f, armorBonus: 0f, moveSpeedBonus: 0f, critBonus: 0f);

                    if (enemyGrid != null)
                    {
                        int hit = enemyGrid.QueryRadiusNonAlloc(pos, radius, _tagQueryBuffer);
                        for (int i = 0; i < hit; i++)
                        {
                            if (_tagQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                            {
                                m.ApplyChill(2.5f, 0.50f);
                                CombatHitResolver.ResolveHit(hero, m, dmg, DamageType.Ice, pos, enemyGrid, _eventBus, Forge.RuneModifiers.None, "tag_wizard");
                            }
                        }
                    }

                    _eventBus?.Publish(new FrostNovaExecutedEvent(pos, radius, dmg));
                    _eventBus?.Publish(new TagInSkillExecutedEvent(classType, skillName, pos, radius));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.90f));
                    return skillName;
                }

                case CharacterClassType.Warrior:
                {
                    const string skillName = "수호의 강타";
                    float radius = 3.8f * hero.Stats.AreaMultiplier;
                    float dmg = 75f * ap;
                    hero.SetTagSynergyBuff(TagSynergyDuration, cdrBonus: 0f, armorBonus: 15f, moveSpeedBonus: 0f, critBonus: 0f);

                    if (enemyGrid != null)
                    {
                        int hit = enemyGrid.QueryRadiusNonAlloc(pos, radius, _tagQueryBuffer);
                        for (int i = 0; i < hit; i++)
                        {
                            if (_tagQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                            {
                                m.ApplyFreeze(1.0f);
                                CombatHitResolver.ResolveHit(hero, m, dmg, DamageType.Default, pos, enemyGrid, _eventBus, Forge.RuneModifiers.None, "tag_warrior");
                            }
                        }
                    }

                    _eventBus?.Publish(new WhirlwindExecutedEvent(pos, radius));
                    _eventBus?.Publish(new TagInSkillExecutedEvent(classType, skillName, pos, radius));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, 0.95f));
                    return skillName;
                }

                case CharacterClassType.Ranger:
                default:
                {
                    const string skillName = "질풍 사격";
                    float dmg = 40f * ap;
                    const int arrowCount = 7;
                    hero.SetTagSynergyBuff(TagSynergyDuration, cdrBonus: 0f, armorBonus: 0f, moveSpeedBonus: 0.25f, critBonus: 0.15f);

                    Vector2D baseDir = hero.AimDirection.SqrMagnitude > 0.01f ? hero.AimDirection.Normalized : Vector2D.Right;
                    if (projMgr != null)
                    {
                        float baseAngle = (float)Math.Atan2(baseDir.Y, baseDir.X);
                        float spreadRad = 70f * (float)Math.PI / 180f;
                        float step = spreadRad / (arrowCount - 1);
                        float start = baseAngle - spreadRad * 0.5f;

                        for (int i = 0; i < arrowCount; i++)
                        {
                            float a = start + step * i;
                            Vector2D dir = new Vector2D((float)Math.Cos(a), (float)Math.Sin(a));
                            projMgr.LaunchProjectile(
                                pos, dir, 19f * hero.Stats.ProjectileSpeedMultiplier, dmg, 999, 2.0f,
                                0f, 0f, hero.Stats.CritChance + 0.15f, hero.Stats.CritDamageMultiplier,
                                hero, Forge.RuneModifiers.None, "tag_ranger");
                        }
                    }
                    else if (enemyGrid != null)
                    {
                        int hit = enemyGrid.QueryRadiusNonAlloc(pos, 6.0f, _tagQueryBuffer);
                        for (int i = 0; i < hit && i < arrowCount; i++)
                        {
                            if (_tagQueryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                            {
                                CombatHitResolver.ResolveHit(hero, m, dmg, DamageType.Arrow, pos, enemyGrid, _eventBus, Forge.RuneModifiers.None, "tag_ranger");
                            }
                        }
                    }

                    _eventBus?.Publish(new PiercingArrowExecutedEvent(pos, baseDir, arrowCount));
                    _eventBus?.Publish(new TagInSkillExecutedEvent(classType, skillName, pos, 6.0f));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BowShoot, 0.95f));
                    return skillName;
                }
            }
        }

        private int FindNextAliveUnlockedSlot(int excludeIndex)
        {
            for (int offset = 1; offset <= 2; offset++)
            {
                int idx = (excludeIndex + offset) % 3;
                if (_unlocked[idx] && _heroes[idx] != null && !_heroes[idx].IsDead)
                    return idx;
            }
            return -1;
        }

        private void RefreshDeathSuppressionFlags()
        {
            // ExpeditionParty owns the party-wipe PlayerDiedEvent lifecycle and active field-leader flag
            // so off-field heroes never emit duplicate thaw shards or premature Game Over events.
            for (int i = 0; i < 3; i++)
            {
                if (_heroes[i] != null)
                {
                    _heroes[i].SuppressDeathEvent = true;
                    _heroes[i].IsActiveFieldLeader = (i == _activeSlotIndex);
                }
            }
        }
    }
}
