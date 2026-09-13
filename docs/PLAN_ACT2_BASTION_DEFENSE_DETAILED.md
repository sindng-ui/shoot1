# 🛡️ [세부 구현 계획서] Act 2: 요새 수호 & 전선 방어 (The Bastion Siege)

> **상태**: 세부 계획 수립 완료 (Planning Mode - 형님 승인 대기)  
> **작성 일자**: 2026-09-13  
> **기반 문서**: [`docs/PLAN_ACT_EXPANSION_ACT1_TO_ACT4.md`](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_ACT_EXPANSION_ACT1_TO_ACT4.md)  
> **핵심 과제**: 맵 중앙의 '아케인 코어'를 수호하는 타워 디펜스형 서바이벌 액션 구축, 공성 몬스터 4종 및 2페이즈 보스 발타자르, 동료 전술 지휘, 피날레 차원 마차 레일슈터 연출 구현.

---

## 🏛️ 1. 아키텍처 및 시스템 흐름

```mermaid
graph TD
    subgraph Presentation Layer [HappyShoot.View.Bastion]
        BDC[BastionDefenseController] --> ACV[ArcaneCoreView & Aura]
        BDC --> CTC[CompanionTacticsController (Defend/Assault)]
        BDC --> MS[MonsterSpawnerView (Dual Targeting)]
        BDC --> BHUD[BastionDefenseHudView (Core HP & Wave)]
        BDC --> WLB[BossIronWarlordView (Juggernaut & Berserk)]
        BDC --> MRS[MovingRailShooterController (Act 2 Finale)]
    end

    subgraph Pure C# Domain [HappyShoot.Domain.Bastion]
        ACE[ArcaneCoreEntity (HP, Armor, Aura)]
        WTC[BastionWaveTimeline (Timings, Siege Spawns)]
        SBA[SiegeBehaviorAgent (Core vs Player Targeting)]
    end

    BDC --> ACE
    MS --> SBA
```

---

## 💎 2. 아케인 코어 (Arcane Core / 마법 수정) 세부 명세

### 1) 도메인 엔티티 (`ArcaneCoreEntity.cs`)
* **기본 스탯**:
  - `MaxHealth`: 2,500f
  - `DefenseArmor`: 15f (플랫 대미지 감소)
  - `AuraRadius`: 5.0f (수호 오라 반경)
* **기능 및 룰**:
  - `TakeDamage(float damage)`: 피격 판정, 0.2초 무적 시간(다단히트 즉사 방지), 체력 0 도달 시 `CoreDestroyedEvent` 발행.
  - `IsPositionInsideAura(Vector2D pos)`: 반경 5m 내 아군 존재 여부 체크.
  - `AuraBuff`: 반경 내 위치 시 원정대 전원 **공격력 +20%, 이동속도 +15%, 초당 HP 재생 +5**.

### 2) 프레젠테이션 뷰 (`ArcaneCoreView.cs`)
* **비주얼**:
  - 맵 중앙 `(0, 0)` 위치에 거대 아케인 수정 배치 (빛나는 크리스탈 셰이더 및 절차적 펄스 라이트).
  - 바닥에 영롱하게 회전하는 마법진 룬 서클 (반경 5m 오라 범위 가시화).
* **피드백**:
  - 피격 시 붉은 점멸(Flash Red) 및 셰이크 + 파편 파티클 튐.
  - 수정 머리 위 3D 월드 UI 체력바 + 상단 메인 HUD 연동.
  - 체력 30% 이하 시 화면 테두리에 붉은색 위급 사이렌 비네트 점멸.
  - 파괴 시 유리 파편 파쇄 폭발 연출(Shatter FX)과 함께 요새 함락 패배 팝업.

---

## 👾 3. Act 2 전용 신규 몬스터 4종 & AI 듀얼 타겟팅

공성전의 긴장감을 극대화하기 위해 몬스터들이 단순 플레이어 추적이 아닌 **[코어 우선 타겟팅 vs 플레이어 분리 타겟팅]**으로 나뉩니다.

| 몬스터 | 타입 및 명칭 | HP / 속도 / 공격력 | 주요 기믹 및 패턴 | 대처법 |
| :--- | :--- | :--- | :--- | :--- |
| **공성 파쇄 골렘** | `BatteringRamGolem`<br>(공성 골렘) | 3,500 / 1.1 / 60<br>(수정 타격 시 120) | • 플레이어를 완전 무시하고 오직 수정을 향해 직진 돌진<br>• 수정 도달 시 거대한 주먹으로 내리쳐 큰 피해 | • 워리어의 방패 밀치기 넉백<br>• 마법사 블리자드의 슬로우/빙결로 저지 |
| **자폭 폭탄병** | `BomberGoblin`<br>(자폭병) | 450 / 4.2 (매우 빠름!) / 0 | • 수정 반경 2.5m 내 도달 시 정지 후 1.5초 카운트다운<br>• 몸이 붉게 점멸하며 반경 4m 대폭발 (광역 150 피해) | • 원거리(레인저/화염구)로 접근 전 원거리 요격<br>• 폭발 시 주변 몹에게도 유폭 피해 |
| **철갑 방패병** | `IroncladPhalanx`<br>(방패병) | 1,800 / 1.6 / 25 | • 전방 160도에 파란 에너지 방패 전개<br>• 전방 투사체(화염구, 일반 화살) 대미지 85% 차단 | • 뒤로 대시하여 등 뒤 공격<br>• 지각변동, 메테오 등 장판/관통 마법 공략 |
| **스켈레톤 박격포병** | `BoneMortar`<br>(박격포병) | 800 / 0.8 / 40 | • 맵 외곽(거리 12m)에 고정 진지 구축<br>• 3초마다 수정 위치로 고각 유탄 발사 (바닥 1.5초 경고 장판) | • 방치 시 수정이 녹아내리므로 플레이어가 직접 외곽으로 달려가 암살 |

---

## ⚔️ 4. 동료 전술 지휘 시스템 (Squad Tactics)

Act 1에서 합류한 워리어와 레인저에게 전용 지휘 명령을 내려 요새를 효율적으로 수호합니다.

* **조작키**: 키보드 `F` 키 또는 모바일 화면 우측 하단 `[🛡️/⚔️ 전술 토글]` 버튼
* **모드 1: [🛡️ 거점 수호 태세 (Defend Mode - 기본값)]**:
  - **워리어**: 수정 반경 2.5m 지점에 방패를 들고 요새화. 접근하는 공성 골렘과 자폭병에게 1.5초마다 [방패 넉백 파동]을 시전하여 수정 밖으로 밀어냄!
  - **레인저**: 수정 뒤편에서 360도 반경 9m 이내로 접근하는 자폭 폭탄병을 최우선 자동 조준하여 저격 요격!
* **모드 2: [⚔️ 유격 돌격 태세 (Assault Mode)]**:
  - 워리어와 레인저가 플레이어를 따라다니며 플레이어의 이동 방향과 시야를 호위.
  - 맵 외곽에 박혀서 포격하는 '스켈레톤 박격포병'이나 엘리트 몹을 빠르게 급습하여 정리할 때 사용.

---

## 👑 5. Act 2 보스전: 아이언 워로드 발타자르 (Iron Warlord)

요새를 침공한 사령관 발타자르와의 2페이즈 격전:

### 1) 페이즈 1: 드레드 저거너트 (Dread Juggernaut - 거대 공성 전차)
* **HP**: 65,000 / **속도**: 1.6
* **패턴 1: 180° 화염 방사**: 전방 부채꼴로 지속 화염을 뿜어 플레이어의 접근을 차단하고 진형을 붕괴.
* **패턴 2: 아케인 시즈 레이저 (수정 저격 빔포)**:
  - 3초간 붉은 조준선이 수정을 겨냥하며 에너지를 모음.
  - 발사 시 수정에 치명적인 레이저 관통포 발사!
  - 플레이어가 몸으로 레이저 경로를 막아서 피해를 분산하거나, 보스 뒤통수를 폭딜해 차징을 캔슬시켜야 함.

### 2) 페이즈 2: 워로드 광폭화 본체전 (Berserk Onslaught)
* **HP**: 40,000 / **속도**: 4.0 (초고속 돌진)
* 전차가 파괴되자 분노한 발타자르가 쌍도끼를 들고 탈출하여 직접 전투!
* **패턴 1: 도약 지진파**: 플레이어나 수정의 위치로 높이 뛰어올라 착지 충격파 발생.
* **패턴 2: 광란의 휠윈드**: 쌍도끼를 휘두르며 플레이어를 추적하는 광폭화 돌진.

---

## 🚂 6. Act 2 피날레 이벤트: [질주하는 차원 마차 호위 (Moving Rail-Shooter)]

보스 발타자르를 쓰러뜨리면 요새가 무너지기 시작하며, 원정대는 대기 중이던 **[차원 마차]**에 탑승하여 탈출을 감행합니다!

* **시점 및 연출**:
  - 화면이 초고속 횡스크롤로 전환되며 마차가 오른쪽으로 질주 (배경 지형이 빠르게 흘러감).
  - 마차 위에 마법사, 워리어, 레인저 3명이 탑승.
* **슈팅 메커니즘**:
  - 마차 상공 및 후방에서 쏟아져 나오는 비행 괴수들(가고일 군단, 추격 비행선)을 360도 전방위로 요격.
  - 마차 자체의 내구도(HP)를 지키며 100초간 돌파 성공 시, 차원의 틈새를 뚫고 **Act 3 심연으로 진입**!

---

## 📅 7. 상세 구현 5단계 마일스톤 (Step-by-Step)

| 단계 | 작업 목표 | 상세 구현 항목 |
| :---: | :--- | :--- |
| **Step 1** | **아케인 코어 기반 구축** | • `ArcaneCoreEntity.cs` (순수 도메인 스탯, 피격, 오라 판정)<br>• `ArcaneCoreView.cs` (중앙 수정, 회전 룬 서클, 피격 셰이크, 파괴 연출)<br>• `ArcaneCoreEntityTests.cs` 단위 테스트 작성 및 100% 검증 |
| **Step 2** | **공성 몬스터 4종 & 듀얼 타겟 AI** | • `MonsterType.cs`에 공성 4종 추가 및 스탯 튜닝 데이터 바인딩<br>• `MonsterEntity`에 타겟 대상(`TargetType.Player` vs `TargetType.Core`) 추가<br>• 자폭병 카운트다운/폭발, 방패병 전방 160도 방패 가드, 박격포탄 낙하 로직 구현 |
| **Step 3** | **동료 전술 지휘 시스템** | • `CompanionTacticsController.cs` 구현<br>• `F` 키 및 모바일 HUD 전술 토글 버튼 연동<br>• 워리어 수정 수호 넉백 AI & 레인저 자폭병 최우선 요격 AI |
| **Step 4** | **Act 2 웨이브 매니저 & 보스 발타자르** | • `BastionDefenseController.cs` (Act 2 전용 웨이브 타임라인)<br>• 보스 발타자르 1페이즈(공성 전차) & 2페이즈(광폭화 본체) 구현<br>• 수정 체력 HUD 및 위급 경고 비네트 UI |
| **Step 5** | **차원 마차 피날레 & 루프 완성** | • `MovingRailShooterController.cs` (마차 탑승 초고속 슈팅 연출)<br>• Act 1 클리어 후 Act 2 진입 및 Act 2 클리어 후 승리/Act 3 연결 플로우 통합<br>• 개발자 콘솔(`DevCheatButtonHelper`)에 [Act 2 즉시 테스트] 버튼 추가 |

---

## 📌 문서 유지보수 규칙
- 본 계획서는 형님의 검토 및 승인을 거쳐 코딩 단계로 전환됩니다.
- 한 파일이 700줄을 넘지 않도록 철저히 모듈화(Controller, View, AI Agent 분리)하여 작성합니다.
- 신규 클래스 생성 시 [`APP_MAP.md`](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) 및 서브 맵에 즉시 반영됩니다.
