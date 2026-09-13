# [구현 계획] 보스 상자 팝업 닫기 시 스페이스바 대시 오발동 방지

보스 상자를 획득하여 나타나는 보상 팝업에서 스페이스바(Space)를 눌러 창을 닫을 때, 같은 프레임의 입력이 플레이어 입력 핸들러로 전달되어 원치 않는 대시(Dash)가 발동되는 현상을 해결합니다.

---

## 1. 문제 원인 분석

1. **`TreasureChestPopupView.cs`의 키 입력 처리**:
   - 보스 상자 획득 시 `ShowChestPopup()`가 호출되어 `Time.timeScale = 0f`로 정지되고 팝업 UI가 표시됩니다.
   - 사용자가 스페이스바를 누르면 `kb.spaceKey.wasPressedThisFrame`을 감지하여 `OnConfirmClicked()`를 호출, 팝업을 닫고 `Time.timeScale = 1f`로 복원합니다.
2. **`PlayerInputHandler.cs`의 입력 중복 처리**:
   - `PlayerInputHandler.Update()`는 `Time.timeScale == 0`일 때도 매 프레임 실행됩니다.
   - `Keyboard.current.spaceKey.wasPressedThisFrame`은 해당 프레임 동안 전역적으로 `true`로 유지됩니다.
   - 팝업이 닫히는 동일 프레임에서 `PlayerInputHandler`가 `dashTriggered = true`로 판정하여 `_dashController.TryDash()`를 실행해버립니다. (사이드스크롤 모드일 경우 점프가 발동됨)
   - 또한 일시정지 중(`Time.timeScale <= 0.0001f`)일 때도 입력 체크가 완벽히 차단되지 않았습니다.

---

## 2. 사용자 검토 필요 사항

> [!NOTE]
> - 보스 상자 팝업이 뜰 때, 상자를 먹기 직전 누르고 있던 스페이스바나 빠른 연타로 인해 팝업이 뜨자마자 순식간에 닫혀버리는 현상을 방지하기 위해 **팝업 오픈 후 0.2초간의 키 입력 디바운스(보호 시간)** 를 추가합니다. (마우스 클릭은 즉시 가능)
> - `PlayerInputHandler`에 정적 억제 메서드(`SuppressActionInputs(0.15f)`)를 도입하여, 상자 팝업뿐 아니라 향후 다른 일시정지 팝업이나 메뉴에서도 스페이스/단축키를 눌러 닫을 때 대시나 점프가 나가지 않도록 견고한 범용 보호 체계를 구축합니다.

---

## 3. 변경 상세 계획

### [Component: Player View & Input]

#### [MODIFY] [PlayerInputHandler.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerInputHandler.cs)
- **일시정지 상태 감지 및 입력 차단**:
  - `Time.timeScale <= 0.0001f`일 경우 `_wasPausedLastFrame = true;` 기록 후 즉시 `return;`.
- **액션 입력(대시, 점프) 억제 기능 추가**:
  - 정적 필드: `_suppressActionUntilFrame`, `_suppressActionUntilTime`.
  - 정적 메서드: `public static void SuppressActionInputs(float durationSeconds = 0.15f)`
    - 프레임 번호(`Time.frameCount + 2`) 및 언스케일드 시간(`Time.unscaledTime + duration`) 동안 대시 및 점프 입력 판정을 무효화.
  - 일시정지가 방금 풀린 직후 프레임(`_wasPausedLastFrame == true`) 자동 억제 처리.

---

### [Component: Chests View]

#### [MODIFY] [TreasureChestPopupView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Chests/TreasureChestPopupView.cs)
- **팝업 닫힘 시 액션 억제 호출**:
  - `OnConfirmClicked()`에서 `PlayerInputHandler.SuppressActionInputs(0.15f)`를 호출하여 스페이스바가 플레이어 대시로 이어지지 않도록 차단.
- **오픈 직후 키 입력 디바운스 보호**:
  - 팝업이 열릴 때 `_openUnscaledTime = Time.unscaledTime;` 기록.
  - `Update()`에서 키보드 닫기 확인 시 `Time.unscaledTime - _openUnscaledTime >= 0.20f`일 때만 스페이스/엔터 등 키 입력을 수락하도록 하여, 실수로 바로 닫히거나 입력이 엉키는 것을 완벽 차단.

---

### [Component: Documentation]

#### [NEW] [PLAN_CHEST_POPUP_SPACE_DASH_PREVENTION.md](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_CHEST_POPUP_SPACE_DASH_PREVENTION.md)
- docs 폴더에 보스 상자 팝업 대시 방지 구현 계획서 저장.

#### [MODIFY] [APP_MAP.md](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) / [VIEW_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md)
- `PlayerInputHandler.SuppressActionInputs` 및 `TreasureChestPopupView` 연동 내용 문서 업데이트.

---

## 4. 검증 계획

### 1. 코드 무결성 및 컴파일 검증
- WSL Bash에서 C# 코드 컴파일 에러가 없는지 검증 (`dotnet build` 또는 Unity assembly 분석).
- 700줄 초과 여부 확인 (현재 `PlayerInputHandler` 228줄, `TreasureChestPopupView` 361줄로 700줄 이하 유지).

### 2. 동작 시나리오 검증
- 보스 상자 획득 시 팝업 정상 오픈 및 게임 일시정지 확인.
- 팝업 상태에서 스페이스바를 눌렀을 때:
  - 팝업이 부드럽게 닫히고 게임이 재개되는지 확인.
  - **플레이어 대시가 발동되지 않고 제자리에 서 있는지** 확인.
  - 팝업이 닫힌 후 다시 스페이스바를 누르면 정상적으로 대시가 나가는지 확인.
  - 사이드스크롤 모드에서도 점프가 오발동되지 않는지 확인.
