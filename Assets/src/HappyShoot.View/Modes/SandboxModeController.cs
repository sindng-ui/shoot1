using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Dedicated IGameModeController for Balance Sandbox / Skill Testing Mode.
    /// Suppresses automatic wave spawning, spawns training dummies, and toggles SkillTuningUiView cleanly on Enter/Exit.
    /// </summary>
    public sealed class SandboxModeController : MonoBehaviour, IGameModeController
    {
        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private SkillTuningUiView _skillTuningView;
#endif

        public GamePlayMode ModeId => GamePlayMode.Sandbox;
        public GameAct DefaultAct => GameAct.Act1;
        public bool IsModeActive { get; private set; }

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , SkillTuningUiView skillTuningView = null
#endif
        )
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _skillTuningView = skillTuningView;
#endif
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            IsModeActive = true;
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = true;
                Vector2D center = _playerView?.Entity != null ? _playerView.Entity.Position : Vector2D.Zero;
                _spawnerView.SpawnTrainingDummies(center, 5);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _skillTuningView?.Show();
#endif
        }

        public void Tick(float dt)
        {
            // Training dummies stay static; player tests skills and tuning controls freely.
        }

        public void Exit()
        {
            IsModeActive = false;
            if (_spawnerView != null)
            {
                _spawnerView.IsSpawningSuppressed = false;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _skillTuningView?.Hide();
#endif
        }

        public void ResetForNewRun()
        {
            IsModeActive = false;
        }
    }
}
