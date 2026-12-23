# 🎭 Phase 7 구현 마스터 계획서: 캐릭터 비주얼 & 호쾌한 모션 대격변 (Living Chibi & Exhilarating Motion)

> **작성 일자**: 2026-12-22  
> **대상 버전**: `v0.9.5` ➔ `v1.0.0`  
> **현재 상태**: 🏆 **Phase 7 전체 완료 — Stage A~F 풀 코스 완료 (`v1.0.0`, 2026-12-23, 383/383 ALL PASS)**  
> **확정 전략 3축**:
> 1. **캐릭터 아키텍처 (안 A 확정)**: **하이브리드 2D 파츠 리깅 + 키 스미어 프레임 & 절차적 동적 검기 메쉬 리본** (Unity 2D 파츠 계층 + 0-GC 코드 보간 하이브리드, `Atlas_Characters.spriteatlasv2` 단일 아틀라스 배칭).
> 2. **추진 범위**: **Stage A ~ Stage F 풀 코스 전부** (매 단계 종료 시 즉시 플레이·체감 가능한 점진 완성 구조).
> 3. **연출 톤**: **아기자기 귀염 톤 유지** (*Cult of the Lamb* / 치비 2.5~3등신 감성 — 몽글몽글 탄력·통통 발걸음·반짝이는 큰 눈·2.5D 종이인형 플립·찰랑이는 모자/망토/깃털을 유지하면서, 공격/스킬 순간에는 시원·경쾌·화려하게 뻗어나가는 **"귀염 + 호쾌"** 황금 조화. 블러드이터/메테오도 음울한 고어가 아닌 선명한 보석빛 판타지 톤 유지).

---

## 0. 🛡️ 5대 아키텍처 & 성능 가드레일 (절대 준수)

| 가드레일 | 기준 | 검증 수단 |
| :--- | :--- | :--- |
| **1. Zero-GC & O(1) 풀링** | 핫패스(`Update`/`LateUpdate`) 0-GC 할당, 검기 리본 고정 배열(`Vector3[44]`/`int[120]`), Verlet 고정 `struct[4]`, VFX 풀 `PooledActiveList<T>` 사용 | 프로파일러 + 코드 리뷰 |
| **2. URP 17.7 Unlit / HDR OFF / Zero-Blur** | UI·월드 모두 Blur 0%, `HeroChibiUnlit.shader` 1-Pass + `MaterialPropertyBlock` 단일 배칭, 모바일 60fps 유지 | `scripts/ci_run_domain_tests.ps1` UI Blur 가드 + GPU 검증 |
| **3. 파일 크기 ≤ 500줄** | `Assets/` 이하 모든 `.cs` 파일 500줄 이하 엄수 (`SkillTuningUiView.cs` 483줄 한계 주의 — 반드시 헬퍼/구성기 분리) | `scripts/ci_run_domain_tests.ps1` 자동 라인 카운트 |
| **4. Clean Architecture** | View 계층 전투/상태이상 변이 누수 0건. 도메인 확장은 순수 이벤트(`SkillAnticipationEvent`) 및 설정 모델에 한정 | `scripts/ci_run_domain_tests.ps1` 정적 누수 스캔 |
| **5. 기존 324/324 테스트 100% 보존** | Domain 309 + View 15 회귀 0건. 특히 `WizardStaffPlacementTests.cs`의 `WizardWeaponPlacementHelper.CalculatePlacement` 15개 계약(기본 좌표·각도·FlipX·Scale `1.25f`·SortingOrder `15/17`·Pulse X 고정)을 **절대 변경하지 않고 가산 합성 레이어(Additive Pose Layer)**로 확장 | Unity `6000.7.1f1` EditMode Test Runner 100% PASS |

---

## 1. 🔍 현재 프로젝트 실측 진단표 (`v0.9.5` 기준)

| 영역 (실측 파일) | 현재 구조 | '보는 맛' 한계점 | Phase 7 해결 단계 |
| :--- | :--- | :--- | :---: |
| **본체 애니메이션** (`PlayerView.cs`) | 5방향 정지 PNG 1장씩(`350×450`)을 `sin` 통통(`hop`) + 기울기(`tiltZ`)로만 이동 | 발걸음, 팔 스윙, 몸통 비틀기, 옷자락 관성 자체가 구조적으로 불가능 | Stage A·B·C |
| **무기 아트 & 파지** (`CustomHeroSpriteLoader.cs` vs `SpriteHelper.cs`, `WizardSpriteHelper.cs`) | 본체는 고화질 커스텀 픽셀, 무기는 **32×32 코드 도트** + 손 없이 `WeaponPivot` 허공 부유 | 해상도/음영 밀도 불일치(Mixel) + 무기를 손으로 쥐고 휘두르는 일체감 부재 | Stage B |
| **전사 액션** (`PlayerWeaponAnimator.cs`) | 대검 `0.18s` 대칭 등속(`SmoothStep`) 회전 후 `-45°` 순간이동. `GroundStomp`/`Whirlwind` 본체 무반응 | 예비동작·스미어·잔심·연계 콤보 부재, 주력 스킬 시 캐릭터가 가만히 서 있음 | Stage A |
| **마법사 액션** (`WizardWeaponPlacementHelper.cs`, `PlayerView.cs`) | 캐스팅 시 `5cm` 들썩·`14°` 까딱이 전부. `Blizzard`/`GlacialCataclysm` 이벤트 미구독 | 지팡이를 하늘 높이 쳐들거나 내려찍고 부유하는 대마법사 영창 맛 부족 | Stage A |
| **궁수 액션** (`PlayerWeaponAnimator.cs`) | 활 각도 `±25°` 고정, 발사 시 `-0.12m` 단순 뒤밀림 반동 | 360° 조준, 시위 당김·활대 휨(Tension), 화살비 상향 곡사, 글레이브 회전 투척 부재 | Stage A |
| **AI 동료 모션** (`CompanionView.cs`, `CompanionVisualAnimator.cs`) | 전사 동료만 슬래시 회전 존재. 마법사·궁수 동료는 스킬 발사 시 모션 변화 0 | 3인 원정대 파티 협동전에서 동료 둘이 나무토막처럼 보임 | Stage A·D |
| **대시 & 환경 반응** (`PlayerDashController.cs`, `BackgroundAmbientDustView.cs`) | 3영웅 동일 시안 잔상 대시, 부유 먼지 28개는 전투 충격파에 무반응 | 클래스별 개성 대시 및 검압/마력파에 휩쓸리는 살아있는 전장 느낌 부족 | Stage C·E |
| **성장의 시각화 & 메뉴** (`CompanionSelectPreviewHelper.cs`) | Lv.1~궁극 진화·룬 10강까지 외형 불변, 메인 메뉴 아바타 정지 이미지 | "강해질수록 개쩔어지는" 시각적 보상 및 첫인상 생동감 부족 | Stage C·D |

---

## 2. 🏛️ 통합 캐릭터 리그 & 데이터 흐름 아키텍처

### 2.1 통합 캐릭터 파츠 계층 (`HeroCharacterRigView`)

```mermaid
graph TD
    Root[HeroCharacterRigView] --> Shadow[HeroDynamicShadowView: 2.5D Jump-Linked Shadow]
    Root --> BackSec[HeroSecondaryPhysics: Verlet Cape / Quiver / Robe Hem]
    Root --> Lower[LowerBody: LeftFoot + RightFoot Independent Stride]
    Root --> Torso[Torso: Breathing + Lean + Squash/Stretch + 2.5D Paper Flip]
    Torso --> Head[HeadGroup: Helmet / Pointed Hat / Hood + Verlet HatTip & Feather]
    Head --> Eyes[HeroEyeExpressionView: Blink + LookAt + 5 Cute Expressions]
    Torso --> Hands[HeroDualHandRigController: BackHand + FrontHand Grip Sockets]
    Hands --> Weapon[HighResWeapon + EvolutionTier + WeaponTipSocket]
    Weapon --> Wfx1[ProceduralSlashRibbonMesh: Warrior 0-GC Trail]
    Weapon --> Wfx2[DynamicBowstring & Multi-Arrow Fan: Ranger]
    Weapon --> Wfx3[LivingArcaneStaffOrb & Mini Rune Ring: Wizard]
```

### 2.2 0ms 지연 선행 예비동작 & 이벤트 배선

```mermaid
flowchart LR
    CT["CooldownTrigger / CompanionSkillInstance\n(RemainingSeconds <= 0.09s)"] -->|1회성 _anticipationFired| EB["EventBus\n(SkillAnticipationEvent)"]
    SK["Skill Executed Events\n(Slash/Stomp/Whirlwind/Blizzard/Arrow 등)"] --> EB
    PT["Party / Tactics / Evolution Events\n(LeaderSwitched / Tactics / SkillEvolved)"] --> EB
    EB --> RIG["HeroCharacterRigView\n(PlayerView & CompanionView 공용)"]
    RIG --> CHOREO["Class Choreographers\n(Warrior / Wizard / Ranger)"]
    RIG --> DUST["BackgroundAmbientDustView & FootstepDustPoolView"]
```

---

## 3. 🗺️ Stage A ~ Stage F 상세 실행 설계

### 🎬 Stage A — 모션 코어 엔진 & 4박자 전투 안무 (코드 중심 · 즉시 체감) — ✅ **완료 (2026-12-22, 333/333 PASS)**
> **목표**: 기존 스프라이트 상태에서도 캐릭터와 동료의 모든 전투·이동 모션에 **예비동작(0ms 선행) → 초고속 스윙/스미어 → 히트 정지 → 여진/잔심** 4박자를 심어 즉시 손맛을 2배 끌어올립니다.

#### 1) Domain 변경 (`Assets/src/HappyShoot.Domain/`, 전 파일 ≤ 500줄)
| 파일 경로 | 핵심 심볼 / 변경 내용 |
| :--- | :--- |
| `Events/MotionEvents.cs` *(신규)* | `public readonly struct SkillAnticipationEvent : IDomainEvent` (`CasterId`, `IsCompanion`, `CompanionType`, `SkillId`, `AimDirection`, `LeadSeconds`) — 0-GC 예고 이벤트 |
| `Skills/Triggers/CooldownTrigger.cs` | `public float RemainingSeconds => Math.Max(0f, _cooldown - _timer);` 프로퍼티 추가 |
| `Skills/CompositeSkill.cs` | 쿨타임 종료 `0.09s` 전(`RemainingSeconds * effectiveCooldownScale <= 0.09f`) 1회성 `_anticipationFired` 플래그로 `SkillAnticipationEvent` 발행, `OnTriggered()` 시 플래그 리셋 (타격 타이밍 0ms 지연!) |
| `Entities/CompanionSkillInstance.cs` | `TryConsumeAnticipation(float leadSeconds)` 추가 (`Trigger()` 시 리셋) — AI 동료도 0ms 선행 예비동작 동일 적용 |
| `Combat/CharacterMotionConfig.cs` *(신규)* | `[Serializable] CharacterMotionConfigData` (예비동작 리드타임, 2.5D 플립 속도, 잔심 유지 시간, 망토 스프링 강성/감쇠, 귀염 바운스 배율) 및 `SkillConfigData.CharacterMotion` 연동 |

#### 2) View 신규 모듈 (`Assets/src/HappyShoot.View/CharacterMotion/`, 전 파일 ≤ 400줄)
| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `HeroCharacterRigView.cs` | `PlayerView`와 `CompanionView`가 100% 공유하는 통합 리그 허브. 8방향 전환, 이동/스킬/예고 상태 디스패치, 스케일·Y-Sort 동기화 |
| `HeroLocomotionAndFlipAnimator.cs` | 귀염 통통 보행 보빙(클래스별 보폭/호버링 차등), 가속/급정지 린(Lean), **2.5D 종이인형 턴어라운드 플립(`0.06s`, X 스케일 `1.0 → 0.18 → 1.0`)** |
| `WarriorCombatChoreographer.cs` | • **대검 3단 콤보**: 1타(좌→우 `160°` 초고속 `0.055s` 스윙 + `0.45s` 잔심 자세 유지) ➔ 2타(원위치 복귀 없이 잔심에서 즉시 우→좌 역베기!) ➔ 3타(살짝 도약 후 양손 내려찍기/블러드이터)<br>• **지면강타/어스셰이커**: `0.06s` 웅크림 → `0.12s` 도약(칼 치켜듦) → 수직 내리꽂기 → 착지 스쿼시 & 검 `0.14s` 진동<br>• **휠윈드/템페스트**: 대검 수평 확장 + 본체 8방향 고속 스핀 |
| `ProceduralSlashRibbonMesh.cs` | `BladeTip`/`BladeBase` 2소켓 궤적 기반 0-GC 실시간 메쉬 리본 (`Vector3[44]`, `Vector2[44]`, `Color32[44]`, `int[120]` 재사용). 귀염 선명 판타지 팔레트(황금/순백/보석빛 진홍) |
| `WizardCombatChoreographer.cs` | • **4색 스킬 영창 안무**: `Fireball/Inferno`(전방 찌르기 + 모자 반동) · `Blizzard/FrostNova/GlacialCataclysm`(지팡이 하늘 번쩍 들기 → 땅에 쿵 찍기) · `ChainLightning/Gigastorm`(피뢰침 대각선 치켜들기) · `MeteorStrike`(`20cm` 공중 부유 + 지팡이 회전)<br>• **계약 보호**: `WizardWeaponPlacementHelper.CalculatePlacement` 기본 반환값 위에 가산 구조체 `WizardCastOffset`으로 합성하여 기존 View 테스트 15개 100% 보존 |
| `RangerCombatChoreographer.cs` | 360° 실시간 표적 조준, 선행 예비동작 중 시위 당김·활대 휨(`Tension 0~1`) → 발사 순간 시위 고주파 진동(`Twang`), 멀티샷 부채꼴 화살 장전, `ArrowRain/StellarRain` 75° 상향 곡사 포즈, `WindGlaive/PhantomGlaive` 360° 회전 투척 & 귀환 캐치 반동 |
| `PlayerView.cs` / `CompanionView.cs` | `HeroCharacterRigView` 위임 전환 및 누락 이벤트(`BlizzardExecutedEvent`, `GlacialCataclysmExecutedEvent`, `GroundStompExecutedEvent`, `EarthshakerExecutedEvent`, `WhirlwindExecutedEvent`, `TempestWhirlwindExecutedEvent`) 전면 구독 (500줄 미만 엄수) |

#### 3) Stage A 완료 기준 (DoD)
- 신규 `Assets/tests/HappyShoot.Domain.Tests/Phase7StageAMotionTests.cs` (선행 예고 1회성 발동/리셋, 동료 예고, 콤보 상태/설정 직렬화) ALL PASS
- `scripts/ci_run_domain_tests.ps1` ALL PASS + Unity EditMode Test Runner (324 + 신규 테스트, 특히 `WizardStaffPlacementTests` 15/15 PASS)

---

### 🎨 Stage B — 고화질 파츠 분리 아트 리마스터 & 양손 IK 리깅 — ✅ **완료 (2026-12-22, 343/343 PASS · 61종 에셋 베이크 & 육안 검수 완료)**
> **목표**: 통짜 정지 이미지와 32×32 코드 무기를 졸업하고, 기존 2.5~3등신 귀염 치비 매력을 100% 살린 **파츠 분리 아바타 + 고화질 3단 진화 무기 + 양손 무기 파지**를 완성합니다.

#### 1) 아트 제작 명세 (`Assets/Art/Packs/DefaultFantasy/Heroes/` 및 `Weapons/`)
- **3영웅 파츠 분리 (Warrior / Wizard / Ranger × 5방향 `front`, `front_diagonal`, `side`, `back_diagonal`, `back`)**:
  - 핵심 8파츠: `body_torso`, `head_hat`(투구/뾰족모자/초록후드), `eyes_base`, `cape_or_quiver`(빨간망토/로브뒷자락/초록망토·화살통), `foot_l`, `foot_r`, `hand_l`, `hand_r`
  - 톤 & 규격: 기존 캐릭터(`350×450`, `FilterMode.Point`, 깊은 암청색 외곽선, 2.5~3등신 치비 비율) 텍셀 밀도 100% 통일.
- **고화질 무기 리마스터 (32×32 코드 도트 전면 대체, `FilterMode.Point`)**:
  - **전사 대검 3단**: `sword_t1_steel` (강철 대검) ➔ `sword_t2_runic_gold` (황금 룬 대검) ➔ `sword_t3_bloodeater` (보석빛 진홍 마기 혈검) + 결정적 스미어 키프레임 2종
  - **마법사 지팡이 3단 + 진화 3원소**: `staff_t1_wood` (나무 지팡이) ➔ `staff_t2_arcane_gold` (황금 아케인 스태프) ➔ `staff_t3_inferno` (태양 화염) / `staff_t3_glacial` (만년빙 크리스탈) / `staff_t3_gigastorm` (부유 번개 코일) + 독립 보석 소켓
  - **궁수 활 3단 × 3당김 상태(`rest`/`half`/`full`)**: `bow_t1_hunter` (사냥꾼 목궁) ➔ `bow_t2_elven` (엘프 은빛 컴포지트) ➔ `bow_t3_stormbow` (전격·바람 날개 신궁)

#### 2) 에디터 파이프라인 & 런타임 모듈
| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `Assets/Editor/Phase7CharacterArtPipelineTool.cs` | 헤드리스 `-batchmode` 지원 원클릭 파이프라인: 파츠·무기 PPU/Pivot/`FilterMode.Point`/PC=`BC7`/Android=`ASTC_6x6` 정규화, `Atlas_Characters.spriteatlasv2` 재패킹, `ArtPackCatalog.asset` 자동 등록 |
| `CharacterMotion/HeroPartSpriteCatalog.cs` | `SpriteAtlasProvider` O(1) 캐시 기반 파츠·무기 스프라이트 조회 + 미제작/누락 시 기존 통짜 스프라이트 100% 안전 폴백 |
| `CharacterMotion/HeroDualHandRigController.cs` | 양손 그립 소켓-무기 IK 결합, 상·하체 독립 보행 사이클(왼발/오른발 번갈아 착지 + 귀염 팔짝 스텝), 8방향별 `Actors` Y-Sort 내 서브 오프셋(`-3 ~ +4`) 자동 소팅 |

---

### ✨ Stage C — 2차 물리 · 살아있는 눈 표정 · 3색 대시 · 대기 이스터에그 — ✅ **완료 (2026-12-22, 354/354 PASS · 전 파일 ≤ 500줄)**
> **목표**: 매 프레임 살아 숨 쉬는 찰랑임과 귀여운 표정으로 캐릭터 애착도와 보는 맛을 폭발시킵니다.

| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `Domain/Combat/HeroStageCMotionMath.cs` + `CharacterMotionConfig.cs` | **0-GC 고정 4노드 Verlet 솔버(`VerletChain4Solver`, `VerletNode2D[4]`)** + `dt`/NaN/최대 이탈 클램핑 + 표정 우선순위 리졸버(`HeroExpressionResolver`: `Hurt > Happy > AttackFocus > LowHp > Normal`) + Stage C 토글/탄성/감쇠/대기 시간 설정 |
| `CharacterMotion/HeroSecondaryPhysics.cs` + `HeroStageCCharmBundle.cs` | 2중 4노드 Verlet 체인(망토/로브 + 모자 끝/깃털/투구 장식): 달리기 펄럭임·급정지 전방 출렁임·베기/대시 휩쓸림. `HeroStageCCharmBundle` 파사드로 `HeroCharacterRigView` 447줄 경량화 |
| `CharacterMotion/HeroEyeExpressionView.cs` | 클래스별 바이저/후드/마스크 음영 소켓 매칭 독립 발광 눈(`FilterMode.Point` 0-GC 정적 캐시 — 정적 눈 잔상 완벽 차단 & `Back`/`BackDiagonal` 자동 숨김): `2.5~5.0s` 자동 깜빡임(`- -`), `±1.5px` 시선 추적, **5종 귀염 표정**(`Normal` / `AttackFocus > <` / `Hurt X X` / `LowHp` 떨림+땀방울 / `Happy ^ ^` 반짝 별) |
| `CharacterMotion/HeroClassDashChoreographer.cs` | `PlayerDashController` & `PlayerDashGhostTrail` 연동 **클래스별 3색 대시**: 전사(강철 어깨 돌진 + 붉은-황금 스파크), 마법사(아케인 블링크 — 보라 마법진 출발/도착 링 + 위상 페이드 + **도착 후 모자 `0.055s` 늦게 툭 떨어져 쓰이는 귀염 디테일!**), 궁수(동그랗게 말아 `360°` 바람 재주넘기 + 에메랄드 고리·잔상) |
| `Effects/FootstepDustPoolView.cs` + `BackgroundManager.CurrentAct` | 32슬롯 O(1) `PooledActiveList<T>` 발걸음·급정지·대시 스파크/링 풀 (`Act1~2` 석판 먼지 / `Act3` 화산 불티 / `Act4` 공허 보라 입자 자동 전환, Zero-Blur) |
| `CharacterMotion/HeroIdleCharmController.cs` + `UI/MainMenuHeroPreviewAnimator.cs` | `4초` 이상 대기 시 귀염 이스터에그(전사: 대검 어깨 걸치기 / 마법사: 지팡이 보석 2단 저글링 / 궁수: `360°` 활/화살 돌리기). `Time.unscaledDeltaTime` 기반 `MainMenuHeroPreviewAnimator`로 **메인 메뉴 정지 상태(`timeScale=0`)에서도 3영웅 호흡·깜빡임·리더 선택 시 `^ ^` 기쁨 점프 구현** |

---

### 👑 Stage D — 3인 원정대 파티 안무 & "강해질수록 멋져지는" 시각적 성장 — ✅ **완료 (2026-12-22, 365/365 PASS · 전 파일 ≤ 500줄)**
> **목표**: HappyShoot의 킬러 컨셉인 3인 실시간 리더 스위칭과 로그라이크 성장 쾌감을 시각적 스펙터클로 완성합니다.

| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `Domain/Combat/HeroStageDPartyMath.cs` + `CharacterMotionConfig.cs` | 0-GC `HeroEvolutionVisualSnapshot`, `WeaponInfusionElement`, `ForgeRuneGlowTheme`, `HeroCeremonyPoseType`, `HeroStageDResolver` (인런 스킬 진화·마법 대장간 12종 룬 광택·부유 룬 0~3개 산출, 원소 반응/태그-인 속성 전이·강림 포즈 매핑) + Stage D 4종 토글 |
| `CharacterMotion/PartyTagInChoreographer.cs` + `HeroStageDActionAnimator.cs` | `LeaderSwitchedEvent` / `ElementalReactionTriggeredEvent` 연동: 새 리더 시그니처 강림(전사 유성 내려찍기 / 마법사 보라 마법진 강림 / 궁수 360° 공중 회전 착지) + 기존 리더 귀염 백스텝 슬라이드 + 3초 시너지 동안 3영웅 연결 픽셀 공명선(Tether 2줄) & 발밑 클래스 문양 링 |
| `CharacterMotion/HeroVisualEvolutionController.cs` | 인런 무기 티어(`Lv.1 ➔ Lv.5 ➔ 궁극 진화`) 및 대장간 룬 레벨(`Lv.1~10`) 실시간 감지: 발밑 진화 오라 링 + 공전 미니 픽셀 룬(0~3개) + 무기 룬 광택 별(`WeaponRuneGlint`) + 티어 승급 순간 축하 링/스파크 버스트 |
| `CharacterMotion/ElementalWeaponInfusionView.cs` | 원소 반응(융해→화염 / 과부하→번개 / 초전도→서리) 및 태그-인 시너지 발동 시 무기 주변 2개 원소 입자 공전 + `WarriorCombatChoreographer` 검기 리본(`ProceduralSlashRibbonMesh`) 및 `RangerCombatChoreographer` 화살촉 실시간 원소 색상 전이 |
| `CharacterMotion/PartyTacticsAndCeremonyView.cs` | `[T]` 전술 전환(`CompanionTacticsChangedEvent`) 시 동료 돌격(무기 번쩍 점프)/수호(광폭 가드 스탠스) 포즈 + 보스 격파(`BossDiedEvent`)·스테이지 승리(`GameStateChangedEvent.Victory`) 시 **3영웅 합동 귀염 세리머니** (`timeScale=0` 승리 화면에서도 `unscaledDeltaTime` 환호 지속!) |

---

### 🎨 Stage E — Zero-Blur 커스텀 셰이더 & 전장 환경 반응 — ✅ **완료 (2026-12-23, 374/374 PASS · 셰이더 0에러 · 전 파일 ≤ 500줄)**
> **목표**: URP Unlit / HDR OFF / **Zero-Blur** 제약을 100% 유지하면서 AAA급 인디 화면 때깔과 전장 입체감을 뽑아냅니다.

| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `Domain/Combat/HeroStageEShaderMath.cs` + `CharacterMotionConfig.cs` | 0-GC 2.5D 그림자 축소/감쇄 공식(`ComputeShadow25D`), 클램프 속도 전단(`ComputeVelocityShear`), 전장 먼지 검압 충격파(`ComputeDustWindDelta`), 강타 크리티컬·포이즈 파괴 컷라인 조건(`ShouldTriggerCutLine`) 및 Stage E 설정 7종 |
| `Assets/Resources/Shaders/HeroChibiUnlit.shader` + `HeroChibiShaderController.cs` | `SpriteUnlitHitFlash.shader` 확장 1-Pass Unlit **Zero-Blur** 셰이더(단일 공유 머티리얼 + `MaterialPropertyBlock` 0-GC): ① 기존 `_FlashColor`/`_FlashAmount` 100% 호환, ② 4-인접 텍셀 1px 동적 속성/클래스 림 하이라이트(`_RimColor`, `_RimIntensity`), ③ 무기 금속/보석 대각선 광택 스윕(`_GlintPhase`), ④ 속도 방향 정점 전단 스트레치(`_ShearXY`) |
| `CharacterMotion/HeroDynamicShadowView.cs` + `HeroStageDEVisualCoordinator.cs` | 도약/부유 높이·착지 스쿼시·블링크 투명도에 연동해 축소·연해지는 2.5D 입체 접지 그림자 + Stage D/E 리그 통합 코디네이터(`HeroCharacterRigView` 487줄 유지) |
| `Background/BackgroundAmbientDustView.cs` + `BackgroundManager.cs` | `ApplyWindImpulse(origin, dir, radius, force)` 추가 — 전사 베기·지면강타·휠윈드, 마법사 주문, 파티 태그-인 강림, 일섬 컷라인 시 부유 먼지 28개가 검압/마력파 방향으로 휩쓸린 뒤 지수 감쇠 (`< 0.01ms`, Unity 안전 싱글톤) |
| `Effects/ImpactCutLineVfxView.cs` | 16슬롯 O(1) `PooledActiveList<T>` 풀 — 포이즈 파괴(2중 황금 X-일섬)·강타 크리티컬·피니셔 크리티컬 시 1~2프레임(`0.085~0.11s`) 순백/황금 일섬 컷라인(`FilterMode.Point`, Zero-Blur) |

---

### 👾 Stage F — 몬스터·보스 호응 파츠 모션 & 「🎭 모션 놀이터 (Motion Lab)」 — ✅ **완료 (`v1.0.0`, 2026-12-23, 383/383 PASS · 전 파일 ≤ 500줄)**
> **목표**: 주인공의 호쾌함에 호응하는 적 모션과, 0.01초 단위로 모션을 실시간 폴리싱할 전용 튜닝 랩을 완성합니다.

| 파일 경로 | 책임 및 핵심 설계 |
| :--- | :--- |
| `Domain/Combat/MonsterStageFMotionMath.cs` + `CharacterMotionConfig.cs` + `AppVersion.cs` | 0-GC 몬스터 6대 모션 아키타입(`SlimeHop`/`WingedFlap`/`ArmedMelee`/`HeavyBrute`/`BossOverlord`/`Standard`), 포물선 점프·날개 펄럭임·공격 경고 눈빛·보스 `<50%` HP 광폭화 펄스·2.5D 그림자 분리 수식 + `AppVersion v1.0.0` 공식 승급 |
| `Monsters/MonsterMotionChoreographer.cs` + `MonsterView.cs` | 추가 `MonoBehaviour` 없이 순수 C# 헬퍼로 `MonsterView` 통합(풀 재사용 0-GC, `FilterMode.Point`): 슬라임 포물선 점프(그림자 접지 분리), 박쥐/가고일/와이번/망령 좌우 날개 펄럭임, 공격 예고·자폭·보스 광폭화 경고 눈빛(`DangerGlint`), 전 보스 7종 관절 파츠 리듬·광폭화 진동 |
| `UI/SkillTuningMotionLabConfigurator.cs` + `SkillTuningUiBuilder.cs` / `SkillTuningRowConfigurator.cs` / `SkillTuningUiView.cs` / `SkillTuningPersistenceHelper.cs` | `⚙️ 시스템 ➔ 🎭 모션 놀이터` (`SkillTuningUiView.cs` 483줄 +0줄 유지!): 3영웅 즉시 전환 + 8방향 턴테이블 + 슬로우모션(`0.1x/0.25x/0.5x/1.0x`) + 주력/강타/회전/3색 대시/태그-인/승리 세리머니/표정/원소 전이 원클릭 시연 + 진화 단계(`Lv1/Lv5/궁극+전설룬`) 즉시 프리뷰 + 29종 실시간 슬라이더/토글 & JSON 저장/복원 |

---

## 4. ⚡ 성능 예산 & 단계별 검증 절차

| 항목 | 목표 예산 | 구현 전략 |
| :--- | :--- | :--- |
| **드로우콜** | 영웅 3명 합산 추가 +1~2 이내 | 모든 영웅 파츠·무기·표정을 단일 `Atlas_Characters.spriteatlasv2` + 단일 `HeroChibiUnlit.shader` + `MaterialPropertyBlock` 배칭 |
| **런타임 GC Alloc** | `0 B/frame` | 고정 배열 리본 메쉬, `struct[4]` Verlet 체인, `PooledActiveList<T>` 100% 재사용, 이벤트 `readonly struct` |
| **Blur 사용량** | `0건` (UI/월드 전면 금지) | 모든 림라이트·광택·일섬·마법진은 1-Pass Unlit / Alpha 처리 |
| **단계별 검증 & 문서화** | Stage A~F 각 단계 종료 시 필수 수행 | ① `scripts/ci_run_domain_tests.ps1` PASS ② Unity `6000.7.1f1` EditMode Test Runner 100% PASS (324 + 단계별 신규 테스트) ③ `docs/TEST_RESULTS_PHASE7_STAGE_<X>.txt` 저장 ④ `APP_MAP.md` 및 `docs/app_map/{DOMAIN_MAP,VIEW_MAP,TESTS_AND_TOOLS_MAP}.md` 즉시 동기화 |

---

## 5. 🚀 착수 순서 요약

```mermaid
flowchart LR
    A["Stage A\n모션 코어 & 4박자 안무\n(1차 착수)"] --> B["Stage B\n파츠 아트 & 고화질 무기"]
    B --> C["Stage C\n2차 물리 · 눈 표정 · 3색 대시"]
    C --> D["Stage D\n파티 태그-인 & 무기 3단 진화"]
    D --> E["Stage E\nZero-Blur 셰이더 & 환경 반응"]
    E --> F["Stage F\n적 파츠 모션 & 모션 놀이터"]
```

> 🏆 **Phase 7 Stage A ~ Stage F 전 과정 완료 (`v1.0.0`, 383/383 ALL PASS, 2026-12-23)!**
