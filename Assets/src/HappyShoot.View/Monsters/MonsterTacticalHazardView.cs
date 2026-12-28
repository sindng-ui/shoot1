using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Effects;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Non-singleton 24-slot Zero-Blur pooled presentation View for Phase 16 monster tactical ground hazards
    /// (ToxicSpider PoisonPuddle, MagmaSlime MagmaEmber, Necromancer SummonCircle)
    /// plus crisp burst feedback for PhaseBlink, Interrupt Counter (Bonus A), and Squad Captain Break (Bonus B).
    /// Zero combat/status mutations; purely observes Domain simulation &amp; EventBus.
    /// </summary>
    public sealed class MonsterTacticalHazardView : MonoBehaviour
    {
        private const int PoolSize = MonsterHazardZoneSimulation.MaxZones;

        private static Sprite _puddleSprite;
        private static Sprite _runeRingSprite;

        private readonly GameObject[] _slotGos = new GameObject[PoolSize];
        private readonly Transform[] _slotTfs = new Transform[PoolSize];
        private readonly SpriteRenderer[] _slotSrs = new SpriteRenderer[PoolSize];

        private EventBus _eventBus;
        private float _animTime;
        private bool _built;

        public int VisibleZoneCount { get; private set; }
        public int BlinkVisualCount { get; private set; }
        public int InterruptVisualCount { get; private set; }
        public int CaptainBreakVisualCount { get; private set; }

        public void Initialize(EventBus eventBus)
        {
            EnsurePoolBuilt();
            BindEventBus(eventBus);
        }

        public void BindEventBus(EventBus eventBus)
        {
            if (ReferenceEquals(_eventBus, eventBus)) return;
            UnsubscribeEvents();
            _eventBus = eventBus;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<MonsterBlinkEvent>(OnMonsterBlink);
                _eventBus.Subscribe<MonsterActionInterruptedEvent>(OnMonsterActionInterrupted);
                _eventBus.Subscribe<SquadCaptainBrokenEvent>(OnSquadCaptainBroken);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<MonsterBlinkEvent>(OnMonsterBlink);
            _eventBus.Unsubscribe<MonsterActionInterruptedEvent>(OnMonsterActionInterrupted);
            _eventBus.Unsubscribe<SquadCaptainBrokenEvent>(OnSquadCaptainBroken);
        }

        public void HideAll()
        {
            VisibleZoneCount = 0;
            for (int i = 0; i < PoolSize; i++)
            {
                if (_slotGos[i] != null && _slotGos[i].activeSelf)
                {
                    _slotGos[i].SetActive(false);
                }
            }
        }

        public void SyncFromSimulation(MonsterHazardZoneSimulation sim, float dt)
        {
            EnsurePoolBuilt();
            if (sim == null || sim.ActiveCount == 0)
            {
                if (VisibleZoneCount > 0) HideAll();
                return;
            }

            _animTime += dt;
            int count = Mathf.Min(sim.ActiveCount, PoolSize);
            VisibleZoneCount = count;

            for (int i = 0; i < count; i++)
            {
                ref readonly var zone = ref sim.GetActiveZone(i);
                var go = _slotGos[i];
                var tf = _slotTfs[i];
                var sr = _slotSrs[i];

                if (!go.activeSelf) go.SetActive(true);
                tf.position = new Vector3(zone.Position.X, zone.Position.Y, 0f);

                float lifeRatio = zone.Duration > 0.01f ? Mathf.Clamp01(zone.Remaining / zone.Duration) : 0f;
                float fade = lifeRatio < 0.25f ? (lifeRatio / 0.25f) : 1.0f;
                float pulse = 1.0f + Mathf.Sin(_animTime * 6.0f + zone.Id) * 0.06f;
                float diameter = zone.Radius * 2.0f * pulse;

                if (zone.Kind == MonsterHazardKind.SummonCircle)
                {
                    sr.sprite = _runeRingSprite;
                    tf.localScale = new Vector3(diameter, diameter * 0.72f, 1f);
                    tf.localRotation = Quaternion.Euler(0f, 0f, _animTime * 120f);
                    sr.color = new Color(0.76f, 0.32f, 1.00f, 0.82f * fade);
                }
                else if (zone.Kind == MonsterHazardKind.MagmaEmber)
                {
                    sr.sprite = _puddleSprite;
                    tf.localScale = new Vector3(diameter, diameter * 0.76f, 1f);
                    tf.localRotation = Quaternion.identity;
                    sr.color = new Color(1.00f, 0.42f, 0.12f, 0.68f * fade);
                }
                else
                {
                    sr.sprite = _puddleSprite;
                    tf.localScale = new Vector3(diameter, diameter * 0.76f, 1f);
                    tf.localRotation = Quaternion.identity;
                    sr.color = new Color(0.32f, 0.90f, 0.28f, 0.56f * fade);
                }
            }

            for (int i = count; i < PoolSize; i++)
            {
                if (_slotGos[i] != null && _slotGos[i].activeSelf) _slotGos[i].SetActive(false);
            }
        }

        private void OnMonsterBlink(MonsterBlinkEvent evt)
        {
            BlinkVisualCount++;
            var violet = new Color(0.76f, 0.34f, 1.0f, 1f);
            FootstepDustPoolView.Instance?.SpawnBurstDust(new Vector3(evt.FromPosition.X, evt.FromPosition.Y, 0f), Vector2.up, violet, count: 4, speed: 1.8f, scale: 0.9f, useSpark: true);
            FootstepDustPoolView.Instance?.SpawnRingPulse(new Vector3(evt.ToPosition.X, evt.ToPosition.Y, 0f), violet, 0.35f, 1.35f, 0.22f);
        }

        private void OnMonsterActionInterrupted(MonsterActionInterruptedEvent evt)
        {
            InterruptVisualCount++;
            var gold = new Color(1.0f, 0.88f, 0.28f, 1f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(new Vector3(evt.Position.X, evt.Position.Y, 0f), gold, 0.45f, 2.0f, 0.28f);
        }

        private void OnSquadCaptainBroken(SquadCaptainBrokenEvent evt)
        {
            CaptainBreakVisualCount++;
            var amber = new Color(1.0f, 0.58f, 0.16f, 1f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(new Vector3(evt.CaptainPosition.X, evt.CaptainPosition.Y, 0f), amber, 0.50f, 2.6f, 0.32f);
        }

        private void EnsurePoolBuilt()
        {
            if (_built) return;
            _built = true;
            EnsureSprites();

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"TacticalHazard_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _puddleSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 6);
                go.SetActive(false);

                _slotGos[i] = go;
                _slotTfs[i] = go.transform;
                _slotSrs[i] = sr;
            }
        }

        private static void EnsureSprites()
        {
            if (_puddleSprite != null) return;
            _puddleSprite = BuildCircleSprite("TacticalHazardPuddle", filled: true);
            _runeRingSprite = BuildCircleSprite("TacticalSummonRing", filled: false);
        }

        private static Sprite BuildCircleSprite(string name, bool filled)
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (filled)
                    {
                        if (r <= 11.5f) px[y * s + x] = new Color(1f, 1f, 1f, 0.88f);
                        else if (r <= 14.5f) px[y * s + x] = new Color(1f, 1f, 1f, 0.45f);
                    }
                    else
                    {
                        if (r >= 11.5f && r <= 14.5f) px[y * s + x] = Color.white;
                        else if (r >= 7.0f && r <= 8.5f) px[y * s + x] = new Color(1f, 1f, 1f, 0.65f);
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }
    }
}
