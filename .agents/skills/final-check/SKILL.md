---
name: final-check
description: >-
  Use this skill whenever the user says "최종 점검 해줘", "최종 점검", "최종점검",
  or asks for a post-implementation performance (Zero-GC, Memory, CPU, Rendering/UI)
  and regression audit for HappyShoot (Unity 6 / Pure C# Domain).
  Inspects recent git changes line-by-line across 4 dimensions (Zero-GC & Memory,
  CPU & Simulation, Rendering/UI/Audio, Architecture & Regression), runs automated
  CI/View/Balance/APP_MAP guardrails, and produces a structured report with concrete fix proposals.
---

# Final Check — HappyShoot 성능(Zero-GC · CPU · Rendering/UI) & 리그레션 정밀 감사 스킬

구현 완료 후 사용자가 **"최종 점검 해줘"**라고 요청하면 아래 4단계를 빠짐없이 순서대로 실행한다.

---

## 1. 변경 범위 수집 (Scope Collection)
1. `git status -s`, `git diff --stat`, `git diff`로 수정·추가된 파일 목록과 변경 라인을 확인한다.
2. **신규(untracked) 파일도 모두 전문 열람**하여 라인 단위로 감사한다.
3. [`important/performance_and_arch_guardrails.md`](../../../important/performance_and_arch_guardrails.md) 및 변경 경로에 해당하는 [`APP_MAP.md`](../../../APP_MAP.md) / `docs/app_map/*.md` 하위 맵과 가드레일 위반 여부를 함께 대조한다.

---

## 2. 4축 정밀 코드 감사

### 1축 — Zero-GC & Memory 감사 (C# / Unity Allocation & Pooling)
- **핫 패스 0-GC 위반 점검**: `Update`, `Tick`, `LateUpdate`, `FixedUpdate`, 전투·스킬·AI·HUD 갱신 경로에 아래 할당 패턴이 없는지 확인한다.
  - LINQ(`.Where`, `.Select`, `.OrderBy`, `.ToList`, `.Any`, `.Count()`), 비-struct `foreach` 열거자
  - 프레임당 `new List<>` / `new Dictionary<>` / `new[]` 할당, 클로저 람다 캡처
  - 값타입 박싱(`enum` 키 딕셔너리 커스텀 `IEqualityComparer` 누락, `object` 인자, `string.Format`)
  - 문자열 결합(`+`, `$""`, `.ToString()`) — 매 프레임 UI 텍스트는 `TMP_Text.SetText`, `UiZeroGcFormatHelper`, `DamageNumberCache` 사용 여부 확인
- **유계 상한(Bounded Caps) & 풀링**:
  - `ObjectPool`, `ViewObjectPool`, `PooledActiveList<T>`, O(1) swap-back 풀 사용 및 상한 준수 확인(몬스터 `1,280`/`1,200`, 아군 투사체 `256`, 적 탄막 Soft Cap `18` / 풀 `96`, 데미지 텍스트 `64` + 프레임 예산, 해저드 존 `24`, 필드 오브젝트 `16`, `SpatialGrid2D` 버킷 `512` + 빈 셀 프루닝).
- **구독 & 네이티브 리소스 정리**:
  - `EventBus.Subscribe` ↔ `Unsubscribe`가 `OnDestroy`/`Dispose`/`Exit`에서 100% 대칭 해제되는지 확인한다.
  - `ReturnToHub()` 0-리로드 전환 시 풀·세션·레벨·타이머·정적 캐시 잔류 누수가 없는지 확인한다.
  - 런타임 `Texture2D`/`Sprite`/`Material`/`Mesh` 생성 시 GPU-Only(`isReadable == false`) 준수, 캐시 재사용 및 `UnifiedSpriteLoader.ClearAllCaches()`/`Destroy` 정리 경로를 확인한다.

### 2축 — CPU & Simulation 핫 패스 감사
- **연산 복잡도 & 공간 분할**:
  - 몬스터·보석·투사체 탐색에 $O(N^2)$ 전체 루프가 없는지, `SpatialGrid2D` + 재사용 쿼리 버퍼를 사용하는지 확인한다.
  - 연쇄 피격·폭파 등 **재진입 가능 경로에서 공유 쿼리 버퍼 덮어쓰기 가드**가 있는지 확인한다(Phase 20 `RelicManager._corpseQueryBuffer` 교훈).
- **고비용 Unity API 핫 패스 금지**:
  - `Update`/`Tick` 내 `FindObjectsByType`, `FindObjectOfType`, `GameObject.Find`, `GetComponent`, `Camera.main`, `Invoke`, `SendMessage`, 반복 `Resources.Load` 호출이 없는지 확인한다.
- **결정론 & 수치 안정성**:
  - Domain 시뮬레이션·웨이브·밸런스에 `System.Random`/`UnityEngine.Random` 직접 호출 대신 `IRandomSource`(`SeededRandomSource`) 주입이 유지되는지 확인한다.
  - UI/Pause/HitStop 경로의 `Time.deltaTime` vs `Time.unscaledDeltaTime` 구분, `NaN`/`Infinity`/0-나눗셈/프레임 스파이크 클램핑을 점검한다.
  - `CooldownHastePolicy`(최종 쿨감 상한 `62%`, 룬 포함 최저 배율 `0.35x`, 일반 액티브 최소 쿨 `0.22s`) 및 `DifficultyCurveResolver` SSOT 우회 여부를 확인한다.

### 3축 — Rendering, GPU, UI & Audio 감사 (URP 2D / Zero-Blur / Batching)
- **Zero-Blur 엄수**: `GaussianBlur`, `BackdropBlur`, `TranslucentImage`, `UIBlur`, `UniversalBlur`, 멀티패스 블러 셰이더 사용이 0건인지 확인한다.
- **SRP Batcher & MPB 무결성**:
  - `MaterialPropertyBlock` 정지/유휴 시 0-쓰기, 플래시 종료 시 `HitFlashMaterialHelper.ClearFlash`(`SetPropertyBlock(null)`) 배칭 복구 여부를 확인한다.
  - `HeroChibiUnlit.shader`의 `"DisableBatching"="True"` 및 `_ShearPivotWS` 월드 피벗 클램프 안전망 훼손 여부를 확인한다.
- **UI 성능 & 레이아웃**:
  - 4계층 `UiLayer` Canvas(`Hud`/`Popup`/`Overlay`/`System`), `SafeArea`, 상단 HUD/모달 비겹침, 유휴 비네트/오버레이 Overdraw `0%`(`enabled = false`/`SetActive(false)`), 투명 터치존 `NonDrawingGraphic`, GPU-Only 9-Slice, Raw 이모지 0건(`UiIconRichText`), 매 프레임 불필요한 Canvas 레이아웃 Dirty 리빌드 유발 여부를 점검한다.
- **Sorting Layer & Audio**:
  - `SortingLayerHelper` 6티어 정합성(VFX 매몰 방지), `AudioMixer` 4버스(`Master`/`BGM`/`SFX`/`UI`) 파라미터 정합성·Dirty-Check, 콘솔 경고/에러 0건을 확인한다.

### 4축 — Architecture, Regression & Edge-Case 감사
- **아키텍처 불변식 8대+ 계약**:
  - `HappyShoot.Domain` `noEngineReferences: true` 유지 (`UnityEngine` 참조 0건).
  - View 전투 변이 누수 0건(`CombatHitResolver.ResolveHit`, `.TakeDamage(`, `.ApplyBurn/Chill/Freeze/Shock(` 금지 — `DevCheatButtonHelper.cs` 제외).
  - View 싱글톤 래칫 `<= 8` 엄수(신규 `public static ... Instance` 추가 금지 → DI / `GameRuntimeContext` 주입).
  - `Assets/` 아래 모든 `.cs` 파일 `<= 500줄` 엄수(480줄 이상 사전 분할 경고, 절대 상한 900줄).
  - `Assets/Resources/Config/skill_configs.json` 단일 SSOT 및 `SkillBalanceJsonReader` ↔ Unity `JsonUtility` 1:1 동치, 표준 `Resources/` 경로, 구 11개 개별 스킬 매니저 및 1줄 빈 스텁 `.cs` 재유입 0건.
- **호출처 & 9모드/다영웅 격리 (Regression)**:
  - `git grep`으로 수정된 심볼·이벤트·모델의 모든 호출처와 Save Schema v4 하위호환성을 확인한다.
  - 9개 `IGameModeController`(Hub / Act 1 / SideScroll / Bastion / Carriage / Act 3 / Act 4 / Endless / Sandbox) 전환·`ReturnToHub()` 0-리로드, `ResumeForNextAct` 재화/클리어 워터마크 중복 정산 방지, 3영웅(전사/궁수/마법사) + AI 동료 + 게스트 동료 격리를 점검한다.
- **문서 동기화 & 7일 계획서 아카이빙**:
  - `APP_MAP.md` (`<= 120줄 / 12 KB`) 및 `docs/app_map/*.md` (`<= 150줄 / 30 KB`, 상대 경로 링크만 허용) 동기화 여부를 확인한다.
  - `docs/` 루트 7일 경과 `PLAN_*.md`의 `docs/history/` 아카이빙 필요 여부를 확인한다.

---

## 3. 자동 검증 실행
변경 범위에 해당하는 아래 명령을 순차 실행한다(PowerShell 5.1/7 호환 — 개별 실행 또는 `;` 사용):
1. **항상 실행** — Fast-Track Domain CI + 8대 정적 가드레일:
   `pwsh -File scripts/ci_run_domain_tests.ps1`
2. **항상 실행** — APP_MAP 2-Depth 용량·링크·커버리지 무결성:
   `pwsh -File scripts/check_app_map.ps1`
3. **View / Shader / Config / View.Tests 변경 시** (`Assets/src/HappyShoot.View/`, `Assets/Resources/Shaders/`, `Assets/Resources/Config/`, `Assets/tests/HappyShoot.View.Tests/`):
   `pwsh -File scripts/ci_run_view_tests.ps1`
   *(Unity Editor 미실행 시 전체 EditMode 스위트 실행, 실행 중이면 4-어셈블리 통합 컴파일 0에러 폴백 자동 수행)*
4. **전투·스킬·몬스터·난이도·웨이브·성물·룬·`skill_configs.json` 변경 시**:
   `pwsh -File scripts/run_balance_sim.ps1 -Matrix -GateCheck -Seeds 3`
   *(마스터 설계도 12/12 KPI 게이트 검증, 실패 시 ExitCode 2)*
5. **`docs/` 변경 또는 주기 점검 시**:
   `pwsh -File scripts/archive_old_plans.ps1 -DryRun`

---

## 4. 결과 보고 및 후속 조치
- **4개 축(Zero-GC & Memory / CPU & Simulation / Rendering·UI·Audio / Architecture & Regression)** 각각을 아래 구조로 보고한다:
  - `✅ 통과 항목` (핵심 확인 근거 요약)
  - `⚠️ 발견된 이슈` (심각도 `상/중/하` + 클릭 가능한 `file://` 경로·라인 링크 + 원인 + 해결안)
- **자동 검증 결과 요약 표**와 함께, 발견된 이슈가 있으면 일괄 수정안을 제시하고 형님 확인 후 즉시 수정 + 재검증한다.
- 단, 형님이 **"최종 점검하고 바로 고쳐줘"**처럼 즉시 수정을 함께 요청한 경우에는 발견 이슈를 바로 수정한 뒤 재검증 결과까지 한 번에 보고한다.
