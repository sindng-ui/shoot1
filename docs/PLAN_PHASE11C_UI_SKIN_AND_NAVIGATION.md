# 🎨 Phase 11C 구현 계획서: 9-Slice 판타지 UI 스킨·마이크로 연출·상단 HUD 비겹침·오프스크린 화살표·보스 컷인 & 화면 전환

- **작성일**: 2026-12-25
- **상태**: 구현 및 Unity 6 EditMode 전체 검증 완료 (**461/461 100% ALL PASS**)
- **목표**: 단조로운 `WhiteSprite` + `Outline` 기반 인게임 HUD/팝업을 9-Slice 판타지 스킨과 마이크로 모션으로 일괄 격상하고, 상단 중앙 HUD 겹침 문제를 완전 해소하며, 광활한 무한 전장 탐색성을 높이는 0-GC 오프스크린 방향 지시 화살표와 보스 등장 슬래시 컷인·Zero-Blur 모드 전환 페이드를 도입한다.

---

## 1. 핵심 구현 항목

### 1) GPU-Only 9-Slice 판타지 UI 스킨 팩 (`FantasyUiSkinHelper.cs`)
- `Texture2D(64, 64, RGBA32, mipChain: false)` + `Apply(false, true)` (**GPU-Only `isReadable == false`**, Zero-Blur, 최초 1회 캐싱) 기반 9-Slice/UI 스프라이트 7종 생성:
  - `PanelSlate`: 팔각 챔퍼드 다크 슬레이트 프레임 + 메탈릭 내곽 하이라이트 + 코너 리벳
  - `PanelOrnateGold`: 이중 황금 필리그리 테두리 + 코너 다이아몬드 장식 (보스바·잭팟 상자·전설/진화/성물 카드·전투 배너)
  - `RarityCardFrame`: 등급 색상 틴트용 베벨 카드 프레임 + 상단 코너 보석 노치
  - `BarTrackFrame`: 음각 베벨 프로그레스 바 하우징 (플레이어 HP, 보스 HP, 피버바, 마차 트랙)
  - `ButtonBevel`: 입체 베벨 판타지 버튼 스킨
  - `DirectionalArrow` / `IndicatorBadge`: 오프스크린 방향 화살표(+X 기준 0° 정렬) 및 원형 배지

### 2) 상단 중앙 HUD 겹침 완전 해결 (`1440×810` HUD / `1920×1080` Overlay)
| 순서 | UI 요소 | 레이어 | Y 영역 (`810p` 환산) | 간격 |
| :--- | :--- | :--- | :--- | :--- |
| 1 | 타이머 캡슐 (`InGameHudBuilder`) | `UiLayer.Hud` | `-10` ~ `-48` (높이 38) | 최상단 |
| 2 | 피버 게이지 (`Phase10HudOverlayView`) | `UiLayer.Hud` | `-52` ~ `-70` (높이 18) | 4px |
| 3 | 활성 버프/날씨 필 (`Phase10HudOverlayView`) | `UiLayer.Hud` | `-74` ~ `-100` (높이 26) | 4px |
| 4 | 보스 HP 바 (`BossHealthBarView`) / 마차 바 (`CarriageEscapeProgressBarView`) | `UiLayer.Hud` | `-106` ~ `-162` / `-174` | 6px |
| 5 | 전투 배너 (`BattleBannerNotificationView`) | `UiLayer.Overlay` (1080p) | `-226` ~ `-294` (`810p` 환산 `-169.5`~`-220.5`) | 7.5px |

### 3) 마이크로 애니메이션·HP 지연 데미지 트레일·3슬롯 비주얼 성물
- **`UiMotionHelper.cs`**:
  - `UiSpringScaleAnim`: `Time.unscaledDeltaTime` 오버슈트 스프링 팝인 & 펀치 스케일(완료 즉시 `enabled = false`로 유휴 비용 0).
  - `UiCardShimmerEffect`: Zero-Blur `RectMask2D` 내부 대각선 광택 띠 (Epic/Legendary/Evolution 레벨업 카드 & 3성·5성 잭팟 상자 카드).
- **`HpBarDamageTrailView.cs`**:
  - `Slider.value` 감소를 자동 감지해 `0.28s` 홀드 후 호박색 잔상 바가 추적 감소, 회복 시 즉시 스냅.
  - `InGameHudView.cs`(483줄) 코드를 1줄도 늘리지 않고 플레이어 HP 바와 보스 HP 바 양쪽에 자동 적용.
- **`BossHealthBarView.cs`**: 9-Slice `PanelOrnateGold` + `HpBarDamageTrailView` + **50% 광폭화(페이즈) 황금 다이아몬드 눈금 마커** + 등장 스프링.
- **`Phase10HudOverlayView.cs`**: 우상단 성물 텍스트를 **3슬롯 비주얼 아이콘 박스**(장착 시 황금 프레임 점등 + 전용 아이콘)로 업그레이드.
- **`TreasureChestPopupView.cs`**: `PanelOrnateGold` 다이얼로그 + 3성·5성 잭팟 골든 플래시(`0.26s`) + 카드별 바운시 순차 팝업 + 쉬머.

### 4) 0-GC 오프스크린 방향 지시 화살표 (`OffscreenIndicatorOverlayView.cs`)
- `UiLayer.Hud` SafeArea(`subPriority = 35`), **6슬롯 프리워밍 풀** (힙 할당 0).
- 우선순위: 1) 보스(크림슨+해골+맥동) → 2) 도망치는 황금 고블린(황금+골드+맥동) → 3) 보물상자(황금+상자) → 4) 룰 브레이커 오브(시안+번개) → 5) 치유 성소/권능 첨탑/자석 오벨리스크.
- 화면 안 대상 자동 숨김, 화면 밖 대상 SafeArea 가장자리(여백 44px) 클램핑, 정수 미터 변경 시에만 `TMP_Text.SetText` 갱신.

### 5) 보스 등장 시네마틱 컷인 배너 & Zero-Blur 화면 전환 페이드
- **`BossIntroBannerView.cs`**: `UiLayer.Overlay` (`subPriority = 60`, `raycastTarget = false`), `BossSpawnedEvent` 구독 → 비차단 `1.35s` 슬래시 리본 + 상하 황금 라인 + 보스명 스윕 + `0.25s` 크림슨 에지 플래시, 종료 후 자동 비활성화(유휴 Overdraw 0).
- **`ScreenTransitionView.cs`**: `UiLayer.System` (`FullBleedRoot`, `subPriority = 90`, `raycastTarget = false`), 동기 상태 전이를 유지하면서 시각적으로 매끄러운 `PlayRevealFadeIn` 페이드 오픈 적용(허브→전투 포탈, Act 3/4 진입, 사이드스크롤 진입/복귀), 완료 후 자동 비활성화.

---

## 2. 성능 및 아키텍처 가드레일 체크
- [x] 전 `.cs` 파일 `<= 500`줄 (`InGameHudView.cs` 483줄, `HubSanctuaryController.cs` 481줄 무증가 유지)
- [x] Zero-Blur 100% 준수 (블러 컴포넌트/셰이더 0건)
- [x] 모든 신규 프로시저럴 텍스처 GPU-Only (`isReadable == false`, `mipmapCount == 1`)
- [x] 0-GC Update 및 유휴 컴포넌트/오브젝트 자동 비활성화 (Overdraw 0%)
- [x] View 계층 도메인 전투 로직 직접 호출 0건
