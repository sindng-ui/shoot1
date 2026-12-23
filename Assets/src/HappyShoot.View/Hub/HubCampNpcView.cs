using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Companion;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Displays the two non-leader expedition heroes resting beside the central campfire using HeroCharacterRigView
    /// and periodic friendly Korean banter via CompanionSpeechBubbleView. Strictly 0-GC in Update().
    /// </summary>
    public sealed class HubCampNpcView : MonoBehaviour
    {
        private sealed class CampSlot
        {
            public GameObject Root;
            public HeroCharacterRigView Rig;
            public CompanionSpeechBubbleView Bubble;
            public CharacterClassType ClassType;
            public bool IsUnlocked;
            public Vector3 SeatPos;
        }

        private static readonly string[] WizardLines =
        {
            "별빛이 오늘따라 유난히 맑아!",
            "대장간에서 룬을 각인하면 훨씬 강해져!",
            "남동쪽 훈련장에서 새 마법을 시험해볼래?"
        };

        private static readonly string[] WarriorLines =
        {
            "방패 준비 끝! 언제든 출격하자!",
            "1·2·3 키로 나를 선봉에 세울 수 있어!",
            "북쪽 포탈 너머가 심상치 않군!"
        };

        private static readonly string[] RangerLines =
        {
            "화살 촉은 완벽하게 갈아뒀어!",
            "보급 마차에서 원정대 강화를 확인해봐!",
            "훈련장 허수아비로 화력을 재볼까?"
        };

        private readonly CampSlot[] _slots = new CampSlot[2];
        private Transform _playerTransform;
        private float _banterTimer = 3.5f;
        private int _banterIndex;

        public void Initialize(Transform parent, Transform playerTransform)
        {
            _playerTransform = playerTransform;
            transform.SetParent(parent, false);

            Vector3[] seats =
            {
                new Vector3(-1.55f, 0.25f, 0f),
                new Vector3(1.55f, 0.20f, 0f)
            };

            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"CampHeroSlot_{i}");
                go.transform.SetParent(transform, false);
                go.transform.position = seats[i];
                go.transform.localScale = Vector3.one * 0.9f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.enabled = false;

                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(i == 0 ? CharacterClassType.Warrior : CharacterClassType.Ranger, isPlayer: false);

                var bubbleGo = new GameObject("CampSpeechBubble");
                var bubble = bubbleGo.AddComponent<CompanionSpeechBubbleView>();
                bubble.Initialize(go.transform);

                _slots[i] = new CampSlot
                {
                    Root = go,
                    Rig = rig,
                    Bubble = bubble,
                    SeatPos = seats[i]
                };
            }
        }

        public void SyncForLeader(CharacterClassType activeLeader, bool warriorUnlocked, bool rangerUnlocked)
        {
            CharacterClassType first, second;
            switch (activeLeader)
            {
                case CharacterClassType.Warrior:
                    first = CharacterClassType.Wizard;
                    second = CharacterClassType.Ranger;
                    break;
                case CharacterClassType.Ranger:
                    first = CharacterClassType.Wizard;
                    second = CharacterClassType.Warrior;
                    break;
                default:
                    first = CharacterClassType.Warrior;
                    second = CharacterClassType.Ranger;
                    break;
            }

            ApplySlot(0, first, IsClassUnlocked(first, warriorUnlocked, rangerUnlocked));
            ApplySlot(1, second, IsClassUnlocked(second, warriorUnlocked, rangerUnlocked));
        }

        public void TriggerLeaderSwapCheer()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i]?.Rig?.TriggerHappyExpression(1.2f);
            }
        }

        private void ApplySlot(int index, CharacterClassType classType, bool unlocked)
        {
            var slot = _slots[index];
            if (slot == null || slot.Rig == null) return;

            slot.ClassType = classType;
            slot.IsUnlocked = unlocked;
            slot.Rig.SetClassType(classType);
            slot.Rig.SetBodyTint(unlocked ? Color.white : new Color(0.68f, 0.72f, 0.84f, 0.85f));
            slot.Rig.SetHealthRatio(1.0f);

            var cfg = Config.SkillConfigRepository.Instance.GetConfig()?.CharacterScale;
            if (cfg != null)
            {
                float mul = classType == CharacterClassType.Warrior
                    ? cfg.WarriorScale
                    : (classType == CharacterClassType.Ranger ? cfg.RangerScale : cfg.WizardScale);
                slot.Rig.ApplyCharacterScale(mul);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.Rig == null) continue;

                Vector2 lookDir = Vector2.down;
                if (_playerTransform != null)
                {
                    Vector2 delta = _playerTransform.position - slot.Root.transform.position;
                    if (delta.sqrMagnitude > 0.04f && delta.sqrMagnitude < 36f)
                    {
                        lookDir = delta.normalized;
                    }
                }

                bool facingLeft = lookDir.x < -0.08f;
                var viewDir = lookDir.y > 0.35f
                    ? HeroSpriteHelper.ViewDirection.BackDiagonal
                    : (lookDir.y < -0.35f ? HeroSpriteHelper.ViewDirection.Front : HeroSpriteHelper.ViewDirection.FrontDiagonal);

                slot.Rig.SetAimDirection(lookDir);
                slot.Rig.UpdateTopDown(dt, Vector3.zero, viewDir, facingLeft, slot.Root.transform.position.y);
            }

            _banterTimer -= dt;
            if (_banterTimer <= 0f)
            {
                _banterTimer = 7.5f;
                var slot = _slots[_banterIndex % _slots.Length];
                if (slot?.Bubble != null)
                {
                    string msg = PickBanter(slot.ClassType, slot.IsUnlocked, _banterIndex / 2);
                    Color color = slot.ClassType switch
                    {
                        CharacterClassType.Warrior => new Color(0.75f, 0.90f, 1.0f, 1f),
                        CharacterClassType.Ranger => new Color(0.62f, 1.0f, 0.72f, 1f),
                        _ => new Color(0.90f, 0.76f, 1.0f, 1f)
                    };
                    slot.Bubble.ShowMessage(msg, color);
                }
                _banterIndex++;
            }
        }

        private static bool IsClassUnlocked(CharacterClassType cls, bool warriorUnlocked, bool rangerUnlocked)
        {
            if (cls == CharacterClassType.Warrior) return warriorUnlocked;
            if (cls == CharacterClassType.Ranger) return rangerUnlocked;
            return true;
        }

        private static string PickBanter(CharacterClassType cls, bool unlocked, int lineIdx)
        {
            if (!unlocked)
            {
                return cls == CharacterClassType.Warrior
                    ? "Act 1 클리어 시 전사 합류!"
                    : "Act 2에서 바로 함께 출격!";
            }

            string[] pool = cls switch
            {
                CharacterClassType.Warrior => WarriorLines,
                CharacterClassType.Ranger => RangerLines,
                _ => WizardLines
            };
            return pool[Mathf.Abs(lineIdx) % pool.Length];
        }
    }
}
