# 🏗️ HappyShoot 구조적 리팩토링 마스터 계획서 (Phase 13 · Stage 0 ~ Stage 5)

> **작성 일자**: 2026-12-27  
> **기준 상태**: `v1.1.1+` (Phase 12 완료 기준 · Domain 165파일 / View 287파일 / Tests 77파일 · 총 484개 테스트 PASS · 전 `.cs` 파일 ≤ 500줄)  
> **핵심 목표**: 현재의 강점(Pure C# Domain 물리 분리, 0-GC 풀링, 500줄 파일 규율)을 **100% 보존**하면서, 신규 영웅·몬스터·스킬·Act·에셋 추가 시 수십 개 파일을 뜯어야 하는 OCP 병목과 전역 싱글톤·리소스 파편화를 **회귀 ZERO**로 단계적 해소합니다.

---

## 🎯 전체 리팩토링 로드맵 한눈에 보기

```mermaid
flowchart LR
    S0["Stage 0<br/>회귀 방지 안전망<br/>(Guard Tests & CI)"] --> S1["Stage 1<br/>위생 정비 & SSOT<br/>(Dead Code & Config)"]
    S1 --> S2["Stage 2<br/>통합 리소스·아트<br/>레지스트리"]
    S2 --> S3["Stage 3<br/>Phase·모드 통일<br/>(IGameMode & Flow)"]
    S3 --> S4["Stage 4<br/>데이터 주도<br/>몬스터 & 웨이브"]
    S4 --> S5["Stage 5<br/>데이터 주도<br/>캐릭터 & 스킬"]
```

| 단계 | 핵심 주제 | 리스크 | 주요 구조/수치 개선 목표 | 선행 조건 |
| :--- | :--- | :---: | :--- | :--- |
| **Stage 0** | **회귀 방지 안전망 선행 구축** | 🟢 매우 낮음 | 아키텍처 가드 테스트(Domain+View) 신설 + CI 5대 가드레일 + Unity EditMode 배치 러너 | 없음 |
| **Stage 1** | **위생 정비·설정 SSOT·레거시 제거** | 🟢 낮음 | 중복 `skill_configs.json` 드리프트 제거, Dead Code 정리, `Camera/` 통합, 부트스트랩 `Phase*` 리네이밍 | Stage 0 통과 |
| **Stage 2** | **통합 리소스 & 아트 레지스트리** | 🟡 중간 | 42개 스프라이트 헬퍼(9,251줄) → 단일 레지스트리 + `Resources/` 경로 표준화(`Resources/Resources`, `DarkNight` 등 해소) | Stage 1 통과 |
| **Stage 3** | **Phase & 모드 오케스트레이션 통일** | 🟡 중간~높음 | `int startPhase` 폐기, `IGameModeController` + `GameFlowDirector`, View 싱글톤 23→12 이하, `MonsterSpawnerView` Act 1 분리 | Stage 2 통과 |
| **Stage 4** | **데이터 주도형 몬스터 & 웨이브** | 🟡 중간 | `WavePhaseController` Domain 이관(시드 결정론), `MonsterArchetypeCatalog` 통합(전 몬스터 JSON 튜닝), `MonsterType` switch 축소 | Stage 3 통과 |
| **Stage 5** | **데이터 주도형 캐릭터 & 스킬 파이프라인** | 🟠 높음 | `HeroClassCatalog` + 동적 `ExpeditionParty`, `IHeroCombatChoreographer`, 스킬 매니저 12→4 아키타입 + Domain 시뮬레이션 회수, 싱글톤 ≤ 8 | Stage 4 통과 |

> [!IMPORTANT]
> **순차 실행 원칙**: 한 번에 모든 Stage를 코딩하지 않고, **반드시 1개 Stage 단위로 구현 → 4중 회귀 검증 게이트 100% 통과 → `docs/TEST_RESULTS_PHASE13_STAGE{N}.txt` 기록 & `APP_MAP.md` 갱신 → 중간 보고 및 다음 Stage 진행 확인** 순서로 진행합니다.

---

## 🛡️ 철벽 회귀 방지(Regression Prevention) 5중 방어 체계

모든 Stage에 예외 없이 강제 적용되는 핵심 방어 설계입니다.

### 1. Strangler Fig(점진적 교체) + 호환 파사드 원칙
- 기존 클래스를 한꺼번에 삭제하고 갈아엎는 **빅뱅 리라이트 금지**.
- **신규 추상화/레지스트리 생성 → 기존 클래스를 신규 구조에 위임하는 얇은 파사드로 전환 → 전체 484+ 테스트 통과 확인 → 호출처 점진 이관 → 불필요한 레거시 제거** 순서를 엄격히 따릅니다.
- 기존 View/Domain 테스트가 직접 참조하는 고결합 심볼(`SpriteHelper` 63회, `Phase11BArtLoader` 14회, `ExpeditionParty` 14회, `HeroCharacterRigView` 13회, `BiomeArtLoader` 6회, `Phase10HudOverlayView` 6회, `Phase11DAudio*` 6회)은 테스트가 안전하게 검증·이관되기 전까지 기존 퍼블릭 API 시그니처를 100% 유지합니다.

### 2. 절대 불변 계약(Invariant Contracts) 6대 항목
리팩토링 전 과정에서 아래 6개 계약은 **단 1건도 훼손하지 않습니다**:
1. **Pure C# Domain 물리 격리**: `HappyShoot.Domain.asmdef`의 `"noEngineReferences": true` 유지, View 레이어 전투/상태이상 변이 누수 **0건**.
2. **파일 크기 & 0-GC/Zero-Blur 성능 규율**: 모든 `.cs` 파일 **≤ 500줄** (900줄 기준보다 엄격한 기존 CI 가드레일 유지), Update/LateUpdate 핫패스 **0-GC**, UI **Blur 0건**, 프로시저럴/원화 텍스처 GPU 전용(`Apply(false, true)` / `isReadable=false`) 유지.
3. **캐릭터 리깅 계층 계약**: `HeroCharacterRigView` 자식 오브젝트 이름(`BodyVisual`, `BlobShadow`, `WeaponPivot`, `WeaponVisual`) 및 `WizardWeaponPlacementHelper.CalculatePlacement` 15개 View 테스트 100% 불변 보존.
4. **세이브 파일 하위 호환성**: `UnifiedSaveData` Schema v4 기존 세이브 파일 무손실 로드·저장 보장.
5. **밸런스 설정 & 실시간 튜닝 호환성**: `skill_configs.json` 기존 JSON 필드 역직렬화 및 `SkillTuningUiView` / `SkillLiveApplier` 실시간 변경 동작 100% 보존.
6. **Unity 에셋 GUID 보존**: Stage 2D 에셋 경로 표준화 시 반드시 `.meta` 파일 1:1 동반 이동 + `Assets/Editor/Phase1AssetPipelineTool.cs` 동기화 + `ArtPackCatalog.asset`·`SpriteAtlas` 로딩 무결성 검증.

### 3. 매 Stage 필수 통과 4중 검증 게이트

| 게이트 | 실행 명령 / 도구 | 필수 통과 기준 (1건 실패 시 다음 Stage 진입 금지) |
| :--- | :--- | :--- |
| **Gate 1: Static & Domain CI** | `pwsh -File scripts/ci_run_domain_tests.ps1` | 전 `.cs ≤ 500줄`, View 전투 누수 0, UI Blur 0, Config SSOT 드리프트 0, 빈 스텁 파일 0, **Domain NUnit 테스트 100% PASS (394+)** |
| **Gate 2: Unity EditMode Full Suite** | `pwsh -File scripts/ci_run_view_tests.ps1` *(Stage 0 신설)* | Unity 6 Batchmode **Domain + View 전체 테스트 100% PASS (484+)**, 컴파일 에러 0, 신규 경고 0 |
| **Gate 3: Architecture Guard Tests** | `ArchitectureContractTests` + `ViewArchitectureGuardTests` *(Stage 0 신설)* | 29종 `MonsterType`·4종 `GameAct`·3종 `CharacterClassType` 매핑 완전성, 골든 스탯/피벗 스냅샷 일치, 전 모드 순환 전환 후 오염 0, **싱글톤 상한 래칫(23→12→8)** 통과 |
| **Gate 4: Runtime & Perf Smoke** | 플레이 스모크 + `F3` `PerformanceDiagnosticsHudView` | 허브↔Act1~4↔무한↔사이드스크롤↔샌드박스 전환·연속 출격·일시정지·결과창·세이브 정상, 120+ 몬스터 난전 시 DrawCall/GC Alloc/Peak ms 회귀 없음 |

### 4. 단계별 원자적 Git 커밋 & 롤백 포인트
- 각 Stage(및 Stage 2D 에셋 경로 이동 서브스텝) 시작 전 Git 기준 커밋/태그 확보 → 예기치 못한 회귀 발생 시 해당 Stage만 즉시 안전 롤백 가능.
- 각 Stage 종료 시 `docs/TEST_RESULTS_PHASE13_STAGE{N}.txt` 생성 + [APP_MAP.md](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) 및 `docs/app_map/*` 즉시 동기화.

---

## 📋 단계별 상세 실행 계획 (Stage 0 ~ Stage 5)

---

### Stage 0: 회귀 방지 안전망(Regression Safety Net) 선행 구축
> **목표**: 프로덕션 코드를 1줄도 바꾸기 전에, 리팩토링 도중 발생하는 매핑 누락·계약 파손·싱글톤 증식·설정 드리프트를 자동 적발하는 방어막을 먼저 구축합니다.

#### 세부 작업
1. **Domain 아키텍처 계약 테스트 신설** (`Assets/tests/HappyShoot.Domain.Tests/Architecture/ArchitectureContractTests.cs`):
   - **MonsterType 완전성 & 골든 스냅샷**: `Enum.GetValues(typeof(MonsterType))` 전 29종이 `MonsterDefinition.GetDefinition()` 및 `FromConfig(type, new MonsterTuningConfigData())`에서 유효한 정의(HP>0, Radius>0, Name 비어있지 않음)를 반환하는지 검증 + 29종 기본 스탯(HP/속도/공격력/사거리/공격주기/TargetType) 골든 스냅샷 단언.
   - **GameAct & CharacterClassType 완전성**: 전 4종 `GameAct`의 `BiomeThemeCatalog.GetProfile()` 유효성, 전 3종 `CharacterClassType`의 `PlayerClassFactory.CreatePlayer()` 유효성(시작 스킬 1개+, HP>0) 검증.
   - **전 모드 순환 전환 테스트**: `GameSessionEntity`에서 `HubSanctuary → TopDownSurvival → SideScrollDimension → BastionDefense → CarriageEscape → Act3Volcano → Act4VoidCitadel → EndlessSurvival → Sandbox → HubSanctuary` 전체 순환 시 `GameModeChangedEvent` 발행, `AllowStandardSpawning`/`AllowPartySwitching`/`AllowFieldObjects` 불변식, 정산 워터마크 무결성 검증.
   - **설정 JSON 스키마 무결성**: `Assets/Resources/Config/skill_configs.json` 핵심 밸런스 필드 파싱 검증.
2. **View 아키텍처 가드 테스트 신설** (`Assets/tests/HappyShoot.View.Tests/Architecture/ViewArchitectureGuardTests.cs`):
   - **29종 몬스터 비주얼 스냅샷**: 모든 `MonsterType`에 대해 `MonsterVisualPresetHelper.ApplyMonsterSpriteAndShadow`가 non-null `Sprite`, 양수 `baseScale`, 유효 `BlobShadow` 오프셋/스케일을 반환하는지 검증 + 원본 방향(`IsOriginalArtFacingRight`) 스냅샷 단언.
   - **4종 바이옴 아트/폴백 안전성**: `BiomeArtLoader` 전 `GameAct` 로딩 무결성 검증.
   - **HeroCharacterRigView 불변 계층 계약**: `BodyVisual`, `BlobShadow`, `WeaponPivot`, `WeaponVisual` 자식 이름 및 초기화 후 null 없음 검증.
   - **싱글톤 상한 래칫(Ratchet) 테스트**: 리플렉션으로 `HappyShoot.View` 어셈블리의 `public static ... Instance` 프로퍼티 수를 집계하여 현재 상한(`<= 23`)을 강제 (Stage 3에서 `<= 12`, Stage 5에서 `<= 8`로 단계적 하향!).
3. **CI & View 테스트 자동화 스크립트 확장**:
   - [scripts/ci_run_domain_tests.ps1](file:///k:/unityprojects/shoot1/shoot1/scripts/ci_run_domain_tests.ps1)에 가드레일 추가: (4) 1줄 빈 `.cs` 스텁 파일 감지(Stage 1부터 FAIL), (5) `Assets/Config/skill_configs.json` 중복 파일 감지(Stage 1부터 FAIL).
   - `scripts/ci_run_view_tests.ps1` 신설: Unity 6 Batchmode로 `EditMode` 전체 테스트 실행 후 NUnit XML 파싱·요약 출력.

#### 완료 게이트 & 회귀 방지 체크
- 프로덕션 코드 변경 0줄 확인.
- Gate 1~3 실행: 기존 484개 + 신규 가드 테스트 100% PASS, `docs/TEST_RESULTS_PHASE13_STAGE0.txt` 저장, `APP_MAP.md`에 Phase 13 마스터 계획 링크 반영.

---

### Stage 1: 위생 정비, 설정 SSOT 복구 & 레거시 제거
> **목표**: 이미 불일치가 발생한 중복 설정 파일과 죽은 코드·불필요한 레거시 부트 오브젝트를 정리해 이후 리팩토링의 노이즈를 제거합니다.

#### 세부 작업
1. **설정 파일 SSOT 단일화 (`skill_configs.json`)**:
   - [Assets/Resources/Config/skill_configs.json](file:///k:/unityprojects/shoot1/shoot1/Assets/Resources/Config/skill_configs.json) (Phase 10 최신본)과 [Assets/Config/skill_configs.json](file:///k:/unityprojects/shoot1/shoot1/Assets/Config/skill_configs.json) (구 Phase 9 드리프트본)의 전체 diff를 검수해 누락 필드 없음 확인.
   - `Assets/Config/skill_configs.json` (및 `.meta`) 제거, `Assets/Resources/Config/skill_configs.json`을 유일한 프로젝트 내 설정 파일로 확정.
   - [SkillConfigRepository.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Config/SkillConfigRepository.cs)에서 `GetConfigFilePath()` (`Assets/Config/...`) 이중 읽기/쓰기 경로 제거(Editor 저장은 `Assets/Resources/Config/skill_configs.json` 단일 저장 + 런타임 `persistentDataPath`/`PlayerPrefs` 백업 유지).
   - `scripts/ci_run_domain_tests.ps1`의 중복 Config 가드레일을 **FAIL 모드**로 활성화.
2. **Dead Code & 1줄 빈 잔재 파일 제거**:
   - 빈 파일 삭제: `Assets/src/HappyShoot.Domain/Skills/Effects/ArcaneExplosionEffect.cs`, `Assets/src/HappyShoot.View/Projectiles/ArcaneExplosionManagerView.cs` (및 `.meta`).
   - 미사용 레거시 웨이브 삭제: `Assets/src/HappyShoot.Domain/Waves/WaveTimelineManager.cs`, `WaveStep.cs`, `Assets/src/HappyShoot.View/Timeline/WaveTimelineView.cs`, `Assets/tests/HappyShoot.Domain.Tests/Waves/WaveTimelineTests.cs` (삭제 전 전체 솔루션 참조 0건 재확인).
   - `scripts/ci_run_domain_tests.ps1`의 빈 스텁 파일 가드레일 **FAIL 모드** 활성화.
3. **레거시 `CharacterSelectUiView` 런타임 부트 분리**:
   - [GameBootstrapUiFactory.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrapUiFactory.cs#L217-L231)와 [GameBootstrap.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrap.cs#L240)에서 부팅 시 생성 후 즉시 숨겨져 메모리에만 상주하는 `CharacterSelectUiView` 의존을 점검.
   - `SkillTuningResetController.cs`, `GameBootstrapPhase5Factory.cs`(`achDialog.OnClosed`)의 콜백을 `HubSanctuaryController.RefreshProgressVisuals()`로 이전하고, 부팅 시 불필요한 `CharacterSelectUI` 생성 제거(미사용 보조 파일 함께 정리).
4. **폴더·부트스트랩 연대기 네이밍 정리**:
   - `Assets/src/HappyShoot.View/Camera/CameraFollowView.cs` → `Assets/src/HappyShoot.View/Cameras/CameraFollowView.cs` 통합(빈 `Camera/` 폴더 제거).
   - 테스트 직접 참조가 0건인 부트스트랩 팩토리 리네이밍:
     - `GameBootstrapPhase5Factory` → `GameBootstrapCampaignFactory`
     - `GameBootstrapPhase10Factory` → `GameBootstrapLevelDesignFactory`
   - 7일 경과한 `docs/PLAN_*.md` 존재 시 `docs/history/`로 아카이빙.

#### 회귀 주의 포인트 & 게이트
- **주의**: `SkillTuningResetController`로 데이터 초기화 시 허브 복귀 및 배지 갱신 정상 동작 확인, Release/Editor 양쪽 `SkillConfigRepository.Load()`가 Phase 10 밸런스(`BaseRequiredExp: 5`, `VacuumDropChanceDenominator: 900`)를 정확히 로드하는지 테스트 추가.
- **게이트**: Gate 1~4 전부 통과 + `docs/TEST_RESULTS_PHASE13_STAGE1.txt` + `APP_MAP.md` & `docs/app_map/*` 갱신.

---

### Stage 2: 통합 리소스 & 아트 레지스트리 구축
> **목표**: 42개 파일(9,251줄)로 분산된 스프라이트 로더/헬퍼, 163회 `new Texture2D`, 혼재된 `Resources/` 경로를 **단일 키 기반 아트 레지스트리**로 통합하고 향후 Addressables 전환 기반을 마련합니다.

#### 서브스텝 분할 (리스크 격리)
- **Stage 2A — 공통 자산 해석 엔진 (`HappyShoot.View.Assets`) 신설**:
  - `UnifiedSpriteLoader.cs`: `SpriteAtlasProvider(ArtPackCatalog)` → `Resources.Load` → (Editor 전용) `EditorDiskTextureLoader` → `Procedural Fallback` 4단 해석 및 Owned Texture 해제(`ClearAllCaches()`) 일원화.
  - `CustomHeroSpriteLoader`, `CustomMonsterSpriteLoader`, `CustomSkillSpriteLoader`, `CustomResourceSpriteLoader`에 4중 복붙되어 있던 Editor `File.ReadAllBytes` + `Texture2D.LoadImage` 코드를 `EditorDiskTextureLoader` 1곳으로 통합.
- **Stage 2B — 몬스터·바이옴·전투 VFX 비주얼 레지스트리 통합**:
  - `MonsterVisualRegistry.cs`: 29종 `MonsterType`의 `MonsterVisualSpec`(AtlasKey, ResourcePath, PPU, Pivot, BaseScale, ShadowOffset, ShadowScale, NativeFacingRight, ProceduralFallback)을 O(1) 배열 테이블로 통합.
  - [MonsterVisualPresetHelper.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MonsterVisualPresetHelper.cs)의 120줄 거대 `switch`문을 `MonsterVisualRegistry.Get(type)` 조회로 단순화.
  - `BattleVfxArtCatalog.cs` 신설 후 [Phase11BArtLoader.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/Phase11BArtLoader.cs)를 얇은 호환 파사드로 전환(`Phase11BArtAndVfxViewTests.cs` 14건 100% 호환).
  - `BiomeVisualRegistry.cs` 신설: [BiomeArtLoader.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Background/BiomeArtLoader.cs)의 `ActCount = 4` 고정 배열을 `Dictionary<GameAct, BiomeVisualSpec>` 기반으로 전환(Act 5+ 확장 대비), 기존 `BiomeArtLoader`는 얇은 파사드로 유지.
- **Stage 2C — 프로시저럴 폴백 격리 & 오디오 네이밍 정리**:
  - 구버전 픽셀 생성 헬퍼(`Phase3MonsterSpriteHelper`, `SiegeMonsterSpriteHelper`, `BalthazarSpriteHelper`, `BossSpriteHelper`, `MonsterSpriteHelper` 등)를 `Assets/src/HappyShoot.View/Assets/ProceduralFallback/`으로 격리. 테스트 참조 63건의 `SpriteHelper` 퍼블릭 API는 호환 파사드로 100% 유지.
  - `Phase11DAudioSynthHelper` / `Phase11DAudioCoordinator`의 본체를 역할 기반 이름(`ProceduralAmbienceSynthHelper`, `BattleAudioEventCoordinator`)으로 이관하고 기존 클래스는 호환 파사드 유지(`Phase11DAudio*` 테스트 6건 100% 호환).
- **Stage 2D — `Assets/Resources/` 경로 표준화 (별도 격리 커밋!)**:
  - `.meta` 파일 1:1 동반 이동 + `Assets/Editor/Phase1AssetPipelineTool.cs` 및 레지스트리 경로 일괄 갱신:
    - `Resources/Resources/` → `Resources/Drops/`
    - `Resources/Vfx/Phase11B/` → `Resources/Vfx/Battle/`
    - `Resources/Monsters/DarkNight/` → `Resources/Monsters/DarkKnight/`
    - `Resources/skills/` → `Resources/Skills/`
  - `ArtPackCatalog.asset` 및 4대 `SpriteAtlas` 무결성 검증(필요 시 `Phase1AssetPipelineTool` 재실행 검증).

#### 회귀 주의 포인트 & 게이트
- **주의**: PPU/Pivot 1px 오차라도 나면 캐릭터/몬스터 발 위치와 `BlobShadow`가 어긋남 → 기존 PPU/Pivot 수치를 1:1 이식하고 `ViewArchitectureGuardTests`에서 29종 몬스터·3영웅·4바이옴·필드오브젝트 스프라이트/피벗 스냅샷 전수 검증!
- **게이트**: Gate 1~4 통과 + `SpriteAtlas` 배칭 회귀 없음 확인 + `docs/TEST_RESULTS_PHASE13_STAGE2.txt` + `APP_MAP.md` 갱신.

---

### Stage 3: Phase & 게임 모드 오케스트레이션 통일 (`IGameMode` + `GameFlowDirector`)
> **목표**: `int startPhase` 매직 넘버와 23개 싱글톤 얽힘을 해체하고, 9개 모든 모드가 공통 생명주기(`Enter/Tick/Exit`) 아래 단일 `GameFlowDirector`로 안전하게 전환되게 재설계합니다.

#### 세부 작업
1. **타입 안전 출격 요청 모델 도입 (Domain)**:
   - `Assets/src/HappyShoot.Domain/Session/ExpeditionLaunchRequest.cs` 신설 (`GameAct`, `GamePlayMode`, `Act1StartPhase`, `StartingLeader`, `WizardStartSkillId`, `AscensionTier`, `IsDevMode`, `IsSandboxMode`).
   - `GameBootstrap.LaunchExpedition`, `HubSanctuaryController`, `HubExpeditionPreferences`, `HubPortalGateUiView`에서 `int startPhase`(1~7 매직 넘버) 전면 제거.
2. **`IGameModeController` & `GameFlowDirector` 신설 (`HappyShoot.View.Flow`)**:
   - `IGameModeController`: `ModeId`, `Enter(in ModeTransitionContext ctx)`, `Tick(float dt)`, `Exit()`, `ResetForNewRun()`.
   - `GameFlowDirector`: 모든 모드 전환을 **원자적 파이프라인**(`CurrentMode?.Exit()` → 공용 엔티티/투사체/필드오브젝트/타임스케일 스택 정리 → `GameSessionEntity.SetMode()` → `NextMode.Enter()`)으로 단일화.
   - 기존 `GameBootstrapCampaignFactory`의 연속 출격(`Act 1→2→3→4`) 람다와 `BastionDefenseController`의 `RailShooterEscapeController.Instance.StartEscape()` 직접 호출을 `GameFlowDirector.ContinueToNextAct()` / `TransitionTo()`로 통합.
3. **`MonsterSpawnerView` 책임 분리 (God Spawner 해체) & 9개 모드 어댑팅**:
   - [MonsterSpawnerView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MonsterSpawnerView.cs)에 섞여 있던 Act 1 웨이브 루프(`_phaseCtrl`), 보스 스폰(`_bossCoordinator`), 차원문 스폰(`SpawnDimensionPortal`)을 `Act1SurvivalModeController : IGameModeController`로 추출!
   - `MonsterSpawnerView`는 순수 **1,200슬롯 풀 + SpatialGrid + 뷰 동기화 + 명시적 스폰 API**만 담당. `IsCustomSpawningModeActive()`의 4개 모드 싱글톤 조회 제거!
   - `Act3Act4CampaignController`를 `Act3VolcanoModeController` + `Act4VoidCitadelModeController`로 명확히 분리하고, `Hub`, `Bastion`, `RailShooterEscape`, `Endless`, `SideScroll`, `Sandbox`까지 전 9개 모드를 `GameFlowDirector`에 등록.
   - [SideScrollModeController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollModeController.cs#L115-L138)의 `FindObjectsByType<MonsterView>()` / `FindObjectsByType<CompanionView>()` 제거 → 주입된 매니저 API 호출로 0-GC화.
4. **배경↔오디오 디커플링 & 싱글톤 다이어트**:
   - `GameRuntimeContext` (경량 의존성 주입 컨텍스트) 도입.
   - [BackgroundManager.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Background/BackgroundManager.cs#L105)의 `Audio.BiomeAmbiencePlayer.Instance?.SetBiome(act)` 직접 호출 제거 → `BiomeThemeChangedEvent` 발행으로 이벤트 기반 분리.
   - 6개+ 모드 컨트롤러 싱글톤(`BastionDefenseController.Instance`, `RailShooterEscapeController.Instance`, `Act3Act4CampaignController.Instance`, `EndlessModeController.Instance`, `SideScrollModeController.Instance`, `HubSanctuaryController.Instance` 등) 제거 → **View 싱글톤 23개 → 12개 이하** 감축 및 `ViewArchitectureGuardTests` 상한 래칫 `<= 12`로 하향!

#### 회귀 주의 포인트 & 게이트
- **주의**:
  - 연속 출격(`Act 1→2→3→4`) 시 빌드·레벨·파티 전원 부활·정산 워터마크 유지 검증.
  - `Act 2 Bastion` 120s 초신성 → 0.8s 후 `RailShooterEscape` 전환 및 배경 자동 스크롤 복원 검증.
  - `SideScroll` 진입/종료 시 동료 숨김·복원(잠긴 동료 오부활 방지) 및 카메라 줌 복구 검증.
  - 허브 복귀 시 `AimReticleView.SuppressInHub`, `TimeScaleManager` 스택, 전투 HUD 표시/숨김 누수 0 검증.
- **게이트**: Gate 1~4 통과 + 전 모드 순환 전환 View 통합 테스트 PASS + `docs/TEST_RESULTS_PHASE13_STAGE3.txt` + `APP_MAP.md` 갱신.

---

### Stage 4: 데이터 주도형 몬스터 & 웨이브 시스템 (Data-Driven Monsters & Waves)
> **목표**: 신규 몬스터나 신규 Act 웨이브 추가 시 C# `switch`문 7~9곳을 고치는 대신 **데이터 테이블 항목 1개 추가**로 끝나도록 Domain과 View를 통합합니다.

#### 세부 작업
1. **Act 1 웨이브 로직 Pure C# Domain 이관 & 결정론적 시드 지원**:
   - View의 [WavePhaseController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/WavePhaseController.cs)를 Pure C# Domain(`Assets/src/HappyShoot.Domain/Waves/WaveScheduleModels.cs`, `Act1WaveDirector.cs`)으로 이관.
   - `UnityEngine.Random.value` 제거 → `IRandomSource`(`SystemRandomSource` / 테스트용 `SeededRandomSource`) 주입으로 **시드 기반 100% 재현 가능한 웨이브 테스트** 확보.
   - Act 1~4 및 Endless 웨이브 구성을 공통 데이터 모델(`WavePhaseDefinition`, `WeightedMonsterEntry[]`)로 표현.
2. **통합 `MonsterArchetypeCatalog` (Domain) + 전 몬스터 JSON 튜닝 지원**:
   - [MonsterType.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterType.cs)의 29개 `static readonly` 필드와 2중 `switch`문을 배열 기반 O(1) `MonsterArchetypeCatalog`로 통합.
   - `MonsterArchetypeSpec`에 행동 메타데이터 포함(`MovementArchetype`, `MotionArchetype`, `RangedAttackProfile`, `DefaultTargetType`, `IsBoss`, `HasFrontalShield`, `IsSuicideBomber`).
   - `MonsterTuningConfigData`에 `List<MonsterTuningOverrideEntry>` 확장 지원을 추가하여 기존 Act 1 JSON 필드는 100% 하위 호환하면서 **Act 2~4 몬스터까지 전부 JSON 튜닝 가능**하게 개선.
   - `MonsterEntity.AiAndStatus.cs`, `MonsterVisualPresetHelper.EvaluateIdleJellyMotion`, `MonsterRangedDispatchHelper.cs`, `MonsterMotionChoreographer.cs`의 반복 `switch(MonsterType)`를 아키타입 기반 분기로 대폭 축소.
3. **보스 패턴 인터페이스 통일 (`IBossPatternController`)**:
   - `IBossPatternController` (`MonsterType SupportedBoss`, `Bind(...)`, `Tick(float dt)`, `Clear()`) 및 `BossPatternDispatcher` 도입 → `ArchLichPatternController`, `BalthazarBossPatternController`, Act 3/4 보스 패턴을 플러그인처럼 등록.

#### 회귀 주의 포인트 & 게이트
- **주의**: Stage 0에서 만들어 둔 29종 몬스터 골든 스냅샷 테스트(HP/속도/공격력/반경/경험치/골드/사거리/공격주기/방향)와 `Phase10LevelDesignAndPacingTests`(Act 1 5.5분 가상 페이싱 시뮬레이터)가 소수점 오차 없이 100% 일치해야 함.
- **게이트**: Gate 1~4 통과 + `docs/TEST_RESULTS_PHASE13_STAGE4.txt` + `APP_MAP.md` 갱신.

---

### Stage 5: 데이터 주도형 캐릭터 & 스킬 파이프라인 (장기 확장성 완성)
> **목표**: 4번째 신규 영웅과 신규 스킬/진화를 최소 변경으로 추가할 수 있는 전략/데이터 파이프라인을 완성하고, View에 걸쳐 있던 스킬 시뮬레이션 루프를 Pure C# Domain으로 완전 회수합니다.

#### 서브스텝 분할
- **Stage 5A — `HeroClassCatalog` & 동적 `ExpeditionParty` (Domain)**:
  - `HeroClassDefinition` (기본 스탯, 시작 스킬, 선택 가능 시작 스킬, 태그-인 스펙, 시너지 버프, 비주얼 프로필 키) 도입 → [PlayerClassFactory.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PlayerClassFactory.cs)의 거대 switch 제거.
  - [ExpeditionParty.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/ExpeditionParty.cs) 내부를 고정 `[3]` 배열에서 동적 `List<PartyMemberSlot>`(0-GC 인덱스 순회)로 확장. 기존 3인자 생성자 및 `ClassToIndex`/`IndexToClass`는 호환 오버로드 유지(기존 14개 테스트 100% 무손실).
- **Stage 5B — 리깅 안무 전략 분리 (`IHeroCombatChoreographer`) & 통합 비주얼 이벤트**:
  - `IHeroCombatChoreographer` (`AttachVisuals`, `TriggerAnticipation`, `TriggerSkillAction`, `UpdatePose`, `Reset`) + `WarriorRigStrategy`, `RangerRigStrategy`, `WizardRigStrategy` 분리.
  - [HeroCharacterRigView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/CharacterMotion/HeroCharacterRigView.cs)는 공통 뼈대(`BodyVisual`, `BlobShadow`, `WeaponPivot`, `WeaponVisual`, Locomotion, DualHandRig, StageC/DE)만 소유하고 직업별 전용 파츠(지팡이 오브, 활시위/화살, 검기 리본)는 각 전략으로 격리.
  - [PlayerView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerView.cs#L90-L116)의 20여 개 스킬별 개별 `Subscribe`를 통합 `SkillVisualTriggerEvent` + 호환 어댑터로 단순화.
- **Stage 5C — `SkillIds` 상수화, Domain 스킬 시뮬레이션 회수 & VFX 4대 아키타입 통합**:
  - `HappyShoot.Domain.Skills.SkillIds` 상수 클래스 도입으로 15+ 파일의 매직 스트링(`"fireball"`, `"glacial_cataclysm"` 등) 제거.
  - View `Update()`에서 비행·지연폭발·지속 장판 틱을 돌리던 6종(`Fireball`, `MeteorStrike`, `Blizzard`, `GlacialCataclysm`, `ArrowRain`, `WindGlaive`)의 타이머·충돌·틱 루프를 Pure C# Domain `SkillFieldSimulation`(0-GC 풀 기반)으로 완전 회수!
  - View 12개 개별 스킬 매니저를 **4대 범용 VFX 렌더러**(`CometExplosionVfxView`, `PersistentZoneVfxView`, `RadialSlashWaveVfxView`, `ChainBoomerangVfxView`) + `SkillVfxSpecCatalog`로 통합(씬 GameObject·부트스트랩 대폭 슬림화, 싱글톤 상한 래칫 `<= 8` 달성!).

#### 회귀 주의 포인트 & 게이트
- **주의**:
  - `HeroCharacterRigView` 자식 오브젝트 이름 및 `WizardWeaponPlacementHelper` 15개 View 테스트 100% 유지.
  - `SkillTuningUiView` / `SkillLiveApplier` 실시간 튜닝, `SkillVfxOpacityHelper`(투명도 20~100%), 사이드스크롤 데칼 억제, `DamageMeterTracker`, `ElementalAwakeningProcessor`, `RuneManager`(12종 + 진화 승계), `SkillEvolutionManager`(9종) 동작 전수 검증.
  - **최종 성능 체크**: 120+ 몬스터 난전 상황에서 `F3` HUD GC Alloc = 0 B/frame, DrawCall 증가 없음, Peak Frame ms 동등 이상 확인.
- **게이트**: Gate 1~4 전부 통과 + `docs/TEST_RESULTS_PHASE13_STAGE5.txt` + `APP_MAP.md` 및 `docs/app_map/*` 전면 갱신.

---

## 💡 리팩토링 완료 후 추천하는 추가 개발 아이디어

Stage 0~5가 완료되면 구조적 기반이 완전히 현대화되어 아래 2가지를 저비용으로 바로 붙일 수 있습니다:
1. **CLI 헤드리스 자동 밸런스 시뮬레이터 (`scripts/run_balance_sim.ps1`)**: Stage 4(Domain 웨이브) + Stage 5(Domain 스킬 시뮬레이션) 완료 후, Unity 없이 CLI에서 1초 만에 100회 가상 전투를 돌려 Act 1~4 클리어 타임·직업별 DPS·사망 구간을 자동 CSV/리포트로 출력하는 자동 밸런싱 검증기.
2. **`IAssetProvider` → Addressables 전환 브릿지**: Stage 2의 `UnifiedSpriteLoader` 뒤에 비동기 프로바이더 1장만 얹으면, 향후 모바일 빌드 용량/메모리 최적화 시 `Resources` → `Addressables`로 게임플레이 코드 0줄 수정만으로 마이그레이션 가능.

---

## ✅ 승인 요청 (Proceed)

형님, 위 **Stage 0 ~ Stage 5 마스터 계획서**를 확인해 보시고 수정/조정하고 싶은 부분이 있으면 말씀해 주세요!  
이대로 진행해도 좋으시면 **Proceed** 버튼을 눌러주시면, **Stage 0 (회귀 방지 안전망 선행 구축)**부터 1단계씩 안전하게 시작하겠습니다!
