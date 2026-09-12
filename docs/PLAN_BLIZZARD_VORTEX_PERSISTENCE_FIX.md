# 🔍 블리자드 Vortex 설정 저장 및 게임 시작 시 미적용 버그 원인 분석 및 해결 계획서

## 1. 문제 현상 및 원인 분석
- **현상**:
  - 샌드박스에서 블리자드 Vortex를 Off로 설정하고 `[💾 세팅 저장]`을 누르면 `skill_configs.json` 파일에는 정상적으로 `"EnableVortex": false`로 저장됨.
  - 하지만 메인 메뉴에서 [게임 시작]을 누르고 인게임에 진입하면 블리자드 Vortex가 다시 켜져서 나옴.
- **근본 원인**:
  1. `GameBootstrap.cs`의 게임 시작 콜백(`charSelectView.Initialize` 콜백)에서 `playerView.SetClassType(...)`으로 마법사를 생성한 뒤, `SkillLiveApplier.ApplyLive`를 호출하지 않아 저장된 `config.Blizzard` 설정값(Vortex On/Off, 장판 투명도, 데미지, 쿨다운 등)이 플레이어의 스킬 인스턴스에 주입되지 않음.
  2. `PlayerClassFactory.cs`에서 `startSkillId == "blizzard"` 생성 시 `new BlizzardEffect`의 `enableVortex` 기본값(`true`)으로 하드코딩되어 인스턴스화됨.
  3. `BlizzardManagerView.cs`의 `Initialize()`에서 `SetVortexEnabled(cfg.EnableVortex)`를 호출하지 않아 사전 풀링된 존들이 기본 On 상태로 유지됨.
  4. 그 결과 게임 시작 후 블리자드를 시전할 때 플레이어 스킬의 `EnableVortex` 프로퍼티가 `true` 상태로 `BlizzardExecutedEvent`를 발행하여 Vortex가 다시 켜짐.

---

## 2. 해결 방안

1. **`GameBootstrap.cs` 게임 시작 시 Config 주입**:
   - `charSelectView.Initialize` 콜백에서 플레이어 생성 직후:
     ```csharp
     var config = SkillConfigRepository.Instance.GetConfig();
     foreach (var s in playerView.Entity.Skills)
     {
         SkillLiveApplier.ApplyLive(playerView.Entity, s.Id, config, false);
         SkillConfigRepository.Instance.ApplyConfigToSkillLevel(s, s.Level);
         SkillRegistryHelper.ApplyRuneToSkill(s, runeManager);
     }
     ```
   - 저장된 모든 스킬 설정값(Vortex On/Off, 장판 투명도, 데미지, 쿨다운, 반경 등)이 시작 스킬에 100% 완벽하게 적용됨.
2. **`BlizzardManagerView.cs` 초기화 시 Vortex 상태 복원**:
   - `Initialize()` 시 `cfg`에서 `EnableVortex`를 읽어 `SetVortexEnabled(cfg.EnableVortex)` 호출.
3. **`PlayerView.cs` / `StartSkillSelectorView.cs` 등 확인**:
   - 시작 시 스킬 세팅이 어긋나지 않도록 방어 로직 점검.

---

## 3. 검증 계획
1. `Assets/Resources/Config/skill_configs.json`에 저장되어 있는 `"EnableVortex": false` 확인.
2. 게임 시작 시 `BlizzardManagerView.Instance` 및 플레이어의 `BlizzardEffect.EnableVortex`가 `false`로 적용되는지 확인.
3. 실제 인게임에서 블리자드 시전 시 회오리(Vortex) 없이 장판과 고드름만 작동하는지 확인.
4. 샌드박스에서 다시 On으로 바꾸고 저장 후 재시작 시 On으로 유지되는지 양방향 검증.
