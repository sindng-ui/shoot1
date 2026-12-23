# 🌲✨🌌 Phase 9 구현 계획서: 경계의 세계수 섬 (World-Tree Sky Sanctuary) 플레이어블 허브 대기 화면

> **작성일**: 2026-12-23  
> **선택 시안**: Concept C — **경계의 세계수 섬 (`World-Tree Sky Sanctuary`)**  
> **목표**: 정적인 풀스크린 모달 대기 화면([CharacterSelectUiView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/CharacterSelectUiView.cs))을 **입장 즉시 직접 이동·대시·동료 교대·시설 상호작용이 가능하고, 향후 마을 컨텐츠를 플러그인처럼 무한 증축할 수 있는 2.5D 플레이어블 성역(Hub)**으로 전환합니다.

---

## 1. 핵심 컨셉 & 비주얼 설계

### 1.1 월드 공간 구성 (2.5D 탑다운 시점)
- **배경 바닥 (Deep Cosmic Void)**: 끝없는 심우주 보라·남색 성운, 은하수 별가루, 3층 패럴랙스 반짝이는 별빛 (`HubCosmicVoid.shader` — URP 2D HLSL, Zero-Blur, SRP-Batcher 호환, 단일 드로우콜).
- **중앙 본섬 (Main Floating Island)**: 우주 한가운데 떠 있는 판타지 숲 부유섬. 암석 절벽 하단, 이끼 잔디, 발광 정령 나무(청록·황금 꽃잎), 중앙 모닥불 원형 석판 광장, 각 시설로 이어지는 방사형 돌길.
- **2개 위성 부유섬 + 빛나는 별빛 석교 (Starlight Bridges)**:
  - **북동쪽 위성섬**: **성좌 관측 제단** (`SkillTreeUiView` 연동 — 3보스 클리어 전에는 잠긴 고대 석비로 표시, 해금 후 황금 천구의 & 성좌 빛 점등).
  - **남동쪽 위성섬**: **훈련장(허수아비 2~3기 + 10초 라이브 DPS 측정)** 및 **예약 확장 석단(`ExpansionSlot_1`)**.
- **외곽 우주 부유 암석**: 북서쪽/남서쪽 우주에 완만하게 부유하는 예비 석판(`ExpansionSlot_2` 등) — 향후 도감 서고, 현상수배 석비, 연금술 가마, 주크박스, 펫 쉼터 등 마을 컨텐츠를 위성섬으로 무한 증축하기 위한 시각·구조적 앵커.

### 1.2 핵심 인터랙션 & UX 흐름
1. **입장 즉시 자유 이동·대시·실시간 리더 교체**
   - `WASD`/방향키/모바일 가상 조이스틱 이동 및 `Space`/모바일 대시 지원.
   - `1/2/3`, `Tab` 또는 중앙 모닥불 상호작용으로 선발 리더(대마법사·전사·궁수) 즉시 실시간 교체.
   - 비리더 동료 2명은 모닥불 주변에서 실제 `HeroCharacterRigView`로 휴식하며, 기존 [CompanionSpeechBubbleView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Companion/CompanionSpeechBubbleView.cs)를 재활용해 재치 있는 마을 대사 출력.
2. **전장 포탈 출격 연출**
   - 북쪽 절벽 거대 차원 포탈(기존 `portal.png` + `portal_frame.png` 재활용 + 공전하는 Act 1~4 미니 차원 오브 4개)에 접근해 `E`/터치(또는 중심 머무르기) 시 컴팩트 출격 게이트(`HubPortalGateUiView`) 오픈.
   - Act 1~4 / 무한 모드 선택, 선발 리더 확인, 마법사 시작 스킬 선택([StartSkillSelectorView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/StartSkillSelectorView.cs) 재활용), 개발자 모드·Phase 점프·밸런스 샌드박스 토글 제공.
   - **"차원 포탈 출격!"** 확정 시 0.65초 소용돌이 흡입 연출 후 기존 전장 부트스트랩 콜백 실행.
3. **훈련장 실전 스킬 체험**
   - 평화 구역(본섬·성좌섬)에서는 `PlayerEntity.SuppressSkills = true`로 자동 스킬 발사 억제.
   - 남동쪽 훈련장 구역 진입 시 자동으로 `SuppressSkills = false` 전환 → 대장간 룬 및 선택한 시작 스킬을 허수아비에 직접 시전하며 10초 이동평균 라이브 DPS 확인.
   - 훈련장 이탈 시 자동으로 평화 모드 복귀 및 잔여 투사체 정리.
4. **걷는 재미 + 1클릭 편의성 공존**
   - 화면 우하단에 슬림한 퀵 아이콘 바(`HubSanctuaryHudView`) 제공: 대장간 / 원정대 공용강화 / 성좌 / 도전과제 / 빠른 출격 / 설정 / 종료를 1클릭으로도 바로 실행 가능.
5. **진행도 연동 알림 배지**
   - 강화·구매 가능 재화가 있거나 미수령 도전과제가 있을 때 해당 시설 위에 반짝이는 `!` 배지 표시.

---

## 2. 아키텍처 & 모듈별 파일 변경 계획

> **엄수 원칙**: Clean Architecture(`HappyShoot.Domain` vs `HappyShoot.View`) 분리, 전 `.cs` 파일 **500줄 이하**, Zero-Blur, 0-GC Update 루프, GPU 전용 텍스처 업로드(`Texture2D.Apply(false, true)`).

### 2.1 Pure C# Domain Layer (`Assets/src/HappyShoot.Domain/`)

| 구분 | 파일 경로 | 예상 라인 | 핵심 역할 |
| :---: | :--- | :---: | :--- |
| 수정 | [SessionEvents.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Events/SessionEvents.cs) | +2줄 | `GamePlayMode.HubSanctuary = 9` 추가 |
| 수정 | [GameSessionEntity.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Session/GameSessionEntity.cs) | +15줄 | `IsHubSanctuary`, `EnterHubSanctuary()` 추가 (`GameState.None` 유지로 타이머·몬스터 스폰·전투 일시정지 자동 비활성, 기존 테스트 100% 호환), `StartGame()` 전환 보완 |
| 수정 | [PlayerEntity.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/PlayerEntity.cs) | +6줄 (~491줄) | `public bool SuppressSkills { get; set; }` 추가 (평화 구역 스킬·각성 틱 억제) |
| 신규 | `Assets/src/HappyShoot.Domain/Hub/HubFacilityDefinition.cs` | ~120줄 | `HubFacilityType` 열거형(`BattlePortal`, `MagicForge`, `ExpeditionShop`, `ConstellationAltar`, `TrophyBoard`, `Campfire`, `TrainingYard`, `ExpansionSlot`), 불변 정의 모델, 데이터 주도형 `HubFacilityRegistry` (기본 8개 슬롯 + 향후 플러그인용 `RegisterFacility`) |
| 신규 | `Assets/src/HappyShoot.Domain/Hub/HubWalkableRegion.cs` | ~220줄 | Unity Physics 없이 0-GC로 동작하는 순수 C# 보행 영역 (부유섬 타원 + 회전 별빛 다리 사각형 합집합). `IsWalkable`, `ClampPosition`(절벽 슬라이딩), `IsInsideTrainingZone`, 동적 확장 `AddIsland`/`AddBridge` |
| 신규 | `Assets/src/HappyShoot.Domain/Hub/HubSanctuaryState.cs` | ~200줄 | O(N) 0-GC 근접 시설 탐색(`FindNearestInteractable`), 시설 해금·`!` 배지 판정, 훈련장 10초 이동평균 DPS 링버퍼 추적기 |

### 2.2 Shader & Unity Presentation Layer (`Assets/Resources/Shaders/`, `Assets/src/HappyShoot.View/`)

| 구분 | 파일 경로 | 예상 라인 | 핵심 역할 |
| :---: | :--- | :---: | :--- |
| 신규 | `Assets/Resources/Shaders/HubCosmicVoid.shader` | ~115줄 | URP 2D HLSL (`Core2D.hlsl`, `UnityPerMaterial` SRP-Batcher, Zero-Blur). 카메라 월드 좌표 연동 3중 패럴랙스 별빛 + 심우주 성운 + 은하수 별가루 흐름 |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubTerrainSpriteFactory.cs` | ~360줄 | `FilterMode.Point` + `Apply(false, true)` 기반 2.5D 픽셀아트 본섬, 위성섬, 별빛 석교, 발광 정령 나무, 외곽 부유 암석 캐시 |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubFacilitySpriteFactory.cs` | ~360줄 | 모닥불(불꽃 애니메이션), 마법 대장간, 보급 마차, 성좌 천구의 제단, 도전과제 트로피 비석, 훈련 허수아비/과녁, 예약 확장 석단 스프라이트 캐시 |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubWorldVisualBuilder.cs` | ~340줄 | Concept C **경계의 세계수 섬** 씬 계층 일괄 조립 (우주 쿼드, 본섬·위성섬·다리, 나무·반딧불이, 4개 Act 오브 공전 포탈, 모닥불 글로우·불씨, `HubFacilityRegistry` 기반 `HubInteractableView` 생성) |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubInteractableView.cs` | ~220줄 | 재사용 시설 뷰 (5cm Y-Sorting, 근접 발광 링, 월드 라벨, `!` 배지, 잠금 딤 처리) |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubCampNpcView.cs` | ~220줄 | 모닥불 휴식 동료 2인 (`HeroCharacterRigView` + `CompanionSpeechBubbleView` 재활용, 리더 교대 시 즉시 역할 교체) |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubSanctuaryHudView.cs` | ~340줄 | Zero-Blur 허브 전용 HUD (`UiLayer.Hud`): 좌상단 재화 지갑, 상단 중앙 성역 타이틀·리더 배너, 하단 중앙 `[E] / 터치` 프롬프트, 우하단 슬림 퀵바, 훈련장 라이브 DPS 표시 |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubPortalGateUiView.cs` | ~360줄 | 북쪽 포탈 진입 시 열리는 컴팩트 출격 게이트 모달 (`MainMenuActSelectorHelper` + `StartSkillSelectorView` 재활용, 리더 선택, Dev/Sandbox 토글, 출격 버튼) |
| 신규 | `Assets/src/HappyShoot.View/Hub/HubSanctuaryController.cs` | ~420줄 | 허브 수명주기 총괄: 부팅 시 허브 진입, 전투 HUD 숨김 & 모바일 조이스틱/대시 유지, `BackgroundManager.SetTilesVisible(false)` / `AimReticleView.SuppressInHub = true`, 매 프레임 0-GC 보행 클램프(이동·대시 절벽 이탈 방지), `E`/터치/`1/2/3`/`Tab`/`ESC` 처리, 훈련장 허수아비 및 스킬 억제 자동 전환, 0.65초 포탈 흡입 출격 연출 |
| 수정 | [BackgroundManager.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Background/BackgroundManager.cs) | +12줄 | `SetTilesVisible(bool visible)` 추가 |
| 수정 | [AimReticleView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Cameras/AimReticleView.cs) | +14줄 | `public static bool SuppressInHub { get; set; }` 추가 (평화 로비 OS 커서 유지 + 전투 조준선 숨김) |
| 수정 | [GameBootstrapUiFactory.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrapUiFactory.cs) | +22줄 | `HubSanctuaryController` 생성 및 기존 모달(`MagicForge`, `MetaShop`, `SkillTree`, `Settings`, `Achievements`) 연결 |
| 수정 | [GameBootstrap.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bootstrap/GameBootstrap.cs) | +25줄 | 부팅 진입을 `HubSanctuaryController.EnterHub(...)`로 전환 (`CharacterSelectUiView`는 기존 참조·호환성 유지) |
| 수정 | [SkillTuningResetController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningResetController.cs) | +5줄 | 진행도 리셋 시 허브 배지/해금 상태 동기화 |

---

## 3. 향후 마을 컨텐츠 확장 설계 (플러그인 슬롯)

```mermaid
flowchart LR
    Reg["HubFacilityRegistry (Domain)"] --> Walk["HubWalkableRegion (Island + Bridge)"]
    Reg --> Builder["HubWorldVisualBuilder"]
    Builder --> View["HubInteractableView (Y-Sort / Ring / ! Badge)"]
    View --> Ctrl["HubSanctuaryController (Interact Dispatch)"]
    Ctrl --> Existing["기존 모달 (Forge / Shop / SkillTree / Portal / Trophy)"]
    Ctrl --> Future["향후 신규 컨텐츠 (도감 / 현상수배 / 연금술 / 주크박스 / 펫)"]
```

- 새 마을 컨텐츠 추가 시 기존 로비 코드를 수정하지 않고 `HubFacilityRegistry.RegisterFacility(...)` + `HubWalkableRegion.AddIsland/AddBridge(...)` + 전용 뷰 1개만 등록하면 즉시 우주 위성섬·별빛 다리·상호작용 프롬프트가 자동 연결됩니다.

---

## 4. 성능 · 리그레션 · 품질 체크포인트

1. **Zero-Blur 엄수**: 우주 성운, 발광 다리, 모닥불 글로우, 허브 HUD·팝업 전체에서 Blur 컴포넌트/패스 0건.
2. **0-GC 핫 패스**: 매 프레임 근접 시설 탐색, 보행 영역 클램프, DPS 링버퍼, 알림 배지 갱신 0 할당.
3. **GPU 전용 텍스처**: 모든 신규 프로시저럴 텍스처에 `Texture2D.Apply(false, true)` 적용 (`isReadable == false`).
4. **파일 크기 제한**: 모든 `.cs` 파일 500줄 이하 (`PlayerEntity.cs` 포함, CI 자동 검증).
5. **기존 기능 무결성**: Act 1~4, 무한 모드, 밸런스 샌드박스, 개발자 모드, Phase 2/3 점프, 전장 복귀(`SceneManager.LoadScene`), 기존 400개 EditMode 테스트 회귀 0건.

---

## 5. 테스트 및 검증 계획

### 신규 테스트 파일
- `Assets/tests/HappyShoot.Domain.Tests/Phase9HubSanctuaryTests.cs`:
  - `HubWalkableRegion` (본섬·다리·위성섬 이동, 절벽 클램프 슬라이딩, 동적 위성섬 확장, 훈련장 영역 판정)
  - `HubFacilityRegistry` (기본 Concept C 8슬롯 및 커스텀 플러그인 시설 등록)
  - `HubSanctuaryState` (근접 탐색 0-GC, 해금/알림 배지, 10초 이동평균 DPS 링버퍼)
  - `GameSessionEntity.EnterHubSanctuary` 및 `PlayerEntity.SuppressSkills`
- `Assets/tests/HappyShoot.View.Tests/Phase9HubSanctuaryViewTests.cs`:
  - `HubCosmicVoid.shader` URP 컴파일 및 `isSupported` 검증
  - `HubTerrainSpriteFactory` / `HubFacilitySpriteFactory` GPU 전용 업로드(`isReadable == false`) 검증
  - `HubSanctuaryController` 허브 진입/출격 시 전투 HUD·배경 타일·커서 상태 복원 및 Zero-Blur 검증

### 검증 커맨드 & 문서 갱신
1. `pwsh -File scripts/ci_run_domain_tests.ps1` (500줄 가드, View 전투 누수 0, UI Blur 0, Domain 전체 테스트 PASS)
2. Unity `6000.7.1f1` EditMode Test Runner 전체 실행 (Domain + View 100% ALL PASS) → `docs/TEST_RESULTS_PHASE9_PLAYABLE_HUB.txt` 저장
3. 구현 완료 후 [APP_MAP.md](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md), [DOMAIN_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md), [VIEW_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md), [TESTS_AND_TOOLS_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md) 즉시 업데이트 및 보고
