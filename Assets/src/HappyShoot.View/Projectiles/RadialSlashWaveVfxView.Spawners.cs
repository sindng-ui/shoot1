using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Cameras;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    public sealed partial class RadialSlashWaveVfxView
    {
        private RuptureWaveVisual CreateRuptureVisual(int idx, Sprite waveSprite, Sprite chunkSprite, Sprite rockSprite)
        {
            var rootGo = new GameObject($"UpheavalWave_{idx}");
            rootGo.transform.SetParent(transform, false);

            var waveGo = new GameObject("ShockwaveCrest");
            waveGo.transform.SetParent(rootGo.transform, false);
            var waveSr = waveGo.AddComponent<SpriteRenderer>();
            waveSr.sprite = waveSprite;
            SortingLayerHelper.ApplyLayer(waveSr, SortingLayerHelper.VfxProjectilesId, 16);

            var fx = new RuptureWaveVisual
            {
                GameObject = rootGo,
                Transform = rootGo.transform,
                WaveRenderer = waveSr,
                WaveTransform = waveGo.transform
            };

            for (int c = 0; c < 2; c++)
            {
                var chunkGo = new GameObject($"EarthChunk_{c}");
                chunkGo.transform.SetParent(rootGo.transform, false);
                var chunkSr = chunkGo.AddComponent<SpriteRenderer>();
                chunkSr.sprite = chunkSprite;
                SortingLayerHelper.ApplyLayer(chunkSr, SortingLayerHelper.GroundDecalId, 8);
                fx.Chunks.Add(new StompChunkVisual { GameObject = chunkGo, Transform = chunkGo.transform, Renderer = chunkSr });
            }

            for (int d = 0; d < 8; d++)
            {
                var rockGo = new GameObject($"Debris_{d}");
                rockGo.transform.SetParent(rootGo.transform, false);
                rockGo.transform.localScale = Vector3.one * Random.Range(0.09f, 0.16f);
                var rockSr = rockGo.AddComponent<SpriteRenderer>();
                rockSr.sprite = rockSprite;
                SortingLayerHelper.ApplyLayer(rockSr, SortingLayerHelper.VfxProjectilesId, 17);
                rockGo.SetActive(false);
                fx.Debris.Add(new StompDebrisVisual { Transform = rockGo.transform, Renderer = rockSr });
            }

            rootGo.SetActive(false);
            return fx;
        }

        private WhirlwindVisual CreateWhirlwindVisual(int idx, Sprite bladeSprite, Sprite sparkSprite)
        {
            var rootGo = new GameObject($"Whirlwind_{idx}");
            rootGo.transform.SetParent(transform, false);
            var sr = rootGo.AddComponent<SpriteRenderer>();
            sr.sprite = bladeSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 26);
            rootGo.SetActive(false);

            var fx = new WhirlwindVisual { GameObject = rootGo, Transform = rootGo.transform, Renderer = sr, RotationSpeed = 1080f };
            for (int s = 0; s < 8; s++)
            {
                var spGo = new GameObject($"WindSpark_{s}");
                spGo.transform.SetParent(rootGo.transform, false);
                spGo.transform.localScale = new Vector3(0.35f, 0.08f, 1f);
                var spSr = spGo.AddComponent<SpriteRenderer>();
                spSr.sprite = sparkSprite;
                SortingLayerHelper.ApplyLayer(spSr, SortingLayerHelper.VfxProjectilesId, 27);
                spGo.SetActive(false);
                fx.Sparks.Add(new WhirlwindSparkVisual { Transform = spGo.transform, Renderer = spSr });
            }
            return fx;
        }

        private void OnGroundStompExecuted(GroundStompExecutedEvent evt)
        {
            if (evt.StepPositions == null || evt.StepPositions.Length == 0)
            {
                SpawnRuptureVisual(new Vector2(evt.Origin.X, evt.Origin.Y), Vector2.right, evt.StepRadius, isEarthshaker: false);
                return;
            }

            Vector2 mainDir = new Vector2(evt.MainDirection.X, evt.MainDirection.Y);
            if (mainDir.sqrMagnitude < 0.001f) mainDir = Vector2.right;
            int lineCount = Mathf.Max(1, evt.LineCount);
            int stepsPerLine = evt.StepPositions.Length / lineCount;

            for (int i = 0; i < evt.StepPositions.Length; i++)
            {
                int stepIdx = stepsPerLine > 0 ? (i % stepsPerLine) : i;
                _pendingRuptures.Add(new PendingRuptureWave
                {
                    Position = new Vector2(evt.StepPositions[i].X, evt.StepPositions[i].Y),
                    ForwardDir = mainDir,
                    Radius = evt.StepRadius,
                    DelayTimer = stepIdx * 0.030f,
                    IsEarthshaker = false
                });
            }
        }

        private void OnEarthshakerExecuted(EarthshakerExecutedEvent evt)
        {
            Vector2 center = new Vector2(evt.CenterPosition.X, evt.CenterPosition.Y);
            SpawnRuptureVisual(center, Vector2.up, evt.Radius, isEarthshaker: true);

            Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int d = 0; d < dirs.Length; d++)
            {
                for (int s = 1; s <= 4; s++)
                {
                    _pendingRuptures.Add(new PendingRuptureWave
                    {
                        Position = center + dirs[d] * (s * 1.1f),
                        ForwardDir = dirs[d],
                        Radius = evt.Radius * 0.7f,
                        DelayTimer = s * 0.038f,
                        IsEarthshaker = true
                    });
                }
            }
        }

        private void SpawnRuptureVisual(Vector2 position, Vector2 forwardDir, float radius, bool isEarthshaker)
        {
            var sh = isEarthshaker ? SkillVfxSpecCatalog.EarthshakerShake : SkillVfxSpecCatalog.GroundStompShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
            CameraFollowView.Instance?.TriggerDirectionalKick(forwardDir, isEarthshaker ? 0.16f : 0.12f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, isEarthshaker ? 0.05f : 0.038f, 0.12f);

            var fx = _rupturePool.Acquire(recycleOldestWhenFull: true);
            if (fx == null) return;

            float forwardAngle = Mathf.Atan2(forwardDir.y, forwardDir.x) * Mathf.Rad2Deg;
            fx.Transform.position = position;
            fx.Timer = 0f;
            fx.Duration = 0.32f;

            float waveScale = (radius / 0.70f) * 1.15f;
            fx.WaveTargetScale = new Vector3(waveScale * 1.15f, waveScale * 1.05f, 1f);
            fx.WaveTransform.localScale = fx.WaveTargetScale * 0.5f;
            fx.WaveTransform.rotation = Quaternion.Euler(0f, 0f, forwardAngle);
            fx.WaveRenderer.color = Color.white;

            Vector2 perp = new Vector2(-forwardDir.y, forwardDir.x);
            for (int c = 0; c < fx.Chunks.Count; c++)
            {
                var chunk = fx.Chunks[c];
                chunk.GameObject.SetActive(true);
                float flankOffset = (c == 0 ? -0.38f : 0.38f) * (radius / 0.70f);
                chunk.Transform.localPosition = (Vector3)(perp * flankOffset);
                chunk.Transform.rotation = Quaternion.Euler(0f, 0f, forwardAngle + (c == 0 ? -25f : 25f));
                float cScale = Random.Range(0.60f, 0.85f) * (radius / 0.70f);
                chunk.TargetScale = new Vector3(cScale, cScale * 0.9f, 1f);
                chunk.Transform.localScale = Vector3.zero;
                chunk.Renderer.color = Color.white;
            }

            for (int d = 0; d < fx.Debris.Count; d++)
            {
                var debris = fx.Debris[d];
                debris.IsActive = true;
                debris.Transform.localPosition = Vector3.zero;
                debris.MaxLifetime = Random.Range(0.18f, 0.28f);
                debris.Lifetime = debris.MaxLifetime;
                debris.Gravity = Random.Range(22.0f, 32.0f);
                float sprayRad = (Random.Range(-35f, 35f) + forwardAngle) * Mathf.Deg2Rad;
                float spd = Random.Range(3.5f, 6.0f);
                debris.Velocity = new Vector3(Mathf.Cos(sprayRad) * spd, Mathf.Sin(sprayRad) * spd + Random.Range(1.5f, 3.5f), 0f);
                debris.Renderer.color = (d % 2 == 0) ? new Color(1.0f, 0.85f, 0.30f, 1f) : new Color(0.36f, 0.18f, 0.08f, 1f);
                debris.Transform.gameObject.SetActive(true);
            }

            fx.GameObject.SetActive(true);
        }

        private void OnWhirlwindExecuted(WhirlwindExecutedEvent evt) =>
            SpawnWhirlwindVisual(new Vector2(evt.CenterPosition.X, evt.CenterPosition.Y), evt.Radius * 2.0f, isTempest: false);

        private void OnTempestWhirlwindExecuted(TempestWhirlwindExecutedEvent evt) =>
            SpawnWhirlwindVisual(new Vector2(evt.CenterPosition.X, evt.CenterPosition.Y), evt.Radius * 2.0f, isTempest: true);

        private void SpawnWhirlwindVisual(Vector2 position, float diameter, bool isTempest)
        {
            var sh = isTempest ? SkillVfxSpecCatalog.TempestWhirlwindShake : SkillVfxSpecCatalog.WhirlwindShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);

            var fx = _whirlwindPool.Acquire(recycleOldestWhenFull: true);
            if (fx == null) return;

            fx.Transform.position = position;
            fx.TargetScale = Mathf.Max(0.5f, diameter / 8.0f);
            fx.Timer = 0f;
            fx.Duration = 0.28f;
            fx.Transform.localScale = Vector3.zero;
            fx.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            fx.Renderer.color = new Color(1f, 1f, 1f, SkillVfxOpacityHelper.Apply(1f));

            for (int s = 0; s < fx.Sparks.Count; s++)
            {
                var sp = fx.Sparks[s];
                sp.IsActive = true;
                sp.Transform.localPosition = Vector3.zero;
                sp.MaxLifetime = Random.Range(0.18f, 0.26f);
                sp.Lifetime = sp.MaxLifetime;
                float angle = (s * (360f / fx.Sparks.Count) + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                float spd = Random.Range(5.0f, 8.5f);
                sp.Velocity = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd, 0f);
                sp.Transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                sp.Renderer.color = (s % 2 == 0) ? new Color(0.85f, 0.98f, 1.0f, 1f) : new Color(0.30f, 0.80f, 1.0f, 1f);
                sp.Transform.gameObject.SetActive(true);
            }

            fx.GameObject.SetActive(true);
        }

        private void OnBloodEaterExecuted(BloodEaterExecutedEvent evt)
        {
            var sh = SkillVfxSpecCatalog.BloodEaterShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);

            if (evt.HitPositions == null || evt.HitPositions.Count == 0 || _playerTransform == null) return;
            int maxOrbs = Mathf.Min(evt.HitPositions.Count * 2, 24);
            int spawned = 0;

            for (int h = 0; h < evt.HitPositions.Count && spawned < maxOrbs; h++)
            {
                Vector2 hitPos = new Vector2(evt.HitPositions[h].X, evt.HitPositions[h].Y);
                int orbsForEnemy = (h % 2 == 0) ? 2 : 1;
                for (int o = 0; o < orbsForEnemy && spawned < maxOrbs; o++)
                {
                    var orb = _bloodOrbPool.Acquire();
                    if (orb == null) break;
                    orb.StartPos = hitPos + Random.insideUnitCircle * 0.25f;
                    orb.TargetTransform = _playerTransform;
                    orb.Elapsed = 0f;
                    orb.Duration = Random.Range(0.28f, 0.42f);
                    Vector2 toPlayer = (Vector2)_playerTransform.position - hitPos;
                    Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x).normalized;
                    orb.CurveControl = hitPos + (toPlayer * 0.5f) + (perp * Random.Range(-1.8f, 1.8f));
                    orb.Root.transform.position = orb.StartPos;
                    orb.Root.transform.localScale = Vector3.one * Random.Range(0.9f, 1.35f);
                    orb.Renderer.color = new Color(1.0f, 0.15f, 0.25f, 1.0f);
                    orb.Root.SetActive(true);
                    spawned++;
                }
                SpawnBloodBurst(hitPos, isAbsorption: false);
            }
        }

        private void SpawnBloodBurst(Vector2 pos, bool isAbsorption)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = _bloodParticlePool.Acquire();
                if (p == null) break;
                p.Position = pos;
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float spd = isAbsorption ? Random.Range(1.5f, 3.5f) : Random.Range(3.5f, 7.0f);
                p.Velocity = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd);
                p.Elapsed = 0f;
                p.Lifetime = isAbsorption ? Random.Range(0.15f, 0.25f) : Random.Range(0.18f, 0.30f);
                p.Root.transform.position = pos;
                p.Root.transform.localScale = Vector3.one * (isAbsorption ? 0.7f : Random.Range(0.5f, 0.9f));
                p.Renderer.color = isAbsorption ? new Color(1.0f, 0.45f, 0.60f, 1.0f) : new Color(0.95f, 0.10f, 0.20f, 1.0f);
                p.Root.SetActive(true);
            }
        }

        private void OnFrostNovaExecuted(FrostNovaExecutedEvent e)
        {
            var fnCfg = Config.SkillConfigRepository.Instance?.GetConfig()?.FrostNova;
            float dur = (fnCfg != null && fnCfg.HitEffectDuration > 0.01f) ? fnCfg.HitEffectDuration : 0.40f;
            float opacity = (fnCfg != null && fnCfg.HitEffectOpacity > 0.01f) ? fnCfg.HitEffectOpacity : 0.95f;

            var item = _novaPool.Acquire(recycleOldestWhenFull: true);
            if (item != null)
            {
                item.Timer = dur;
                item.Duration = dur;
                item.MaxOpacity = opacity;
                item.TargetScale = e.Radius * 2.0f;
                item.Transform.position = new Vector3(e.CenterPosition.X, e.CenterPosition.Y, 0f);
                item.Transform.rotation = Quaternion.identity;
                item.Transform.localScale = Vector3.zero;
                item.Renderer.color = new Color(0.4f, 0.9f, 1.0f, SkillVfxOpacityHelper.Apply(opacity));
                item.GameObject.SetActive(true);
            }
            var sh = SkillVfxSpecCatalog.FrostNovaShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void OnBlizzardNovaExecuted(BlizzardNovaExecutedEvent e)
        {
            for (int w = 0; w < 2; w++)
            {
                var item = _novaPool.Acquire(recycleOldestWhenFull: true);
                if (item == null) break;
                item.Timer = 0.46f + w * 0.08f;
                item.Duration = item.Timer;
                item.MaxOpacity = 1.0f;
                item.TargetScale = e.Radius * (2.0f + w * 0.25f);
                item.Transform.position = new Vector3(e.CenterPosition.X, e.CenterPosition.Y, 0f);
                item.Transform.rotation = (w == 0) ? Quaternion.identity : Quaternion.Euler(0f, 0f, 22.5f);
                item.Transform.localScale = Vector3.zero;
                item.Renderer.color = (w == 0) ? new Color(0.3f, 0.9f, 1.0f, 1.0f) : new Color(0.7f, 1.0f, 1.0f, 0.85f);
                item.GameObject.SetActive(true);
            }

            Vector2 origin = new Vector2(e.CenterPosition.X, e.CenterPosition.Y);
            for (int s = 0; s < e.ShardCount; s++)
            {
                var shard = _iceShardPool.Acquire();
                if (shard == null) break;
                shard.Transform.position = origin;
                shard.Transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
                shard.Timer = 0f;
                shard.Lifetime = 0.48f;
                float angle = (s * (360f / Mathf.Max(1, e.ShardCount)) + Random.Range(-5f, 5f)) * Mathf.Deg2Rad;
                shard.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(7.0f, 10.5f);
                shard.RotSpeed = Random.Range(-500f, 500f);
                shard.Renderer.color = new Color(0.95f, 1.0f, 1.0f, 1.0f);
                shard.GameObject.SetActive(true);
            }

            var sh = SkillVfxSpecCatalog.BlizzardNovaShake;
            CameraFollowView.Instance?.TriggerShake(sh.Key, sh.Duration, sh.Intensity, sh.IsHeavy);
        }

        private void OnMonsterShattered(MonsterShatteredEvent e)
        {
            Vector2 origin = new Vector2(e.Position.X, e.Position.Y);
            for (int s = 0; s < 8; s++)
            {
                var shard = _iceShardPool.Acquire();
                if (shard == null) break;
                shard.Transform.position = origin;
                shard.Transform.localScale = Vector3.one * Random.Range(0.45f, 0.65f);
                shard.Timer = 0f;
                shard.Lifetime = Random.Range(0.35f, 0.55f);
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                shard.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(3.5f, 8.0f);
                shard.RotSpeed = Random.Range(-400f, 400f);
                shard.Renderer.color = new Color(0.92f, 0.98f, 1.0f, 1.0f);
                shard.GameObject.SetActive(true);
            }
        }
    }
}
