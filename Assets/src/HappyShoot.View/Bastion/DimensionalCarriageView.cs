using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Companion;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Presentation view for the Dimensional Carriage in Act 2 Step 5 (Moving Rail-Shooter Escape).
    /// Handles chassis rendering, dual animated spinning wheels, hero mount tracking,
    /// and impact flash/rumble vibration feedback.
    /// Strictly modular and under 300 lines.
    /// </summary>
    public class DimensionalCarriageView : MonoBehaviour
    {
        public DimensionalCarriageEntity Entity { get; private set; }

        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private EventBus _eventBus;

        private SpriteRenderer _chassisRenderer;
        private Transform _wheelRear;
        private Transform _wheelFront;
        private SpriteRenderer _wheelRearRenderer;
        private SpriteRenderer _wheelFrontRenderer;

        private float _flashTimer = 0f;
        private bool _wasFlashing = false;
        private float _rumbleTimer = 0f;
        private bool _isMounted = false;

        public void Initialize(
            DimensionalCarriageEntity entity,
            PlayerView playerView,
            CompanionManagerView companionManager,
            EventBus eventBus)
        {
            Entity = entity;
            _playerView = playerView;
            _companionManager = companionManager;
            _eventBus = eventBus;

            SetupRenderers();

            _eventBus?.Subscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Subscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Unsubscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
        }

        private void SetupRenderers()
        {
            // 1. Chassis Body on a dedicated child object so road-rumble localPosition never overwrites root world position
            var chassisGo = new GameObject("ChassisVisual");
            chassisGo.transform.SetParent(transform, false);
            chassisGo.transform.localPosition = Vector3.zero;
            _chassisRenderer = chassisGo.AddComponent<SpriteRenderer>();
            _chassisRenderer.sprite = DimensionalCarriageSpriteHelper.GetOrCreateChassisSprite();
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_chassisRenderer);
            SortingLayerHelper.ApplyActorYSort(_chassisRenderer, transform.position.y, -2);
            transform.localScale = Vector3.one * 2.2f;

            // 2. Rear Wheel
            var rearGo = new GameObject("CarriageWheel_Rear");
            rearGo.transform.SetParent(transform, false);
            rearGo.transform.localPosition = new Vector3(-0.72f, -0.45f, 0f);
            rearGo.transform.localScale = Vector3.one * 1.1f;
            _wheelRear = rearGo.transform;
            _wheelRearRenderer = rearGo.AddComponent<SpriteRenderer>();
            _wheelRearRenderer.sprite = DimensionalCarriageSpriteHelper.GetOrCreateWheelSprite();
            SortingLayerHelper.ApplyActorYSort(_wheelRearRenderer, transform.position.y, -1);

            // 3. Front Wheel
            var frontGo = new GameObject("CarriageWheel_Front");
            frontGo.transform.SetParent(transform, false);
            frontGo.transform.localPosition = new Vector3(0.72f, -0.45f, 0f);
            frontGo.transform.localScale = Vector3.one * 1.1f;
            _wheelFront = frontGo.transform;
            _wheelFrontRenderer = frontGo.AddComponent<SpriteRenderer>();
            _wheelFrontRenderer.sprite = DimensionalCarriageSpriteHelper.GetOrCreateWheelSprite();
            SortingLayerHelper.ApplyActorYSort(_wheelFrontRenderer, transform.position.y, -1);
        }

        public void MountHeroes()
        {
            _isMounted = true;
            UpdateHeroPositions();
        }

        public void DismountHeroes()
        {
            _isMounted = false;
        }

        private void Update()
        {
            if (Entity == null) return;

            float dt = Time.deltaTime;
            Entity.Update(dt);

            // Update world position & Y-sorting
            transform.position = new Vector3(Entity.Position.X, Entity.Position.Y, 0f);
            SortingLayerHelper.ApplyActorYSort(_chassisRenderer, transform.position.y, -2);
            SortingLayerHelper.ApplyActorYSort(_wheelRearRenderer, transform.position.y, -1);
            SortingLayerHelper.ApplyActorYSort(_wheelFrontRenderer, transform.position.y, -1);

            // High-speed spinning wheels (600 deg/sec)
            float wheelRot = -620f * dt;
            if (_wheelRear != null) _wheelRear.Rotate(0f, 0f, wheelRot);
            if (_wheelFront != null) _wheelFront.Rotate(0f, 0f, wheelRot);

            // Subtle road rumble bounce
            _rumbleTimer += dt * 28f;
            float rumbleY = Mathf.Sin(_rumbleTimer) * 0.035f;
            _chassisRenderer.transform.localPosition = new Vector3(0f, rumbleY, 0f);

            // Flash effect recovery (LDR Hit-Flash shader + tint, guarded to avoid per-frame MPB churn)
            if (_flashTimer > 0f)
            {
                _wasFlashing = true;
                _flashTimer -= dt;
                float t = Mathf.Clamp01(_flashTimer / 0.15f);
                Color c = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f, 1f), t);
                _chassisRenderer.color = c;
                HitFlashMaterialHelper.SetFlash(_chassisRenderer, Color.white, t * 0.7f);
            }
            else if (_wasFlashing)
            {
                _wasFlashing = false;
                _chassisRenderer.color = Color.white;
                HitFlashMaterialHelper.ClearFlash(_chassisRenderer);
            }

            // Sync hero positions on the carriage deck
            if (_isMounted)
            {
                UpdateHeroPositions();
            }
        }

        private void UpdateHeroPositions()
        {
            if (Entity == null) return;

            // 1. Wizard (Player) sits centrally on the carriage platform
            if (_playerView != null && _playerView.Entity != null)
            {
                var wizPos = Entity.WizardWorldPosition;
                _playerView.Entity.SetPosition(wizPos);
                _playerView.transform.position = new Vector3(wizPos.X, wizPos.Y, 0f);
            }

            // 2. Active AI Companions (dynamically mount up to 2 active companions — Warrior, Ranger, or Wizard)
            if (_companionManager != null)
            {
                int seatIndex = 0;
                MountCompanionIfActive(_companionManager.WarriorView, ref seatIndex);
                MountCompanionIfActive(_companionManager.RangerView, ref seatIndex);
                MountCompanionIfActive(_companionManager.WizardView, ref seatIndex);
            }
        }

        private void MountCompanionIfActive(CompanionView companion, ref int seatIndex)
        {
            if (companion == null || !companion.gameObject.activeSelf || companion.Entity == null || seatIndex >= 2)
                return;

            var seatPos = seatIndex == 0 ? Entity.WarriorWorldPosition : Entity.RangerWorldPosition;
            companion.Entity.Position = seatPos;
            companion.transform.position = new Vector3(seatPos.X, seatPos.Y, 0f);
            seatIndex++;
        }

        private void OnCarriageDamaged(CarriageDamagedEvent evt)
        {
            _flashTimer = 0.15f;
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.CarriageImpact, 1.0f));
        }

        private void OnCarriageDestroyed(CarriageDestroyedEvent evt)
        {
            _isMounted = false;
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.6f));
            Debug.LogWarning("[DimensionalCarriageView] The Carriage has been destroyed! Escape failed!");
        }
    }
}
