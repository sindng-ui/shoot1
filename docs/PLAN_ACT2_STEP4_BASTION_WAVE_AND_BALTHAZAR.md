# ⚔️ [Act 2 Step 4] 요새 수호 웨이브 매니저 & 보스 발타자르 2단 페이즈 구현 계획서

아케인 코어(마법 수정)를 파괴하려는 공성 군단의 웨이브 타임라인과, 거대 공성 전차 및 쌍도끼 광폭화 본체로 무장한 **Act 2 최종 보스 [아이언 워로드 발타자르]**를 구현합니다.

---

## 📌 1. 개요 및 설계 목표

1. **Act 2 전용 요새 수호 웨이브 매니저 (`BastionDefenseController.cs`)**:
   - 중앙 `(0, 0)`에 아케인 코어 자동 활성화.
   - **3단계 공성 웨이브 타임라인**:
     - **Wave 1 (0:00 ~ 0:45)**: 자폭 고블린 + 임프/스켈레톤 기본 교란 공세.
     - **Wave 2 (0:45 ~ 1:30)**: 공성 파쇄 골렘 + 철갑 방패병 전열 돌파 공세.
     - **Wave 3 (1:30 ~ 2:30)**: 스켈레톤 박격포병 외곽 진지 포격 + 복합 물량전.
     - **Boss Phase (2:30 ~)**: 경보음과 함께 **Act 2 보스 [드레드 저거너트]** 출격!
   - 코어 체력 모니터링: 30% 이하 위급 시 비네트 사이렌 점멸 경고 (`ArcaneCoreWarningVignetteView.cs`), 코어 파괴 시 요새 함락 게임오버 연계.

2. **Act 2 최종 보스: 아이언 워로드 발타자르 (Iron Warlord Balthazar)**:
   - **페이즈 1: 드레드 저거너트 (Dread Juggernaut - 거대 공성 전차)**:
     - `MonsterType.BossDreadJuggernaut` (HP 65,000 / 속도 1.4 / 방어 20)
     - **패턴 1 (180° 화염 방사)**: 전방 부채꼴로 지속 화염을 뿜어 플레이어 접근 차단 및 진형 붕괴.
     - **패턴 2 (아케인 시즈 레이저)**: 2.5초간 붉은 조준선으로 코어를 조준 후 치명적인 레이저 관통포 발사! (플레이어가 몸으로 경로를 막아 코어 피해 흡수/분산 가능).
   - **페이즈 2: 워로드 광폭화 본체전 (Berserk Onslaught - 발타자르 탈출)**:
     - `MonsterType.BossBerserkBalthazar` (HP 40,000 / 속도 3.8 / 방어 10)
     - 전차가 파괴되면 폭발 연출과 함께 분노한 발타자르가 쌍도끼를 들고 탈출!
     - **패턴 1 (도약 지진파)**: 높이 뛰어올라 플레이어나 코어로 착지하며 360도 충격파 발생.
     - **패턴 2 (광란의 휠윈드)**: 쌍도끼를 휘두르며 붉은 참격 궤적과 함께 초고속 광폭화 돌진.
     - 보스 처치 시 대형 보물상자 드랍 및 Act 2 클리어 연출.

3. **개발자 콘솔 즉시 테스트 지원**:
   - `DevCheatButtonHelper`에 [Act 2 요새전 시작], [보스 1페이즈(전차) 소환], [보스 2페이즈(발타자르) 소환] 버튼 추가로 즉시 플레이 테스트 가능.

---

## 🏛️ 2. 변경 및 신규 파일 구조

모든 파일은 **700줄 이하 엄격 준수**에 맞춰 컴포넌트별로 모듈화하여 작성합니다.

```text
Assets/src/HappyShoot.Domain/
  └── Entities/
       ├── MonsterType.cs              [MODIFY] BossDreadJuggernaut=18, BossBerserkBalthazar=19 추가 및 정의
       └── MonsterTuningConfig.cs      [MODIFY] 발타자르 1/2페이즈 스탯 튜닝 데이터 추가

Assets/src/HappyShoot.View/
  ├── Bastion/
  │    ├── BastionDefenseController.cs [NEW] Act 2 전용 웨이브 타임라인 & 코어 생명주기 총괄
  │    └── ArcaneCoreWarningVignetteView.cs [NEW] 코어 체력 30% 이하 위급 사이렌 펄스 비네트
  ├── Monsters/
  │    └── BalthazarBossPatternController.cs [NEW] 발타자르 1페이즈(전차 빔/화염) & 2페이즈(도약/휠윈드) AI 패턴
  ├── Utils/
  │    └── BalthazarSpriteHelper.cs    [NEW] 거대 공성 전차 & 쌍도끼 워로드 본체 0-GC 절차적 픽셀아트 생성기
  ├── UI/
  │    └── DevCheatButtonHelper.cs     [MODIFY] Act 2 시작 및 발타자르 1/2페이즈 즉시 소환 버튼 추가
  └── Bootstrap/
       └── GameBootstrap.cs            [MODIFY] BastionDefenseController 및 비네트 뷰 인스턴스화

Assets/tests/HappyShoot.Domain.Tests/
  └── Entities/
       └── BalthazarBossTests.cs       [NEW] 발타자르 1/2페이즈 스탯, 타겟팅, 페이즈 전이 단위 테스트
```

---

## 📝 3. 세부 구현 내용

### [Component 1] Domain Layer: 신규 보스 타입 & 스탯 정의
- **[`MonsterType.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterType.cs)**:
  - `MonsterType.BossDreadJuggernaut = 18` (코어 우선 타겟팅)
  - `MonsterType.BossBerserkBalthazar = 19` (하이브리드 타겟팅)
  - `MonsterDefinition` 프리셋 등록.
- **[`MonsterTuningConfig.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterTuningConfig.cs)**:
  - `BossDreadJuggernaut`: HP 65,000, Speed 1.4, Damage 55, Armor 20.
  - `BossBerserkBalthazar`: HP 40,000, Speed 3.8, Damage 70, Armor 10.

---

### [Component 2] View Layer: 발타자르 AI 패턴 & 비주얼
- **[`BalthazarSpriteHelper.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/BalthazarSpriteHelper.cs)**:
  - 거대 공성 전차(28x28): 궤도 캐터필러, 중장갑 전면 장갑판, 전갈 꼬리형 레이저 빔포탑.
  - 워로드 발타자르(24x24): 붉은 뿔 투구, 검은 판금 갑옷, 양손 쌍날 전투도끼.
- **[`BalthazarBossPatternController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/BalthazarBossPatternController.cs)**:
  - **전차 모드 (Phase 1)**:
    - 5초 주기 화염 방사 (전방 180도 부채꼴 지속 화염탄).
    - 8초 주기 아케인 시즈 레이저 차징 (2.5초간 붉은 경고선 $\rightarrow$ 1.5초간 관통 레이저 발사).
  - **광폭화 본체 모드 (Phase 2)**:
    - 4초 주기 도약 지진파: 공중 체공(0.8초) $\rightarrow$ 착지 충격파 링(반경 5m 넉백).
    - 6초 주기 광란의 휠윈드: 붉은 참격 스핀과 함께 플레이어/코어를 향해 초고속 돌진.

---

### [Component 3] View Layer: 요새 수호 컨트롤러 & 위급 비네트
- **[`BastionDefenseController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/BastionDefenseController.cs)**:
  - Act 2 웨이브 시퀀스 총괄: 스폰 믹스(자폭병, 골렘, 방패병, 박격포병) 실시간 조율.
  - 보스 1페이즈 출현 $\rightarrow$ 파괴 시 즉시 2페이즈 본체 탈출 연출.
  - 2페이즈 처치 시 `StageVictoryUiView` 트리거 (Act 2 승리).
- **[`ArcaneCoreWarningVignetteView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreWarningVignetteView.cs)**:
  - 코어 HP 비율 실시간 감지: 30% 이하 시 0-GC 붉은색 맥동 사이렌 경고 연출.

---

## 🧪 4. 검증 계획 (Verification Plan)

### Automated Tests (독립 C# 단위 테스트)
1. **`Balthazar_Phase1_Tank_HasCorrectStatsAndCoreTargetType`**: 전차의 스탯 및 코어 타겟팅 모드 검증.
2. **`Balthazar_Phase2_Berserk_HasFastSpeedAndHybridTargetType`**: 본체의 고속 이동 스탯 및 하이브리드 타겟팅 검증.
3. **`Balthazar_Transition_SpawnsBerserkUponTankDestruction`**: 전차 체력 0 도달 시 본체 생성 트리거 검증.
4. **`ArcaneCore_VignetteThreshold_TriggersAt30Percent`**: 코어 30% 이하 위급 경고 트리거 수치 검증.

실행 스크립트:
- `scratch/DirectAct2TestRunner.cs`에 Step 4 테스트 추가 후 `bash scratch/build_and_run_direct_tests.sh` 실행하여 **100% ALL PASS** 확인.

### Manual Verification
- Unity 플레이 모드에서 개발자 콘솔(`DevSkillSelectorUiView`)을 열어:
  - `[Act 2 요새 수호 시작]` 클릭 시 맵 중앙에 아케인 코어가 활성화되고 공성 웨이브가 시작되는지 확인.
  - `[보스: 전차 소환]` 클릭 시 웅장한 전차가 나타나 코어를 조준하고 화염을 뿜는지 확인.
  - 전차 격파 시 발타자르 본체가 탈출하여 도약 및 쌍도끼 휠윈드로 광폭화 전투를 펼치는지 확인.
