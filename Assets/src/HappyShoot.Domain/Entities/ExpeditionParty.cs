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
    /// Pure C# domain model for the dynamic real-time expedition party (3 core heroes + 4+ hero expansion).
    /// Backed by a zero-GC indexed List&lt;PartyMemberSlot&gt; and data-driven HeroClassCatalog Tag-In specs.
    /// Preserves 100% backward compatibility with the legacy 3-hero constructor and ClassToIndex/IndexToClass APIs.
    /// </summary>
    public partial class ExpeditionParty
    {
        public const float SwitchCooldownDuration = 2.5f;
        public const float TagInCooldownDuration = 6.0f;
        public const float TagSynergyDuration = 3.0f;
        public const float OffFieldRegenPercentPerSec = 0.025f; // 2.5% MaxHP/sec
        public const float DownedReviveDuration = 20.0f;

        private readonly List<PartyMemberSlot> _slots = new List<PartyMemberSlot>(4);
        private readonly List<ISpatialEntity> _tagQueryBuffer = new List<ISpatialEntity>(48);
        private readonly EventBus _eventBus;

        private int _activeSlotIndex;
        private float _switchCooldownRemaining;
        private bool _partyWipedPublished;

        public int MemberCount => _slots.Count;
        public IReadOnlyList<PartyMemberSlot> Slots => _slots;
        public int ActiveSlotIndex => _activeSlotIndex;
        public CharacterClassType ActiveLeaderClass => _slots.Count > 0 ? _slots[_activeSlotIndex].ClassType : CharacterClassType.Wizard;
        public PlayerEntity ActiveLeader => _slots.Count > 0 ? _slots[_activeSlotIndex].Hero : null;
        public float SwitchCooldownRemaining => _switchCooldownRemaining;
        public bool CanSwitchNow => _switchCooldownRemaining <= 0f;

        /// <summary>
        /// Dynamic constructor supporting N expedition party members (3 core heroes or 4+ expanded roster).
        /// </summary>
        public ExpeditionParty(
            IReadOnlyList<PartyMemberSlot> slots,
            CharacterClassType startingLeader = CharacterClassType.Wizard,
            EventBus eventBus = null)
        {
            if (slots == null || slots.Count == 0)
                throw new ArgumentException("ExpeditionParty requires at least one member slot.", nameof(slots));

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i] ?? throw new ArgumentNullException(nameof(slots), $"Slot {i} is null.");
                slot.SlotIndex = _slots.Count;
                _slots.Add(slot);
            }

            _eventBus = eventBus ?? _slots[0].Hero.EventBus;

            int desiredSlot = FindSlotIndex(startingLeader);
            _activeSlotIndex = (desiredSlot >= 0 && _slots[desiredSlot].IsUnlocked) ? desiredSlot : FindFirstUnlockedSlot();

            RefreshDeathSuppressionFlags();
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Hero.OnTagResonanceTriggered += HandleHeroTagResonance;
            }
        }

        /// <summary>
        /// Backward-compatible 3-hero constructor (Wizard, Warrior, Ranger).
        /// </summary>
        public ExpeditionParty(
            PlayerEntity wizard,
            PlayerEntity warrior,
            PlayerEntity ranger,
            bool warriorUnlocked,
            bool rangerUnlocked,
            CharacterClassType startingLeader = CharacterClassType.Wizard,
            EventBus eventBus = null)
            : this(
                new[]
                {
                    new PartyMemberSlot(CharacterClassType.Wizard, wizard ?? throw new ArgumentNullException(nameof(wizard)), isUnlocked: true, slotIndex: 0),
                    new PartyMemberSlot(CharacterClassType.Warrior, warrior ?? throw new ArgumentNullException(nameof(warrior)), isUnlocked: warriorUnlocked, slotIndex: 1),
                    new PartyMemberSlot(CharacterClassType.Ranger, ranger ?? throw new ArgumentNullException(nameof(ranger)), isUnlocked: rangerUnlocked, slotIndex: 2)
                },
                startingLeader,
                eventBus)
        {
        }

        /// <summary>
        /// Dynamically appends an additional member slot (e.g., 4th hero or guest hero) at runtime.
        /// </summary>
        public PartyMemberSlot AddMember(PlayerEntity hero, bool unlocked = true, string customMemberKey = null)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            var slot = new PartyMemberSlot(hero.ClassType, hero, unlocked, customMemberKey, _slots.Count);
            _slots.Add(slot);
            hero.OnTagResonanceTriggered += HandleHeroTagResonance;
            RefreshDeathSuppressionFlags();
            return slot;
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
            for (int i = 0; i < _slots.Count; i++) _slots[i].TagInCooldown = 0f;
        }

        public void ReduceDownedReviveTimers(float seconds)
        {
            if (seconds <= 0f) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsUnlocked && slot.Hero != null && slot.Hero.IsDead)
                {
                    slot.ReviveTimer += seconds;
                    if (slot.ReviveTimer >= DownedReviveDuration)
                    {
                        slot.ReviveTimer = 0f;
                        slot.Hero.Revive(0.35f);
                        RefreshDeathSuppressionFlags();
                        _eventBus?.Publish(new PartyMemberRevivedEvent(slot.ClassType));
                    }
                }
            }
        }

        public void UnlockAllAndFullHealForNextAct()
        {
            _partyWipedPublished = false;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                slot.IsUnlocked = true;
                if (slot.Hero != null)
                {
                    if (slot.Hero.IsDead) slot.Hero.Revive(1.0f);
                    else slot.Hero.Heal(slot.Hero.Stats.MaxHealth);
                }
                slot.ReviveTimer = 0f;
                slot.TagInCooldown = 0f;
            }
            _switchCooldownRemaining = 0f;
            RefreshDeathSuppressionFlags();
        }

        public static int ClassToIndex(CharacterClassType classType) => HeroClassCatalog.Get(classType).DefaultPartySlotOrder;

        public static CharacterClassType IndexToClass(int index)
        {
            var defs = HeroClassCatalog.AllDefinitions;
            if ((uint)index < (uint)defs.Count) return defs[index].ClassType;
            return CharacterClassType.Wizard;
        }

        public int FindSlotIndex(CharacterClassType classType)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].ClassType == classType) return i;
            }
            return -1;
        }

        public PlayerEntity GetHero(CharacterClassType classType)
        {
            int idx = FindSlotIndex(classType);
            return idx >= 0 ? _slots[idx].Hero : null;
        }

        public bool IsUnlocked(CharacterClassType classType)
        {
            int idx = FindSlotIndex(classType);
            return idx >= 0 && _slots[idx].IsUnlocked;
        }

        public float GetTagInCooldownRemaining(CharacterClassType classType)
        {
            int idx = FindSlotIndex(classType);
            return idx >= 0 ? _slots[idx].TagInCooldown : 0f;
        }

        public float GetReviveTimerRemaining(CharacterClassType classType)
        {
            int idx = FindSlotIndex(classType);
            return idx >= 0 ? _slots[idx].ReviveTimer : 0f;
        }

        public void SetUnlocked(CharacterClassType classType, bool unlocked)
        {
            int idx = FindSlotIndex(classType);
            if (idx < 0) return;
            if (idx == 0 && _slots[0].ClassType == CharacterClassType.Wizard) unlocked = true;
            _slots[idx].IsUnlocked = unlocked;
            RefreshDeathSuppressionFlags();
        }

        public int GetAliveUnlockedCount()
        {
            int alive = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsUnlocked && slot.Hero != null && !slot.Hero.IsDead) alive++;
            }
            return alive;
        }

        public bool CanSwitchToSlot(int targetSlotIndex, bool ignoreCooldown = false)
        {
            if ((uint)targetSlotIndex >= (uint)_slots.Count) return false;
            if (targetSlotIndex == _activeSlotIndex) return false;
            var slot = _slots[targetSlotIndex];
            if (!slot.IsUnlocked) return false;
            if (slot.Hero == null || slot.Hero.IsDead) return false;
            if (!ignoreCooldown && _switchCooldownRemaining > 0f) return false;
            return true;
        }

        public bool CanSwitchTo(CharacterClassType targetClass, bool ignoreCooldown = false)
        {
            return CanSwitchToSlot(FindSlotIndex(targetClass), ignoreCooldown);
        }

        public bool TrySwitchLeader(
            CharacterClassType targetClass,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr = null,
            bool isEmergencyAutoSwap = false)
        {
            return TrySwitchToSlot(FindSlotIndex(targetClass), enemyGrid, projMgr, isEmergencyAutoSwap);
        }

        public bool TrySwitchToSlot(
            int targetSlotIndex,
            ISpatialGrid2D enemyGrid,
            ProjectileManager projMgr = null,
            bool isEmergencyAutoSwap = false)
        {
            if (!CanSwitchToSlot(targetSlotIndex, ignoreCooldown: isEmergencyAutoSwap))
                return false;

            var oldSlot = _slots[_activeSlotIndex];
            var newSlot = _slots[targetSlotIndex];
            PlayerEntity oldLeader = oldSlot.Hero;
            PlayerEntity newLeader = newSlot.Hero;
            CharacterClassType prevClass = oldSlot.ClassType;
            CharacterClassType targetClass = newSlot.ClassType;

            Vector2D swapPos = oldLeader.Position;
            newLeader.SetPosition(swapPos);
            newLeader.AimDirection = oldLeader.AimDirection;
            newLeader.AimTargetPosition = oldLeader.AimTargetPosition;

            _activeSlotIndex = targetSlotIndex;
            float baseCd = Math.Max(0.5f, SwitchCooldownDuration - newLeader.RelicTagSwitchCooldownReduction);
            _switchCooldownRemaining = isEmergencyAutoSwap ? 0.5f : baseCd;
            if (newLeader.RelicTagSwitchCooldownReduction > 0f)
            {
                newLeader.SetRelicTagBurstBuff(4.0f, 0.22f);
            }
            newLeader.GrantInvincibility(isEmergencyAutoSwap ? 1.5f : 0.5f);

            bool tagInFired = false;
            string tagInName = "";
            if (newSlot.TagInCooldown <= 0f)
            {
                newSlot.TagInCooldown = TagInCooldownDuration;
                tagInFired = true;
                tagInName = ExecuteTagInSkillAndBuff(newLeader, targetClass, enemyGrid, projMgr);
            }

            RefreshDeathSuppressionFlags();
            DamageMeterTracker.ActiveTracker?.RecordLeaderSwitched();
            _eventBus?.Publish(new LeaderSwitchedEvent(prevClass, targetClass, tagInFired, swapPos, tagInName));
            return true;
        }

        public bool CycleNextLeader(ISpatialGrid2D enemyGrid, ProjectileManager projMgr = null)
        {
            int count = _slots.Count;
            for (int offset = 1; offset < count; offset++)
            {
                int nextIdx = (_activeSlotIndex + offset) % count;
                if (CanSwitchToSlot(nextIdx))
                {
                    return TrySwitchToSlot(nextIdx, enemyGrid, projMgr);
                }
            }
            return false;
        }

        public void Update(float deltaTime, ISpatialGrid2D enemyGrid, ProjectileManager projMgr = null)
        {
            if (deltaTime <= 0f || _slots.Count == 0) return;

            if (_switchCooldownRemaining > 0f)
            {
                _switchCooldownRemaining = Math.Max(0f, _switchCooldownRemaining - deltaTime);
            }

            int count = _slots.Count;
            for (int i = 0; i < count; i++)
            {
                var slot = _slots[i];
                if (slot.TagInCooldown > 0f)
                {
                    slot.TagInCooldown = Math.Max(0f, slot.TagInCooldown - deltaTime);
                }

                if (!slot.IsUnlocked || i == _activeSlotIndex) continue;

                var hero = slot.Hero;
                if (hero == null) continue;

                if (hero.IsDead)
                {
                    slot.ReviveTimer += deltaTime;
                    if (slot.ReviveTimer >= DownedReviveDuration)
                    {
                        slot.ReviveTimer = 0f;
                        hero.Revive(0.35f);
                        RefreshDeathSuppressionFlags();
                        _eventBus?.Publish(new PartyMemberRevivedEvent(slot.ClassType));
                    }
                }
                else if (hero.CurrentHealth < hero.Stats.MaxHealth)
                {
                    hero.Heal(hero.Stats.MaxHealth * OffFieldRegenPercentPerSec * deltaTime);
                }
            }

            var leader = ActiveLeader;
            if (leader != null && leader.IsDead && !_partyWipedPublished)
            {
                _slots[_activeSlotIndex].ReviveTimer = 0f;
                int rescueSlot = FindNextAliveUnlockedSlot(_activeSlotIndex);
                if (rescueSlot >= 0)
                {
                    TrySwitchToSlot(rescueSlot, enemyGrid, projMgr, isEmergencyAutoSwap: true);
                }
                else
                {
                    _partyWipedPublished = true;
                    _eventBus?.Publish(new PlayerDiedEvent(leader.Id));
                }
            }
        }

        public void SyncSharedPassiveToAll(string passiveId, PassiveDefinition def)
        {
            if (string.IsNullOrEmpty(passiveId) || def == null) return;

            for (int i = 0; i < _slots.Count; i++)
            {
                if (i == _activeSlotIndex) continue;
                var hero = _slots[i].Hero;
                if (hero == null) continue;

                int newLv = hero.AddOrUpgradePassive(def.Id, def.MaxLevel);
                def.ApplyLevel?.Invoke(hero, newLv);
            }
        }

        public void HealAllMembers(float percentOfMaxHp)
        {
            if (percentOfMaxHp <= 0f) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsUnlocked && slot.Hero != null && !slot.Hero.IsDead)
                {
                    slot.Hero.Heal(slot.Hero.Stats.MaxHealth * percentOfMaxHp);
                }
            }
        }

        private int FindFirstUnlockedSlot()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].IsUnlocked) return i;
            }
            return 0;
        }

        private int FindNextAliveUnlockedSlot(int excludeIndex)
        {
            int count = _slots.Count;
            for (int offset = 1; offset < count; offset++)
            {
                int idx = (excludeIndex + offset) % count;
                var slot = _slots[idx];
                if (slot.IsUnlocked && slot.Hero != null && !slot.Hero.IsDead) return idx;
            }
            return -1;
        }

        private void RefreshDeathSuppressionFlags()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var hero = _slots[i].Hero;
                if (hero != null)
                {
                    hero.SuppressDeathEvent = true;
                    hero.IsActiveFieldLeader = (i == _activeSlotIndex);
                }
            }
        }
    }
}
