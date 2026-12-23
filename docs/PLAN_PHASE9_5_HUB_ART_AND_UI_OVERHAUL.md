# 🎨 Phase 9.5 구현 계획서: 경계의 세계수 섬 비주얼 · UI 대격변 (시안 C 95%+ 재현)

> **작성일**: 2026-12-23  
> **목표**: Phase 9 프로시저럴 도형 아트를 **시안 C 원화급 고해상도 2.5D 픽셀아트 투명 PNG 에셋 9종**으로 전면 교체하고, 심우주 셰이더 별빛 번짐·HUD 잘림·월드 라벨 겹침·훈련장 거대 골렘 문제를 한 번에 완전히 해결합니다.

---

## 1. 스크린샷 진단 결과 (6대 문제점)

1. **프로시저럴 도형 아트의 한계**: 코드 `FillRect`/`FillEllipse` 기반 체커보드 절벽, 각진 회색 대장간, 단순 원 나무, 섬 위에 납작하게 얹힌 직사각형 다리가 시안 C 원화와 큰 괴리를 유발.
2. **심우주 셰이더 별 번짐**: [HubCosmicVoid.shader](file:///k:/unityprojects/shoot1/shoot1/Assets/Resources/Shaders/HubCosmicVoid.shader)의 별 반경이 과도하게 커서 선명한 별빛 대신 흐릿한 흰 솜뭉치처럼 표시됨.
3. **HUD 상단·좌측·우측 잘림(클리핑)**: [HubSanctuaryHudView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubSanctuaryHudView.cs)가 `UiLayer.Hud`에 장착되어 전투 HUD 배율(`InGameHudView.ApplyUiScale` → `SetHudMasterScale`)의 영향을 받아 화면 밖으로 잘림.
4. **월드 라벨 & `!` 배지 겹침**: 건물 지붕·상단 배너·훈련장 몹과 시설 텍스트/알림 배지가 겹쳐 시인성 저하.
5. **훈련장 거대 돌 골렘 겹침**: `MonsterType.Golem` 기본 스프라이트 2마리가 남동쪽 섬의 `확장 성역 석단`을 덮어버림.
6. **카메라 프레이밍 여백 부족**: 북쪽 포탈이 상단 타이틀 배너 바로 아래에 밀착되어 답답함.

---

## 2. Phase 9.5 상세 개선 계획

### 2.1 시안 C 고해상도 픽셀아트 투명 PNG 에셋 파이프라인 (`Assets/Resources/Hub/`)
- **생성 & 투명화 파이프라인**:
  - `image-generator`로 시안 C 화풍(16/32-bit 치비 판타지 픽셀아트, 따뜻한 빛·깊은 외곽선)에 맞춘 **9종 고해상도 원화**를 순수 마젠타(`#FF00FF`) 단색 배경 위에 순차 생성.
  - PowerShell + .NET `System.Drawing` (`scripts/process_hub_sprites.ps1`)으로 **외곽 BFS 플러드필 크로마키 제거 + 경계 색번짐(Despill) 제거 + 타이트 알파 크롭 + RGBA32 PNG 저장** 후 전량 육안 검수!
  - Unity 텍스처 임포트 설정(`isReadable: 0`, `mipMapMode: 0`, GPU 전용, Zero-Blur) 적용. 기존 프로시저럴 팩토리는 안전 폴백으로 유지.

| 에셋 파일 (`Assets/Resources/Hub/`) | 구성 및 역할 |
| :--- | :--- |
| `hub_sanctuary_terrain.png` | 캐릭터·건물·나무·UI가 없는 **깨끗한 시안 C 부유 숲 본섬 + 자연스러운 암석 절벽 + 원형 돌광장 + 돌길 + 아치형 빛나는 별빛 석교 2개 + 북동/남동 위성섬** 통합 투명 지형 (체커보드·다리 이음새 0%, 바깥 투명 공간으로 심우주 셰이더 완벽 투과) |
| `hub_magic_forge.png` | 시안 C 원화급 목조·석조 마법 대장간 (굴뚝, 주황 화로, 철제 모루, 무기 거치대) |
| `hub_expedition_wagon.png` | 천막 보급 마차, 나무 상자, 열린 황금 보물상자, 따뜻한 랜턴 |
| `hub_constellation_altar.png` | 계단식 고대 석단, 빛나는 시안 룬, 황금 천구의(Armillary Sphere), 쌍둥이 수정 기둥 |
| `hub_spirit_tree.png` | 청록·에메랄드 발광 잎사귀와 황금 별꽃이 핀 정령 나무 |
| `hub_trophy_board.png` | 황금 문장과 양피지가 걸린 모험가 길드 도전과제 게시판 |
| `hub_campfire.png` | 원형 돌 화덕 + 장작 + 따뜻한 황금빛 모닥불 |
| `hub_training_dummy.png` | 귀여운 짚단 훈련 허수아비 & 과녁 (훈련장 소품 + **실제 타격 가능한 훈련 허수아비 2기의 외형 오버라이드**로 거대 회색 골렘 완전 교체) |
| `hub_expansion_pedestal.png` | 이끼 낀 팔각형 고대 룬 확장 석단 |

### 2.2 심우주 셰이더 업그레이드 ([HubCosmicVoid.shader](file:///k:/unityprojects/shoot1/shoot1/Assets/Resources/Shaders/HubCosmicVoid.shader))
- 흐릿한 대형 원형 별 제거 → **초정밀 1~2px 핀포인트 별빛** 3층 패럴랙스 레이어 + 희귀 밝은 별에만 날카로운 소형 십자 광채 + 깊고 풍부한 보라·남색·청록 성운 띠로 리뉴얼 (URP 2D HLSL, Zero-Blur, 1 DrawCall 유지).

### 2.3 HUD 클리핑 완전 해결 & 월드 라벨/훈련장/카메라 정돈
1. **[HubSanctuaryHudView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubSanctuaryHudView.cs) 레이어 변경**:
   - `UiLayer.Hud` → **`UiLayer.Popup` (`subPriority: 5`, `1920x1080` 고정 SafeArea, 전투 `HudMasterScale` 영향 0%)**로 이동하여 상단 배너·좌상단 지갑·우하단 7버튼 퀵바 잘림을 100% 해결.
   - 기존 시설 모달(`subPriority 45~92`)보다 아래에 위치하므로 모달 Z-Order 충돌 0건.
2. **[HubInteractableView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubInteractableView.cs) 라벨 & 배지 리디자인**:
   - 각 시설 발밑/지붕 위 여유 위치에 **반투명 어두운 라운드 필(Pill) 배경** + 컴팩트 폰트 적용.
   - 평소에는 시설명만 깔끔하게 노출하고 **플레이어가 접근(하이라이트)했을 때만 부제목 표시**하여 화면 글자 겹침 60% 이상 축소.
   - `!` 알림 배지를 라벨 우측 상단 또는 지붕 옆에 작고 깔끔하게 정돈.
3. **훈련장 허수아비 외형 오버라이드 & 좌표 분리**:
   - `MonsterView`에 커스텀 스프라이트 오버라이드(`SetCustomSpriteOverride(Sprite)`)를 추가해 `MonsterSpawnerView.SpawnStaticHubDummy`에서 거대 돌 골렘 대신 `hub_training_dummy.png` 짚단 허수아비를 렌더링!
   - 남동쪽 섬 상단에 허수아비 2기, 하단에 `확장 성역 석단`을 깔끔하게 분리 배치.
4. **지형 PNG ↔ `HubWalkableRegion` / 시설 좌표 1:1 정밀 동기화**:
   - `hub_sanctuary_terrain.png` 생성 직후 이미지를 직접 판독해 본섬·2개 아치 다리·2개 위성섬·8개 시설 좌표를 픽셀 단위로 정확히 일치시킴.
   - [HubSanctuaryController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Hub/HubSanctuaryController.cs) 진입 시 허브 전용 카메라 프레이밍(`TargetOrthoSize = 9.4f`, 출격 시 `9.0f` 복원)으로 북쪽 포탈과 상단 배너 사이 충분한 여백 확보.

---

## 3. 성능 · 테스트 · 문서 검증 계획

- **정적 가드레일 & Pure C# Domain CI**: `pwsh -File scripts/ci_run_domain_tests.ps1` (전 `.cs` <= 500줄, View 전투 누수 0, UI Blur 0, Domain 전체 PASS).
- **Unity `6000.7.1f1` EditMode 전체 테스트**: 409+ ALL PASS + `Resources/Hub/*.png` 9종 로드 및 GPU 전용(`isReadable == false`) 테스트 보강 → `docs/TEST_RESULTS_PHASE9_5_HUB_VISUAL_OVERHAUL.txt` 기록.
- **문서 갱신**: 완료 후 [APP_MAP.md](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) 및 `docs/app_map/` 서브 문서 3종 업데이트.
