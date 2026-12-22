using System;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Tracks dynamic tension audio (Low-HP heartbeat + Rush BGM pitch boost),
    /// per-frame combat hit throttling, and combo pitch escalation for rapid hit/kill chains.
    /// </summary>
    public sealed class SoundTensionController
    {
        private const int MaxHitsPerFrame = 4;
        private const int MaxComboStacks = 12;
        private const float ComboWindowSeconds = 0.75f;

        private PlayerEntity _trackedPlayer;
        private bool _eventHighTension;
        private bool _lowHpTension;
        private float _heartbeatTimer;

        private int _lastHitFrame = -1;
        private int _currentFrameHitCount;
        private int _lastBurnDotFrame = -1;
        private int _lastShockDotFrame = -1;

        private int _comboStacks;
        private float _comboDecayTimer;

        public bool IsHighTension => _eventHighTension || _lowHpTension;

        public void BindPlayer(PlayerEntity player)
        {
            _trackedPlayer = player;
            _lowHpTension = false;
            _heartbeatTimer = 0f;
            _comboStacks = 0;
            _comboDecayTimer = 0f;
        }

        public void SetEventHighTension(bool isHighTension)
        {
            _eventHighTension = isHighTension;
        }

        public void ResetAllTension()
        {
            _eventHighTension = false;
            _lowHpTension = false;
            _heartbeatTimer = 0f;
            _comboStacks = 0;
            _comboDecayTimer = 0f;
        }

        public void RecordKill()
        {
            _comboStacks = Mathf.Min(MaxComboStacks, _comboStacks + 1);
            _comboDecayTimer = ComboWindowSeconds;
        }

        public float GetComboPitchBonus()
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableComboPitch || _comboStacks <= 0) return 0f;
            return Mathf.Min(0.18f, _comboStacks * 0.015f);
        }

        public void Tick(
            GameState currentGameState,
            float unscaledDeltaTime,
            Action refreshBgmPitch,
            Action<SoundEffectType, float, float> playSfx)
        {
            if (_comboDecayTimer > 0f)
            {
                _comboDecayTimer -= unscaledDeltaTime;
                if (_comboDecayTimer <= 0f)
                {
                    _comboStacks = 0;
                    _comboDecayTimer = 0f;
                }
            }

            if (currentGameState != GameState.Playing || _trackedPlayer == null || _trackedPlayer.IsDead)
            {
                if (_lowHpTension)
                {
                    _lowHpTension = false;
                    refreshBgmPitch?.Invoke();
                }
                return;
            }

            float maxHp = Mathf.Max(1f, _trackedPlayer.Stats.MaxHealth);
            float hpRatio = _trackedPlayer.CurrentHealth / maxHp;
            bool shouldBeLowHp = hpRatio > 0f && hpRatio < 0.25f;

            if (shouldBeLowHp != _lowHpTension)
            {
                _lowHpTension = shouldBeLowHp;
                _heartbeatTimer = 0.05f;
                refreshBgmPitch?.Invoke();
            }

            if (_lowHpTension)
            {
                _heartbeatTimer -= unscaledDeltaTime;
                if (_heartbeatTimer <= 0f)
                {
                    float urgency = Mathf.Clamp01(1f - (hpRatio / 0.25f));
                    _heartbeatTimer = Mathf.Lerp(0.95f, 0.62f, urgency);
                    playSfx?.Invoke(SoundEffectType.HeartbeatLowHp, Mathf.Lerp(0.45f, 0.78f, urgency), 0.35f);
                }
            }
        }

        public void HandleMonsterDamaged(
            int currentFrame,
            bool isCritical,
            DamageType damageType,
            Action<SoundEffectType, float, float> playSfx,
            bool wasBlockedByShield = false)
        {
            if (damageType == DamageType.BurnDot)
            {
                if (_lastBurnDotFrame != currentFrame)
                {
                    _lastBurnDotFrame = currentFrame;
                    playSfx?.Invoke(SoundEffectType.BurnTick, 0.38f, 0.06f);
                }
                return;
            }

            if (damageType == DamageType.ShockDot)
            {
                if (_lastShockDotFrame != currentFrame)
                {
                    _lastShockDotFrame = currentFrame;
                    playSfx?.Invoke(SoundEffectType.ShockTick, 0.42f, 0.07f);
                }
                return;
            }

            if (_lastHitFrame != currentFrame)
            {
                _lastHitFrame = currentFrame;
                _currentFrameHitCount = 0;
            }

            if (_currentFrameHitCount >= MaxHitsPerFrame) return;
            _currentFrameHitCount++;

            if (wasBlockedByShield)
            {
                playSfx?.Invoke(SoundEffectType.ShieldBlock, 0.85f, 0.05f);
                return;
            }

            _comboStacks = Mathf.Min(MaxComboStacks, _comboStacks + 1);
            _comboDecayTimer = ComboWindowSeconds;

            float baseVol = isCritical ? 0.95f : 0.80f;
            float volume = baseVol * (1.0f - (_currentFrameHitCount - 1) * 0.05f);

            switch (damageType)
            {
                case DamageType.Arrow:
                    playSfx?.Invoke(SoundEffectType.ArrowHit, volume, 0.08f);
                    break;
                case DamageType.WindGlaive:
                    playSfx?.Invoke(SoundEffectType.WindGlaiveHit, volume * 0.92f, 0.07f);
                    break;
                case DamageType.StellarRain:
                    playSfx?.Invoke(SoundEffectType.StellarRainHit, volume * 0.88f, 0.07f);
                    break;
                case DamageType.Fireball:
                    playSfx?.Invoke(SoundEffectType.FireballHit, volume, 0.05f);
                    break;
                default:
                    playSfx?.Invoke(SoundEffectType.MonsterHit, volume, 0.04f);
                    break;
            }

            if (isCritical)
            {
                playSfx?.Invoke(SoundEffectType.CritHit, 0.72f, 0.06f);
            }
        }
    }
}
