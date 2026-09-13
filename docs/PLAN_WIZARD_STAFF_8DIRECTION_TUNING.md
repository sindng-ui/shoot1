# 🪄 마법사 지팡이 8방향 정밀 조정 특별 샌드박스 구현 계획

## 1. 개요 및 배경
현재 마법사의 지팡이 배치는 `HeroSpriteHelper.ViewDirection`(5방향)을 기준으로 단순 대칭 수식에 의해 배치되고 있어, 형님께서 지적해주신 대로 **"오른쪽 아래(SouthEast)"를 바라볼 때 지팡이가 몸 한가운데에 위치하여 어색한 문제**가 발생합니다.

이를 완벽하게 해결하기 위해, **마법사가 바라보는 8방향 각각에 대해 지팡이의 위치(X, Y), 회전 각도(RotationZ), 소팅 오더(등 뒤 vs 앞 손), 크기 배율, 좌우 반전(FlipX)을 정밀하게 미세 조정하고, 실시간 방향 고정 프리뷰를 보면서 튜닝한 뒤 파일에 영구 저장(JSON)할 수 있는 전용 샌드박스 시스템**을 구축합니다.

---

## 2. 핵심 요구사항 & 기능 설계

### 🎯 1) 8방향 독립 오프셋 데이터 모델 (`WizardStaffOffsetsConfig`)
마법사의 8개 시선 방향에 대해 각각 독립된 세부 설정 제공:
1. `East` (동 / 오른쪽, 0°)
2. `SouthEast` (남동 / 오른쪽 아래, -45°) 👈 **형님이 지적하신 핵심 방향!**
3. `South` (남 / 아래, -90°)
4. `SouthWest` (남서 / 왼쪽 아래, -135°)
5. `West` (서 / 왼쪽, 180°)
6. `NorthWest` (북서 / 왼쪽 위, 135°)
7. `North` (북 / 위, 90°)
8. `NorthEast` (북동 / 오른쪽 위, 45°)

각 방향별 설정 항목 (`WizardStaffDirectionOffset`):
* `OffsetX` : 좌우 위치 (-1.00m ~ +1.00m, 0.01m 단위)
* `OffsetY` : 상하 위치 (-1.00m ~ +1.00m, 0.01m 단위)
* `RotationZ` : 지팡이 기울기 각도 (-180° ~ +180°, 1° 단위)
* `SortingOrder` : 15 (몸체 뒤/등 뒤) vs 17 (몸체 앞/장갑 위)
* `Scale` : 지팡이 크기 배율 (0.8x ~ 2.0x)
* `FlipX` : 지팡이 스프라이트 좌우 반전 여부 (0: 기본, 1: 반전)

### 👁️ 2) 실시간 방향 고정 프리뷰 (Preview Lock)
* 샌드박스에서 특정 방향(예: `남동 ↘️`)을 누르면, **마법사 플레이어가 그 자리에서 해당 방향의 바디 스프라이트와 지팡이를 취하도록 즉시 시선 강제 고정**!
* 이동 조작을 하지 않고 가만히 서 있는 상태에서도 오른쪽 아래 모습을 눈으로 확인하며 지팡이를 1px 단위로 옮길 수 있습니다.
* 샌드박스를 닫거나 고정 해제 버튼을 누르면 정상적인 게임플레이 시선 추적으로 복귀합니다.

### 🎛️ 3) 샌드박스 UI 탭 및 슬라이더 구성 (`SkillTuningWizardStaffConfigurator`)
* 샌드박스 `[마법사]` 탭에 신규 버튼 **`🪄 지팡이 8방향 정밀조정`** 추가.
* 상단에 8방향 퀵 선택기(동, 남동, 남, 남서, 서, 북서, 북, 북동) 배치.
* 하단에 선택된 방향의 `X`, `Y`, `각도`, `소팅오더`, `크기`, `반전` 슬라이더 + 직접 입력 InputField 제공.
* 편의 기능: **`↔️ 좌우 대칭 복사`** 버튼 (오른쪽 아래를 완벽히 맞춘 후 클릭 한 번으로 왼쪽 아래에 대칭 적용 가능).

### 💾 4) JSON 영구 저장 및 핫리로드
* `[💾 세팅 저장]` 버튼 클릭 시 `skill_configs.json`에 `WizardStaffOffsets` 데이터 영구 저장.
* 게임 시작 시 `SkillLiveApplier`가 자동으로 저장된 8방향 오프셋을 읽어와 실시간 100% 반영.

---

## 3. 수정 및 생성 파일 계획 (700줄 이하 모듈화 엄수)

| 파일 경로 | 변경 구분 | 예상 라인 수 | 역할 |
| :--- | :---: | :---: | :--- |
| [`SkillConfigModels.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Skills/SkillConfigModels.cs) | 수정 | ~490줄 | `WizardStaffDirectionOffset` 및 `WizardStaffOffsetsConfig` 모델 정의 |
| [`WizardWeaponPlacementHelper.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/WizardWeaponPlacementHelper.cs) | 수정 | ~120줄 | 8방향 매핑 및 저장된 오프셋 기반 위치/각도/소팅 계산 로직으로 확장 |
| [`PlayerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerView.cs) | 수정 | ~510줄 | 프리뷰 방향 강제 고정(`SetPreviewDirection`) 지원 및 배치 헬퍼 연동 |
| [`SkillTuningWizardStaffConfigurator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningWizardStaffConfigurator.cs) | **[신규]** | ~220줄 | 8방향 선택 툴바, 6종 슬라이더, 대칭 복사 전담 모듈 (700줄 분리 준수) |
| [`SkillTuningUiBuilder.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningUiBuilder.cs) | 수정 | ~460줄 | 마법사 탭에 `🪄 지팡이 8방향 정밀조정` 버튼 등록 |
| [`SkillTuningRowConfigurator.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningRowConfigurator.cs) | 수정 | ~520줄 | 신규 위저드 스태프 컨피규레이터 호출 위임 |
| [`SkillLiveApplier.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillLiveApplier.cs) | 수정 | ~545줄 | 8방향 지팡이 설정 실시간 핫리로드 및 영구 저장 연동 |
| [`skill_configs.json`](file:///k:/unityprojects/shoot1/Assets/Resources/Config/skill_configs.json) | 수정 | - | 8방향 지팡이 기본 오프셋 JSON 저장 |
| [`APP_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) / [`VIEW_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) | 수정 | - | 아키텍처 및 뷰 맵 최신화 |

---

## 4. 검증 계획

### 1) 단위 검증 & 빌드 무결성
* WSL Bash를 통한 컴파일 및 라인 수 검증 (모든 파일 700줄 이하 엄수 확인).
* 8방향별(`East`, `SouthEast`, `South` 등) 오프셋 정상 계산 단위 로직 검증.

### 2) 인게임 수동 검증
1. 게임 시작 $\rightarrow$ 샌드박스 $\rightarrow$ `마법사` $\rightarrow$ `🪄 지팡이 8방향 정밀조정` 선택.
2. `남동 (오른쪽 아래 ↘️)` 버튼 클릭 $\rightarrow$ 마법사가 오른쪽 아래를 바라보는 포즈로 프리뷰 고정되는지 확인.
3. `X 오프셋`, `Y 오프셋` 슬라이더를 움직였을 때 지팡이가 마법사의 오른손 소매/장갑 위치로 정밀하게 이동하는지 확인.
4. `[💾 세팅 저장]` 후 게임 재시작 $\rightarrow$ 실제로 이동 및 공격 시 오른쪽 아래를 볼 때 저장된 위치에 지팡이가 알맞게 배치되는지 확인.
5. 대칭 복사(Mirror) 기능으로 반대편 방향(남서)도 정상 복사되는지 확인.
