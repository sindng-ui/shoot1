# 📱 Settings UI 크기 대폭 확장 & 샌드박스 캐릭터별 크기 조절 구현 계획

형님께서 요청해주신 **"설정(Settings) UI 크기 변경에서 더 크게 할 수 있도록 수치 대폭 제공 & 모바일 폰트 가독성 향상"** 및 **"샌드박스(Combat Sandbox)에서 캐릭터별(전사/궁수/마법사) 외형 크기 옵션 추가"** 작업에 대한 구현 계획서입니다.

---

## 📌 핵심 변경 목표 및 설계

### 1. 🖥️ 설정 UI 크기 범위 대폭 확장 (최대 180%~200%) & 모바일 시인성 강화
- **`GameSettings.cs`**:
  - `UiScale` 허용 범위: 기존 `0.80f ~ 1.25f` $\rightarrow$ **`0.80f ~ 1.80f (또는 최대 2.00f)`** 로 대폭 상향!
- **`SettingsDialogUiView.cs`**:
  - 기존 3단계 순환(80% $\rightarrow$ 100% $\rightarrow$ 120%)에서 **6~7단계 순환(80% $\rightarrow$ 100% $\rightarrow$ 120% $\rightarrow$ 140% $\rightarrow$ 160% $\rightarrow$ 180%)** 지원.
  - 모바일 환경(`Application.isMobilePlatform`) 진입 시 기본 UI Scale을 **1.30f~1.40f** 로 자동 추천/초기화하여 첫 실행부터 큼직하게 보이도록 지원.
- **주요 폰트 및 HUD 가독성 보강**:
  - 인게임 HUD (`InGameHudBuilder.cs`, `InGameSlotBuilder.cs`):
    - EXP 진행도 텍스트: 14 $\rightarrow$ **17** (+외곽선 강화)
    - HP 수치 텍스트: 16 $\rightarrow$ **18**
    - 스킬 슬롯 레벨/카운트 텍스트: 13~14 $\rightarrow$ **15~16**
    - 상단 5종 자원(보석 3종, 골드, 킬수) 폰트: 15 $\rightarrow$ **17**
  - 레벨업 모달 (`LevelUpUiView.cs`):
    - 스킬 설명 폰트: 16 $\rightarrow$ **18**, 스킬명: 22 $\rightarrow$ **24**

---

### 2. 🧍 샌드박스 캐릭터별(전사/궁수/마법사) 크기 조절 옵션 추가
- **도메인 설정 모델 (`SkillConfigModels.cs`)**:
  - `CharacterScaleConfig` 추가:
    ```csharp
    [Serializable]
    public class CharacterScaleConfig
    {
        public float WarriorScale = 1.0f;  // 배율 0.8x ~ 2.2x (기본 1.0 = 인게임 1.5m)
        public float RangerScale = 1.0f;   // 배율 0.8x ~ 2.2x (기본 1.0 = 인게임 1.5m)
        public float WizardScale = 1.0f;   // 배율 0.8x ~ 2.2x (기본 1.0 = 인게임 1.5m)
    }
    ```
  - `SkillConfigData`에 `public CharacterScaleConfig CharacterScale = new CharacterScaleConfig();` 등록.
  - JSON 영구 저장 시스템(`SkillConfigRepository`)에 자동 저장되어 다음 판에도 유지.
- **샌드박스 UI 탭 연동 (`SkillTuningUiBuilder.cs`, `SkillTuningUiView.cs`)**:
  - 공통(🛡️ 공통) 탭에 **`("char_scale_tuning", "🧍 캐릭터 크기 튜닝", "common", false)`** 등록.
  - 각 캐릭터별(전사, 궁수, 마법사) 크기를 한 곳에서 시각적으로 비교하며 조절 가능:
    - ⚔️ **전사 외형 크기 (Warrior Scale)**: 0.80x ~ 2.20x (기본 1.00x)
    - 🏹 **궁수 외형 크기 (Ranger Scale)**: 0.80x ~ 2.20x (기본 1.00x)
    - 🧙 **마법사 외형 크기 (Wizard Scale)**: 0.80x ~ 2.20x (기본 1.00x)
- **모듈 분리 (500줄 초과 방지 규칙)**:
  - `SkillTuningRowConfigurator.cs`가 이미 480줄이므로, 새로운 **`SkillTuningCharacterScaleConfigurator.cs`** (< 120줄)를 생성하여 완벽히 분리 관리.
- **인게임 뷰 실시간 스케일 반영**:
  - `PlayerView.cs`:
    - `ApplyCharacterScale(float scale)` 구현:
      - 바디: `_bodyVisualGo.transform.localScale = Vector3.one * (1.5f * scale);`
      - 무기: `_weaponGo.transform.localScale = Vector3.one * (1.3f * scale);`
      - 그림자: `_shadowGo.transform.localScale = new Vector3(1.6f * scale, 0.8f * scale, 1f);`
  - `CompanionView.cs`:
    - AI 동료(전사/궁수)도 플레이어와 동일한 클래스 배율을 즉시 반영하여 원정대 전체의 비례 유지.

---

## 📂 파일별 변경 계획

### [HappyShoot.Domain]
- [MODIFY] [`GameSettings.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Settings/GameSettings.cs)
  - `SetUiScale` 상한을 `1.25f` $\rightarrow$ `1.80f`로 확장
- [MODIFY] [`SkillConfigModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Skills/SkillConfigModels.cs)
  - `CharacterScaleConfig` 클래스 정의 및 `SkillConfigData` 필드 추가

### [HappyShoot.View]
- [MODIFY] [`SettingsDialogUiView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SettingsDialogUiView.cs)
  - UI 크기 순환 단계(80%, 100%, 120%, 140%, 160%, 180%) 확장
  - 500줄 초과 방지를 위한 컴팩트 코드 유지
- [MODIFY] [`InGameHudBuilder.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/InGameHudBuilder.cs) & [`InGameSlotBuilder.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/InGameSlotBuilder.cs)
  - 주요 텍스트 폰트 크기 및 외곽선 시인성 상향
- [NEW] [`SkillTuningCharacterScaleConfigurator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningCharacterScaleConfigurator.cs)
  - 전사/궁수/마법사 외형 크기 슬라이더 3종 생성 및 실시간 뷰 바인딩
- [MODIFY] [`SkillTuningUiBuilder.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningUiBuilder.cs) & [`SkillTuningRowConfigurator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningRowConfigurator.cs)
  - `char_scale_tuning` 메뉴 연결
- [MODIFY] [`PlayerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerView.cs)
  - 실시간 스케일링 메서드 `ApplyCharacterScale` 제공
- [MODIFY] [`CompanionView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Companion/CompanionView.cs)
  - 동료 캐릭터 실시간 스케일링 연동

---

## 🧪 검증 계획

1. **자동화 도메인 단위 테스트**:
   - `TestHost.exe` 실행하여 124개 도메인 테스트 100% ALL PASS 확인.
2. **500줄 초과 제한 검증**:
   - `SettingsDialogUiView.cs`, `SkillTuningRowConfigurator.cs`, `PlayerView.cs` 등 모든 대상 파일 `wc -l` 확인 (< 500줄).
3. **문서 갱신**:
   - `APP_MAP.md`, `docs/app_map/VIEW_MAP.md` 및 결과 문서 갱신.
