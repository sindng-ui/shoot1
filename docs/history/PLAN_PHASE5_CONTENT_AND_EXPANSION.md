# 🚀 Phase 5 구현 계획서: 차별화 콘텐츠 & Act 3~4 확장 (`v0.8.0` → `v0.9.0`)

> **작성 일자**: 2026-12-22  
> **기준 문서**: [`PLAN_MASTER_UPGRADE_ROADMAP.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_MASTER_UPGRADE_ROADMAP.md)  
> **대상 버전**: `v0.9.0` (`AppVersion.cs`, `ProjectSettings.asset` `bundleVersion: 0.9.0`, `AndroidBundleVersionCode: 3`)  
> **목표**: Act 1↔2 정식 캠페인 연결 및 Act 3~4 순차 확장, 3대 원소 반응 콤보 + 3영웅 공명 태그, 동료 탱/딜/서폿 역할 분담, 필드 인터랙션 오브젝트 4종, 결과창 딜 미터기(+MVP/칭호), 도전과제 15종 & 무한 모드 완성

---

## 🎯 핵심 목표 7대 기둥 + 보너스 업그레이드 3종

### 1. Act 1 ↔ Act 2 정식 연결 & 4-Act 캠페인 연속 출격
- `UnifiedSaveData` Schema v3 (`HighestClearedAct`, `Act1~4ClearCount`, `EndlessBest*`, `UnlockedAchievementIds`, `ClaimedAchievementIds`, 누적 통계) 및 v2→v3 베테랑 세이브 무손실 자동 마이그레이션.
- `GameSessionEntity` Act 3(`Act3Volcano`), Act 4(`Act4VoidCitadel`), 무한 모드(`EndlessSurvival`) 확장 및 `ResumeForNextAct(...)` 빌드 유지 연속 전이.
- 타이틀 화면 `MainMenuActSelectorHelper` (Act 1~4 + 무한 모드 + 도전과제 뱃지) 및 `StageVictoryUiView` "다음 막 연속 출격(빌드·레벨 유지)" 버튼.

### 2. 원소 반응 콤보 시스템 + 보너스 ① 공명 태그 콤보
- `ElementalReactionResolver` (Pure C#, 0-GC, 몬스터당 1.0s ICD) + `CombatHitResolver` 중앙 파이프라인 연동:
  - **융해 (Melt, 화염+빙결)**: +65% 증폭 피해 + 2.6m 수증기 열폭발 AoE + 3초 피격 취약(+15%).
  - **과부하 (Overload, 화염+전격)**: 0.85x 3.5m 대폭발 + 외곽 넉백 + 철갑 방패병 가드 파쇄(4초).
  - **초전도 (Superconduct, 빙결+전격)**: 0.55x 극저온 연쇄(최대 4마리 1.2s 동결/감전 전이) + 4초 피해 증폭(+25%).
- **보너스 ① 공명 태그 콤보**: 3초 태그 시너지 버프 중 원소 반응 발동 시 피해 ×1.35 + 리더 교대 쿨다운 즉시 1.0초 단축.
- `ElementalReactionVfxManagerView` (`PooledActiveList<T>` O(1) 풀) & `DamageColorPalette` 반응 전용 색상.

### 3. 동료 탱/딜/서폿 트라이니티 역할 분담
- `CompanionRole` (`Tank`/`Dps`/`Support`) + `CompanionRoleResolver`:
  - **전사(탱커)**: 8초 쿨 도발 함성(5.5m 3.5초 어그로 유인) + 5m 이내 리더 수호 방패막(-12% 피해).
  - **궁수(딜러)**: 6초 쿨 약점 표식(보스/고HP 우선 조준, 5초 파티 전체 피해 +25%) + HP 30% 이하 처형 사격(+40%).
  - **마법사(서폿)**: 9초 쿨 비전 가속 & 치유 파동(리더 8% 회복 + 4초 CDR +10% & 공격력 +15%) + 주변 적 오한/감전 각인 보조.
- `CompanionView` 전술 대사 말풍선 & `PartyHudView` 영웅 초상화 역할 뱃지(`탱`/`딜`/`서폿`).

### 4. 필드 인터랙션 오브젝트 4종
- `FieldObjectEntity` + `FieldObjectManager` (고정 16슬롯 0-GC 풀):
  1. **폭발 화약통**: 피격/대시 기폭 → 4.8m 대폭발 + 5초 화상 부여 + 인접 화약통 연쇄 기폭.
  2. **회복의 성소**: 1.5초 체류 → 파티 전원 35% 회복 + 쓰러진 동료 부활시간 8초 단축.
  3. **마력 증폭 토템**: 활성화 후 10초간 7m 오라(공격력 +30%, CDR +20%, 이속 +15%).
  4. **황금 자석 수정탑**: 활성화 시 보너스 골드 +80G + 화면 내 보석/경험치 진공 흡인.
- `FieldObjectSpriteHelper` + `FieldObjectManagerView` (O(1) 풀링, 원형 진행도 링).

### 5. 결과창 딜 미터기 + 보너스 ③ MVP & 플레이 스타일 칭호
- `DamageMeterTracker` (0-GC 사전 할당 슬롯): 스킬별 누적 피해/DPS/점유율/치명타, 영웅별 기여도, 원소 반응 통계, 최고 단타, MVP 영웅 및 자동 칭호(`원소 연금술사`, `폭발물 전문가`, `원정대 지휘관`, `치명타의 달인`, `무자비한 학살자`, `철벽의 수호자`).
- `DamageMeterPanelView` (Zero Blur, TMP SDF + 아이콘) — `StageVictoryUiView` & `GameOverResultUiView` 양쪽 `[요약]` / `[딜 미터기]` 탭 통합.

### 6. 도전과제 15종 & 무한 생존 모드
- `AchievementModels`/`AchievementRegistry`/`AchievementManager` (15종 마일스톤 + 골드/보석 보상, 1클릭 개별/전체 수령) + `AchievementToastView` + `AchievementDialogUiView`.
- `EndlessModeSimulation` + `EndlessModeController` + `EndlessHudView`: 30초 웨이브 상승, Act 1~4 혼합 몹, 60초 5대 보스 순환 러시, 최고 기록 및 신기록 뱃지.

### 7. Act 3 (화산 심연) & Act 4 (공허 성채) 확장 + 보너스 ② 전장 알림 배너
- 신규 몬스터 8종: Act 3 (`MagmaSlime`, `ObsidianGolem`, `CinderWyvern`, `BossIgnisLord`) + Act 4 (`VoidStalker`, `RiftWeaver`, `AbyssalKnight`, `BossOblivionEmperor`).
- `Act3VolcanoSimulation` (14초 주기 용암 분출 — 적 화상 역이용 + 이그니스 보스 50% 폭주) & `Act4VoidSimulation` (16초 주기 파괴 가능 공허 균열 — 파괴 시 태그-인 쿨 초기화 + 오블리비온 2페이즈 차원 붕괴).
- `Act3Act4MonsterSpriteHelper` + `Act3Act4CampaignController` + `BackgroundManager.SetBiomeTheme(GameAct)`.
- **보너스 ②**: `BattleBannerNotificationView` (비차단 0-GC 상단 SafeArea 시네마틱 1줄 전장 알림 배너).

---

## ✅ 완료 검증 기준
1. `scripts/ci_run_domain_tests.ps1`: 전 `.cs` <= 500줄, View 전투 누수 0, Blur UI 0 + Pure C# Domain NUnit 전체 PASS (290+ 케이스)
2. Unity `6000.7.1f1` EditMode Test Runner: 전체 Domain + View 테스트 100% ALL PASS (FAILED 0, SKIPPED 0) & `.meta` 0에러
3. 0-GC 핫패스 / O(1) 풀링 / 기존 Act 1·2·SideScroll·파티 스위칭 회귀 없음 확인
4. `APP_MAP.md` 및 서브맵 3종, `PLAN_MASTER_UPGRADE_ROADMAP.md`, `docs/TEST_RESULTS_PHASE5_CONTENT_AND_EXPANSION.txt` 동기화 완료
