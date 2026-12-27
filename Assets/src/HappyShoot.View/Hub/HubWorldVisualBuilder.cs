using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Hub;
using HappyShoot.View.SideScroll;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Assembles Concept C (World-Tree Sky Sanctuary) under a single root GameObject:
    /// Deep cosmic parallax void shader quad, floating forest island, 2 satellite islets, 2 starlight bridges,
    /// glowing spirit trees, animated campfire, north dimensional portal with 4 orbiting Act orbs,
    /// ambient fireflies/stardust, and all HubInteractableView instances from HubFacilityRegistry.
    /// Strictly Zero-Blur and 0-GC in Update/LateUpdate.
    /// </summary>
    public sealed class HubWorldVisualBuilder : MonoBehaviour
    {
        private sealed class FloatingAmbientParticle
        {
            public Transform Transform;
            public SpriteRenderer Sr;
            public Vector2 BasePos;
            public Vector2 DriftAmp;
            public float Speed;
            public float Phase;
            public float BaseAlpha;
        }

        private Camera _mainCam;
        private Transform _cosmicQuadTransform;
        private Material _cosmicMat;
        private static readonly int CamParallaxId = Shader.PropertyToID("_CamParallax");

        private SpriteRenderer _campfireFlameSr;
        private SpriteRenderer _campfireGlowSr;
        private Transform _portalCoreTf;
        private Transform _portalGlowTf;
        private SpriteRenderer _portalCoreSr;
        private SpriteRenderer _portalGlowSr;
        private Color _portalGlowTint = new Color(1.0f, 0.56f, 0.22f, 0.48f);
        private readonly Transform[] _actOrbs = new Transform[4];
        private readonly SpriteRenderer[] _actOrbRenderers = new SpriteRenderer[4];
        private readonly Transform[] _driftingRocks = new Transform[5];
        private readonly Vector3[] _driftingRockBases = new Vector3[5];
        private readonly Transform[] _spiritTrees = new Transform[7];
        private readonly FloatingAmbientParticle[] _ambientParticles = new FloatingAmbientParticle[24];
        private readonly Dictionary<string, HubInteractableView> _interactables = new Dictionary<string, HubInteractableView>(12);

        private float _clock;
        private int _lastFlameFrame = -1;

        public IReadOnlyDictionary<string, HubInteractableView> Interactables => _interactables;
        public Vector3 PortalVortexWorldPos { get; private set; } = new Vector3(0f, 4.70f, 0f);
        public Color CurrentPortalGlowColor => _portalGlowSr != null ? _portalGlowSr.color : Color.clear;

        public void BuildWorld(Camera mainCam, HubFacilityRegistry registry)
        {
            _mainCam = mainCam != null ? mainCam : Camera.main;

            BuildCosmicVoidBackdrop();
            BuildTerrainIslandsAndBridges();
            BuildDriftingOuterRocks();
            BuildSpiritTrees();
            BuildCampfireFx();
            BuildNorthBattlePortal();
            BuildAmbientFirefliesAndStardust();
            BuildFacilitiesFromRegistry(registry);
        }

        public void RefreshPortalActOrbs(bool act2Unlocked, bool act3Unlocked, bool act4Unlocked)
        {
            bool[] states = { true, act2Unlocked, act3Unlocked, act4Unlocked };
            Color[] activeColors =
            {
                new Color(1.0f, 0.56f, 0.22f, 0.95f),
                new Color(0.28f, 0.94f, 0.86f, 0.95f),
                new Color(1.0f, 0.34f, 0.16f, 0.95f),
                new Color(0.76f, 0.38f, 1.0f, 0.95f)
            };

            for (int i = 0; i < 4; i++)
            {
                if (_actOrbRenderers[i] == null) continue;
                _actOrbRenderers[i].color = states[i]
                    ? activeColors[i]
                    : new Color(0.32f, 0.34f, 0.44f, 0.45f);
            }
        }

        public void SetPortalDestinationTheme(UI.MainMenuLaunchTarget target)
        {
            Color accent = HubExpeditionPreferences.GetDestinationAccentColor(target);
            _portalGlowTint = new Color(accent.r, accent.g, accent.b, 0.48f);
            if (_portalGlowSr != null) _portalGlowSr.color = _portalGlowTint;
            if (_portalCoreSr != null) _portalCoreSr.color = Color.Lerp(Color.white, accent, 0.42f);
        }

        public void RefreshConstellationAltarVisual(bool unlocked)
        {
            if (_interactables.TryGetValue("constellation_altar", out var altarView))
            {
                altarView.SetMainSprite(HubFacilitySpriteFactory.GetConstellationAltarSprite(unlocked));
                altarView.SetLockedState(!unlocked);
            }
        }

        private void BuildCosmicVoidBackdrop()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "HubCosmicVoidBackdrop";
            quad.transform.SetParent(transform, false);
            var col = quad.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            var mr = quad.GetComponent<MeshRenderer>();
            var shader = Shader.Find("HappyShoot/HubCosmicVoid");
            if (shader != null)
            {
                _cosmicMat = new Material(shader);
                mr.sharedMaterial = _cosmicMat;
            }
            SortingLayerHelper.ApplyLayer(mr, SortingLayerHelper.BackgroundId, -100);
            _cosmicQuadTransform = quad.transform;
            _cosmicQuadTransform.localScale = new Vector3(44f, 26f, 1f);
        }

        private void BuildTerrainIslandsAndBridges()
        {
            // Prefer unified Concept C high-art transparent floating island + arched bridges composite sprite
            var compositeTerrain = HubTerrainSpriteFactory.GetSanctuaryTerrainCompositeSprite();
            if (compositeTerrain != null)
            {
                // Aligned so central circular cobblestone plaza lands at exact world (0, 0)
                CreateTerrainSprite("WorldTreeSanctuaryTerrain", compositeTerrain,
                    new Vector3(5.05f, -1.61f, 0f), Vector3.one, 0);
                return;
            }

            // Procedural fallback if custom PNG is ever absent
            CreateTerrainSprite("MainFloatingIsland", HubTerrainSpriteFactory.GetMainIslandSprite(),
                new Vector3(0f, 0.3f, 0f), Vector3.one, 0);
            CreateTerrainSprite("NortheastConstellationIslet", HubTerrainSpriteFactory.GetSatelliteIsletSprite(true),
                new Vector3(14.58f, 4.0f, 0f), Vector3.one * 0.96f, 1);
            CreateTerrainSprite("SoutheastTrainingIslet", HubTerrainSpriteFactory.GetSatelliteIsletSprite(false),
                new Vector3(14.05f, -4.6f, 0f), new Vector3(1.16f, 1.12f, 1f), 1);

            var neBridge = CreateTerrainSprite("StarlightBridge_NE", HubTerrainSpriteFactory.GetStarlightBridgeSprite(),
                new Vector3(9.4f, 2.45f, 0f), new Vector3(1.06f, 0.96f, 1f), 4);
            neBridge.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);

            var seBridge = CreateTerrainSprite("StarlightBridge_SE", HubTerrainSpriteFactory.GetStarlightBridgeSprite(),
                new Vector3(9.0f, -3.20f, 0f), new Vector3(1.04f, 0.96f, 1f), 4);
            seBridge.transform.localRotation = Quaternion.Euler(0f, 0f, -19f);
        }

        private void BuildDriftingOuterRocks()
        {
            Vector3[] positions =
            {
                new Vector3(-9.6f, 4.4f, 0f),
                new Vector3(-10.2f, -3.2f, 0f),
                new Vector3(-6.2f, -6.5f, 0f),
                new Vector3(9.8f, 6.6f, 0f),
                new Vector3(18.6f, 0.2f, 0f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var go = CreateTerrainSprite($"DriftingCosmicRock_{i}", HubTerrainSpriteFactory.GetDriftingRockSprite(i),
                    positions[i], Vector3.one * (0.85f + (i % 2) * 0.28f), -10);
                _driftingRocks[i] = go.transform;
                _driftingRockBases[i] = positions[i];
            }
        }

        private void BuildSpiritTrees()
        {
            Vector3[] treePositions =
            {
                new Vector3(-5.1f, 3.05f, 0f),
                new Vector3(4.6f, 3.10f, 0f),
                new Vector3(-7.0f, -0.75f, 0f),
                new Vector3(4.4f, -3.45f, 0f),
                new Vector3(16.9f, 4.70f, 0f),
                new Vector3(16.8f, -3.35f, 0f),
                new Vector3(-2.8f, -4.15f, 0f)
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                var go = new GameObject($"SpiritTree_{i}");
                go.transform.SetParent(transform, false);
                go.transform.position = treePositions[i];
                go.transform.localScale = Vector3.one * (0.86f + (i % 3) * 0.06f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = HubTerrainSpriteFactory.GetSpiritTreeSprite(i);
                SortingLayerHelper.ApplyActorYSort(sr, treePositions[i].y, subOffset: 0);
                _spiritTrees[i] = go.transform;
            }
        }

        private void BuildCampfireFx()
        {
            var glowGo = new GameObject("CampfireWarmGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.position = new Vector3(0f, 0.10f, 0f);
            glowGo.transform.localScale = new Vector3(3.4f, 2.3f, 1f);
            _campfireGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _campfireGlowSr.sprite = HubTerrainSpriteFactory.GetSoftGlowSprite();
            _campfireGlowSr.color = new Color(1.0f, 0.62f, 0.20f, 0.28f);
            SortingLayerHelper.ApplyLayer(_campfireGlowSr, SortingLayerHelper.GroundDecalId, 8);

            // Only spawn procedural 3-frame flame if high-art hub_campfire.png is missing
            if (HubCustomArtLoader.Campfire == null)
            {
                var flameGo = new GameObject("CampfireAnimatedFlame");
                flameGo.transform.SetParent(transform, false);
                flameGo.transform.position = new Vector3(0f, 0.12f, 0f);
                flameGo.transform.localScale = Vector3.one * 0.92f;
                _campfireFlameSr = flameGo.AddComponent<SpriteRenderer>();
                _campfireFlameSr.sprite = HubFacilitySpriteFactory.GetCampfireFlameSprite(0);
                SortingLayerHelper.ApplyActorYSort(_campfireFlameSr, 0.0f, subOffset: 4);
            }
        }

        private void BuildNorthBattlePortal()
        {
            var root = new GameObject("HubBattlePortalVisual");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(0f, 3.85f, 0f);
            PortalVortexWorldPos = new Vector3(0f, 4.70f, 0f);

            var glowGo = new GameObject("PortalAuraGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            glowGo.transform.localScale = new Vector3(2.8f, 3.0f, 1f);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = HubTerrainSpriteFactory.GetSoftGlowSprite();
            glowSr.color = _portalGlowTint;
            SortingLayerHelper.ApplyLayer(glowSr, SortingLayerHelper.ActorsId, SortingLayerHelper.ComputeYSortOrder(3.85f, -3));
            _portalGlowTf = glowGo.transform;
            _portalGlowSr = glowSr;

            var coreGo = new GameObject("PortalCore");
            coreGo.transform.SetParent(root.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            coreGo.transform.localScale = new Vector3(1.18f, 1.28f, 1f);
            var coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = DimensionPortalView.GetPortalCoreSprite();
            SortingLayerHelper.ApplyLayer(coreSr, SortingLayerHelper.ActorsId, SortingLayerHelper.ComputeYSortOrder(3.85f, -1));
            _portalCoreTf = coreGo.transform;
            _portalCoreSr = coreSr;

            var frameGo = new GameObject("PortalFrame");
            frameGo.transform.SetParent(root.transform, false);
            frameGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            frameGo.transform.localScale = new Vector3(1.18f, 1.28f, 1f);
            var frameSr = frameGo.AddComponent<SpriteRenderer>();
            frameSr.sprite = DimensionPortalView.GetPortalFrameSprite();
            SortingLayerHelper.ApplyLayer(frameSr, SortingLayerHelper.ActorsId, SortingLayerHelper.ComputeYSortOrder(3.85f, 1));

            // 4 miniature orbiting Act orbs around the dimensional portal
            var orbSprite = HubTerrainSpriteFactory.GetSoftGlowSprite();
            for (int i = 0; i < 4; i++)
            {
                var orbGo = new GameObject($"PortalActOrb_{i + 1}");
                orbGo.transform.SetParent(root.transform, false);
                orbGo.transform.localScale = Vector3.one * 0.44f;
                var orbSr = orbGo.AddComponent<SpriteRenderer>();
                orbSr.sprite = orbSprite;
                SortingLayerHelper.ApplyLayer(orbSr, SortingLayerHelper.VfxProjectilesId, 20 + i);
                _actOrbs[i] = orbGo.transform;
                _actOrbRenderers[i] = orbSr;
            }
            RefreshPortalActOrbs(false, false, false);
        }

        private void BuildAmbientFirefliesAndStardust()
        {
            var glowSprite = HubTerrainSpriteFactory.GetSoftGlowSprite();
            for (int i = 0; i < _ambientParticles.Length; i++)
            {
                bool isFirefly = i < 14;
                var go = new GameObject(isFirefly ? $"HubFirefly_{i}" : $"HubStardust_{i}");
                go.transform.SetParent(transform, false);

                float angle = (i / (float)_ambientParticles.Length) * Mathf.PI * 2f;
                float r = isFirefly ? (2.2f + (i % 5) * 1.15f) : (9.5f + (i % 4) * 2.2f);
                Vector2 basePos = new Vector2(Mathf.Cos(angle) * r * 1.25f, Mathf.Sin(angle) * r * 0.85f);
                go.transform.position = new Vector3(basePos.x, basePos.y, 0f);
                go.transform.localScale = Vector3.one * (isFirefly ? 0.22f : 0.28f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite;
                sr.color = isFirefly
                    ? new Color(1.0f, 0.90f, 0.44f, 0.65f)
                    : new Color(0.56f, 0.82f, 1.0f, 0.50f);
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 10);

                _ambientParticles[i] = new FloatingAmbientParticle
                {
                    Transform = go.transform,
                    Sr = sr,
                    BasePos = basePos,
                    DriftAmp = new Vector2(0.45f + (i % 3) * 0.2f, 0.35f + (i % 4) * 0.15f),
                    Speed = 0.65f + (i % 5) * 0.18f,
                    Phase = i * 1.37f,
                    BaseAlpha = isFirefly ? 0.68f : 0.46f
                };
            }
        }

        private void BuildFacilitiesFromRegistry(HubFacilityRegistry registry)
        {
            if (registry == null) return;
            var list = registry.Facilities;
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                var go = new GameObject($"Facility_{def.Id}");
                go.transform.SetParent(transform, false);
                var view = go.AddComponent<HubInteractableView>();

                Sprite sprite = ResolveFacilitySprite(def.Type);
                // Place sleek pill labels neatly below building footprints so roofs & portal arches stay 100% unobstructed!
                float labelY = def.Type switch
                {
                    HubFacilityType.BattlePortal => -0.52f,
                    HubFacilityType.Campfire => -0.68f,
                    HubFacilityType.ExpansionSlot => -0.68f,
                    _ => -0.58f
                };
                Vector3 scale = def.Type == HubFacilityType.TrainingYard ? Vector3.one * 0.90f : Vector3.one;
                view.Initialize(def, sprite, Vector3.zero, scale, labelY);
                _interactables[def.Id] = view;
            }
        }

        private static Sprite ResolveFacilitySprite(HubFacilityType type)
        {
            switch (type)
            {
                case HubFacilityType.Campfire: return HubFacilitySpriteFactory.GetCampfireBaseSprite();
                case HubFacilityType.BattlePortal: return null; // Rendered by dedicated animated portal rig
                case HubFacilityType.MagicForge: return HubFacilitySpriteFactory.GetMagicForgeSprite();
                case HubFacilityType.ExpeditionShop: return HubFacilitySpriteFactory.GetExpeditionWagonSprite();
                case HubFacilityType.ConstellationAltar: return HubFacilitySpriteFactory.GetConstellationAltarSprite(false);
                case HubFacilityType.TrophyBoard: return HubFacilitySpriteFactory.GetTrophyBoardSprite();
                case HubFacilityType.TrainingYard: return HubFacilitySpriteFactory.GetTrainingTargetSprite();
                case HubFacilityType.ExpansionSlot: return HubFacilitySpriteFactory.GetExpansionPedestalSprite();
                default: return HubFacilitySpriteFactory.GetExpansionPedestalSprite();
            }
        }

        private GameObject CreateTerrainSprite(string goName, Sprite sprite, Vector3 pos, Vector3 scale, int order)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.BackgroundId, order);
            return go;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _clock += dt;

            // Keep cosmic void quad centered on camera & feed parallax offset
            if (_mainCam == null) _mainCam = Camera.main;
            if (_cosmicQuadTransform != null && _mainCam != null)
            {
                Vector3 camPos = _mainCam.transform.position;
                _cosmicQuadTransform.position = new Vector3(camPos.x, camPos.y, 8f);
                float orthoH = _mainCam.orthographicSize * 2.3f;
                float orthoW = orthoH * Mathf.Max(1.33f, _mainCam.aspect) + 4f;
                _cosmicQuadTransform.localScale = new Vector3(orthoW, orthoH + 2f, 1f);
                if (_cosmicMat != null)
                {
                    _cosmicMat.SetVector(CamParallaxId, new Vector4(camPos.x, camPos.y, 0f, 0f));
                }
            }

            // Campfire 3-frame animation & warm light flicker
            if (_campfireFlameSr != null)
            {
                int frame = Mathf.FloorToInt(_clock * 8.5f) % 3;
                if (frame != _lastFlameFrame)
                {
                    _lastFlameFrame = frame;
                    _campfireFlameSr.sprite = HubFacilitySpriteFactory.GetCampfireFlameSprite(frame);
                }
            }
            if (_campfireGlowSr != null)
            {
                float flicker = 0.27f + Mathf.Sin(_clock * 9.3f) * 0.035f + Mathf.Cos(_clock * 14.1f) * 0.02f;
                _campfireGlowSr.color = new Color(1.0f, 0.62f, 0.20f, flicker);
            }

            // North Portal swirl & 4 orbiting Act orbs
            if (_portalCoreTf != null)
            {
                _portalCoreTf.localRotation = Quaternion.Euler(0f, 0f, _clock * 38f);
            }
            if (_portalGlowTf != null)
            {
                float s = 2.75f + Mathf.Sin(_clock * 2.6f) * 0.18f;
                _portalGlowTf.localScale = new Vector3(s, s * 1.06f, 1f);
            }
            for (int i = 0; i < 4; i++)
            {
                if (_actOrbs[i] == null) continue;
                float a = _clock * 0.85f + i * (Mathf.PI * 0.5f);
                _actOrbs[i].localPosition = new Vector3(Mathf.Cos(a) * 1.95f, 0.92f + Mathf.Sin(a) * 1.12f, 0f);
            }

            // Gentle bobbing on outer drifting rocks & subtle tree sway
            for (int i = 0; i < _driftingRocks.Length; i++)
            {
                if (_driftingRocks[i] == null) continue;
                Vector3 b = _driftingRockBases[i];
                _driftingRocks[i].position = new Vector3(b.x, b.y + Mathf.Sin(_clock * 0.9f + i * 1.4f) * 0.22f, 0f);
            }
            for (int i = 0; i < _spiritTrees.Length; i++)
            {
                if (_spiritTrees[i] == null) continue;
                _spiritTrees[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_clock * 1.4f + i * 0.9f) * 1.6f);
            }

            // Ambient fireflies & stardust motes
            for (int i = 0; i < _ambientParticles.Length; i++)
            {
                var p = _ambientParticles[i];
                if (p?.Transform == null) continue;
                float t = _clock * p.Speed + p.Phase;
                p.Transform.position = new Vector3(
                    p.BasePos.x + Mathf.Sin(t) * p.DriftAmp.x,
                    p.BasePos.y + Mathf.Cos(t * 0.85f) * p.DriftAmp.y,
                    0f);
                Color c = p.Sr.color;
                c.a = p.BaseAlpha * (0.45f + 0.55f * Mathf.Sin(t * 1.9f));
                p.Sr.color = c;
            }
        }

        private void OnDestroy()
        {
            if (_cosmicMat != null)
            {
                if (Application.isPlaying) Destroy(_cosmicMat);
                else DestroyImmediate(_cosmicMat);
            }
        }
    }
}
