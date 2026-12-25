using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Settings;

namespace HappyShoot.Domain.Party
{
    public enum HeroBanterTrigger
    {
        TagIn = 0,
        BossSpawn = 1,
        BossDefeat = 2,
        FeverStart = 3,
        ElementalReaction = 4,
        LowHpWarning = 5,
        JackpotLoot = 6,
        BountyClear = 7
    }

    public readonly struct HeroBanterLine
    {
        public readonly CharacterClassType Speaker;
        public readonly string Text;
        public readonly HeroBanterTrigger Trigger;

        public HeroBanterLine(CharacterClassType speaker, string text, HeroBanterTrigger trigger)
        {
            Speaker = speaker;
            Text = text;
            Trigger = trigger;
        }
    }

    /// <summary>
    /// Pure C# 0-GC 3-Hero contextual combat banter director.
    /// Enforces global and per-trigger anti-spam cooldowns, non-repeating line rotation,
    /// boss-priority bypass, and teammate callouts for Low-HP and Elemental Reactions.
    /// </summary>
    public sealed class HeroBanterDirector
    {
        private const int TriggerCount = 8;
        private const int ClassCount = 3;

        private static readonly float[] TriggerCooldowns =
        {
            10.0f, // TagIn
            4.0f,  // BossSpawn (priority bypasses global)
            4.0f,  // BossDefeat (priority bypasses global)
            14.0f, // FeverStart
            16.0f, // ElementalReaction
            18.0f, // LowHpWarning
            10.0f, // JackpotLoot
            14.0f  // BountyClear
        };

        // Indexed by [classIndex (0=Wizard, 1=Warrior, 2=Ranger)][triggerIndex][variant]
        private static readonly string[][][] LineCatalog =
        {
            // 0: Wizard (analytical, arcane, poised)
            new[]
            {
                new[] { "마력 회로 정렬 완료. 교대하지!", "별빛의 인도를 따라 내가 나서겠다.", "아케인 증폭 개시!" },
                new[] { "거대한 마력 파동... 우두머리다!", "경계하라! 압도적인 마기가 느껴진다.", "이 정도 강적이라니, 흥미롭군." },
                new[] { "마력 붕괴 확인. 깔끔한 승리군.", "우두머리 제압 완료! 다음 차원으로.", "비전 마법의 승리다." },
                new[] { "각성 피버! 마력이 넘쳐흐른다!", "지금이다! 모든 마력을 해방한다!" },
                new[] { "완벽한 원소 공명이야!", "속성 반응 폭발! 계산대로군.", "화염과 냉기의 조화... 아름다워." },
                new[] { "방어막이 위험해! 뒤로 빠져!", "체력이 위태롭군, 회피에 집중해!" },
                new[] { "황금 잭팟! 고대의 보물이 쏟아진다!", "이 찬란한 유물들... 행운이 따르는군!" },
                new[] { "임무 완수! 전리품을 챙기자.", "현상금 목표 달성 완료!" }
            },
            // 1: Warrior (bold, fiery, protective)
            new[]
            {
                new[] { "하하! 이제 내 차례다, 다 비켜!", "전선은 내가 맡지! 강철의 일격!", "든든하게 받아주마, 교대다!" },
                new[] { "드디어 큰 놈이 나왔군! 정면 승부다!", "우두머리 출현! 내 대검으로 꺾어주마!", "모두 내 뒤로! 내가 앞장선다!" },
                new[] { "하하하! 강적 격파 완료!", "시원하게 베어버렸군! 다음 놈 나와라!", "우리 원정대 앞에 적은 없다!" },
                new[] { "피가 끓어오른다! 각성 피버 폭발!!", "전력 질주다! 다 날려버려!" },
                new[] { "오오, 엄청난 원소 폭발이다!", "합동 콤보 작렬! 끝내주는데!", "그 기세 그대로 밀어붙이자!" },
                new[] { "버텨! 내가 옆에서 지켜줄게!", "위험해! 잠깐 숨 돌리고 교대하자!" },
                new[] { "우와, 대박 보물이다!!", "황금 잭팟! 오늘 운수 대통이군!" },
                new[] { "현상금 완료! 보너스 챙기자고!", "목표 달성! 시원하구만!" }
            },
            // 2: Ranger (sharp, cool, witty)
            new[]
            {
                new[] { "바람을 타고 합류하지. 조준 완료!", "빈틈은 전부 내가 꿰뚫어주지.", "가볍게 교대! 사격 개시!" },
                new[] { "저 덩치... 약점이 훤히 보이는군.", "보스 등장! 집중 사격 준비!", "까다로운 표적이지만 놓치지 않아." },
                new[] { "명중! 깔끔하게 마무리했군.", "보스 정리 끝. 다음 사냥감은?", "완벽한 사냥이었어." },
                new[] { "바람의 각성! 화살이 보이지 않을걸?", "피버 타임! 쉴 틈 없이 쏘아주지!" },
                new[] { "원소 콤보 완벽해! 타이밍 예술이야!", "속성 연쇄 명중! 속이 다 시원하네.", "최고의 호흡이야, 원정대!" },
                new[] { "조심해! 무리하지 말고 대시로 빠져!", "체력이 아슬아슬해, 내가 엄호할게!" },
                new[] { "잭팟 명중! 보물이 끝도 없이 나오네!", "최고급 전리품 확보! 나이스!" },
                new[] { "의뢰 완료! 깔끔한 일 처리였어.", "현상금 수령 완료!" }
            }
        };

        private readonly float _globalCooldown;
        private readonly float[] _lastTriggerTimes = new float[TriggerCount];
        private readonly int[,] _rotationCursor = new int[ClassCount, TriggerCount];
        private float _lastGlobalTime = -999f;
        private int _reactionCompanionToggle;

        public HeroBanterDirector(float globalCooldownSeconds = 7.5f)
        {
            _globalCooldown = globalCooldownSeconds > 0f ? globalCooldownSeconds : 7.5f;
            ResetCooldowns();
        }

        public void ResetCooldowns()
        {
            _lastGlobalTime = -999f;
            for (int i = 0; i < TriggerCount; i++)
            {
                _lastTriggerTimes[i] = -999f;
            }
        }

        public bool TryPickLine(
            HeroBanterTrigger trigger,
            CharacterClassType activeLeader,
            float nowSeconds,
            bool hasWarriorCompanion,
            bool hasRangerCompanion,
            bool hasWizardCompanion,
            out HeroBanterLine result)
        {
            result = default;

            if (!GameSettings.CombatBanterEnabled)
            {
                return false;
            }

            int tIdx = (int)trigger;
            if (tIdx < 0 || tIdx >= TriggerCount) return false;

            bool isPriority = trigger == HeroBanterTrigger.BossSpawn || trigger == HeroBanterTrigger.BossDefeat;
            if (!isPriority && (nowSeconds - _lastGlobalTime) < _globalCooldown)
            {
                return false;
            }

            if ((nowSeconds - _lastTriggerTimes[tIdx]) < TriggerCooldowns[tIdx])
            {
                return false;
            }

            CharacterClassType speaker = ResolveSpeaker(
                trigger, activeLeader, hasWarriorCompanion, hasRangerCompanion, hasWizardCompanion);

            int cIdx = ToClassIndex(speaker);
            string[] pool = LineCatalog[cIdx][tIdx];
            if (pool == null || pool.Length == 0) return false;

            int cursor = _rotationCursor[cIdx, tIdx];
            string text = pool[cursor % pool.Length];
            _rotationCursor[cIdx, tIdx] = (cursor + 1) % pool.Length;

            _lastGlobalTime = nowSeconds;
            _lastTriggerTimes[tIdx] = nowSeconds;

            result = new HeroBanterLine(speaker, text, trigger);
            return true;
        }

        private CharacterClassType ResolveSpeaker(
            HeroBanterTrigger trigger,
            CharacterClassType activeLeader,
            bool hasWarrior,
            bool hasRanger,
            bool hasWizard)
        {
            if (trigger == HeroBanterTrigger.LowHpWarning)
            {
                if (TryPickTeammate(activeLeader, hasWarrior, hasRanger, hasWizard, out var mate))
                {
                    return mate;
                }
                return activeLeader;
            }

            if (trigger == HeroBanterTrigger.ElementalReaction)
            {
                _reactionCompanionToggle++;
                if ((_reactionCompanionToggle & 1) == 1
                    && TryPickTeammate(activeLeader, hasWarrior, hasRanger, hasWizard, out var mate))
                {
                    return mate;
                }
            }

            return activeLeader;
        }

        private static bool TryPickTeammate(
            CharacterClassType activeLeader,
            bool hasWarrior,
            bool hasRanger,
            bool hasWizard,
            out CharacterClassType teammate)
        {
            if (activeLeader != CharacterClassType.Warrior && hasWarrior)
            {
                teammate = CharacterClassType.Warrior;
                return true;
            }
            if (activeLeader != CharacterClassType.Ranger && hasRanger)
            {
                teammate = CharacterClassType.Ranger;
                return true;
            }
            if (activeLeader != CharacterClassType.Wizard && hasWizard)
            {
                teammate = CharacterClassType.Wizard;
                return true;
            }
            teammate = activeLeader;
            return false;
        }

        private static int ToClassIndex(CharacterClassType cls)
        {
            switch (cls)
            {
                case CharacterClassType.Warrior: return 1;
                case CharacterClassType.Ranger: return 2;
                default: return 0;
            }
        }
    }
}
