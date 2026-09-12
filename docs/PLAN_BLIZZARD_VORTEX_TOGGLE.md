# 🌪️ 샌드박스 블리자드 스킬 Vortex 효과 On/Off 옵션 및 영구 저장 구현 계획서

## 1. 개요
- **목적**: 샌드박스 UI(`[전투 & 밸런스 샌드박스]`)의 블리자드 스킬 설정에 Vortex(회오리 바람) On/Off 토글 옵션을 추가하고, Off 시 장판(마법진 룬 서클)과 낙하 고드름(Icicle)만 연출되도록 구현하며, 설정 저장 시 영구 보존(Persistence)되도록 완성.
- **주요 요구사항**:
  1. 샌드박스 블리자드 튜닝 탭에 Vortex 효과 On/Off 옵션 추가 (0: Off, 1: On 슬라이더 및 증감 버튼).
  2. Off 설정 시: Vortex(회오리 바람) 스프라이트 연출을 비활성화하고, 장판(룬 마법진 데칼) 및 하늘에서 떨어지는 고드름(Icicle) 효과만 유지.
  3. 실시간 반응: 샌드박스에서 On/Off 변경 시 필드에 이미 활성화된 블리자드 폭풍에도 즉각 반영.
  4. 성능 최적화: Vortex Off 시 회오리 회전/스케일/알파 계산을 Update 루프에서 완전 스킵하여 연산량 절감 (Zero-Allocation 유지).
  5. 저장 및 복원: `[💾 세팅 저장]` 시 `SkillConfigData.Blizzard.EnableVortex`로 저장되어 게임 재실행이나 씬 전환 후에도 유지.

---

## 2. 추가 제안 아이디어 (User Rules 준수)
1. **정통 결빙 마법 비주얼 밸런싱**:
   - Vortex(회오리 바람)를 끌 경우 회전하는 큰 안개 구름이 사라져 화면 시야가 매우 맑아지는 장점이 생깁니다.
   - 이때 바닥 마법진(룬 서클)의 시인성이 더 돋보이도록 바닥 마법진 펄스 대비를 깔끔하게 유지하여 정갈한 '클래식 프로스트 폴(Frost Fall)' 느낌을 극대화합니다.
2. **실시간 핫 리로딩 및 풀링 최적화**:
   - `BlizzardManagerView`에 싱글톤 인스턴스 접근자(`BlizzardManagerView.Instance`)와 `SetVortexEnabled(bool)` 메서드를 제공하여 샌드박스 슬라이더 조작 즉시 6개의 사전 할당된 모든 존에 딜레이 없이 0초 반영되도록 설계합니다.

---

## 3. 세부 설계 및 수정 대상 파일

### A. Pure C# Domain Layer (`HappyShoot.Domain`)
1. **`SkillConfigModels.cs`**:
   - `BlizzardConfig`에 `public bool EnableVortex = true;` 필드 추가.
   - `[Serializable]` 속성에 의해 Unity `JsonUtility`를 통해 JSON 파일로 자동 직렬화/역직렬화 지원.
2. **`MagicEvents.cs`**:
   - `BlizzardExecutedEvent`에 `public readonly bool EnableVortex;` 필드 추가 (기본값 `true`, 하위 호환성 100% 보장).
3. **`BlizzardEffect.cs`**:
   - `public bool EnableVortex { get; set; } = true;` 프로퍼티 추가.
   - 생성자 매개변수에 `bool enableVortex = true` 추가.
   - `ApplyEffect` 실행 시 `BlizzardExecutedEvent`에 `EnableVortex` 플래그 전달.

### B. Presentation Layer (`HappyShoot.View`)
1. **`BlizzardManagerView.cs`**:
   - 정적 인스턴스 프로퍼티 `public static BlizzardManagerView Instance { get; private set; }` 등록.
   - `BlizzardZone`에 `public bool EnableVortex;` 필드 추가.
   - `OnBlizzardExecuted`: `targetZone.EnableVortex = e.EnableVortex; targetZone.VortexPivot.gameObject.SetActive(e.EnableVortex);` 적용.
   - `SetVortexEnabled(bool enabled)` 메서드 구현: 모든 존의 `EnableVortex` 상태 및 활성 오브젝트 토글.
   - `Update()`: `if (zone.EnableVortex)` 체크를 통해 비활성화 시 회전 및 스케일 변환 계산을 완전 스킵하여 CPU 연산 절감.
2. **`SkillTuningWizardConfigurator.cs`**:
   - `case "blizzard":`에 볼텍스 토글 행 추가:
     ```csharp
     addRow("🌪️ 볼텍스 효과 (Vortex: 0=Off, 1=On)", config.Blizzard.EnableVortex ? 1f : 0f, 0f, 1f, 1f, v =>
     {
         bool enabled = v >= 0.5f;
         config.Blizzard.EnableVortex = enabled;
         if (skill.Effect is BlizzardEffect bzEffect)
         {
             bzEffect.EnableVortex = enabled;
         }
         BlizzardManagerView.Instance?.SetVortexEnabled(enabled);
     }, true);
     ```
3. **`SkillLiveApplier.cs`**:
   - `ApplyLive("blizzard")`: `bz.EnableVortex = config.Blizzard.EnableVortex;` 동기화 및 `BlizzardManagerView.Instance?.SetVortexEnabled(...)` 호출.
   - `PullSkillStatsToConfig`: 누락되어 있던 `case "blizzard":` 추가하여 인게임 스킬 상태(Damage, Radius, Duration, TickInterval, SlowFactor, ChillDuration, EnableVortex, Cooldown)가 Config로 완벽하게 전파되도록 수정.
4. **`SkillRegistryHelper.cs`**:
   - 블리자드 스킬 등록 시 `cfg.Blizzard.EnableVortex`를 `BlizzardEffect` 생성자에 전달.

---

## 4. 모듈화 및 라인 수 검증 (Strict < 500 / 700줄)
- `SkillConfigModels.cs`: 448 -> 약 450줄 (안전)
- `SkillTuningWizardConfigurator.cs`: 92 -> 약 105줄 (안전)
- `BlizzardManagerView.cs`: 364 -> 약 385줄 (안전)
- `BlizzardEffect.cs`: 101 -> 약 110줄 (안전)
- `MagicEvents.cs`: 198 -> 약 205줄 (안전)
- `SkillLiveApplier.cs`: 472 -> 약 495줄 (안전)
- `SkillRegistryHelper.cs`: 243 -> 약 245줄 (안전)

---

## 5. 검증 계획 (Verification Plan)
1. **단위 테스트 (`WizardSkillsTests.cs`)**:
   - `Blizzard_FiresBlizzardExecutedEvent_WithTargetPositionAndScaling`: 기본값 `EnableVortex == true` 검증.
   - `Blizzard_VortexToggle_PassesEnableVortexFlagToEvent`: On/Off 시 이벤트에 정확히 전달되는지 신규 테스트 작성.
2. **샌드박스 기능 및 저장 검증**:
   - 샌드박스 UI 열고 마법사 -> 블리자드 탭 확인.
   - `🌪️ 볼텍스 효과 (Vortex: 0=Off, 1=On)` 행 확인.
   - 슬라이더를 0으로 변경 시 Vortex 소용돌이가 사라지고 장판 마법진과 낙하 고드름만 정상 작동하는지 확인.
   - `[💾 세팅 저장]` 버튼 클릭 후 재로드 시에도 Vortex Off 상태가 유지되는지 확인.
3. **APP_MAP.md 동기화**:
   - 신규 옵션 및 인터페이스 변경 사항 반영.
