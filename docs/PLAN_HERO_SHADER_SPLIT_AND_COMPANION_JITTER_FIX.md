# 🛠️ 마법사 몸 2단 분리 & 전사 동료 분신술 버그 수정 계획서 (`2026-12-29`)

> **대상 증상**
> 1. 아래로 이동 중 마법사 캐릭터의 상체(`BodyVisual`+`HeadVisual`)가 눈(`EyeExpressionOverlay`)·망토(`CapeVisual`)·지팡이(`WeaponVisual`)·손발과 위·아래로 두 동강 분리되어 보임.
> 2. 전사 동료(`Companion_Warrior`)가 원점에서 멀리 떨어진 위치에서 정지/이동/방향전환할 때마다 분신술처럼 여러 미터를 번쩍번쩍 순간이동함.

---

## 1. 근본 원인 분석

### ① `HeroChibiUnlit.shader` 동적 배칭(Dynamic Batching)으로 인한 월드 좌표 전단 폭발
- `Assets/Resources/Shaders/HeroChibiUnlit.shader` `SubShader Tags`에 `"DisableBatching"="True"`가 누락되어 있었음.
- `HeroChibiShaderController.ApplyBlockToAll()`에서 `BodyVisual`과 `HeadVisual`에 동일한 `MaterialPropertyBlock` 값(`rimIntensity * 1.0`, `shear`), 같은 머티리얼(`Shared_HeroChibiUnlit`), 같은 아틀라스(`Atlas_Characters`)가 할당되어 Unity 6 URP 2D 스프라이트 동적 배처가 두 렌더러를 하나의 배칭 드로우콜로 합침.
- 동적 배칭 과정에서 Unity가 `input.positionOS`를 CPU에서 **월드 좌표(`worldPos`)**로 사전 변환(`unity_ObjectToWorld = Identity`)하여 넘겼고, 셰이더의 `posOS.x += posOS.y * _ShearXY.x; posOS.y += posOS.x * _ShearXY.y;`가 로컬 피벗(`±0.5m`)이 아닌 **월드 원점 `(0, 0)` 기준 좌표**에 전단 계수를 곱해버림.
- 결과:
  - 원점에서 먼 `worldX = -35` 위치에서 아래로 이동(`_ShearXY.y = -0.04`)하면 `BodyVisual`+`HeadVisual`만 `+1.40m` 위로 이탈하여 대시 충전 도트(`y = +1.45m`) 위치에 겹치고, 미배칭 `CapeVisual`·`shear=0` 무기/손/발·`Sprites/Default` 눈 오버레이는 실제 위치에 남아 2단 분리 발생.
  - 전사 동료도 정지(`_ShearXY = 0`) ↔ 이동(`_ShearXY = ±0.08, ±0.04`)이 바뀔 때마다 `BodyVisual`+`HeadVisual`이 `worldPos * shear`(2~10m+)만큼 매 프레임 순간이동·복귀를 반복하며 분신술 현상 유발.

### ② `CompanionView.cs` 근접 추격 경계 채터링, 플립 떨림 & 겹침
- 전사 추격 조건 `dist > 1.5f`에 히스테리시스가 없어 경계에서 30~60Hz 이동/정지 채터링 발생(셰이더 버그를 증폭하고 착지 스쿼시·발먼지 연타 유발).
- `18m` 긴급 워프 시 `Entity.Position` 즉시 동기화 및 리깅 갱신 누락.
- 수직 이동 중 `deltaMove.x` 미세 노이즈로 좌우 플립 떨림 발생 및 동료/리더 간 대열 겹침·급정지 부자연스러움 존재.

---

## 2. 수정 및 확장 구현 사항

1. **`Assets/Resources/Shaders/HeroChibiUnlit.shader` (3중 안전망)**
   - `SubShader Tags`에 `"DisableBatching"="True"` 추가(영웅·동료 최대 3기 전용, 몬스터/VFX/투사체 배칭 무영향, Zero-Blur 유지).
   - `_ShearPivotWS` 프로퍼티/CBUFFER 추가 및 `vert()`에서 `TransformObjectToWorld(posOS)` 후 `shearArm = clamp((_ShearPivotWS.z > 0.5) ? (posWS.xy - _ShearPivotWS.xy) : posOS.xy, -1.5, 1.5)` 기준 전단 적용 → `TransformWorldToHClip(posWS)`.
2. **`Assets/src/HappyShoot.View/CharacterMotion/HeroChibiShaderController.cs`**
   - `ShearPivotWsId` 도입, `bodySr.transform.position`을 통합 월드 피벗(`z = 1`)으로 계산하여 `BodyVisual`/`HeadVisual`/`CapeVisual`에 동일 전달(목/어깨 이음새 없는 강체 전단).
   - `dt <= 0` 가드 + `_lastShear` 부드러운 `Lerp` 스무딩 + 전단 활성 이동 시 피벗 dirty-check(정지 상태 0-MPB 쓰기 유지, 0-GC `_sharedBlock` 재사용).
3. **`Assets/src/HappyShoot.View/Companion/CompanionLocomotionHelper.cs` (신규 · 206줄 · 0-GC)**
   - 전사 근접 추격 히스테리시스(`MeleeChaseStartDist = 1.65f` / `MeleeChaseStopDist = 1.25f`).
   - 리더·동료 최대 3인 대상 O(1) 0-GC 대열 분리 반발(`LeaderSeparationRadius = 0.85f`, `CompanionSeparationRadius = 1.05f`, 완전 중첩 시 클래스별 결정론적 분리 벡터).
   - 부드러운 속도 가감속 램핑(`AccelRate = 22`, `DecelRate = 26`, 근접 감속 `ArrivalSlowRadius = 0.25f`, 비-오버슈트 클램프).
   - 수직 이동 좌우 플립 X축 데드존(`FacingDeadzoneX = 0.02f`).
4. **`Assets/src/HappyShoot.View/Companion/CompanionView.cs` (490줄) & `CompanionManagerView.cs` (347줄)**
   - `CompanionLocomotionHelper` 연동, `18m` 워프 시 `Entity.Position` 즉시 동기화 + `ResetLocomotionState()` + `_rigView.UpdateTopDown` 갱신.
   - `CompanionManagerView` 생성 시 `SetCompanionManager(this)` 주입 및 `SnapCompanionToLeader` 시 `ResetLocomotionState()` 호출.
5. **`Assets/tests/HappyShoot.View.Tests/HeroRigVisualIntegrityTests.cs` (신규 · 241줄 · 4종 테스트)**
   - 셰이더 `DisableBatching`/`_ShearPivotWS`/`TransformObjectToWorld`/`clamp(shearArm` 및 URP 컴파일 검증.
   - 원거리 좌표 `(-35, -20)` → `(120, -85)` 일정 속도 이동 시 `Body`/`Head`/`Cape` MPB 피벗 동기화 및 `Weapon`/`Foot`/`Hand` 0-전단, OFF 시 클리어 검증.
   - `CompanionLocomotionHelper` 히스테리시스·부드러운 가감속/비-오버슈트·플립 데드존·O(1) 분리 검증.
   - `CompanionView` 18m 초과 워프 시 `Entity.Position` 동기화 및 속도/추격 상태 리셋 검증.

---

## 3. 검증 계획
- `scripts/ci_run_domain_tests.ps1` (정적 CI 8대 가드레일 + Domain 456 테스트)
- `scripts/ci_run_view_tests.ps1` (Unity 6 Batchmode EditMode 또는 오프라인 4-어셈블리 통합 컴파일 검증)
- 결과서: `docs/TEST_RESULTS_HERO_SHADER_SPLIT_AND_COMPANION_JITTER_FIX.txt`
