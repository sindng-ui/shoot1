# 🗂️ HappyShoot Domain Meta & Systems Map (`DOMAIN_META_MAP`)

> [← 전체 지도 (`APP_MAP.md`)](../../APP_MAP.md) · 관련 맵: [Domain Core](DOMAIN_CORE_MAP.md) · [View UI & Sandbox](VIEW_UI_AND_SANDBOX_MAP.md) · [View Core & Modes](VIEW_CORE_AND_MODES_MAP.md)

> **경로**: `Assets/src/HappyShoot.Domain` (`noEngineReferences: true`)  
> **범위**: 세션/출격·성좌 스킬트리·마법 대장간 룬·통합 세이브·메타샵·레벨 디자인/룰 브레이커·Act 3~4/무한·바이옴·허브 성역

---

## 1. Session, Launch & Settings

| 파일명 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- |
| `Session/GameSessionEntity.cs` | `GameSessionEntity` | Act/Mode/Hub 상태 머신, 연속 출격(`ResumeForNextAct`), **Phase 18 `TrySpendGold` 상점/모닥불 골드 지출 및 `_settledGold` 클램프**, 정산 워터마크, `ResetRunCounters()`/`ResetForHubReturn()`, 0-GC `GetFormattedTime()` |
| `Session/ExpeditionLaunchRequest.cs` | `Act1StartPhase`, `ExpeditionLaunchRequest` | **Stage 3 · Phase 15 · Phase 18 · Phase 19**: 타입 안전 출격 요청 모델(전 클래스 시작 스킬·`CreateForSideScroll`·**`CreateForSeededChallenge` 결정론 시드+고정 변이 2종**·샌드박스 정규화·`UnlockAllHeroes`) |
| `Session/CampfireIntermissionDirector.cs` | `CampfireIntermissionDirector`, `CampfireShopOffer`, `CampfireOfferKind`, `CampfireBossBriefing` | **Phase 18 🏕️ 모닥불 정비**: Act 연속 출격 전환 정비 도메인(무료 파티 회복/부활 + **보너스 A 20초 모닥불 온기 +15% 이속/+25% 피버**, 3슬롯 골드 상점 `280G/180G/150G`, 다음 Act 보스 정찰 브리핑, 15초 카운트다운) |
| `Common/AppVersion.cs` | `AppVersion` | 단일 앱 버전 레지스트리 (`v1.1.1+`) |
| `Settings/GameSettings.cs` | `GameSettings`, `ISettingsStorage` | 음량/음소거/자동조준/데미지텍스트/화면흔들림/히트스톱/UI스케일/`ShockwaveEnabled`/`GameJuiceIntensity`/`PerformancePreset`(0~2)/`AmbienceVolume`/`SkillVfxOpacity`(20~100%)/`CombatBanterEnabled` |

---

## 2. Progression, Skill Tree & Leveling

| 파일명 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- |
| `Progression/GemType.cs` | `GemType`, `BranchType` | 보석 3종(Ruby/Emerald/Amethyst) 및 3원소 분기(화염/빙결/전격) |
| `Progression/SkillTreeNodeDef.cs`, `SkillTreeSaveData.cs`, `PlayerProgressionFlags.cs` | `SkillTreeNodeDef`, `SkillTreeSaveData`, `PlayerProgressionFlags` | 54노드 데이터 모델, 골드/보석 지갑, 0-GC 전투 특화 플래그 |
| `Progression/SkillTreeRegistry.cs`, `SkillTreeManager.cs`, `SkillTreeApplier.cs` | `SkillTreeRegistry`, `SkillTreeManager`, `SkillTreeApplier` | 3클래스 54노드 등록, 200G→보석 교환, 50% 환불 리셋, 스탯/플래그 적용 |
| `Progression/ElementalAwakeningProcessor.cs` + `.OnHit.cs` | `ElementalAwakeningProcessor` (`partial`) | 36 원소 각성 노드 0-GC 처리(`0.25s` 미스 백오프) |
| `Progression/OnboardingTutorialTracker.cs` | `OnboardingTutorialTracker` | 30초 4단계 온보딩 튜토리얼(이동→대시→리더교대→전술전환) 상태 머신 |
| `Leveling/LevelSystem.cs`, `LevelUpQueue.cs` | `LevelSystem`, `LevelUpQueue` | 3단 S-커브 경험치, `Reset()`, 무손실 다중 레벨업 FIFO 큐 |
| `Leveling/SkillRewardManager.cs` + `.RarityAndRelics.cs`, `SkillRewardModels.cs` | `SkillRewardManager`, `SkillRewardOption`, `PassiveDefinition` | 패시브 6슬롯, 시너지 2.5배 가중치, 4단계 희귀도+천장+Lv.12 진화 게이트, 성물 카드, Raw 이모지 0건 |

---

## 3. Magic Forge, Meta Shop & Unified Save

| 파일명 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- |
| `Forge/RuneModifiers.cs`, `RuneDefinition.cs`, `RuneRegistry.cs`, `RuneManager.cs`, `RuneTranscendencePolicy.cs`, `ForgeSaveData.cs` | `RuneModifiers`, `RuneDefinition`, `RuneManager`, `IRuneTranscendencePolicy`, `RuneTranscendencePolicy`, `ForgeSaveData` | 12종 룬(Lv.10 상한 + **Phase 19 엔드게임 룬 초월 ★+1~+5 골드+3색 보석 싱크**, 배율 클램프), `SkillIds` SSOT 기반 진화→기본 룬 자동 승계, 공명 룬 CDR 부스트 |
| `Meta/MetaShopManager.cs`, `MetaUpgradeDefinition.cs`, `MetaUpgradeApplier.cs`, `ISaveStorage.cs` | `MetaShopManager`, `MetaUpgradeDefinition`, `MetaUpgradeApplier`, `ISaveStorage` | 8종 원정대 공용 영구 강화(100% 무료 환불), 통합 골드 지갑 연동 및 메타 저장소 추상화 |
| `Codex/CodexCatalog.cs`, `Codex/CodexProgressTracker.cs` | `CodexCatalog`, `EvolutionCodexEntry`, `BestiaryEntry`, `CodexProgressTracker`, `CodexMilestoneBonuses` | **Phase 19 📖 진화 레시피(11종) & 몬스터 도감(29종)**: 0-GC `int[29]` 킬 추적, 3단 마일스톤 영구 보너스(HP +12% / AP +8% / 골드 +15% 캡), **보너스 A 인게임 진화 임박 자동 정렬** |
| `Save/UnifiedSaveData.cs`, `IUnifiedSaveStorage.cs`, `UnifiedSaveManager.cs` | `UnifiedSaveData`, `UnifiedSaveManager` | Schema v4 통합 세이브 하위호환 유지 + **Phase 19 무한 보석 축복·도감 킬/발견 진화·일일/주간 시드 챌린지 최고기록/보상 플래그 영속화** |
| `Achievements/AchievementModels.cs`, `AchievementRegistry.cs`, `AchievementManager.cs` | `AchievementDefinition`, `AchievementManager` | 15종 마일스톤 감지 & 통합 지갑 개별/일괄 수령 |
| `Stats/DamageMeterTracker.cs` | `DamageMeterTracker`, `DamageMeterReport` | 32슬롯 고정 배열 0-GC 딜 미터기(Top 6 스킬, 영웅 기여도, 원소 반응, MVP/칭호) |

---

## 4. Level Design, Campaign Modes, Biomes & Hub Sanctuary

| 파일명 | 핵심 클래스 / 구조체 | 요약 |
| :--- | :--- | :--- |
| `LevelDesign/DifficultyCurveResolver.cs` | `IDifficultyCurvePolicy`, `DefaultDifficultyCurvePolicy`, `DifficultyCurveResolver`, `ActDifficultyProfile`, `DifficultyScalingSnapshot` | **Phase 14 SOLID SSOT**: Act 1~4 및 무한 모드 통합 0-GC 난이도 곡선(시간·소프트레벨·재앙·보스 소프트캡), OCP/DIP 정책 주입 |
| `LevelDesign/ExpeditionStarterBoost.cs` | `IStarterBoostPolicy`, `DefaultStarterBoostPolicy`, `ExpeditionStarterBoost`, `ExpeditionStarterProfile`, `StarterBoostApplyResult` | **Phase 14 SOLID**: Act 2~4 단독 출격 선발 원정대 스타터 드래프트(`Lv.7/13/19`, 스킬·성물·골드·드래프트 픽), 연속출격/샌드박스 자동 제외 |
| `LevelDesign/WavePacingDirector.cs`, `WavePressureBalancer.cs` | `WavePacingDirector`, `WavePressureBalancer` | 파동 웨이브(`Calm 0.55`/`SwarmRush 1.35`/`BossShowdown 0.28`), `DifficultyCurveResolver` 연동, **Phase 14** 데이터 주도 바이옴별 원거리 상한 치환 + 6초 순환 방위 스폰 |
| `LevelDesign/BattleEventDirector.cs`, `BattleEventDirector.WeatherAndEffects.cs`, `BattleEventModels.cs`, `LevelDesignEvents.cs` | `BattleEventDirector`, `BattleWeatherType` | 6대 룰 브레이커 + 날씨 4종(혈월·유성우 + **Phase 18 Act 3 `AshStorm` 화산재 폭풍 / Act 4 `VoidEclipse` 공허 일식**) + **Phase 18 보스전 중 `CursedShrine`/`TreasureGoblinRush` 오브 필터링** |
| `LevelDesign/StrategicEventDirector.cs`, `Events/StrategicEventEvents.cs` | `IStrategicEventPolicy`, `DefaultStrategicEventPolicy`, `StrategicEventDirector`, `StrategicEventKind` | **Phase 18 SOLID 전략 이벤트**: 0-GC 3대 리스크-리워드 이벤트(🛒 떠돌이 상인 3슬롯/25s · 🗿 시련의 비석 15s 6m 사수 + **보너스 B 8m 정화 충격파 & 12m 자석** + 3보석/전설카드 · 🩸 피의 제단 MaxHP -20% ↔ 공격력 +28%/치명 +12%) |
| `LevelDesign/FeverGaugeSystem.cs`, `RelicManager.cs`, `RelicModels.cs`, `AscensionContract.cs`, `AscensionMutatorRules.cs`, `RunBountyModels.cs`, `RunBountyManager.cs`, `EliteAffixType.cs` | `FeverGaugeSystem`, `RelicManager`, `AscensionContract`, `AscensionMutatorRules`, `AscensionBossPhasePolicy`, `RunBountyManager`, `EliteAffixType` | **2026-12-29 피버 소중함 페이싱**: `18s` 재충전 쿨다운·발동 점증 요구량(`100→250`)·0-GC `5.5m` 각성 충격파 넉백(`ActiveMonsterGrid`) · `ElementalConduit` `+2.5/1s ICD` · `FeverCatalyst` `+25%/+2s` · 고대 성물 18종 · 재앙 0~10단 누적 변이 · 현상금 3종 · 엘리트 수식어 6종 |
| `LevelDesign/SeededChallengeModels.cs`, `SeededChallengeDirector.cs` | `ISeededChallengePolicy`, `DefaultSeededChallengePolicy`, `SeededChallengeDescriptor`, `SeededChallengeDirector`, `ChallengeRunScoreBreakdown` | **Phase 19 🌱 일일/주간/커스텀 시드 챌린지("오늘의 차원 균열")**: 플랫폼 독립 FNV-1a 32-bit 결정론 시드, 고정 변이 2종, S/A/B/C 스코어링, 첫 완료 보상 중복 방지 |
| `Combat/FieldObjectEvents.cs`, `FieldObjectEntity.cs`, `FieldObjectManager.cs` | `FieldObjectType`, `FieldObjectManager` | 16슬롯 0-GC 필드 오브젝트 **8종**(공용 4종 + **Phase 18 바이옴 전용 4종: Act 1 `AncientLightningRod` / Act 2 `CoreRepairKit` / Act 3 `CoolingCrystal` 용암 면역 / Act 4 `DimensionalStabilizer` 균열 약화+교대 CD 리셋**) |
| `Combat/EndlessMutatorSystem.cs` | `EndlessMutatorId`, `EndlessMutatorDefinition`, `EndlessMutatorModifiers`, `EndlessMutatorSystem` | **Phase 18 무한 변이 드래프트**: 8종 큐레이션 리스크-리워드 변이, 0-GC Fisher-Yates 3택1 드래프트, 누적 보정치(`EndlessMutatorModifiers`) |
| `Combat/EndlessModeSimulation.cs`, `Act3VolcanoSimulation.cs`, `Act4VoidSimulation.cs` | `EndlessModeSimulation`, `Act3VolcanoSimulation`, `Act4VoidSimulation` | 무한(30초 웨이브/60초 5보스 러시 + **Phase 18 5웨이브 3택1 변이 트리거**), **Phase 18 Act 3 4.5분 3페이즈**(`90s/180s`·중간보스 `115s`·이그니스 `240s`·용암 면역), **Phase 18 Act 4 5.0분 3페이즈**(`100s/200s`·중간보스 `130s`·오블리비온 `265s`·`WeakenActiveRifts`) — `IRandomSource` 결정론 지원 |
| `Background/BiomeThemeCatalog.cs`, `InfiniteBiomePropLayout.cs` | `BiomeThemeCatalog`, `InfiniteBiomePropLayout` | Act 1~4 바이옴 프로필·입자 4종·무한 2웨이브 순환 + 0-GC `8m` 셀 결정론 프롭 배치(Act 2 코어 `4.6m` 안전 여백·마차 레인 비움) |
| `Hub/HubFacilityDefinition.cs`, `HubWalkableRegion.cs`, `HubSanctuaryState.cs` | `HubFacilityRegistry`, `HubWalkableRegion`, `HubSanctuaryState` | 경계의 세계수 섬 데이터 주도 8시설 레지스트리, 0-GC 부유섬·다리 클램프, 근접 탐색/배지/10초 DPS 링버퍼 |
| `UI/SafeAreaCalculator.cs` | `SafeAreaCalculator`, `SafeAreaSimPreset` | Pure C# `Screen.safeArea` 정규화 & 노치 시뮬레이션 프리셋 계산기 |
