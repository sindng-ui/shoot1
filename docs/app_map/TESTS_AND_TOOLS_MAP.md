# 🧪 HappyShoot Tests & Tools Map (`TESTS_AND_TOOLS_MAP`)

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)

> **경로**: `Assets/tests/`, `Assets/Editor/`, `.github/workflows/`  
> **특징**: 총 234개(43개 파일) NUnit 단위 테스트 스위트(Phase 3 기준 229 PASS / 신규 16/16 PASS / 회귀 0건), 원클릭 크로스플랫폼 에디터 빌드·애셋 파이프라인 자동화 및 GitHub Actions CI/CD 파이프라인

---

## 🏛️ 테스트 및 인프라 구조 요약

- **Domain Tests (`Assets/tests/HappyShoot.Domain.Tests`)**: 순수 C# 도메인 모델, 계산 공식, 스킬/패시브, 상태이상, 룬 인스크립션 단위 테스트
- **View Tests (`Assets/tests/HappyShoot.View.Tests`)**: 지팡이 피벗/파지 위치, 스프라이트 포맷 및 규격 무결성 테스트
- **Editor Automation (`Assets/Editor`)**: Unity 에디터 상단 메뉴 원클릭 Windows / Android (APK/AAB) 빌드
- **CI/CD Automation (`.github/workflows`)**: GitHub Actions 기반 원격 자동 빌드, 아티팩트 압축 및 릴리스 배포

---

## 📂 파일 및 세부 명세

### 1. NUnit 단위 테스트 스위트 (43개 파일, 234개 케이스 — Phase 3 기준 229 PASS / 회귀 0건)
| 테스트 스위트 파일 | 대상 모듈 | 주요 검증 내용 |
| :--- | :--- | :--- |
| `Phase3UiUxAndMobileTests.cs` | `AppVersion`, `SafeAreaCalculator`, `LevelUpQueue`, `OnboardingTutorialTracker`, `UnifiedSaveManager`, `SkillRewardManager` | 🌟 **Phase 3 UI/UX & 모바일 대응 테스트 (16종 100% ALL PASS)**: 1) `AppVersion v0.7.0`, 2~4) `SafeAreaCalculator` 노치 정규화·0/음수 해상도 폴백·iPhone/Galaxy 시뮬레이션 프리셋, 5~8) `LevelUpQueue` 단건/버스트 FIFO/활성 중 추가/초기화, 9~13) `OnboardingTutorialTracker` 4단계 액션 트리거·일시정지 타이머 정지·30초 자동 완주·스킵·리셋, 14~15) `UnifiedSaveManager` `TutorialCompleted` 영속화/리셋 & 베테랑 세이브 자동 완료 스킵, 16) `SkillRewardManager` 생성 문자열 Raw 이모지 0건 (`docs/TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt`) |
| `Phase2ProgressionAndPartyTests.cs` | `SkillTreeRegistry`, `SkillTreeManager`, `ElementalAwakeningProcessor`, `RuneManager`, `SkillEvolutionManager`, `CombatHitResolver`, `ExpeditionParty`, `CompanionEntity`, `SkillRewardManager`, `GameSessionEntity`, `UnifiedSaveManager`, `AppVersion` | 🌟 **Phase 2 성장·경제 & 3영웅 리더 스위칭 테스트 (20종 100% ALL PASS)**: 1) `AppVersion v0.6.0`, 2) 3클래스 54노드 성좌 등록, 3) 200G➔보석 교환, 4~7) 마법사·전사·궁수 36 원소 각성(화염 확산/빙결 파쇄/감전 과부하/전사·궁수 분기), 8) 룬 `MaxLevel=10` 상한 & 안전 클램프, 9) 진화 룬 자동 승계, 10~11) `CombatHitResolver` 관통 방패 무시·흡혈 15%/s 캡·연쇄/폭발 무재귀, 12~14) `ExpeditionParty` 리더 스위칭·태그-인 스킬·3초 시너지 버프·오프필드 회복·20초 부활·KO 자동 교대·전멸 단일 게임오버, 15) `CompanionType.Wizard` 스킬풀 및 동기화, 16~18) 패시브 6슬롯·2.5x 시너지·풀빌드 폴백·리롤 제외 & 골드 차감, 19~20) `UnifiedSaveManager` 단일 골드 지갑 라운드트립 & 레거시 마이그레이션(`frost_nova`➔`blizzard`) (`docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`) |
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
| `BuildScript.cs` | `BuildScript` | **원클릭 에디터 상단 메뉴 & 헤드리스 배치모드 자동화 빌드 스크립트**<br>• `HappyShoot > Build > Build Windows 64-bit` / `Android (APK/AAB)`<br>• 공통 `ExecuteBuild()` 파이프라인, SampleScene 자동 수집, BuildReport 검증 (207줄) |
| `Phase1AssetPipelineTool.cs` | `Phase1AssetPipelineTool` | 🌟 **Phase 1 에셋 팩 & 아틀라스·믹서 자동화 파이프라인**<br>• `HappyShoot > Assets > Build Phase 1 Audio & Art Packs` 및 CLI `-executeMethod HappyShoot.Editor.Phase1AssetPipelineTool.BuildAll`<br>• 31 SFX(ADPCM)/6 BGM(Vorbis Streaming) 임포트 정규화, `HappyShootMixer.mixer`(4버스/노출 dB/스냅샷), `AudioPackCatalog.asset`, 71 스프라이트 PPU/Pivot/BC7/ASTC 6x6 정규화, 4종 `SpriteAtlas` v2 패킹, `ArtPackCatalog.asset` 일괄 생성 |
| `Phase3UiIconGenerator.cs` | `Phase3UiIconGenerator` | 🌟 **Phase 3 52종 판타지 UI 아이콘 결정론적 생성기**: 52개 64×64 PNG(`Assets/Art/Packs/DefaultFantasy/UiIcons/ui_*.png`) + 512×512 TMP 스프라이트 시트(`HappyShootIcons_Sheet.png`) 자동 렌더링 |
| `Phase3UiAssetPipelineTool.cs` | `Phase3UiAssetPipelineTool` | 🌟 **Phase 3 TMP SDF 폰트 & 아이콘 아틀라스 자동화 파이프라인**<br>• `HappyShoot > Assets > 1. Import TMP Essential Resources` / `2. Build Phase 3 UI Fonts & Icons` 및 CLI `-executeMethod HappyShoot.Editor.Phase3UiAssetPipelineTool.BuildAll`<br>• `Pretendard-Bold`/`ExtraBold` 기반 `HappyShootKR_SDF`(1024×1024, 642 글리프), `HappyShootKR_SDF_Outline.mat`, `HappyShootDamage_SDF`(512×512, 84 글리프), `HappyShootIcons_SpriteAsset`(52종), `Atlas_UiIcons.spriteatlasv2`, `UiIconCatalog.asset`, `TMP Settings` 기본 폰트/스프라이트 배선 일괄 베이크 |

---

### 3. CI/CD Workflows (`.github/workflows`)
| 파일명 | 워크플로우 명 | 기능 및 설명 |
| :--- | :--- | :--- |
| `.github/workflows/build.yml` | `CI Workflow` | **GitHub Actions Windows Standalone (.exe) 자동 빌드 파이프라인**: Game-CI 액션을 통해 커밋 푸시/PR 시 자동 빌드, 무결성 검증, Zip 아티팩트 업로드 및 Git Release 자동 게시 |
| `.github/workflows/activation.yml` | `Activation Workflow` | **Game-CI v2 공식 Unity 활성화 요청 파일(.alf) 자동 생성**: 수동 라이선스 파일 발급을 위한 간소화 워크플로우 |
| `docs/GITHUB_ACTIONS_SETUP.md` | `CI Setup Guide` | Unity 개인 무료 라이선스 활성화 및 GitHub Secrets(`UNITY_LICENSE`) 등록 단계별 매뉴얼 |

---

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)
