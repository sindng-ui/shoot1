using System;
using System.Collections.Generic;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Hub
{
    public readonly struct HubEllipseZone
    {
        public float CenterX { get; }
        public float CenterY { get; }
        public float RadiusX { get; }
        public float RadiusY { get; }
        public int IslandId { get; }

        public HubEllipseZone(float centerX, float centerY, float radiusX, float radiusY, int islandId)
        {
            CenterX = centerX;
            CenterY = centerY;
            RadiusX = Math.Max(0.25f, radiusX);
            RadiusY = Math.Max(0.25f, radiusY);
            IslandId = islandId;
        }

        public bool Contains(float x, float y)
        {
            float nx = (x - CenterX) / RadiusX;
            float ny = (y - CenterY) / RadiusY;
            return (nx * nx + ny * ny) <= 1.0f;
        }

        public Vector2D ProjectToBoundary(float x, float y)
        {
            float dx = x - CenterX;
            float dy = y - CenterY;
            float nx = dx / RadiusX;
            float ny = dy / RadiusY;
            float lenSq = nx * nx + ny * ny;
            if (lenSq <= 1.0f) return new Vector2D(x, y);
            if (lenSq <= 0.000001f) return new Vector2D(CenterX, CenterY);
            float invLen = 0.995f / (float)Math.Sqrt(lenSq);
            return new Vector2D(CenterX + nx * invLen * RadiusX, CenterY + ny * invLen * RadiusY);
        }
    }

    public readonly struct HubBridgeZone
    {
        public float CenterX { get; }
        public float CenterY { get; }
        public float HalfLength { get; }
        public float HalfWidth { get; }
        public float CosAngle { get; }
        public float SinAngle { get; }

        public HubBridgeZone(Vector2D start, Vector2D end, float halfWidth)
        {
            float dx = end.X - start.X;
            float dy = end.Y - start.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            CenterX = (start.X + end.X) * 0.5f;
            CenterY = (start.Y + end.Y) * 0.5f;
            HalfLength = Math.Max(0.25f, len * 0.5f);
            HalfWidth = Math.Max(0.25f, halfWidth);
            if (len > 0.0001f)
            {
                CosAngle = dx / len;
                SinAngle = dy / len;
            }
            else
            {
                CosAngle = 1f;
                SinAngle = 0f;
            }
        }

        public bool Contains(float x, float y)
        {
            float rx = x - CenterX;
            float ry = y - CenterY;
            float localX = rx * CosAngle + ry * SinAngle;
            float localY = -rx * SinAngle + ry * CosAngle;
            return Math.Abs(localX) <= HalfLength && Math.Abs(localY) <= HalfWidth;
        }

        public Vector2D ProjectToBoundary(float x, float y)
        {
            float rx = x - CenterX;
            float ry = y - CenterY;
            float localX = rx * CosAngle + ry * SinAngle;
            float localY = -rx * SinAngle + ry * CosAngle;

            float clampedX = Math.Clamp(localX, -HalfLength, HalfLength);
            float clampedY = Math.Clamp(localY, -HalfWidth, HalfWidth);

            float worldX = CenterX + clampedX * CosAngle - clampedY * SinAngle;
            float worldY = CenterY + clampedX * SinAngle + clampedY * CosAngle;
            return new Vector2D(worldX, worldY);
        }
    }

    /// <summary>
    /// Pure C# zero-GC walkable region evaluator for the floating World-Tree Sky Sanctuary.
    /// Replaces Unity 2D Physics colliders with deterministic union-of-shapes containment and cliff edge sliding.
    /// </summary>
    public sealed class HubWalkableRegion
    {
        private readonly List<HubEllipseZone> _islands = new List<HubEllipseZone>(8);
        private readonly List<HubBridgeZone> _bridges = new List<HubBridgeZone>(8);
        private HubEllipseZone _trainingZone;

        public IReadOnlyList<HubEllipseZone> Islands => _islands;
        public IReadOnlyList<HubBridgeZone> Bridges => _bridges;
        public HubEllipseZone TrainingZone => _trainingZone;

        public static HubWalkableRegion CreateDefaultWorldTreeSanctuary()
        {
            var region = new HubWalkableRegion();
            // Island 0: Main Forest Sanctuary Plaza (1:1 synced to hub_sanctuary_terrain.png)
            region.AddIsland(0.35f, -0.05f, 7.7f, 4.45f, islandId: 0);
            // Island 1: Northeast Constellation Observatory Islet
            region.AddIsland(14.58f, 4.00f, 3.1f, 1.95f, islandId: 1);
            // Island 2: Southeast Training & Expansion Islet
            region.AddIsland(14.05f, -4.60f, 3.3f, 1.95f, islandId: 2);

            // Arched Starlight Bridge 0 -> 1 (NE)
            region.AddBridge(new Vector2D(6.6f, 1.55f), new Vector2D(12.2f, 3.35f), halfWidth: 1.05f);
            // Arched Starlight Bridge 0 -> 2 (SE)
            region.AddBridge(new Vector2D(6.4f, -2.30f), new Vector2D(11.6f, -4.10f), halfWidth: 1.05f);

            region._trainingZone = new HubEllipseZone(14.05f, -4.55f, 3.4f, 2.15f, islandId: 2);
            return region;
        }

        public void AddIsland(float cx, float cy, float rx, float ry, int islandId)
        {
            _islands.Add(new HubEllipseZone(cx, cy, rx, ry, islandId));
        }

        public void AddBridge(Vector2D start, Vector2D end, float halfWidth)
        {
            _bridges.Add(new HubBridgeZone(start, end, halfWidth));
        }

        public bool IsWalkable(Vector2D pos)
        {
            if (float.IsNaN(pos.X) || float.IsNaN(pos.Y) || float.IsInfinity(pos.X) || float.IsInfinity(pos.Y))
                return false;

            for (int i = 0; i < _islands.Count; i++)
            {
                if (_islands[i].Contains(pos.X, pos.Y)) return true;
            }
            for (int i = 0; i < _bridges.Count; i++)
            {
                if (_bridges[i].Contains(pos.X, pos.Y)) return true;
            }
            return false;
        }

        public bool IsInsideTrainingZone(Vector2D pos)
        {
            return _trainingZone.Contains(pos.X, pos.Y);
        }

        /// <summary>
        /// Keeps walking and dashing heroes safely on floating islands & starlight bridges
        /// with smooth edge-sliding and zero allocations.
        /// </summary>
        public Vector2D ClampPosition(Vector2D prevPos, Vector2D desiredPos)
        {
            if (float.IsNaN(desiredPos.X) || float.IsNaN(desiredPos.Y))
            {
                return IsWalkable(prevPos) ? prevPos : Vector2D.Zero;
            }

            if (IsWalkable(desiredPos)) return desiredPos;

            // Smooth axis-slide along cliffs and bridge rails
            var slideX = new Vector2D(desiredPos.X, prevPos.Y);
            var slideY = new Vector2D(prevPos.X, desiredPos.Y);
            bool xOk = IsWalkable(slideX);
            bool yOk = IsWalkable(slideY);
            if (xOk && !yOk) return slideX;
            if (yOk && !xOk) return slideY;
            if (xOk && yOk)
            {
                float dx = Math.Abs(desiredPos.X - prevPos.X);
                float dy = Math.Abs(desiredPos.Y - prevPos.Y);
                return dx >= dy ? slideX : slideY;
            }

            // Project to nearest boundary point across all walkable shapes
            Vector2D best = IsWalkable(prevPos) ? prevPos : Vector2D.Zero;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < _islands.Count; i++)
            {
                Vector2D cand = _islands[i].ProjectToBoundary(desiredPos.X, desiredPos.Y);
                float dSq = DistanceSq(desiredPos, cand);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = cand;
                }
            }

            for (int i = 0; i < _bridges.Count; i++)
            {
                Vector2D cand = _bridges[i].ProjectToBoundary(desiredPos.X, desiredPos.Y);
                float dSq = DistanceSq(desiredPos, cand);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = cand;
                }
            }

            return best;
        }

        private static float DistanceSq(Vector2D a, Vector2D b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }
    }
}
