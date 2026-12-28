# Phase 17 구현 계획서: 보스 3페이즈 표준화 · 브레이크/그로기 · 중간보스 2종 · 보스 처형 컷인

> **작성일**: 2026-12-28  
> **상태**: 형님 승인 대기 (Proceed 전 코딩 착수 금지)  
> **상위 설계도**: [`DESIGN_GAME_CONTENT_MASTER.md`](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (§6 보스 9종 3페이즈/브레이크 체계, §10~11 킬러 기능 #2 보스 처형 컷인 & 보너스 보석)  
> **현재 베이스라인**: **554/554 ALL PASS** (Domain 426 + View 128 · CI 가드레일 8/8 PASS · View 싱글톤 `8 <= 8`)

---

## 1. 목표 & 핵심 가치

Phase 16에서 일반 몬스터 29종과 전술 스쿼드가 살아 움직이게 되었다면, **Phase 17은 캠페인과 무한 모드의 하이라이트인 보스전을 "단순 HP 스펀지"에서 "기믹·브레이크·처형이 어우러진 3페이즈 액션 보스전"으로 끌어올리는 단계**입니다.

1. **전 보스 3페이즈 표준화 (`100~65% / 65~30% / 30~0%`)**: HP 구간에 따라 패턴과 공격 템포(`1.0x → 1.15x → 1.32x`) 및 BGM 긴장도가 단계적으로 고조됩니다.
2. **황금 브레이크 / 그로기 시스템 (`BossBreakState`)**: 원소 반응(과부하 `2.0x` 특효), 태그-인, 반사탄, 강타, 보스 기믹 카운터플레이로 황금 게이지를 채워 **3.5초 그로기(이동/패턴 정지 · 받피증 `+40%` · 피버 `+25%`)**를 유도합니다.
3. **기존 7보스 전원 고유 패턴 완성**: 공통 레이저/장판만 쓰던 `Goblin King`과 `Dragon Fiend`에 완전 고유 3페이즈 컨트롤러를 부여하고, `Arch-Lich`, `Balthazar`, `Ignis`, `Oblivion` 모두 통합 3페이즈 + 그로기 정지 계약을 적용합니다.
4. **Act 3·4 중간보스 2종 신설**: **「마그마 콜로서스」**(Act 3)와 **「공허 집행관」**(Act 4)이 Act 중반에 출현하여 격파 시 보물 상자/보석·태그-인 초기화 스파이크를 제공합니다.
5. **⚡ 킬러 기능 #2 — 보스 처형 컷인 & 보너스 보석**: 그로기 또는 피버 중 보스를 처치하면 전용 황금 일섬 컷인 + 3연속 대각 슬래시 VFX + **보너스 보석**을 지급합니다.

---

## 2. SOLID 아키텍처 원칙 & 불변 가드레일 보호 전략

| 아키텍처 가드레일 | 리스크 요인 | Phase 17 SOLID 해결 전략 |
| :--- | :--- | :--- |
| **29종 `MonsterType` 골든 스냅샷** | `ArchitectureContractTests`, `Stage4BossPatternAndVisualGuardTests`, `MonsterVisualRegistry`, 샌드박스 3페이지 탭이 `MonsterType == 29`를 단언 | `MonsterType`은 **29종 유지**. Act 3/4 중간보스 2종은 OCP **`BossVariantId` (`MagmaColossus`, `VoidExecutor`) + `BossEncounterCatalog` + `MonsterEntity.IsBossOverride`**로 확장해 기존 29종 계약 100% 보존 |
| **`BossPatternDispatcher` 7보스 & `Boss3` 이중 합성** | `Stage4BossPatternAndVisualGuardTests`가 기본 생성 `Act1ClassicBossPatternController`로 `Boss`/`Boss2`/`Boss3` 지원 및 `Boss3 == 2` 단언 | `Act1ClassicBossPatternController` 생성자에 기본값 `includeClassicBoss1And2 = true` 유지(테스트 100% 호환). 실전 `Act1SurvivalModeController`는 `false` + 전용 `GoblinKingPatternController`·`DragonFiendPatternController` 등록으로 중복 제거. Variant 보스는 ISP 인터페이스 `IBossVariantPatternController`로 우선 디스패치 |
| **Act 3/4 기존 45% HP 테스트** | `Phase5WorldMeterAndModesTests`가 `45%` HP에서 `Ignis.JustEnraged / IsEnraged` 및 `Oblivion.EnteredPhase2` 단언 | `PhaseB` 임계값을 `<= 65%`로 두고 `IsEnraged` / `IsPhase2`가 `BossPhase >= PhaseB`에서 true가 되도록 하위 호환 유지 + `PhaseC (<= 30%)` 전용 `IsPhaseC` / `JustEnteredPhaseC` 필드 추가로 3페이즈 완성 |
| **상단 중앙 HUD 6단 비겹침** | `Phase11CUiAndNavigationViewTests`가 `BossBarBottom > BattleBannerTop(810p = -169.5)` 단언 | `BossHealthBarView`의 `BossBarRoot`를 `anchoredPosition = (0, -106)`, `sizeDelta = (580, 60)`으로 설계 (`bossBottom = -166`, `-169.5` 대비 **`3.5px` 여유 확보**)하여 골든 브레이크 게이지(`540x9`)와 65%/30% 눈금을 무겹침 배치 |
| **파일 크기 / 0-GC / 싱글톤 / Zero-Blur** | 모든 `.cs <= 500줄`, View 싱글톤 `<= 8`, 핫패스 0바이트 할당, Blur 0 | 신규 도메인 로직은 SRP partial (`MonsterEntity.BossPhaseAndBreak.cs`) 및 독립 전략(`IBossPhasePolicy`, `BossFinisherResolver`)으로 분리, 이벤트는 `readonly struct`, View 싱글톤 **추가 0개**, Blur **0개** |

---

## 3. 단계별 세부 구현 계획 (Step 17-A ~ 17-E)

### Step 17-A — 보스 3페이즈 표준 라이프사이클 & 브레이크/그로기 도메인 코어 (Pure C#, 0-GC, OCP/DIP)

1. **신규 [`Assets/src/HappyShoot.Domain/Combat/BossPhaseAndBreakPolicy.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BossPhaseAndBreakPolicy.cs)** (~140줄):
   - `BossCombatPhase { PhaseA = 0, PhaseB = 1, PhaseC = 2 }`
   - `BossBreakSource { ElementalReaction, OverloadReaction, TagInEntrance, ReflectedProjectile, GimmickCounterplay, HeavyStomp, TacticalInterrupt, TrinityBurst }`
   - `BossVariantId { None = 0, MagmaColossus = 1, VoidExecutor = 2 }`
   - `IBossPhasePolicy` (OCP/DIP — 향후 Phase 19 승천 6/9 조기 페이즈 변이도 정책 교체만으로 확장 가능) & `DefaultBossPhasePolicy`:
     - 페이즈 임계값: `PhaseB <= 65%`, `PhaseC <= 30%`
     - 템포 배율: `PhaseA 1.00x`, `PhaseB 1.15x`, `PhaseC 1.32x`
     - 브레이크 최대치: Act 1 Boss1 `100f`, Boss2 / 중간보스 `130f`, Act 최종 보스 `160f`
     - 소스별 브레이크 축적량:
       - 일반 원소 반응(`Melt`/`Superconduct`): `+18`
       - **과부하(`Overload`) 특효 `2.0x`**: `+36`
       - 태그-인 진입 스킬: `+22`
       - 반사된 적 투사체 명중: `+28`
       - 지면 강타(`GroundStomp` / `Earthshaker`, `+60%`): `+19.2`
       - 기믹 카운터플레이(발타자르 레이저 몸빵 · 공허 균열 파괴): `+35`
       - 전술 차징 차단(드래곤 핀드 활공 차단): `+32`
       - 트라이니티 버스트 명중: `+45`
     - 그로기 스펙: 지속 `3.5s`, 받피증 `+40%`, 피버 보너스 `+25%`, 회복 후 재축적 쿨다운 `2.0s`.
     - 보너스 A 숨고르기: `PhaseTransitionBreatherSeconds = 0.60f`.
2. **신규 [`Assets/src/HappyShoot.Domain/Entities/BossEncounterCatalog.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/BossEncounterCatalog.cs)** (~120줄):
   - `BossVariantSpec` (`readonly struct`, 0-GC) 데이터 테이블:
     - `MagmaColossus`: 섀시 `MonsterType.ObsidianGolem`, 이름 `"Magma Colossus"` / `"마그마 콜로서스"`, 기본 HP `24000f`, 이속 `1.65f`, 접촉 피해 `54f`, 반경 `1.25f`, Exp `600`, Gold `1600`, 시각 스케일 `1.45f`, 용암-황금 틴트.
     - `VoidExecutor`: 섀시 `MonsterType.AbyssalKnight`, 이름 `"Void Executor"` / `"공허 집행관"`, 기본 HP `36000f`, 이속 `2.10f`, 접촉 피해 `68f`, 반경 `1.22f`, Exp `950`, Gold `2600`, 시각 스케일 `1.42f`, 공허-황금 틴트.
3. **신규 [`Assets/src/HappyShoot.Domain/Entities/MonsterEntity.BossPhaseAndBreak.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterEntity.BossPhaseAndBreak.cs)** (~210줄, SRP partial):
   - 상태: `BossVariant`, `IsBossOverride`, `BossPhase`, `BossPhaseTempoMultiplier`, `MaxBreakGauge`, `CurrentBreakGauge`, `BreakGaugeNormalized`, `GroggyTimer`, `IsBossGroggy`, `PhaseBreatherTimer`, `IsInPhaseBreather`, `GroggyCountThisFight`.
   - `ConfigureAsBossVariant(...)`, `InitializeBossLifecycle(...)`, `EvaluateBossPhaseTransition()`, `ApplyBossBreakDamage(...)`, `TickBossPhaseAndBreak(dt)`.
   - `PhaseB` / `PhaseC` 진입 시 `BossPhaseTransitionedEvent`, `SetBgmTensionEvent`, `BossPhaseBreatherPulseEvent` 발행.
   - 브레이크 `100%` 도달 시 `GroggyTimer = 3.5f`, `CurrentBreakGauge = 0f`, `BossGroggyStateChangedEvent(..., isGroggy: true, ...)` 발행.
4. **기존 도메인 연결 (최소 침습)**:
   - [`BossEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/BossEvents.cs): `BossDiedEvent`에 선택적 `bool wasGroggy = false` 추가(하위 호환 100%) + 신규 `readonly struct` 이벤트 5종 (`BossPhaseTransitionedEvent`, `BossBreakUpdatedEvent`, `BossGroggyStateChangedEvent`, `BossFinisherExecutedEvent`, `BossPhaseBreatherPulseEvent`).
   - [`MonsterEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterEntity.cs): `IsBoss => IsBossOverride || MonsterArchetypeCatalog.Get(Type).IsBoss;`, 그로기 시 최종 피해 `1.40x`, 피격 후 `EvaluateBossPhaseTransition()` 호출, 사망 시 `wasGroggy` 전달.
   - [`MonsterEntity.AiAndStatus.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterEntity.AiAndStatus.cs): `UpdateStatusEffects`에서 `TickBossPhaseAndBreak(dt)` 호출, `UpdateAI`에서 `IsBossGroggy` 시 이동 및 원거리 공격 완전 정지.
   - [`MonsterSpawner.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterSpawner.cs): `SpawnBossVariant(BossVariantId, Vector2D, float hpMult, float dmgMult)` 추가.
   - 브레이크 5대 소스 배선:
     - [`ElementalReactionResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/ElementalReactionResolver.cs): 원소 반응 / 과부하 `2.0x` 브레이크.
     - [`CombatHitResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Skills/CombatHitResolver.cs): `tag_*` 태그-인, `GroundStomp`/`Earthshaker`, `TrinityBurst` 브레이크.
     - [`EnemyProjectileSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/EnemyProjectileSimulation.cs): 반사탄 보스 명중 시 `+28` 브레이크.
     - [`BossCombatResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BossCombatResolver.cs): 발타자르 시즈 레이저 몸빵 시 선택적 `boss` 인자에 `+35` 브레이크.
     - [`Act4VoidSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/Act4VoidSimulation.cs): 공허 균열 파괴 시 주변 보스 `+35` 브레이크.

---

### Step 17-B — 기존 7보스 전원 고유 패턴 & 3페이즈 업그레이드 (OCP 플러그인)

1. **신규 [`Assets/src/HappyShoot.View/Monsters/GoblinKingPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/GoblinKingPatternController.cs)** (~190줄, `MonsterType.Boss`):
   - `if (_boss.IsBossGroggy || _boss.IsInPhaseBreather) return;`
   - **Phase A (`100~65%`)**: 예고 원형 **점프 슬램**(`3.4m` 충격파) + **3갈래 도끼 투척**(`DarkSlash` 부채꼴).
   - **Phase B (`65~30%`)**: **황금 폭탄 3연투**(지연 원형 장판) + **고블린 호위 소환**(스쿼드 캡 준수 `Bat`/`Slime` 2기).
   - **Phase C (`30~0%`)**: `1.32x` 템포 + **2연속 점프 슬램 광폭화** + **5갈래 도끼 투척**.
2. **신규 [`Assets/src/HappyShoot.View/Monsters/DragonFiendPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/DragonFiendPatternController.cs)** (~210줄, `MonsterType.Boss2`):
   - **Phase A (`100~65%`)**: **120° 화염 브레스**(부채꼴 예고 + 7연 `BossFlame`) + **마그마 장판 2개**.
   - **Phase B (`65~30%`)**: **예고선 활공 돌진**(`0.65s` 차징) + **8방향 화염구 링**.
     - **카운터플레이 기믹**: 활공 차징 중 보스가 `IsFrozen` / `IsShocked` / `IsGuardBroken`(과부하)에 걸리면 돌진을 즉시 차단하고 **`BossBreakSource.TacticalInterrupt (+32)`** 대량 브레이크 부여!
   - **Phase C (`30~0%`)**: `1.32x` 템포 + **십자 화염 브레스** + **4연 마그마 투하**.
3. **기존 컨트롤러 3페이즈 & 그로기 통합 업그레이드**:
   - [`Act1ClassicBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/Act1ClassicBossPatternController.cs): `includeClassicBoss1And2 = true` 옵션 추가 + 그로기/숨고르기 시 외부 틱 중지.
   - [`Act1SurvivalModeController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Modes/Act1SurvivalModeController.cs): `GoblinKingPatternController` + `DragonFiendPatternController` 등록, Classic은 `includeClassicBoss1And2: false`로 `Boss3` 전담.
   - [`ArchLichPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/ArchLichPatternController.cs): 그로기/숨고르기 정지 + `BossPhaseTempoMultiplier` 적용 + Phase B 10방향 / Phase C 12방향 영혼 나선 및 5연 데스 슬래시.
   - [`BalthazarBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/BalthazarBossPatternController.cs): 그로기/숨고르기 정지 + 시즈 레이저에 `_bossEntity` 전달(몸빵 브레이크 `+35`) + 3페이즈 템포 + Phase C 12방향 도끼 러시.
   - [`Act3VolcanoSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/Act3VolcanoSimulation.cs) & [`IgnisBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/IgnisBossPatternController.cs): `BossPhase` 기반 3페이즈(`65%` Phase B, `30%` Phase C 4연 용암 + 14방향 화염 링) + 그로기 정지.
   - [`Act4VoidSimulation.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/Act4VoidSimulation.cs) & [`OblivionBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/OblivionBossPatternController.cs): `BossPhase` 기반 3페이즈(`65%` Phase B, `30%` Phase C 16방향 공허 십자 + 고속 안전링) + 그로기 정지.

---

### Step 17-C — Act 3 중간보스 「마그마 콜로서스」 & Act 4 중간보스 「공허 집행관」

1. **ISP/OCP 디스패처 확장**:
   - [`IBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/IBossPatternController.cs): `public interface IBossVariantPatternController : IBossPatternController { BossVariantId SupportedVariant { get; } bool SupportsVariant(BossVariantId variant); }` 추가.
   - [`BossPatternDispatcher.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/BossPatternDispatcher.cs): 고정 크기(4) `_variantRegistry` 배열 추가(0-GC). `TryBind`에서 `ctx.Boss.BossVariant != BossVariantId.None`이면 Variant 컨트롤러를 우선 바인딩.
2. **신규 [`Assets/src/HappyShoot.View/Monsters/MidBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MidBossPatternController.cs)** (~210줄):
   - 생성자 인자 `BossVariantId`로 `MagmaColossus`와 `VoidExecutor` 2종 인스턴스를 깔끔하게 구동(DRY + OCP):
     - **마그마 콜로서스** (`Act3VolcanoSimulation.MidBossSpawnTime = 45.0f`):
       - Phase A: 대지 강타(`3.6m` 원형 예고) + 5갈래 용암 바위.
       - Phase B (`<= 65%`): 마그마 2연 장판 + 흑요석 충격파.
       - Phase C (`<= 30%`): 3연속 대지 강타 + 10방향 용암 노바.
       - **격파 보상**(`Act3VolcanoModeController`): Act 종료 없이 보물 상자/보너스 보석 드랍 + 전용 축하 배너!
     - **공허 집행관** (`Act4VoidSimulation.MidBossSpawnTime = 50.0f`):
       - Phase A: 안전거리(`2.5m+`) 점멸 기습 + 쌍X자 베기.
       - Phase B (`<= 65%`): 보조 공허 균열 소환 + 6방향 영혼구 부채꼴.
       - Phase C (`<= 30%`): 3연 점멸 베기 + 10방향 공허 링.
       - **격파 보상**(`Act4VoidCitadelModeController`): Act 종료 없이 전원 태그-인 쿨다운 초기화 + 보물 상자/보석 드랍 + 축하 배너!
3. **시각 구분 & 부트스트랩 배선**:
   - [`MonsterSpawnerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MonsterSpawnerView.cs): `SpawnBossVariant(...)` 헬퍼 및 `SyncActiveViews` 내 Variant 스케일 배율(`1.42x~1.45x`) 반영.
   - [`GameBootstrapUiFactory.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrapUiFactory.cs): 공용 `BossPatternDispatcher`에 신규 컨트롤러(`GoblinKing`, `DragonFiend`, `MagmaColossus`, `VoidExecutor`) 등록해 Act 1~4 및 무한 모드 일관 구동.

---

### Step 17-D — ⚡ 킬러 기능 #2: 보스 브레이크/피버 처형 컷인 & 보너스 보석

1. **신규 [`Assets/src/HappyShoot.Domain/Combat/BossFinisherResolver.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Combat/BossFinisherResolver.cs)** (~110줄, Pure Domain, 0-GC):
   - `BossFinisherKind { None = 0, GroggyBreakFinisher = 1, FeverFinisher = 2, TranscendentFinisher = 3 }`
   - 보스 처치 시 `wasGroggy`와 `isFeverActive`를 판정:
     - `wasGroggy && isFeverActive` → **`TranscendentFinisher`** (`+2 보너스 보석` + 피버 `+35%` 환급 — **보너스 B**)
     - `wasGroggy` → **`GroggyBreakFinisher`** (`+1 보너스 보석`)
     - `isFeverActive` → **`FeverFinisher`** (`+1 보너스 보석`)
   - 성공 시 `BossFinisherExecutedEvent` 발행.
2. **프레젠테이션 연결 (싱글톤 추가 0개, 기존 컴포넌트 재사용)**:
   - [`BattleEventManagerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/LevelDesign/BattleEventManagerView.cs):
     - `BossGroggyStateChangedEvent` 구독 → 그로기 진입 시 `_feverSystem.AddBonusCharge(25f, leader)`.
     - `BossPhaseBreatherPulseEvent` 구독 → 플레이어 주변 `8.5m` 적 탄막 소거 (**보너스 A**).
     - `BossDiedEvent` 구독 → `BossFinisherResolver.TryExecuteFinisher(...)` 호출 → 처형 발동 시 `_gemManager.SpawnGemStone(...)`으로 보너스 보석 1~2개 드랍 + `TranscendentFinisher` 피버 환급.
   - [`BossIntroBannerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/BossIntroBannerView.cs):
     - `BossFinisherExecutedEvent` 구독 → 기존 Zero-Blur `SlashRibbon`을 **황금/크림슨 처형 컷인 스타일**로 `1.25s` 재활용 (`"⚡ BREAK FINISHER! ⚡"`, `"🔥 FEVER FINISHER! 🔥"`, `"✦ TRANSCENDENT EXECUTION! ✦"`, 부제 `"+1 / +2 보너스 보석 획득!"`, 종료 시 자동 비활성화 0-Overdraw).
   - [`ImpactCutLineVfxView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Effects/ImpactCutLineVfxView.cs):
     - `BossFinisherExecutedEvent` 구독 → 보스 사망 위치에 **3연속 황금 대각 일섬 컷라인 버스트**(0-GC 풀 재사용).

---

### Step 17-E — `BossHealthBarView` 골든 브레이크 게이지 & 65%/30% 페이즈 눈금 (Zero-Blur, 무겹침)

- 수정 [`Assets/src/HappyShoot.View/UI/BossHealthBarView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/BossHealthBarView.cs) (~280줄):
  - `BossBarRoot`: `anchoredPosition = (0f, -106f)`, `sizeDelta = (580f, 60f)` (`bossBottom = -166f`, `BattleBanner` 810p 환산 `-169.5f` 대비 `3.5px` 안전 여백).
  - 내부 3단 컴팩트 레이아웃:
    1. 상단 보스 이름 + 페이즈 뱃지(`[I]` / `[II]` / `[III]` — 사전 할당 문자열 0-GC, 높이 `20px`).
    2. 중단 HP 트랙(`540 x 20px`) + **65% (`anchorX = 0.65`) & 30% (`anchorX = 0.30`) 3페이즈 다이아 눈금 2개**.
    3. 하단 슬림 **골든 브레이크 게이지(`540 x 9px`)** — 일반 시 황금색 채움, 그로기 중 밝은 백금 펄스 + `"⚡ BREAK! +40% DMG ⚡"` 카운트다운 표시.
  - `BossBreakUpdatedEvent`, `BossGroggyStateChangedEvent`, `BossPhaseTransitionedEvent` 구독 + 테스트 검증용 프로퍼티(`BreakFill`, `IsShowingGroggy`, `PhaseTickCount`) 노출.

---

## 4. 형님께 드리는 2가지 추가 보너스 제안 (구현 전 확정 요청)

구현에 들어가기 전에 보스전 손맛과 공정성을 한 단계 더 높여줄 **2가지 보너스 아이디어**를 제안드립니다. 둘 다 기존 파이프라인에 최소 코드(총 ~45줄)로 0-GC 구현이 가능하므로 함께 포함하시는 것을 추천드립니다!

1. **보너스 A — 페이즈 전환 탄막 소거 숨고르기 (`Phase Transition Breather`, 0.60초)**
   - 보스가 65%/30% 페이즈로 넘어갈 때 흔한 "무적 프레임(플레이어 극딜 증발)" 대신, **플레이어 피해는 그대로 들어가되 보스 패턴만 0.60초 유예 + 플레이어 주변 8.5m 적 탄막 즉시 소거 파동**을 일으켜 배너 연출 도중 억까 피격을 원천 차단합니다.
2. **보너스 B — 초월 처형 (`Transcendent Finisher`, 그로기 + 피버 동시 처치)**
   - 브레이크 그로기(`+40% 피증`)와 피버 모드가 겹친 극딜 타이밍에 보스를 마무리하면 일반 처형(`+1 보석`)에서 격상된 **「✦ 초월 처형 ✦」** 황금 3연 일섬 컷인과 함께 **보너스 보석 `+2개` + 피버 게이지 `+35%` 즉시 환급**을 제공합니다.

---

## 5. 검증 계획 & 완료 기준 (Acceptance Criteria)

### 신규 테스트 스위트
1. **Domain 테스트** — `Assets/tests/HappyShoot.Domain.Tests/Phase17BossPhaseBreakAndFinisherTests.cs` (6~7개):
   - 3페이즈 전환(`100% → 65% Phase B → 30% Phase C`) · 템포 배율 · 이벤트(`BossPhaseTransitionedEvent`, `BossPhaseBreatherPulseEvent`) · Act 3/4 기존 45% 테스트 무회귀 검증.
   - 브레이크 게이지 전 소스 축적(과부하 `2.0x` 특효 · 태그-인 · 반사탄 · 지면 강타 `+60%` · 발타자르 레이저 몸빵 · 공허 균열 파괴) → `100%` 시 `3.5s` 그로기(`+40%` 피증, 이동 정지, `+25%` 피버 이벤트, 정상 복귀).
   - `BossEncounterCatalog` & `MonsterSpawner.SpawnBossVariant` (`MagmaColossus`, `VoidExecutor`)가 29종 `MonsterType`을 유지하면서 `IsBoss == true` 및 `BossSpawnedEvent` 발행 검증.
   - `BossFinisherResolver` 4분기(`None` / `GroggyBreakFinisher +1` / `FeverFinisher +1` / `TranscendentFinisher +2`) 검증.
   - 정상 상태(`TickBossPhaseAndBreak` + `ApplyBossBreakDamage` + `EvaluateBossPhaseTransition`) **0-GC (0 bytes)** 검증.
2. **View 테스트** — `Assets/tests/HappyShoot.View.Tests/Phase17BossPatternsAndFinisherViewTests.cs` (4~5개):
   - `BossHealthBarView`의 65%/30% 눈금 2개, 골든 브레이크 게이지, 그로기 펄스, Zero-Blur, 상단 HUD 6단 무겹침(`Phase11CUiAndNavigationViewTests` 포함) 검증.
   - `GoblinKingPatternController`, `DragonFiendPatternController`, `MidBossPatternController`(`MagmaColossus` / `VoidExecutor`)의 `BossPatternDispatcher` 바인딩, 그로기 중 패턴 정지, 정상 상태 **0-GC `Tick`** 검증.
   - `BossIntroBannerView` & `ImpactCutLineVfxView`의 `BossFinisherExecutedEvent` 반응(3연 일섬 컷라인 + 황금 처형 배너 + 자동 비활성화) 검증.
   - `BattleEventManagerView`의 그로기 피버 충전 + 처형 보너스 보석 스폰 + 페이즈 숨고르기 탄막 소거 검증.

### 전체 CI & 밸런스 게이트
- `pwsh scripts/ci_run_domain_tests.ps1` → **8/8 정적 CI 가드레일 PASS + 432+ 도메인 테스트 ALL PASS**
- `pwsh scripts/ci_run_view_tests.ps1` → **564+ Unity 6 Batchmode EditMode 테스트 ALL PASS (View 싱글톤 `<= 8`)**
- `pwsh scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` → 3직업 생존율/DPS 회귀 0
- 완료 후 결과서 `docs/TEST_RESULTS_PHASE17_BOSS_3PHASE_AND_FINISHER.txt` 기록 및 관련 `APP_MAP` 서브맵 동기화.
