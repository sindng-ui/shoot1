# 📱 HappyShoot Phase 3 — UI/UX & 모바일 완전 대응 구현 계획서 (`v0.6.0` ➔ `v0.7.0`)

> **작성 일자**: 2026-12-20  
> **대상 버전**: `v0.7.0` (Phase 3 완료)  
> **선행 조건**: Phase 0 (`v0.4.0`), Phase 1 (`v0.5.0`), Phase 2 (`v0.6.0`) 완료  
> **성능 & 모바일 가드레일**: **Zero Blur UI** · **0-GC `Update()`** · **O(1) 조회** · **URP Unlit / HDR OFF 유지** · **전 파일 900줄 미만**

---

## 🎯 핵심 목표 (6대 핵심 기둥 + 3대 승인 보너스)

1. **TextMeshPro + 번들 한국어 SDF 폰트 (OS 폰트 의존성 0)**
   - `Pretendard-Bold.ttf` / `Pretendard-ExtraBold.ttf` (SIL OFL 1.1 정적 폰트) 번들링 (`NotoSansKR-VF` 가변 폰트의 Thin `usWeightClass=100` 함정 회피).
   - `HappyShootKR_SDF.asset` (1024×1024 Dynamic Multi-Atlas SDF, 642 글리프 사전 워밍) + 공유 1-Pass 아웃라인/언더레이 머티리얼 `HappyShootKR_SDF_Outline.mat` + `HappyShootDamage_SDF.asset` (512×512, 84 글리프) 베이크.
   - `UI.Text` / `TextMesh` / `CreateDynamicFontFromOSFont` / `LegacyRuntime.ttf` 전면 제거 (`HappyShoot.View` 30+ UI/월드 텍스트 파일 TMP 전면 이관).
2. **이모지 ➔ 판타지 스프라이트 아이콘 완전 전환 (52종)**
   - `Phase3UiIconGenerator.cs`로 결정론적 52종 64×64 판타지 UI 아이콘 PNG + 512×512 스프라이트 시트 생성.
   - `Atlas_UiIcons.spriteatlasv2` + `UiIconCatalog.asset` (`UiIconProvider` 단독 `Image` O(1) 캐시) 및 `HappyShootIcons_SpriteAsset.asset` (`TMP_SpriteAsset` 1-드로우콜 인라인 `<sprite name="...">`) 이중 베이크.
   - 프로덕션 UI 및 `HappyShoot.Domain` 렌더링 문자열 Raw Unicode 이모지 **0건** 달성 (`UiIconRichText` 메모이제이션 포매터).
3. **4계층 마스터 `ScreenSpaceOverlay` Canvas 통합 (`UiCanvasManager`)**
   - 16개 이상 난립하던 개별 오버레이 Canvas를 단 **4계층**으로 통합 (`Hud=10`, `Popup=100`, `Overlay=200`, `System=300` [GraphicRaycaster 미부착]).
   - `FullBleedRoot`(배경·비네트·터치존)와 `SafeAreaRoot`(대화형 HUD/팝업) 엄격 분리 및 우선순위(`Mount(..., priority)`) 정렬 보장.
4. **`Screen.safeArea` 전 화면 적용 (Zero Blur UI)**
   - `SafeAreaCalculator` (Pure C# Domain) + `SafeAreaFitter` (0-GC 해상도/오리엔테이션/프리셋 변경 감지).
   - 노치/펀치홀/하단 제스처 바 회피 자동 적용.
5. **무손실 다중 레벨업 큐 (`LevelUpQueue`)**
   - `LevelUpQueue` (Domain, 사전 할당 FIFO) + `LevelUpUiView` 연동: 동시 다중 레벨업 시 단 1레벨도 유실 없이 순차 표시.
   - 상단 남은 레벨업 뱃지 (`대기 +N`), `chest_popup` 활성 중 자동 지연(Deferral), 카드 0.15초 키 디바운스, 연속 팝업 시 언포즈 깜빡임 없는 매끄러운 전환.
6. **비차단 30초 4단계 온보딩 튜토리얼**
   - `OnboardingTutorialTracker` (Domain, 4단계: 이동 ➔ 대시 ➔ 리더 교대 ➔ 전술 전환, 일시정지 중 타이머 정지, 액션 달성 즉시 진행 / 자동 30초 완주 / 건너뛰기 / 초기화).
   - `OnboardingTutorialUiView` (Layer 2 Overlay 상단 비차단 카드, 0-GC) + `UnifiedSaveData.TutorialCompleted` 영속화 + 베테랑 세이브(`ClearCount >= 1 || TotalRunsPlayed >= 2`) 자동 완료 스킵.
7. **승인 보너스 3종**
   - **보너스 ①**: `InputDevicePromptHelper` — PC(키보드/마우스) ↔ 모바일(터치) 자동 감지 및 HUD·튜토리얼·레벨업·전술·보물상자 입력 힌트 실시간 전환.
   - **보너스 ②**: 에디터/개발 빌드 전용 SafeArea 노치 시뮬레이터 (`SafeAreaSimPreset`: None / iPhone Notch / Galaxy PunchHole) + Layer 3 System 2px 시안 가이드 프레임 (Zero Blur).
   - **보너스 ③**: 환경설정 `"튜토리얼 다시 보기"` 리셋 버튼 + 모바일 엄지 친화 48dp+ 터치 타겟(`MobilePauseButton` 68×68, `PartyHudView` 슬롯 96×74, `CompanionTacticsButton` 88×88, 모달 닫기 ≥52×50).

---

## 🛠️ 단계별 구현 내역 (완료)

| 단계 | 작업 내용 | 상태 |
| :---: | :--- | :---: |
| **Step 3-1** | `Pretendard-Bold/ExtraBold.ttf` 번들링, `Unity.TextMeshPro` asmdef 연동, `UiIconCatalogAsset`/`UiIconProvider`/`UiIconRichText`/`UiTextFactory`/`InputDevicePromptHelper`, `FontHelper`/`DamageFontHelper` TMP 업그레이드, `Phase3UiIconGenerator` & `Phase3UiAssetPipelineTool` 구축 | **완료** |
| **Step 3-2** | `AppVersion v0.7.0`, Pure C# Domain `SafeAreaCalculator`, `LevelUpQueue`, `OnboardingTutorialTracker`, `UnifiedSaveData.TutorialCompleted` & `UnifiedSaveManager` 베테랑 스킵/리셋, `SkillRewardManager` 이모지 정리 | **완료** |
| **Step 3-3** | `SafeAreaFitter` (0-GC), `UiCanvasManager` (4계층 Master Overlay Canvas + 노치 시뮬레이터 가이드) | **완료** |
| **Step 3-4** | Layer 0 HUD / World-Space TMP / Layer 1 Popups / Layer 2 Overlays & Sandbox / Layer 3 System (`AimReticleView`) 30+ View 파일 TMP·4계층 Canvas·SafeArea·아이콘·터치 타겟 전면 이관 | **완료** |
| **Step 3-5 & 3-6** | `PlayerDashController.OnDashed`, `OnboardingTutorialUiView`, `GameBootstrap` 마스터 배선 (`UiCanvasManager`, FullBleed/SafeArea 분리, 튜토리얼 리셋 콜백, 샌드박스 스킵) | **완료** |
| **Step 3-7** | Unity `6000.7.1f1` 2-패스 애셋 베이크(`-importPackage` TMP Essentials ➔ `BuildAll`), 클린 배치모드 컴파일 & `.meta` 0오류 검증, Roslyn 4타겟 0에러, NUnit 43파일 234케이스 검증 (`Phase3UiUxAndMobileTests` 16/16 PASS, 회귀 0건), 정적 성능·위생 감사 | **완료** |
| **Step 3-8** | `PLAN_PHASE3_UI_UX_AND_MOBILE.md`, `TEST_RESULTS_PHASE3_UI_UX_AND_MOBILE.txt`, `PLAN_MASTER_UPGRADE_ROADMAP.md`, `APP_MAP.md` 및 3대 서브맵 갱신 | **완료** |
