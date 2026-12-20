# [구현 계획] 몬스터 스탯 튜닝 샌드박스 전체 보스 조절 확장

몬스터 스탯 튜닝 샌드박스에 현재 고블린 킹(Boss 1)만 등록되어 있던 보스 목록을 확장하여, **게임 내 존재하는 모든 보스(Phase 1 고블린 킹, Phase 2 드래곤 핀드, Phase 3 아크리치 말라카르, 횡스크롤 차원의 핵)** 의 체력, 이동속도, 공격력, 경험치, 골드, 외형 크기 및 특수 패턴(광선/장판)을 실시간으로 조절하고 파일에 영구 저장할 수 있도록 구현합니다.

---

## 1. 개요 및 대상 보스 목록

| 보스 구분 | 보스명 | 출현 스테이지 | 주요 조절 스탯 |
| :--- | :--- | :--- | :--- |
| **보스 1** | 👹 **고블린 킹** (Goblin King) | Phase 1 (1회차 보스) | 체력, 속도, 접촉피해, EXP, 골드, 크기, 광선 주기/피해, 장판 주기/피해/반경 |
| **보스 2** | 🐉 **드래곤 핀드** (Dragon Fiend) | Phase 2 (2회차 보스) | 체력, 속도, 접촉피해, EXP, 골드, 크기, 광선 주기/피해, 장판 주기/피해/반경 |
| **보스 3** | 💀 **아크리치 말라카르** (Arch-Lich) | Phase 3 (최종 보스) | 대용량 체력(최대 20만), 속도, 접촉피해, EXP, 골드, 크기, 광선/장판 패턴 |
| **차원 보스** | 🔮 **차원의 핵** (Dimensional Void Core) | 횡스크롤 차원 모드 (300m) | 체력, 접촉피해, EXP, 골드, 외형 크기 |

---

## 2. 사용자 검토 필요 사항

> [!NOTE]
> - **2단(2행) 서브탭 UI 구성**:
>   일반 몬스터 7종(슬라임~흑기사)과 보스 4종(고블린킹, 드래곤핀드, 아크리치, 차원의핵)으로 총 11개 탭이 됩니다. 한 줄에 11개를 욱여넣으면 글자가 심하게 뭉개지므로, **1행(일반 몬스터 7종)** 과 **2행(보스 몬스터 4종)** 으로 2단 배치하여 가독성을 극대화합니다.
> - **인게임 스폰 및 세이브 데이터 연동**:
>   샌드박스에서 수정한 보스들의 스탯(체력, 데미지, 골드 등)은 `SkillConfigRepository`를 통해 영구 저장되며, 인게임에서 해당 보스가 출현할 때 핫리로드된 설정값이 즉시 반영됩니다.

---

## 3. 변경 상세 계획

### [Component: Domain Entities & Config]

#### [MODIFY] [MonsterTuningConfig.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterTuningConfig.cs)
- `MonsterTuningConfigData`에 신규 보스 필드 추가:
  - `public BossStatConfig Boss2`: Phase 2 드래곤 핀드 기본값 (`hp: 7500f, speed: 2.6f, damage: 50f, exp: 200, gold: 800`)
  - `public BossStatConfig Boss3`: Phase 3 아크리치 말라카르 기본값 (`hp: 45000f, speed: 2.8f, damage: 80f, exp: 800, gold: 3000`)
  - `public MonsterStatConfig VoidCore`: 횡스크롤 차원의 핵 기본값 (`hp: 3000f, speed: 0f, damage: 15f, exp: 50, gold: 200`)
- `GetVisualScale(MonsterType type)`에 `Boss2`, `Boss3` 외형 배율 분기 연결.

#### [MODIFY] [MonsterType.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain/Entities/MonsterType.cs)
- `MonsterDefinition.FromConfig`에서 `MonsterType.Boss2`와 `MonsterType.Boss3`의 `cfg.Boss2`, `cfg.Boss3` 매핑 추가.

---

### [Component: Presentation & Sandbox UI]

#### [MODIFY] [SkillTuningUiBuilder.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningUiBuilder.cs)
- `CreateMonsterSubTabs`:
  - 1행(-174f, 7개): `[ 슬라임 | 박쥐 | 해골 | 골렘 | 화염임프 | 독거미 | 흑기사 ]`
  - 2행(-199f, 4개): `[ 👹고블린킹 | 🐉드래곤핀드 | 💀아크리치 | 🔮차원의핵 ]`
  - 보스 버튼은 붉은/황금빛 테두리 강조 스타일 적용.

#### [MODIFY] [SkillTuningUiView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningUiView.cs)
- `SetMonsterSubTabsVisible(bool visible)`:
  - 몬스터 탭 선택 시 기존 레벨 선택기뿐 아니라 상단 유틸리티 툴바(난사모드 등)도 깔끔하게 숨겨서 2단 몬스터 서브탭과 영역이 겹치지 않도록 정돈.

#### [MODIFY] [SkillTuningRowConfigurator.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningRowConfigurator.cs)
- `ConfigureMonsterRows`:
  - `case 7`: 👹 고블린 킹 (보스 1) - `mConfig.Boss`
  - `case 8`: 🐉 드래곤 핀드 (보스 2) - `mConfig.Boss2` (공통 스탯 + 광선 주기/피해, 장판 주기/피해/반경)
  - `case 9`: 💀 아크리치 말라카르 (보스 3) - `mConfig.Boss3` (공통 스탯: HP 최대 20만 + 광선/장판)
  - `case 10`: 🔮 차원의 핵 (횡스크롤 보스) - `mConfig.VoidCore` (공통 스탯: HP, 피해량, EXP, 골드, 크기)

---

### [Component: In-Game Boss Spawners]

#### [MODIFY] [MonsterSpawnerView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MonsterSpawnerView.cs)
- Boss 2 (`Dragon Fiend`) 스폰 시 `monsterCfg.Boss2` 설정값 주입.
- Boss 3 (`Arch-Lich Malakar`) 스폰 시 `monsterCfg.Boss3` 설정값 주입.

#### [MODIFY] [SideScrollMonsterSpawner.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollMonsterSpawner.cs)
- `차원의 핵` 스폰 시 `SkillConfigRepository.Instance.GetConfig()?.Monsters?.VoidCore` 설정값 주입.

---

### [Component: Documentation]

#### [NEW] [PLAN_ALL_BOSSES_STAT_TUNING_SANDBOX.md](file:///k:/unityprojects/shoot1/shoot1/docs/PLAN_ALL_BOSSES_STAT_TUNING_SANDBOX.md)
- docs 폴더에 본 계획서 저장.

#### [MODIFY] [APP_MAP.md](file:///k:/unityprojects/shoot1/shoot1/APP_MAP.md) / [VIEW_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/VIEW_MAP.md) / [DOMAIN_MAP.md](file:///k:/unityprojects/shoot1/shoot1/docs/app_map/DOMAIN_MAP.md)
- 전체 보스 튜닝 및 인게임 동기화 내역 문서 반영.

---

## 4. 검증 계획

### 1. 코드 무결성 및 700줄 규칙 준수
- 수정 대상 모든 파일의 라인 수 확인 (현재 112~516줄로 모두 700줄 이하 유지).
- 컴파일 에러 여부 확인.

### 2. 샌드박스 UI 및 조절 기능 검증
- 샌드박스 몬스터 탭 진입 시 2단 서브탭이 깔끔하게 표시되는지 확인.
- 고블린 킹, 드래곤 핀드, 아크리치 말라카르, 차원의 핵 각 탭을 클릭했을 때 해당하는 슬라이더들이 정상 생성되고 값 변경이 반영되는지 확인.
- 파일 저장(`Save Config`) 및 복원(`Restore Config`) 시 4대 보스의 모든 수치가 정상 저장/로드되는지 확인.

### 3. 인게임 보스 스폰 스탯 검증
- 각 페이즈 보스 및 횡스크롤 차원의 핵 스폰 시 샌드박스에서 설정한 HP, 대미지, 크기, 경험치, 골드가 올바르게 적용되는지 확인.
