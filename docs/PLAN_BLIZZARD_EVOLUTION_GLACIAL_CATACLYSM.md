# ❄️ 블리자드 신규 진화 스킬: 글레이셜 카타클리즘 (Glacial Cataclysm) 구현 계획서

## 1. 개요 및 배경
- **문제점**:
  - 현재 블리자드 Lv.5 달성 시 하트 펜던트와 결합하여 진화하는 스킬이 과거 프로스트노바 기반의 `blizzard_nova`(단발성 팽창 파동 + 8발 파편 발사)로 연결되어 있음.
  - 블리자드의 핵심 아이덴티티인 "설치형 지속 폭풍 & 낙하 고드름"의 손맛과 쾌감이 진화 시 단발 폭발로 끊겨버림.
- **목표**:
  - 블리자드의 설치형 영역 지속 폭풍 콘셉트를 정통 계승하면서도, **압도적인 위력과 특별한 3단 기믹(중력 흡인 + 거대 빙하창 폭격 + 종료 시 광역 파쇄 폭발)**을 탑재한 신규 궁극 진화 스킬 **`glacial_cataclysm` (글레이셜 카타클리즘 / 대빙하기 영구동토)**을 개발하고 진화 레시피를 연결함.

---

## 2. 스킬 디자인 & 3대 특별 기믹

### 🌟 스킬 기본 제원
- **ID**: `glacial_cataclysm`
- **스킬명**: **글레이셜 카타클리즘 (Glacial Cataclysm)**
- **진화 조건**: 블리자드 Lv.5 + 하트 펜던트 (`passive_heart`)
- **기본 반경**: 6.0m (기존 블리자드 3.2m 대비 약 1.8배 광역)
- **지속 시간**: 5.0초 (기존 3.0초 대비 대폭 연장)
- **틱 간격**: 0.20초 (고속 다단 히트)
- **둔화율**: 60% (이속 0.40배) + 중력 흡인

### 🎯 3대 특별 기믹 (Special Mechanics)
1. **🌀 중력 볼텍스 흡인 (Vortex Gravity Pull)**:
   - 폭풍 중심부를 향해 회오리바람이 주변 몬스터들을 서서히 장판 중앙으로 끌어당김.
   - 적들이 흩어지지 않고 중심부로 응축되어 다음 타격들을 한 번에 집중 타격받음.
2. **🗡️ 거대 만년설 빙하창 폭격 (Giant Glacial Spikes)**:
   - 일반 고드름 외에, 1.2초마다 3배 거대한 '빙하 대창(Giant Glacial Spike)'이 지면을 쾅! 내리꽂힘.
   - 착탄 시 반경 2.5m 스플래시 대미지 및 **1.5초간 완전 동결 (100% 둔화 / 이동 정지)** 부여.
3. **💥 대빙하기 파쇄 폭발 (Cataclysm Shatter Burst)**:
   - 지속시간 5.0초가 끝나는 순간, 장판 전체의 룬 마법진이 눈부시게 빛난 뒤 쾅! 터지며 장판 내 모든 적에게 대규모 폭발 피해를 입히고 사방 8방향으로 날카로운 얼음 파편(Glacial Shards)을 비산시킴.

---

## 3. 세부 파일별 변경 계획

### [Domain Layer]
1. `GlacialCataclysmEffect.cs` (신규, ~120줄)
   - `ISkillEffect` 구현
   - 틱 대미지, 둔화, 중심부 흡인력 벡터 부여, 거대 빙하창 착탄 시 완전 동결, 종료 시 파쇄 폭발 대미지 계산
2. `MagicEvents.cs` (수정, ~220줄)
   - `GlacialCataclysmExecutedEvent` 도메인 이벤트 추가
3. `SkillConfigModels.cs` (수정, ~470줄)
   - `GlacialCataclysmConfig` 모델 추가 (Damage, Radius, Duration, TickInterval, PullForce, ShatterDamage, Cooldown, DecalOpacity 등)

### [Presentation View Layer]
1. `GlacialCataclysmManagerView.cs` (신규, ~380줄)
   - 0-GC 오브젝트 풀링 기반
   - 거대 룬 서클 장판 데칼, 중력 소용돌이 볼텍스, 거대 빙하창 낙하 궤적 및 착탄 이펙트, 종료 시 파쇄 충격파 연출
2. `GameBootstrap.cs` (수정, ~490줄)
   - `GlacialCataclysmManagerView` 인스턴스화 및 라이프사이클 관리
3. `SkillRegistryHelper.cs` (수정, ~245줄)
   - `blizzard` 진화 레시피를 `glacial_cataclysm`으로 등록

### [UI & Sandbox Layer]
1. `SkillLiveApplier.cs` (수정, ~510줄)
   - `glacial_cataclysm` 샌드박스 핫리로드 케이스 추가
2. `SkillTuningRowConfigurator.cs` / `SkillTuningWizardConfigurator.cs` (수정)
   - 샌드박스 마법사 탭에 글레이셜 카타클리즘 전용 튜닝 행 추가
3. `DevSkillSelectorUiView.cs` (수정)
   - 개발자 치트 모달에 신규 스킬 즉시 습득 버튼 추가

---

## 4. 검증 계획
1. 단위 테스트 및 정적 컴파일 검증
2. 파일 줄 수 검증 (모든 신규/수정 파일 700줄 미만 준수)
3. 샌드박스 및 인게임 동작 테스트:
   - 블리자드 5렙 + 하트 펜던트 획득 시 진화 팝업에 "글레이셜 카타클리즘" 등장 확인
   - 시전 시 거대 장판 생성, 몬스터 흡인, 거대 빙하창 낙하 및 동결, 종료 시 파쇄 폭발 확인
   - 샌드박스에서 수치 실시간 조절 및 영구 저장 확인
