using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# per-run Bounty Mission manager (rolls 3 tactical missions from a 10-mission pool).
    /// Encourages players to vary playstyle every run and rewards both in-run gold and permanent gems.
    /// </summary>
    public sealed class RunBountyManager
    {
        public const int ActiveBountySlots = 3;

        private readonly List<RunBountyInstance> _activeBounties = new List<RunBountyInstance>(ActiveBountySlots);
        private readonly EventBus _eventBus;
        private readonly Random _random;
        private GameSessionEntity _session;
        private UnifiedSaveManager _saveManager;
        private bool _subscribed;

        public IReadOnlyList<RunBountyInstance> ActiveBounties => _activeBounties;
        public int CompletedCountThisRun { get; private set; }
        public event Action OnBountiesChanged;

        public RunBountyManager(EventBus eventBus = null, int? seed = null)
        {
            _eventBus = eventBus;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            RollNewRunBounties();
        }

        public void BindRuntime(GameSessionEntity session, UnifiedSaveManager saveManager)
        {
            _session = session;
            _saveManager = saveManager;
            if (_eventBus != null && !_subscribed)
            {
                _subscribed = true;
                _eventBus.Subscribe<ProjectileReflectedEvent>(OnProjectileReflected);
                _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Subscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
                _eventBus.Subscribe<FeverStateChangedEvent>(OnFeverChanged);
                _eventBus.Subscribe<CursedShrineEvent>(OnCursedShrine);
                _eventBus.Subscribe<TreasureGoblinEvent>(OnTreasureGoblin);
                _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
                _eventBus.Subscribe<SurvivalTimeUpdatedEvent>(OnTimeUpdated);
            }
        }

        public void Unsubscribe()
        {
            if (_eventBus == null || !_subscribed) return;
            _subscribed = false;
            _eventBus.Unsubscribe<ProjectileReflectedEvent>(OnProjectileReflected);
            _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Unsubscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
            _eventBus.Unsubscribe<FeverStateChangedEvent>(OnFeverChanged);
            _eventBus.Unsubscribe<CursedShrineEvent>(OnCursedShrine);
            _eventBus.Unsubscribe<TreasureGoblinEvent>(OnTreasureGoblin);
            _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Unsubscribe<SurvivalTimeUpdatedEvent>(OnTimeUpdated);
        }

        public void RollNewRunBounties()
        {
            _activeBounties.Clear();
            CompletedCountThisRun = 0;

            var pool = new List<RunBountyInstance>(10)
            {
                new RunBountyInstance("b_reflect", "거울 반사로 투사체 8발 반사", RunBountyMetric.ReflectProjectiles, 8, 180, 2),
                new RunBountyInstance("b_barrel", "화약통·오브젝트 3회 발동", RunBountyMetric.FieldObjectsActivated, 3, 140, 2),
                new RunBountyInstance("b_elite", "정예 몬스터 3체 처치", RunBountyMetric.EliteKills, 3, 160, 2),
                new RunBountyInstance("b_fever", "각성 피버 2회 발동", RunBountyMetric.TriggerFever, 2, 160, 2),
                new RunBountyInstance("b_cursed", "저주 제단 계약 1회 돌파", RunBountyMetric.CompleteCursedShrine, 1, 220, 3),
                new RunBountyInstance("b_goblin", "황금 보물 고블린 1회 처치", RunBountyMetric.DefeatTreasureGoblin, 1, 220, 3),
                new RunBountyInstance("b_react", "원소 반응 18회 발동", RunBountyMetric.ElementalReactions, 18, 150, 2),
                new RunBountyInstance("b_survive", "전장 180초 생존 돌파", RunBountyMetric.SurviveSeconds, 180, 150, 2),
                new RunBountyInstance("b_boss", "보스 1체 격파", RunBountyMetric.DefeatBoss, 1, 200, 3)
            };

            for (int i = 0; i < ActiveBountySlots && pool.Count > 0; i++)
            {
                int idx = _random.Next(pool.Count);
                _activeBounties.Add(pool[idx]);
                pool.RemoveAt(idx);
            }

            OnBountiesChanged?.Invoke();
        }

        public void RecordProgress(RunBountyMetric metric, int delta = 1)
        {
            if (delta <= 0) return;
            bool changed = false;
            for (int i = 0; i < _activeBounties.Count; i++)
            {
                var b = _activeBounties[i];
                if (b.Metric != metric || b.IsCompleted) continue;

                int prev = b.CurrentCount;
                bool justDone = b.AddProgress(delta);
                if (b.CurrentCount != prev) changed = true;
                if (justDone) CompleteBounty(b);
            }
            if (changed) OnBountiesChanged?.Invoke();
        }

        private void CompleteBounty(RunBountyInstance b)
        {
            CompletedCountThisRun++;
            _session?.AddGold(b.GoldReward);

            if (_saveManager != null)
            {
                _saveManager.Data.TotalBountiesCompleted++;
                GemType gemType = (GemType)_random.Next(0, 3);
                if (gemType == GemType.Ruby) _saveManager.Data.SkillTree.RubyCount += b.GemReward;
                else if (gemType == GemType.Emerald) _saveManager.Data.SkillTree.EmeraldCount += b.GemReward;
                else _saveManager.Data.SkillTree.AmethystCount += b.GemReward;
                _saveManager.Save();
            }

            _eventBus?.Publish(new BountyCompletedEvent(b.Id, b.Title, b.GoldReward, b.GemReward));
            _eventBus?.Publish(new BattleBannerEvent("원정 현상금 달성!", $"{b.Title} (+{b.GoldReward}G · 보석 +{b.GemReward})", "star", 2.4f, colorTheme: 4));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.LevelUp, 0.90f));
        }

        private void OnProjectileReflected(ProjectileReflectedEvent _)
        {
            if (_saveManager != null) _saveManager.Data.TotalProjectilesReflected++;
            RecordProgress(RunBountyMetric.ReflectProjectiles, 1);
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            if (evt.IsElite && !evt.IsBoss) RecordProgress(RunBountyMetric.EliteKills, 1);
        }

        private void OnFieldObjectActivated(FieldObjectActivatedEvent _) => RecordProgress(RunBountyMetric.FieldObjectsActivated, 1);
        private void OnFeverChanged(FeverStateChangedEvent evt) { if (evt.IsActive) RecordProgress(RunBountyMetric.TriggerFever, 1); }
        private void OnCursedShrine(CursedShrineEvent evt) { if (evt.IsCompleted) RecordProgress(RunBountyMetric.CompleteCursedShrine, 1); }
        private void OnTreasureGoblin(TreasureGoblinEvent evt) { if (evt.IsDefeated) RecordProgress(RunBountyMetric.DefeatTreasureGoblin, 1); }
        private void OnElementalReaction(ElementalReactionTriggeredEvent _) => RecordProgress(RunBountyMetric.ElementalReactions, 1);
        private void OnBossDied(BossDiedEvent _) => RecordProgress(RunBountyMetric.DefeatBoss, 1);

        private void OnTimeUpdated(SurvivalTimeUpdatedEvent evt)
        {
            int secs = (int)evt.TotalSeconds;
            bool changed = false;
            for (int i = 0; i < _activeBounties.Count; i++)
            {
                var b = _activeBounties[i];
                if (b.Metric != RunBountyMetric.SurviveSeconds || b.IsCompleted) continue;
                int prev = b.CurrentCount;
                b.SetProgress(secs);
                if (b.CurrentCount != prev) changed = true;
                if (b.IsCompleted) CompleteBounty(b);
            }
            if (changed) OnBountiesChanged?.Invoke();
        }
    }
}
