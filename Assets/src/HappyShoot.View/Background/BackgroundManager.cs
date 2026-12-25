using UnityEngine;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Infinite biome background orchestrator managing:
    /// 1) 3x3 seamless Act 1-4 ground tile grid (72m x 72m wrap)
    /// 2) 48-slot 0-GC deterministic biome scenery prop pool
    /// 3) 1-DrawCall Zero-Blur URP atmospheric lighting overlay
    /// 4) Biome-aware wind-reactive ambient particles
    /// Strictly 0-GC in LateUpdate and hides all children cleanly for Hub Sanctuary.
    /// </summary>
    public class BackgroundManager : MonoBehaviour
    {
        private const int GridDimension = 3; // 3x3 Grid (9 tiles total)
        private const float TileSize = BackgroundTileView.TileSize; // 24.0m
        private const float GridSpan = GridDimension * TileSize; // 72.0m
        private const float HalfGridSpan = GridSpan * 0.5f; // 36.0m

        private Camera _mainCamera;
        private Transform _cameraTransform;
        private readonly BackgroundTileView[] _tiles = new BackgroundTileView[GridDimension * GridDimension];
        private BiomePropSystemView _propSystemView;
        private BiomeAtmosphereOverlayView _atmosphereView;
        private BackgroundAmbientDustView _ambientDustView;
        private Vector2 _autoScrollVelocity;
        private bool _settingsSubscribed;

        public static BackgroundManager Instance { get; private set; }
        public GameAct CurrentAct { get; private set; } = GameAct.Act1;
        public BiomePropSystemView PropSystemView => _propSystemView;
        public BiomeAtmosphereOverlayView AtmosphereOverlayView => _atmosphereView;

        public void SetAutoScrollVelocity(Vector2 worldUnitsPerSec)
        {
            _autoScrollVelocity = worldUnitsPerSec;
            _propSystemView?.SetAutoScrollVelocity(worldUnitsPerSec);
            _atmosphereView?.SetScrollVelocity(worldUnitsPerSec);
            _ambientDustView?.SetScrollVelocity(worldUnitsPerSec * 1.35f);
        }

        public void ApplyWindImpulse(Vector2 origin, Vector2 dir, float radius, float force)
        {
            _ambientDustView?.ApplyWindImpulse(origin, dir, radius, force);
        }

        public void SetTilesVisible(bool visible)
        {
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_tiles[i] != null && _tiles[i].gameObject.activeSelf != visible)
                {
                    _tiles[i].gameObject.SetActive(visible);
                }
            }
            if (_propSystemView != null && _propSystemView.gameObject.activeSelf != visible)
            {
                _propSystemView.gameObject.SetActive(visible);
            }
            if (_atmosphereView != null && _atmosphereView.gameObject.activeSelf != visible)
            {
                _atmosphereView.gameObject.SetActive(visible);
            }
            if (_ambientDustView != null && _ambientDustView.gameObject.activeSelf != visible)
            {
                _ambientDustView.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// Zero-GC biome theme switch across Acts 1-4: swaps dedicated seamless tiles,
        /// environment props, atmospheric shader mode, ambient particles, and camera backdrop.
        /// </summary>
        public void SetBiomeTheme(GameAct act)
        {
            CurrentAct = act;
            var profile = BiomeThemeCatalog.GetProfile(act);
            bool hasCustomTile = BiomeArtLoader.HasCustomGroundTile(act);
            RgbaColor tintSrc = hasCustomTile ? profile.TileBaseTint : profile.LegacyFallbackTint;
            Color tileTint = new Color(tintSrc.R, tintSrc.G, tintSrc.B, tintSrc.A);

            for (int i = 0; i < _tiles.Length; i++)
            {
                var tile = _tiles[i];
                if (tile == null) continue;
                Vector3 pos = tile.GetWorldPosition();
                ApplyTileBiomeVisual(tile, pos.x, pos.y, act, tileTint);
            }

            if (_mainCamera != null)
            {
                _mainCamera.backgroundColor = new Color(
                    profile.CameraBackground.R,
                    profile.CameraBackground.G,
                    profile.CameraBackground.B,
                    profile.CameraBackground.A);
            }

            _propSystemView?.SetBiome(act, isBastionCoreSafeZone: act == GameAct.Act2);
            _atmosphereView?.SetBiome(act);
            _ambientDustView?.SetBiomeTheme(act);
            Audio.BiomeAmbiencePlayer.Instance?.SetBiome(act);
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (_settingsSubscribed)
            {
                GameSettings.OnSettingsChanged -= OnSettingsChanged;
                _settingsSubscribed = false;
            }
            if (Instance == this) Instance = null;
        }

        public void Initialize(Camera cam = null)
        {
            _mainCamera = cam != null ? cam : Camera.main;
            if (_mainCamera != null)
            {
                _cameraTransform = _mainCamera.transform;
            }

            Vector3 startPos = _cameraTransform != null ? _cameraTransform.position : Vector3.zero;

            // 1. Spawn 3x3 Infinite Ground Tile Grid
            int tileIndex = 0;
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    var tileGo = new GameObject($"BgTile_{x + 1}_{y + 1}");
                    tileGo.transform.SetParent(transform);

                    var tileView = tileGo.AddComponent<BackgroundTileView>();
                    float worldX = SnapToTileGrid(startPos.x) + (x * TileSize);
                    float worldY = SnapToTileGrid(startPos.y) + (y * TileSize);

                    tileView.SetWorldPosition(new Vector2(worldX, worldY));
                    int variation = CalculateVariation(worldX, worldY);
                    tileView.Initialize(x, y, variation);

                    _tiles[tileIndex++] = tileView;
                }
            }

            // 2. Spawn 48-slot 0-GC Infinite Biome Scenery Prop Pool
            var propGo = new GameObject("BiomePropSystem");
            propGo.transform.SetParent(transform, false);
            _propSystemView = propGo.AddComponent<BiomePropSystemView>();
            _propSystemView.Initialize(_cameraTransform);

            // 3. Spawn 1-DrawCall Zero-Blur Atmosphere Floor Overlay
            var atmoGo = new GameObject("BiomeAtmosphereOverlay");
            atmoGo.transform.SetParent(transform, false);
            _atmosphereView = atmoGo.AddComponent<BiomeAtmosphereOverlayView>();
            _atmosphereView.Initialize(_mainCamera);

            // 4. Spawn Biome-Aware Ambient Particles
            var dustGo = new GameObject("AmbientDustSystem");
            dustGo.transform.SetParent(transform, false);
            _ambientDustView = dustGo.AddComponent<BackgroundAmbientDustView>();
            _ambientDustView.Initialize(_cameraTransform);

            if (!_settingsSubscribed)
            {
                GameSettings.OnSettingsChanged += OnSettingsChanged;
                _settingsSubscribed = true;
            }

            SetBiomeTheme(CurrentAct);
            OnSettingsChanged();

            Debug.Log($"[BackgroundManager] Initialized 3x3 Infinite Biome Grid ({GridSpan}m x {GridSpan}m), 48-slot prop pool, atmosphere shader, and biome particles.");
        }

        private void OnSettingsChanged()
        {
            int preset = GameSettings.PerformancePreset;
            _propSystemView?.ApplyPerformancePreset(preset);
            _atmosphereView?.ApplyPerformancePreset(preset);
            _ambientDustView?.ApplyPerformancePreset(preset);
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null)
            {
                if (Camera.main != null)
                {
                    _cameraTransform = Camera.main.transform;
                }
                else
                {
                    return;
                }
            }

            Vector3 camPos = _cameraTransform.position;
            bool hasScroll = _autoScrollVelocity.sqrMagnitude > 0.0001f;
            float scrollDx = hasScroll ? _autoScrollVelocity.x * Time.deltaTime : 0f;
            float scrollDy = hasScroll ? _autoScrollVelocity.y * Time.deltaTime : 0f;

            // Seamless wrap-around check for all 9 tiles (0-GC)
            for (int i = 0; i < _tiles.Length; i++)
            {
                var tile = _tiles[i];
                if (tile == null) continue;

                Vector3 tilePos = tile.GetWorldPosition();
                bool moved = false;

                if (hasScroll)
                {
                    tilePos.x += scrollDx;
                    tilePos.y += scrollDy;
                    moved = true;
                }

                bool wrapped = false;

                float diffX = tilePos.x - camPos.x;
                if (diffX > HalfGridSpan)
                {
                    tilePos.x -= GridSpan;
                    moved = true;
                    wrapped = true;
                }
                else if (diffX < -HalfGridSpan)
                {
                    tilePos.x += GridSpan;
                    moved = true;
                    wrapped = true;
                }

                float diffY = tilePos.y - camPos.y;
                if (diffY > HalfGridSpan)
                {
                    tilePos.y -= GridSpan;
                    moved = true;
                    wrapped = true;
                }
                else if (diffY < -HalfGridSpan)
                {
                    tilePos.y += GridSpan;
                    moved = true;
                    wrapped = true;
                }

                if (moved)
                {
                    tile.SetWorldPosition(new Vector2(tilePos.x, tilePos.y));
                    if (wrapped)
                    {
                        var profile = BiomeThemeCatalog.GetProfile(CurrentAct);
                        RgbaColor tintSrc = BiomeArtLoader.HasCustomGroundTile(CurrentAct) ? profile.TileBaseTint : profile.LegacyFallbackTint;
                        ApplyTileBiomeVisual(tile, tilePos.x, tilePos.y, CurrentAct, new Color(tintSrc.R, tintSrc.G, tintSrc.B, tintSrc.A));
                    }
                }
            }
        }

        private static void ApplyTileBiomeVisual(BackgroundTileView tile, float worldX, float worldY, GameAct act, Color tint)
        {
            int variation = CalculateVariation(worldX, worldY);
            CalculateTileTransform(worldX, worldY, out int rotQuarter, out bool flipX);
            tile.SetVariation(act, variation, rotQuarter, flipX);
            tile.SetBiomeTint(tint);
        }

        private static float SnapToTileGrid(float pos)
        {
            return Mathf.Round(pos / TileSize) * TileSize;
        }

        private static int CalculateVariation(float worldX, float worldY)
        {
            int gridX = Mathf.RoundToInt(worldX / TileSize);
            int gridY = Mathf.RoundToInt(worldY / TileSize);
            int hash = (gridX * 73856093) ^ (gridY * 19349663);
            return Mathf.Abs(hash) % 4;
        }

        private static void CalculateTileTransform(float worldX, float worldY, out int rotQuarter, out bool flipX)
        {
            int gridX = Mathf.RoundToInt(worldX / TileSize);
            int gridY = Mathf.RoundToInt(worldY / TileSize);
            int h = Mathf.Abs((gridX * 83492791) ^ (gridY * 297121507));
            rotQuarter = h & 3;
            flipX = ((h >> 2) & 1) != 0;
        }
    }
}
