# 🧪 HappyShoot Tests & Tools Map (`TESTS_AND_TOOLS_MAP`)

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)

> **경로**: `Assets/tests/`, `Assets/Editor/`, `scripts/`, `.github/workflows/`  
> **특징**: 총 **383개(61개 파일) NUnit 단위 테스트 스위트 100% ALL PASS (FAILED 0, SKIPPED 0)** — Domain 346 + View 37 (`v1.0.0`), 라이선스 불필요 ~8~30초 Fast-Track PR CI, 원클릭 크로스플랫폼 에디터 빌드(Windows / Android IL2CPP ARM64)·애셋 파이프라인 자동화 및 GitHub Actions CI/CD 파이프라인

---

## 🏛️ 테스트 및 인프라 구조 요약

- **Domain Tests (`Assets/tests/HappyShoot.Domain.Tests`)**: 순수 C# 도메인 모델, 계산 공식, 스킬/패시브, 상태이상, 룬 인스크립션 단위 테스트
- **View Tests (`Assets/tests/HappyShoot.View.Tests`)**: 지팡이 피벗/파지 위치, 스프라이트 포맷 및 규격 무결성 테스트
- **Editor Automation (`Assets/Editor`)**: Unity 에디터 상단 메뉴 원클릭 Windows / Android (APK/AAB) 빌드
- **CI/CD Automation (`.github/workflows`)**: GitHub Actions 기반 원격 자동 빌드, 아티팩트 압축 및 릴리스 배포

---

## 📂 파일 및 세부 명세

### 1. NUnit 단위 테스트 스위트 (61개 파일, 383개 케이스 — Phase 7 Stage F `v1.0.0` 기준 383/383 100% ALL PASS, FAILED 0)
| 테스트 스위트 파일 | 대상 모듈 | 주요 검증 내용 |
| :--- | :--- | :--- |
| `Phase7StageFMotionLabTests.cs` + `Phase7StageFViewTests.cs` | `AppVersion`, `MonsterStageFMotionMath`, `MonsterMotionChoreographer`, `SkillTuningUiBuilder`, `SkillTuningMotionLabConfigurator` | 🌟 **Phase 7 Stage F 몬스터 파츠 모션 & 모션 놀이터 테스트 (Domain 5 + View 4 = 9종 100% ALL PASS)**: `AppVersion v1.0.0` 검증, 몬스터 6대 아키타입·점프/날개/경고눈빛/보스 광폭화 수학, 슬라임 2.5D 그림자 분리·박쥐 날개 펄럭임·보스 관절 파츠·경고 눈빛 틱, `🎭 모션 놀이터` 탭 등록·버튼/슬로우모션/진화 프리뷰 동작 검증 (`docs/TEST_RESULTS_PHASE7_STAGE_F.txt`) |
| `Phase7StageEShaderTests.cs` + `Phase7StageEViewTests.cs` | `HeroStageEShaderMath`, `HeroChibiUnlit.shader`, `HeroChibiShaderController`, `HeroDynamicShadowView`, `BackgroundAmbientDustView`, `ImpactCutLineVfxView` | 🌟 **Phase 7 Stage E Zero-Blur 셰이더·2.5D 그림자·검압 먼지·일섬 컷라인 테스트 (Domain 5 + View 4 = 9종 100% ALL PASS)**: `HeroChibiUnlit` 셰이더 0에러 로드 및 림/광택/전단 `MaterialPropertyBlock` 갱신·OFF 제로화, 도약 시 2.5D 그림자 축소·연화, 28개 부유 먼지 검압 충격파 및 지수 감쇠, 16슬롯 일섬 컷라인 포이즈 파괴(2중)/강타 크리 필터 및 재활용 검증 (`docs/TEST_RESULTS_PHASE7_STAGE_E.txt`) |
| `Phase7StageDPartyTests.cs` + `Phase7StageDViewTests.cs` | `HeroStageDResolver`, `HeroVisualEvolutionController`, `ElementalWeaponInfusionView`, `HeroStageDActionAnimator`, `PartyTagInChoreographer`, `PartyTacticsAndCeremonyView` | 🌟 **Phase 7 Stage D 파티 태그-인·시각 진화·원소 무기 전이·세리머니 테스트 (Domain 6 + View 5 = 11종 100% ALL PASS)**: Lv.1→Lv.5→궁극진화 + 대장간 12종 룬 광택/부유 룬(0~3개) 리졸빙, 원소 반응/태그-인 속성 전이, 진화 오라/공전 룬 활성·토글, 7종 강림/전술/승리 포즈 3영웅 틱, 3초 시너지 공명선 및 보스/승리 세리머니 이벤트 연동 (`docs/TEST_RESULTS_PHASE7_STAGE_D.txt`) |
| `Phase7StageCCharmTests.cs` + `Phase7StageCViewTests.cs` | `VerletChain4Solver`, `HeroExpressionResolver`, `HeroEyeExpressionView`, `HeroCharacterRigView`, `FootstepDustPoolView`, `MainMenuHeroPreviewAnimator` | 🌟 **Phase 7 Stage C 2차 물리·표정·3색 대시·먼지·메인 메뉴 테스트 (Domain 6 + View 5 = 11종 100% ALL PASS)**: 4노드 Verlet 휴식/바람/프레임스파이크 NaN 안정성/급정지 전방 출렁임, 표정 우선순위(`Hurt>Happy>Attack>LowHp>Normal`), 3영웅×6종 `FilterMode.Point` 눈 스프라이트 & `Back`/`BackDiagonal` 숨김, 3영웅 대시·표정·4초 대기 이스터에그 통합 틱, 32슬롯 O(1) 먼지 풀 재활용 & 바이옴 색상 분기, 메인 메뉴 프리뷰 오버레이 검증 (`docs/TEST_RESULTS_PHASE7_STAGE_C.txt`) |
| `Phase7StageBRigTests.cs` + `Phase7StageBAssetsTests.cs` | `HeroWeaponTierResolver`, `CharacterMotionConfigData`, `ArtPackCatalog`, `HeroPartSpriteCatalog`, `HeroCharacterRigView` | 🌟 **Phase 7 Stage B 파츠 리깅 & 고화질 무기 테스트 (Domain 6 + View 4 = 10종 100% ALL PASS)**: 3영웅·동료 무기 3단 진화/원소 지팡이 티어 리졸빙, `ArtPackCatalog` 내 무기 19종(`FilterMode.Point`) & 영웅 파츠 42종 전량 로드, `HeroCharacterRigView` 관절 자식 계층(`Head`/`FootLeft`/`FootRight`/`HandFront`/`HandBack`/`Cape`) 및 `GetCompositeGhostSprite()` 무결성 검증 (`docs/TEST_RESULTS_PHASE7_STAGE_B.txt`) |
| `Phase7StageAMotionTests.cs` | `CooldownTrigger`, `CompositeSkill`, `CompanionSkillInstance`, `SkillAnticipationEvent`, `CharacterMotionConfigData`, `CharacterMotionRuntime`, `SkillConfigData` | 🌟 **Phase 7 Stage A 모션 코어 & 0ms 선행 예비동작 테스트 (9종 100% ALL PASS)**: `CooldownTrigger.RemainingSeconds` 감쇠/클램프, `CompositeSkill` 리드타임 내 1회성 `SkillAnticipationEvent` 발행·트리거 후 리셋·0.25s 미만 단쿨 스킵·설정 OFF 억제·실제 스킬 발동 0ms 무지연 검증, `CompanionSkillInstance.TryConsumeAnticipation` 1회성 소비/리셋, `CharacterMotionConfigData` 기본값·클램핑·`CharacterMotionRuntime` 리셋 (`docs/TEST_RESULTS_PHASE7_STAGE_A.txt`) |
| `Phase6GameJuiceTests.cs` | `GameJuiceConfigData`, `HitWeightClassifier`, `MonsterEntity.PhysicsAndPoise`, `MonsterSpawner`, `CombatHitResolver`, `DamageTextEntity`, `GameSettings`, `SkillConfigData`, `AppVersion` | 🌟 **Phase 6 타격감(Game Juice) 대격변 테스트 (18종 100% ALL PASS)**: `AppVersion v0.9.5`, 4단 프리셋(`Off`/`Subtle`/`Standard`/`Overdrive`), 5티어 무게/크리 분류, 지수 감쇠 물리 넉백, 횡스크롤 X축 전용 넉백 보호, 무게 저항(슬라임 vs 보스), 포이즈 강인도 버팀·파괴·3초 재생, 방패 가드 플래그, 넉백 볼링 연쇄 충돌·쿨다운·프레임 예산 캡·경량 화살 미발동, 방향성 피격/처치 이벤트, `OnDespawn` 리셋, 포물선 데미지 텍스트, `ShockwaveEnabled`/`GameJuiceIntensity` 영속화, 강공격 기본 쉐이크 정상화 (`docs/TEST_RESULTS_PHASE6_GAME_JUICE.txt`) |
| `Phase5ElementalAndRoleTests.cs` | `ElementalReactionResolver`, `CompanionRoleResolver`, `CompanionCombatResolver`, `MonsterEntity`, `MonsterDefinition`, `PlayerEntity` | 🌟 **Phase 5 원소 반응 콤보 & 동료 트라이니티 역할 테스트 (15종 100% ALL PASS)**: 융해(화염+빙결/빙결+화염)·과부하(폭발/넉백/방패병 가드파쇄)·초전도(동결/감전 연쇄 & +25% 증폭), 1.0s ICD, 보너스 ① 공명 태그 콤보(+35% 피해 & 교대 쿨 -1.0s), 전사 탱커 도발/수호 방패막(-12%), 궁수 딜러 약점 표식/보스 우선/처형(+40%), 마법사 서폿 비전 가속/치유/원소 각인, Act 3~4 신규 8종 정의 & 보스 플래그 |
| `Phase5WorldMeterAndModesTests.cs` | `UnifiedSaveManager`, `GameSessionEntity`, `ExpeditionParty`, `FieldObjectManager`, `DamageMeterTracker`, `AchievementManager`, `EndlessModeSimulation`, `Act3VolcanoSimulation`, `Act4VoidSimulation` | 🌟 **Phase 5 필드 오브젝트·딜 미터기·도전과제·무한·Act 3~4 테스트 (16종 100% ALL PASS)**: `AppVersion v0.9.0`, Schema v2→v3 마이그레이션, Act 1→2→3→4 순차 해금 & `ResumeForNextAct` 빌드 유지 전이, 화약통 연쇄기폭+융해/성소/토템/자석 수정탑, 딜 미터기 Top 6·영웅 기여·MVP/칭호, 도전과제 15종 해금/일괄 수령, 무한 30초 웨이브 & 60초 5대 보스 순환 러시, Act 3 용암 분출/이그니스 폭주, Act 4 공허 균열 태그 초기화/오블리비온 2페이즈 (`docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt`) |
| `Phase4SpatialAndSessionTests.cs` | `SpatialGrid2D<T>`, `GameSessionEntity`, `SessionEvents`, `AppVersion`, `PlayerEntity` | 🌟 **Phase 4 공간 그리드 & 세션 상태 머신 테스트 (13종 100% ALL PASS)**: `SpatialGrid2D` 내부 버킷 풀 재사용/상한 512 클램핑/빈 셀 즉시 프루닝/O(1) 스왑-백/멱등 `Register`/`Clear()` 재활용, `GameSessionEntity` Act/Mode 상태 전이(`TopDownSurvival`/`SideScrollTrial`/`BastionDefense`/`CarriageEscape`/`Sandbox`), `AllowPartySwitching`/`AllowStandardSpawning`, `GetFormattedTime()` 0-GC 캐싱, `PlayerLoadoutChangedEvent`, `AppVersion v0.8.0` |
| `Phase4DomainCombatTests.cs` | `SkillCombatResolver`, `CompanionCombatResolver`, `BastionCombatResolver`, `BastionTimelineSimulation`, `EnemyProjectileSimulation`, `BossCombatResolver`, `SideScrollCombatResolver` | 🌟 **Phase 4 7대 Pure C# Domain Combat Resolver 테스트 (13종 100% ALL PASS)**: 메테오 폭발·화상, 블리자드/글레이셜 카타클리즘 틱·중력 흡인·빙하창 동결·파쇄, 화살비/글레이브/폭풍의 활, 동료 전술 타겟팅 & 스킬 타격, 아케인 코어 포탑/오라/슈퍼노바 넉백, Act 2 120초 타임라인, 적 투사체 충돌(플레이어/코어/마차), 발타자르 레이저 바디블록 분산 & 보스 장판, 횡스크롤 공허 수정/로드킬/차원 핵 |
| `Phase3UiUxAndMobileTests.cs` | `AppVersion`, `SafeAreaCalculator`, `LevelUpQueue`, `OnboardingTutorialTracker`, `UnifiedSaveManager`, `SkillRewardManager` | 🌟 **Phase 3 UI/UX & 모바일 대응 테스트 (16종 100% ALL PASS)**: 1) `AppVersion`, 2~4) `SafeAreaCalculator` 노치 정규화·0/음수 해상도 폴백·iPhone/Galaxy 시뮬레이션 프리셋, 5~8) `LevelUpQueue` 단건/버스트 FIFO/활성 중 추가/초기화, 9~13) `OnboardingTutorialTracker` 4단계 액션 트리거·일시정지 타이머 정지·30초 자동 완주·스킵·리셋, 14~15) `UnifiedSaveManager` `TutorialCompleted` 영속화/리셋 & 베테랑 세이브 자동 완료 스킵, 16) `SkillRewardManager` 생성 문자열 Raw 이모지 0건 (`docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt`) |
| `Phase2ProgressionTests.cs` + `Phase2PartyAndCombatTests.cs` | `SkillTreeRegistry`, `SkillTreeManager`, `ElementalAwakeningProcessor`, `RuneManager`, `SkillEvolutionManager`, `CombatHitResolver`, `ExpeditionParty`, `CompanionEntity`, `SkillRewardManager`, `GameSessionEntity`, `UnifiedSaveManager` | 🌟 **Phase 2 성장·경제 & 3영웅 리더 스위칭 테스트 (20종 100% ALL PASS, Phase 4 500줄 이하 2분할)**: 3클래스 54노드 성좌, 200G➔보석 교환, 36 원소 각성, 룬 `MaxLevel=10` & 진화 승계, `CombatHitResolver` 관통/흡혈/연쇄/폭발, `ExpeditionParty` 리더 스위칭·태그-인·시너지·부활·KO 교대, `CompanionType.Wizard`, 패시브 6슬롯·리롤, `UnifiedSaveManager` (`docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`) |
| `Phase1GameFeelAndAudioTests.cs` | `AudioEvents`, `GameSettings`, `AppVersion` | 🌟 **Phase 1 전투 손맛 & 오디오 회귀 테스트 (6종 100% ALL PASS)**: 1) `PlayBgmEvent(BgmTrackType)` 오버로드, 2) 레거시 `string` 생성자 하위 호환, 3) `SetBgmTensionEvent` 발행/해제, 4) 신규 `SoundEffectType` 9종 발행, 5) `GameSettings.HitStopEnabled` 영속화 및 이벤트 발행, 6) `AppVersion` 버전 형식 동기화 (`docs/TEST_RESULTS_PHASE1_GAMEFEEL_AND_ASSETS.txt`) |
| `Phase0StabilizationTests.cs` | `CompositeSkill`, `MonsterDefinition`, `MonsterEntity`, `MonsterSpawner`, `PlayerEntity`, `CompanionEntity`, `DimensionalCarriageEntity` | 🌟 **Phase 0 지혈 회귀 테스트 (6종 100% ALL PASS)**: 1) 플레이어 CDR 적용 및 75% 캡, 2) `FromConfig` Phase 3 4종+`PursuitGargoyle` 반환, 3) `IsBoss` 및 `SpawnBoss(Boss2)` 검증, 4) 피격/대시 i-frame 및 수호 오라 버프, 5) `CompanionEntity.RebindOwner` & 전술 이벤트, 6) 마차 0/음수 데미지 가드 (`docs/TEST_RESULTS_PHASE0_STABILIZATION.txt`) |
| `DimensionalCarriageTests.cs` | `DimensionalCarriageEntity`, `CarriageEvents`, `MonsterType` | 🌟 **Act 2 Step 5 피날레 차원 마차 레일슈터 탈출전 검증 (6종 100% ALL PASS)**: 1) 차원 마차 초기 스탯(HP 3,000, Armor 10, Progress 0.0, Speed 1.0) 불변식 검증, 2) 방어력 기반 피해 감쇄 및 0.12s i-frame(무적시간) 연타 방지 검증, 3) 45초 탈출 진행도(`UpdateProgress`) 누적 및 1.0 도달 시 `CarriageEscapedEvent` 단일 발행 검증, 4) 치명상 피격 시 `CarriageDestroyedEvent` 발행 및 HP 0 클램핑 검증, 5) 3인 원정대(마법사/전사/궁수) 마운트 앵커 오프셋 추적 검증, 6) 추격 가고일(`PursuitGargoyle`) 마차 우선 돌진 및 하이브리드 타겟팅 스탯 검증 (`docs/TEST_RESULTS_ACT2_STEP5_WAGON.txt`) |
| `BalthazarBossTests.cs` | `MonsterDefinition`, `MonsterEntity`, `EventBus` | 🌟 **Act 2 Step 4 보스 발타자르 2단 페이즈 검증 (4종 100% ALL PASS)**: 1) 공성 전차(HP 65,000, 속도 1.4, 피해 55, Core 타겟팅) & 광폭화 본체(HP 40,000, 속도 3.8, 피해 70, Hybrid 타겟팅) 스탯 불변식 검증, 2) 공성 전차 코어 우선 돌진 및 원거리 플레이어 무시 검증, 3) 광폭화 본체 하이브리드 거리 기반 최근접 타겟팅(플레이어 vs 코어) 검증, 4) 전차 파괴 시 `MonsterDiedEvent` 발행 검증 (`docs/TEST_RESULTS_ACT2_STEP4_BALTHAZAR.txt`) |
| `SiegeMonsterAiTests.cs` | `MonsterEntity`, `MonsterSpawner`, `ArcaneCoreEntity` | 🌟 **Act 2 공성 몬스터 4종 & 듀얼 타겟팅 AI 검증 (11종 100% ALL PASS)**: 1) 공성 프리셋 타겟 모드 검증(골렘/박격포=Core, 고블린/방패병=Core/Hybrid), 2) 공성 골렘 코어 우선 돌진 및 코어 타격 시 2배 피해(100 raw - 10 armor = 90), 3) 폭탄 고블린 2m 접근 시 1.5s 카운트다운 돌입 및 150 AoE 광역 자폭, 4) 철갑 방패병 전방 160° 가드(`IsFrontalGuard`) 85% 피해 차단(15%만 피격) 및 후방 측면 공격 100% 정상 피격, 5) 코어 부재/파괴 시 플레이어 정상 폴백, 6) 아케인 코어 스탯/방어력/i-frame/오라 5m 판정 |
| `CompanionTacticsTests.cs` | `CompanionEntity`, `EventBus` | 🌟 **Act 2 Step 3 동료 전술 지휘 시스템 검증 (4종 100% ALL PASS)**: 1) 기본 전술 모드 `Assault` 검증, 2) `SetTacticsMode` 호출 시 모드 전환 및 `CompanionTacticsChangedEvent` 단일 발행, 3) `ToggleTacticsMode` 호출 시 `Assault` $\leftrightarrow$ `DefendCore` 상호 순환 토글, 4) 동일 모드 재설정 시 중복 이벤트 억제 검증 |
| `ArcaneCoreEntityTests.cs` | `ArcaneCoreEntity`, `ArcaneCoreEvents` | 🌟 **Act 2 요새 수호 마법 수정 & 슈퍼노바 검증 (11종 100% ALL PASS)**: 기본 스탯(HP 2500, 방어력 15, 오라 5m), 고정 방어력 감쇄(최소 1뎀 보장), 0.15초 무적시간(i-frame) 연속타격 차단, 치명상 파괴 이벤트, 최대체력 회복 클램핑, 반경 5m 오라 진입 판정, **마력 에너지 축적 및 1.0 클램핑, `ArcaneCoreEnergyChangedEvent` 발행, 100% 충전 시 `TryReleaseSupernova` 발동 및 에너지 0 리셋, 120s 도달 시 `ForceSupernova` 전방위 즉사 발동 검증 (`DirectAct2TestRunner` 29종 ALL PASS)** |
| `SandboxResetTests.cs` | `SkillTreeManager`, `GameSessionEntity`, `MetaShopManager`, `RuneManager` | 샌드박스 진행도 선택 초기화 6종 테스트: 1) 재화(골드/루비/에메랄드/자수정) 0 리셋, 2) ClearCount 0 리셋으로 전사/궁수 잠금, 3) 노드 레벨 및 각성 분기 초기화, 4) GameSession 골드 0 및 GoldGainedEvent 발행, 5) MetaShop 골드 0 및 업그레이드 초기화, 6) Magic Forge 룬/결정체/리포지 초기화 (6개 테스트 100% ALL PASS) |
| `RuneSystemTests.cs` | `RuneManager`, `CompositeSkill` | 12종 룬 등록, 지갑 보석 차감 해금, 레벨업 강화 수치 스케일링, 스킬 슬롯 장착/해제, CompositeSkill 실시간 룬 주입 및 쿨다운 단축/무료시전 검증 (5개 테스트) |
| `WizardStaffPlacementTests.cs`| `WizardWeaponPlacementHelper` | 마법사 8방향+정면/후면 지팡이 오른손 1:1 스냅, 각도, flipX, 소팅오더, 캐스팅 펄스 고도화 및 중심 고정 검증 (11개 테스트) |
| `WarriorSkillsTests.cs` | 전사 스킬군 | 지면 강타 도메인 반경 검증, 휠윈드 360도 전방위 4방향 타격, 휠윈드 레벨업 대미지/반경 스케일링, 블러드 이터 150도 전방 부채꼴 적중 및 라이프스틸 회복 |
| `WizardSkillsTests.cs` | 마법사 스킬군 | 화염구 스플래시 판정 및 데미지, 서리 폭발 360도 전방위 적 피격, 연쇄 번개 4회 전이 타격, 블리자드 타겟팅 소환/시전자 fallback/레벨업 스케일링/마법사 시작 스킬 선택 검증, 마법사 팩토리 스탯, 타 클래스 스킬 배제 |
| `GreatswordSlashTests.cs` | `GreatswordSlashEffect` | 전방 150도 궤적 적 피격, 궤적 반대편 적 무피격, 사거리 밖 적 무피격, `PlayerSlashExecutedEvent` 및 사운드 이벤트 발행 |
| `OrbitingBladesTests.cs` | `OrbitingBladesEffect` | 오비탈 궤도 위치 계산 및 회전 충돌 다중 타격 |
| `SkillEvolutionTests.cs` | `SkillEvolutionManager` | 9대 진화 레시피 합성, 진화 카드 우선순위 추천, 궁극기 진화 후 기본 스킬 선택지 완전 제외 |
| `PassiveItemsTests.cs` | 패시브 9종 | `passive_crit`(치명타의 눈) 레벨업 시 크리티컬 확률 +8% 및 크리티컬 배율 +5% 누적 증가 등 |
| `CriticalStrikeTests.cs` | 치명타 시스템 | 기본 크리 10% 검증, 100% 확정 크리티컬 피해량 배율(2.5x) 연산, `MonsterDamagedEvent.IsCritical` 플래그 발행 |
| `StatusEffectTests.cs` | 상태이상 시스템 | 오한 40% 감속 및 만료 시 정상 복구, 7초 화염 DoT 틱 누적, 7초 감전 DoT 틱 누적, 오한 사망 시 `MonsterShatteredEvent` 발행, 메테오 스트라이크 화상 DoT |
| `LevelSystemTests.cs` | `LevelSystem`, 경험치 | 레벨업 경험치 스케일링 및 경험치 증가분 대비 몹 체력 배율(`MobHpScalingRatio`) 연산 검증 |
| `MonsterVarietyTests.cs` | 몬스터 아키타입 | 4종 아키타입 스탯, 해골 원거리 카이팅 AI, 보스 스폰/피격/사망 이벤트 |
| `TreasureChestTests.cs` | 보물상자 | 상자 스폰, 접근 오픈 및 보상 지급, 보스 사망 시 상자 자동 드랍 |
| `GameSessionTests.cs` | `GameSessionEntity` | 세션 생명주기, 시간 틱, 킬 수/골드 누적, 일시정지, 게임오버/승리 전이 (13개 테스트) |
| `MetaShopTests.cs` | `MetaShopManager` | 골드 추가, 업그레이드 레벨별 구매/차감, 최대 레벨 초과 구매 방지, 100% 환불 골드 계산 |
| `MetaSaveDataTests.cs` | 메타 세이브 데이터 | 업그레이드 데이터 직렬화 및 `MetaUpgradeApplier` 스탯 반영 공식 |
| `AudioEventsTests.cs` | 사운드 이벤트 | 사운드 및 BGM 도메인 이벤트 발행, 수신, 페이로드 정합성 |
| 기타 핵심 단위 테스트 | Core Systems | `PlayerEntityTests`, `MonsterEntityTests`, `MonsterSpawnerTests`, `CharacterClassTests`, `CompanionTests`, `SkillCompositionTests`, `SkillRewardTests`, `SkillTreeManagerTests`, `RangerReworkSkillsTests`, `ObjectPoolTests`, `SpatialGridTests`, `ExpGemTests`, `ProjectileTests`, `WaveTimelineTests`, `DamageTextTests`, `EventBusTests`, `TimeProviderTests` |

---

### 2. Editor Build & Asset Automation (`Assets/Editor`)
| 파일명 | 주요 클래스 / 메서드 | 기능 및 설명 |
| :--- | :--- | :--- |
| `BuildScript.cs` | `BuildScript` | **원클릭 에디터 상단 메뉴 & 헤드리스 배치모드 자동화 빌드 스크립트 (Phase 4 Android IL2CPP ARM64 강화)**<br>• `HappyShoot > Build > Build Windows 64-bit` / `Android (APK/AAB)`<br>• `NamedBuildTarget.Android` 기준 `ScriptingImplementation.IL2CPP` + `AndroidArchitecture.ARM64` 강제 적용 및 `bundleVersion`/`versionCode` 검증 |
| `Phase1AssetPipelineTool.cs` + `Phase1AudioPipelineBuilder.cs` | `Phase1AssetPipelineTool`, `Phase1AudioPipelineBuilder` | 🌟 **Phase 1 에셋 팩 & 아틀라스·믹서 자동화 파이프라인 (Phase 4 500줄 이하 2분할)**: 오디오 임포트/믹서/카탈로그(`Phase1AudioPipelineBuilder`) 및 71 스프라이트/`SpriteAtlas` v2/`ArtPackCatalog` 일괄 생성 |
| `Phase3UiIconGenerator.cs` + `Phase3UiIconDrawPrimitives.cs` | `Phase3UiIconGenerator`, `Phase3UiIconDrawPrimitives` | 🌟 **Phase 3 52종 판타지 UI 아이콘 결정론적 생성기 (Phase 4 500줄 이하 2분할)**: 64×64 PNG 52종 + 512×512 TMP 스프라이트 시트 + 기본 도형 드로잉 프리미티브 분리 |
| `Phase7CharacterArtPipelineTool.cs` + `Phase7WeaponArtGenerator.cs` + `Phase7HeroPartsGenerator.cs` + `Phase7PixelArtCanvas.cs` | `Phase7CharacterArtPipelineTool`, `Phase7WeaponArtGenerator`, `Phase7HeroPartsGenerator`, `Phase7PixelArtCanvas` | 🌟 **Phase 7 Stage B 고화질 무기(19종) & 관절 파츠(42종) 자동 생성·베이크 파이프라인**: 원본 350×450 영웅 픽셀 정밀 세그멘테이션 + 1-텍셀 다크 외곽선 픽셀아트 무기·팔다리 생성, `FilterMode.Point`/PC BC7/Android ASTC 6x6 정규화, 단일 `Atlas_Characters.spriteatlasv2` & `ArtPackCatalog` 등록 (`HappyShoot > Phase 7 > Build Stage B Hero Parts & Weapons`) |
| `Phase6GameJuicePipelineTool.cs` | `Phase6GameJuicePipelineTool` | 🌟 **Phase 6 URP 쇼크웨이브 자동 등록 파이프라인**: `Assets/Settings/Renderer2D.asset`에 `ShockwaveDistortionRendererFeature` 멱등 등록 및 `HappyShoot/ScreenShockwaveDistortion` 셰이더 컴파일 검증 (`HappyShoot > Phase 6 > Register Shockwave RendererFeature`) |
| `Phase3UiAssetPipelineTool.cs` + `Phase3TmpFontBaker.cs` | `Phase3UiAssetPipelineTool`, `Phase3TmpFontBaker` | 🌟 **Phase 3 TMP SDF 폰트 & 아이콘 아틀라스 자동화 파이프라인 (Phase 4 500줄 이하 2분할)**: `Pretendard` SDF 베이크(`Phase3TmpFontBaker`) + `HappyShootIcons_SpriteAsset` + `Atlas_UiIcons` + `UiIconCatalog` 일괄 베이크 |

---

### 3. CI/CD Workflows & Local Fast-Track Scripts (`scripts/`, `.github/workflows/`)
| 파일명 | 워크플로우 / 스크립트 명 | 기능 및 설명 |
| :--- | :--- | :--- |
| `scripts/ci_run_domain_tests.ps1` / `.sh` | `Fast-Track Domain CI` | 🌟 **Phase 4 보너스 ③ 라이선스 불필요 ~8~30초 초고속 PR 검증 스크립트**: 1) 전 `.cs` 파일 500줄 이하 제한, 2) View 전투/상태이상 직접 호출 0건, 3) Blur UI 0건 정적 가드레일 + Pure C# Domain NUnit 전체(260/260) 컴파일 및 자동 실행 (Unity 내장 `.NET 10 SDK` 및 `nunit.framework.dll` 자동 감지) |
| `.github/workflows/ci-tests.yml` | `CI Tests` | 🌟 **Phase 4 자동화 테스트 워크플로우**: PR/Push 시 라이선스 불필요 Fast-Track Domain 테스트(30초) + `UNITY_LICENSE` 존재 시 Unity `6000.7.1f1` EditMode 전체 테스트 자동 실행 및 XML 리포트 업로드 |
| `.github/workflows/build.yml` | `CI Build & Release` | 🌟 **Phase 4 Unity `6000.7.1f1` 멀티플랫폼 자동 빌드/릴리스**: `domain-tests` 사전 검증 후 Windows 64-bit(`.exe`) + Android IL2CPP ARM64(`.apk`/`.aab` 수동 선택) 병렬 빌드, 아티팩트 업로드 및 `v*` 태그 자동 GitHub Release 게시 |
| `.github/workflows/activation.yml` | `Activation Workflow` | **Game-CI v2 공식 Unity 활성화 요청 파일(.alf) 자동 생성**: 수동 라이선스 파일 발급을 위한 간소화 워크플로우 |
| `docs/GITHUB_ACTIONS_SETUP.md` | `CI Setup Guide` | Unity 개인 무료 라이선스 활성화 및 GitHub Secrets(`UNITY_LICENSE`) 등록 단계별 매뉴얼 |

---

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)
