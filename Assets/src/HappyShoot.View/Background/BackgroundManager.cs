using UnityEngine;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Infinite background tiling system controller.
    /// Manages a 3x3 grid of 24m x 24m procedural stone floor tiles (total 72m x 72m span)
    /// that seamlessly wrap around the camera as the player moves across the world.
    /// Guarantees zero GC allocations per frame and zero seams.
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
        private BackgroundAmbientDustView _ambientDustView;
        private Vector2 _autoScrollVelocity;

        public static BackgroundManager Instance { get; private set; }
        public GameAct CurrentAct { get; private set; } = GameAct.Act1;

        public void SetAutoScrollVelocity(Vector2 worldUnitsPerSec)
        {
            _autoScrollVelocity = worldUnitsPerSec;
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
            if (_ambientDustView != null && _ambientDustView.gameObject.activeSelf != visible)
            {
                _ambientDustView.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// Zero-GC biome tint switch across Acts 1~4 (applied once per mode change).
        /// </summary>
        public void SetBiomeTheme(GameAct act)
        {
            CurrentAct = act;
            Color tileTint = act switch
            {
                GameAct.Act2 => new Color(0.84f, 0.98f, 0.92f, 1.0f),
                GameAct.Act3 => new Color(1.0f, 0.62f, 0.48f, 1.0f),
                GameAct.Act4 => new Color(0.68f, 0.56f, 0.98f, 1.0f),
                _ => Color.white
            };
            for (int i = 0; i < _tiles.Length; i++)
            {
                _tiles[i]?.SetBiomeTint(tileTint);
            }
            if (_mainCamera != null)
            {
                _mainCamera.backgroundColor = act switch
                {
                    GameAct.Act2 => new Color(0.08f, 0.16f, 0.15f, 1.0f),
                    GameAct.Act3 => new Color(0.20f, 0.08f, 0.06f, 1.0f),
                    GameAct.Act4 => new Color(0.09f, 0.05f, 0.18f, 1.0f),
                    _ => new Color(0.12f, 0.14f, 0.18f, 1.0f)
                };
            }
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

            // Spawn 3x3 Tile Grid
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

            // Spawn Ambient Floating Dust Motes for depth
            var dustGo = new GameObject("AmbientDustSystem");
            dustGo.transform.SetParent(transform);
            _ambientDustView = dustGo.AddComponent<BackgroundAmbientDustView>();
            _ambientDustView.Initialize(_cameraTransform);

            Debug.Log($"[BackgroundManager] Initialized 3x3 Infinite Background Grid ({GridSpan}m x {GridSpan}m) with 4-variation procedural dungeon tiles.");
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

                // Horizontal wrap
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

                // Vertical wrap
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
                        int newVariation = CalculateVariation(tilePos.x, tilePos.y);
                        tile.SetVariation(newVariation);
                    }
                }
            }
        }

        private static float SnapToTileGrid(float pos)
        {
            return Mathf.Round(pos / TileSize) * TileSize;
        }

        /// <summary>
        /// Calculates a deterministic tile variation (0 to 3) based on world tile coordinates,
        /// ensuring a rich, non-repetitive dungeon floor layout.
        /// </summary>
        private static int CalculateVariation(float worldX, float worldY)
        {
            int gridX = Mathf.RoundToInt(worldX / TileSize);
            int gridY = Mathf.RoundToInt(worldY / TileSize);
            int hash = (gridX * 73856093) ^ (gridY * 19349663);
            return Mathf.Abs(hash) % 4;
        }
    }
}
