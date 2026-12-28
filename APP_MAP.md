# 🗺️ HappyShoot Application Map (`APP_MAP`)

> Pure C# Domain과 Unity Presentation이 물리적으로 분리된 고성능 2D Survivors-like 액션 슈팅 게임의 **경량 마스터 인덱스**입니다.  
> 세부 클래스·파일·이력은 아래 **7대 카테고리 서브 맵**에서 관리하며, 이 문서는 항상 가볍게 유지합니다 (CI 가드레일 #8: `<= 250줄` · `<= 15 KB`).

---

## 📊 현재 프로젝트 스냅샷 (`2026-12-29`)

| 항목 | 현재 상태 |
| :--- | :--- |
| **아키텍처 기준** | **Phase 13~20 전체 완료 (`v2.0.0`)** (난이도 SSOT · 영웅/트라이니티 · 몬스터 8역할군 · 보스 3페이즈/처형 · Act 3·4/야영지 · 재앙 1~10/성물 18/도감/룬초월/시드챌린지 · **HeadlessBalanceSimulator v2 & 최종 밸런스 폴리싱 12/12 KPI PASS**) |
| **자동화 테스트** | **615케이스 (103파일: Domain 460/460 PASS + View 155 · 스킬 가속/피버/차원문/Pause HUD 가드 8종 추가 · 4-어셈블리 컴파일 0에러 · 밸런스 매트릭스 12/12 KPI PASS)** |
| **View 싱글톤** | **8개** (`23 → 11 → 8`, 리플렉션 래칫 `<= 8` LIVE PASS) |
| **정적 CI 가드레일** | **8/8 PASS** (500줄 · 전투누수 0 · Blur 0 · 스텁 0 · SSOT · Resources · 구 스킬뷰 0 · APP_MAP 경량화) |
| **밸런스 시뮬레이터 v2** | `pwsh -File scripts/run_balance_sim.ps1 -Matrix -GateCheck -Seeds 3 -ReportOut docs/REPORT_PHASE20_BALANCE_MATRIX.md` (**12/12 KPI PASS**) |
| **최종 밸런스 리포트** | [**`docs/REPORT_PHASE20_BALANCE_MATRIX.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/REPORT_PHASE20_BALANCE_MATRIX.md) (Phase 19 Before vs Phase 20 After 12/12 KPI) |
| **종합 리팩토링 보고서** | [**`docs/REPORT_PHASE13_ARCHITECTURE_REFACTORING_SUMMARY.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/REPORT_PHASE13_ARCHITECTURE_REFACTORING_SUMMARY.md) |
| **마스터 컨텐츠 설계도** | [**`docs/DESIGN_GAME_CONTENT_MASTER.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/DESIGN_GAME_CONTENT_MASTER.md) (Phase 14~20 전 구간 완료) |

---

## 🏛️ 상위 아키텍처 개요

```mermaid
flowchart LR
    subgraph View["Unity Presentation (HappyShoot.View)"]
        FLOW["Bootstrap & GameFlowDirector<br/>(9x IGameModeController · 0-Reload Hub)"]
        HERO["HeroRig Strategies & Companions<br/>(SkillVisualTriggerEvent)"]
        VFX["4 Unified VFX Renderers & Audio<br/>(Non-Singleton · Zero-Blur)"]
        UI["UI Core, HUD & Sandbox<br/>(4-Tier Canvas · 9-Slice · F3)"]
        ART["Unified Asset Registry<br/>(Atlas -> Res -> Disk -> Fallback)"]
    end

    BUS(["EventBus<br/>(0-GC Re-entrancy Safe)"])

    subgraph Domain["Pure C# Domain (HappyShoot.Domain · noEngineReferences)"]
        CORE["Entities, HeroClassCatalog,<br/>Dynamic ExpeditionParty & SkillIds"]
        SIM["SkillFieldSimulation, MonsterCatalog(29),<br/>Act1WaveDirector & BalanceSim"]
        META["Save v4, SkillTree(54), Runes(12),<br/>LevelDesign, Hub & Biomes"]
    end

    View -->|Bind / Dispatch| Domain
    Domain -->|Publish Events| BUS
    BUS -->|Observe| View
```

---

## 📂 7대 카테고리 서브 맵

| 카테고리 | 서브 맵 링크 | 핵심 관리 범위 |
| :--- | :--- | :--- |
| **⚙️ Domain Core** | [**`DOMAIN_CORE_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_CORE_MAP.md) | 영웅·`HeroClassCatalog`·동적 `ExpeditionParty`·몬스터 29종/웨이브·`SkillIds`·`SkillFieldSimulation`·전투 리졸버·`HeadlessBalanceSimulator`·이벤트·`SpatialGrid2D` |
| **🗂️ Domain Meta** | [**`DOMAIN_META_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_META_MAP.md) | 세션/출격 모델·성좌 54노드·대장간 룬 12종·통합 세이브 v4·메타샵·룰 브레이커·Act 3~4/무한·바이옴·허브 성역·설정 |
| **🧭 View Core & Modes** | [**`VIEW_CORE_AND_MODES_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_CORE_AND_MODES_MAP.md) | 부트스트랩·`GameFlowDirector` 9모드·허브/요새/마차/횡스크롤·영웅 리그 전략 3종/동료·몬스터 & 9종 보스 패턴 디스패처 |
| **✨ View VFX / Assets / Audio** | [**`VIEW_VFX_AUDIO_ASSETS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_VFX_AUDIO_ASSETS_MAP.md) | 4종 통합 비-싱글톤 스킬 VFX·타격감(Game Juice)·통합 아트 레지스트리·바이옴/셰이더/카메라·오디오 버스 |
| **🖥️ View UI & Sandbox** | [**`VIEW_UI_AND_SANDBOX_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_UI_AND_SANDBOX_MAP.md) | 4계층 Canvas·9-Slice·TMP SDF·`F3` 텔레메트리·인게임 HUD(보스 브레이크 바/처형 컷인)·모달/성좌/대장간·샌드박스 |
| **🧪 Tests & Tools** | [**`TESTS_AND_TOOLS_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/TESTS_AND_TOOLS_MAP.md) | NUnit 615개(103파일)·CI 8대 가드레일·Unity 6 EditMode 러너·CLI 밸런스 시뮬레이터 v2(`-Matrix -GateCheck`)·에디터 파이프라인·GitHub Actions |
| **📚 Docs & History** | [**`DOCS_AND_HISTORY_MAP.md`**](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOCS_AND_HISTORY_MAP.md) | Phase 13 종합 보고서·Stage 0~5 계획/결과서·활성 기능 계획서·7일 경과 아카이브(`docs/history/`) |

---

## 📌 유지보수 규칙

1. **메인 허브 경량 유지**: 신규 파일/UI/로직 목록이나 Phase별 상세 변경 이력을 본 파일에 직접 누적하지 말고, 위 **7대 서브 맵** 중 해당하는 파일에 기록합니다.
2. **수정 후 즉시 보고**: 서브 맵을 갱신할 때마다 변경된 문서와 핵심 내용을 형님께 함께 안내합니다.
3. **자동 감시**: `scripts/ci_run_domain_tests.ps1` **가드레일 #8**이 `APP_MAP.md <= 250줄` 및 `<= 15 KB`를 자동 검증합니다.
4. **계획서 아카이빙**: 작성 후 7일이 지난 `docs/PLAN_*.md`는 `docs/history/`로 이동하고 `DOCS_AND_HISTORY_MAP.md`에 반영합니다.
