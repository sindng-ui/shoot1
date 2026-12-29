# 📋 구현 계획서: APP_MAP 2-Depth 고도화 & `final-check`("최종 점검 해줘") 스킬 구축

> 작성일: `2026-12-29` · 대상: HappyShoot (`shoot1`) · 참조: `jjdr` 프로젝트

## 1. 목적 및 배경
1. `jjdr` 프로젝트의 2-Depth `APP_MAP` 문서화 체계(`APP_MAP.md` 허브 + `docs/app_map/*.md` 하위 맵 + 자동 검증 스크립트)와 현재 `shoot1`의 문서를 비교 점검하고 부족한 항목을 보강합니다.
2. `jjdr`의 `.agents/skills/final-check/SKILL.md`("최종 점검 해줘") 스킬을 참조하여 Unity 6 + Pure C# Domain + URP 2D 환경에 최적화된 HappyShoot 맞춤형 최종 점검 스킬을 구축합니다.

## 2. 점검에서 발견된 주요 격차
- `docs/app_map/TESTS_AND_TOOLS_MAP.md`가 `52.8 KB`(117줄)로 1회 `read_file` 상한(45 KB) 및 `jjdr` 하위 맵 상한(30 KB) 초과
- `APP_MAP.md`(10건)와 `docs/app_map/DOCS_AND_HISTORY_MAP.md`(63건)에 하드코딩된 `file:///` 절대 경로 링크 존재
- `APP_MAP.md`에 소스 경로 → 하위 맵 1:1 빠른 라우팅 표 및 하위 맵 간 교차 링크 부재
- `scripts/ci_run_domain_tests.ps1` #8이 루트 파일 크기만 검사하며, Linux CI용 `scripts/ci_run_domain_tests.sh`에는 #7·#8 자체가 누락됨
- `important/` 필수 숙지 가드레일 폴더, `.agents/skills/final-check/SKILL.md`, 7일 계획서 아카이브 스크립트, `.antigravityignore` 부재

## 3. 실행 항목
1. **가드레일 & 컨텍스트 최적화**: `important/performance_and_arch_guardrails.md`, `.antigravityignore` 생성
2. **맞춤형 스킬**: `.agents/skills/final-check/SKILL.md` 생성 (Zero-GC & Memory / CPU & Simulation / Rendering·UI·Audio / Architecture & Regression 4축 감사 + 자동 검증 연동)
3. **7일 계획서 아카이빙**: `scripts/archive_old_plans.ps1` 생성 및 `2026-12-22` 작성 계획서 2건(`PLAN_PHASE5_CONTENT_AND_EXPANSION.md`, `PLAN_PHASE6_GAME_JUICE_OVERHAUL.md`)을 `docs/history/`로 이관
4. **APP_MAP 2-Depth 고도화**: `APP_MAP.md` 빠른 경로 라우팅·상대 링크 전환, `TESTS_AND_TOOLS_MAP.md` 30 KB 미만 경량화, 전 하위 맵 교차 링크·누락 파일 반영
5. **자동 검증 & CI 동기화**: `scripts/check_app_map.ps1` 신설 및 `ci_run_domain_tests.ps1`/`.sh` 가드레일 #7·#8 동기화

## 4. 검증 기준
- `pwsh -File scripts/check_app_map.ps1` PASS (허브 `<= 120줄/12 KB`, 하위 맵 전원 `<= 150줄/30 KB`, `file:///` 0건, 깨진 링크 0건, 고아 맵 0건, 인프라/도구 커버리지 100%)
- `pwsh -File scripts/ci_run_domain_tests.ps1` PASS (8/8 가드레일 + Domain NUnit 460/460)
- `pwsh -File scripts/archive_old_plans.ps1 -DryRun` 0건 확인
- `Assets/src/`, `Assets/tests/` 무변경(게임 코드 리그레션 0)
