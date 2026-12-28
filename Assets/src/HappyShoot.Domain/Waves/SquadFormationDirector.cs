using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Waves
{
    public enum SquadFormationKind
    {
        EncirclementRing = 0,
        PhalanxEscort = 1,
        CrossCharge = 2,
        SiegeWave = 3
    }

    public readonly struct SquadSpawnRequest
    {
        public readonly MonsterType Type;
        public readonly Vector2D Position;
        public readonly bool IsCaptain;
        public readonly int SquadId;

        public SquadSpawnRequest(MonsterType type, Vector2D position, bool isCaptain, int squadId)
        {
            Type = type;
            Position = position;
            IsCaptain = isCaptain;
            SquadId = squadId;
        }
    }

    /// <summary>
    /// OCP policy interface controlling tactical squad cadence, formation sizes, and breach angles.
    /// </summary>
    public interface ISquadFormationPolicy
    {
        float BaseIntervalSeconds { get; }
        float MinElapsedSecondsBeforeFirstSquad { get; }
        int RingSwarmerCount { get; }
        float RingRadius { get; }
        float RingEscapeGapDegrees { get; }
    }

    public sealed class DefaultSquadFormationPolicy : ISquadFormationPolicy
    {
        public float BaseIntervalSeconds => 26.0f;
        public float MinElapsedSecondsBeforeFirstSquad => 22.0f;
        public int RingSwarmerCount => 16;
        public float RingRadius => 11.0f;
        public float RingEscapeGapDegrees => 50.0f;
    }

    /// <summary>
    /// Pure C# zero-GC Tactical Squad Formation Director (SOLID SRP/OCP/DIP).
    /// Periodically orchestrates 4 readable, counterplayable formations across Act 1~4 &amp; Endless:
    /// EncirclementRing, PhalanxEscort, CrossCharge, and SiegeWave.
    /// Suppressed during BossShowdown to protect boss-pattern clarity.
    /// </summary>
    public sealed class SquadFormationDirector
    {
        public const int MaxMembersPerSquad = 24;

        private readonly ISquadFormationPolicy _policy;
        private readonly EventBus _eventBus;
        private readonly SquadSpawnRequest[] _buffer = new SquadSpawnRequest[MaxMembersPerSquad];

        private float _cooldownTimer;
        private int _rotationIndex;
        private int _nextSquadId = 1;

        public int LastPlannedCount { get; private set; }
        public int SquadsSpawnedCount { get; private set; }
        public float CooldownRemaining => _cooldownTimer;

        public SquadFormationDirector(ISquadFormationPolicy policy = null, EventBus eventBus = null)
        {
            _policy = policy ?? new DefaultSquadFormationPolicy();
            _eventBus = eventBus;
            Reset();
        }

        public void Reset()
        {
            _cooldownTimer = _policy.BaseIntervalSeconds;
            _rotationIndex = 0;
            LastPlannedCount = 0;
            SquadsSpawnedCount = 0;
        }

        public SquadSpawnRequest GetPlannedMember(int index) => _buffer[index];

        public int TryAdvanceAndBuildSquad(
            float dt,
            float elapsedSeconds,
            GameAct act,
            Vector2D playerPos,
            Vector2D playerMoveDir,
            bool isBossActive,
            float intervalScale,
            out SquadFormationKind chosenFormation,
            out int squadId)
        {
            chosenFormation = SquadFormationKind.EncirclementRing;
            squadId = 0;
            LastPlannedCount = 0;

            if (dt <= 0f || isBossActive || elapsedSeconds < _policy.MinElapsedSecondsBeforeFirstSquad)
            {
                return 0;
            }

            float effScale = Math.Clamp(intervalScale, 0.55f, 1.5f);
            _cooldownTimer -= dt;
            if (_cooldownTimer > 0f) return 0;

            _cooldownTimer = _policy.BaseIntervalSeconds * effScale;
            chosenFormation = (SquadFormationKind)(_rotationIndex % 4);
            _rotationIndex++;

            return BuildFormationImmediate(chosenFormation, act, elapsedSeconds, playerPos, playerMoveDir, out squadId);
        }

        public int BuildFormationImmediate(
            SquadFormationKind formation,
            GameAct act,
            float elapsedSeconds,
            Vector2D playerPos,
            Vector2D playerMoveDir,
            out int squadId)
        {
            squadId = _nextSquadId++;
            int count = 0;
            Vector2D fwd = playerMoveDir.SqrMagnitude > 0.01f ? playerMoveDir.Normalized : Vector2D.Right;
            Vector2D right = new Vector2D(-fwd.Y, fwd.X);
            string bannerTitle;

            switch (formation)
            {
                case SquadFormationKind.EncirclementRing:
                    count = BuildEncirclementRing(act, elapsedSeconds, playerPos, fwd, squadId);
                    bannerTitle = "포위 링 접근!";
                    break;

                case SquadFormationKind.PhalanxEscort:
                    count = BuildPhalanxEscort(act, elapsedSeconds, playerPos, fwd, right, squadId);
                    bannerTitle = "철벽 호위대 출현!";
                    break;

                case SquadFormationKind.CrossCharge:
                    count = BuildCrossCharge(act, elapsedSeconds, playerPos, squadId);
                    bannerTitle = "십자 돌격 경보!";
                    break;

                default:
                    count = BuildSiegeWave(act, elapsedSeconds, playerPos, fwd, right, squadId);
                    bannerTitle = "정예 공성 편대 돌입!";
                    break;
            }

            LastPlannedCount = count;
            SquadsSpawnedCount++;
            _eventBus?.Publish(new SquadFormationSpawnedEvent(squadId, (int)formation, playerPos, count, bannerTitle));
            return count;
        }

        private int BuildEncirclementRing(GameAct act, float elapsed, Vector2D center, Vector2D moveDir, int squadId)
        {
            MonsterType swarmer = ResolveSwarmer(act, elapsed);
            int targetCount = Math.Clamp(_policy.RingSwarmerCount, 8, MaxMembersPerSquad);
            float radius = _policy.RingRadius;
            float gapRad = _policy.RingEscapeGapDegrees * ((float)Math.PI / 180f);
            float moveAng = (float)Math.Atan2(moveDir.Y, moveDir.X);
            float usableArc = (float)(Math.PI * 2.0) - gapRad;
            float startAng = moveAng + gapRad * 0.5f;
            float step = targetCount > 1 ? usableArc / (targetCount - 1) : 0f;

            for (int i = 0; i < targetCount; i++)
            {
                float a = startAng + step * i;
                Vector2D pos = center + new Vector2D((float)Math.Cos(a) * radius, (float)Math.Sin(a) * radius);
                _buffer[i] = new SquadSpawnRequest(swarmer, pos, isCaptain: false, squadId);
            }
            return targetCount;
        }

        private int BuildPhalanxEscort(GameAct act, float elapsed, Vector2D center, Vector2D fwd, Vector2D right, int squadId)
        {
            MonsterType bruiser = ResolveBruiser(act, elapsed);
            MonsterType ranged = ResolveRangedOrSummoner(act, elapsed);
            Vector2D basePos = center + fwd * 12.0f;

            _buffer[0] = new SquadSpawnRequest(bruiser, basePos - fwd * 1.0f + right * 1.4f, isCaptain: false, squadId);
            _buffer[1] = new SquadSpawnRequest(bruiser, basePos - fwd * 1.0f - right * 1.4f, isCaptain: false, squadId);
            // Back-line leader (Necromancer / Ranged) is the Captain — assassinating them triggers Bonus B!
            _buffer[2] = new SquadSpawnRequest(ranged, basePos + fwd * 1.4f + right * 1.1f, isCaptain: true, squadId);
            _buffer[3] = new SquadSpawnRequest(ranged, basePos + fwd * 1.4f - right * 1.1f, isCaptain: false, squadId);
            return 4;
        }

        private int BuildCrossCharge(GameAct act, float elapsed, Vector2D center, int squadId)
        {
            MonsterType charger = ResolveCharger(act, elapsed);
            const float d = 10.5f;
            _buffer[0] = new SquadSpawnRequest(charger, center + new Vector2D(d, 0.8f), isCaptain: true, squadId);
            _buffer[1] = new SquadSpawnRequest(charger, center + new Vector2D(-d, -0.8f), isCaptain: false, squadId);
            _buffer[2] = new SquadSpawnRequest(charger, center + new Vector2D(0.8f, d), isCaptain: false, squadId);
            _buffer[3] = new SquadSpawnRequest(charger, center + new Vector2D(-0.8f, -d), isCaptain: false, squadId);
            return 4;
        }

        private int BuildSiegeWave(GameAct act, float elapsed, Vector2D center, Vector2D fwd, Vector2D right, int squadId)
        {
            MonsterType bruiser = ResolveBruiser(act, elapsed);
            MonsterType ranged = ResolveRangedOrSummoner(act, elapsed);
            MonsterType support = ResolveSupport(act, elapsed);
            Vector2D anchor = center + fwd * 12.5f;

            _buffer[0] = new SquadSpawnRequest(bruiser, anchor, isCaptain: true, squadId);
            _buffer[1] = new SquadSpawnRequest(ranged, anchor + fwd * 1.6f + right * 1.8f, isCaptain: false, squadId);
            _buffer[2] = new SquadSpawnRequest(ranged, anchor + fwd * 1.6f - right * 1.8f, isCaptain: false, squadId);
            _buffer[3] = new SquadSpawnRequest(support, anchor - fwd * 0.8f + right * 2.2f, isCaptain: false, squadId);
            _buffer[4] = new SquadSpawnRequest(support, anchor - fwd * 0.8f - right * 2.2f, isCaptain: false, squadId);
            return 5;
        }

        private static MonsterType ResolveSwarmer(GameAct act, float elapsed) => act switch
        {
            GameAct.Act3 => MonsterType.MagmaSlime,
            GameAct.Act4 => MonsterType.VoidStalker,
            _ => elapsed >= 90f ? MonsterType.Bat : MonsterType.Slime
        };

        private static MonsterType ResolveBruiser(GameAct act, float elapsed) => act switch
        {
            GameAct.Act2 => MonsterType.IroncladPhalanx,
            GameAct.Act3 => MonsterType.ObsidianGolem,
            GameAct.Act4 => MonsterType.AbyssalKnight,
            _ => elapsed >= 180f ? MonsterType.Abomination : MonsterType.Golem
        };

        private static MonsterType ResolveRangedOrSummoner(GameAct act, float elapsed) => act switch
        {
            GameAct.Act3 => MonsterType.CinderWyvern,
            GameAct.Act4 => MonsterType.RiftWeaver,
            _ => elapsed >= 180f ? MonsterType.Necromancer : (elapsed >= 90f ? MonsterType.DarkKnight : MonsterType.Skeleton)
        };

        private static MonsterType ResolveCharger(GameAct act, float elapsed) => act switch
        {
            GameAct.Act3 => MonsterType.FireImp,
            GameAct.Act4 => MonsterType.VoidStalker,
            _ => elapsed >= 180f ? MonsterType.Reaper : (elapsed >= 75f ? MonsterType.FireImp : MonsterType.Bat)
        };

        private static MonsterType ResolveSupport(GameAct act, float elapsed) => act switch
        {
            GameAct.Act3 => MonsterType.MagmaSlime,
            GameAct.Act4 => MonsterType.VoidStalker,
            _ => elapsed >= 90f ? MonsterType.ToxicSpider : MonsterType.Slime
        };
    }
}
