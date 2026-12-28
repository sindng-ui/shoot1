# 🛡️ Phase 13 · Stage 0 구현 계획서: 회귀 방지 안전망(Regression Safety Net) 선행 구축

> **상위 마스터 계획**: [`docs/PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md`](PLAN_PHASE13_ARCHITECTURE_REFACTORING_MASTER.md)  
> **작성 일자**: 2026-12-27  
> **상태**: ✅ **완료 (프로덕션 코드 `Assets/src/**` 변경 0줄 · Gate 1 398/398 PASS · Gate 2/3 4-어셈블리 통합 컴파일 0에러 PASS)**

---

## 🎯 목표

Stage 1~5 구조 리팩토링에 앞서 **프로덕션 코드를 1줄도 수정하지 않은 상태**에서, 매핑 누락·스탯/비주얼 드리프트·리깅 계층 파손·싱글톤 증식·설정 JSON 파손·빈 스텁/중복 설정 방치를 자동으로 적발하는 아키텍처 가드 테스트와 CI 5대 가드레일을 구축합니다.

---

## 📋 구현 항목 (사전 보강 제안 4종 반영)

1. **Domain 아키텍처 계약 테스트 신설** (`Assets/tests/HappyShoot.Domain.Tests/Architecture/ArchitectureContractTests.cs`, 456줄):
   - **29종 `MonsterType` 완전성 & 이중 경로 골든 스냅샷 + 0-GC**: `GetDefinition(type)`(null-config)과 `FromConfig(type, new MonsterTuningConfigData())` 양쪽 경로의 29종 스탯(`Name`, `HP`, `Speed`, `Damage`, `Radius`, `Exp`, `Gold`, `IsRanged`, `PreferredDistance`, `AttackInterval`, `DefaultTargetType`) 골든 스냅샷 검증 + `BomberGoblin` 자폭(`BaseDamage == 0`) 계약 + 워밍업 후 반복 조회 0-GC(`0L` bytes) 단언.
   - **4종 `GameAct` & 3종 `CharacterClassType` 완전성**: `BiomeThemeCatalog.GetProfile()`, `ResolveEndlessBiome(1..10)` 2웨이브 순환, `PlayerClassFactory.CreatePlayer()` 3직업 기본 스탯/시작 스킬(마법사 4종 포함) 검증.
   - **9개 모드 순환 전환 & 워터마크 계약**: `GameSessionEntity` 전 9개 모드 순환 시 `GameModeChangedEvent` 발행, `AllowStandardSpawning`/`AllowPartySwitching`/`AllowFieldObjects` 불변식, 골드·보석·클리어카운트 정산 워터마크, `ResetSession()` 복원, `GetFormattedTime()` 0-GC 검증.
   - **`skill_configs.json` 구조 & 핵심 밸런스 무결성**: 순수 C# BCL 기반 중괄호/대괄호 균형·필수 19개 최상위 섹션·Phase 10/12 핵심 밸런스(`BaseRequiredExp: 5`, `VacuumDropChanceDenominator: 900`, `MaxMonsterCapLimit: 1200`, `Dash.MaxCharges: 2`, `Dash.Cooldown: 3.2`) 검증.
2. **View 아키텍처 가드 테스트 신설** (`Assets/tests/HappyShoot.View.Tests/Architecture/ViewArchitectureGuardTests.cs`, 305줄):
   - **29종 몬스터 비주얼 골든 스냅샷**: `MonsterVisualPresetHelper.ApplyMonsterSpriteAndShadow()` 전 29종 non-null `Sprite`/`Texture2D`, 양수 PPU, 피벗 범위, `baseScale`/`shadowPos`/`shadowScale` 골든 스냅샷 및 `IsOriginalArtFacingRight` 7종 스냅샷 검증.
   - **4종 바이옴 & 사이드스크롤 랜드마크 GPU 전용 무결성**: `BiomeArtLoader` 전 4종 `GameAct` 타일/프롭/랜드마크 non-null & `isReadable == false` 검증.
   - **`HeroCharacterRigView` 불변 자식 계층 계약**: 3직업 초기화 및 클래스 순환 전환 시 `BodyVisual`, `BlobShadow`, `WeaponPivot`, `WeaponPivot/WeaponVisual` 무손실·무중복 및 `GetCompositeGhostSprite()` 검증.
   - **View 싱글톤 상한 래칫**: 리플렉션으로 `HappyShoot.View` `public static ... Instance` 집계 → `<= 23` 상한 강제 (Stage 3 `<= 12`, Stage 5 `<= 8`).
   - **Unity `JsonUtility` 실제 역직렬화 계약**: `Resources.Load<TextAsset>("Config/skill_configs")` → `JsonUtility.FromJson<SkillConfigData>()` 실전 역직렬화 검증.
3. **CI 5대 가드레일 확장 & Unity 6 View 테스트 러너 신설**:
   - `scripts/ci_run_domain_tests.ps1` & `scripts/ci_run_domain_tests.sh` 동기화: (4) 1줄 빈 `.cs` 스텁 감지(기존 2종 Stage 0 `[WARN]` / 신규 즉시 `[FAIL]`, `-StrictHygiene`/`STRICT_HYGIENE=1` 시 전체 `[FAIL]`), (5) `Assets/Config/skill_configs.json` 중복 설정 감지(Stage 0 `[WARN]` / `-StrictHygiene` 시 `[FAIL]`).
   - `scripts/ci_run_view_tests.ps1` 신설: Unity 6000.7.1f1 Batchmode EditMode 전체 테스트 실행 + NUnit XML 어셈블리별 요약/실패 파싱 + 에디터 잠금(`Temp/UnityLockfile`) 자동 감지 시 4-어셈블리 오프라인 통합 컴파일 검증 폴백(`-RequireUnityRunner` 엄격 스위치 지원).
4. **문서 & `APP_MAP.md` 동기화**:
   - `docs/TEST_RESULTS_PHASE13_STAGE0.txt` 기록, `APP_MAP.md` 및 `docs/app_map/TESTS_AND_TOOLS_MAP.md` 현행화.
