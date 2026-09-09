# 🔥 화염구(Fireball) 고품질 PNG 에셋 적용 및 VFX 연출 고도화 계획서

## 1. 개요
형님께서 생성해 주신 3장의 고품질 화염구 PNG 에셋(`fireball_comet.png`, `fireball_explosion.png`, `icon_fireball.png`)을 게임에 완벽히 연동하여, 기존 도트(Pixel-art) 그래픽을 최상급 비주얼로 업그레이드합니다.
검은색 배경 누끼/알파 추출, 코멧 비행 피벗 및 Bounding Box 크롭, 런타임 하이브리드 로더 확장, 스케일/회전 연출 보정을 포함합니다.

---

## 2. 세부 작업 항목

### 2.1. 에셋 전처리 파이프라인 (Node.js `pngjs` 기반)
- **스크립트**: `scratch/process_fireball_assets.js`
- **화염구 코멧 (`fireball_comet.png`)**:
  - 검정색(#000000) 배경을 휘도 기반 알파 투명 채널로 분리 (un-premultiply로 불꽃 색감 선명도 극대화)
  - 상하 빈 검은 여백을 타이트하게 크롭하여 바운딩 박스 최적화
  - 코멧 헤드(우측 백열 코어)의 위치를 측정하여 엔진 피벗 포인트(예: `Vector2(0.82f, 0.5f)`) 계산
  - 결과물: `Assets/Resources/skills/FireBall/fireball_comet_ready.png`
- **화염 폭발 (`fireball_explosion.png`)**:
  - 검은색 배경 알파 추출 (외곽의 미세 불똥/연기 스모크 페이드 보존)
  - 중앙 대칭(피벗 `Vector2(0.5f, 0.5f)`) 정렬
  - 결과물: `Assets/Resources/skills/FireBall/fireball_explosion_ready.png`
- **화염구 스킬 아이콘 (`icon_fireball.png`)**:
  - 룬 스톤 프레임 모서리 투명화 및 UI 최적화
  - 결과물: `Assets/Resources/skills/FireBall/icon_fireball_ready.png`

### 2.2. 고품질 스프라이트 로더 확장 (`CustomSkillSpriteLoader.cs`)
- `GetOrCreateFireballCometSprite()`:
  - `skills/FireBall/fireball_comet_ready` 우선 로드
  - 커스텀 피벗 적용 (헤드 중심)
  - 부재 시 기존 `WizardSkillSpriteHelper.GetOrCreateFireballCometSprite()`로 자동 폴백
- `GetOrCreateFireballExplosionSprite()`:
  - `skills/FireBall/fireball_explosion_ready` 우선 로드
  - 중앙 피벗 적용
  - 부재 시 기존 절차적 스프라이트로 자동 폴백
- `GetOrCreateFireballIconSprite()`:
  - `skills/FireBall/icon_fireball_ready` 로드
  - `WizardSpriteHelper.GetOrCreateMagicIcon("fireball")` 호출 시 고품질 커스텀 아이콘 우선 적용

### 2.3. 인게임 뷰 연출 튜닝 (`FireballSkillManagerView.cs` & `MeteorStrikeManagerView.cs`)
- `_cometSprite`, `_explosionSprite`를 `CustomSkillSpriteLoader`를 통해 획득하도록 바인딩
- 고해상도 에셋에 알맞은 인게임 스케일 조정 (발사체 비행 스케일 및 폭발 팽창 연출 최적화)
- 기존 파티클(비행 엠버 스파크, 폭발 파편)과의 환상적인 블렌딩 유지

### 2.4. 검증 계획
- 단위 테스트(`dotnet test`)를 통한 무결성 확인 (기존 140+ 테스트 100% 통과)
- 스크립트 실행 후 투명 알파 및 바운딩 박스 확인
- 인게임 실행 준비 완료 검증

---

## 3. APP_MAP.md 반영 계획
- `docs/app_map/VIEW_MAP.md` 및 `APP_MAP.md`에 Fireball 고화질 PNG 에셋 파이프라인 명세 업데이트
