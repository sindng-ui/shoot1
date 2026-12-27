# 🌐 HappyShoot Domain Layer Map (`DOMAIN_MAP`)

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)

> **경로**: `Assets/src/HappyShoot.Domain`  
> **특징**: Unity 엔진 의존성 0 (`noEngineReferences: true`), 순수 C# 기반의 고속 시뮬레이션 및 100% 독립 단위 테스트 보장

---

## 🏛️ 도메인 계층 구조 요약

- **Entities**: 플레이어, AI 동료, 몬스터, 보스, 발사체, 보석 등 순수 게임 월드 데이터 및 비즈니스 모델
- **Events**: 계층 간 결합도를 제로화하는 경량 불변 이벤트 (`EventBus` 발행)
- **Skills & Passives**: 3영웅 무기 스킬, 9대 스킬 진화 합성, 9종 패시브 계산
- **Progression & Skill Tree**: 3클래스 54노드 360° 비전 성좌(원소 각성 36노드 `ElementalAwakeningProcessor`), 3종 보석 및 골드 경제 시스템(200G➔보석 교환)
- **Magic Forge & Combat Hit Pipeline**: 12종 룬 인스크립션(Lv.10 상한, 진화 승계), 제로할당 수정자(`RuneModifiers`), 중앙 타격 파이프라인(`CombatHitResolver`)
- **Unified Save, Expedition Party & UI/UX Core**: Schema v2 통합 세이브(`UnifiedSaveManager`, `TutorialCompleted`), 3영웅 실시간 리더 스위칭(`ExpeditionParty`), SafeArea 정규화(`SafeAreaCalculator`), 다중 레벨업 큐(`LevelUpQueue`), 30초 4단계 온보딩 튜토리얼(`OnboardingTutorialTracker`)
- **Combat Resolvers & Phase 5 Systems**: 7대 Phase 4 리졸버 + **Phase 5 원소 반응 콤보(`ElementalReactionResolver`), 동료 탱/딜/서폿 역할(`CompanionRoleResolver`), 필드 오브젝트 4종(`FieldObjectManager`), 0-GC 딜 미터기(`DamageMeterTracker`), 도전과제 15종(`AchievementManager`), 무한 모드(`EndlessModeSimulation`), Act 3 화산(`Act3VolcanoSimulation`) & Act 4 공허(`Act4VoidSimulation`)**
- **Spatial & Pool**: O(1) 내부 버킷 풀링(`Stack<List<T>>`, cap 512) & 빈 셀 즉시 프루닝 + 스왑-백 공간 분할 해시 그리드(`SpatialGrid2D`) 및 제네릭 무할당 풀러
- **Phase 12 Combat Pacing & Missile Counterplay (`HappyShoot.Domain.LevelDesign`, `Combat`, `Entities`)**: `WavePressureBalancer`(0-GC 동시 원거리 잡몹 상한 Phase1:5/Phase2:7/Phase3:8/보스전:4 근접 치환 + 6초 순환 방위 집중 공세 스폰), `MonsterEntity`/`MonsterEntity.AiAndStatus`(시야 사거리 `11.5m`/보스·박격포 `15.5m` 밖 발사 차단 + 최종 `0.35s` `IsRangedWindupActive` 예고), `MonsterType`/`EliteAffix`(`DarkKnight 3.4s`/`Necromancer 3.2s`/`Barrage 3.4s`), `EnemyProjectileSimulation`(비-보스 탄막 Soft Cap `18` + `0.22s` 교대 발사 예산 + 보스 우선권 보존 + 0-GC 대시 탄막 소거 `ClearEnemyProjectilesInRadius`), `WavePacingDirector`(`Calm 0.55`/`SwarmRush 1.35`/`BossShowdown 0.28`), `DashConfigData`(2스택·`3.2s` 쿨·`0.30s` 무적)
- **Phase 11D Audio, QoL & 3-Hero Banter (`HappyShoot.Domain.Events`, `Settings`, `Party`)**: `AudioEvents`(`BgmTrackType` 3종 `HubSanctuary`/`Act3Volcano`/`Act4Void` + `SoundEffectType` 6종 `FeverActivate`/`RelicPickup`/`RuleBreakerTrigger`/`JackpotFanfare`/`ReactionBlast`/`UiPopupOpen`), `GameSettings`(`AmbienceVolume`, `SkillVfxOpacity` 20~100%, `CombatBanterEnabled`), `HeroBanterDirector`(Pure C# 0-GC 3영웅×8상황 50+종 개성 전투 대사·글로벌/카테고리 쿨다운·보스 바이패스·동료 저체력 경고)
- **Phase 11A Biome Background (`HappyShoot.Domain.Background`)**: `BiomeThemeCatalog`(Act 1~4 불변 `BiomeThemeProfile`·입자 모드 4종·무한 모드 2웨이브 바이옴 순환 `ResolveEndlessBiome`), `InfiniteBiomePropLayout`(0-GC `8m` 셀 결정론적 프롭 배치·Act 2 코어 `4.6m` 안전 여백·마차 탈출 중앙 주행로 비움+협곡 가장자리 부스트·`PerformancePreset` 0/1/2 밀도 스케일링)
- **Phase 10 Level Design (`HappyShoot.Domain.LevelDesign`)**: `WavePacingDirector` 파동 웨이브, `EliteAffixType`(4종), `BattleEventDirector`+`BattleEventModels`(6대 룰 브레이커 + 이상기후), `FeverGaugeSystem`, `RelicManager`(고대 성물 12종·3슬롯), `AscensionContract`(재앙 0~10단·메타 상한 — **Phase 11B 정수 백분율 반올림 정합성 수정**), `RunBountyManager`(출격 현상금 3종), `LevelDesignEvents`, `SkillRewardModels` + `SkillRewardManager.RarityAndRelics`, `PlayerEntity.CombatModifiers`, `MonsterEntity.EliteAffix`

---

## 📂 파일 및 클래스 세부 명세

### 1. Entities & Characters
| 카테고리 | 파일명 | 주요 클래스 / 인터페이스 | 설명 |
| :--- | :--- | :--- | :--- |
| **Player** | `PlayerEntity.cs` + `PlayerEntity.CombatModifiers.cs` | `PlayerEntity` (`partial class`), `ISpatialEntity` | 플레이어 순수 도메인 엔티티. 이동, 스탯/패시브, 피격/대시 무적, 수호 오라, 크리티컬 롤러, `AwakeningProcessor`, `IsActiveFieldLeader`, `SuppressSkills`, 태그 시너지, 흡혈 캡, 부활 + **🎯 Phase 10 `MirrorReflector`/`OverdriveFrenzy`/`FeverBuff`/성물 수정자 & `TryReflectEnemyProjectile`** |
| **Party** | `ExpeditionParty.cs` + `Party/HeroBanterDirector.cs` | `ExpeditionParty`, `HeroBanterDirector`, `HeroBanterTrigger`, `HeroBanterLine` | 🌟 **Phase 2 3영웅 실시간 리더 스위칭 매니저** + **🎧 Phase 11D Pure C# 0-GC 3영웅 전투 밴터 디렉터**(3클래스×8상황 50+종 대사, 스팸 방지 쿨다운, 보스 우선 출력, 동료 저체력 격려·원소 반응 호응) |
| **Stats** | `CharacterStats.cs` | `CharacterStats` | 기본 크리티컬 확률 10%(0.10f), 치명타 배율(1.5x), 이동속도, 공격력, 방어력, 쿨다운 감소 등 캐릭터 종합 스탯 모델 |
| **Factory** | `PlayerClassFactory.cs` | `PlayerClassFactory`, `CharacterClassType` | 마법사/전사/궁수 생성 팩토리 (피격 무적 `0.45f` 기본 부여, 시작 스킬 분기 및 영웅별 기본 스탯 설정) |
| **Companions** | `CompanionEntity.cs` | `CompanionEntity`, `CompanionType` | AI 동료 순수 도메인 엔티티. **🌟 Phase 2: `CompanionType.Wizard` & `WizardSkillPool` 추가, `SyncSkillsFromPlayer` 동기화**, `RebindOwner(PlayerEntity)`, 패시브 1/3 스케일링, Act 2 전술 지휘 모드(`Assault` / `DefendCore`) |
| | `CompanionTacticsMode.cs` | `CompanionTacticsMode` | 🌟 **동료 전술 지휘 열거형**: `Assault`(플레이어 호위 및 돌격) vs `DefendCore`(아케인 코어 거점 방어 및 공성몹 요격) |
| | `CompanionSkillInstance.cs` | `CompanionSkillInstance` | 컴패니언 개별 스킬 인스턴스 (Lv.1~5 레벨, 독립 쿨다운 타이머 + **🌟 Phase 7 Stage A `TryConsumeAnticipation(leadSeconds)` 0ms 선행 예비동작 1회성 소비/리셋**) |
| **Monsters** | `MonsterEntity.cs` + `MonsterEntity.AiAndStatus.cs` + `MonsterEntity.PhysicsAndPoise.cs` + `MonsterEntity.EliteAffix.cs` | `MonsterEntity` (`partial class`) | 몬스터 순수 도메인 엔티티 (4분할 <= 500줄: 코어/피격 · AI/상태이상/시간배율/고블린 도주 · 넉백/포이즈/볼링 · **🎯 Phase 10 수식어 엘리트 4종 `ApplyEliteAffix`, `ConfigureAsTreasureGoblin`, `ChronoStoredDamage`**) |
| | `MonsterType.cs` | `MonsterType`, `MonsterDefinition`, `MonsterTargetType` | 29종 몬스터·보스 아키타입 정의 (**전 정적 아키타입 readonly 캐싱 + `FromConfig` 튜닝 변경 감지 0-GC 캐시**) |
| | `MonsterTuningConfig.cs` | `MonsterTuningConfigData`, `BossStatConfig` | 일반 몬스터 7종 및 전체 4대 보스(고블린 킹, 드래곤 핀드, 아크리치 말라카르, 차원의 핵) 스탯 및 광선/장판 패턴 튜닝 데이터 정의 |
| | `MonsterSpawner.cs` | `MonsterSpawner` | 도메인 몬스터 스포너. 1,280 오브젝트 풀링, **O(1) swap-back 디스폰**, `SpawnBoss` (`Boss`/`Boss2`/`Boss3` 분기), SpatialGrid2D 공간분할 쿼리, `ActiveCore` 듀얼 타겟팅 지원 |
| **Gems** | `ExpGemEntity.cs` | `ExpGemEntity` | 경험치 보석 필드 드롭 엔티티 (0-GC 풀링, 자석 흡수, **Phase 9.6 `MergeExp`/`ForceDespawn` 무손실 병합 지원**) |
| | `GemStoneEntity.cs` | `GemStoneEntity` | 보석 3종(루비/에메랄드/아메시스트) 필드 드랍 엔티티 (0-GC 풀링, 자석 흡수) |
| | `VacuumOrbEntity.cs`| `VacuumOrbEntity` | 🌟 200몹 처치 시 드랍되는 진공 자석 구슬 엔티티 (화면 내 경험치/보석 전역 초고속 흡수) |
| | `GemManager.cs` | `GemManager` | 경험치 보석 + 영구 성장 보석 + 자석 오브 통합 풀링 및 화면 내 전역 진공 흡수 관리자 (일반몹 1% 보석, 1/N 자석 오브 드랍, O(1) swap-back 수집 제거, **Phase 9.6 `CompactExcessGems` 250개+ 4m 셀 무손실 자동 병합**) |
| **Projectiles** | `ProjectileEntity.cs` | `ProjectileEntity` | 투사체 관통 적중(`ExtraPierceCount` 지원) 및 미니 AoE 폭발 시 **`CombatHitResolver` 경유(시전자/룬/스킬ID 연동)** 크리티컬·룬·원소각성 판정 지원 |
| | `ProjectileManager.cs` | `ProjectileManager` | 투사체 생성 및 발사자(`caster`), `ActiveRune`, `skillId`, `CritChance`, `CritDamageMultiplier` 주입 관리 (**활성 상한 256 캡 + O(1) swap-back 만료 제거**) |
| **Chests** | `TreasureChestEntity.cs` | `TreasureChestEntity` | 필드에 스폰된 황금 보물상자 도메인 엔티티 |
| | `TreasureChestManager.cs`| `TreasureChestManager` | 보물상자 스폰 및 개봉 비즈니스 로직 |
| **Bastion** | `ArcaneCoreEntity.cs` | `ArcaneCoreEntity` | 🌟 **Act 2 요새 수호 마법 수정 엔티티**: `MaxHealth = 3000f`, `DefenseArmor = 12f`, `AuraRadius = 5.5m`, 0.15초 i-frame, 수호 오라 판정(`IsInsideAura`), 아군 버프(+20% 공격/+15% 이속/+5 HP/s), 마력 에너지 게이지 및 슈퍼노바(`TryReleaseSupernova`, `ForceSupernova`) |
| | `DimensionalCarriageEntity.cs` | `DimensionalCarriageEntity` | 🌟 **Act 2 Step 5 피날레 차원 마차 엔티티**: `MaxHealth = 3000f`, `DefenseArmor = 10f`, `rawDamage <= 0f` 0뎀 가드, 45초 탈출 타임라인, 0.12초 i-frame, 3인 원정대 탑승 앵커 오프셋 연산 |

---

### 2. Events (`EventBus` 기반 발행/구독)
| 파일명 | 주요 이벤트 정의 | 설명 |
| :--- | :--- | :--- |
| `EventBus.cs` | `EventBus`, `IDomainEvent` | 🌟 **0-GC 재진입 안전 이벤트 버스**: `_dispatchDepth` + null 마킹 지연 압축 패턴으로 콜백 내부 다중 `Unsubscribe`/`Clear()` 시 인덱스 오류 0% 및 핫패스 0 bytes GC 보장 |
| `CompanionEvents.cs` | `CompanionRewardSyncEvent` | 마법사 보상(액티브 획득, 레벨업, 패시브) 선택 시 동료 성장 실시간 동기화 |
| `CompanionTacticsEvents.cs` | `CompanionTacticsChangedEvent` | 🌟 **동료 전술 전환 알림 이벤트 (Assault vs DefendCore)** |
| `CarriageEvents.cs` | `CarriageDamagedEvent`, `CarriageDestroyedEvent`, `CarriageProgressUpdatedEvent`, `CarriageEscapedEvent` | 🌟 **Act 2 Step 5 차원 마차 레일슈터 피격/파괴/진행도갱신/탈출완료 도메인 이벤트 집합** |
| `GemStoneEvents.cs` | `GemStoneDroppedEvent`, `GemStoneCollectedEvent` | 보석 3종 필드 드랍 및 자석 수집 알림 도메인 이벤트 |
| `AudioEvents.cs` | `BgmTrackType`, `SoundEffectType` (31종), `PlaySoundEvent`, `PlayBgmEvent` (`BgmTrackType`/페이드 오버로드 + 문자열 하위호환), `StopBgmEvent`, `SetBgmTensionEvent` | 🌟 **Phase 1 확장**: 31종 SFX, 8종 상황별 BGM 트랙 열거형, 긴장도(Low-HP/러시) 동적 오디오 이벤트 |
| `MagicEvents.cs` | `FrostNovaExecutedEvent`, `BlizzardExecutedEvent` (`EnableVortex` 플래그 지원), `GlacialCataclysmExecutedEvent` (중력 흡인/거대 빙하창/파쇄 폭발), `ChainLightningExecutedEvent`, `FireballExplodedEvent`, `MeteorStrikeExecutedEvent`, `MonsterShatteredEvent` | 마법사 마법 발동(블리자드/글레이셜 카타클리즘 대빙하기 폭풍/서리폭발/연쇄번개/화염구/메테오) 및 폭발/빙결 파쇄 도메인 이벤트 집합 |
| `PlayerEvents.cs` | `PlayerDamagedEvent`, `PlayerMovedEvent`, `PlayerSlashExecutedEvent` | 플레이어 이동, 피격 및 칼 휘두르기 궤적/각도/사거리 실행 이벤트 |
| `PartyEvents.cs` | `LeaderSwitchedEvent`, `TagInSkillExecutedEvent`, `PartyMemberRevivedEvent` | 🌟 **Phase 2 3영웅 리더 스위칭, 태그-인 시그니처 스킬 발동, 동료 부활 도메인 이벤트 집합** |
| `MonsterEvents.cs` | `MonsterDamagedEvent`, `DamageType`, `MonsterSpawnedEvent`, `MonsterDiedEvent`, `MonsterThawedEvent` | 몬스터 피격/스폰/사망/해동 이벤트 (**🌟 Phase 6 확장**: `HitDirection`, `WasBlockedByShield`, `IsPoiseBreak`, `IsKillingBlow`, `WeightTier`, `DeathImpulseDir`, `WasCriticalKill`, `IsElite`) |
| `DamageTextEntity.cs` | `DamageTextEntity` | Pure C# 부유 대미지 숫자 엔티티 (**🌟 Phase 6**: 포물선 팝업 물리 속도/중력, `WasBlockedByShield`, `WeightTier`, 알파 페이드) |
| `DamageTextManager.cs` | `DamageTextManager` | 0-Alloc 오브젝트 풀링 기반 부유 대미지 텍스트 스폰 관리자 (**64 상한, 프레임당 일반 10/우선 16/DoT 3 예산, `ShowDamageText` 게이트, 크리티컬/반응 우선 재활용, O(1) swap-back 만료 제거**) |
| `BossEvents.cs` | `BossSpawnedEvent`, `BossHealthUpdatedEvent`, `BossDiedEvent` | 보스 스폰/체력 갱신/처치 이벤트 |
| `ChestEvents.cs` | `TreasureChestSpawnedEvent`, `TreasureChestOpenedEvent` | 보물상자 스폰 및 보상 지급 이벤트 |
| `ArcaneCoreEvents.cs` | `ArcaneCoreDamagedEvent`, `ArcaneCoreDestroyedEvent`, `ArcaneCoreHealedEvent`, `ArcaneCoreEnergyChangedEvent`, `ArcaneCoreSupernovaEvent` | 🌟 **Act 2 요새 수호 마법 수정 피격/파괴/회복 및 마력 에너지 충전/초신성 광역 방출 도메인 이벤트 집합** |
| `EvolutionEvents.cs`| `SkillEvolvedEvent` | 9대 스킬 진화 발생 알림 이벤트 |
| `LevelEvents.cs` | `PlayerLevelUpEvent`, `ExpGainedEvent` | 경험치 획득 및 레벨업 이벤트 |
| `MotionEvents.cs` | `SkillAnticipationEvent` | 🌟 **Phase 7 Stage A 0-GC 선행 예비동작 이벤트**: 쿨다운 종료 직전(`0.09s`) 1회성 예고 발행으로 플레이어/동료 0ms 지연 모션 와인드업 구동 |
| `SessionEvents.cs` | `GameAct`, `GamePlayMode`, `GameModeChangedEvent`, `PlayerLoadoutChangedEvent`, `GameStateChangedEvent`, `SurvivalTimeUpdatedEvent`, `KillCountUpdatedEvent`, `GoldGainedEvent` | 🌟 **Phase 4 Act/Mode 상태 전이 & 로드아웃 변경 이벤트 신설** + 게임 상태/타이머/통계 이벤트 |

---

### 3. Skills, Passives & Evolutions
| 카테고리 | 파일명 | 클래스 / 인터페이스 | 설명 |
| :--- | :--- | :--- | :--- |
| **System** | `CompositeSkill.cs` | `CompositeSkill` | 플레이어 `EffectiveCooldownReduction`(태그 시너지 포함, 최대 75% 캡), 룬 모디파이어(`RuneModifiers`) + **🌟 Phase 7 Stage A 쿨다운 종료 `0.09s` 전 1회성 `SkillAnticipationEvent` 발행(타격 0ms 무지연)** |
| | `CombatHitResolver.cs` | `CombatHitResolver` | 🌟 **Phase 2 0-GC 중앙 전투 타격 파이프라인**: 크리티컬 롤링, 관통(`Pierce`) 룬 전방 방패 무시, 흡혈(`Leech`, 15% MaxHP/s 캡), 연쇄(`Chain`), 처치 폭발(`Detonate`), 원소 각성 훅, 무한 재귀 차단(`isBonusProc`). 도메인 20종 이펙트 + View 6종 매니저 전면 연동 |
| | `ISkillComponents.cs` | `ISkill`, `ISkillTrigger`, `ISkillTargeter`, `ISkillEffect`, `ITickableEffect`, `SkillContext` (`Random`) | 컴포지트 스킬 인터페이스 및 결정론적 난수 포함 실행 컨텍스트 모델 |
| | `AlwaysTrigger.cs` / `CooldownTrigger.cs` | `AlwaysTrigger`, `CooldownTrigger` | 상시 발동 / 쿨다운 기반 스킬 트리거 구현체 (**🌟 Phase 7 Stage A `CooldownTrigger.RemainingSeconds` 추가**) |
| | `ClosestEnemyTargeter.cs` / `SelfTargeter.cs` | `ClosestEnemyTargeter`, `SelfTargeter` | 최근접 적 타겟팅(수동/자동) 및 자기 위치 타겟팅 구현체 |
| | `ArcaneExplosionEffect.cs` / `MultiShotEffect.cs` | 레거시 스텁 / 다중 사격 이펙트 | 구형 호환/보존 이펙트 파일 |
| | `SkillConfigModels.cs` + `SkillTuningAuxiliaryModels.cs` | `SkillConfigRoot`, `SkillLevelConfig`, `FireballConfig`, `BlizzardConfig`, `GlacialCataclysmConfig`, `UiScaleConfig`, `WizardStaffOffsetsConfig`, `CharacterScaleConfig`, `ExpConfig` 등 | 스킬별 밸런스 및 비주얼 튜닝 모델 (**Phase 4 500줄 이하 분할: 스킬 코어 모델 vs 보조 튜닝 모델 `SkillTuningAuxiliaryModels.cs`**) |
| | `SkillRewardManager.cs` | `SkillRewardManager`, `SkillRewardOption`, `RewardCategory` (`ConsumableBonus`), `PassiveDefinition` | 🌟 **Phase 2 리밸런싱 & Phase 3 이모지 제거 & Phase 4 `PlayerLoadoutChangedEvent` 발행**: 패시브 6슬롯 상한(`MaxPassiveSlots = 6`), 진화 시너지 패시브 **2.5배 가중치**, 리롤 제외(`excludeIds`), 풀빌드 폴백 보상(파티 회복/보너스 골드), 타이틀/설명 Raw Unicode 이모지 0건 정리 |
| | `SkillEvolutionManager.cs` | `SkillEvolutionManager` | Lv.5 무기 + 필수 패시브 결합 시 진화 교체 및 **🌟 Phase 2 기존 무기 룬(`oldSkill.Rune`) 자동 승계** |
| | `SkillEvolutionRecipe.cs` | `SkillEvolutionRecipe` | 9대 스킬 진화 레시피 불변 정의 (`glacial_cataclysm` = `blizzard` + `passive_heart`) |
| | `SkillRegistryHelper.cs` | `SkillRegistryHelper` | 스킬, 패시브, 9대 진화 레시피 등록 전담 모듈 (프로스트 노바 보상풀 비활성화, 블리자드 대체 등록) |
| **Wizard** | `FireballEffect.cs` | `FireballEffect` | [마법사] 초고속 혜성 화염구 투사체 발사 및 착탄 순간 1회 단일 폭발 + 대미지 동기화 |
| | `BlizzardEffect.cs` | `BlizzardEffect` | [마법사 신규] 타겟 위치 범위 지속 눈보라 소환, 0.35초 주기 냉기 틱 피해 + 60% 슬로우(오한 3.0s 부여), 볼텍스 효과 On/Off (`EnableVortex`), 오한 사망 시 얼음 파편 파쇄 |
| | `FrostNovaEffect.cs` | `FrostNovaEffect` | [마법사(추후 보존용 비활성)] 360도 전방위 냉기 파동 및 빙결/오한 상태이상 부여 |
| | `ChainLightningEffect.cs`| `ChainLightningEffect` | [마법사] 4마리 적 순차 연쇄 전이 전기 타격 및 감전 DoT |
| | `MeteorStrikeEffect.cs` | `MeteorStrikeEffect` | [마법사 궁극기] 초광역 메테오 낙하 (공격력 220, 반경 7.5m, 7초 화상 DoT) |
| | `GigastormLightningEffect.cs` | `GigastormLightningEffect` | [마법사 진화 2] 연쇄번개 + 과전류의 핵 $\rightarrow$ 10마리 순차 전이 + 35% 플라즈마 방전 폭발 + 100% 감전 |
| | `GlacialCataclysmEffect.cs` | `GlacialCataclysmEffect` | [마법사 진화 3 신규] 블리자드 + 생명의 펜던트 $\rightarrow$ 영구동토 절대영도 폭풍(반경 6m), 중력 볼텍스 몬스터 흡인(Gravity Pull), 1.2초 주기 거대 빙하창 폭격(100% 완전 동결), 5.0초 종료 시 대빙하기 파쇄 폭발(Cataclysm Shatter) 및 8방향 얼음 파편 비산 |
| | `BlizzardNovaEffect.cs` | `BlizzardNovaEffect` | [마법사(보존용)] 2중 팽창 서리 파동 + 8방향 고드름 파편 |
| **Warrior** | `GreatswordSlashEffect.cs` | `GreatswordSlashEffect` | [전사] 전방 30°~360° 부채꼴 궤적 판정 및 크리티컬 대미지 롤링 연동 |
| | `WhirlwindEffect.cs` | `WhirlwindEffect` | [전사] 360도 전방위 회전 검기 연속 크리티컬 롤링 연동 |
| | `GroundStompEffect.cs` | `GroundStompEffect` | [전사] 디아블로4 야만용사 [지각변동(Upheaval)] 스타일 방향성 연쇄 지진 충격파 |
| | `BloodEaterEffect.cs` | `BloodEaterEffect` | [전사 진화 1] 대검 + 뱀파이어 이빨 $\rightarrow$ 흡혈 대검 베기 (부채꼴 각도 커스텀 튜닝 연동) |
| | `TempestWhirlwindEffect.cs` | `TempestWhirlwindEffect` | [전사 진화 2] 휠윈드 + 바람의 깃털 $\rightarrow$ 2연속 초고속 사이클론 + 4방향 칼바람 참격 |
| | `EarthshakerEffect.cs` | `EarthshakerEffect` | [전사 진화 3] 지면강타 + 강철 갑옷 $\rightarrow$ 중심 마그마 크레이터 + 십자 4방향 3단 지진 균열 |
| **Ranger** | `PiercingArrowEffect.cs` | `PiercingArrowEffect` | [궁수] 무제한 관통 사격, 투사체별 개별 크리티컬 롤링 및 활시위 사운드 연동 |
| | `WindGlaiveEffect.cs` | `WindGlaiveEffect` | [궁수] 회전 풍인 관통 및 복귀 2중 타격 크리티컬 롤링 연동 |
| | `ArrowRainEffect.cs` | `ArrowRainEffect` | [궁수] 20~60발 집중 화살 착탄 즉시 1:1 대미지 동기화 |
| | `StormArrowEffect.cs` | `StormArrowEffect` | [궁수 진화 1] 활 + 깃털 $\rightarrow$ 폭풍 충격파 및 초고속 관통 폭풍살 |
| | `PhantomGlaiveEffect.cs` | `PhantomGlaiveEffect` | [궁수 진화 2] 글레이브 + 치명타의 눈 $\rightarrow$ 메인 글레이브 + 2개 나선형 환영 부메랑 2중 타격 |
| | `StellarRainEffect.cs` | `StellarRainEffect` | [궁수 진화 3] 화살비 + 황금 반지 $\rightarrow$ 2배 밀도 황금 유성 화살비 + 스타더스트 폭발 |
| **Common** | `OrbitingBladesEffect.cs`| `OrbitingBladesEffect` | [공통] 플레이어 주위를 공전하는 수호의 칼날 물리 판정 및 크리티컬 연동 (**단조 증가 만료 타임스탬프 + 사전 할당 정리 버퍼로 0-GC 달성**) |

---

### 4. Magic Forge & Runes (`Assets/src/HappyShoot.Domain/Forge`)
| 파일명 | 주요 클래스 / 모델 | 설명 |
| :--- | :--- | :--- |
| `RuneModifiers.cs` | `RuneModifiers` | 룬이 스킬에 부여하는 수치 변조 제로할당 구조체 (피해/쿨다운/범위 배율, 투사체/관통 증가, 흡혈, 연쇄, 처치폭발, 무료시전, 공명) |
| `RuneDefinition.cs` | `RuneDefinition`, `RuneGrade` | 12종 룬 불변 정의 모델 (**🌟 Phase 2 `DefaultMaxLevel = 10`, `MaxLevel`, 배율 안전 클램핑 `cd>=0.25`/`dmg<=3.0`/`area<=2.5`**) |
| `RuneRegistry.cs` | `RuneRegistry` | 12종 룬(일반 4종, 희귀 4종, 전설 4종) 등록소 |
| `RuneManager.cs` | `RuneManager` | 룬 인스크립션 매니저 (**🌟 Phase 2 `MaxLevel` 강화 상한 차단, `IsMaxLevel`, 진화➔기본 스킬 룬 폴백 매핑, 공명 룬 CDR 부스트**) |
| `ForgeSaveData.cs` | `ForgeSaveData`, `SerializableStringDict` | 마법 대장간 영구 저장 데이터 모델 (룬 레벨, 스킬 슬롯 바인딩, 결정체 레벨/장착, 재련 해금) |

---

### 5. Progression & Skill Tree (`Assets/src/HappyShoot.Domain/Progression`)
| 파일명 | 주요 클래스 / 모델 | 설명 |
| :--- | :--- | :--- |
| `GemType.cs` | `GemType`, `BranchType`, `GemTypeExtensions` | 영구 성장 재화 보석 3종(Ruby=0, Emerald=1, Amethyst=2) 및 3원소 분기(화염/빙결/전격) 열거형 |
| `SkillTreeNodeDef.cs` | `SkillTreeNodeDef`, `NodeEffectType` | GoldCost 필드(150G~1,500G) 및 18개 마법사 성좌 노드 불변 데이터 모델 |
| `SkillTreeSaveData.cs` | `SkillTreeSaveData`, `SerializableDict` | 성좌 스킬 트리 세이브 데이터 (클리어 횟수, 골드, 루비/에메랄드/아메시스트 지갑) |
| `PlayerProgressionFlags.cs` | `PlayerProgressionFlags` | 0-GC 전투 시스템 참조용 속성 특화 효과 플래그 구조체 |
| `SkillTreeManager.cs` | `SkillTreeManager`, `ISkillTreeStorage` | 골드 기반 노드 해금, 50% 골드 환불 각성 리셋, **🌟 Phase 2 골드➔보석 교환(`GoldPerGemCost = 200`, `TryBuyGemWithGold`)**, 진행도 선택 초기화 매니저 |
| `SkillTreeRegistry.cs` | `SkillTreeRegistry` | 🌟 **Phase 2 3클래스 54노드 완전 등록**: 마법사(18) + 전사(18) + 궁수(18) 노드 및 골드 비용 밸런싱(코어 150~500G, 분기 300~1,500G) |
| `SkillTreeApplier.cs` | `SkillTreeApplier` | 해금된 성좌 노드를 `CharacterStats`(공격속도 및 전사 번개 각성 CDR 연동 포함) 및 `PlayerProgressionFlags`로 변환 |
| `ElementalAwakeningProcessor.cs` + `ElementalAwakeningProcessor.OnHit.cs` | `ElementalAwakeningProcessor` (`partial class`) | 🌟 **Phase 2 0-GC 원소 각성 프로세서 & Phase 4 500줄 이하 분할**: 36개 원소 각성 노드 처리 + **`AutoMeteor`/`ChainExplosion`/`StormOverload`/`AutoTurret` 조건 미충족 시 `0.25s` 백오프**로 불필요한 SpatialGrid 풀스캔 차단 |
| `OnboardingTutorialTracker.cs` | `OnboardingTutorialTracker`, `OnboardingTutorialStep` | 🌟 **Phase 3 30초 4단계 온보딩 튜토리얼 상태 머신**: 이동(Move) ➔ 대시(Dash) ➔ 리더 교대(SwitchLeader) ➔ 전술 전환(ToggleTactics) 4단계, 일시정지 중 타이머 정지, 액션 트리거 즉시 완료, 자동 30초 완주, `Skip()` / `Reset()` 지원 |

---

### 6. Pure C# Domain Combat Resolvers (`Assets/src/HappyShoot.Domain/Combat`, Phase 4 신설)
| 파일명 | 주요 클래스 / 구조체 | 설명 |
| :--- | :--- | :--- |
| `SkillCombatResolver.cs` | `SkillCombatResolver` | 🌟 **Phase 4 스킬 전투 리졸버**: 메테오 폭발·화상, 블리자드/글레이셜 카타클리즘 틱·중력 흡인·거대 빙하창 동결·파쇄 폭발, 화살비/스텔라 레인, 윈드/팬텀 글레이브, 폭풍의 활 충격파를 Pure C# Domain(`CombatHitResolver` 경유)으로 완전 이관 |
| `CompanionCombatResolver.cs` | `CompanionCombatResolver` | 🌟 **Phase 4 동료 전투/타겟팅 리졸버**: 전술 지휘(`Assault`/`DefendCore`) 가중치 기반 최우선 타겟 선택 및 전사·궁수·마법사 동료 스킬 타격 판정 중앙화 |
| `BastionCombatResolver.cs` | `BastionCombatResolver` | 🌟 **Phase 4 요새 수호 & 마차 탈출 전투 리졸버**: 아케인 코어 공전 포탑 타격, 5.5m 수호 오라 버프 적용/해제, 슈퍼노바 광역/전멸 데미지 및 바깥 넉백, 차원 마차 추격 몬스터 접촉 피격 판정 |
| `BastionTimelineSimulation.cs` | `BastionTimelineSimulation` | 🌟 **Phase 4 Act 2 120초 요새 수호 시뮬레이터**: 공성 웨이브 스폰 타임라인, 처치 영혼 마력 충전, 120초 최종 초신성 트리거 순수 도메인 상태머신 |
| `EnemyProjectileSimulation.cs` | `EnemyProjectileSimulation` | 🌟 **Phase 4 적 투사체 시뮬레이션**: 해골 화살·암흑 검기·공성 박격포탄의 이동/수명/플레이어·아케인 코어·차원 마차 충돌 판정 0-GC 처리 |
| `BossCombatResolver.cs` | `BossCombatResolver` | 🌟 **Phase 4 보스 패턴 전투 리졸버**: 마그마 장판 틱 피해, 아크리치 영혼 탄막/참격파, 발타자르 화염방사·저격 레이저(바디블록 분산)·지진파 도약·휠윈드 돌진 타격 중앙화 |
| `SideScrollCombatResolver.cs` | `SideScrollCombatResolver` | 🌟 **Phase 4 횡스크롤 차원 모드 전투 리졸버**: 불안정 공허 수정 연쇄 폭발, 피버 가속 링 로드킬 충격파, 차원 핵 근접 접촉 타격 판정 |
| `ElementalReactionResolver.cs` + `ElementalReactionEvents.cs` | `ElementalReactionResolver`, `ElementalReactionType`, `ElementalReactionTriggeredEvent` | 🌟 **Phase 5 원소 반응 콤보 + 보너스 ① 공명 태그**: 융해(화염+빙결, +65% & 3s 취약), 과부하(화염+전격, 3.5m 폭발/넉백/방패병 가드파쇄), 초전도(빙결+전격, 4체 동결/감전 연쇄 & +25% 증폭), 1.0s ICD, 태그 시너지 버프 중 공명(+35% 피해 & 교대 쿨 -1.0s) |
| `CompanionRole.cs` + `CompanionRoleResolver.cs` | `CompanionRole`, `CompanionRoleAbilityTriggeredEvent`, `CompanionRoleResolver` | 🌟 **Phase 5 동료 트라이니티 역할**: 전사 탱커(도발 함성 5.5m 3.5s + 5m 수호 방패막 -12%), 궁수 딜러(약점 표식 +25% + 보스 우선 + HP 30% 이하 처형 +40%), 마법사 서폿(비전 가속 CDR+10%/AP+15%/8% 회복 + 주변 오한/감전 원소 각인) |
| `FieldObjectEvents.cs` + `FieldObjectEntity.cs` + `FieldObjectManager.cs` | `FieldObjectType`, `FieldObjectEntity`, `FieldObjectManager` | 🌟 **Phase 5 필드 인터랙션 오브젝트 4종 (16슬롯 0-GC 풀)**: 폭발 화약통(연쇄기폭 + 5s 화상 + 원소 반응 유도), 회복 성소(파티 35% 회복 + 부활 -8s), 마력 증폭 토템(10s 7m 오라), 황금 자석 수정탑(+80G + 전역 진공 흡인) |
| `DamageMeterTracker.cs` | `DamageMeterTracker`, `DamageMeterReport`, `SkillDamageSummary`, `HeroContributionSummary` | 🌟 **Phase 5 0-GC 결과창 딜 미터기 + 보너스 ③ MVP/칭호**: 32슬롯 고정 배열로 스킬별 누적 피해/DPS/점유율/치명타, 3영웅 기여도, 원소 반응 통계, MVP 영웅 및 자동 플레이 스타일 칭호 집계 |
| `AchievementModels.cs` + `AchievementRegistry.cs` + `AchievementManager.cs` | `AchievementDefinition`, `AchievementRegistry`, `AchievementManager`, `AchievementUnlockedEvent` | 🌟 **Phase 5 도전과제 15종**: 전투·원소 반응·리더 스위칭·필드 오브젝트·Act 1~4 정복·무한 5/10분·50만 딜 마일스톤, 이벤트 기반 감지 및 통합 지갑 개별/일괄 수령 |
| `EndlessModeSimulation.cs` | `EndlessModeSimulation`, `EndlessStepResult` | 🌟 **Phase 5 무한 생존 모드**: 30초마다 웨이브/다항 스케일링 상승, Act 1~4 혼합 몬스터 로스터, 60초마다 5대 보스 순환 러시 |
| `MonsterStageFMotionMath.cs` | `MonsterMotionArchetype`, `MonsterMotionSample`, `MonsterStageFMotionMath` | 🌟 **Phase 7 Stage F 0-GC 몬스터·보스 호응 파츠 모션 수학 코어**: 6대 아키타입 분류, 슬라임 포물선 점프/그림자 분리, 박쥐/와이번/가고일 날개 펄럭임, 공격 예고 경고 눈빛, 7대 보스 `<50%` HP 광폭화 펄스 연산 |
| `HeroStageEShaderMath.cs` | `HeroStageEShaderMath` | 🌟 **Phase 7 Stage E 0-GC 셰이더·2.5D 그림자·검압 먼지·일섬 컷라인 순수 수학 코어**: `ComputeShadow25D`, `ComputeVelocityShear`, `ComputeDustWindDelta`, `ShouldTriggerCutLine` (프레임 안정성 및 도메인 단위 검증) |
| `HeroStageDPartyMath.cs` | `WeaponInfusionElement`, `ForgeRuneGlowTheme`, `HeroCeremonyPoseType`, `HeroEvolutionVisualSnapshot`, `HeroStageDResolver` | 🌟 **Phase 7 Stage D 0-GC 파티 안무·진화·룬 광택·원소 전이 코어**: 플레이어/동료 무기 진화 티어 + 대장간 장착 룬(`CompositeSkill.Rune`) 등급/레벨 스캔으로 오라·부유 룬(0~3개)·광택 테마 산출, 원소 반응/태그-인 무기 전이 및 강림 포즈 매핑 |
| `HeroStageCMotionMath.cs` | `HeroExpressionState`, `HeroExpressionResolver`, `VerletNode2D`, `VerletChain4Solver` | 🌟 **Phase 7 Stage C 0-GC 2차 물리 & 표정 코어**: 고정 4노드 2D Verlet 체인 솔버(`dt`/NaN/최대이탈 클램핑, 2패스 거리 제약, 꼬리 각도/끝점 변위 연산) + 표정 우선순위 리졸버(`Hurt > Happy > AttackFocus > LowHp > Normal`) |
| `HeroWeaponVisualTier.cs` | `HeroWeaponTier`, `WizardStaffElement`, `HeroWeaponVisualState`, `HeroWeaponTierResolver` | 🌟 **Phase 7 Stage B 0-GC 무기 진화 티어 리졸버**: 플레이어/동료 보유 스킬 레벨·궁극 진화(블러드이터/인페르노/대빙하기/기가스톰/폭풍의 활)를 스캔해 3단 진화 무기 및 마법사 원소 지팡이 시각 상태를 즉시 산출 |
| `CharacterMotionConfig.cs` | `CharacterMotionConfigData`, `CharacterMotionRuntime` | 🌟 **Phase 7 Stage A~F 전체 모션 설정 (`v1.0.0`)**: 선행 예비동작·2.5D 플립·관절 파츠·스미어·Verlet 2차 물리·눈 표정·3색 대시·먼지·파티 태그-인·진화 오라·원소 전이·Zero-Blur 셰이더·2.5D 그림자·검압 먼지·일섬 컷라인 + **Stage F `EnableMonsterPartMotion`, `EnableMonsterDangerGlint`** |
| `GameJuiceConfig.cs` | `GameJuicePreset`, `HitWeightTier`, `HitImpactSpec`, `GameJuiceConfigData`, `GameJuiceRuntime`, `HitWeightClassifier` | 🌟 **Phase 6 타격감(Game Juice) 마스터 도메인 설정 & 무게 분류기**: 4단 프리셋(`Off`/`Subtle`/`Standard`/`Overdrive`), 23종 실시간 파라미터, 스킬/속성/크리티컬별 타격 무게·넉백 임펄스·포이즈 피해 분류 |
| `Act3VolcanoSimulation.cs` + `Act4VoidSimulation.cs` | `Act3VolcanoSimulation`, `Act4VoidSimulation`, `VoidRiftAnchor` | 🌟 **Phase 5 Act 3 화산 심연 & Act 4 공허 성채 시뮬레이션**: Act 3 14s 용암 분출(몬스터 화상 역이용) + 화산 군주 이그니스 50% 폭주 / Act 4 16s 파괴 가능 공허 균열(파괴 시 전원 태그-인 쿨 초기화 + 충격파) + 공허 황제 오블리비온 2페이즈 차원 붕괴 |

---

### 7. Unified Save, Meta Shop & Systems
| 파일명 | 주요 클래스 | 설명 |
| :--- | :--- | :--- |
| `UnifiedSaveData.cs` | `UnifiedSaveData` | 🌟 **Phase 2~5 통합 세이브 Schema v3 모델**: 스킬트리·대장간·메타샵·단일 골드 지갑 + `TutorialCompleted` + **Phase 5 `HighestClearedAct`, `Act1~4ClearCount`, `EndlessBest*`, `UnlockedAchievementIds`, `ClaimedAchievementIds`, 누적 통계** (`Assets/src/HappyShoot.Domain/Save/`) |
| `IUnifiedSaveStorage.cs` | `IUnifiedSaveStorage`, `MemoryUnifiedSaveStorage` | 🌟 **Phase 2 통합 세이브 스토리지 추상 인터페이스 및 메모리 테스트 구현체** |
| `UnifiedSaveManager.cs` | `UnifiedSaveManager` | 🌟 **Phase 2~5 통합 세이브 매니저**: 단일 골드 지갑 어댑터, v2➔v3 베테랑 세이브 자동 마이그레이션(`ClearCount >= 1` 시 Act 2·무한 즉시 개방), `IsActUnlocked`/`RecordActClear`/`RecordEndlessRun`, 튜토리얼 상태 관리 |
| `SafeAreaCalculator.cs` | `SafeAreaCalculator`, `SafeAreaSimPreset`, `SafeAreaRect`, `SafeAreaAnchors` | 🌟 **Phase 3 Pure C# SafeArea 정규화 & 노치 시뮬레이터 계산기** (`Assets/src/HappyShoot.Domain/UI/`): 0/음수 해상도 안전 폴백, iPhone Notch / Galaxy PunchHole 프리셋 인셋 계산 |
| `LevelUpQueue.cs` | `LevelUpQueue` | 🌟 **Phase 3 무손실 다중 레벨업 사전 할당 FIFO 큐** (`Assets/src/HappyShoot.Domain/Leveling/`): 동시 다중 레벨업 시 `Enqueue`/`BeginNext`/`CompleteCurrent`/`PendingCount`/`Clear` 무유실 순차 소비 |
| `GameSessionEntity.cs` | `GameSessionEntity` | 인런 세션 상태·타이머·킬·골드 관리 (**🌟 Phase 9 `EnterHubSanctuary()`/`IsHubSanctuary` 허브 상태** + Phase 4~5 Act/Mode 상태 머신: `Act3Volcano`/`Act4VoidCitadel`/`EndlessSurvival`, `AllowFieldObjects`, `ResumeForNextAct(...)` 빌드 유지 연속 전이 + 0-GC `GetFormattedTime()`) |
| `Hub/HubFacilityDefinition.cs` | `HubFacilityType`, `HubFacilityDefinition`, `HubFacilityRegistry` | 🌟 **Phase 9 데이터 주도형 허브 시설 레지스트리**: 경계의 세계수 섬 기본 8종 시설(모닥불·차원 포탈·대장간·보급 마차·트로피 비석·성좌 제단·훈련장·확장 석단) 및 향후 마을 컨텐츠 플러그인 등록 `RegisterFacility(...)` |
| `Hub/HubWalkableRegion.cs` | `HubEllipseZone`, `HubBridgeZone`, `HubWalkableRegion` | 🌟 **Phase 9 0-GC 부유섬·별빛다리 보행 영역**: Unity Physics 없이 타원·회전 사각형 합집합 판정, 절벽 가장자리 부드러운 슬라이딩 `ClampPosition`, 훈련장 구역 판정, 향후 위성섬 동적 확장 `AddIsland`/`AddBridge` |
| `Hub/HubSanctuaryState.cs` | `HubBadgeSnapshot`, `HubSanctuaryState` | 🌟 **Phase 9 0-GC 허브 상태 코어**: O(N) 근접 시설 탐색 `FindNearestInteractable`, 시설 해금/알림 `!` 배지 판정, 훈련장 10초 이동평균 DPS 링버퍼 추적기 |
| `Background/BiomeThemeCatalog.cs` | `BiomeParticleMode`, `RgbaColor`, `BiomeThemeProfile`, `BiomeThemeCatalog` | 🌟 **Phase 11A 전장 바이옴 테마 카탈로그 (`2026-12-25`)**: Act 1~4 고유 테마명·카메라 배경색·타일 틴트·분위기 셰이더 모드/색상/강도·입자 듀얼 팔레트/풍향 정의 + 무한 생존 모드 2웨이브 바이옴 순환 `ResolveEndlessBiome(int wave)` |
| `Background/InfiniteBiomePropLayout.cs` | `BiomePropPlacement`, `InfiniteBiomePropLayout` | 🌟 **Phase 11A 0-GC 결정론적 무한 환경 프롭 레이아웃 (`2026-12-25`)**: `8m×8m` 셀 해시 배치, Act 2 아케인 코어 반경 `4.6m` 비차폐 안전 여백, 마차 탈출 시 중앙 주행로(`|y| < 3.2m`) 비움 + 상하 협곡(`3.6~10.5m`) 랜드마크 부스트, `PerformancePreset`(0/1/2) 밀도 조절 |
| `MetaShopManager.cs` | `MetaShopManager` | 8종 원정대 공용 영구 강화 구매, 100% 무료 환불 및 `UnifiedSaveManager` 단일 골드 지갑 연동 |
| `MetaUpgradeDefinition.cs` | `MetaUpgradeDefinition`, `MetaUpgradeSaveData` | 8종 영구 강화 항목 정의 및 세이브 데이터 모델 |
| `MetaUpgradeApplier.cs` | `MetaUpgradeApplier` | 세이브 데이터를 읽어 플레이어 시작 스탯에 영구 증강 적용 |
| `SpatialGrid2D.cs` / `SpatialTypes.cs` | `SpatialGrid2D<T>`, `Vector2D`, `ISpatialEntity` | 🌟 **Phase 4 보너스 ① O(1) 내부 `Stack<List<T>>` 버킷 풀(cap 512) + 빈 셀 즉시 프루닝 + O(1) 스왑-백 제거 + 멱등 `Register` + `OccupiedCellCount`/`PooledBucketCount`/`PruneEmptyCells()`** 공간 분할 해시 그리드 및 순수 C# 2D 벡터/공간 인터페이스 |
| `ObjectPool.cs` / `IPoolable.cs` | `ObjectPool<T>`, `IPoolable` | 제네릭 무할당 메모리 풀러 및 풀 라이프사이클 인터페이스 |
| `ISaveStorage.cs` | `ISaveStorage` | 메타 세이브 스토리지 추상 인터페이스 |
| `GameSettings.cs` | `GameSettings`, `ISettingsStorage` | 음량/음소거/자동조준/데미지텍스트/화면흔들림/히트스톱/UI스케일 + **🌟 Phase 6 `ShockwaveEnabled` & `GameJuiceIntensity`(0~2)** 영속 설정 도메인 모델 |
| `AppVersion.cs` | `AppVersion` | 앱 공식 단일 버전 레지스트리 (**`v1.1.1`**, `2026-12-24` — Phase 10 레벨 디자인·페이싱·룰 브레이커·리플레이 동기 대격변) |
| `ITimeProvider.cs` / `VirtualTimeProvider.cs` | `ITimeProvider`, `VirtualTimeProvider` | 단위 테스트 및 결정적 시간 제어를 위한 가상 시간 공급자 |
| `WaveStep.cs` | `WaveStep` | 시간축 웨이브 스텝 데이터 모델 |
| `SkillConfigModels.cs` | `ExpConfig`, `SkillConfigData`, `CharacterScaleConfig` | 경험치/몬스터 스탯, 자석 오브 드롭 확률(`VacuumDropChanceDenominator`), 순간 정지 시간(`VacuumFreezeDuration`), 배너 텍스트(`VacuumBannerText`), 캐릭터 3종 외형 크기 설정 직렬화 모델 |

---

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)
- [DashConfigData.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/DashConfigData.cs): 플레이어 대시 스킬 설정 데이터 모델 (쿨타임, 이동거리, 지속시간, 감속곡선 계수 등)
