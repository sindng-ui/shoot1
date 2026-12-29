# 🗺️ HappyShoot Application Map (`APP_MAP`)

> Pure C# Domain과 Unity Presentation이 물리적으로 분리된 고성능 2D Survivors-like 액션 슈팅 게임의 **초경량 2-Depth 마스터 허브**입니다.  
> 세부 클래스·파일·인터페이스는 아래 **7대 카테고리 하위 맵(`docs/app_map/*.md`)**에서 관리합니다 (`APP_MAP.md <= 120줄 / 12 KB`, 하위 맵 `<= 150줄 / 30 KB`).

---

## 📊 현재 프로젝트 스냅샷 (`2026-12-29`)

| 항목 | 현재 상태 |
| :--- | :--- |
| **아키텍처 기준** | **Phase 13~20 전체 완료 (`v2.0.0`)** (난이도 SSOT · 영웅/트라이니티 · 몬스터 8역할군 · 보스 3페이즈/처형 · Act 3·4/야영지 · 재앙 1~10/성물 18/도감/룬초월/시드챌린지 · 밸런스 매트릭스 12/12 KPI PASS) |
| **자동화 테스트** | **615케이스 (103파일: Domain 460/460 PASS + View 155 · 4-어셈블리 컴파일 0에러 · 밸런스 12/12 KPI PASS)** |
| **View 싱글톤** | **8개** (`23 → 11 → 8`, 리플렉션 래칫 `<= 8` LIVE PASS) |
| **정적 CI 가드레일** | **8/8 PASS** (500줄 · 전투누수 0 · Blur 0 · 스텁 0 · SSOT · Resources · 구 스킬뷰 0 · **2-Depth `check_app_map.ps1`**) |
| **필수 가드레일 & 스킬** | [**`important/performance_and_arch_guardrails.md`**](important/performance_and_arch_guardrails.md) · [**`.agents/skills/final-check/SKILL.md`**](.agents/skills/final-check/SKILL.md) (`"최종 점검 해줘"`) |
| **밸런스 & 리포트** | [**`REPORT_PHASE20_BALANCE_MATRIX.md`**](docs/REPORT_PHASE20_BALANCE_MATRIX.md) · [**`REPORT_PHASE13_ARCHITECTURE_REFACTORING_SUMMARY.md`**](docs/REPORT_PHASE13_ARCHITECTURE_REFACTORING_SUMMARY.md) · [**`DESIGN_GAME_CONTENT_MASTER.md`**](docs/DESIGN_GAME_CONTENT_MASTER.md) |

---

## 🏛️ 상위 아키텍처 개요

```mermaid
flowchart LR
    subgraph View["Unity Presentation (HappyShoot.View)"]
        FLOW["Bootstrap & GameFlowDirector (9 Modes)"]
        HERO["HeroRig Strategies, Companions & 9 Bosses"]
        VFX["4 Unified VFX, Audio & Asset Registry"]
        UI["4-Tier Canvas UI, HUD & Sandbox (Zero-Blur)"]
    end
    BUS(["EventBus (0-GC Re-entrancy Safe)"])
    subgraph Domain["Pure C# Domain (HappyShoot.Domain · noEngineReferences)"]
        CORE["Entities, HeroCatalog, Party, SkillIds & Sim"]
        META["Save v4, SkillTree(54), Runes(12), Biomes & Hub"]
    end
    View -->|Bind / Dispatch| Domain
    Domain -->|Publish| BUS
    BUS -->|Observe| View
```

---

## 🧭 빠른 경로 라우팅 (어느 파일을 고쳤을 때 어느 맵을 수정할까?)

| 수정한 소스 경로 | 열어야 할 하위 맵 |
| :--- | :--- |
| `Assets/src/HappyShoot.Domain/{Entities,Combat,Skills,Projectiles,Gems,Chests,Waves,Events,Spatial,Pool,Time,Simulation,Common/IRandomSource.cs}` | [docs/app_map/DOMAIN_CORE_MAP.md](docs/app_map/DOMAIN_CORE_MAP.md) |
| `Assets/src/HappyShoot.Domain/{Session,Progression,Leveling,Forge,Meta,Codex,Save,Achievements,Stats,LevelDesign,Background,Hub,Settings,UI,Common/AppVersion.cs}` | [docs/app_map/DOMAIN_META_MAP.md](docs/app_map/DOMAIN_META_MAP.md) |
| `Assets/src/HappyShoot.View/{Bootstrap,Flow,Modes,Hub,Bastion,SideScroll,Player,CharacterMotion,Companion,Monsters,Save}` | [docs/app_map/VIEW_CORE_AND_MODES_MAP.md](docs/app_map/VIEW_CORE_AND_MODES_MAP.md) |
| `Assets/src/HappyShoot.View/{Projectiles,Effects,Assets,Background,Cameras,Audio,LevelDesign/BattleEvent*,World,Gems,Utils}`, `Assets/Resources/Shaders/*` | [docs/app_map/VIEW_VFX_AUDIO_ASSETS_MAP.md](docs/app_map/VIEW_VFX_AUDIO_ASSETS_MAP.md) |
| `Assets/src/HappyShoot.View/{UI,Config,SkillTree,Forge,Shop,Chests,LevelDesign/Phase10*,LevelDesign/StrategicEventUiView.cs}` | [docs/app_map/VIEW_UI_AND_SANDBOX_MAP.md](docs/app_map/VIEW_UI_AND_SANDBOX_MAP.md) |
| `Assets/tests/*`, `Assets/Editor/*`, `scripts/*`, `.github/workflows/*`, `.agents/skills/*`, `important/*`, `.antigravityignore` | [docs/app_map/TESTS_AND_TOOLS_MAP.md](docs/app_map/TESTS_AND_TOOLS_MAP.md) |
| `docs/{DESIGN_*,REPORT_*,PLAN_*,TEST_RESULTS_*,GITHUB_ACTIONS_SETUP.md,history/*}` | [docs/app_map/DOCS_AND_HISTORY_MAP.md](docs/app_map/DOCS_AND_HISTORY_MAP.md) |

---

## 📂 7대 카테고리 하위 맵 인덱스

| 카테고리 | 하위 맵 | 핵심 관리 범위 |
| :--- | :--- | :--- |
| **⚙️ Domain Core** | [**`DOMAIN_CORE_MAP.md`**](docs/app_map/DOMAIN_CORE_MAP.md) | 영웅·`HeroClassCatalog`·`ExpeditionParty`·몬스터 29종/웨이브·`SkillIds`·`SkillFieldSimulation`·전투 리졸버·`HeadlessBalanceSimulator`·`EventBus`·`SpatialGrid2D` |
| **🗂️ Domain Meta** | [**`DOMAIN_META_MAP.md`**](docs/app_map/DOMAIN_META_MAP.md) | 세션/출격·성좌 54노드·대장간 룬 12종·통합 세이브 v4·메타샵·도감·룰 브레이커/재앙·Act 3~4/무한·바이옴·허브 성역·설정 |
| **🧭 View Core & Modes** | [**`VIEW_CORE_AND_MODES_MAP.md`**](docs/app_map/VIEW_CORE_AND_MODES_MAP.md) | 부트스트랩·`GameFlowDirector` 9모드·허브/요새/마차/횡스크롤·영웅 리그 전략 3종/동료·몬스터 & 9종 보스 패턴 디스패처 |
| **✨ View VFX / Assets / Audio** | [**`VIEW_VFX_AUDIO_ASSETS_MAP.md`**](docs/app_map/VIEW_VFX_AUDIO_ASSETS_MAP.md) | 4종 통합 비-싱글톤 스킬 VFX·타격감(Game Juice)·통합 아트 레지스트리·바이옴/URP 셰이더 5종/카메라·4버스 오디오 |
| **🖥️ View UI & Sandbox** | [**`VIEW_UI_AND_SANDBOX_MAP.md`**](docs/app_map/VIEW_UI_AND_SANDBOX_MAP.md) | 4계층 Canvas·9-Slice·TMP SDF·`F3` 텔레메트리·인게임 HUD·모달/성좌/대장간/도감/챌린지·실시간 샌드박스 |
| **🧪 Tests & Tools** | [**`TESTS_AND_TOOLS_MAP.md`**](docs/app_map/TESTS_AND_TOOLS_MAP.md) | NUnit 615개(103파일)·CI 8대 가드레일·EditMode 러너·밸런스 CLI v2·에디터 파이프라인·`final-check` 스킬·가드레일 문서 |
| **📚 Docs & History** | [**`DOCS_AND_HISTORY_MAP.md`**](docs/app_map/DOCS_AND_HISTORY_MAP.md) | Phase 13~20 종합 보고서·계획/결과서·활성 기능 계획서·7일 경과 아카이브(`docs/history/`) |

---

## 📌 유지보수 규칙

1. **단일 허브 원칙**: 코드·UI·도구를 추가·수정·삭제할 때는 위 **빠른 경로 라우팅 표**에 따라 해당 하위 맵만 갱신합니다(새 하위 맵 신설 시에만 허브 갱신).
2. **1회 완독 용량 상한**: 루트 `APP_MAP.md`는 **`<= 120줄 / <= 12 KB`**, 각 `docs/app_map/*.md`는 **`<= 150줄 / <= 30 KB`**를 유지해 항상 1회 `read_file`로 전체 열람 가능하게 관리합니다.
3. **상대 경로 & 양방향 링크**: 허브와 하위 맵 내부에는 절대 경로(`file:///`)를 금지하고 상대 경로만 사용하며, 모든 하위 맵 상단에 `../../APP_MAP.md` 복귀 링크와 연관 맵 교차 링크를 유지합니다.
4. **자동 검증 & 아카이빙**: `pwsh -File scripts/check_app_map.ps1`(CI 가드레일 #8 통합)로 무결성을 자동 검증하고, 7일 경과 `docs/PLAN_*.md`는 `pwsh -File scripts/archive_old_plans.ps1`로 `docs/history/`에 이관합니다.
