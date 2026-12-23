using System;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Expressive cute chibi face states evaluated per frame for heroes and companions.
    /// </summary>
    public enum HeroExpressionState
    {
        Normal = 0,
        AttackFocus = 1,
        Hurt = 2,
        LowHp = 3,
        Happy = 4
    }

    /// <summary>
    /// Deterministic pure-Domain priority resolver for chibi hero facial expressions.
    /// Priority: Hurt > Happy > AttackFocus > LowHp > Normal.
    /// </summary>
    public static class HeroExpressionResolver
    {
        public static HeroExpressionState Resolve(
            bool isHurt,
            bool isHappy,
            bool isAttacking,
            float hpRatio,
            float lowHpThreshold = 0.30f)
        {
            if (isHurt) return HeroExpressionState.Hurt;
            if (isHappy) return HeroExpressionState.Happy;
            if (isAttacking) return HeroExpressionState.AttackFocus;
            if (hpRatio > 0f && hpRatio <= lowHpThreshold) return HeroExpressionState.LowHp;
            return HeroExpressionState.Normal;
        }
    }

    /// <summary>
    /// Single 2D Verlet particle node (value type, zero heap allocation).
    /// </summary>
    public struct VerletNode2D
    {
        public float X;
        public float Y;
        public float PrevX;
        public float PrevY;
    }

    /// <summary>
    /// Zero-GC fixed 4-node 2D Verlet cloth/accessory chain solver.
    /// Drives capes, robe hems, hat tips, and hood feathers with guaranteed frame-spike stability.
    /// </summary>
    public sealed class VerletChain4Solver
    {
        public const int NodeCount = 4;
        private const float RadToDeg = 57.2957795f;

        private readonly VerletNode2D[] _nodes = new VerletNode2D[NodeCount];

        public VerletChain4Solver(float segmentLength = 0.14f)
        {
            Reset(0f, 0f, segmentLength);
        }

        public void Reset(float anchorX, float anchorY, float segmentLength)
        {
            float seg = Math.Clamp(segmentLength, 0.02f, 2.0f);
            for (int i = 0; i < NodeCount; i++)
            {
                float y = anchorY - (i * seg);
                _nodes[i] = new VerletNode2D
                {
                    X = anchorX,
                    Y = y,
                    PrevX = anchorX,
                    PrevY = y
                };
            }
        }

        public VerletNode2D GetNode(int index)
        {
            int clamped = Math.Clamp(index, 0, NodeCount - 1);
            return _nodes[clamped];
        }

        public void Step(
            float dt,
            float anchorX,
            float anchorY,
            float externalForceX,
            float externalForceY,
            float stiffness,
            float damping,
            float segmentLength,
            float maxDeviation)
        {
            float safeDt = Math.Clamp(dt, 0.001f, 0.05f);
            float dtSq = safeDt * safeDt;
            float safeStiff = Math.Clamp(stiffness, 2.0f, 40.0f);
            float safeDamp = Math.Clamp(damping, 0.50f, 0.98f);
            float seg = Math.Clamp(segmentLength, 0.02f, 2.0f);
            float maxDev = Math.Clamp(maxDeviation, seg, 3.0f);

            if (!float.IsFinite(anchorX)) anchorX = 0f;
            if (!float.IsFinite(anchorY)) anchorY = 0f;
            if (!float.IsFinite(externalForceX)) externalForceX = 0f;
            if (!float.IsFinite(externalForceY)) externalForceY = 0f;

            float clampedFx = Math.Clamp(externalForceX, -85f, 85f);
            float clampedFy = Math.Clamp(externalForceY, -85f, 85f);

            // Pin root node to anchor
            _nodes[0].PrevX = _nodes[0].X;
            _nodes[0].PrevY = _nodes[0].Y;
            _nodes[0].X = anchorX;
            _nodes[0].Y = anchorY;

            float gravityY = -safeStiff * 0.45f;
            for (int i = 1; i < NodeCount; i++)
            {
                VerletNode2D n = _nodes[i];
                float vx = (n.X - n.PrevX) * safeDamp;
                float vy = (n.Y - n.PrevY) * safeDamp;

                // Progressive tip flexibility (distal nodes react slightly stronger to wind/inertia)
                float flex = 0.65f + (i * 0.25f);
                float nextX = n.X + vx + (clampedFx * flex * dtSq);
                float nextY = n.Y + vy + ((gravityY + clampedFy * flex) * dtSq);

                if (!float.IsFinite(nextX) || !float.IsFinite(nextY))
                {
                    nextX = anchorX;
                    nextY = anchorY - (i * seg);
                }

                n.PrevX = n.X;
                n.PrevY = n.Y;
                n.X = nextX;
                n.Y = nextY;
                _nodes[i] = n;
            }

            // 2-pass distance constraint relaxation + radial deviation clamping
            for (int iter = 0; iter < 2; iter++)
            {
                _nodes[0].X = anchorX;
                _nodes[0].Y = anchorY;

                for (int i = 1; i < NodeCount; i++)
                {
                    VerletNode2D prev = _nodes[i - 1];
                    VerletNode2D curr = _nodes[i];

                    float dx = curr.X - prev.X;
                    float dy = curr.Y - prev.Y;
                    float distSq = (dx * dx) + (dy * dy);

                    if (distSq < 1e-8f)
                    {
                        curr.X = prev.X;
                        curr.Y = prev.Y - seg;
                    }
                    else
                    {
                        float dist = MathF.Sqrt(distSq);
                        float diff = (dist - seg) / dist;
                        if (i == 1)
                        {
                            curr.X -= dx * diff;
                            curr.Y -= dy * diff;
                        }
                        else
                        {
                            float corrX = dx * diff * 0.5f;
                            float corrY = dy * diff * 0.5f;
                            prev.X += corrX;
                            prev.Y += corrY;
                            curr.X -= corrX;
                            curr.Y -= corrY;
                            _nodes[i - 1] = prev;
                        }
                    }

                    // Keep node safely bounded around anchor
                    float fromAnchorX = curr.X - anchorX;
                    float fromAnchorY = curr.Y - anchorY;
                    float fromDistSq = (fromAnchorX * fromAnchorX) + (fromAnchorY * fromAnchorY);
                    float maxDist = maxDev * ((float)i / (NodeCount - 1));
                    if (fromDistSq > maxDist * maxDist && fromDistSq > 1e-8f)
                    {
                        float inv = maxDist / MathF.Sqrt(fromDistSq);
                        curr.X = anchorX + (fromAnchorX * inv);
                        curr.Y = anchorY + (fromAnchorY * inv);
                    }

                    _nodes[i] = curr;
                }
            }
        }

        public float ComputeTailAngleDeg()
        {
            float dx = _nodes[NodeCount - 1].X - _nodes[0].X;
            float dy = _nodes[NodeCount - 1].Y - _nodes[0].Y;
            if ((dx * dx + dy * dy) < 1e-8f) return 0f;
            float angleDeg = MathF.Atan2(dx, -dy) * RadToDeg;
            return Math.Clamp(angleDeg, -52f, 52f);
        }

        public void ComputeTipDeltaFromRest(float segmentLength, out float dx, out float dy)
        {
            float restX = _nodes[0].X;
            float restY = _nodes[0].Y - ((NodeCount - 1) * Math.Clamp(segmentLength, 0.02f, 2.0f));
            dx = _nodes[NodeCount - 1].X - restX;
            dy = _nodes[NodeCount - 1].Y - restY;
        }
    }
}
