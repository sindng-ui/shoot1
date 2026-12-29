# Important: HappyShoot Performance & Architecture Guardrails (필수 숙지 가드레일)

> **자동 숙지 원칙**: `important/` 폴더의 모든 문서는 새 대화 시작 및 날짜 변경 시 필수 숙지 대상입니다.  
> **자동 검증 강제**: 아래 규칙은 `scripts/ci_run_domain_tests.ps1`, `scripts/ci_run_view_tests.ps1`, `scripts/run_balance_sim.ps1`, `scripts/check_app_map.ps1` 및 `.agents/skills/final-check/SKILL.md`("최종 점검 해줘")로 검증됩니다.  
> **영구 업데이트 원칙**: 최적화·회귀 수정으로 새 교훈을 얻을 때마다 이 문서를 함께 갱신하세요.

---

## 1. Zero-GC & Memory / Pooling (C# / Unity)
- **핫 패스 0-GC 엄수**: `Update`, `Tick`, `LateUpdate`, `FixedUpdate`, 전투·AI·HUD 갱신 경로에서 0 bytes GC를 유지하세요.
  - LINQ(`.Where`/`.Select`/`.OrderBy`/`.ToList`/`.Any`/`.Count()`), 비-struct `foreach`, 프레임당 `new List<>`/`new Dictionary<>`/`new[]`, 클로저 캡처, 박싱(`enum` 딕셔너리 비교자 누락, `object` 인자, `string.Format`) 금지.
  - UI 숫자·텍스트 갱신은 `string` 결합/`ToString()` 대신 `TMP_Text.SetText`, `UiZeroGcFormatHelper`, `DamageNumberCache`를 사용하세요.
- **유계 상한(Bounded Caps) & 풀링**: `ObjectPool`, `ViewObjectPool`, `PooledActiveList<T>`, O(1) swap-back 풀을 사용하세요.
  - 상한: 몬스터 `1,280`(스폰 캡 `1,200`), 아군 투사체 `256`, 적 탄막 Soft Cap `18` / 풀 `96`, 데미지 텍스트 `64`(+프레임 예산), 해저드 존 `24`, 필드 오브젝트 `16`, `SpatialGrid2D` 버킷 `512` + 빈 셀 즉시 프루닝.
- **구독·리소스 대칭 정리**:
  - `EventBus.Subscribe` ↔ `Unsubscribe`를 `OnDestroy`/`Dispose`/`Exit`에서 100% 대칭 해제하세요.
  - `ReturnToHub()` 0-리로드 전환 시 풀·세션·레벨·타이머·정적 캐시가 잔류하지 않도록 정리하세요.
  - 모든 런타임 아트 텍스처는 GPU-Only(`isReadable == false`)를 유지하고 캐시는 `UnifiedSpriteLoader.ClearAllCaches()`로 정리 가능해야 합니다.

---

## 2. CPU, Simulation & Determinism
- **공간 분할 & 재진입 안전성**: 몬스터·보석·투사체 탐색에서 $O(N^2)$ 전체 루프를 금지하고 `SpatialGrid2D` + 재사용 쿼리 버퍼를 사용하세요. 연쇄 피격/폭파 등 재진입 가능 경로는 반드시 버퍼 덮어쓰기 가드를 두세요(Phase 20 `RelicManager._corpseQueryBuffer` 교훈).
- **고비용 Unity API 핫 패스 금지**: `Update`/`Tick` 내 `FindObjectsByType`, `FindObjectOfType`, `GameObject.Find`, `GetComponent`, `Camera.main`, `Resources.Load`, `Invoke`, `SendMessage` 호출 금지(초기화 시 캐싱 + 1회 프로브 캐시).
- **결정론 & 수치 SSOT**:
  - Domain 시뮬레이션·웨이브·밸런스는 `System.Random`/`UnityEngine.Random` 직접 호출 대신 `IRandomSource`(`SeededRandomSource`)를 주입하세요.
  - UI/Pause/HitStop 타이머는 `Time.unscaledDeltaTime`과 `Time.deltaTime`을 엄격히 구분하고, `NaN`/`Infinity`/0-나눗셈/프레임 스파이크 클램핑을 지키세요.
  - `CooldownHastePolicy`(최종 쿨감 상한 `62%`, 룬 포함 최저 배율 `0.35x`, 일반 액티브 최소 쿨 `0.22s`) 및 `DifficultyCurveResolver` SSOT를 우회하지 마세요.

---

## 3. Rendering, GPU, UI & Audio (URP 2D / Zero-Blur)
- **Zero-Blur 전면 금지**: `GaussianBlur`, `BackdropBlur`, `TranslucentImage`, `UIBlur`, `UniversalBlur`, 멀티패스 블러 셰이더 사용을 금지합니다(CI #3 FAIL).
- **SRP Batcher & MPB 규율**:
  - `MaterialPropertyBlock`은 정지/유휴 시 0-쓰기를 유지하고, 플래시 종료 시 `HitFlashMaterialHelper.ClearFlash`(`SetPropertyBlock(null)`)로 2D Sprite Batcher에 복귀시키세요.
  - `HeroChibiUnlit.shader`는 `"DisableBatching"="True"` 및 `_ShearPivotWS` 월드 피벗 클램프 안전망을 유지하세요.
- **UI 성능·레이아웃·오디오**:
  - 4계층 `UiLayer` Canvas(`Hud`/`Popup`/`Overlay`/`System`), `SafeArea`, 상단 HUD 6요소 비겹침을 유지하세요.
  - 유휴 비네트/오버레이는 Overdraw `0%`(`enabled = false` / `SetActive(false)`), 투명 터치존은 `NonDrawingGraphic`, 스킨은 GPU-Only 9-Slice, 아이콘은 Raw 이모지 0건(`UiIconRichText`)을 지키세요.
  - `SortingLayerHelper` 6티어 정렬(VFX 매몰 방지) 및 `AudioMixer` 4버스(`Master`/`BGM`/`SFX`/`UI`) 파라미터 정합성·Dirty-Check를 유지하세요.

---

## 4. Architecture, Regression & Documentation
- **Domain 순수성 & View 누수 차단**: `HappyShoot.Domain`은 `noEngineReferences: true`를 유지하고, `HappyShoot.View`에서 전투/상태이상 직접 변이(`CombatHitResolver.ResolveHit`, `.TakeDamage(`, `.ApplyBurn/Chill/Freeze/Shock(`)를 금지합니다(`DevCheatButtonHelper.cs` 제외, CI #2 FAIL).
- **View 싱글톤 래칫 `<= 8`**: `HappyShoot.View` 내 신규 `public static ... Instance` 추가를 금지하고 DI / `GameRuntimeContext`로 주입하세요(`ViewArchitectureGuardTests` 검증).
- **파일 크기 상한**: `Assets/` 아래 모든 `.cs` 파일은 **`500줄 이하`**(480줄+ 사전 분할 경고, CI #1 FAIL, 절대 상한 900줄).
- **SSOT & 레거시 재유입 차단**:
  - 밸런스 설정 SSOT는 `Assets/Resources/Config/skill_configs.json` 단일 파일(`Assets/Config/skill_configs.json` 금지, CI #5)이며 `SkillBalanceJsonReader` ↔ Unity `JsonUtility` 1:1 동치를 유지합니다.
  - 표준 `Resources/` 경로(`Drops`/`Skills`/`Vfx/Battle`/`Monsters/DarkKnight`) 준수(CI #6), 삭제된 11개 구 개별 스킬 매니저 뷰 및 1줄 빈 스텁 `.cs` 재유입 금지(CI #4, #7).
- **9모드 격리 & 세이브 하위호환**: 9개 `IGameModeController` 전환·`ReturnToHub()` 정리, 연속 출격(`ResumeForNextAct`) 재화/클리어 워터마크 중복 정산 방지, Save Schema v4 하위호환을 유지하세요.
- **APP_MAP 2-Depth & 문서 위생**:
  - 루트 `APP_MAP.md` `<= 120줄 / 12 KB`, 각 `docs/app_map/*.md` `<= 150줄 / 30 KB`, 상대 경로 링크만 허용(`file:///` 금지, `scripts/check_app_map.ps1` / CI #8 검증).
  - 작성 후 7일이 지난 `docs/PLAN_*.md`는 `scripts/archive_old_plans.ps1`로 `docs/history/`에 아카이빙합니다.
