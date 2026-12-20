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
- **Spatial & Pool**: 0-GC 공간 분할 해시 그리드(`SpatialGrid2D`) 및 제네릭 무할당 풀러

---

## 📂 파일 및 클래스 세부 명세

### 1. Entities & Characters
| 카테고리 | 파일명 | 주요 클래스 / 인터페이스 | 설명 |
| :--- | :--- | :--- | :--- |
| **Player** | `PlayerEntity.cs` | `PlayerEntity`, `ISpatialEntity` | 플레이어 순수 도메인 엔티티. 이동, 스탯/패시브 보유, 피격/대시 무적, 수호 오라 버프, 크리티컬 롤러, **🌟 Phase 2: `AwakeningProcessor`, `SuppressDeathEvent`, 3초 태그 시너지 버프(`SetTagSynergyBuff`), 흡혈 캡 회복(`HealWithLifeStealCap`), 부활(`Revive`), `EffectiveCooldownReduction`, `MonsterThawedEvent` 훅** |
| **Party** | `ExpeditionParty.cs` | `ExpeditionParty` | 🌟 **Phase 2 3영웅 실시간 리더 스위칭 매니저**: 마법사·전사·궁수 영속 `PlayerEntity` 3슬롯, 2.5초 교대 쿨다운, 6초 태그-인 시그니처 스킬 + **3초 태그 시너지 버프**, 오프필드 2.5%/s HP 자연 회복, 20초 부활 타이머, KO 자동 긴급 교대, 전멸 시 단일 `PlayerDiedEvent` 발행, `SyncSharedPassiveToAll` / `HealAllMembers` |
| **Stats** | `CharacterStats.cs` | `CharacterStats` | 기본 크리티컬 확률 10%(0.10f), 치명타 배율(1.5x), 이동속도, 공격력, 방어력, 쿨다운 감소 등 캐릭터 종합 스탯 모델 |
| **Factory** | `PlayerClassFactory.cs` | `PlayerClassFactory`, `CharacterClassType` | 마법사/전사/궁수 생성 팩토리 (피격 무적 `0.45f` 기본 부여, 시작 스킬 분기 및 영웅별 기본 스탯 설정) |
| **Companions** | `CompanionEntity.cs` | `CompanionEntity`, `CompanionType` | AI 동료 순수 도메인 엔티티. **🌟 Phase 2: `CompanionType.Wizard` & `WizardSkillPool` 추가, `SyncSkillsFromPlayer` 동기화**, `RebindOwner(PlayerEntity)`, 패시브 1/3 스케일링, Act 2 전술 지휘 모드(`Assault` / `DefendCore`) |
| | `CompanionTacticsMode.cs` | `CompanionTacticsMode` | 🌟 **동료 전술 지휘 열거형**: `Assault`(플레이어 호위 및 돌격) vs `DefendCore`(아케인 코어 거점 방어 및 공성몹 요격) |
| | `CompanionSkillInstance.cs` | `CompanionSkillInstance` | 컴패니언 개별 스킬 인스턴스 (Lv.1~5 레벨 및 독립 쿨다운 타이머 관리) |
| **Monsters** | `MonsterEntity.cs` | `MonsterEntity` | 몬스터 순수 도메인 엔티티. 이동 AI, 피격(`TakeDamage`, 전방 방패 판정 & 관통 무시 지원), `IsBoss`, **🌟 Phase 2: 완전 동결(`FreezeTimer`/`IsFrozen`/`ApplyFreeze` 보스 40% 감쇄 + `MonsterThawedEvent`), 감전 피해 증폭(`ShockDamageAmplify`)**, 횡스크롤/Act 2 듀얼 타겟팅 AI, 자폭·전방 가드 |
| | `MonsterType.cs` | `MonsterType`, `MonsterDefinition`, `MonsterTargetType` | 7종 일반 + Phase 3 4종 + 3대 보스 + Act 2 공성 4종 + 발타자르 2페이즈 + `PursuitGargoyle` 정의 (`FromConfig` 전 아키타입 정상 매핑) |
| | `MonsterTuningConfig.cs` | `MonsterTuningConfigData`, `BossStatConfig` | 일반 몬스터 7종 및 전체 4대 보스(고블린 킹, 드래곤 핀드, 아크리치 말라카르, 차원의 핵) 스탯 및 광선/장판 패턴 튜닝 데이터 정의 |
| | `MonsterSpawner.cs` | `MonsterSpawner` | 도메인 몬스터 스포너. 1,280 오브젝트 풀링, `SpawnBoss` (`Boss`/`Boss2`/`Boss3` 분기), SpatialGrid2D 공간분할 쿼리, `ActiveCore` 듀얼 타겟팅 지원 |
| **Gems** | `ExpGemEntity.cs` | `ExpGemEntity` | 경험치 보석 필드 드롭 엔티티 (0-GC 풀링, 자석 흡수) |
| | `GemStoneEntity.cs` | `GemStoneEntity` | 보석 3종(루비/에메랄드/아메시스트) 필드 드랍 엔티티 (0-GC 풀링, 자석 흡수) |
| | `VacuumOrbEntity.cs`| `VacuumOrbEntity` | 🌟 200몹 처치 시 드랍되는 진공 자석 구슬 엔티티 (화면 내 경험치/보석 전역 초고속 흡수) |
| | `GemManager.cs` | `GemManager` | 경험치 보석 + 영구 성장 보석 + 자석 오브 통합 풀링 및 화면 내 전역 진공 흡수 관리자 (일반몹 1% 보석, 1/N 자석 오브 드랍) |
| **Projectiles** | `ProjectileEntity.cs` | `ProjectileEntity` | 투사체 관통 적중(`ExtraPierceCount` 지원) 및 미니 AoE 폭발 시 **`CombatHitResolver` 경유(시전자/룬/스킬ID 연동)** 크리티컬·룬·원소각성 판정 지원 |
| | `ProjectileManager.cs` | `ProjectileManager` | 투사체 생성 및 발사자(`caster`), `ActiveRune`, `skillId`, `CritChance`, `CritDamageMultiplier` 주입 관리 |
| **Chests** | `TreasureChestEntity.cs` | `TreasureChestEntity` | 필드에 스폰된 황금 보물상자 도메인 엔티티 |
| | `TreasureChestManager.cs`| `TreasureChestManager` | 보물상자 스폰 및 개봉 비즈니스 로직 |
| **Bastion** | `ArcaneCoreEntity.cs` | `ArcaneCoreEntity` | 🌟 **Act 2 요새 수호 마법 수정 엔티티**: `MaxHealth = 3000f`, `DefenseArmor = 12f`, `AuraRadius = 5.5m`, 0.15초 i-frame, 수호 오라 판정(`IsInsideAura`), 아군 버프(+20% 공격/+15% 이속/+5 HP/s), 마력 에너지 게이지 및 슈퍼노바(`TryReleaseSupernova`, `ForceSupernova`) |
| | `DimensionalCarriageEntity.cs` | `DimensionalCarriageEntity` | 🌟 **Act 2 Step 5 피날레 차원 마차 엔티티**: `MaxHealth = 3000f`, `DefenseArmor = 10f`, `rawDamage <= 0f` 0뎀 가드, 45초 탈출 타임라인, 0.12초 i-frame, 3인 원정대 탑승 앵커 오프셋 연산 |

---

### 2. Events (`EventBus` 기반 발행/구독)
| 파일명 | 주요 이벤트 정의 | 설명 |
| :--- | :--- | :--- |
| `CompanionEvents.cs` | `CompanionRewardSyncEvent` | 마법사 보상(액티브 획득, 레벨업, 패시브) 선택 시 동료 성장 실시간 동기화 |
| `CompanionTacticsEvents.cs` | `CompanionTacticsChangedEvent` | 🌟 **동료 전술 전환 알림 이벤트 (Assault vs DefendCore)** |
| `CarriageEvents.cs` | `CarriageDamagedEvent`, `CarriageDestroyedEvent`, `CarriageProgressUpdatedEvent`, `CarriageEscapedEvent` | 🌟 **Act 2 Step 5 차원 마차 레일슈터 피격/파괴/진행도갱신/탈출완료 도메인 이벤트 집합** |
| `GemStoneEvents.cs` | `GemStoneDroppedEvent`, `GemStoneCollectedEvent` | 보석 3종 필드 드랍 및 자석 수집 알림 도메인 이벤트 |
| `AudioEvents.cs` | `BgmTrackType`, `SoundEffectType` (31종), `PlaySoundEvent`, `PlayBgmEvent` (`BgmTrackType`/페이드 오버로드 + 문자열 하위호환), `StopBgmEvent`, `SetBgmTensionEvent` | 🌟 **Phase 1 확장**: 31종 SFX, 8종 상황별 BGM 트랙 열거형, 긴장도(Low-HP/러시) 동적 오디오 이벤트 |
| `MagicEvents.cs` | `FrostNovaExecutedEvent`, `BlizzardExecutedEvent` (`EnableVortex` 플래그 지원), `GlacialCataclysmExecutedEvent` (중력 흡인/거대 빙하창/파쇄 폭발), `ChainLightningExecutedEvent`, `FireballExplodedEvent`, `MeteorStrikeExecutedEvent`, `MonsterShatteredEvent` | 마법사 마법 발동(블리자드/글레이셜 카타클리즘 대빙하기 폭풍/서리폭발/연쇄번개/화염구/메테오) 및 폭발/빙결 파쇄 도메인 이벤트 집합 |
| `PlayerEvents.cs` | `PlayerDamagedEvent`, `PlayerMovedEvent`, `PlayerSlashExecutedEvent` | 플레이어 이동, 피격 및 칼 휘두르기 궤적/각도/사거리 실행 이벤트 |
| `PartyEvents.cs` | `LeaderSwitchedEvent`, `TagInSkillExecutedEvent`, `PartyMemberRevivedEvent` | 🌟 **Phase 2 3영웅 리더 스위칭, 태그-인 시그니처 스킬 발동, 동료 부활 도메인 이벤트 집합** |
| `MonsterEvents.cs` | `MonsterDamagedEvent`, `DamageType`, `MonsterSpawnedEvent`, `MonsterDiedEvent` (`wasBurning`/`wasChilled`/`wasShocked`), `MonsterThawedEvent` | 몬스터 피격/스폰/사망(상태이상 플래그 포함)/빙결 해동 이벤트 및 속성별 대미지 타입 열거형 |
| `DamageTextEntity.cs` | `DamageTextEntity` | Pure C# 부유 대미지 숫자 엔티티 (데미지 수치, 크리티컬 여부, DamageType 속성, 수명, 알파 페이드) |
| `DamageTextManager.cs` | `DamageTextManager` | 0-Alloc 오브젝트 풀링 기반 부유 대미지 텍스트 스폰, 위치 오프셋, 수명 수명주기 관리자 |
| `BossEvents.cs` | `BossSpawnedEvent`, `BossHealthUpdatedEvent`, `BossDiedEvent` | 보스 스폰/체력 갱신/처치 이벤트 |
| `ChestEvents.cs` | `TreasureChestSpawnedEvent`, `TreasureChestOpenedEvent` | 보물상자 스폰 및 보상 지급 이벤트 |
| `ArcaneCoreEvents.cs` | `ArcaneCoreDamagedEvent`, `ArcaneCoreDestroyedEvent`, `ArcaneCoreHealedEvent`, `ArcaneCoreEnergyChangedEvent`, `ArcaneCoreSupernovaEvent` | 🌟 **Act 2 요새 수호 마법 수정 피격/파괴/회복 및 마력 에너지 충전/초신성 광역 방출 도메인 이벤트 집합** |
| `EvolutionEvents.cs`| `SkillEvolvedEvent` | 9대 스킬 진화 발생 알림 이벤트 |
| `LevelEvents.cs` | `PlayerLevelUpEvent`, `ExpGainedEvent` | 경험치 획득 및 레벨업 이벤트 |
| `SessionEvents.cs` | `GameStateChangedEvent`, `SurvivalTimeUpdatedEvent`, `KillCountUpdatedEvent`, `GoldGainedEvent` | 게임 상태 및 타이머/통계 이벤트 |

---

### 3. Skills, Passives & Evolutions
| 카테고리 | 파일명 | 클래스 / 인터페이스 | 설명 |
| :--- | :--- | :--- | :--- |
| **System** | `CompositeSkill.cs` | `CompositeSkill` | 플레이어 `EffectiveCooldownReduction`(태그 시너지 포함, 최대 75% 캡) 및 룬 모디파이어(`RuneModifiers`) 연동 스킬 조합 엔진 |
| | `CombatHitResolver.cs` | `CombatHitResolver` | 🌟 **Phase 2 0-GC 중앙 전투 타격 파이프라인**: 크리티컬 롤링, 관통(`Pierce`) 룬 전방 방패 무시, 흡혈(`Leech`, 15% MaxHP/s 캡), 연쇄(`Chain`), 처치 폭발(`Detonate`), 원소 각성 훅, 무한 재귀 차단(`isBonusProc`). 도메인 20종 이펙트 + View 6종 매니저 전면 연동 |
| | `ISkillComponents.cs` | `ISkill`, `ISkillTrigger`, `ISkillTargeter`, `ISkillEffect`, `ITickableEffect`, `SkillContext` (`Random`) | 컴포지트 스킬 인터페이스 및 결정론적 난수 포함 실행 컨텍스트 모델 |
| | `AlwaysTrigger.cs` / `CooldownTrigger.cs` | `AlwaysTrigger`, `CooldownTrigger` | 상시 발동 / 쿨다운 기반 스킬 트리거 구현체 |
| | `ClosestEnemyTargeter.cs` / `SelfTargeter.cs` | `ClosestEnemyTargeter`, `SelfTargeter` | 최근접 적 타겟팅(수동/자동) 및 자기 위치 타겟팅 구현체 |
| | `ArcaneExplosionEffect.cs` / `MultiShotEffect.cs` | 레거시 스텁 / 다중 사격 이펙트 | 구형 호환/보존 이펙트 파일 |
| | `SkillConfigModels.cs` | `SkillConfigRoot`, `SkillLevelConfig`, `FireballConfig`, `BlizzardConfig` (`EnableVortex`, `DecalOpacity`), `GlacialCataclysmConfig` (14종 세부 튜닝), `UiScaleConfig`, `WizardStaffOffsetsConfig` & `WizardStaffDirectionOffset` 등 | 스킬별 밸런스 및 비주얼 튜닝 모델 (공격력, 반경, 쿨다운, 지속시간, 틱주기, 감속강도, 볼텍스 On/Off, 장판 투명도, 투사체 크기/속도, 피격 이펙트 투명도/지속시간, UI/폰트 상세 크기 `UiScaleConfig`, **마법사 지팡이 8방향 정밀 위치/회전/크기/반전/소팅오더 튜닝 모델 `WizardStaffOffsetsConfig`**) |
| | `SkillRewardManager.cs` | `SkillRewardManager`, `SkillRewardOption`, `RewardCategory` (`ConsumableBonus`), `PassiveDefinition` | 🌟 **Phase 2 리밸런싱 & Phase 3 이모지 제거**: 패시브 6슬롯 상한(`MaxPassiveSlots = 6`), 진화 시너지 패시브 **2.5배 가중치**, 리롤 제외(`excludeIds`), 풀빌드 폴백 보상(파티 회복/보너스 골드), 타이틀/설명 Raw Unicode 이모지 0건 정리 |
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
| **Common** | `OrbitingBladesEffect.cs`| `OrbitingBladesEffect` | [공통] 플레이어 주위를 공전하는 수호의 칼날 물리 판정 및 크리티컬 연동 |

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
| `ElementalAwakeningProcessor.cs` | `ElementalAwakeningProcessor` | 🌟 **Phase 2 0-GC 원소 각성 프로세서**: 마법사·전사·궁수 36개 원소 각성 노드 효과(화염 확산/폭발, 빙결/파쇄, 감전 과부하/연쇄 등) 및 `ComputeBurnDot`/`ComputeShockDot`(`passive_ignition`/`passive_overcharge` +15%/lv) 중앙 처리 |
| `OnboardingTutorialTracker.cs` | `OnboardingTutorialTracker`, `OnboardingTutorialStep` | 🌟 **Phase 3 30초 4단계 온보딩 튜토리얼 상태 머신**: 이동(Move) ➔ 대시(Dash) ➔ 리더 교대(SwitchLeader) ➔ 전술 전환(ToggleTactics) 4단계, 일시정지 중 타이머 정지, 액션 트리거 즉시 완료, 자동 30초 완주, `Skip()` / `Reset()` 지원 |

---

### 6. Unified Save, Meta Shop & Systems
| 파일명 | 주요 클래스 | 설명 |
| :--- | :--- | :--- |
| `UnifiedSaveData.cs` | `UnifiedSaveData` | 🌟 **Phase 2~3 통합 세이브 Schema v2 모델**: 스킬트리·대장간·메타샵(`SerializableDict MetaUpgradeLevels` 미러)·단일 골드 지갑 + **Phase 3 `TutorialCompleted` 영속화** (`Assets/src/HappyShoot.Domain/Save/`) |
| `IUnifiedSaveStorage.cs` | `IUnifiedSaveStorage`, `MemoryUnifiedSaveStorage` | 🌟 **Phase 2 통합 세이브 스토리지 추상 인터페이스 및 메모리 테스트 구현체** |
| `UnifiedSaveManager.cs` | `UnifiedSaveManager` | 🌟 **Phase 2~3 통합 세이브 매니저**: 단일 골드 지갑 어댑터, 레거시 3종 마이그레이션(`frost_nova`➔`blizzard`), **Phase 3 `IsTutorialCompleted` / `MarkTutorialCompleted()` / `ResetTutorial()` 및 베테랑 세이브(`ClearCount >= 1 || TotalRunsPlayed >= 2`) 자동 완료 스킵** |
| `SafeAreaCalculator.cs` | `SafeAreaCalculator`, `SafeAreaSimPreset`, `SafeAreaRect`, `SafeAreaAnchors` | 🌟 **Phase 3 Pure C# SafeArea 정규화 & 노치 시뮬레이터 계산기** (`Assets/src/HappyShoot.Domain/UI/`): 0/음수 해상도 안전 폴백, iPhone Notch / Galaxy PunchHole 프리셋 인셋 계산 |
| `LevelUpQueue.cs` | `LevelUpQueue` | 🌟 **Phase 3 무손실 다중 레벨업 사전 할당 FIFO 큐** (`Assets/src/HappyShoot.Domain/Leveling/`): 동시 다중 레벨업 시 `Enqueue`/`BeginNext`/`CompleteCurrent`/`PendingCount`/`Clear` 무유실 순차 소비 |
| `GameSessionEntity.cs` | `GameSessionEntity` | 인런 세션 상태·타이머·킬·골드 관리 (**🌟 Phase 2 `TrySpendGold` 인런 골드 리롤 소비 지원**) |
| `MetaShopManager.cs` | `MetaShopManager` | 8종 원정대 공용 영구 강화 구매, 100% 무료 환불 및 `UnifiedSaveManager` 단일 골드 지갑 연동 |
| `MetaUpgradeDefinition.cs` | `MetaUpgradeDefinition`, `MetaUpgradeSaveData` | 8종 영구 강화 항목 정의 및 세이브 데이터 모델 |
| `MetaUpgradeApplier.cs` | `MetaUpgradeApplier` | 세이브 데이터를 읽어 플레이어 시작 스탯에 영구 증강 적용 |
| `SpatialGrid2D.cs` / `SpatialTypes.cs` | `SpatialGrid2D<T>`, `Vector2D`, `ISpatialEntity` | 2D 공간 분할 해시 그리드 및 순수 C# 2D 벡터/공간 인터페이스 |
| `ObjectPool.cs` / `IPoolable.cs` | `ObjectPool<T>`, `IPoolable` | 제네릭 무할당 메모리 풀러 및 풀 라이프사이클 인터페이스 |
| `ISaveStorage.cs` | `ISaveStorage` | 메타 세이브 스토리지 추상 인터페이스 |
| `GameSettings.cs` | `GameSettings`, `ISettingsStorage` | 음량/음소거/자동조준/데미지텍스트/화면흔들림/UI스케일 등 게임 환경 설정 도메인 모델 |
| `AppVersion.cs` | `AppVersion` | 앱 공식 단일 버전 레지스트리 (`v0.7.0`, `2026-12-20`) |
| `ITimeProvider.cs` / `VirtualTimeProvider.cs` | `ITimeProvider`, `VirtualTimeProvider` | 단위 테스트 및 결정적 시간 제어를 위한 가상 시간 공급자 |
| `WaveStep.cs` | `WaveStep` | 시간축 웨이브 스텝 데이터 모델 |
| `SkillConfigModels.cs` | `ExpConfig`, `SkillConfigData`, `CharacterScaleConfig` | 경험치/몬스터 스탯, 자석 오브 드롭 확률(`VacuumDropChanceDenominator`), 순간 정지 시간(`VacuumFreezeDuration`), 배너 텍스트(`VacuumBannerText`), 캐릭터 3종 외형 크기 설정 직렬화 모델 |

---

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)
- [DashConfigData.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/DashConfigData.cs): 플레이어 대시 스킬 설정 데이터 모델 (쿨타임, 이동거리, 지속시간, 감속곡선 계수 등)
