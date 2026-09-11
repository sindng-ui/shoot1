# 🧪 샌드박스 진행도 초기화 (Reset) 기능 구현 계획서

형님께서 요청하신 **전투 & 밸런스 샌드박스 UI 내 Reset 버튼** 기능입니다.
버튼 클릭 시 다른 설정(샌드박스 밸런스 파라미터, 볼륨/사운드 등)에는 일절 영향을 주지 않고, **지정된 4가지 항목(재화, 동료, 영구 성장 스킬, 마법 대장간)**만 완벽하게 초기화합니다.

---

## 💡 형님을 위한 추가 아이디어 제안 (Value-Add Suggestions)

1. **🚨 실수 방지 2단계 안전 확인 (Double Click Confirm)**
   - 샌드박스 튜닝 중 버튼을 실수로 한 번 눌러 열심히 모은 재화/룬이 날아가지 않도록, 1회 클릭 시 `⚠️ 정말 초기화할까요? (한 번 더 클릭)` 문구로 3초간 전환된 뒤 재클릭해야 실행되는 안전장치를 탑재합니다.
2. **⚡ 실시간 무중단 씬 동기화 (Live Zero-Alloc Refresh)**
   - 리셋 즉시 화면 좌상단 HUD 재화(골드/보석) 카운터가 0으로 즉각 갱신됩니다.
   - 호위 중이던 궁수/전사 동료가 씬에서 즉시 사라집니다.
   - 플레이어에게 적용되어 있던 영구 성장 스탯 및 룬 효과가 런타임에 즉시 0-할당으로 재계산되어, 게임을 재시작하지 않고도 순수한 1레벨 상태를 즉시 테스트할 수 있습니다.
3. **🎨 시각적 안전 분리 레이아웃**
   - 기존의 `💾 파일에 반영` / `🔄 밸런스 설정 복원(Restore)` 버튼과 헷갈리지 않도록, 하단부에 넓고 뚜렷한 진한 크림슨 레드(Dark Crimson) 색상의 `🗑️ 진행도 RESET (재화/동료/성장/대장간)` 전용 버튼으로 배치합니다.

---

## 🏛️ 500줄 제한 준수 및 모듈화 아키텍처

> [!IMPORTANT]
> `SkillTuningUiView.cs`가 현재 **487줄**로 500줄 임계치에 근접해 있습니다!
> 따라서 500줄 초과를 원천 방지하기 위해, 리셋 UI 구성 및 비즈니스 조율 로직을 **신규 전용 컨트롤러 [`SkillTuningResetController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningResetController.cs)**로 완전히 분리하고, 기존 파일은 코드 다이어트를 통해 **470줄 미만**으로 안전하게 낮춥니다.

---

## 📋 초기화 대상 4개 항목 세부 스펙

| 번호 | 초기화 항목 | 세부 반영 내용 및 저장소 |
| :--- | :--- | :--- |
| **1** | **모든 재화 (골드, 보석) 0으로** | • `SkillTreeSaveData` 영구 골드(`GoldCount`) 및 3종 보석(`RubyCount`, `EmeraldCount`, `AmethystCount`) 0 세팅 및 PlayerPrefs 저장<br>• `MetaShopSaveData.TotalGold` 0 세팅 및 PlayerPrefs 저장<br>• `GameSessionEntity.GoldEarned` 0 세팅 및 `GoldGainedEvent` 발행<br>• `InGameGemCounterHudView.ResetRun()` 호출로 런타임 HUD 카운터 0으로 즉시 초기화 |
| **2** | **얻은 컴패니언 (궁수, 전사) 없어지도록** | • `SkillTreeSaveData.ClearCount = 0` (전사: ClearCount 1 이상, 궁수: ClearCount 2 이상 해금 조건 원천 잠금)<br>• 인게임 씬에서 활성화된 궁수/전사 동료 즉시 비활성화 및 소멸 (`CompanionManagerView.ResetCompanions()`)<br>• 캐릭터 선택창 프리뷰 카드도 미획득 잠금 상태로 갱신 |
| **3** | **영구 성장 스킬 모두 초기화** | • `SkillTreeSaveData.NodeLevels.Clear()` (비전 성좌 스킬트리 노드 레벨 전체 초기화)<br>• `SkillTreeSaveData` 3개 직업 각성 분기(WarriorBranch, RangerBranch, WizardBranch) 0 초기화<br>• `MetaUpgradeSaveData.UpgradeLevels.Clear()` (메타 샵 업그레이드 레벨 초기화)<br>• 현재 플레이어 엔티티의 스탯/플래그를 기본 마법사 베이스 스탯으로 즉시 재적용 |
| **4** | **마법 대장간 초기화** | • `ForgeSaveData` 룬 레벨(`RuneLevels`), 슬롯 장착(`RuneSlotBindings`), 결정체(`CrystalLevels`, `EquippedCrystals`), 리포지(`ReforgeUnlocks`, `ActiveReforges`) 모두 초기화<br>• `JsonForgeStorage`에 빈 `ForgeSaveData` 즉각 영구 저장 (`HappyShoot_ForgeSave_v1`)<br>• `RuneManager.SetSaveData(new ForgeSaveData())`로 메모리 즉시 동기화<br>• 현재 플레이어 장착 스킬들에 부여된 룬 모디파이어 효과 즉시 제거 |

---

## 🛠️ 변경 예정 파일 목록

### 1. Presentation Layer (Unity View)
#### [NEW] [`SkillTuningResetController.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningResetController.cs)
- 샌드박스 UI 하단에 `🗑️ 진행도 RESET (재화/동료/성장/대장간)` 버튼 생성
- 2단계 안전 클릭 로직(더블클릭 시 실행) 및 안내 문구 피드백 출력
- 4대 타깃 초기화 오케스트레이션 총괄

#### [MODIFY] [`SkillTuningUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningUiView.cs)
- `SkillTuningResetController` 연동 및 하단 여백 최적화
- 기존 불필요한 라인을 정리하여 전체 라인 수를 **470줄 내외로 감축** (500줄 규칙 절대 준수)

#### [MODIFY] [`CompanionManagerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Companion/CompanionManagerView.cs)
- `ResetCompanions()` 메서드 추가: 활성화된 전사/궁수 즉시 비활성화 및 GameObject 안전 제거

#### [MODIFY] [`GameBootstrap.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrap.cs)
- `skillTuningView`에 리셋에 필요한 의존성(skillTreeManager, companionManager, runeManager, forgeStorage, gameSession, metaShopManager) 주입

### 2. Domain Layer (Pure C#)
#### [MODIFY] [`SkillTreeManager.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Progression/SkillTreeManager.cs)
- `ResetProgression()` 메서드 추가: 골드/보석 0, ClearCount 0, 노드 레벨 및 각성 분기 초기화 후 자동 저장 및 이벤트 통보

#### [MODIFY] [`GameSessionEntity.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/GameSessionEntity.cs)
- `ResetGold()` 메서드 추가: 런타임 세션 골드 0 초기화 및 HUD 이벤트 발행

#### [MODIFY] [`MetaShopManager.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Meta/MetaShopManager.cs)
- `ResetProgression()` 메서드 추가: 총 골드 0, 업그레이드 레벨 초기화 후 자동 저장 및 이벤트 통보

### 3. Tests & Docs
#### [NEW] [`SandboxResetTests.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/tests/HappyShoot.Domain.Tests/Progression/SandboxResetTests.cs)
- 재화 0, 동료 언락 해제, 스킬트리 초기화, 대장간 초기화 도메인 로직 100% 검증 단위 테스트

#### [MODIFY] [`APP_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md), [`DOMAIN_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md)
- 신규 컴포넌트 및 로직 업데이트

#### [NEW] [`docs/PLAN_SANDBOX_PROGRESS_RESET.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_SANDBOX_PROGRESS_RESET.md)
- 계획 문서 보관 및 7일 경과 계획서 history 이동

---

## 🔍 검증 계획 (Verification Plan)

1. **자동화 단위 테스트**:
   - `SandboxResetTests.cs`를 작성하여 재화 0, ClearCount 0, 스킬트리 0, 대장간 0 초기화가 영구 저장소 및 런타임 객체에 완벽히 적용되는지 검증
2. **코드 품질 & 라인 수 검사**:
   - WSL Bash 명령어로 모든 수정 파일이 500줄 미만인지 엄격히 확인
3. **사용자 확인 가이드**:
   - 샌드박스 모드 진입 후 `🗑️ 진행도 RESET` 버튼을 눌렀을 때 4가지 항목이 완벽히 초기화되는지 확인 안내
