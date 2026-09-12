# ❄️ 블리자드 장판 시각적 조화 개선 및 투명도 튜닝 구현 계획서

## 1. 개요 및 배경
- **현상 및 문제점**:
  - 현재 블리자드 장판(마법진 룬 서클)의 불투명도가 기본 75%~80%로 너무 높고, 색상이 쨍한 고채도 네온 블루여서 화면의 시선을 독점(시선 강탈)하고 있음.
  - 플레이어, 동료, 몬스터, 대미지 텍스트, 다른 스킬의 투사체 및 베기 이펙트가 장판에 가려져 전투 상황 파악이 어려움.
  - 스킬 반경(Radius)이 커질수록 화면 대부분을 새파란 마법진이 덮어버리는 문제 발생.
- **개선 목표**:
  1. **시각적 조화(Visual Harmony)**: 장판 마법진의 기본 투명도를 30%~35% 수준의 은은한 바닥 프로스트 룬 아우라로 완화하고, 색상을 부드러운 소프트 프로스트 톤으로 조정하여 캐릭터/몬스터/타격 이펙트가 돋보이도록 개선.
  2. **부드러운 페이드인/아웃**: 시전 시 0.25초 페이드인, 종료 시 0.5초 페이드아웃을 적용해 시각적 피로도 감소.
  3. **샌드박스 UI 투명도 조절 옵션 추가**: `🎨 장판 투명도 (Decal Opacity %: 10~100%)` 옵션을 탑재하여 사용자가 원하는 농도로 실시간 조절 및 영구 저장(`SkillConfigData`) 지원.
  4. **중앙부 시야 확보**: 마법진 중앙 눈꽃 영역을 은은하게 투과시켜 캐릭터와 몬스터가 겹치는 핵심 교전 구역의 시야 확보.

---

## 2. 추가 제안 아이디어 (User Rules 준수)
1. **외곽 룬 테두리 강조 & 내부 소프트 블렌딩 (Outer Ring Emphasis)**:
   - 마법진이 거대해져도(반경 5~8m) 바닥 전체가 푸른 판으로 변하지 않고, '스킬 유효 범위'를 나타내는 외곽 원형 룬 링이 깔끔하게 경계를 잡아주어 시인성과 심미성을 동시에 만족시킵니다.
2. **실시간 핫 리로딩 동기화**:
   - 샌드박스에서 슬라이더를 움직이면 필드에 이미 펼쳐진 마법진의 투명도도 실시간으로 0.0초 딜레이로 즉각 반응합니다.

---

## 3. 세부 설계 및 수정 대상 파일

### A. Pure C# Domain Layer (`HappyShoot.Domain`)
1. **`SkillConfigModels.cs`**:
   - `BlizzardConfig`에 `public float DecalOpacity = 0.35f;` 필드 추가 (기본값 35%).
   - Unity `JsonUtility`에 의해 자동 직렬화되어 세이브 파일에 영구 보존.

### B. Presentation Layer (`HappyShoot.View`)
1. **`BlizzardManagerView.cs`**:
   - 기본 룬 서클 컬러를 쨍한 네온(`0.40f, 0.88f, 1.0f, 0.80f`)에서 은은하고 세련된 소프트 프로스트(`0.55f, 0.82f, 0.95f, 0.35f`)로 조정.
   - `BlizzardZone`에 `public float DecalOpacity;` 필드 추가.
   - `SetDecalOpacity(float opacity)` 실시간 조절 메서드 구현.
   - `OnBlizzardExecuted`: 설정된 `DecalOpacity`를 반영하여 마법진 알파 초기화.
   - `Update()` 페이드 로직:
     - 시작 0.25초간 부드러운 Fade In (`fadeInAlpha = Mathf.Clamp01(zone.Elapsed / 0.25f)`).
     - 종료 0.5초 전 부드러운 Fade Out (`fadeOutAlpha = Mathf.Clamp01(remaining / 0.5f)`).
     - 최종 알파: `currentAlpha = zone.DecalOpacity * fadeInAlpha * fadeOutAlpha`.
2. **`SkillTuningWizardConfigurator.cs`**:
   - 마법사 블리자드 설정 탭에 투명도 슬라이더 행 추가:
     `addRow("🎨 장판 투명도 (Decal Opacity %: 10~100%)", config.Blizzard.DecalOpacity * 100f, 10f, 100f, 5f, v => { ... }, true);`
3. **`SkillLiveApplier.cs`**:
   - `ApplyLive`: `BlizzardManagerView.Instance?.SetDecalOpacity(config.Blizzard.DecalOpacity);` 반영.
   - `PullSkillStatsToConfig`: `config.Blizzard.DecalOpacity` 동기화 보장.

---

## 4. 파일 크기 및 성능 검증
- 모든 수정 파일은 500줄 이하 (최대 허용 700줄 이하) 유지.
- 0-GC Allocation 유지 (추가 가비지 발생 제로).
- 불필요한 셰이더나 포스트프로세싱/블러 미사용.

---

## 5. 검증 계획
1. **샌드박스 UI 슬라이더 동작 확인**:
   - `[전투 & 밸런스 샌드박스]` $\rightarrow$ `마법사` $\rightarrow$ `블리자드` $\rightarrow$ `🎨 장판 투명도` 슬라이더 확인.
2. **비주얼 조화 확인**:
   - 35% 기본 투명도에서 몬스터, 캐릭터, 대미지 텍스트, 다른 스킬이 마법진 위에서 뚜렷하게 보이는지 확인.
   - 10%~100% 범위 조절 시 즉각 반영 및 `[💾 세팅 저장]` 후 유지 확인.
3. **APP_MAP.md 업데이트**:
   - 신규 필드 및 인터페이스 갱신.
