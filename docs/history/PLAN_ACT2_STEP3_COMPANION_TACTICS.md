# 🛡️ [Act 2 Step 3] 동료 전술 지휘 시스템 (Companion Tactics System) 구현 계획서

아케인 코어 요새 수호전(Act 2)에서 플레이어 마법사뿐만 아니라 **원정대 동료(워리어 & 레인저)**에게 실시간 전술 명령을 내려 전장을 전략적으로 장악할 수 있는 **동료 전술 지휘 시스템**을 구축합니다.

---

## 📌 1. 개요 및 설계 목표

1. **듀얼 전술 모드 (Dual Tactics Mode)**:
   - **⚔️ 돌격/호위 모드 (`Assault`)**:
     - 기본 모드. 동료들이 마법사를 따라다니며 플레이어 주변의 몬스터를 자유롭게 요격하고 돌격합니다.
   - **🛡️ 코어 수호 모드 (`DefendCore`)**:
     - 동료들이 아케인 코어를 거점으로 삼아 반경 2.5~3.5m 방어 진지를 형성합니다.
     - **워리어**: 코어 전방에서 보초를 서며 몰려오는 공성 몬스터(골렘, 방패병 등)를 앞장서서 가로막고 넉백/참격.
     - **레인저**: 코어 후방 외곽에서 코어로 쇄도하는 자폭 고블린 및 장거리 박격포병을 최우선 스나이핑.
     - *만약 아케인 코어가 파괴되거나 존재하지 않는 환경(Act 1 등)에서는 자동으로 플레이어 호위(`Assault`)로 안전하게 폴백(Fallback).*

2. **원터치 전술 전환 UI & 입력**:
   - **키보드 단축키**: `T` 키 (Tactics) 누를 시 즉시 모드 토글.
   - **모바일/PC HUD 버튼 (`CompanionTacticsButtonView`)**:
     - HUD 우측(또는 조이스틱 상단 편의 위치)에 직관적인 원터치 토글 버튼 배치.
     - 현재 모드에 따라 아이콘, 텍스트, 네온 글로우 테마(돌격: 오렌지/레드, 수호: 사이언/골드)가 실시간 전환.
   - **음성/말풍선 시각 피드백 (`CompanionSpeechBubbleView`)**:
     - 전술 전환 시 동료 머리 위에 1.5초간 역동적인 말풍선 대사 출력!
     - 워리어: *"코어는 내가 지킨다!"* / *"적들을 쓸어버리겠다!"*
     - 레인저: *"코어 접근자부터 저격하겠어."* / *"자유 사격 개시!"*
     - 전술 나팔 신호음 SFX 절차적 재생.

---

## 🏛️ 2. 변경 및 신규 파일 구조

모든 파일은 **700줄 이하 엄격 준수** 원칙에 따라 역할을 명확히 분리하여 신규 모듈로 생성합니다.

```text
Assets/src/HappyShoot.Domain/
  ├── Entities/
  │    ├── CompanionEntity.cs         [MODIFY] TacticsMode 프로퍼티 및 전술 전환 로직
  │    └── CompanionTacticsMode.cs     [NEW] 전술 모드 Enum 정의 (Assault, DefendCore)
  └── Events/
       └── CompanionTacticsEvents.cs   [NEW] CompanionTacticsChangedEvent 이벤트

Assets/src/HappyShoot.View/
  ├── Companion/
  │    ├── CompanionView.cs           [MODIFY] 수호 모드 코어 앵커 이동 & 고위험 공성몹 우선 타겟팅
  │    └── CompanionSpeechBubbleView.cs [NEW] 전술 변경 시 머리 위 팝업 말풍선 UI 컴포넌트
  └── UI/
       ├── CompanionTacticsButtonView.cs [NEW] HUD 원터치 전술 전환 버튼 (0-GC 아이콘 & 펄스 애니메이션)
       └── InGameHudView.cs            [MODIFY] 전술 버튼 바인딩 및 코어 유무에 따른 노출 처리

Assets/tests/HappyShoot.Domain.Tests/
  └── Entities/
       └── CompanionTacticsTests.cs    [NEW] 전술 전환, 이벤트 발행, 코어 방어 타겟팅 단위 테스트
```

---

## 📝 3. 세부 구현 계획

### [Component 1] Domain Layer: 전술 모드 및 이벤트
#### [NEW] [`CompanionTacticsMode.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/CompanionTacticsMode.cs)
```csharp
namespace HappyShoot.Domain.Entities
{
    public enum CompanionTacticsMode
    {
        Assault = 0,    // 플레이어 호위 및 적극 돌격
        DefendCore = 1  // 아케인 코어 거점 방어 및 공성몹 요격
    }
}
```

#### [NEW] [`CompanionTacticsEvents.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/CompanionTacticsEvents.cs)
```csharp
namespace HappyShoot.Domain.Events
{
    public readonly struct CompanionTacticsChangedEvent
    {
        public readonly CompanionTacticsMode NewMode;
        public CompanionTacticsChangedEvent(CompanionTacticsMode newMode) => NewMode = newMode;
    }
}
```

#### [MODIFY] [`CompanionEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/CompanionEntity.cs)
- `public CompanionTacticsMode TacticsMode { get; private set; } = CompanionTacticsMode.Assault;`
- `public void SetTacticsMode(CompanionTacticsMode mode)` 구현 및 모드 변경 시 상태 업데이트.

---

### [Component 2] View Layer: 동료 AI 지휘 & 비주얼 피드백
#### [MODIFY] [`CompanionView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Companion/CompanionView.cs)
- **앵커 포지션 전환**:
  - `Assault`: `playerPos + formationOffset` 기준 이동.
  - `DefendCore`: 아케인 코어가 유효할 경우 `corePos + defenseOffset` 기준 이동.
    - 워리어 방어 위치: 코어 전방/우측(x + 1.8m, y - 0.5m)에서 대기하며 코어 접근 몬스터 차단.
    - 레인저 방어 위치: 코어 후방/좌측(x - 2.0m, y + 1.2m)에서 대기하며 장거리 사격.
- **타겟팅 우선순위 (`FindClosestMonster`) 강화**:
  - `DefendCore` 모드일 때:
    - 코어 중심 반경 7m 이내의 적 탐색.
    - **공성 특화 적 가중치 부여**: 자폭 고블린(`BomberGoblin`), 공성 골렘(`BatteringRamGolem`)은 가상 거리 -3m 가중치를 주어 최우선 타겟으로 락온!
- **말풍선 트리거**:
  - 전술 변경 이벤트 수신 시 `_speechBubble.ShowText(message)` 호출.

#### [NEW] [`CompanionSpeechBubbleView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Companion/CompanionSpeechBubbleView.cs)
- 동료 머리 위에 0.15초 팝업 펀치 스케일로 나타나 1.5초간 유지된 후 페이드아웃되는 가벼운 월드 캔버스 말풍선.
- 성능 최적화: 가비지 컬렉션(GC) 방지 및 오브젝트 풀링 불필요한 단일 인스턴스 재사용.

---

### [Component 3] UI Layer: 원터치 전술 전환 버튼
#### [NEW] [`CompanionTacticsButtonView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/CompanionTacticsButtonView.cs)
- UGUI 기반 원형/스타일리시 버튼 (절차적 방패/칼 아이콘 생성).
- `T` 단축키 입력 감지(PC) 및 모바일 터치 클릭 처리.
- 클릭 시 경쾌한 펀치 애니메이션 (Scale 1.0 -> 0.85 -> 1.0) 및 상태 전환.
- 코어 존재 여부에 따라 자동 표시/숨김 처리.

#### [MODIFY] [`InGameHudView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/InGameHudView.cs)
- `CompanionTacticsButtonView` 인스턴스 바인딩 및 라이프사이클 관리.

---

## 🧪 4. 검증 계획 (Verification Plan)

### Automated Tests (독립 C# 단위 테스트)
1. **`CompanionTactics_ToggleMode_SwitchesBetweenAssaultAndDefendCore`**:
   - `SetTacticsMode` 호출 시 모드가 정상 전환되는지 검증.
2. **`CompanionTactics_DefendCore_PrioritizesMonstersNearCore`**:
   - 코어 근처에 있는 적과 플레이어 근처에 있는 적이 있을 때, `DefendCore` 모드에서 코어 근처 적을 우선 타겟팅하는지 검증.
3. **`CompanionTactics_DefendCore_PrioritizesSiegeMonsters`**:
   - 동일 거리에 일반 슬라임과 폭탄 고블린이 있을 때, 폭탄 고블린을 최우선으로 타겟팅하는지 검증.
4. **`CompanionTactics_FallbacksToAssault_WhenCoreIsNull`**:
   - 코어가 없을 때 안전하게 플레이어 호위 로직으로 폴백하는지 검증.

실행 스크립트:
- `scratch/DirectAct2TestRunner.cs`에 Step 3 테스트 케이스 추가 후 `bash scratch/build_and_run_direct_tests.sh` 실행하여 **100% ALL PASS** 검증.

### Manual Verification
- Unity 플레이 모드에서 개발자 콘솔(`DevSkillSelectorUiView`)을 열어 아케인 코어 소환.
- `T` 키 또는 화면의 전술 버튼 클릭 시:
  - 동료 머리 위에 말풍선 텍스트 팝업 확인.
  - 동료들이 플레이어 추적을 멈추고 코어로 이동하여 방어진을 형성하는지 확인.
  - 소환된 공성 골렘과 자폭 고블린을 동료들이 최우선 격추하는지 확인.
