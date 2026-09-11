# 🧲 [구현 계획서] 화면 내 경험치/보석 진공 흡수 '자석 오브' 시스템 및 샌드박스 확률 조절

형님, 몬스터 처치 시 일정 확률(1/200)로 눈부시게 빛나는 진공 자석 오브가 떨어지고, 이를 획득하면 **화면에 보이는 모든 경험치 구슬과 보석이 짜릿하고 청량하게 마법사에게 일제히 빨려 들어오는** 신규 기믹의 상세 구현 계획입니다.

---

## 🎯 목표 및 요구사항 분석

1. **드롭 확률 및 조건**:
   - 몬스터 처치 시 **1/200 (0.5%)** 확률로 드롭.
   - 샌드박스(SkillTuningUiView)에서 드롭 확률 분모($N$, 즉 $1/N$)를 실시간 슬라이더(1 ~ 500)로 조절 가능.
   - 샌드박스에 **[✨ 자석 오브 즉시 스폰]** 버튼을 배치하여 언제든 즉시 테스트 가능.

2. **비주얼 & 월드 드롭**:
   - 지면에 떨어져 영롱하게 부유(Bobbing)하며 회전하는 눈부신 비전 자석 크리스탈 오브 (`VacuumOrbView`).
   - 바닥에 은은한 2.5D 그림자와 밝게 점멸하는 광채 오라 링(Aura Glow) 표현.
   - 플레이어가 다가가 접촉(반경 0.8m)하면 즉시 발동.

3. **화면 한정(Camera Viewport) 판정**:
   - 맵 전체가 아닌 **현재 플레이어 화면에 보이는 것(In-Camera Viewport)**만 정밀 판정하여 흡수.
   - 카메라 뷰포트 Bounds($[-0.05, 1.05]$ 마진 적용) 내의 활성 `ExpGemEntity`와 `GemStoneEntity`만 타겟팅.

4. **기분 좋고 찰진 흡수 주스 (Juice & Feedback)**:
   - **발동 임팩트**: 시원한 비전 폭발 사운드 + 화면 전체 0.15초 비전 틴트 화이트 플래시 + 카메라 햅틱 셰이크 (0.2초).
   - **빨려 들어오는 궤적 & 가속**: 화면 내 대상 구슬들이 0.1초 동안 살짝 퐁(Pop) 튀어오른 후 플레이어를 향해 맹렬한 초고속 가속도($Speed = 14 \rightarrow 32$, $Acc = 40$)로 호를 그리며 쇄도, 차르르르륵-! 연속 흡수 쾌감.

---

## 🏗️ 아키텍처 및 변경 대상 파일

클린 아키텍처 원칙과 **700줄(500줄 지향) 제한**을 엄격히 준수하기 위해 역할을 명확히 분리하여 모듈화합니다.

### 1. Pure C# Domain Layer
- **[NEW] `Assets/src/HappyShoot.Domain/Gems/VacuumOrbEntity.cs`** (~60줄)
  - 진공 자석 오브의 데이터 엔티티 (`Id`, `Position`, `Radius = 0.6f`, `IsActive`)
  - 풀링 지원 (`IPoolable`)
- **[MODIFY] `Assets/src/HappyShoot.Domain/Gems/GemManager.cs`** (현재 187줄 $\rightarrow$ 약 245줄)
  - `VacuumDropChanceDenominator` 프로퍼티 (기본값 200, 샌드박스 연동)
  - `ActiveVacuumOrbs` 리스트 및 오브젝트 풀 관리
  - `OnMonsterDied`에서 `_random.Next(0, VacuumDropChanceDenominator) == 0` 시 자석 오브 스폰
  - `TriggerScreenVacuum(Func<Vector2D, bool> isInsideScreenPredicate)`: 화면 내 구슬/보석 전역 자석 가속화 메서드
  - `SpawnVacuumOrb(Vector2D position)` 수동 스폰 메서드 (샌드박스 테스트용)

### 2. Unity Presentation Layer
- **[NEW] `Assets/src/HappyShoot.View/Gems/VacuumOrbView.cs`** (~140줄)
  - 바닥에 부유하며 밝게 빛나는 자석 크리스탈 오브 비주얼
  - 2.5D 접지 그림자 + 펄스 오라 링
  - 플레이어 접촉 감지 및 수집 시 이펙트 트리거
- **[MODIFY] `Assets/src/HappyShoot.View/Gems/ExpGemView.cs` (`GemManagerView`)** (현재 161줄 $\rightarrow$ 약 220줄)
  - 도메인 `VacuumOrbEntity`와 `VacuumOrbView` 뷰 풀링 동기화
  - `TriggerScreenVacuumEffect()`: `Camera.main` 뷰포트 판정 함수를 도메인에 전달
  - 화면 틴트 플래시, 청량한 사운드, 카메라 셰이크 트리거
- **[NEW] `Assets/src/HappyShoot.View/UI/SkillTuningMagnetConfigurator.cs`** (~80줄)
  - 샌드박스 패널에 "자석 오브 드롭 확률 (1/N)" 슬라이더 (1 ~ 500, 기본 200) 구축
  - "[✨ 자석 오브 즉시 스폰]" 원클릭 테스트 버튼 구축
