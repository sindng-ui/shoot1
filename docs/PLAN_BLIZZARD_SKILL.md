# 🌨️ 신규 얼음 마법 [블리자드 (Blizzard)] 구현 계획서

## 1. 개요
- **목적**: 기존 `FrostNova`(프로스트 노바)를 비활성화하고, 특정 목표 위치에 소환되어 지속 범위 피해와 감속(Slow)을 부여하며 처치 시 얼음 파편으로 산산조각 나는 신규 얼음 마법 **`Blizzard`(블리자드)** 스킬 구현.
- **주요 요구사항**:
  1. 목표 위치에 범위 공격(AoE)으로 블리자드가 시전됨.
  2. 범위 내 적 피격 시 지속 대미지 + 감속(Slow) 상태이상 부여.
  3. 피격 후 처치 시 기존 시스템(`MonsterShatteredEvent`)과 동일하게 얼음 파편이 사방으로 튀며 산산조각(`Shatter`) 사망.
  4. 샌드박스 UI(`[전투 & 밸런스 샌드박스]`)에 블리자드 스킬 실시간 파라미터 조절 슬라이더 추가.
  5. `FrostNova`는 향후 사용을 위해 코드는 보존하되 비활성화(Disable) 처리.
  6. 마법사의 시작 스킬 선택창(`StartSkillSelectorView`) 및 게임 중 레벨업 보상 풀(`SkillRewardManager`)에 `FrostNova` 대신 `Blizzard` 등장.
  7. 고화질 이미지 에셋 제작을 위한 최적화 이미지 프롬프트(Image Prompt) 가이드 제공.

---

## 2. 아키텍처 및 세부 설계

### A. Pure C# Domain Layer (`HappyShoot.Domain`)
1. **신규 이벤트 (`MagicEvents.cs`)**:
   - `BlizzardExecutedEvent(Vector2D CenterPosition, float Radius, float Duration, float TickInterval, float DamagePerTick, float SlowFactor, float ChillDuration)`
2. **신규 스킬 이펙트 (`BlizzardEffect.cs`)**:
   - `ISkillEffect`, `ILevelableEffect` 구현
   - 필드: `BaseDamage` (틱당 대미지), `Radius` (눈보라 반경), `Duration` (눈보라 지속 시간), `TickInterval` (타격 주기), `SlowFactor` (감속 계수, 예: 0.40f -> 60% 슬로우), `ChillDuration` (오한 지속 시간)
   - `OnLevelUp(level)`: 레벨별 반경, 지속시간, 틱 대미지 스케일링
   - `ApplyEffect(context, targetPositions)`: 목표 위치(또는 가장 가까운 적)를 중심으로 `BlizzardExecutedEvent` 발행
3. **설정 모델 (`SkillConfigModels.cs`)**:
   - `BlizzardConfig` 클래스 정의 (Damage: 18f, Radius: 3.2f, Duration: 3.0f, TickInterval: 0.30f, SlowFactor: 0.40f, ChillDuration: 2.5f, Cooldown: 3.0f, CameraShake: 0f)
   - `SkillConfigData`에 `public BlizzardConfig Blizzard = new BlizzardConfig();` 필드 추가
4. **캐릭터 팩토리 (`PlayerClassFactory.cs`)**:
   - 마법사 시작 스킬에 `startSkillId == "blizzard"` 지원 (기존 `frost_nova` 대체)

---

### B. Presentation Layer (`HappyShoot.View`)
1. **블리자드 전용 연출 및 타격 매니저 (`BlizzardManagerView.cs` - NEW)**:
   - `ArrowRainManagerView`와 유사한 고성능 0-할당 풀링 구조:
     - 마법진 인디케이터(빙결 룬 서클): 바닥에서 은은하게 회전하며 펄스
     - 회오리 눈보라 볼텍스(Swirling Frost Wind): 빙글빙글 회전하는 눈보라 구름
     - 낙하하는 얼음 고드름(Falling Icicles): 하늘에서 날카로운 얼음 기둥이 떨어져 바닥에 꽂히며 폭발
   - 지속 시간 동안 매 `TickInterval`마다 반경 내 몬스터 쿼리:
     - `monster.ApplyChill(chillDuration, slowFactor)` 적용 (감속 상태이상)
     - `monster.TakeDamage(damagePerTick, isCrit, DamageType.Ice)` 호출
     - 몬스터 사망 시 `MonsterEntity.cs` 내부 로직에 의해 `wasChilled == true`이므로 자동으로 `MonsterShatteredEvent` 발행 -> `MagicSkillManagerView`에서 8방향 얼음 파편 비산 연출 자동 작동!
2. **블리자드 스프라이트 헬퍼 (`BlizzardSpriteHelper.cs` - NEW)**:
   - `icon_blizzard`: 차가운 네온 시안 & 딥 바이올렛의 아케인 눈보라 룬 아이콘
   - `blizzard_rune_circle`: 바닥 눈꽃 룬 마법진
   - `blizzard_vortex`: 회전하는 눈보라 바람
   - `blizzard_icicle`: 낙하하는 날카로운 빙정 고드름
   - `Assets/Resources/skills/Blizzard/`에 커스텀 PNG 파일이 존재할 경우 자동 로딩, 없을 경우 아름다운 절차적 프로시저럴 픽셀아트 자동 생성 폴백
3. **시작 마법 선택창 (`StartSkillSelectorView.cs`)**:
   - 마법사 시작 스킬 목록에서 `frost_nova` 제거, `blizzard` 추가
   - 옵션 명: `🌨️ 블리자드`, 설명: `목표 위치에 혹한의 눈보라를 소환하여 지속 범위 피해와 동결 감속`, 스탯: `사거리 8.0 | 쿨다운 3.0s | 위력 18/틱 (광역 동결 눈보라)`
4. **스킬 보상 풀 및 진화 (`SkillRegistryHelper.cs`)**:
   - `frost_nova` 등록 주석 처리(비활성화)
   - `blizzard` 스킬 등록 (`new ClosestEnemyTargeter()`, `range: 8.0f`)
   - 진화 레시피: `blizzard` + `passive_heart` -> `blizzard_nova` (블리자드 노바)
5. **샌드박스 UI 연동**:
   - `SkillTuningUiBuilder.cs`: 마법사 탭 첫 번째 줄에 `blizzard` 추가
   - `SkillTuningRowConfigurator.cs`: `blizzard` 전용 슬라이더 행 연결 (Damage, Radius, Duration, TickInterval, SlowFactor, ChillDuration, Cooldown, CameraShake)
   - `SkillTuningMemoryCache.cs` & `SkillLiveApplier.cs`: 블리자드 실시간 파라미터 핫 리로딩 동기화
   - `CameraFollowView.cs`: 블리자드 카메라 셰이크 스케일 지원
   - `DevSkillSelectorUiView.cs`: 치트 콘솔 액티브 무기 목록에 `blizzard` 추가
6. **부트스트랩 연동 (`GameBootstrap.cs`)**:
   - `BlizzardManagerView` 인스턴스화 및 이벤트 버스 연결

---

## 3. 500줄/700줄 이하 엄수 및 모듈화 계획
- 신규 파일:
  - `BlizzardEffect.cs`: 약 85줄 (Domain)
  - `BlizzardManagerView.cs`: 약 230줄 (View)
  - `BlizzardSpriteHelper.cs`: 약 180줄 (View)
- 기존 파일 라인 수 엄수:
  - `GameBootstrap.cs`: 472 -> 476줄 (500줄 이하 안전)
  - `SkillTuningUiBuilder.cs`: 448 -> 450줄 (500줄 이하 안전)
  - `SkillTuningMemoryCache.cs`: 249 -> 260줄 (500줄 이하 안전)
  - `SkillLiveApplier.cs`: 460 -> 472줄 (500줄 이하 안전)
  - `SkillTuningRowConfigurator.cs`: 496줄 -> 마법사 전용 튜닝을 `SkillTuningWizardConfigurator.cs`로 깔끔하게 위임하여 450줄 이하로 슬림화!

---

## 4. 이미지 에셋 프롬프트 (Image Prompts Guide)
1. **블리자드 스킬 아이콘 (`icon_blizzard_ready.png`)**
   - `Prompt`: "A square video game skill icon of a blizzard spell, glowing cyan ice storm swirling around a sharp diamond frost crystal, arcane winter magic, dark indigo background, pixel art / stylized 2D clean vector game asset, vibrant lighting, 512x512, transparent PNG background"
2. **지면 눈꽃 마법진 (`blizzard_rune_circle.png`)**
   - `Prompt`: "Top-down view circular magic rune circle for an ice frost blizzard zone, glowing ornate crystalline snowflake mandala patterns, icy blue cyan neon glow, clean circular decal for 2D game floor, transparent PNG background, high contrast"
3. **회오리 눈보라 볼텍스 (`blizzard_vortex.png`)**
   - `Prompt`: "Top-down view of a swirling icy blizzard vortex, spiraling frost winds, small flying ice shards and snow mist, glowing light cyan and deep arctic blue, soft transparent edge, 2D game VFX texture, transparent PNG background"
4. **낙하 고드름 (`blizzard_icicle.png`)**
   - `Prompt`: "A vertical razor-sharp magical glacial icicle spike, glowing frosted crystal with jagged edges, translucent cyan ice core with white highlights, fantasy RPG projectile, 2D game sprite, transparent PNG background"

---

## 5. 검증 계획
1. **컴파일 및 단위 테스트 검증**:
   - `WizardSkillsTests.cs`에 `Blizzard_CreatesStormZone_TicksDamageAndSlowsEnemies` 테스트 추가 및 전체 통과 확인
2. **게임 플레이 및 샌드박스 검증**:
   - 마법사 시작 시 `StartSkillSelectorView`에 `🌨️ 블리자드`가 기본 선택지로 등장하는지 확인
   - 목표 적 위치에 눈보라 마법진 소환, 지속 대미지 및 슬로우 확인
   - 몬스터 사망 시 기존처럼 시원하게 얼음 파편으로 깨지며 죽는지 확인
   - 샌드박스 UI에서 블리자드 스탯 실시간 조절 및 파일 저장 정상 작동 확인
3. `APP_MAP.md` 및 `docs/TEST_RESULTS_BLIZZARD_SKILL.txt` 작성
