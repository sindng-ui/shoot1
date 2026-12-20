# 🛠️ 전투 & 밸런스 샌드박스 UI 하단 잘림 수정 계획서

## 1. 개요 및 원인 분석
- **문제 현상**: 인게임 샌드박스 UI(`[전투 & 밸런스 샌드박스]`) 하단의 `진행도 RESET (재화·동료·성장·대장간)` 버튼 및 배경 테두리가 화면 아래쪽으로 잘려 나감.
- **원인 분석**:
  - `InGameHudBuilder`의 기준 해상도 높이는 810px (`1440x810`, Canvas Y 범위: `-405 ~ +405`).
  - 기존 `SkillTuningUiView.cs`의 `CombatSandboxRoot` RectTransform 설정:
    - `anchoredPosition = new Vector2(16f, -35f)`
    - `sizeDelta = new Vector2(500f, 780f)` (중심 Pivot `0f, 0.5f`)
    - 패널 상단: `-35 + 390 = +355px`
    - 패널 하단: `-35 - 390 = -425px`
  - 화면 하단 경계는 `-405px`인데 패널 하단이 `-425px`로 **20px 화면 밖으로 초과**됨.
  - 패널 최하단에 배치된 리셋 버튼(`anchoredPosition.y = 10f`, 높이 32px)의 하단부가 화면 밖(`-415px`)에 위치하여 아래쪽 절반이 잘리는 현상 발생.

## 2. 해결 방안
- `SkillTuningUiView.cs`의 패널 높이(`sizeDelta.y`) 및 Y 위치(`anchoredPosition.y`) 최적화:
  - `sizeDelta = new Vector2(500f, 720f)` (기존 780f에서 720f로 조정)
  - `anchoredPosition = new Vector2(16f, -22f)` (기존 -35f에서 -22f로 조정)
- **위치 계산 검증**:
  - 패널 상단: `-22 + 360 = +338px` (상단 재화 캡슐 하단 `+347px` 아래에 위치하여 9px 여유 간격 확보, 겹침 없음)
  - 패널 하단: `-22 - 360 = -382px` (화면 하단 `-405px` 대비 **23px 안전 여백** 확보)
  - 최하단 RESET 버튼: 화면 Y `-372px ~ -340px`에 위치 (화면 하단 대비 **33px 여유**, 완전 노출)
  - 중간 저장/복원 버튼 & 알림 텍스트: 완전 노출
  - 내부 `SlidersScrollView`: `offsetMin = (12f, 105f)`, `offsetMax = (-12f, -228f)`에 의해 높이 `387px`로 자동 조정되어 슬라이더 항목들도 여유롭게 표시 및 스크롤 가능.

## 3. 작업 대상 파일
- `Assets/src/HappyShoot.View/UI/SkillTuningUiView.cs`
- `APP_MAP.md` (샌드박스 UI 레이아웃 최적화 명시)

## 4. 검증 계획
- 단위 테스트 실행 및 컴파일 확인 (`HappyShoot.Domain.Tests`)
- `TEST_RESULTS_SANDBOX_UI_LAYOUT_FIX.txt` 결과 파일 작성
