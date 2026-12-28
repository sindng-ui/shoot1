using UnityEngine;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Config;

namespace HappyShoot.View.Cameras
{
    /// <summary>
    /// Smooth 2D camera follow controller with strictly decoupled Trauma-squared Perlin shake,
    /// directional impact kick, and Boss Kill dramatic zoom punch.
    /// Zero camera drift (shake/kick offsets never contaminate _basePosition) and unscaledDeltaTime
    /// vibration so impacts stay punchy even during Hit-Stop freezes.
    /// </summary>
    public class CameraFollowView : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothSpeed = 5.0f;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f);

        private Vector3 _basePosition;
        private bool _hasBasePosition;

        // Trauma-squared Perlin Noise shake (unscaledDeltaTime)
        private float _trauma;
        private float _traumaDecayRate = 3.6f;
        private float _maxShakeMagnitude = 0.42f;
        private float _noiseClock;

        // Directional impact kick (springs smoothly back to zero)
        private Vector3 _kickOffset;
        private float _kickRecoverSpeed = 14f;

        // Bonus 1: Boss Kill Dramatic Zoom Punch (never mutates TargetOrthoSize)
        private float _zoomPunchTimer;
        private float _zoomPunchDuration;
        private float _zoomPunchDelta;

        public static CameraFollowView Instance { get; private set; }

        public bool LockYAxis { get; set; }
        public float LockedY { get; set; }
        public float TargetOrthoSize { get; set; }
        public float OffsetX
        {
            get => _offset.x;
            set => _offset.x = value;
        }
        private UnityEngine.Camera _cam;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<UnityEngine.Camera>();
            if (_cam != null) TargetOrthoSize = _cam.orthographicSize;
            _basePosition = transform.position;
            _hasBasePosition = true;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target != null && !_hasBasePosition)
            {
                SnapToTarget();
            }
        }

        public void SnapToTarget()
        {
            if (_target == null) return;
            Vector3 desired = _target.position + _offset;
            if (LockYAxis) desired.y = LockedY + _offset.y;
            _basePosition = desired;
            _hasBasePosition = true;
            _kickOffset = Vector3.zero;
            transform.position = _basePosition;
        }

        public void TriggerShake(string skillId = null, float duration = 0.15f, float intensity = 0.2f, bool isHeavy = true)
        {
            if (!Domain.Settings.GameSettings.ScreenShake) return;
            var juice = Domain.Combat.GameJuiceRuntime.ActiveConfig;
            if (!juice.EnableScreenShake || juice.ShakeIntensityMultiplier <= 0.001f) return;
            if (!isHeavy && juice.HeavyShakeOnly) return;

            float skillScale = GetSkillShakeScale(skillId);
            float masterScale = GetMasterShakeScale();
            float juiceScale = juice.ShakeIntensityMultiplier * juice.GetIntensityScaleFromSetting(Domain.Settings.GameSettings.GameJuiceIntensity);
            float finalIntensity = intensity * (skillScale / 100f) * (masterScale / 100f) * juiceScale;

            if (finalIntensity <= 0.001f) return;

            // Map legacy intensity (0.05..0.50) to normalized trauma [0..1]
            float clampedIntensity = Mathf.Min(0.46f, finalIntensity);
            float addedTrauma = Mathf.Sqrt(clampedIntensity / _maxShakeMagnitude);
            _trauma = Mathf.Clamp01(Mathf.Max(_trauma, addedTrauma));

            float safeDur = Mathf.Clamp(duration, 0.08f, 0.75f);
            float desiredDecay = Mathf.Clamp(_trauma / safeDur, 2.4f, 6.0f);
            _traumaDecayRate = desiredDecay;
        }

        public void TriggerDirectionalKick(Vector2 direction, float magnitude = 0.18f, float recoverSpeed = 14f)
        {
            if (!Domain.Settings.GameSettings.ScreenShake) return;
            var juice = Domain.Combat.GameJuiceRuntime.ActiveConfig;
            if (!juice.EnableScreenShake || juice.ShakeIntensityMultiplier <= 0.001f) return;
            if (direction.sqrMagnitude < 0.0001f) return;

            Vector2 norm = direction.normalized;
            float juiceScale = juice.ShakeIntensityMultiplier * juice.GetIntensityScaleFromSetting(Domain.Settings.GameSettings.GameJuiceIntensity);
            float clampedMag = Mathf.Min(0.35f, magnitude * (GetMasterShakeScale() / 100f) * juiceScale);
            _kickOffset = new Vector3(norm.x * clampedMag, norm.y * clampedMag, 0f);
            _kickRecoverSpeed = Mathf.Max(6f, recoverSpeed);
        }

        /// <summary>
        /// Triggers a crisp temporary zoom-in punch (e.g., on Boss Kill) without altering TargetOrthoSize.
        /// </summary>
        public void TriggerZoomPunch(float zoomInDelta = 0.55f, float duration = 0.45f)
        {
            if (zoomInDelta <= 0.01f || duration <= 0.05f) return;
            _zoomPunchDelta = Mathf.Min(1.2f, zoomInDelta);
            _zoomPunchDuration = duration;
            _zoomPunchTimer = duration;
        }

        public static float GetMasterShakeScale()
        {
            var cfg = SkillConfigRepository.Instance.GetConfig();
            return cfg?.Exp?.MasterCameraShakeScale ?? 100f;
        }

        public static float GetSkillShakeScale(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return 100f;

            var cfg = SkillConfigRepository.Instance.GetConfig();
            if (cfg == null) return 100f;

            switch (skillId)
            {
                case SkillIds.Slash: return cfg.Slash?.CameraShakeScale ?? 0f;
                case SkillIds.GroundStomp: return cfg.GroundStomp?.CameraShakeScale ?? 0f;
                case SkillIds.Whirlwind: return cfg.Whirlwind?.CameraShakeScale ?? 0f;
                case SkillIds.Bow: return cfg.Bow?.CameraShakeScale ?? 0f;
                case SkillIds.Glaive: return cfg.Glaive?.CameraShakeScale ?? 0f;
                case SkillIds.ArrowRain: return cfg.ArrowRain?.CameraShakeScale ?? 0f;
                case SkillIds.Fireball: return cfg.Fireball?.CameraShakeScale ?? 0f;
                case SkillIds.FrostNova: return cfg.FrostNova?.CameraShakeScale ?? 0f;
                case SkillIds.Blizzard: return cfg.Blizzard?.CameraShakeScale ?? 0f;
                case SkillIds.ChainLightning: return cfg.ChainLightning?.CameraShakeScale ?? 0f;
                case SkillIds.Orbital: return cfg.Orbital?.CameraShakeScale ?? 0f;
                case SkillIds.BloodEater: return cfg.BloodEater?.CameraShakeScale ?? 0f;
                case SkillIds.TempestWhirlwind: return cfg.TempestWhirlwind?.CameraShakeScale ?? 0f;
                case SkillIds.Earthshaker: return cfg.Earthshaker?.CameraShakeScale ?? 0f;
                case SkillIds.StormBow: return cfg.StormBow?.CameraShakeScale ?? 0f;
                case SkillIds.PhantomGlaive: return cfg.PhantomGlaive?.CameraShakeScale ?? 0f;
                case SkillIds.StellarRain: return cfg.StellarRain?.CameraShakeScale ?? 0f;
                case SkillIds.MeteorStrike: return cfg.MeteorStrike?.CameraShakeScale ?? 0f;
                case SkillIds.GigastormLightning: return cfg.GigastormLightning?.CameraShakeScale ?? 0f;
                case SkillIds.BlizzardNova: return cfg.BlizzardNova?.CameraShakeScale ?? 0f;
                case SkillIds.GlacialCataclysm: return cfg.GlacialCataclysm?.CameraShakeScale ?? 0f;
                default: return 100f;
            }
        }

        public static bool IsSkillShakeEnabled(string skillId)
        {
            return GetSkillShakeScale(skillId) > 0.001f;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            // 1. Update clean base follow position (100% isolated from shake & kick offsets)
            Vector3 desiredPosition = _target.position + _offset;
            if (LockYAxis) desiredPosition.y = LockedY + _offset.y;

            if (!_hasBasePosition)
            {
                _basePosition = desiredPosition;
                _hasBasePosition = true;
            }
            else if (dt > 0f)
            {
                float followT = 1f - Mathf.Exp(-_smoothSpeed * dt);
                _basePosition = Vector3.Lerp(_basePosition, desiredPosition, followT);
            }

            // 2. Compute decoupled trauma-squared Perlin shake (unscaledDeltaTime keeps vibration crisp during Hit-Stop)
            Vector3 shakeOffset = Vector3.zero;
            if (_trauma > 0.0001f)
            {
                _noiseClock += udt * 26f;
                float shake = _trauma * _trauma * _maxShakeMagnitude;
                float nx = (Mathf.PerlinNoise(_noiseClock, 11.3f) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(37.7f, _noiseClock) - 0.5f) * 2f;
                shakeOffset = new Vector3(nx * shake, ny * shake, 0f);

                _trauma = Mathf.Max(0f, _trauma - _traumaDecayRate * udt);
                if (_trauma <= 0.0001f)
                {
                    _trauma = 0f;
                    _traumaDecayRate = 3.6f;
                }
            }

            // 3. Recover directional kick offset smoothly
            if (_kickOffset.sqrMagnitude > 0.00001f)
            {
                float kickT = 1f - Mathf.Exp(-_kickRecoverSpeed * udt);
                _kickOffset = Vector3.Lerp(_kickOffset, Vector3.zero, kickT);
            }
            else
            {
                _kickOffset = Vector3.zero;
            }

            transform.position = _basePosition + shakeOffset + _kickOffset;

            // 4. Orthographic zoom & temporary Boss Kill Zoom Punch
            if (_cam != null && TargetOrthoSize > 0f)
            {
                float zoomOffset = 0f;
                if (_zoomPunchTimer > 0f)
                {
                    _zoomPunchTimer = Mathf.Max(0f, _zoomPunchTimer - udt);
                    float progress = 1f - (_zoomPunchTimer / Mathf.Max(0.01f, _zoomPunchDuration));
                    // Sharp zoom-in peak at 20% then smooth elastic return
                    float curve = progress < 0.22f
                        ? Mathf.Sin((progress / 0.22f) * Mathf.PI * 0.5f)
                        : Mathf.Cos(((progress - 0.22f) / 0.78f) * Mathf.PI * 0.5f);
                    zoomOffset = -_zoomPunchDelta * Mathf.Clamp01(curve);
                }

                float desiredOrtho = Mathf.Max(3.5f, TargetOrthoSize + zoomOffset);
                if (Mathf.Abs(_cam.orthographicSize - desiredOrtho) > 0.005f)
                {
                    float speed = _zoomPunchTimer > 0f ? 14f : 3.5f;
                    float orthoT = 1f - Mathf.Exp(-speed * (_zoomPunchTimer > 0f ? udt : dt));
                    _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, desiredOrtho, orthoT);
                }
            }
        }
    }
}
