using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Listens to major impact Domain events and triggers screen-space UV shockwave distortion ripples
    /// via ShockwaveDistortionState with smart debouncing to preserve visual clarity.
    /// </summary>
    public sealed class ShockwaveDistortionManagerView : MonoBehaviour
    {
        private const float StandardDebounceSeconds = 0.35f;
        private const float HeavyCritKillDebounceSeconds = 0.90f;

        private EventBus _eventBus;
        private Camera _mainCam;
        private float _lastStandardTriggerTime = -10f;

        public void Initialize(EventBus eventBus, Camera mainCam = null)
        {
            _eventBus = eventBus;
            _mainCam = mainCam != null ? mainCam : Camera.main;
            ShockwaveDistortionState.Clear();

            if (_eventBus == null) return;
            _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Subscribe<ArcaneCoreSupernovaEvent>(OnSupernova);
            _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Subscribe<EarthshakerExecutedEvent>(OnEarthshaker);
            _eventBus.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
                _eventBus.Unsubscribe<ArcaneCoreSupernovaEvent>(OnSupernova);
                _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
                _eventBus.Unsubscribe<EarthshakerExecutedEvent>(OnEarthshaker);
                _eventBus.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
            }
            ShockwaveDistortionState.Clear();
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            ShockwaveDistortionState.Tick(Time.unscaledDeltaTime, _mainCam);
        }

        private bool TryConsumeDebounce()
        {
            float now = Time.unscaledTime;
            if (now - _lastStandardTriggerTime < StandardDebounceSeconds) return false;
            _lastStandardTriggerTime = now;
            return true;
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            ShockwaveDistortionState.Trigger(
                new Vector3(evt.Position.X, evt.Position.Y, 0f),
                maxRadius: 0.62f, duration: 0.52f, strength: 0.058f, thickness: 0.085f, edgeHighlight: 0.85f);
        }

        private void OnSupernova(ArcaneCoreSupernovaEvent evt)
        {
            ShockwaveDistortionState.Trigger(
                new Vector3(evt.Center.X, evt.Center.Y, 0f),
                maxRadius: 0.70f, duration: 0.55f, strength: 0.065f, thickness: 0.09f, edgeHighlight: 0.90f);
        }

        private void OnElementalReaction(ElementalReactionTriggeredEvent evt)
        {
            if (!evt.IsTagResonance) return;
            if (!TryConsumeDebounce()) return;
            ShockwaveDistortionState.Trigger(
                new Vector3(evt.Position.X, evt.Position.Y, 0f),
                maxRadius: 0.34f, duration: 0.28f, strength: 0.040f, thickness: 0.06f, edgeHighlight: 0.65f);
        }

        private void OnEarthshaker(EarthshakerExecutedEvent evt)
        {
            if (!TryConsumeDebounce()) return;
            ShockwaveDistortionState.Trigger(
                new Vector3(evt.CenterPosition.X, evt.CenterPosition.Y, 0f),
                maxRadius: 0.34f, duration: 0.30f, strength: 0.038f, thickness: 0.065f, edgeHighlight: 0.60f);
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (!evt.IsPoiseBreak) return;
            if (!TryConsumeDebounce()) return;
            ShockwaveDistortionState.Trigger(
                new Vector3(evt.Position.X, evt.Position.Y, 0f),
                maxRadius: 0.24f, duration: 0.24f, strength: 0.030f, thickness: 0.055f, edgeHighlight: 0.65f);
        }
    }
}
