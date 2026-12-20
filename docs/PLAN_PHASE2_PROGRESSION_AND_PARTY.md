# ⚔️ Phase 2 구현 계획 및 완료 보고서: 성장·밸런스·경제 & 3영웅 리더 스위칭

> **작성 일자**: 2026-12-20  
> **대상 버전**: `v0.5.0` ➔ `v0.6.0`  
> **원칙**: PC-First / Mobile-Ready 4대 가드레일(0-GC, O(1), URP Unlit + HDR OFF, No-Blur), 900줄 초과 파일 0개, 기존 테스트 리그레션 0건, **보너스 제안 3종(① 메인 메뉴 공용강화 `MetaShopUiView` 부활 + 단일 골드 지갑, ② 메인 메뉴 시작 리더 선택 + Act 2 3영웅 즉시 스위칭, ③ 태그-인 3초 시너지 버프)** 전원 포함 완료.

---

## 세부 구현 항목 (Step 2-1 ~ Step 2-7)

### Step 2-1. 통합 세이브 매니저 (`UnifiedSaveManager` + `FileUnifiedSaveStorage`)
- **도메인 통합 세이브 모델 (`Assets/src/HappyShoot.Domain/Save/`)**:
  - `UnifiedSaveData.cs` (Schema `v2`): 스킬트리(`SkillTreeSaveData`), 마법 대장간(`ForgeSaveData`), 공용 메타 강화(`MetaUpgradeSaveData` + `JsonUtility` 호환용 `SerializableDict MetaUpgradeLevels` 미러), 영구 골드 단일 지갑, 해금 히어로/클리어 카운트 통합 관리.
  - `IUnifiedSaveStorage.cs` & `MemoryUnifiedSaveStorage`: 순수 C# 단위 테스트용 무의존 스토리지 추상화.
  - `UnifiedSaveManager.cs`: `SkillTreeManager`·`MetaShopManager` 단일 골드 지갑 동기화 어댑터, `CreateForgeSaveCallback()`, `MigrateFromLegacy()` (구 `frost_nova` 슬롯 ➔ `blizzard` 자동 이관 포함), `ResetAllProgression()`.
- **원자적 파일 저장소 (`Assets/src/HappyShoot.View/Save/FileUnifiedSaveStorage.cs`)**:
  - `Application.persistentDataPath/happyshoot_save.json` 기반 `.tmp ➔ .bak ➔ replace` 원자적 덮어쓰기 및 파일 손상 시 `.bak` 자동 복구.
  - 최초 실행 시 기존 `PlayerPrefs` 기반 3종 레거시 세이브(`SkillTree`, `Forge`, `MetaShop`) 자동 마이그레이션.

### Step 2-2. 원소 각성 36노드 & 3클래스 54노드 성좌 스킬트리 부활
- **54노드 성좌 확장 (`SkillTreeRegistry.cs`, `SkillTreeApplier.cs`, `SkillTreeManager.cs`)**:
  - 마법사(18) + 전사(18) + 궁수(18) = **총 54노드** 정식 등록 및 골드 비용 재밸런싱(코어 150~500G, 원소 분기 300~1,500G).
  - 공격 속도(`AttackSpeed`) 및 전사 번개 각성(`LightningThunderStrike` +20% 공속)을 `CooldownReduction` 파이프라인에 반영.
- **0-GC 원소 각성 프로세서 (`ElementalAwakeningProcessor.cs`, `MonsterEntity.cs`, `MonsterEvents.cs`)**:
  - 마법사 12종·전사 12종·궁수 12종 **총 36개 원소 각성 노드 효과**를 0-GC 순수 도메인 프로세서로 완전 구현.
  - `MonsterEntity`에 완전 동결(`FreezeTimer`, `IsFrozen`, `ApplyFreeze` 보스 40% 감쇄 + `MonsterThawedEvent` 발행) 및 감전 피해 증폭(`ShockDamageAmplify`) 추가, `MonsterDiedEvent`에 사망 시 상태이상 플래그(`wasBurning`/`wasChilled`/`wasShocked`) 확장.
  - `ComputeBurnDot` / `ComputeShockDot` 중앙화로 `passive_ignition` / `passive_overcharge`(+15%/lv) 및 화염/전격 각성 보너스 일관 적용.
- **3클래스 성좌 UI & 교환소 (`SkillTreeLayoutHelper.cs`, `SkillTreeUiView.cs`, `SkillTreeExchangePopupView.cs`)**:
  - 3클래스 궤도형 코어 좌표 비겹침 레이아웃 및 상단 클래스 탭(마법사/전사/궁수) 전환 지원.
  - **골드➔보석 교환(200G/보석, x1/x5)** + **2:1 보석 상호 교환** 통합 팝업(No-Blur).

### Step 2-3. 룬 12종 완전 구현 + 레벨 상한(`Lv.10`) + 진화 승계
- **룬 상한 & 안전 클램핑 (`RuneDefinition.cs`, `RuneManager.cs`)**:
  - `DefaultMaxLevel = 10` 상한 도입 및 `IsMaxLevel` 체크, 배율 안전 클램프(`cd >= 0.25x`, `dmg <= 3.0x`, `area <= 2.5x`).
  - 진화 스킬➔기본 스킬 룬 폴백 매핑 및 공명(Resonance) 룬 쿨다운 감소 연동.
- **진화 룬 자동 승계 (`SkillEvolutionManager.cs`)**:
  - 무기 진화 시 기존 기본 스킬에 각인된 `oldSkill.Rune`을 `evolvedSkill.Rune`으로 무손실 승계.
- **중앙 전투 타격 파이프라인 (`CombatHitResolver.cs`, `ProjectileEntity.cs`, `ProjectileManager.cs`)**:
  - 0-GC 중앙 타격 처리기: 크리티컬 롤링, 관통(`Pierce`) 룬 전방 방패 무시, 흡혈(`Leech`, 초당 최대체력 15% 캡), 연쇄(`Chain`), 처치 폭발(`Detonate`), 원소 각성 훅, 무한 재귀 차단(`isBonusProc`).
  - 도메인 20종 스킬 이펙트 + View 지연 타격 매니저 6종(`Fireball`, `MeteorStrike`, `Blizzard`, `GlacialCataclysm` 거대 빙하창 동결 포함, `ArrowRain`, `WindGlaive`) 전면 연동.
- **대장간 UI 확장 (`RuneInscriptionTabView.cs`, `MagicForgeUiView.cs`)**:
  - 3클래스 무기 탭 전환, `frost_nova` ➔ `blizzard` 마이그레이션, `Lv.X/10 MAX` 표시 및 하단 교환소 버튼 직통 연동.

### Step 2-4. 실시간 3영웅 리더 스위칭 + 태그-인 스킬 + 마법사 AI 동료 + 보너스 시너지
- **원정대 파티 도메인 (`ExpeditionParty.cs`, `PartyEvents.cs`, `PlayerEntity.cs`)**:
  - 3영웅(마법사/전사/궁수) 영속 `PlayerEntity` 슬롯 관리, 리더 교체 쿨다운 2.5초, 태그-인 시그니처 스킬(6초 쿨다운) 자동 발동.
  - **보너스 #3 (3초 태그 시너지 버프)**: 마법사 태그-인 시 `CDR +20%`, 전사 `방어력 +15`, 궁수 `이속 +25% & 치명타 +15%`.
  - 오프필드 동료 초당 2.5% HP 자연 회복, 전투불능 시 20초 부활 타이머, 리더 KO 시 생존 영웅 자동 긴급 교대, 3인 전멸 시에만 `PlayerDiedEvent` 단일 발행.
  - 공용 패시브 전 멤버 동기화(`SyncSharedPassiveToAll`) 및 파티 전원 회복(`HealAllMembers`).
- **마법사 AI 동료 추가 (`CompanionEntity.cs`, `CompanionView.cs`, `CompanionSkillExecutor.cs`, `CompanionManagerView.cs`)**:
  - `CompanionType.Wizard` 및 `WizardSkillPool` 추가, `SyncSkillsFromPlayer` 실시간 동기화.
  - 전사/궁수가 리더일 때 마법사가 AI 호위 동료로 합류하며, `RailShooterEscapeController` 마차 탑승 시 마법사 마운트 락 유지.
- **입력 & HUD (`PartySwitchController.cs`, `PartyHudView.cs`, `PlayerView.cs`)**:
  - New Input System `1`/`2`/`3`/`Tab` + 게임패드 `LB`/`RB` 전환 및 일시정지·횡스크롤·마차탈출 가드.
  - 모바일/PC 겸용 클릭·터치 3영웅 초상화 바(No-Blur, 0-GC) + 태그-인 배너 연출.

### Step 2-5. 패시브 풀/슬롯 리밸런싱 + 골드 소비처 + 보너스 #1·#2 메인 메뉴 연동
- **패시브 6슬롯 상한 & 진화 시너지 가중치 (`SkillRewardManager.cs`, `InGameHudBuilder.cs`, `InGameHudView.cs`)**:
  - 패시브 보유 상한 6슬롯(`MaxPassiveSlots = 6`) 정식 도입, 보유 무기와 진화 시너지가 있는 패시브 출현 가중치 **2.5배** 상향.
  - 풀빌드(모든 슬롯 만렙) 도달 시 `RewardCategory.ConsumableBonus`(파티 회복/보너스 골드) 폴백 보상 제공.
  - HUD 패시브 라벨 오류(`passive_ring`/`passive_ignition`/`passive_overcharge`) 교정.
- **인런 & 메타 골드 소비처 (`LevelUpUiView.cs`, `GameSessionEntity.cs`, `SkillTreeExchangePopupView.cs`, `StageVictoryUiView.cs`)**:
  - 레벨업 카드 선택 화면 **골드 리롤(50 / 100 / 150G, 회당 최대 3회, 단축키 `[R]`)** 추가.
  - 메타 골드 ➔ 보석 교환(200G/보석) 연동 및 `StageVictoryUiView` 단일 지갑 중복 적립 방지.
- **보너스 #1 & #2 (`CharacterSelectUiView.cs`, `CompanionSelectPreviewHelper.cs`, `ExpeditionPartyBuilder.cs`, `GameBootstrap.cs`)**:
  - **보너스 #1**: 메인 메뉴 `"🏛️ 원정대 공용강화"` 버튼으로 `MetaShopUiView` 정식 부활(단일 골드 지갑 연동).
  - **보너스 #2**: 메인 메뉴 원정대 카드 클릭으로 해금된 시작 리더(마법사/전사/궁수) 선택 가능 + Act 2 요새 수호 시 3영웅 즉시 출격·스위칭 개방.

### Step 2-6 ~ 2-7. 전수 컴파일·테스트 검증 · 문서 동기화 & 커밋
- `AppVersion` `v0.6.0` 갱신 및 `Phase2ProgressionAndPartyTests.cs` 20종 신규 작성.
- **Unity `6000.7.1f1` 헤드리스 `-batchmode` 컴파일 & `.meta` 생성 성공** (`ExitCode = 0`, 컴파일 에러 0건, 누락/고아 `.meta` 0건).
- **Roslyn 4타겟 0-에러 컴파일** (`Domain`, `View Release`, `View Editor/Dev`, `Domain.Tests`) + **NUnit 전수 42개 파일 218케이스 중 213 PASS (Phase 2 신규 20/20 ALL PASS, 리그레션 0건)**.
- `docs/TEST_RESULTS_PHASE2_PROGRESSION_AND_PARTY.txt`, `docs/PLAN_MASTER_UPGRADE_ROADMAP.md`, `APP_MAP.md` 및 서브 맵 3종 동기화 완료.
