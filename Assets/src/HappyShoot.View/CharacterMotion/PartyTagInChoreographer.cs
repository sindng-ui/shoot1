using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage D 3-Hero Party Tag-In & Elemental Synergy choreographer (0-GC, Zero-Blur).
    /// Orchestrates incoming leader signature drop-ins, outgoing companion backsteps,
    /// 3-second synergy tether beams + leader class crest ring, and cooperative elemental weapon infusions.
    /// </summary>
    public sealed class PartyTagInChoreographer : MonoBehaviour
    {
        private const int MaxTethers = 2;
        private static Sprite _tetherBarSprite;
        private static Sprite _crestRingSprite;

        private PlayerView _playerView;
        private HeroCharacterRigView _leaderRigOverride;
        private Transform _leaderTfOverride;
        private CompanionManagerView _companionManager;
        private EventBus _eventBus;

        private readonly GameObject[] _tetherGos = new GameObject[MaxTethers];
        private readonly SpriteRenderer[] _tetherSrs = new SpriteRenderer[MaxTethers];
        private GameObject _crestGo;
        private SpriteRenderer _crestSr;

        private float _synergyTimer;
        private float _pulsePhase;
        private Color _activeSynergyColor = new Color(0.76f, 0.48f, 1.0f, 1f);
        private bool _initialized;
        private bool _subscribedLeaderSwitch;

        public bool IsSynergyTetherActive => _synergyTimer > 0f;
        public float SynergyRemainingSeconds => Mathf.Max(0f, _synergyTimer);
        public int TrinityBurstVisualCount { get; private set; }

        public void Initialize(PlayerView playerView, CompanionManagerView companionManager, EventBus eventBus, bool deferLeaderSwitchToController = false)
        {
            InitializeInternal(playerView, null, null, companionManager, eventBus, deferLeaderSwitchToController);
        }

        public void Initialize(HeroCharacterRigView leaderRig, Transform leaderTf, CompanionManagerView companionManager, EventBus eventBus, bool deferLeaderSwitchToController = false)
        {
            InitializeInternal(null, leaderRig, leaderTf, companionManager, eventBus, deferLeaderSwitchToController);
        }

        private void InitializeInternal(
            PlayerView playerView,
            HeroCharacterRigView leaderRigOverride,
            Transform leaderTfOverride,
            CompanionManagerView companionManager,
            EventBus eventBus,
            bool deferLeaderSwitchToController)
        {
            if (_initialized) return;
            _initialized = true;

            _playerView = playerView;
            _leaderRigOverride = leaderRigOverride;
            _leaderTfOverride = leaderTfOverride;
            _companionManager = companionManager;
            _eventBus = eventBus;

            EnsureSprites();
            BuildVisuals();

            if (!deferLeaderSwitchToController)
            {
                _eventBus?.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
                _subscribedLeaderSwitch = true;
            }
            _eventBus?.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus?.Subscribe<TrinityBurstExecutedEvent>(OnTrinityBurstExecuted);
        }

        private HeroCharacterRigView ResolveLeaderRig() => _playerView != null ? _playerView.RigView : _leaderRigOverride;
        private Transform ResolveLeaderTransform() => _playerView != null ? _playerView.transform : _leaderTfOverride;

        private void OnDestroy()
        {
            if (_subscribedLeaderSwitch)
            {
                _eventBus?.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
                _subscribedLeaderSwitch = false;
            }
            _eventBus?.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus?.Unsubscribe<TrinityBurstExecutedEvent>(OnTrinityBurstExecuted);
        }

        private void BuildVisuals()
        {
            for (int i = 0; i < MaxTethers; i++)
            {
                var go = new GameObject($"PartySynergyTether_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _tetherBarSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.ActorsId, -5);
                go.SetActive(false);
                _tetherGos[i] = go;
                _tetherSrs[i] = sr;
            }

            _crestGo = new GameObject("PartyLeaderCrestRing");
            _crestGo.transform.SetParent(transform, false);
            _crestSr = _crestGo.AddComponent<SpriteRenderer>();
            _crestSr.sprite = _crestRingSprite;
            SortingLayerHelper.ApplyLayer(_crestSr, SortingLayerHelper.GroundDecalId, 3);
            _crestGo.SetActive(false);
        }

        public void HandleLeaderSwitched(LeaderSwitchedEvent evt) => OnLeaderSwitched(evt);

        private void OnLeaderSwitched(LeaderSwitchedEvent evt)
        {
            var cfg = CharacterMotionRuntime.ActiveConfig;
            _activeSynergyColor = ResolveClassCrestColor(evt.NewLeader);

            if (cfg.EnablePartyTagInChoreography)
            {
                // 1. Incoming leader signature Tag-In entrance pose + burst ring
                var pose = HeroStageDResolver.ResolveTagInPose(evt.NewLeader);
                ResolveLeaderRig()?.TriggerStageDPose(pose);

                Transform leaderTf = ResolveLeaderTransform();
                Vector3 pos = leaderTf != null ? leaderTf.position : new Vector3(evt.Position.X, evt.Position.Y, 0f);
                FootstepDustPoolView.Instance?.SpawnRingPulse(pos, _activeSynergyColor, 0.55f, 2.20f, 0.30f);
                FootstepDustPoolView.Instance?.SpawnBurstDust(pos, Vector2.up, _activeSynergyColor, count: 6, speed: 2.4f, scale: 1.05f, useSpark: true);
                Background.BackgroundAmbientDustView.Instance?.ApplyWindImpulse(new Vector2(pos.x, pos.y), Vector2.zero, 7.5f, 8.5f);

                // 2. Outgoing leader (now AI companion) performs nimble cute backstep hop
                var outgoingCompanion = FindActiveCompanionByClass(evt.PreviousLeader);
                outgoingCompanion?.RigView?.TriggerStageDPose(HeroCeremonyPoseType.TagOutBackstep);

                // 3. Activate 3-second Party Synergy Tethers & Leader Crest Ring
                _synergyTimer = ExpeditionParty.TagSynergyDuration;
                _pulsePhase = 0f;
            }

            if (cfg.EnableElementalWeaponInfusion)
            {
                var element = HeroStageDResolver.ResolveInfusionFromTagIn(evt.NewLeader, evt.PreviousLeader);
                ApplyInfusionToParty(element, duration: 3.5f);
            }
        }

        private void OnElementalReaction(ElementalReactionTriggeredEvent evt)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableElementalWeaponInfusion) return;
            var element = HeroStageDResolver.ResolveInfusionFromReaction(evt.ReactionType);
            ApplyInfusionToParty(element, evt.IsTagResonance ? 5.0f : 4.0f);
        }

        private void OnTrinityBurstExecuted(TrinityBurstExecutedEvent evt)
        {
            TrinityBurstVisualCount++;
            _activeSynergyColor = new Color(1.00f, 0.86f, 0.36f, 1f);
            _synergyTimer = Mathf.Max(_synergyTimer, 4.5f);
            _pulsePhase = 0f;

            // 1. All active heroes perform dramatic combo ceremony poses
            ResolveLeaderRig()?.TriggerStageDPose(HeroStageDResolver.ResolveTagInPose(evt.InitiatorClass));
            if (_companionManager != null)
            {
                if (_companionManager.IsWarriorActive) _companionManager.WarriorView?.RigView?.TriggerStageDPose(HeroCeremonyPoseType.TagInWarriorMeteor);
                if (_companionManager.IsWizardActive) _companionManager.WizardView?.RigView?.TriggerStageDPose(HeroCeremonyPoseType.TagInWizardPortal);
                if (_companionManager.IsRangerActive) _companionManager.RangerView?.RigView?.TriggerStageDPose(HeroCeremonyPoseType.TagInRangerVolley);
            }

            // 2. Three concentric class-colored shockwave rings + radiant sparks (Zero-Blur)
            Transform leaderTf = ResolveLeaderTransform();
            Vector3 center = leaderTf != null ? leaderTf.position : new Vector3(evt.Center.X, evt.Center.Y, 0f);
            float outerRadius = Mathf.Clamp(evt.Radius * 0.85f, 3.2f, 8.5f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(center, ResolveClassCrestColor(CharacterClassType.Warrior), 0.70f, outerRadius * 0.72f, 0.36f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(center, ResolveClassCrestColor(CharacterClassType.Wizard), 0.85f, outerRadius * 0.90f, 0.44f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(center, ResolveClassCrestColor(CharacterClassType.Ranger), 1.00f, outerRadius, 0.52f);
            FootstepDustPoolView.Instance?.SpawnBurstDust(center, Vector2.up, _activeSynergyColor, count: 10, speed: 3.4f, scale: 1.25f, useSpark: true);
            Background.BackgroundAmbientDustView.Instance?.ApplyWindImpulse(new Vector2(center.x, center.y), Vector2.zero, 11.5f, 11.0f);

            // 3. Dramatic impact feel (HitStop + ZoomPunch + Shake + Party Arcane Infusion)
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Dramatic, 0.06f, 0.12f);
            CameraFollowView.Instance?.TriggerZoomPunch(0.35f, 0.28f);
            CameraFollowView.Instance?.TriggerShake("meteor_strike", 0.50f, 0.25f);
            ApplyInfusionToParty(WeaponInfusionElement.Arcane, duration: 5.0f);
        }

        private void ApplyInfusionToParty(WeaponInfusionElement element, float duration)
        {
            ResolveLeaderRig()?.TriggerElementalInfusion(element, duration);
            if (_companionManager == null) return;
            if (_companionManager.IsWarriorActive) _companionManager.WarriorView?.RigView?.TriggerElementalInfusion(element, duration);
            if (_companionManager.IsRangerActive) _companionManager.RangerView?.RigView?.TriggerElementalInfusion(element, duration);
            if (_companionManager.IsWizardActive) _companionManager.WizardView?.RigView?.TriggerElementalInfusion(element, duration);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            Transform leaderTf = ResolveLeaderTransform();
            if (_synergyTimer <= 0f || leaderTf == null)
            {
                HideAllVisuals();
                return;
            }

            _synergyTimer = Mathf.Max(0f, _synergyTimer - dt);
            _pulsePhase += dt;

            if (_synergyTimer <= 0f)
            {
                HideAllVisuals();
                return;
            }

            float fade = Mathf.Clamp01(_synergyTimer * 1.4f);
            float pulse = 0.85f + Mathf.Sin(_pulsePhase * 10f) * 0.15f;
            Vector3 leaderPos = leaderTf.position;

            // Leader class crest ring at feet
            if (_crestGo != null && _crestSr != null)
            {
                if (!_crestGo.activeSelf) _crestGo.SetActive(true);
                _crestGo.transform.position = new Vector3(leaderPos.x, leaderPos.y - 0.34f, 0f);
                _crestGo.transform.localScale = new Vector3(1.85f * pulse, 0.92f * pulse, 1f);
                _crestGo.transform.localRotation = Quaternion.Euler(0f, 0f, _pulsePhase * 45f);
                Color crestCol = _activeSynergyColor;
                crestCol.a = 0.72f * fade;
                _crestSr.color = crestCol;
            }

            // Synergy tether beams connecting leader to up to 2 active companions
            int tetherIdx = 0;
            if (_companionManager != null)
            {
                if (_companionManager.IsWarriorActive && _companionManager.WarriorView != null)
                    UpdateTether(tetherIdx++, leaderPos, _companionManager.WarriorView.transform.position, fade, pulse);
                if (tetherIdx < MaxTethers && _companionManager.IsRangerActive && _companionManager.RangerView != null)
                    UpdateTether(tetherIdx++, leaderPos, _companionManager.RangerView.transform.position, fade, pulse);
                if (tetherIdx < MaxTethers && _companionManager.IsWizardActive && _companionManager.WizardView != null)
                    UpdateTether(tetherIdx++, leaderPos, _companionManager.WizardView.transform.position, fade, pulse);
            }

            for (int i = tetherIdx; i < MaxTethers; i++)
            {
                if (_tetherGos[i] != null && _tetherGos[i].activeSelf) _tetherGos[i].SetActive(false);
            }
        }

        private void UpdateTether(int index, Vector3 from, Vector3 to, float fade, float pulse)
        {
            if (index >= MaxTethers || _tetherGos[index] == null) return;
            Vector3 diff = to - from;
            float dist = diff.magnitude;
            if (dist < 0.15f || dist > 16f)
            {
                if (_tetherGos[index].activeSelf) _tetherGos[index].SetActive(false);
                return;
            }

            if (!_tetherGos[index].activeSelf) _tetherGos[index].SetActive(true);
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            _tetherGos[index].transform.position = (from + to) * 0.5f;
            _tetherGos[index].transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _tetherGos[index].transform.localScale = new Vector3(dist, 0.08f * pulse, 1f);

            Color col = Color.Lerp(_activeSynergyColor, Color.white, 0.35f);
            col.a = 0.62f * fade * pulse;
            _tetherSrs[index].color = col;
        }

        private CompanionView FindActiveCompanionByClass(CharacterClassType classType)
        {
            if (_companionManager == null) return null;
            return classType switch
            {
                CharacterClassType.Warrior => _companionManager.IsWarriorActive ? _companionManager.WarriorView : null,
                CharacterClassType.Ranger => _companionManager.IsRangerActive ? _companionManager.RangerView : null,
                CharacterClassType.Wizard => _companionManager.IsWizardActive ? _companionManager.WizardView : null,
                _ => null
            };
        }

        private void HideAllVisuals()
        {
            if (_crestGo != null && _crestGo.activeSelf) _crestGo.SetActive(false);
            for (int i = 0; i < MaxTethers; i++)
                if (_tetherGos[i] != null && _tetherGos[i].activeSelf) _tetherGos[i].SetActive(false);
        }

        public static Color ResolveClassCrestColor(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => new Color(1.00f, 0.52f, 0.24f, 1f),
            CharacterClassType.Wizard => new Color(0.76f, 0.46f, 1.00f, 1f),
            _ => new Color(0.36f, 0.96f, 0.64f, 1f)
        };

        private static void EnsureSprites()
        {
            if (_tetherBarSprite != null) return;
            var barTex = new Texture2D(8, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var barPx = new Color[32];
            for (int y = 0; y < 4; y++)
            {
                float alpha = (y == 1 || y == 2) ? 1.0f : 0.42f;
                for (int x = 0; x < 8; x++) barPx[y * 8 + x] = new Color(1f, 1f, 1f, alpha);
            }
            barTex.SetPixels(barPx);
            barTex.Apply(false, true);
            _tetherBarSprite = Sprite.Create(barTex, new Rect(0, 0, 8, 4), new Vector2(0.5f, 0.5f), 8f);

            const int s = 24;
            var ringTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var ringPx = new Color[s * s];
            float c = 11.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (r >= 9.0f && r <= 11.0f) ringPx[y * s + x] = Color.white;
                    else if (r >= 6.8f && r <= 7.8f && (Mathf.Abs(x - c) < 1.5f || Mathf.Abs(y - c) < 1.5f))
                        ringPx[y * s + x] = new Color(1f, 1f, 1f, 0.85f);
                }
            }
            ringTex.SetPixels(ringPx);
            ringTex.Apply(false, true);
            _crestRingSprite = Sprite.Create(ringTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 24f);
        }
    }
}
