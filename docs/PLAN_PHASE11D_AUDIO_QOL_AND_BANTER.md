# 🎧 Phase 11D 구현 계획서: 바이옴 앰비언스 버스·전용 BGM/SFX·오디오 덕킹·아군 스킬 VFX 투명도·9-Slice 설정창 & 3영웅 전투 밴터

- **작성일**: 2026-12-25
- **상태**: 구현 및 Unity 6 EditMode 전체 검증 완료 (**473/473 100% ALL PASS**)
- **목표**: 허브·Act 1~4 전장에 살아 숨 쉬는 앰비언스 사운드스케이프 버스와 누락된 허브/Act 3·4 전용 BGM 및 Phase 10/UI SFX를 완성하고, 후반 탄막 시인성을 극대화하는 **아군 전용 스킬 VFX 투명도(20%~100%)**·9-Slice 설정 UI·3영웅 개성 전투 밴터를 도입하여 Phase 11 전체 퀄리티 대격변을 완결한다.

---

## 1. 핵심 구현 항목

### 1) 도메인 오디오 이벤트·설정·3영웅 밴터 디렉터
- **`AudioEvents.cs`**:
  - `BgmTrackType` 3종 추가: `HubSanctuary`, `Act3Volcano`, `Act4Void`
  - `SoundEffectType` 6종 추가: `FeverActivate`, `RelicPickup`, `RuleBreakerTrigger`, `JackpotFanfare`, `ReactionBlast`, `UiPopupOpen`
- **`GameSettings.cs`**:
  - `AmbienceVolume` (`0.0 ~ 1.0`, 기본 `0.55f`), `SkillVfxOpacity` (`0.20 ~ 1.0`, 기본 `1.0f`), `CombatBanterEnabled` (`bool`, 기본 `true`) 영속화 및 `OnSettingsChanged` 즉시 전파.
- **`HeroBanterDirector.cs`** (`HappyShoot.Domain.Party`, Pure C# 0-GC):
  - 3영웅(마법사/전사/궁수) × 8대 전투 상황(`TagIn`, `BossSpawn`, `BossDefeat`, `FeverStart`, `ElementalReaction`, `LowHpWarning`, `JackpotLoot`, `BountyClear`) 50+종 개성 한국어 대사 풀 + 직전 대사 비연속 로테이션.
  - 전역 `7.5초` 및 카테고리별 `4~18초` 스팸 방지 쿨다운 (`BossSpawn`/`BossDefeat` 우선 바이패스), 저체력 경고 시 동료 영웅 우선 격려 발화, 원소 반응 시 동료 번갈아 호응.

### 2) 바이옴 앰비언스 버스·멀티보이스 신디사이저·동적 덕킹
- **`Phase11DAudioSynthHelper.cs`**:
  - 전용 BGM 3종(`HubSanctuary` 펜타토닉 하프/패드, `Act3Volcano` 프리지안 도미넌트 화산 행진, `Act4Void` 리디안 코스믹 아르페지오) + Phase 10/UI SFX 6종 + 심리스 루핑 바이옴 앰비언스 5종(허브 하늘바람·풍경 / Act 1 숲바람 / Act 2 요새 협곡·횃불 / Act 3 용암 저주파 / Act 4 공허 공명) 결정론적 합성.
- **`BiomeAmbiencePlayer.cs`**:
  - 듀얼 `AudioSource` Equal-Power 크로스페이드(0-GC), `GameSettings.AmbienceVolume`·`IsMuted`·상태/덕킹 배율 실시간 반영, `BackgroundManager.SetBiomeTheme` 연동으로 무한 모드 2웨이브 바이옴 순환 자동 동기화, `OnDestroy` 안전 리소스 해제.
- **`Phase11DAudioCoordinator.cs`** & **`SoundManagerView.cs`**:
  - `GameModeChangedEvent`(허브 BGM/앰비언스 자동 전환), `FeverStateChangedEvent`, `RelicAcquiredEvent`, `RuleBreakerActivatedEvent`, `ProjectileReflectedEvent`, `ElementalReactionTriggeredEvent`, `TreasureChestOpenedEvent`(3·5성 잭팟), `BountyCompletedEvent` 전용 SFX 자동 재생.
  - 보스 등장·각성 피버·잭팟 상자 시 **임팩트 오디오 덕킹(`0.75~0.85s`, 45~48% 감쇄 후 복귀)** 적용.
  - `Act3Act4CampaignController`: Act 3 → `BgmTrackType.Act3Volcano`, Act 4 → `BgmTrackType.Act4Void` 정식 배선.

### 3) 아군 전용 스킬 VFX 투명도 & 9-Slice 환경설정 창 리팩토링
- **`SkillVfxOpacityHelper.cs`**: `GameSettings.SkillVfxOpacity` (`20%~100%`) 0-GC 승산 헬퍼.
  - **적용(아군 대형 VFX 8종)**: `BlizzardManagerView`, `GlacialCataclysmManagerView`, `FireballSkillManagerView`, `MagicSkillManagerView`, `MeteorStrikeManagerView`, `WhirlwindManagerView`, `ArrowRainManagerView`, `ElementalReactionVfxManagerView`
  - **100% 선명 유지(적 위협)**: `EnemyProjectileManagerView`, `BossHazardZoneManagerView`, `BossLaserBeamManagerView`, `AttackTelegraphManagerView`
- **`SettingsDialogUiBuilder.cs` & `SettingsDialogUiView.cs`**:
  - 9-Slice `PanelSlate` / `ButtonBevel` + 스프링 팝인 + `UiPopupOpen` SFX 적용 및 500줄 이하 모듈화.
  - 사운드 탭 `환경음 (Ambience)` 슬라이더, 디스플레이 탭 `아군 스킬 투명도 (Skill VFX)` 토글(20%~100%), 게임플레이 탭 `3영웅 전투 대사 (Banter)` ON/OFF 추가.

### 4) 3영웅 전투 밴터 프레젠터 (`HeroCombatBanterController.cs`)
- `PlayerView` 리더 전용 `CompanionSpeechBubbleView` + `CompanionView.ShowBanter` 재사용(클래스별 시안/앰버골드/에메랄드 컬러), 허브·사이드스크롤·비전투 상태 자동 억제, `GameBootstrapUiFactory` 자동 배선.

---

## 2. 성능 및 가드레일 점검
- [x] 전 `.cs` 파일 `<= 500`줄 (`SoundManagerView.cs` 482줄, `SettingsDialogUiView.cs` 381줄, `HubSanctuaryController.cs` 481줄 유지)
- [x] Zero-Blur 100% 준수, 0-GC 핫패스, 프로시저럴 `AudioClip` `OnDestroy` 전량 해제 (`Destroy`/`DestroyImmediate` 모드 안전 분기)
- [x] 적 탄막/보스 장판 100% 시인성 보존, 기존 461개 테스트 무회귀 통과
