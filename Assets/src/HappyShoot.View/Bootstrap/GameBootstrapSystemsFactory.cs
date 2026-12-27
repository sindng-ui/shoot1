using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Audio;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Config;
using HappyShoot.View.Effects;
using HappyShoot.View.Gems;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bootstrap
{
    public sealed class BootstrappedSystems
    {
        public Camera MainCamera;
        public CameraFollowView CamFollow;
        public PlayerView PlayerView;
        public PlayerDashController DashController;
        public MonsterSpawnerView SpawnerView;
        public ProjectileManagerView ProjManagerView;
        public EnemyProjectileManagerView EnemyProjManagerView;
        public BlizzardManagerView BlizzardSkillView;
        public GlacialCataclysmManagerView GlacialCataclysmView;
        public GemManagerView GemManagerView;
        public SoundManagerView SoundView;
    }

    /// <summary>
    /// Creates core scene camera, player, combat managers, VFX pools, and audio systems during boot.
    /// </summary>
    public static class GameBootstrapSystemsFactory
    {
        public static BootstrappedSystems CreateCoreSystems(CharacterClassType selectedClass)
        {
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                mainCam = camGo.AddComponent<Camera>();
                mainCam.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 9.0f;
            mainCam.allowHDR = false;
            mainCam.allowMSAA = false;
            mainCam.backgroundColor = new Color(0.12f, 0.14f, 0.18f, 1.0f);

            var bgGo = new GameObject("BackgroundManager");
            var bgManager = bgGo.AddComponent<BackgroundManager>();
            bgManager.Initialize(mainCam);

            var playerGo = new GameObject("Player");
            var playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.enabled = false;
            playerGo.transform.localScale = Vector3.one * 0.9f;

            var playerView = playerGo.AddComponent<PlayerView>();
            var dashController = playerGo.AddComponent<PlayerDashController>();
            dashController.Initialize(playerView, SkillConfigRepository.Instance.GetConfig()?.Dash);
            var playerInputHandler = playerGo.AddComponent<PlayerInputHandler>();
            playerInputHandler.SetDashController(dashController);

            var dashIndicatorGo = new GameObject("PlayerDashChargeIndicator");
            var dashIndicator = dashIndicatorGo.AddComponent<PlayerDashChargeIndicatorView>();
            dashIndicator.Initialize(playerGo.transform, dashController.MaxCharges, dashController.CurrentCharges);
            dashController.SetIndicatorView(dashIndicator);

            Debug.Log($"[GameBootstrap] Spawned Hero Class: {selectedClass}");

            var camFollow = mainCam.GetComponent<CameraFollowView>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<CameraFollowView>();
            camFollow.SetTarget(playerGo.transform);

            new GameObject("HitStopManager").AddComponent<HitStopManager>();

            var spawnerView = new GameObject("MonsterSpawner").AddComponent<MonsterSpawnerView>();
            spawnerView.Initialize(playerView);

            var projManagerView = new GameObject("ProjectileManager").AddComponent<ProjectileManagerView>();
            projManagerView.Initialize(playerView.EventBus);

            var enemyProjManagerView = new GameObject("EnemyProjectileManager").AddComponent<EnemyProjectileManagerView>();
            enemyProjManagerView.Initialize(playerView);
            spawnerView.SetEnemyProjectileManager(enemyProjManagerView);
            dashController.SetEnemyProjectileManager(enemyProjManagerView);

            new GameObject("GroundStompManager").AddComponent<GroundStompManagerView>().Initialize(playerView.EventBus);
            new GameObject("WhirlwindManager").AddComponent<WhirlwindManagerView>().Initialize(playerView.EventBus);
            new GameObject("ArrowRainManager").AddComponent<ArrowRainManagerView>().Initialize(playerView.EventBus, spawnerView, playerView);
            new GameObject("MagicSkillManager").AddComponent<MagicSkillManagerView>().Initialize(playerView.EventBus);
            new GameObject("FireballSkillManager").AddComponent<FireballSkillManagerView>().Initialize(playerView.EventBus, spawnerView, playerView);

            var blizzardSkillView = new GameObject("BlizzardManager").AddComponent<BlizzardManagerView>();
            blizzardSkillView.Initialize(playerView.EventBus, spawnerView, playerView);

            var glacialCataclysmView = new GameObject("GlacialCataclysmManager").AddComponent<GlacialCataclysmManagerView>();
            glacialCataclysmView.Initialize(playerView.EventBus, spawnerView, playerView);

            new GameObject("MeteorStrikeManager").AddComponent<MeteorStrikeManagerView>().Initialize(playerView.EventBus, spawnerView, playerView);
            new GameObject("BloodEaterManager").AddComponent<BloodEaterManagerView>().Initialize(playerView.EventBus, playerView.transform);
            new GameObject("StormBowManager").AddComponent<StormBowManagerView>().Initialize(playerView.EventBus, spawnerView);
            new GameObject("WindGlaiveManager").AddComponent<WindGlaiveManagerView>().Initialize(playerView, playerView.EventBus, spawnerView);

            var gemManagerView = new GameObject("GemManager").AddComponent<GemManagerView>();
            gemManagerView.Initialize(playerView.EventBus, playerView);

            new GameObject("GemStoneManager").AddComponent<GemStoneManagerView>().Initialize(gemManagerView.DomainManager);
            var initialCfg = SkillConfigRepository.Instance.GetConfig();
            if (initialCfg != null)
            {
                if (initialCfg.GameJuice == null) initialCfg.GameJuice = new Domain.Combat.GameJuiceConfigData();
                Domain.Combat.GameJuiceRuntime.ActiveConfig = initialCfg.GameJuice;

                if (initialCfg.CharacterMotion == null) initialCfg.CharacterMotion = new Domain.Combat.CharacterMotionConfigData();
                Domain.Combat.CharacterMotionRuntime.ActiveConfig = initialCfg.CharacterMotion;
            }
            Domain.Settings.GameSettings.ApplyPerformancePresetToRuntime(
                Domain.Settings.GameSettings.PerformancePreset,
                Domain.Combat.GameJuiceRuntime.ActiveConfig,
                Domain.Combat.CharacterMotionRuntime.ActiveConfig);

            new GameObject("DamageTextManager").AddComponent<DamageTextManagerView>().Initialize(playerView.EventBus);
            new GameObject("SlashHitVfxManager").AddComponent<SlashHitVfxManagerView>().Initialize(playerView.EventBus);
            new GameObject("CriticalHitVfxManager").AddComponent<CriticalHitVfxManagerView>().Initialize(playerView.EventBus);
            new GameObject("ImpactCutLineVfxManager").AddComponent<ImpactCutLineVfxView>().Initialize(playerView.EventBus);
            new GameObject("HitImpactParticleManager").AddComponent<HitImpactParticleManagerView>().Initialize(playerView.EventBus);
            new GameObject("CorpseLaunchAndDecalManager").AddComponent<CorpseLaunchAndDecalView>().Initialize(playerView.EventBus);
            new GameObject("MuzzleAndTracerVfxManager").AddComponent<MuzzleAndTracerVfxView>().Initialize(playerView.EventBus);
            new GameObject("ShockwaveDistortionManager").AddComponent<ShockwaveDistortionManagerView>().Initialize(playerView.EventBus, mainCam);
            new GameObject("AttackTelegraphManager").AddComponent<AttackTelegraphManagerView>().Initialize(playerView.EventBus);
            new GameObject("FootstepDustPool").AddComponent<FootstepDustPoolView>().Initialize();

            var soundView = new GameObject("SoundManager").AddComponent<SoundManagerView>();
            soundView.Initialize(playerView.EventBus);
            soundView.BindPlayer(playerView.Entity);

            new GameObject("AimReticle").AddComponent<AimReticleView>().Initialize();
            new GameObject("MonsterDeathFxManager").AddComponent<MonsterDeathFxManagerView>().Initialize(playerView.EventBus);

            playerView.SetExternalSystems(spawnerView, projManagerView);

            return new BootstrappedSystems
            {
                MainCamera = mainCam,
                CamFollow = camFollow,
                PlayerView = playerView,
                DashController = dashController,
                SpawnerView = spawnerView,
                ProjManagerView = projManagerView,
                EnemyProjManagerView = enemyProjManagerView,
                BlizzardSkillView = blizzardSkillView,
                GlacialCataclysmView = glacialCataclysmView,
                GemManagerView = gemManagerView,
                SoundView = soundView
            };
        }
    }
}
