# 🚂 [Act 2 Step 5] 피날레 차원 마차 레일슈터 탈출전 및 Act 2 통합 폴리싱 계획서

---

## 📌 1. 개요 및 배경 (Overview & Context)

보스 발타자르(공성 전차 & 광폭화 워로드 본체)를 격파한 직후, 요새가 붕괴하기 시작하며 원정대는 준비된 **[차원 마차(Dimensional Carriage)]**에 긴급 탑승하여 무너지는 전장을 뚫고 초고속 탈출을 감행합니다.
본 단계는 **Act 2 요새 수호전의 대서사를 화려하게 완결 짓는 클라이맥스 피날레**이자, 정적인 디펜스에서 동적인 초고속 횡스크롤 레일슈터로 전환되는 혁신적인 전투 경험을 제공합니다.

---

## 🎯 2. 주요 목표 (Core Objectives)

1. **차원 마차 도메인 엔티티 (`DimensionalCarriageEntity`)**:
   - 마차 자체의 내구도(Carriage Max HP: 3,000, 방어력: 10).
   - 탈출 진행도(`EscapeProgress`: 0.0 ~ 1.0, 45초 완주 거리).
   - 3인 원정대(마법사, 워리어, 레인저)의 마차 위 상대적 탑승 위치 앵커링 시스템.
2. **차원 마차 프레젠테이션 & 비주얼 (`DimensionalCarriageView` & `CarriageSpriteHelper`)**:
   - 0-GC 절차적 픽셀아트 마차(크리스탈 아케인 섀시, 회전하는 마법 기계 바퀴, 강화 방벽).
   - 마차 머리 위 체력바 및 인게임 상단 탈출 진행도 UI (`CarriageEscapeProgressBarView`).
   - 초고속 질주감을 부여하는 0-GC 속도선(Speed Lines) 및 바닥 휠 파티클.
3. **초고속 레일슈터 탈출 제어기 (`RailShooterEscapeController`)**:
   - 배경/바닥의 초고속 역방향 패럴랙스 흐름 연출.
   - 마차는 화면 좌측 중앙에 위치하며, 마법사와 동료들은 마차 위에서 360° 전방위 공격.
   - 상공 및 후방에서 쏟아지는 추격 몬스터 군단(신규 공중 괴수 `PursuitGargoyle` + 박쥐 + 망령 등).
4. **Act 2 전체 루프 통합 및 트랜지션**:
   - `BastionDefenseController`에서 발타자르 처치 ➔ 마차 탑승 연출 ➔ 45초 탈출전 개시.
   - 마차 파괴 시 게임 오버 ➔ 탈출 완주 시 `StageVictoryUiView` 트리거 (Act 2 클리어 및 Act 3 심연 티저).
   - 개발자 콘솔(`DevCheatButtonHelper`)에 마차 탈출전 즉시 시작 버튼 추가.

---

## 🛠️ 3. 상세 구현 계획 (Implementation Details)

### 1) Domain Layer (`Assets/src/HappyShoot.Domain/`)
- **[NEW] `Assets/src/HappyShoot.Domain/Entities/DimensionalCarriageEntity.cs`** (~120줄)
  - 프로퍼티: `MaxHealth`, `CurrentHealth`, `Armor`, `Progress` (0.0~1.0), `TargetDuration` (45s), `IsDestroyed`, `IsEscaped`.
  - 메서드: `TakeDamage(damage)`, `Repair(amount)`, `Update(deltaTime)`.
  - 이벤트: `CarriageDamagedEvent`, `CarriageDestroyedEvent`, `CarriageEscapedEvent`.
- **[NEW] `Assets/src/HappyShoot.Domain/Events/CarriageEvents.cs`** (~40줄)
  - `CarriageDamagedEvent(currentHp, maxHp, damage)`
  - `CarriageDestroyedEvent()`
  - `CarriageProgressUpdatedEvent(progress, remainingTime)`
  - `CarriageEscapedEvent()`
- **[MODIFY] `Assets/src/HappyShoot.Domain/Entities/MonsterType.cs`**
  - `PursuitGargoyle = 20`: HP 450, MoveSpeed 5.2 (초고속 공중 활강), Damage 25, TargetMode: `HybridClosest`.

### 2) Presentation View Layer (`Assets/src/HappyShoot.View/`)
- **[NEW] `Assets/src/HappyShoot.View/Bastion/DimensionalCarriageView.cs`** (~220줄)
  - 마차 본체 렌더러, 회전 바퀴 2개, 탑승 플랫폼 콜라이더/앵커 포인트.
  - 마법사 중앙, 워리어 후방 경계, 레인저 전방 저격 진형 고정 및 연동.
  - 피격 시 마차 프레임 붉은 점멸, 속도선 이펙트 바인딩.
- **[NEW] `Assets/src/HappyShoot.View/Bastion/DimensionalCarriageSpriteHelper.cs`** (~180줄)
  - 32x24 픽셀 마차 섀시, 12x12 마법 룬 바퀴 절차적 생성 및 0-GC 캐시.
- **[NEW] `Assets/src/HappyShoot.View/Bastion/CarriageEscapeProgressBarView.cs`** (~140줄)
  - 화면 상단 HUD 탈출 진행도 바 (0% ➔ 100%, 마차 미니 아이콘이 포탈 아이콘을 향해 이동).
  - 마차 체력 게이지 및 잔여 시간 표시.
- **[NEW] `Assets/src/HappyShoot.View/Bastion/RailShooterEscapeController.cs`** (~280줄)
  - 탈출전 타임라인 시퀀서 (0~15s 편대 급습 ➔ 15~30s 탄막 폭격 ➔ 30~45s 엘리트 가고일 결사 돌진).
  - 45s 도달 시 전방에 거대 차원 포탈 출현 연출 및 마차 도약 진입.
- **[MODIFY] `Assets/src/HappyShoot.View/Bastion/BastionDefenseController.cs`**
  - 보스 2페이즈 처치 시 탈출 모드로 부드럽게 핸드오프 연결.
- **[MODIFY] `Assets/src/HappyShoot.View/Bootstrap/GameBootstrap.cs`**
  - `RailShooterEscapeController` 초기화 및 의존성 주입.
- **[MODIFY] `Assets/src/HappyShoot.View/UI/DevCheatButtonHelper.cs`**
  - Row 14: `[Act2] 차원 마차 탈출전 시작` 디버그 버튼 추가.

---

## 🧪 4. 검증 계획 (Verification Plan)

### 1) 단위 테스트 (`Assets/tests/HappyShoot.Domain.Tests/Entities/DimensionalCarriageTests.cs`)
- `Carriage_Constructor_InitializesWithCorrectHpAndArmor`
- `Carriage_TakeDamage_AppliesArmorMitigationAndFiresEvent`
- `Carriage_Update_AdvancesProgressTowardsCompletion`
- `Carriage_Destroyed_WhenHpReachesZero`
- `Carriage_Escaped_WhenProgressReachesOne`
- `scratch/build_and_run_direct_tests.sh`를 통해 24개 테스트 100% ALL PASS 확인.

### 2) 전체 컴파일 검증 (`scratch/check_view_compile.sh`)
- Roslyn CSC로 `HappyShoot.View.dll` 전체 0 에러 빌드 확인.

### 3) 700줄 이하 엄격 모듈화 및 APP_MAP 동기화
- 모든 신규 파일 300줄 이하 모듈화.
- `APP_MAP.md` 및 서브 3대 맵 즉시 업데이트.
- `docs/TEST_RESULTS_ACT2_STEP5_WAGON.txt` 결과 저장.
