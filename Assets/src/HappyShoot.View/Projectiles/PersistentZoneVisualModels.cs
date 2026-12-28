using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Pooled visual helper structures for PersistentZoneVfxView (Blizzard, Glacial Cataclysm, ArrowRain, StellarRain).
    /// Extracted to keep PersistentZoneVfxView cleanly under the 500-line guardrail.
    /// </summary>
    internal sealed class CosmeticFallingSpike
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector3 StartPos;
        public Vector3 TargetPos;
        public float Progress;
        public float Speed;
        public bool IsActive;
    }

    internal sealed class StormZoneVisualSlot
    {
        public int BoundFieldId;
        public bool BoundIsCataclysm;
        public GameObject RootGo;
        public Transform RootTransform;
        public Transform RuneCirclePivot;
        public Transform RuneCircleTransform;
        public SpriteRenderer RuneCircleRenderer;
        public Transform VortexPivot;
        public Transform VortexTransform;
        public SpriteRenderer VortexRenderer;
        public readonly List<CosmeticFallingSpike> CosmeticSpikes = new List<CosmeticFallingSpike>(6);
    }

    internal sealed class GiantSpikeVisualSlot
    {
        public GameObject RootGo;
        public Transform Transform;
        public SpriteRenderer Renderer;
    }

    internal sealed class ArrowRainVisualSlot
    {
        public int BoundFieldId;
        public GameObject RootGo;
        public Transform ZoneIndicator;
        public SpriteRenderer IndicatorRenderer;
        public readonly Transform[] ArrowTransforms = new Transform[ActiveArrowRainZoneField.MaxArrowsPerZone];
        public readonly SpriteRenderer[] ArrowRenderers = new SpriteRenderer[ActiveArrowRainZoneField.MaxArrowsPerZone];
    }
}
