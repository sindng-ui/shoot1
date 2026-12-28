using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Unified non-singleton VFX renderer #2: Persistent Ground Zones &amp; Bombardments.
    /// Consolidates BlizzardManagerView, GlacialCataclysmManagerView, and ArrowRainManagerView.
    /// Syncs purely visual geometry from Pure C# Domain SkillFieldSimulation (0-GC), preserving
    /// SideScroll decal suppression, live SkillZoneLiveTuningEvent updates, and SkillVfxOpacityHelper.
    /// </summary>
    public sealed class PersistentZoneVfxView : MonoBehaviour
    {
        private const int MaxStormVisuals = SkillFieldSimulation.MaxStormZones;
        private const int MaxGiantSpikeVisuals = SkillFieldSimulation.MaxGiantSpikes;
        private const int MaxRainVisuals = SkillFieldSimulation.MaxArrowRainZones;
        private const int CosmeticSpikesPerZone = 6;
        private const float RainIndicatorDuration = 0.60f;

        private readonly StormZoneVisualSlot[] _stormSlots = new StormZoneVisualSlot[MaxStormVisuals];
        private readonly GiantSpikeVisualSlot[] _giantSpikeSlots = new GiantSpikeVisualSlot[MaxGiantSpikeVisuals];
        private readonly ArrowRainVisualSlot[] _rainSlots = new ArrowRainVisualSlot[MaxRainVisuals];

        private EventBus _eventBus;
        private SkillFieldSimulation _simulation;
        private GameSessionEntity _gameSession;
        private GlacialCataclysmShatterFxView _shatterFxView;

        private float _blizzardDecalOpacity = 0.35f;
        private float _cataclysmDecalOpacity = 0.35f;
        private int _activeStormVisualCount;
        private int _activeGiantSpikeVisualCount;
        private int _activeRainVisualCount;
        private bool _prewarmed;

        private bool IsSideScrollMode => _gameSession != null && _gameSession.IsSideScrollMode;

        public int ActiveStormVisualCount => _activeStormVisualCount;
        public int ActiveRainVisualCount => _activeRainVisualCount;
        public float BlizzardDecalOpacity => _blizzardDecalOpacity;
        public float CataclysmDecalOpacity => _cataclysmDecalOpacity;

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;

        public void Initialize(EventBus eventBus, SkillFieldSimulation simulation)
        {
            _eventBus = eventBus;
            _simulation = simulation;

            var cfg = Config.SkillConfigRepository.Instance?.GetConfig();
            if (cfg?.Blizzard != null) _blizzardDecalOpacity = Mathf.Clamp(cfg.Blizzard.DecalOpacity, 0.05f, 1.0f);
            if (cfg?.GlacialCataclysm != null) _cataclysmDecalOpacity = Mathf.Clamp(cfg.GlacialCataclysm.DecalOpacity, 0.05f, 1.0f);

            PrewarmPools();

            if (_shatterFxView == null)
            {
                var fxGo = new GameObject("CataclysmShatterFx");
                fxGo.transform.SetParent(transform, false);
                _shatterFxView = fxGo.AddComponent<GlacialCataclysmShatterFxView>();
                _shatterFxView.Initialize();
            }

            if (_eventBus != null)
            {
                _eventBus.Subscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
                _eventBus.Subscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
                _eventBus.Subscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
                _eventBus.Subscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
                _eventBus.Subscribe<CataclysmGiantSpikeImpactEvent>(OnGiantSpikeImpact);
                _eventBus.Subscribe<CataclysmShatterEvent>(OnCataclysmShatter);
                _eventBus.Subscribe<SkillZoneLiveTuningEvent>(OnZoneLiveTuning);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
            _eventBus.Unsubscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            _eventBus.Unsubscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
            _eventBus.Unsubscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
            _eventBus.Unsubscribe<CataclysmGiantSpikeImpactEvent>(OnGiantSpikeImpact);
            _eventBus.Unsubscribe<CataclysmShatterEvent>(OnCataclysmShatter);
            _eventBus.Unsubscribe<SkillZoneLiveTuningEvent>(OnZoneLiveTuning);
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxStormVisuals; i++)
            {
                if (_stormSlots[i]?.RootGo != null && _stormSlots[i].RootGo.activeSelf)
                {
                    _stormSlots[i].RootGo.SetActive(false);
                    _stormSlots[i].BoundFieldId = 0;
                }
            }
            _activeStormVisualCount = 0;

            for (int i = 0; i < MaxGiantSpikeVisuals; i++)
            {
                if (_giantSpikeSlots[i]?.RootGo != null && _giantSpikeSlots[i].RootGo.activeSelf)
                {
                    _giantSpikeSlots[i].RootGo.SetActive(false);
                }
            }
            _activeGiantSpikeVisualCount = 0;

            for (int i = 0; i < MaxRainVisuals; i++)
            {
                if (_rainSlots[i]?.RootGo != null && _rainSlots[i].RootGo.activeSelf)
                {
                    _rainSlots[i].RootGo.SetActive(false);
                    _rainSlots[i].BoundFieldId = 0;
                }
            }
            _activeRainVisualCount = 0;
        }

        private void PrewarmPools()
        {
            if (_prewarmed) return;
            _prewarmed = true;

            BlizzardSpriteHelper.ClearCache();
            var runeSprite = BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            var vortexSprite = BlizzardSpriteHelper.GetOrCreateVortexSprite();
            var icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();
            var arrowSprite = SpriteHelper.GetOrCreateBoneSprite();
            var circleSprite = SpriteHelper.GetOrCreateCircleSprite();

            for (int z = 0; z < MaxStormVisuals; z++)
            {
                var zoneGo = new GameObject($"StormZone_{z + 1}");
                zoneGo.transform.SetParent(transform, false);

                var runePivot = new GameObject("RuneCirclePivot");
                runePivot.transform.SetParent(zoneGo.transform, false);
                var runeGo = new GameObject("RuneCircle");
                runeGo.transform.SetParent(runePivot.transform, false);
                var runeSr = runeGo.AddComponent<SpriteRenderer>();
                runeSr.sprite = runeSprite;
                SortingLayerHelper.ApplyLayer(runeSr, SortingLayerHelper.GroundDecalId, 5);

                var vortexPivot = new GameObject("VortexPivot");
                vortexPivot.transform.SetParent(zoneGo.transform, false);
                var vortexGo = new GameObject("Vortex");
                vortexGo.transform.SetParent(vortexPivot.transform, false);
                var vortexSr = vortexGo.AddComponent<SpriteRenderer>();
                vortexSr.sprite = vortexSprite;
                SortingLayerHelper.ApplyLayer(vortexSr, SortingLayerHelper.VfxProjectilesId, 16);

                var slot = new StormZoneVisualSlot
                {
                    RootGo = zoneGo,
                    RootTransform = zoneGo.transform,
                    RuneCirclePivot = runePivot.transform,
                    RuneCircleTransform = runeGo.transform,
                    RuneCircleRenderer = runeSr,
                    VortexPivot = vortexPivot.transform,
                    VortexTransform = vortexGo.transform,
                    VortexRenderer = vortexSr
                };

                for (int i = 0; i < CosmeticSpikesPerZone; i++)
                {
                    var spikeGo = new GameObject($"IceSpike_{i + 1}");
                    spikeGo.transform.SetParent(zoneGo.transform, false);
                    var spikeSr = spikeGo.AddComponent<SpriteRenderer>();
                    spikeSr.sprite = icicleSprite;
                    SortingLayerHelper.ApplyLayer(spikeSr, SortingLayerHelper.VfxProjectilesId, 22);
                    spikeGo.SetActive(false);
                    slot.CosmeticSpikes.Add(new CosmeticFallingSpike { Transform = spikeGo.transform, Renderer = spikeSr });
                }

                zoneGo.SetActive(false);
                _stormSlots[z] = slot;
            }

            for (int g = 0; g < MaxGiantSpikeVisuals; g++)
            {
                var go = new GameObject($"GiantSpike_{g + 1}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 2.8f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = icicleSprite;
                sr.color = Color.white;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 23);
                go.SetActive(false);
                _giantSpikeSlots[g] = new GiantSpikeVisualSlot { RootGo = go, Transform = go.transform, Renderer = sr };
            }

            for (int r = 0; r < MaxRainVisuals; r++)
            {
                var zoneGo = new GameObject($"ArrowRainZone_{r + 1}");
                zoneGo.transform.SetParent(transform, false);

                var indicatorGo = new GameObject("ZoneIndicator");
                indicatorGo.transform.SetParent(zoneGo.transform, false);
                var indSr = indicatorGo.AddComponent<SpriteRenderer>();
                indSr.sprite = circleSprite;
                indSr.color = new Color(0.2f, 0.8f, 0.4f, 0.25f);
                SortingLayerHelper.ApplyLayer(indSr, SortingLayerHelper.GroundDecalId, 5);

                var slot = new ArrowRainVisualSlot
                {
                    RootGo = zoneGo,
                    ZoneIndicator = indicatorGo.transform,
                    IndicatorRenderer = indSr
                };

                for (int a = 0; a < ActiveArrowRainZoneField.MaxArrowsPerZone; a++)
                {
                    var arrowGo = new GameObject($"RainArrow_{a + 1}");
                    arrowGo.transform.SetParent(zoneGo.transform, false);
                    arrowGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                    var sr = arrowGo.AddComponent<SpriteRenderer>();
                    sr.sprite = arrowSprite;
                    sr.color = new Color(0.3f, 0.95f, 0.5f, 1f);
                    SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 16);
                    arrowGo.SetActive(false);
                    slot.ArrowTransforms[a] = arrowGo.transform;
                    slot.ArrowRenderers[a] = sr;
                }

                zoneGo.SetActive(false);
                _rainSlots[r] = slot;
            }
        }

        private void OnBlizzardExecuted(BlizzardExecutedEvent _) => TriggerShake(SkillVfxSpecCatalog.BlizzardSpec.LaunchShake);
        private void OnGlacialCataclysmExecuted(GlacialCataclysmExecutedEvent _) => TriggerShake(SkillVfxSpecCatalog.CataclysmSpec.LaunchShake);
        private void OnArrowRainExecuted(ArrowRainExecutedEvent _) => TriggerShake(SkillVfxSpecCatalog.ArrowRainShake);
        private void OnStellarRainExecuted(StellarRainExecutedEvent _) => TriggerShake(SkillVfxSpecCatalog.StellarRainShake);
        private void OnGiantSpikeImpact(CataclysmGiantSpikeImpactEvent _) => TriggerShake(SkillVfxSpecCatalog.GiantSpikeShake);

        private void OnCataclysmShatter(CataclysmShatterEvent evt)
        {
            TriggerShake(SkillVfxSpecCatalog.CataclysmShatterShake);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.055f, 0.08f);
            _shatterFxView?.PlayShatter(new Vector3(evt.Center.X, evt.Center.Y, 0f), evt.Radius);
        }

        private void OnZoneLiveTuning(SkillZoneLiveTuningEvent evt)
        {
            if (!evt.HasDecalOpacity) return;
            float clamped = Mathf.Clamp(evt.DecalOpacity, 0.05f, 1.0f);
            if (evt.IsCataclysm) _cataclysmDecalOpacity = clamped;
            else _blizzardDecalOpacity = clamped;
        }

        private static void TriggerShake(SkillShakeSpec spec)
        {
            CameraFollowView.Instance?.TriggerShake(spec.Key, spec.Duration, spec.Intensity, spec.IsHeavy);
        }

        private void Update() => TickVisuals(Time.deltaTime);

        public void TickVisuals(float dt)
        {
            if (dt < 0f || _simulation == null) return;
            bool sideScroll = IsSideScrollMode;
            SyncStormZones(dt, sideScroll);
            SyncGiantSpikes();
            SyncArrowRainZones();
        }

        private void SyncStormZones(float dt, bool sideScroll)
        {
            int count = Mathf.Min(_simulation.ActiveStormZoneCount, MaxStormVisuals);

            for (int i = 0; i < count; i++)
            {
                var field = _simulation.GetActiveStormZone(i);
                var slot = _stormSlots[i];
                var spec = field.IsCataclysm ? SkillVfxSpecCatalog.CataclysmSpec : SkillVfxSpecCatalog.BlizzardSpec;
                Vector3 center = new Vector3(field.Center.X, field.Center.Y, 0f);

                if (slot.BoundFieldId != field.Id)
                {
                    slot.BoundFieldId = field.Id;
                    slot.BoundIsCataclysm = field.IsCataclysm;
                    slot.RuneCircleTransform.localRotation = Quaternion.identity;
                    slot.VortexTransform.localRotation = Quaternion.identity;
                    slot.RuneCircleRenderer.color = spec.RuneColor;
                    slot.VortexRenderer.color = spec.VortexColor;

                    for (int s = 0; s < slot.CosmeticSpikes.Count; s++)
                    {
                        slot.CosmeticSpikes[s].Renderer.color = spec.SpikeColor;
                        ResetCosmeticSpike(center, field.Radius, field.IsCataclysm, slot.CosmeticSpikes[s]);
                    }
                }

                if (!slot.RootGo.activeSelf) slot.RootGo.SetActive(true);
                slot.RootTransform.position = center;

                if (slot.RuneCirclePivot.gameObject.activeSelf == sideScroll)
                    slot.RuneCirclePivot.gameObject.SetActive(!sideScroll);

                float pulse = 1f + spec.PulseAmp * Mathf.Sin(field.Elapsed * spec.PulseFreq);
                if (!sideScroll)
                {
                    slot.RuneCircleTransform.Rotate(0f, 0f, spec.RuneRotateSpeed * dt);
                    float d = field.Radius * 2.0f * pulse;
                    slot.RuneCirclePivot.localScale = new Vector3(d, d * 0.64f, 1f);
                }

                bool hideVortex = sideScroll || !field.EnableVortex;
                if (slot.VortexPivot.gameObject.activeSelf == hideVortex)
                    slot.VortexPivot.gameObject.SetActive(!hideVortex);

                if (!hideVortex)
                {
                    slot.VortexTransform.Rotate(0f, 0f, spec.VortexRotateSpeed * dt);
                    float vd = field.Radius * spec.VortexScaleMul * pulse;
                    slot.VortexPivot.localScale = new Vector3(vd, vd * 0.64f, 1f);
                }

                float remaining = field.Duration - field.Elapsed;
                float alphaMul = Mathf.Clamp01(field.Elapsed / 0.25f) *
                    (remaining < spec.FadeOutWindow ? Mathf.Clamp01(remaining / spec.FadeOutWindow) : 1.0f);

                if (!sideScroll)
                {
                    float decalOp = field.IsCataclysm ? _cataclysmDecalOpacity : _blizzardDecalOpacity;
                    Color rc = slot.RuneCircleRenderer.color;
                    rc.a = SkillVfxOpacityHelper.Apply(decalOp * alphaMul);
                    slot.RuneCircleRenderer.color = rc;
                }
                if (!hideVortex)
                {
                    Color vc = slot.VortexRenderer.color;
                    vc.a = SkillVfxOpacityHelper.Apply(spec.VortexMaxAlpha * alphaMul);
                    slot.VortexRenderer.color = vc;
                }

                for (int s = 0; s < slot.CosmeticSpikes.Count; s++)
                {
                    var spike = slot.CosmeticSpikes[s];
                    if (!spike.IsActive) continue;
                    spike.Progress += spike.Speed * dt;
                    if (spike.Progress >= 1.0f)
                    {
                        if (remaining > 0.45f) ResetCosmeticSpike(center, field.Radius, field.IsCataclysm, spike);
                        else { spike.IsActive = false; spike.Transform.gameObject.SetActive(false); }
                    }
                    else
                    {
                        spike.Transform.position = Vector3.Lerp(spike.StartPos, spike.TargetPos, spike.Progress);
                    }
                }
            }

            for (int i = count; i < _activeStormVisualCount; i++)
            {
                _stormSlots[i].RootGo.SetActive(false);
                _stormSlots[i].BoundFieldId = 0;
            }
            _activeStormVisualCount = count;
        }

        private static void ResetCosmeticSpike(Vector3 center, float radius, bool isCataclysm, CosmeticFallingSpike spike)
        {
            Vector2 c = Random.insideUnitCircle;
            float rx = isCataclysm ? 0.85f : 0.78f;
            float ry = isCataclysm ? 0.55f : 0.50f;
            Vector3 target = center + new Vector3(c.x * radius * rx, c.y * radius * ry, 0f);
            spike.TargetPos = target;
            spike.StartPos = target + new Vector3(Random.Range(-0.2f, 0.2f), isCataclysm ? Random.Range(4.5f, 6.5f) : Random.Range(3.5f, 5.5f), 0f);
            spike.Transform.position = spike.StartPos;
            spike.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-4f, 4f));
            spike.Transform.localScale = Vector3.one * (isCataclysm ? Random.Range(1.1f, 1.4f) : Random.Range(0.85f, 1.15f));
            spike.Progress = Random.Range(0f, 0.35f);
            spike.Speed = isCataclysm ? Random.Range(3.2f, 4.8f) : Random.Range(2.8f, 4.2f);
            spike.IsActive = true;
            spike.Transform.gameObject.SetActive(true);
        }

        private void SyncGiantSpikes()
        {
            int count = Mathf.Min(_simulation.ActiveGiantSpikeCount, MaxGiantSpikeVisuals);
            for (int i = 0; i < count; i++)
            {
                var field = _simulation.GetActiveGiantSpike(i);
                var slot = _giantSpikeSlots[i];
                if (!slot.RootGo.activeSelf) slot.RootGo.SetActive(true);
                slot.Transform.position = new Vector3(field.Position.X, field.Position.Y, 0f);
            }
            for (int i = count; i < _activeGiantSpikeVisualCount; i++)
            {
                _giantSpikeSlots[i].RootGo.SetActive(false);
            }
            _activeGiantSpikeVisualCount = count;
        }

        private void SyncArrowRainZones()
        {
            int count = Mathf.Min(_simulation.ActiveArrowRainCount, MaxRainVisuals);
            for (int z = 0; z < count; z++)
            {
                var field = _simulation.GetActiveArrowRain(z);
                var slot = _rainSlots[z];
                Vector3 center = new Vector3(field.Center.X, field.Center.Y, 0f);

                if (slot.BoundFieldId != field.Id)
                {
                    slot.BoundFieldId = field.Id;
                    slot.ZoneIndicator.position = center;
                    slot.ZoneIndicator.localScale = Vector3.one * (field.Radius * 2f);
                    for (int a = field.ActiveArrowLimit; a < ActiveArrowRainZoneField.MaxArrowsPerZone; a++)
                    {
                        if (slot.ArrowTransforms[a].gameObject.activeSelf) slot.ArrowTransforms[a].gameObject.SetActive(false);
                    }
                }

                if (!slot.RootGo.activeSelf) slot.RootGo.SetActive(true);

                bool showInd = field.Elapsed < RainIndicatorDuration;
                if (slot.ZoneIndicator.gameObject.activeSelf != showInd) slot.ZoneIndicator.gameObject.SetActive(showInd);
                if (showInd)
                {
                    float alpha = SkillVfxOpacityHelper.Apply(Mathf.Lerp(0.25f, 0f, field.Elapsed / RainIndicatorDuration));
                    slot.IndicatorRenderer.color = new Color(0.2f, 0.8f, 0.4f, alpha);
                }

                for (int a = 0; a < field.ActiveArrowLimit; a++)
                {
                    ref readonly var arrow = ref field.Arrows[a];
                    var tf = slot.ArrowTransforms[a];
                    bool visible = arrow.IsActive && arrow.FallProgress >= 0f;
                    if (tf.gameObject.activeSelf != visible) tf.gameObject.SetActive(visible);
                    if (!visible) continue;

                    tf.position = new Vector3(arrow.Position.X, arrow.Position.Y, 0f);
                    Vector2 dir = new Vector2(arrow.TargetPos.X - arrow.StartPos.X, arrow.TargetPos.Y - arrow.StartPos.Y);
                    tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

                    float aAlpha = arrow.HasLanded
                        ? SkillVfxOpacityHelper.Apply(Mathf.Clamp01(arrow.LandTimer / 0.35f))
                        : SkillVfxOpacityHelper.Apply(1.0f);
                    slot.ArrowRenderers[a].color = new Color(0.3f, 0.95f, 0.5f, aAlpha);
                }
            }

            for (int z = count; z < _activeRainVisualCount; z++)
            {
                _rainSlots[z].RootGo.SetActive(false);
                _rainSlots[z].BoundFieldId = 0;
            }
            _activeRainVisualCount = count;
        }
    }
}
