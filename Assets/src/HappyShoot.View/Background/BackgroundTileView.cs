using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Represents a single repeating ground tile in the infinite background grid.
    /// Manages its own SpriteRenderer, sorting order (-100), biome tile sprite, and deterministic rotation/flip.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BackgroundTileView : MonoBehaviour
    {
        public const float TileSize = 24.0f; // 24m x 24m world units

        [SerializeField] private SpriteRenderer _spriteRenderer;
        private int _currentVariation = 0;

        public Vector2 GridCoordinate { get; private set; }

        private void Awake()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            // Ensure background tiles are strictly rendered on the Background layer behind everything
            SortingLayerHelper.ApplyLayer(_spriteRenderer, SortingLayerHelper.BackgroundId, -100);
        }

        public void Initialize(int gridX, int gridY, int variationIndex)
        {
            GridCoordinate = new Vector2(gridX, gridY);
            SetVariation(GameAct.Act1, variationIndex, 0, false);
        }

        public void SetVariation(int variationIndex)
        {
            SetVariation(GameAct.Act1, variationIndex, 0, false);
        }

        public void SetVariation(GameAct act, int variationIndex, int rotQuarter = 0, bool flipX = false)
        {
            _currentVariation = variationIndex;
            SetTileSprite(BackgroundSpriteHelper.GetTileSprite(act, variationIndex), rotQuarter, flipX);
        }

        public void SetTileSprite(Sprite sprite, int rotQuarter = 0, bool flipX = false)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            _spriteRenderer.sprite = sprite;
            _spriteRenderer.flipX = flipX;
            transform.localRotation = Quaternion.Euler(0f, 0f, (rotQuarter & 3) * 90f);
        }

        public void SetWorldPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
        }

        public void SetBiomeTint(Color tint)
        {
            if (_spriteRenderer != null) _spriteRenderer.color = tint;
        }

        public Vector3 GetWorldPosition()
        {
            return transform.position;
        }
    }
}
