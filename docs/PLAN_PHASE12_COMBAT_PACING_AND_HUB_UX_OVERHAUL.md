# Phase 12 구현 계획서: 전투 페이싱·미사일 공방 개선 & 허브 GUI·차원문 즉시 출격 대격변

> 작성일: 2026-12-27 | 형님 승인 사양 반영 완료

## 1. 목표 요약
1. **2보스 전후 미사일·잡몹 폭주 완화 (초반 Phase 1 쾌적함 유지)**
   - 원거리 몬스터 시야 밖 무차별 사격 차단 (`11.5m`, 보스·박격포 `15.5m` 이내에서만 발사)
   - 원거리 몹 발사 주기 완화 (`DarkKnight 3.4s`, `Necromancer 3.2s`, `Barrage 엘리트 3.4s`)
   - 비-보스 잡몹 동시 탄막 Soft Cap (`18발`) + 글로벌 교대 발사 예산 (`0.22초`), 보스 탄막 우선권 100% 보존
   - `WavePressureBalancer`: 동시 원거리 잡몹 상한(Phase1: 5 / Phase2: 7 / Phase3: 8 / 보스전: 4) 및 6초 순환 방위 집중 공세 스폰(Escape Lane 보장)
   - `WavePacingDirector` (`Calm 0.55`, `SwarmRush 1.35`, `BossShowdown 0.28`) 및 Phase 2/3 스폰 커브/보스전 캡(`75마리`) 완화
2. **대시 탄막 돌파 + 원거리 발사 전조**
   - `DashConfigData` & `skill_configs.json`: 대시 2스택 (`MaxCharges = 2`), 쿨타임 `3.2초`, 무적 `0.30초`
   - 대시 이동 중 `1.85m` 반경 적 탄막 베어 소거 + 1발 이상 소거 시 대시 쿨다운 `0.8초` 환급 (0-GC)
   - 원거리 몬스터 발사 직전 `0.35초` 붉은 별빛 예고 반짝임(`MonsterRangedTelegraphVisual`, GPU-only Zero-Blur)
3. **허브(마을) 최상단 GUI & 전체 허브 UI 9-Slice 판타지 리뉴얼**
   - `HubUiSkinHelper`: GPU-only (`isReadable=false`) 9-Slice 4종 (`RoyalHeaderBanner`, `GemCapsuleFrame`, `CrystalPillButton`, `OrnateModalFrame`)
   - 좌상단 보석/코인 스프라이트 캡슐, 상단 중앙 리본 타이틀 + 클릭형 `[전장 ▾]`/`[선발 ▾]` 칩, 좌하단 미니멀 조작 힌트, 하단 퀵바 9-Slice 전면 교체
   - 모달 오픈 시 하단 `[E]` 프롬프트 자동 숨김으로 UI 겹침 0% 보장
4. **차원문 즉시 출격 UX & 선택 기능 3분할 재배치**
   - 북쪽 차원 전장 포탈 진입 / `[E]` / `빠른출격`: **항상 팝업 없이 즉시 출격!**
   - 선발 리더 + 시작 마법: **중앙 모닥불 `[E]`** 또는 상단 `[선발 ▾]` 칩 (`HubSquadLoadoutUiView`)
   - 출격 전장(Act 1~4/무한) + 재앙(0~10단): 상단 `[전장 ▾]` 칩 또는 포탈 앞 `[R]` 키 (`HubPortalGateUiView` 슬림화) + **포탈 오라 색상 실시간 동기화**
   - 개발자 모드 / 시작 Phase / 밸런스 샌드박스: `SettingsDialogUiView`의 `[개발자]` 탭 (Editor/Dev Build 전용)

## 2. 품질 및 성능 가드레일
- 전 `.cs` 파일 `<= 500줄`
- View 레이어 전투/상태 변이 누수 0건
- UI Blur 컴포넌트 0건, 모든 프로시저럴 텍스처 GPU 전용 (`Apply(false, true)`)
- Update/LateUpdate 0-GC 및 기존 Domain/View 테스트 100% 회귀 통과
