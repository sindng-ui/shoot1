# 🔥 Phase 11B 구현 계획서: Act 3~4 몬스터·필드 오브젝트 원화급 통일 & 전투 기믹 VFX 대격변

> **작성일**: 2026-12-25  
> **목표**: Phase 11A로 전장 배경이 시안 C 원화급으로 올라온 만큼, 전장 위에서 싸우는 **Act 3~4 몬스터·보스 8종, 필드 오브젝트 4종, 6대 룰 브레이커 오브·방패·블랙홀, Act 3/4 용암·공허 균열, 원소 반응 3종, 엘리트 수식어 4종 오라, 전장 날씨·피버 분위기**를 모두 원화급 2.5D 픽셀아트 & Zero-Blur 0-GC 시그니처 VFX로 업그레이드합니다.

---

## 1. 신규 시안 C 고해상도 PNG 20종 (전량 GPU 전용 `isReadable=false`)
- **Act 3~4 몬스터 & 보스 8종** (`Assets/Resources/Monsters/Act34/`): `mob_magma_slime`, `mob_obsidian_golem`, `mob_cinder_wyvern`, `boss_ignis_lord`, `mob_void_stalker`, `mob_rift_weaver`, `mob_abyssal_knight`, `boss_oblivion_emperor`
- **필드 인터랙션 오브젝트 4종** (`Assets/Resources/World/FieldObjects/`): `field_explosive_barrel`, `field_healing_shrine`, `field_power_pylon`, `field_magnet_obelisk`
- **룰 브레이커 & 특수 기믹 VFX 8종** (`Assets/Resources/Vfx/Phase11B/`): `orb_mirror_prism`, `orb_overdrive_core`, `orb_chrono_hourglass`, `orb_singularity_vortex`, `orb_cursed_shrine`, `vfx_mirror_shield_ring`, `vfx_void_rift_portal`, `vfx_magma_pool_surface`

---

## 2. 핵심 시스템 구현 & 버그 수정
1. **`Phase11BArtLoader.cs`**: 20종 PNG 0-GC 정적 캐시 로더 (정규화 PPU 적용으로 기존 히트박스/그림자 1:1 호환 + 프로시저럴 폴백 보장).
2. **엘리트 수식어 1프레임 틴트 소실 버그 수정 + 지연 오라 (`MonsterView.cs`, `MonsterEliteAffixVisual.cs`)**: `Bind()`에서 `_originalColor` 동기화 수정 + 일반 몹 0-오버헤드 지연 생성 오라 링·황금 왕관·공전 구체(`Molten`/`Splitter`/`Barrage`/`Gilded`/보물 고블린) 적용.
3. **Zero-Blur 전장 무드 비네트 (`BattleMoodVignetteView.cs`)**: Nested Sub-Canvas + 유휴 `enabled=false` (0% Overdraw) — 혈월(`BloodMoon`), 유성우(`MeteorShower`), 시간 정지(`ChronoStasis`), 과충전(`OverdriveFrenzy`), 각성 피버(`Fever` + 코너 스피드라인 + 카메라 줌 펀치).
4. **룰 브레이커·낙하 유성우·Act 3/4 장판 (`BattleEventVisualHelper.cs`, `BattleEventManagerView.cs`, `Act3Act4CampaignController.cs`)**: `WhiteSprite` 네모 제거, 육각 프리즘 방패, 2중 역회전 블랙홀, 4슬롯 사선 낙하 화염 유성, 용암 웅덩이·공허 균열 원화 스프라이트 적용.
5. **원소 반응 3종 시그니처 VFX (`ElementalReactionSpriteFactory.cs`, `ElementalReactionVfxManagerView.cs`)**: 24슬롯 0-GC 풀 내 융해(증기 링+상승 퍼프 4), 과부하(8각 폭발 스타+사방 스파크 4), 초전도(6각 서리 결정+전격 아크 4) 완전 분화.
6. **보너스 위생 수정 (`AscensionContract.cs`)**: `GetMetaUpgradeCap` 정수 백분율 연산 전환으로 Unity Mono/.NET 9 반올림 불일치 제거 → EditMode 100% ALL PASS 달성.

---

## 3. 검증 계획
- `Phase11BArtAndVfxViewTests.cs` (6종) + `scripts/ci_run_domain_tests.ps1` + Unity `6000.7.1f1` EditMode 전체 테스트 러너
- `docs/TEST_RESULTS_PHASE11B_ART_AND_VFX.txt` 기록 및 `APP_MAP.md` / `docs/app_map/` 3종 동기화
