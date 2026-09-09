# 🖥️ 샌드박스 UI 및 폰트 세부 크기 조절 시스템 구현 계획서

> **작성 일자**: 2026-09-10  
> **요청 사항**: 샌드박스 내에서 세부적인 UI 크기 조절 옵션 제공 (1. 첫화면, 2. 게임중 화면 - 재화, 체력바, 경험치바, 3. 3지선다 선택창, 4. 각 폰트 등)

---

## 1. 개요 및 설계 목표
- 현재는 단일 `GameSettings.UiScale`에만 의존하여 화면별/요소별 맞춤 조절이 불가능했습니다.
- 모바일 및 다양한 기기 환경에서 시인성을 극대화하기 위해, **샌드박스(전투 & 밸런스 튜닝) 시스템 탭에 `🖥️ UI/폰트 상세 크기` 카테고리를 신설**합니다.
- 조절 항목을 4대 영역(첫화면, 인게임 HUD, 3지선다 카드, 폰트)으로 세분화하고, 슬라이더 조절 즉시 실시간 반영 및 `skill_configs.json` 영구 자동 저장을 지원합니다.
- **모든 파일 500줄 엄격 준수**: 전용 모듈 `SkillTuningUiScaleConfigurator.cs`를 신설하여 기존 파일들의 비대화를 원천 차단합니다.

---

## 2. 세부 조절 항목 명세

### (1) 첫화면 (Lobby / Title / Character Select)
- **🖥️ 첫화면 전체 크기 (`TitleScale`)**: `0.80x` ~ `1.60x` (기본 `1.00x`, 스텝 `0.05x`)
- **🔤 첫화면 폰트 크기 (`TitleFontScale`)**: `0.80x` ~ `1.60x` (기본 `1.00x`, 스텝 `0.05x`)

### (2) 게임중 화면 (In-Game HUD & Head-up Displays)
- **🎮 HUD 전체 크기 (`HudMasterScale`)**: `0.80x` ~ `2.00x` (기본 `1.00x`, 스텝 `0.05x`)
- **💰 재화 UI 크기 (`CurrencyScale`)**: 골드 및 보석 3종 카운터 크기 `0.80x` ~ `2.50x` (기본 `1.00x`, 스텝 `0.05x`)
- **💚 플레이어 머리 위 체력바 (`PlayerHealthBarScale`)**: 미니 체력바 크기 `0.80x` ~ `2.50x` (기본 `1.00x`, 스텝 `0.05x`)
- **🧪 경험치 바 크기 (`ExpBarScale`)**: 하단 EXP 게이지 크기 `0.80x` ~ `2.00x` (기본 `1.00x`, 스텝 `0.05x`)
- **🛡️ HUD 하단 체력바 크기 (`HudHpBarScale`)**: 하단 HP 게이지 크기 `0.80x` ~ `2.00x` (기본 `1.00x`, 스텝 `0.05x`)

### (3) 3지선다 선택창 (Level-Up 3-Card Selection)
- **🎴 3지선다 카드 크기 (`LevelUpCardScale`)**: 3개 카드 크기 `0.80x` ~ `1.60x` (기본 `1.00x`, 스텝 `0.05x`)
- **👑 3지선다 상단 헤더 크기 (`LevelUpHeaderScale`)**: "LEVEL UP" 타이틀/배경 크기 `0.80x` ~ `1.60x` (기본 `1.00x`, 스텝 `0.05x`)

### (4) 각 폰트 크기 조절 (Fonts)
- **🔡 HUD 텍스트/숫자 폰트 (`HudFontScale`)**: 인게임 HUD 모든 텍스트 폰트 배율 `0.80x` ~ `2.00x` (기본 `1.00x`, 스텝 `0.05x`)
- **📖 3지선다 카드 폰트 (`LevelUpFontScale`)**: 카드 제목 및 설명 텍스트 폰트 배율 `0.80x` ~ `2.00x` (기본 `1.00x`, 스텝 `0.05x`)
- **💥 대미지 텍스트 폰트 (`DamageTextScale`)**: 피격 부유 대미지 숫자 배율 `0.80x` ~ `2.50x` (기본 `1.00x`, 스텝 `0.05x`)

### (5) 유틸리티
- **🔄 UI/폰트 기본값 일괄 복원**: 원클릭으로 모든 UI 배율을 1.0x 표준으로 복구.

---

## 3. 작업 대상 파일 및 500줄 관리 계획

| 파일 경로 | 현재 줄 수 | 예상 줄 수 | 조치 및 방어 전략 |
| :--- | :--- | :--- | :--- |
| `Assets/src/HappyShoot.Domain/Skills/SkillConfigModels.cs` | 398 | ~430 | `UiScaleConfig` 모델 클래스 추가 |
| `Assets/src/HappyShoot.View/UI/SkillTuningUiBuilder.cs` | 447 | ~450 | `ui_scale_tuning` 정의 3줄 추가 |
| `Assets/src/HappyShoot.View/UI/SkillTuningRowConfigurator.cs` | 490 | ~494 | 신규 헬퍼 호출 4줄만 추가 |
| `Assets/src/HappyShoot.View/UI/SkillTuningUiScaleConfigurator.cs` | 0 | ~130 | **[신규 생성]** 슬라이더 빌더 전담 분리 |
| `Assets/src/HappyShoot.View/UI/CharacterSelectUiView.cs` | 451 | ~468 | `ApplyUiScale` 메서드 연결 |
| `Assets/src/HappyShoot.View/UI/InGameHudView.cs` | 478 | ~475 | 중복 코드 정리 후 세부 스케일 적용 (480줄 미만 방어) |
| `Assets/src/HappyShoot.View/UI/PlayerHealthBarView.cs` | 125 | ~140 | `ApplyScale` 메서드 추가 |
| `Assets/src/HappyShoot.View/UI/LevelUpUiView.cs` | 471 | ~482 | 카드/헤더/폰트 스케일 반영 |
| `Assets/src/HappyShoot.View/UI/DamageTextManagerView.cs` | ~250 | ~260 | 대미지 텍스트 폰트 배율 연동 |

---

## 4. 검증 계획
1. WSL bash 환경에서 모든 수정/생성 파일 `wc -l` 500줄 초과 여부 검사.
2. `scratch/TestHost/bin/Debug/net8.0/TestHost.exe` 실행하여 124/124 테스트 100% 통과 확인.
3. `APP_MAP.md`, `docs/app_map/VIEW_MAP.md`, `docs/app_map/DOMAIN_MAP.md` 갱신.
4. `docs/TEST_RESULTS_DETAILED_UI_SCALE_TUNING.txt` 생성.
