# 📋 Phase 16 구현 계획서: 몬스터 8대 전술 역할군 · 고유 행동 AI · 전술 스쿼드 포메이션 · 엘리트 6종

> **작성일**: `2026-12-28`  
> **상위 설계도**: [DESIGN_GAME_CONTENT_MASTER.md](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (`v2.1 확정본` §5)  
> **선행 기준**: Phase 15 완료 (`544/544 ALL PASS`, CI 가드레일 `8/8 PASS`, 뷰 싱글톤 `8개 <= 8`, 3영웅 DPS 편차 `±5.3%`)  
> **설계 원칙**: SOLID (SRP · OCP · LSP · ISP · DIP) + `0-GC` 핫패스 + Zero-Blur + 전 파일 `<= 500줄` + 기존 `544/544` 무회귀

---

## 1. Phase 16 목표 및 핵심 산출물

Phase 15에서 영웅·스킬·원소·트라이니티 버스트로 **공격하는 손맛**을 끌어올렸다면, Phase 16에서는 **몬스터 29종이 역할별로 살아 움직이고 전술 편대를 짜서 몰려오는 전투의 깊이**를 완성합니다.

1. **전 29종 몬스터 8대 전술 역할군 메타데이터 (`MonsterTacticalRole` + `MonsterSpecialBehaviorKind`)**:
   - `MonsterArchetypeCatalog` O(1) 정적 테이블에 역할군 8종(`Swarmer`, `Charger`, `Bruiser`, `Ranged`, `AreaDenier`, `Summoner`, `Siege`, `Boss`)과 고유 행동 태그를 데이터 주도로 등록 (`switch(Type)` 0건 유지, 기존 골든 스탯 100% 보존).
   - `AbyssalKnight` 정면 방패(`HasFrontalShield = true`) 및 `CinderWyvern` 3발 부채꼴 화염탄(`burstCount: 3`) 개방.
2. **역할군별 고유 행동 AI & 24슬롯 0-GC 전장 해저드 풀**:
   - **돌격병 (`FireImp` / `Reaper`)**: `0.45s` 붉은 전조 → `0.38s` `2.6x` 직선 고속 돌진(빙결/포이즈 파괴 시 즉시 차단!).
   - **점멸 암살/회피 (`VoidStalker` / `RiftWeaver`)**: `VoidStalker` 5초 측면 점멸 기습 · `RiftWeaver` `3.2m` 근접 시 6초 쿨 회피 후방 점멸.
   - **지대 장악 & 사망 기믹 (`ToxicSpider` / `MagmaSlime` / `ObsidianGolem`)**: `ToxicSpider` 이동·사망 시 3초 독 웅덩이, `MagmaSlime` 사망 시 1.5초 용암 불씨 잔류, `ObsidianGolem` 사망 시 4방향 파편 탄막.
   - **소환사 (`Necromancer`)**: 6초 주기 `0.5s` 마법진 전조 → 해골 2기 소환(개체당 활성 소환수 상한 4기 + 전역 1,150 상한 가드).
   - **`MonsterHazardZoneSimulation` (Domain) + `MonsterTacticalHazardView` (View)**: 최대 24슬롯 0-GC 풀(초과 시 최구형 슬롯 O(1) 재활용)로 시야와 60fps를 엄격히 보호.
3. **엘리트 수식어 4 → 6종 확장 (`Aegis` 수호막 · `PhaseBlink` 점멸) + 이중 수식어 기반**:
   - **`Aegis` (`[수호막]`)**: 최대 체력의 `35%` 재생 에너지 보호막(5초 미피격 시 재생, **과부하/가드파쇄 피해 `2.0x` 특효**!).
   - **`PhaseBlink` (`[점멸]`)**: 5.5초 주기 전투 점멸 기동.
   - `SecondaryAffix` 이중 수식어 슬롯 기반 구축(Phase 19 재앙 8단+ 이중 수식어 즉시 연결 대비) + `MonsterEliteAffixVisual` 시안 보호막 링 / 보라 점멸 구체(지연 생성, Zero-Blur).
4. **전술 스쿼드 포메이션 시스템 (`SquadFormationDirector` — Act 1~4 & 무한 전체 확대)**:
   - 개별 확률 스폰 위에 `24~28s` 주기로 읽고 파훼할 수 있는 **4대 전술 편대** 투입 (보스전 `BossShowdown` 중 자동 억제, `WavePressureBalancer` 원거리 상한 준수):
     - **`EncirclementRing` (포위 링)**: 저체력 잡몹 14~18마리가 반경 `11m` 원형 포위(50° 돌파 틈새 포함) → 돌파·피버 충전 쾌감.
     - **`PhalanxEscort` (철벽 호위대)**: 전위 중장갑 2기 + 후위 원거리/강령술사 2기 → 측면 기동·과부하 가드파쇄 유도.
     - **`CrossCharge` (십자 돌격)**: 양축(±X 또는 ±Y)에서 돌격병 4기 동시 전조 진입 → 대시·서리 폭발 반응 시험.
     - **`SiegeWave` (공성 편대)**: Act별 정예 중장갑 + 지원 복합 타격대.

---

## 2. 💡 형님께 제안드리는 보너스 업그레이드 아이디어 (선택 적용)

기본 Phase 16에 아래 2가지를 함께 넣으면 전투 전략성이 훨씬 더 짜릿해집니다:

- **보너스 A — 전조 캔슬 카운터 (`Interrupt Bonus`)**: `Reaper`/`FireImp` 돌진 전조(`0.45s`) 또는 `Necromancer` 소환 마법진(`0.5s`) 도중에 빙결(`FrostNova`/`Blizzard`), 포이즈 파괴, 또는 태그-인 강림기로 행동을 끊으면 **2배 포이즈 피해 + 피버 게이지 `+6%` 보너스**!
- **보너스 B — 스쿼드 지휘관 격파 보너스 (`Squad Captain Break`)**: `PhalanxEscort` / `SiegeWave` 편대의 지휘관(선두 개체)에 소형 전술 마크를 부여하고, 지휘관을 먼저 처치하면 생존 스쿼드원에게 **`1.5초 취약(+15%)`** 부여 → "호위대를 뚫고 지휘관/강령술사부터 암살"하는 전술 쾌감 극대화!

---

## 3. SOLID 파일별 상세 구현 계획 (전 파일 `<= 500줄` · `0-GC` · 싱글톤 `<= 8`)

### Step 16-A. 8대 전술 역할군 & `MonsterArchetypeCatalog` 데이터 확장
| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Entities/MonsterArchetypeModels.cs` | **수정** | - `MonsterTacticalRole` (8종) & `MonsterSpecialBehaviorKind` (7종) enum 추가.<br/>- `MonsterArchetypeSpec`에 `TacticalRole`, `SpecialBehavior` 읽기 전용 필드 추가 (기본값 호환). |
| `Assets/src/HappyShoot.Domain/Entities/MonsterArchetypeCatalog.cs` | **수정** | - 전 29종에 `TacticalRole` 및 `SpecialBehavior` 태그 부여 (`switch` 0건).<br/>- `AbyssalKnight` `hasFrontalShield: true`, `CinderWyvernRanged` `burstCount: 3, spreadStepRadians: 0.26f`.<br/>- 기존 29종 골든 스탯 100% 보존. |

### Step 16-B. 몬스터 고유 행동 AI & 24슬롯 0-GC 해저드 존 풀
| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Events/MonsterEvents.cs` | **수정** | - `MonsterHazardZoneSpawnedEvent`, `MonsterBlinkEvent`, `MonsterDeathShardBurstEvent`, `MonsterSummonRequestedEvent`, `SquadFormationSpawnedEvent` (`readonly struct`, 0-GC) 추가. |
| `Assets/src/HappyShoot.Domain/Entities/MonsterEntity.TacticalBehavior.cs` | **신규** (`~190줄`) | - `partial class MonsterEntity`: `TickTacticalBehavior(...)`로 돌진 전조/돌진(`FireImp`/`Reaper`), 점멸(`VoidStalker`/`RiftWeaver`/`PhaseBlink`), 독 웅덩이 투하(`ToxicSpider`), 소환 전조/요청(`Necromancer`, 활성 소환수 `<= 4`)을 0-GC 처리.<br/>- `OnDespawn` 시 `ResetTacticalBehaviorState()` 완전 초기화. |
| `Assets/src/HappyShoot.Domain/Combat/MonsterHazardZoneSimulation.cs` | **신규** (`~185줄`) | - `MonsterHazardKind` (`PoisonPuddle`, `MagmaEmber`, `SummonCircle`), `MaxZones = 24` 고정 배열 0-GC 시뮬레이션.<br/>- `0.5s` 주기 플레이어 접촉 피해(대시 무적·GodMode 존중) & 24슬롯 초과 시 최구형 슬롯 O(1) 재활용. |
| `Assets/src/HappyShoot.Domain/Entities/MonsterSpawner.cs` | **수정** | - `MonsterHazardZoneSimulation` 보유/틱, `OnDeath` 시 `MagmaSlime`(불씨)/`ToxicSpider`(독)/`ObsidianGolem`(4방향 파편) 이벤트 발행, `MonsterSummonRequestedEvent` 처리(전역 1,150 상한 가드). |
| `Assets/src/HappyShoot.View/Monsters/MonsterTacticalHazardView.cs` | **신규** (`~180줄`) | - 비-싱글톤 24슬롯 사전 워밍 `SpriteRenderer` 풀(Zero-Blur)로 독 웅덩이·용암 불씨·보라 소환진 시각화 + `MonsterBlinkEvent` 잔상 이펙트. |
| `MonsterSpawnerView.cs`, `MonsterRangedDispatchHelper.cs`, `MonsterView.cs` | **수정** | - `MonsterDeathShardBurstEvent` 4방향 파편 발사, `MonsterView` 돌진/소환 전조 시 붉은 경고 펄스 재사용(0-GC), `MonsterTacticalHazardView` 바인딩. |

### Step 16-C. 엘리트 수식어 6종 (`Aegis` · `PhaseBlink`) & 이중 수식어 기반
| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/LevelDesign/EliteAffixType.cs` | **수정** | - `Aegis = 5`, `PhaseBlink = 6` 추가 및 `EliteAffixProfile` 정적 테이블 확장 + `RollAffix` 유틸. |
| `Assets/src/HappyShoot.Domain/Entities/MonsterEntity.EliteAffix.cs` + `MonsterEntity.cs` | **수정** | - `SecondaryAffix`, `HasAffix(...)`, `MaxAegisShield`, `CurrentAegisShield`, `AegisRegenDelayTimer` 추가.<br/>- `TakeDamageWithImpact`에서 Aegis 보호막 선차감(과부하/가드파쇄 `2.0x` 특효) 및 5초 미피격 재생. |
| `Assets/src/HappyShoot.View/Monsters/MonsterEliteAffixVisual.cs` | **수정** | - `Aegis` 시안 에너지 쉴드 링(잔량 비례 알파/스케일, 파괴 시 숨김) 및 `PhaseBlink` 바이올렛 구체 추가 (지연 생성, Zero-Blur). |

### Step 16-D. 전술 스쿼드 포메이션 시스템 (`SquadFormationDirector` — 전 Act 확대)
| 파일 | 작업 | SOLID 설계 세부 내용 |
| :--- | :---: | :--- |
| `Assets/src/HappyShoot.Domain/Waves/SquadFormationDirector.cs` | **신규** (`~230줄`) | - `ISquadFormationPolicy` + `DefaultSquadFormationPolicy` (**OCP/DIP**, 0-GC `SquadSpawnRequest[24]` 사전 할당 버퍼).<br/>- `EncirclementRing`, `PhalanxEscort`, `CrossCharge`, `SiegeWave` 4종 포메이션을 Act 1~4 및 Endless 바이옴 로스터에 자동 매핑, `BossShowdown` 자동 억제 & `WavePressureBalancer` 연동. |
| `Assets/src/HappyShoot.View/Monsters/MonsterSquadSpawnHelper.cs` | **신규** (`~110줄`) | - `MonsterSpawnerView` 500줄 상한 보호용 공용 스쿼드 스폰 헬퍼 (`TryTickAndSpawnSquad(...)`, 스케일링·원거리 상한·뷰 동기화 일괄 처리). |
| `Act1SurvivalModeController.cs`, `Act3VolcanoModeController.cs`, `Act4VoidCitadelModeController.cs`, `EndlessModeController.cs` | **수정** | - 각 모드 컨트롤러 `Tick(dt)`에서 `MonsterSquadSpawnHelper.TryTickAndSpawnSquad(...)` 1줄 연동(중복 코드 0). |

---

## 4. 성능 · 회귀 · 테스트 검증 계획

- **0-GC & 1,200풀 스트레스**: `MonsterHazardZoneSimulation`, `MonsterEntity.TickTacticalBehavior`, `SquadFormationDirector` 핫패스 `0 bytes` 할당 검증 · 1,200풀 상한 및 소환수 상한(개체당 4 / 전역 1,150) 검증.
- **신규 테스트**:
  - `Assets/tests/HappyShoot.Domain.Tests/Phase16MonsterRolesAndSquadTests.cs`
  - `Assets/tests/HappyShoot.View.Tests/Phase16TacticalVisualAndSquadViewTests.cs`
- **전체 게이트 검증**:
  - `pwsh -NoProfile -File scripts/ci_run_domain_tests.ps1` (8대 가드레일 + Domain ALL PASS)
  - `pwsh -NoProfile -File scripts/ci_run_view_tests.ps1` (Unity 6 EditMode `544+` ALL PASS, View 싱글톤 `<= 8`)
  - `pwsh -NoProfile -File scripts/run_balance_sim.ps1 -DurationSeconds 180 -Seeds 3` (밸런스 회귀 무발생 확인)
  - 결과 저장: `docs/TEST_RESULTS_PHASE16_MONSTER_ROLES_AND_SQUADS.txt` + `APP_MAP` 서브 맵 갱신.
