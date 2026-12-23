using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) pooled finishing-blow Corpse Launch Ghost (24 slots) & Ground Impact Decal (32 slots).
    /// Launches defeated enemy silhouettes along the killing impulse and leaves fading scorch/frost/crack marks.
    /// </summary>
    public sealed class CorpseLaunchAndDecalView : MonoBehaviour
    {
        private sealed class LaunchedCorpse
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public Vector2 Position;
            public Vector2 Velocity;
            public float RotSpeed;
            public float BaseScale;
            public float Elapsed;
            public float Duration;
            public bool HasFlash;
        }

        private sealed class GroundDecal
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
            public bool HasFlash;
        }

        private const int CorpsePoolSize = 24;
        private const int DecalPoolSize = 32;
        private const int MaxCorpsesPerFrame = 6;
        private const int MaxDecalsPerFrame = 6;

        private readonly PooledActiveList<LaunchedCorpse> _corpsePool = new PooledActiveList<LaunchedCorpse>(CorpsePoolSize);
        private readonly PooledActiveList<GroundDecal> _decalPool = new PooledActiveList<GroundDecal>(DecalPoolSize);
        private EventBus _eventBus;
        private static Sprite _decalSprite;
        private int _lastSpawnFrame = -1;
        private int _corpsesThisFrame;
        private int _decalsThisFrame;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            if (_decalSprite == null) _decalSprite = CreateGroundDecalSprite();

            _corpsePool.Prewarm(CorpsePoolSize, CreateCorpseSlot);
            _decalPool.Prewarm(DecalPoolSize, CreateDecalSlot);
            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        private LaunchedCorpse CreateCorpseSlot(int index)
        {
            var go = new GameObject($"CorpseGhost_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            HitFlashMaterialHelper.ApplyHitFlashMaterial(sr);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.ActorsId, -5);
            go.SetActive(false);

            return new LaunchedCorpse { Go = go, Tf = go.transform, Sr = sr };
        }

        private GroundDecal CreateDecalSlot(int index)
        {
            var go = new GameObject($"ImpactDecal_{index + 1}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _decalSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 2);
            go.SetActive(false);

            return new GroundDecal { Go = go, Tf = go.transform, Sr = sr };
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            if (!GameJuiceRuntime.ActiveConfig.EnableCorpseLaunchAndDecal) return;

            int frame = Time.frameCount;
            if (_lastSpawnFrame != frame)
            {
                _lastSpawnFrame = frame;
                _corpsesThisFrame = 0;
                _decalsThisFrame = 0;
            }

            bool priority = evt.IsBoss || evt.IsElite;
            Vector2 pos = new Vector2(evt.Position.X, evt.Position.Y);
            if (priority || _corpsesThisFrame < MaxCorpsesPerFrame)
            {
                _corpsesThisFrame++;
                SpawnCorpseGhost(evt, pos);
            }
            if (priority || _decalsThisFrame < MaxDecalsPerFrame)
            {
                _decalsThisFrame++;
                SpawnGroundDecal(evt, pos);
            }
        }

        private void SpawnCorpseGhost(MonsterDiedEvent evt, Vector2 pos)
        {
            var slot = _corpsePool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            float baseScale = MonsterVisualPresetHelper.ApplyMonsterSpriteAndShadow(evt.MonsterType, slot.Sr, null);
            var mCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Monsters;
            if (mCfg != null) baseScale *= mCfg.GetVisualScale(evt.MonsterType);

            Vector2 dir = new Vector2(evt.DeathImpulseDir.X, evt.DeathImpulseDir.Y);
            if (dir.sqrMagnitude < 0.001f)
            {
                float randRad = Random.Range(0f, Mathf.PI * 2f);
                dir = new Vector2(Mathf.Cos(randRad), Mathf.Sin(randRad));
            }
            else
            {
                dir.Normalize();
            }

            float speed = evt.WasCriticalKill ? Random.Range(7.5f, 10.5f) : Random.Range(4.8f, 7.2f);
            if (evt.IsBoss) speed *= 0.45f;

            slot.Position = pos;
            slot.Velocity = dir * speed;
            slot.RotSpeed = (dir.x >= 0f ? -1f : 1f) * Random.Range(320f, 540f);
            slot.BaseScale = baseScale;
            slot.Elapsed = 0f;
            slot.Duration = evt.IsBoss ? 0.36f : 0.21f;

            slot.Tf.position = new Vector3(pos.x, pos.y, 0f);
            slot.Tf.rotation = Quaternion.identity;
            slot.Tf.localScale = Vector3.one * baseScale;
            slot.Sr.color = Color.white;
            HitFlashMaterialHelper.ApplyPresetFlash(slot.Sr, HitFlashPreset.White);
            slot.HasFlash = true;
            SortingLayerHelper.ApplyActorYSort(slot.Sr, pos.y, -2);
            slot.Go.SetActive(true);
        }

        private void SpawnGroundDecal(MonsterDiedEvent evt, Vector2 pos)
        {
            var decal = _decalPool.Acquire(recycleOldestWhenFull: true);
            if (decal == null) return;

            Color col;
            if (evt.WasBurning) col = new Color(0.18f, 0.08f, 0.04f, 0.58f);
            else if (evt.WasChilled) col = new Color(0.55f, 0.90f, 1.0f, 0.45f);
            else if (evt.WasShocked) col = new Color(0.28f, 0.22f, 0.48f, 0.52f);
            else col = new Color(0.12f, 0.11f, 0.14f, 0.42f);

            float scale = evt.IsBoss ? 2.8f : (evt.IsElite ? 1.55f : 0.95f);
            decal.BaseColor = col;
            decal.Elapsed = 0f;
            decal.Duration = evt.IsBoss ? 3.0f : 1.8f;

            decal.Tf.position = new Vector3(pos.x, pos.y - 0.18f, 0f);
            decal.Tf.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            decal.Tf.localScale = new Vector3(scale, scale * 0.65f, 1f);
            decal.Sr.color = col;
            decal.Go.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float drag = Mathf.Exp(-8.0f * dt);
            for (int i = _corpsePool.ActiveCount - 1; i >= 0; i--)
            {
                var c = _corpsePool[i];
                c.Elapsed += dt;
                if (c.Elapsed >= c.Duration)
                {
                    if (c.HasFlash)
                    {
                        HitFlashMaterialHelper.ClearPresetFlash(c.Sr);
                        c.HasFlash = false;
                    }
                    c.Go.SetActive(false);
                    _corpsePool.ReleaseAt(i);
                    continue;
                }

                float t = c.Elapsed / c.Duration;
                c.Velocity *= drag;
                c.Position += c.Velocity * dt;
                c.Tf.position = new Vector3(c.Position.x, c.Position.y, 0f);
                c.Tf.Rotate(0f, 0f, c.RotSpeed * dt);

                float scaleX = c.BaseScale * Mathf.Lerp(1.18f, 0.52f, t);
                float scaleY = c.BaseScale * Mathf.Lerp(0.84f, 0.38f, t);
                c.Tf.localScale = new Vector3(scaleX, scaleY, 1f);

                if (t >= 0.35f && c.HasFlash)
                {
                    HitFlashMaterialHelper.ClearPresetFlash(c.Sr);
                    c.HasFlash = false;
                }
                Color col = Color.white;
                col.a = Mathf.Clamp01(1f - t * t);
                c.Sr.color = col;
            }

            for (int i = _decalPool.ActiveCount - 1; i >= 0; i--)
            {
                var d = _decalPool[i];
                d.Elapsed += dt;
                if (d.Elapsed >= d.Duration)
                {
                    d.Go.SetActive(false);
                    _decalPool.ReleaseAt(i);
                    continue;
                }

                float t = d.Elapsed / d.Duration;
                Color col = d.BaseColor;
                col.a = t < 0.55f ? d.BaseColor.a : Mathf.Lerp(d.BaseColor.a, 0f, (t - 0.55f) / 0.45f);
                d.Sr.color = col;
            }
        }

        private static Sprite CreateGroundDecalSprite()
        {
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] pixels = new Color[size * size];
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float maxR = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float jag = 1.0f + 0.22f * Mathf.Sin(ang * 5f) + 0.14f * Mathf.Cos(ang * 9f);
                    float norm = dist / (maxR * jag);
                    if (norm < 1.0f)
                    {
                        float alpha = Mathf.Clamp01((1.0f - norm) * 1.4f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
