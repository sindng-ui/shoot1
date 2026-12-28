# 🛠️ Unity 콘솔 경고/에러 수정 계획서 (`2026-12-28`)

> **대상 증상**
> 1. `[Warning] Exposed name does not exist: MasterVolumeDb` (`UnityEngine.Audio.AudioMixer:SetFloat`)
> 2. `[Error] Mesh.vertices is too small. The supplied vertex array has less vertices than are referenced by the triangles array.` (`UnityEngine.Mesh:SetVertices`)
> 3. `[Error] Mesh.uv is out of bounds. The supplied array needs to be the same size as the Mesh.vertices array.` (`UnityEngine.Mesh:SetUVs`)

---

## 1. 근본 원인 분석

### ① AudioMixer 노출 파라미터 오매핑 (`HappyShootMixer.mixer` & `Phase1AudioPipelineBuilder.cs`)
- `Assets/Editor/Phase1AudioPipelineBuilder.cs`의 `ExposeGroupVolume()`가 `AddExposedParameter()` 호출 뒤 새 항목이 항상 배열 끝(`existing.Length - 1`)에 추가된다고 가정하고 이름을 덮어씀.
- 실제로 Unity `AudioMixerController`는 노출 파라미터를 내부 GUID 순으로 삽입하므로 `BGM`(`d8e758...`) 삽입 시 기존 `Master`(`92d38b...`)가 뒤로 밀려 `MasterVolumeDb`가 `BgmVolumeDb`로 덮어씌워지고, `BGM` 그룹은 `MyExposedParam`으로 남음.
- 이로 인해 `MasterVolumeDb` 부재 경고 및 BGM 볼륨/덕킹이 Master(SFX/UI 포함) 전체를 감쇄하는 숨은 믹싱 버그가 동시 발생.

### ② 검기 리본 메쉬 버텍스 축소 충돌 (`ProceduralSlashRibbonMesh.cs`)
- `RebuildMesh()`가 가변 길이 `activeVerts`로 `_mesh.SetVertices(_vertices, 0, activeVerts)`를 호출한 뒤 `_mesh.SetTriangles(...)`를 갱신함.
- 첫 번째 스윙(예: 10샘플 = 20버텍스, 인덱스 `0..19`) 이후 두 번째 스윙(`BeginSlash`)에서 2샘플(4버텍스)로 축소될 때, 기존 트라이앵글이 여전히 인덱스 `0..19`를 참조하고 있어 `SetVertices` 실패(`Mesh.vertices is too small`) → `vertexCount` 불일치로 `SetUVs` 연쇄 실패(`Mesh.uv is out of bounds`) 발생.
- 추가 이슈: `BeginSlash()`가 2샘플 이전부터 `_meshRenderer.enabled = true`를 켜서 1프레임 잔상 발생 가능, `OnDestroy()`의 무조건 `Destroy(_mesh)` 호출로 EditMode 경고 가능.

---

## 2. 수정 및 성능 최적화 계획

1. **`Assets/Resources/Audio/HappyShootMixer.mixer`**
   - 기존 `fileID`와 `.meta` GUID를 100% 보존하여 `AudioPackCatalog.asset` 참조 무결성을 유지하면서 `m_ExposedParameters` 매핑 교정:
     - `d8e75807dd088ec40abc464e83e5227b` (`BGM`) → `BgmVolumeDb`
     - `92d38b2e5eac26945bcf64bfda5f0120` (`Master`) → `MasterVolumeDb`
     - `SFX` → `SfxVolumeDb`, `UI` → `UiVolumeDb` 유지
2. **`Assets/Editor/Phase1AudioPipelineBuilder.cs`**
   - `ExposeGroupVolume()`에서 `guid` 필드 매칭(`TryRenameExposedParameterByGuid`)으로 정확한 엔트리만 리네임하도록 수정(중복 방지 포함) 및 4개 파라미터 전수 검증 로그 출력.
3. **`Assets/src/HappyShoot.View/Audio/SoundClipCatalogResolver.cs` & `SoundManagerView.cs`**
   - 로드 시 1회 `AudioMixer.GetFloat` 무경고 프로브 캐시(`HasMaster/Bgm/Sfx/UiVolumeParam`) + `float.NaN` 초기 센티넬 기반 Dirty-Check(`> 0.01f` 변화 시에만 `SetFloat`)를 수행하는 `ApplyBusVolumes(...)` 도입.
   - `SoundManagerView.cs`는 500줄 CI 한도 내에서 오히려 슬림화(`478 → ~470줄`).
4. **`Assets/src/HappyShoot.View/CharacterMotion/ProceduralSlashRibbonMesh.cs`**
   - `EnsureInitialized()`에서 고정 크기 `MaxVertices(44)` 버텍스/UV/컬러 버퍼 1회 할당 + 0 인덱스 초기화 + `Shader.Find` null 가드.
   - `BeginSlash()`/`ClearImmediate()`에서 렌더러 비활성화 및 이전 인덱스 0 클리어(1프레임 잔상 차단).
   - `RebuildMesh()`에서 고정 `MaxVertices` in-place 갱신(GPU/네이티브 버퍼 재할당 0회) + `_activeIndexCount` 변경 시에만 `SetTriangles` 호출(페이드/휠윈드 중 불필요한 인덱스 업로드 스킵) + 렌더러 활성화.
   - `OnDestroy()`에서 `Application.isPlaying` 분기(`Destroy` / `DestroyImmediate`).
5. **`Assets/tests/HappyShoot.View.Tests/RuntimeConsoleFixGuardTests.cs`**
   - 믹서 4대 버스 노출/GUID 1:1 매핑/무경고 `SetFloat`, `SoundManagerView` 초기화·덕킹 무경고, `ProceduralSlashRibbonMesh` 연속 다중 슬래시·휠윈드·페이드·잔상 차단 3종 자동 회귀 테스트 추가.

---

## 3. 검증 및 문서 동기화
- `pwsh -File scripts/ci_run_domain_tests.ps1` (정적 CI 8대 가드레일 + Domain 456 테스트)
- `pwsh -File scripts/ci_run_view_tests.ps1` (Unity 6 Batchmode EditMode 또는 4-어셈블리 컴파일 검증)
- `docs/TEST_RESULTS_CONSOLE_AUDIO_AND_SLASH_RIBBON_FIX.txt` 결과 저장 및 `APP_MAP.md` / `docs/app_map/` 서브 맵 업데이트.
