# 🎮 HappyShoot Presentation View Layer Map (`VIEW_MAP`)

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)

> **경로**: `Assets/src/HappyShoot.View`  
> **특징**: Unity Engine Presentation 계층. 도메인 이벤트를 구독(Observe)하여 화면 렌더링, 픽셀아트 생성, 사운드 합성, 파티클 VFX, 반응형 UI 및 모바일 터치를 전담

---

## 🏛️ 뷰 계층 구조 요약

- **Bootstrap**: 전체 단일 진입점 (`GameBootstrap.cs`)
- **Player & Companions**: 마법사 시선/지팡이 스냅, 3인 원정대 호위 AI, 피격 쥬스(Juice)
- **Monsters & Bosses**: 7종 일반몹 + 4종 Phase3 언데드 + 3대 보스(골렘/대악마/사령왕 리치)
- **Projectiles, Skills & VFX**: 3영웅 고유 스킬 및 9대 진화 VFX, 0-GC 풀링, 타격 역경직
- **UI, HUD & Menus**: 인게임 3단 메인 HUD, 마법사 메인 메뉴, 360° 대마법사 성좌 UI, 대장간 모달
- **Combat Sandbox**: 6대 카테고리 밸런스 샌드박스, 핫리로드, Git 영구 동기화
- **Audio, Background & Mobile**: 프로시저럴 사운드, 3x3 무한 지형 타일링, 모바일 가상 조이스틱

---

## 📂 파일 및 컴포넌트 세부 명세

### 1. Bootstrap, Save & Party Lifecycle
| 파일명 | 주요 컴포넌트 | 설명 |
| :--- | :--- | :--- |
| `GameBootstrap.cs` | `GameBootstrap` | 마스터 부트스트랩. **🌟 Phase 3 `UiCanvasManager` 4계층 초기화, FullBleed(터치존/비네트) vs SafeArea(HUD) 분리 마운트, `OnboardingTutorialUiView` 초기화/시작(샌드박스 스킵) & `SettingsDialogUiView` 튜토리얼 리셋 콜백 배선**, Phase 2 `FileUnifiedSaveStorage` + `ExpeditionPartyBuilder`, 카메라/사운드/성좌/대장간/HUD 라이프사이클 총괄 |
| `ExpeditionPartyBuilder.cs` | `ExpeditionPartyBuilder` | 🌟 **Phase 2 3영웅 원정대 빌더**: 선택 시작 리더 + 해금 동료(Act 2는 3영웅 전원 해금) 기반 `ExpeditionParty`, `PartySwitchController`, `PartyHudView`, `CompanionManagerView` 일괄 생성 및 배선 |
| `FileUnifiedSaveStorage.cs` | `FileUnifiedSaveStorage` | 🌟 **Phase 2 원자적 파일 저장소** (`Assets/src/HappyShoot.View/Save/`): `persistentDataPath/happyshoot_save.json` `.tmp ➔ .bak ➔ replace` 무손실 쓰기, 손상 시 `.bak` 자동 복구, 최초 실행 시 기존 PlayerPrefs 3종 세이브 자동 마이그레이션 |

---

### 2. Player, Companions & Control
| 카테고리 | 파일명 | 주요 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Player** | `PlayerView.cs` | `PlayerView` | 플레이어 외형 3단 분기, **🌟 Phase 2 `BindPartyEntity(PlayerEntity)` 실시간 리더 스위칭 바인딩**, 스마트 하이브리드 시선 질주/조준, 스케일 비례 무기/손 동기화, 걷기 바운스, 대검 스윙 궤적, 레이어링 및 피격 위임 분리 |
| | `PartySwitchController.cs` | `PartySwitchController` | 🌟 **Phase 2 3영웅 리더 스위칭 입력 컨트롤러**: New Input System `1`/`2`/`3`/`Tab` + 게임패드 `LB`/`RB` 전환, 일시정지/횡스크롤/마차탈출 시 자동 입력 가드 |
| | `PartyHudView.cs` | `PartyHudView` | 🌟 **Phase 2~3 3영웅 파티 초상화 HUD (TMP + 스프라이트 아이콘, 96×74 터치 타겟, SafeArea, No-Blur, 0-GC)**: 클릭·터치로 즉시 리더 교대, HP/교대 쿨다운/부활 카운트다운 표시, 태그-인 시그니처 스킬 & 3초 시너지 버프 배너 출력 |
| | `PlayerHitFeedbackView.cs` | `PlayerHitFeedbackView` | 💥 피격 피드백(Juice): 화이트$\rightarrow$크림슨 레드 2단계 플래시, 스쿼시&바운스 찌그러짐, 펀치 미세 카메라 셰이크, 0-GC 2.5D 도트 피격 스파크 |
| | `PlayerDamageVignetteView.cs` | `PlayerDamageVignetteView` | 🩸 외곽 피격 비네트 UI: 피격 시 붉은 펄스 페이드아웃, HP 30% 이하 시 심장 박동 경고, Blur 배제 0-GC 절차적 Radial Gradient 1 DrawCall |
| | `PlayerHealthBarView.cs` | `PlayerHealthBarView` | 머리 위 오버헤드 미니 체력바 (SpriteRenderer 기반 0-할당, sortingOrder 20/21, 샌드박스 크기 조절 연동) |
| | `PlayerInputHandler.cs` | `PlayerInputHandler` | New Input System 기반 WASD/터치 이동 입력 수신 및 도메인 전달, 일시정지(`Time.timeScale=0`) 시 인게임 입력 완전 차단 및 Unpause/팝업 닫힘 시 Spacebar 대시·점프 오발동 방지 액션 억제 시스템(`SuppressActionInputs`) 내장 |
| | `WizardWeaponPlacementHelper.cs` | `WizardWeaponPlacementHelper` | 🧙‍♂️ 마법사 소매/장갑 기준 정밀 손 좌표(±0.28m, -0.16m), 캐릭터 스케일 배율 연동 손-지팡이 1:1 결합 스냅, 캐스팅 펄스 리프트, flipX 및 소팅오더(등 뒤 15 / 앞손 17) 완전 제어 |
| **Companions**| `CompanionView.cs` | `CompanionView` | AI 동료 시각화 및 전투 AI: 캐릭터 스케일(_charScaleMultiplier) 비례 손 위치 및 무기 크기 실시간 동기화, 마법사 하위/몬스터 상위 레이어링(몸체 sortingOrder=12, 무기 11/13), 샌드박스 쿨다운/데미지 실시간 연동, 다중 스킬 순차 발동, 6m 정속 재합류, 젤리 보빙, 횡스크롤 독립 보행 및 동적 발판 높이 추적, **🌟 Act 2 전술 지휘 AI(수호 모드 시 코어 방어 진지 앵커링, 자폭 고블린/공성 골렘 최우선 요격 가중치, 코어 부재 시 자동 돌격 폴백)** |
| | `CompanionSpeechBubbleView.cs` | `CompanionSpeechBubbleView` | 🌟 **동료 머리 위 전술 말풍선 뷰 (Phase 3 World-Space `TextMeshPro` + `HappyShootKR_SDF`)**: 전술 전환 시 1.8초간 머리 위에 0-GC 절차적 둥근 배경과 함께 역동적 대사 팝인 펀치 스케일 및 페이드아웃 출력 |
| | `CompanionSlashEffect.cs` | `CompanionSlashEffect` | ⚔️ 전사 동료 대검 스윙 회전 및 절차적 슬래시 궤적 호(SlashArc) 비주얼 이펙트 전담 컴포넌트 |
| | `CompanionManagerView.cs` | `CompanionManagerView` | AI 동료 생명주기 관리: **🌟 Phase 2 `SetWizardActive` 및 `SyncWithActiveLeader`로 전사/궁수 리더 시 마법사 AI 동료 합류**, `CompanionRewardSyncEvent` 실시간 동기화 |
| | `CompanionSkillExecutor.cs` | `CompanionSkillExecutor` | 동료 스킬 실행 및 VFX 전담: 전사·궁수 + **🌟 Phase 2 마법사 AI(화염구/블리자드/연쇄번개) 스킬 비주얼 연동** |
| | `CompanionSelectPreviewHelper.cs` | `CompanionSelectPreviewHelper` | 메인 메뉴 3인 원정대 프리뷰: **🌟 Phase 2 해금 영웅 카드 클릭으로 시작 리더 선택 + 선택 하이라이트**, 미해금 시 실루엣 + 락 뱃지 |
| | `CompanionTacticsButtonView.cs` | `CompanionTacticsButtonView` | 🌟 **인게임 HUD 원터치 전술 전환 버튼 (Phase 3: 88×88 엄지 친화 터치 타겟, TMP + 전용 `Image` 아이콘, PC/모바일 자동 프롬프트)**: 화면 우측 하단 SafeArea 배치, PC `[T]` 키 입력 감지, 돌격/수호 테마 실시간 전환 |
| **Sprites** | `HeroSpriteHelper.cs` | `HeroSpriteHelper` | 고화질 9방향 스프라이트 우선 로드 및 32x32 치비 3영웅 절차적 픽셀아트 폴백 |
| | `CustomHeroSpriteLoader.cs` | `CustomHeroSpriteLoader` | 고해상도 커스텀 영웅 스프라이트 4단계 안전 로더 (전사 PPU 520f, 궁수 PPU 400f, 마법사 PPU 450f, `FilterMode.Point`) |

---

### 3. Monsters & Bosses
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Monsters** | `MonsterView.cs` | `MonsterView` | 7종 일반몹 + 2종 보스 고퀄리티 픽셀아트/명암/발광 코어, 2.5D Blob Shadow 타원 그림자, 젤리 물리 모션, **🌟 Act 2 공성 몬스터 4종(공성 골렘, 자폭병, 철갑 방패병, 박격포병) 바인딩 및 보폭 모션, 자폭병 폭발 카운트다운(1.5초) 시 팽창 및 맹렬한 적-백 경고 점멸 펄스** |
| | `MonsterSpawnerView.cs` | `MonsterSpawnerView` | 몬스터 스폰 & 페이즈 관리, 도망 방향 120° 스폰 억제, 몹 수 완만 스케일링, 경험치 증가분 대비 몹 체력 제곱근 감쇠 공식 및 상한선 클램핑, Phase 점프, **🌟 `SetActiveCore(core)` 및 `ActiveCore` 프로퍼티 연동, `SpawnSiegeMonster` 헬퍼, 해골 박격포병 원거리 폭격 연동** |
| | `MonsterDeathFxManagerView.cs` | `MonsterDeathFxManagerView` | 암석 파편/형광 독즙/화염 불씨/영혼 가루/골드 룬 처치 미니 파티클 무할당 풀링(64개) |
| | `MonsterSpriteHelper.cs` | `MonsterSpriteHelper` | 7종 일반 몬스터 + 보스 2종 고해상도 셀 셰이딩/글레어/발광 코어/룬 픽셀아트 생성기 |
| | `SiegeMonsterSpriteHelper.cs`| `SiegeMonsterSpriteHelper` | 🌟 **Act 2 요새 공성 몬스터 전용 절차적 픽셀아트 생성기**: 거대 강철 충각 뿔 골렘(20x20), 다이너마이트 배럴 짊어진 폭탄 고블린(16x16), 거대 타워실드 철갑 방패병(18x18), 해골 구포 박격포병(18x18), 공성 박격포탄(12x12) 0-GC 정적 캐싱 |
| | `CustomMonsterSpriteLoader.cs` | `CustomMonsterSpriteLoader` | 8종 몬스터(슬라임/박쥐/스켈레톤/임프/거미/다크나이트/골렘/리치왕) 고해상도 커스텀 스프라이트 4단계 안전 로더 (타입별 최적 PPU 600~750f, 피벗 자동 보정, FilterMode.Point, 100% 절차적 Fallback) |
| **Phases & Bosses** | `WavePhaseController.cs` | `WavePhaseController` | 보스 격퇴 후 웨이브 페이즈 진화 컨트롤러 (Phase1/Phase2Wave1~3/Boss2Spawned/Phase3) |
| | `WaveTimelineView.cs` | `WaveTimelineView` | 웨이브 진행 타임라인 시각화 |
| | `BossHealthBarView.cs` | `BossHealthBarView` | 화면 상단 슬림 보스 HP 바 (1920x1080 반응형 앵커) |
| | `BossHazardZoneManagerView.cs`| `BossHazardZoneManagerView` | 💥 보스 광역 장판 0-할당 풀링: 1.2s 전조 경고 링 $\rightarrow$ 2.0s 마그마 지옥불 장판(직경 5.6m) |
| | `ArchLichPatternController.cs` | `ArchLichPatternController` | 💀 최종 보스 3(사령왕 리치) 전용 3대 맹공 패턴: 8방향 나선 회전 영혼 탄막, 3연속 쐐기 암흑 참격파, 언데드 군단 소환 |
| | `Phase3MonsterSpriteHelper.cs` | `Phase3MonsterSpriteHelper` | 망령, 사령술사, 어보미네이션, 사신, 사령왕 리치, 저주 영혼탄 프로시저럴 스프라이트 생성기 |
| | `BalthazarBossPatternController.cs` | `BalthazarBossPatternController` | 🌟 **Act 2 보스 발타자르 2단 페이즈 패턴 제어기**: Phase 1(공성 전차) 140° 부채꼴 화염방사 탄막, 2.5초 조준 차징 코어 관통 저격 레이저(플레이어 바디블록 피격 분산 시스템) / Phase 2(광폭화 본체) 포물선 도약 4.5m 지진파 충격파, 8방향 참격 휠윈드 초고속 돌진 |
| | `BalthazarSpriteHelper.cs` | `BalthazarSpriteHelper` | 🌟 **Act 2 보스 발타자르 2단 페이즈 절차적 스프라이트 생성기**: 28x28 거대 공성 전차(궤도, 장갑판, 레이저 포탑) + 24x24 워로드 본체(붉은 뿔투구, 판금 갑옷, 양손 전투도끼) 0-GC 캐싱 |

---

### 4. Side-Scrolling Dimension Trial (New!)
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Dimension Mode** | `DimensionPortalView.cs` | `DimensionPortalView` | 🌀 3회차(궁수 해금) 보스3 격파 시 출현하는 시공간 균열 차원 포탈: 커스텀 고화질 포탈 스프라이트(`Portal/portal.png`), 유기적 호흡 맥동(XY 비대칭 펄스), 미세 코스믹 드리프트 회전, 역회전 글로우 오라, 플레이어 흡수 스핀 & 전환 |
| | `SideScrollModeController.cs` | `SideScrollModeController` | 🚀 횡스크롤 모드 총괄 마스터: 카메라 Y축 고정, 수평 좌우 1D 이동, 300m 돌파 거리 HUD 게이지, 마법 오버드라이브(-50% CDR) 및 최종 승리 연계 |
| | `SideScrollBackgroundView.cs` | `SideScrollBackgroundView` | 🌌 3중 패럴랙스 차원 회랑 배경: 원경 네온 성운(0.15x), 중경 고대 룬 모놀리스(0.40x), 근경 빛나는 바닥 레일 무한 루프 |
| | `SideScrollMonsterSpawner.cs` | `SideScrollMonsterSpawner` | 👾 횡스크롤 우측 웨이브 스포너: 차원 슬라임/임프/가고일, 가속 링(Speed Ring), 보석 폭풍(Gem Storm), 300m 거대 차원 핵(Void Core) 보스전 |

---

### 4. Projectiles, Skills & Visual Effects
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Juice & VFX**| `AttackTelegraphManagerView.cs` | `AttackTelegraphManagerView` | 🌟 **Phase 1 0-GC 공격 예고 매니저**: 원형 채움 AoE(16)·직선 레이저 조준선(12)·부채꼴 콘(8) 풀링 + 종료 직전 0.15s 백색 섬광 경고(`GroundDecal` 레이어). 발타자르·아크리치·폭탄 고블린 전면 연동 |
| | `SlashHitVfxManagerView.cs` | `SlashHitVfxManagerView` | ⚔️ 슬래시 타격 이펙트: `SpriteAtlasProvider` 연동 대각선 슬래시 컷 스파크(0.10s) 32개 무할당 풀링 (`VfxProjectiles` 레이어) |
| | `CriticalHitVfxManagerView.cs`| `CriticalHitVfxManagerView` | 황금빛 십자 섬광 + 8방향 스타버스트 크리티컬 스파크 VFX(`SpriteAtlasProvider`, `VfxProjectiles` 레이어) 및 계층형 역경직 트리거 |
| | `HitStopManager.cs` | `HitStopManager`, `HitStopTier` | 🌟 **Phase 1 계층형 0-GC 히트스톱**: `Light` / `Heavy` / `Dramatic` 우선순위 가드 + `GameSettings.HitStopEnabled` 연동 (치명타/강공격/피격/메테오/빙하 파쇄/슈퍼노바/보스 처치) |
| **Wizard Spells**| `FireballSkillManagerView.cs` | `FireballSkillManagerView` | [마법사] 초고속 혜성 화염구 비행 & 불씨 잔상, 128x128 다단 플라즈마 화염 폭발, 방사형 불티 비산 |
| | `BlizzardManagerView.cs` | `BlizzardManagerView` | [마법사 신규] 🌨️ 블리자드 프레젠테이션 매니저: 쿼터뷰 탑다운 원근감(Y 0.64x 타원 피벗) 바닥 빙결 룬 데칼(`blizzard_rune_circle_ready.png`, 기본 투명도 35% 소프트 에테르 프로스트 완화, 0.25s 페이드인 & 0.5s 페이드아웃, 샌드박스 10~100% 투명도 실시간 튜닝, **🌟 가로 스크롤 모드 진입 시 탑다운 바닥 장판 데칼 및 볼텍스(Vortex) 완전 자동 숨김, 수직 판정 반경 1.0x 구형 확장**), 광역 소용돌이 한기 보텍스(`blizzard_icicle_ready.png`, On/Off 실시간 토글 지원 및 Off 시 Update 연산 스킵 최적화), 하늘에서 지면 타원으로 곤두박질치는 날카로운 얼음 고드름(`blizzard_vortex_ready.png`), 2.5D 정규화 타원 거리 판정(비주얼 마법진 외곽 몬스터 오피격 완전 차단), 0.35s 주기 냉기 틱 피해 & 60% 슬로우 오한 부여, 오한 사망 시 빙결 파쇄 연계 (0-할당 풀링) |
| | `GlacialCataclysmManagerView.cs` | `GlacialCataclysmManagerView` | [마법사 궁극 진화 3] ❄️ 글레이셜 카타클리즘 프레젠테이션 매니저: 반경 6m 대형 프로스트 룬 서클 마법진(**🌟 가로 스크롤 모드 진입 시 탑다운 바닥 장판 데칼 및 볼텍스 완전 자동 숨김, 진화 스킬 볼텍스 기본 제거/비활성화, 수직 판정 반경 1.0x 구형 확장, 적 밀집 중심 자동 리센터링 및 거대 빙하창/고드름의 살아있는 적 위치 정조준 스마트 집중 폭격**), 중력 볼텍스 몬스터 흡인(Gravity Pull), 1.2s 주기 거대 만년설 빙하창(Giant Spike) 낙하 굉음 및 1.5s 100% 완전 동결, 5.0s 만료 시 광역 대빙하기 파쇄 폭발(Cataclysm Shatter: 샌드박스 On/Off 옵션, 기본값 Off), 샌드박스 14종 세부 튜닝 실시간 핫리로드 연동 (0-할당 풀링) |
| | `GlacialCataclysmShatterFxView.cs` | `GlacialCataclysmShatterFxView` | [마법사 궁극 진화 3 VFX] 💥 대빙하기 파쇄 폭발 전용 연출 뷰: 중앙 청백색 만년빙 코어 플래시, 반경 1.35x 급속 팽창 아이스 노바 충격파 링, 360도 16방향 초고속(14~22m/s) 비산 회전 얼음 파편 무할당 풀링 (기본 Off / 샌드박스 활성화 시 0.55s 완전 지속 연출) |
| | `BlizzardSpriteHelper.cs` | `BlizzardSpriteHelper` | 🌨️ 블리자드 룬 서클/보텍스/고드름/스킬 아이콘 고화질 PNG 투명 로더, 무채색 체커보드 완전 박멸, **스킬 아이콘 외곽 가짜 체커보드(투명 격자무늬) 완전 제거 및 1024x1024 스퀘어클(Squircle) 라운드 모서리 규격화**, 캐시 리셋(`ClearCache`), 보텍스/고드름 역할 정상화 및 절차적 픽셀아트 안전 Fallback |
| | `MagicSkillManagerView.cs` | `MagicSkillManagerView` | [마법사] 신규 고화질 얼음 가시 링(frost_ring) 연동, 회전 없는 방사형 가시 찌르기(Punchy Radial Thorn Thrust) 팽창 & 빙결 섬광, 고전압 플라즈마 연쇄번개 빔 초고속(0.030s) 4방향 플립 & 단선 없는 매끄러운 20% 오버랩 연결, 솔리드 불투명 빙하 샤드(90.6% 솔리드) & 고휘도 2연속 전기 스파크(0.22s) 버스트 풀링 |
| | `MeteorStrikeManagerView.cs` | `MeteorStrikeManagerView` | [마법사 궁극기] 메테오 스트라이크: 마법진, 운석 화염 꼬리, 황금-주황 충격파 링, 12개 마그마 파편 비산 |
| | `WizardSkillSpriteHelper.cs` | `WizardSkillSpriteHelper` | 화염구 혜성/폭발구/불씨, 32x16 고전압 플라즈마 번개 빔, 16x16 십자 전기 스파크 생성기 |
| | `CustomSkillSpriteLoader.cs` | `CustomSkillSpriteLoader` | 🔥⚡ 마법사 3대 스킬(화염구, 서리폭발, 연쇄번개) 고해상도 PNG(투사체/폭발/링/빔/샤드/스파크/아이콘 총 9종) 자동 감지, 최적 PPU/피벗 보정 및 100% 절차적 픽셀아트 안전 Fallback |
| | `MagicSkillVisualModels.cs` | `MagicSkillVisualModels` | 서리 파동(`RotSpeed` 룬 회전각)/번개 볼트(`FlipTimer` 고속 플립)/빙하 파편/전기 스파크 풀링 인스턴스 데이터 모델 |
| **Warrior Skills**| `WhirlwindManagerView.cs` | `WhirlwindManagerView` | [전사] 128x128 360도 강철 소용돌이 3중 칼날 & 1080 deg/s 초고속 사이클론 스핀 |
| | `GroundStompManagerView.cs` | `GroundStompManagerView` | [전사] 💥 지각변동(Upheaval): 0.030s 간격 쐐기형 V자 지진파가 뻗어나가며 좌우 바위 슬래브가 들썩이는 연출 |
| | `UpheavalSpriteHelper.cs` | `UpheavalSpriteHelper` | 쐐기형 지진파 아크, 파쇄 바위 슬래브, 암석 가시 픽셀아트 생성기 |
| **Ranger Skills**| `ProjectileView.cs` | `ProjectileManagerView`, `ProjectileView` | [궁수] 관통 화살(Piercing Arrow): 32x10 날렵한 다이아몬드 화살촉 + 황금빛 앰버 골드 일관 유지 (128개 Prewarm) |
| | `WindGlaiveManagerView.cs` | `WindGlaiveManagerView` | [궁수] 윈드 글레이브 & 팬텀 글레이브 (부채꼴 환영 비산, 왕복 2타 판정, ReturnTarget 동적 바인딩) |
| | `ArrowRainManagerView.cs` | `ArrowRainManagerView` | [궁수] 화살비 & 스텔라 레인 20~60발 낙하 폭격 및 바닥 원형 인디케이터 페이드아웃 |
| | `StormBowManagerView.cs` | `StormBowManagerView` | [궁수 진화] 폭풍의 활 초고속 관통 폭풍살 및 충격파 뷰 매니저 |
| **Enemy & Common**| `EnemyProjectileManagerView.cs`| `EnemyProjectileManagerView`| 해골 뼈 화살 + 흑기사 보라색 암흑 마법 검기 + **🌟 Act 2 공성 박격포탄(`SpawnMortarShellProjectile`) 및 아케인 코어 피격 충돌 체크** 0-할당 풀링 (96개) |
| | `OrbitingBladeView.cs` | `OrbitingBladeView` | 공통 수호의 검 회전 시각화 (칼날 수/반경 실시간 동기화) |
| | `EnemyAttackSpriteHelper.cs` | `EnemyAttackSpriteHelper` | 보라색 암흑 검기, 보스 전조 경고 링, 보스 마그마 장판 픽셀아트 생성기 |
| | `SkillSpriteHelper.cs` | `SkillSpriteHelper` | 관통화살, 폭풍화살, 풍인, 스톰블래스트 픽셀아트 생성기 |

---

### 5. UI, HUD & Navigation (Phase 3: TMP Korean SDF + 4-Tier Master Canvas + SafeArea + 52 Sprite Icons)
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **UI Core (Phase 3)** | `UiCanvasManager.cs` | `UiCanvasManager`, `UiLayer` | 🌟 **Phase 3 4계층 마스터 `ScreenSpaceOverlay` Canvas 통합 관리자** (`Assets/src/HappyShoot.View/UI/Core/`): `Hud(10)` / `Popup(100)` / `Overlay(200)` / `System(300, Raycaster 미부착)` 4개 Canvas만 생성, `FullBleedRoot` vs `SafeAreaRoot` 분리, `Mount(priority)` 정렬, `CreateModalRoot()`, 에디터/개발 빌드 노치 시뮬레이터 2px 시안 가이드 프레임 (Zero Blur) |
| | `SafeAreaFitter.cs` | `SafeAreaFitter` | 🌟 **Phase 3 0-GC `Screen.safeArea` 피터**: 해상도·오리엔테이션·`SafeAreaSimPreset` 변경 시에만 앵커 재계산, 노치/펀치홀/홈바 회피 자동 적용 |
| | `UiTextFactory.cs` | `UiTextFactory` | 🌟 **Phase 3 `TextMeshProUGUI` / `TextMeshPro` 통합 팩토리**: `HappyShootKR_SDF` + `HappyShootKR_SDF_Outline.mat` 공유 머티리얼 + `HappyShootIcons_SpriteAsset` 자동 연결 및 `UiIconRichText.Format` 일괄 적용 |
| | `UiIconCatalogAsset.cs` / `UiIconProvider.cs` / `UiIconRichText.cs` | `UiIconCatalogAsset`, `UiIconProvider`, `UiIconRichText` | 🌟 **Phase 3 52종 판타지 UI 아이콘 시스템**: `Atlas_UiIcons.spriteatlasv2` / `UiIconCatalog.asset` O(1) 단독 `Sprite` 캐시 및 메모이제이션 기반 인라인 `<sprite name="...">` 리치텍스트 포매터 |
| | `InputDevicePromptHelper.cs` | `InputDevicePromptHelper` | 🌟 **Phase 3 보너스 ① PC↔모바일 입력 프롬프트 자동 전환기**: 키보드/마우스 vs 터치 입력 실시간 감지 및 HUD·튜토리얼·레벨업·전술·보물상자 안내 문구 자동 스왑 |
| | `OnboardingTutorialUiView.cs` | `OnboardingTutorialUiView` | 🌟 **Phase 3 비차단 30초 4단계 온보딩 튜토리얼 뷰**: Layer 2 Overlay 상단 비차단 카드(이동➔대시➔리더교대➔전술전환), PC/모바일 자동 문구, 진행도 바, 건너뛰기 버튼, 0-GC Update, Zero Blur |
| **Main Menu** | `CharacterSelectUiView.cs` | `CharacterSelectUiView` | 🧙‍♂️ 메인 메뉴 (Layer 1 Popup + TMP + SafeArea): 클릭형 시작 리더 선택(마법사/전사/궁수), 원정대 공용강화 `MetaShopUiView`, Act 2 3영웅 출격, 시작 마법 선택기, Dev/Sandbox 프로덕션 격리 |
| | `StartSkillSelectorView.cs` | `StartSkillSelectorView` | 🔮 시작 기본 마법 3종(화염구/블리자드/연쇄번개) 선택기 (선택 테두리 하이라이트, 스킬 설명 실시간 갱신, PlayerPrefs 기억) |
| **In-Game HUD** | `InGameHudView.cs` | `InGameHudView` | 메인 HUD 매니저: 하단 3단 EXP/스킬/HP 바 + 좌측 **6슬롯 패시브 리스트(Phase 2 상한 및 `passive_ring`/`passive_ignition`/`passive_overcharge` 라벨 교정)** & 실시간 수치 |
| | `InGameHudBuilder.cs` | `InGameHudBuilder` | 절차적 메인 HUD UI 팩토리 빌더 (`MaxPassiveSlots = 6`) |
| | `InGameGemCounterHudView.cs` | `InGameGemCounterHudView` | 상단 좌측 5종 통합 리소스 HUD (보석 3종, 골드, 킬수) 및 1.40x 펀치 루팅 애니메이션 |
| | `InGameSlotBuilder.cs` | `InGameSlotBuilder` | 스킬 슬롯, 대시 슬롯, 패시브 슬롯 생성 및 360° 쿨다운 마스크 팩토리 |
| | `HudSpriteHelper.cs` | `HudSpriteHelper` | 10칸 분할 EXP 프레임, 다이아몬드 레벨 뱃지, 골드 스킬 보더, 투구 엠블럼 생성기 |
| | `AimReticleView.cs` | `AimReticleView` | 최상위 Canvas Overlay 기반 조준선: 마우스 능동 조작 감지, 유휴 시 페이드아웃, 클릭 펄스 |
| | `ReticleSpriteHelper.cs` | `ReticleSpriteHelper` | 네온 라임-그린 십자선 과녁 링 픽셀아트 생성기 |
| **Modals & Popups**| `LevelUpUiView.cs` | `LevelUpUiView` | 대형 카드 3지선다 보상 선택 UI (**🌟 Phase 3 `LevelUpQueue` 무손실 다중 레벨업 큐 연동, 상단 남은 레벨업 뱃지 `대기 +N`, `chest_popup` 활성 중 자동 지연, 0.15s 키 디바운스, 연속 팝업 무깜빡임 전환, TMP + 스프라이트 아이콘 + PC/모바일 프롬프트**), Phase 2 인런 골드 리롤(50/100/150G, `[R]`) |
| | `TreasureChestView.cs` | `TreasureChestView` | 황금 보물상자 필드 렌더링 및 펄스 반짝임 |
| | `TreasureChestManagerView.cs`| `TreasureChestManagerView`| 보물상자 매니저 업데이트 및 뷰 풀링 |
| | `TreasureChestPopupView.cs` | `TreasureChestPopupView` | 보물상자 개봉 시 대형 카드 다이얼로그 (Space/Enter/클릭 수령, 오픈 직후 0.2초 키 디바운스 및 닫힘 시 Space 대시 연계 오발동 방지 `PlayerInputHandler.SuppressActionInputs` 연동) |
| | `EvolutionPopupView.cs` | `EvolutionPopupView` | 스킬 진화 성공 시 상단 등장 축하 배너 팝업 |
| | `DamageTextView.cs` | `DamageTextManagerView`, `DamageTextView` | 이벤트 기반 무할당 64개 풀링 **Phase 3 World-Space `TextMeshPro` + `HappyShootDamage_SDF`** 대미지 텍스트, 크리티컬 대각선 틸트(-12°) 및 1.45x 펀치 바운스 |
| | `DamageColorPalette.cs` | `DamageColorPalette` | 일반(순백색), 불(화염주황), 얼음(빙결시안), 전기(네온옐로우), 크리티컬(골드) 고대비 색상 정의 |
| | `DamageFontHelper.cs` | `DamageFontHelper` | 🌟 **Phase 3 번들 `HappyShootDamage_SDF` (`Pretendard-ExtraBold` 512×512 SDF) 로더** (OS 동적 폰트 의존성 완전 제거) |
| | `DamageNumberCache.cs` | `DamageNumberCache` | 0~3000 정수 문자열("1,428", "1,428!") 사전 캐싱으로 GC Alloc 0 달성 메모이제이션 캐시 |
| | `DamageTextOutline.shader` | `HappyShoot/DamageTextOutline` | 폰트 텍스처 8방향 팽창 1-Pass 블랙 아웃라인 셰이더 (배경 무관 극강의 시인성 보장) |
| | `PauseMenuUiView.cs` | `PauseMenuUiView` | ESC 일시정지 다이얼로그 (계속하기, 환경설정, 다시시작, 종료) |
| | `SettingsDialogUiView.cs` | `SettingsDialogUiView` | 3개 탭 환경설정 다이얼로그 (Layer 2 Overlay + TMP + SafeArea, Zero Blur): 자동/수동조준, 볼륨, UI스케일, 화면 진동, 히트스톱 토글 + **🌟 Phase 3 보너스 ② 에디터/개발 빌드 SafeArea 노치 시뮬레이터 프리셋 토글 + 보너스 ③ `"튜토리얼 다시 보기"` 리셋 버튼** |
| | `GameOverResultUiView.cs` | `GameOverResultUiView` | 사망(Game Over) 시 영구 상점 차단, 재도전 및 3보스 클리어 룰 안내 |
| | `StageVictoryUiView.cs` | `StageVictoryUiView` | 🏆 최종 스테이지 승리 전용 UI (Canvas Overlay sortingOrder 120), **🌟 Phase 2 단일 골드 지갑 중복 적립 방지**, 영구 성장 & 스킬 트리 개방 |
| | `CompanionUnlockPopupView.cs` | `CompanionUnlockPopupView` | 🎉 1·2회차 보스 격파 시 신규 동료(전사/궁수) 영입 축하 전용 '짜잔!' 모달 팝업 (대형 도트 아바타 & 팡파레) |
| **Icons & Sprites**| `RewardIconHelper.cs` | `RewardIconHelper` | 인게임 보상 및 스킬 슬롯용 프로시저럴 픽셀아트 아이콘 마스터 캐시 및 디스패처 |
| | `WarriorRewardIconHelper.cs` | `WarriorRewardIconHelper` | 전사 스킬 전용 아이콘 생성기 (대검베기, 휠윈드, 지면강타, 블러드이터 등) |
| | `RangerRewardIconHelper.cs` | `RangerRewardIconHelper` | 궁수 스킬 전용 아이콘 생성기 (관통화살, 화살비, 풍인, 스텔라레인 등) |
| | `PassiveRewardIconHelper.cs` | `PassiveRewardIconHelper` | 패시브 9종 전용 아이콘 생성기 (이빨, 깃털, 마나룬, 갑옷, 황금반지, 치명타눈 등) |
| | `SpriteHelper.cs` | `SpriteHelper` | 2.5D 카툰 타원 블롭 섀도우 및 공용 스프라이트 생성기 |

---

### 6. Progression (Skill Tree) & Magic Forge UI
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Skill Tree** | `SkillTreeUiView.cs` | `SkillTreeUiView` | 🌌 3클래스 54노드 비전 성좌 메인 화면: **🌟 Phase 2 마법사/전사/궁수 클래스 탭 전환**, 360° 원형 성좌, 골드 재화 UI, 교환소 직통 버튼, 50% 환불 각성 리셋 |
| | `SkillTreeNodeView.cs` | `SkillTreeNodeView` | 개별 성좌 노드 UI 버튼: 원형 룬 뱃지, 속성 아이콘, 필요 골드 표기, 상태 뷰어 |
| | `SkillTreeLayoutHelper.cs` | `SkillTreeLayoutHelper` | 🌟 **Phase 2 3클래스 비겹침 궤도 코어 좌표 & 360° 대칭 비전 성좌(화염 90°, 빙결 210°, 전격 330°)** 극좌표계 배치 및 허브/섹터 라벨 |
| | `SkillTreeBackgroundHelper.cs`| `SkillTreeBackgroundHelper`| 512x512 고대 천구 석판 다이얼 및 4중 동심원 룬 궤도 홈 프로시저럴 텍스처 생성기 |
| | `SkillTreeSpriteHelper.cs` | `SkillTreeSpriteHelper` | 원형 룬 젬 뱃지 4종(해금/가능/잠김/차단), 속성 아이콘(🔥❄️⚡) 생성기 |
| | `SkillTreeExchangePopupView.cs`| `SkillTreeExchangePopupView`| 💎 **Phase 2 골드➔보석 교환(200G/보석, x1/x5) + 2:1 보석 6방향 교환 통합 모달 팝업 (No-Blur)** |
| | `GemSpriteHelper.cs` | `GemSpriteHelper` | 찬란한 브릴리언트/스텝 컷 3종 보석 프로시저럴 픽셀아트 생성기 |
| | `JsonSkillTreeStorage.cs` | `JsonSkillTreeStorage` | (레거시 마이그레이션 소스) 구 Unity PlayerPrefs JSON 기반 스킬 트리 저장소 |
| **Magic Forge** | `MagicForgeUiView.cs` | `MagicForgeUiView` | ⚒️ 마법 대장간 메인 팝업 UI (980x620), 3탭 컨테이너, 보유 재화 지갑 HUD, **🌟 Phase 2 하단 보석 교환소 직통 버튼** |
| | `RuneInscriptionTabView.cs` | `RuneInscriptionTabView` | 🌟 **Phase 2 3클래스 무기 탭 전환(`frost_nova`➔`blizzard` 이관), 12종 룬 카탈로그, 실시간 변조 프리뷰, `Lv.X/10 MAX` 상한 표시** |
| | `ForgeSpriteHelper.cs` | `ForgeSpriteHelper` | 룬/결정체/빈 슬롯 전용 프로시저럴 픽셀아트 아이콘 및 원형 프레임 생성기 |
| | `JsonForgeStorage.cs` | `JsonForgeStorage` | (레거시 마이그레이션 소스) 구 마법 대장간 저장소 (`HappyShoot_ForgeSave_v1`) |
| **Expedition Shop** | `MetaShopUiView.cs` | `MetaShopUiView` | 🌟 **Phase 2 정식 부활 ("🏛️ 원정대 공용강화")**: 8종 영구 강화 카드 상점 UI (`UnifiedSaveManager` 단일 골드 지갑 실시간 연동) |

---

### 7. Combat Sandbox & Tuning
| 파일명 | 주요 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- |
| `SkillTuningUiView.cs` | `SkillTuningUiView` | 🧪 전투 & 밸런스 샌드박스: 실시간 10종 스킬 + 9종 진화 + 9종 패시브 + 경험치/레벨업 + 몬스터 스탯(일반 7종 + 전체 4대 보스) + 치명타 + AI 동료 8종 조절 및 JSON 영구 저장 |
| `SkillTuningUiBuilder.cs` | `SkillTuningUiBuilder` | 샌드박스 UI 빌더: 6대 대분류 카테고리 탭 및 몬스터 2단 서브탭(1행 일반몹 7종, 2행 4대 보스) 생성, 툴바 가시성 연동 |
| `SkillTuningRowConfigurator.cs` | `SkillTuningRowConfigurator` | 🎛️ 스킬 및 몬스터/보스별 슬라이더 행 생성 총괄: 일반몹 7종 + 전체 4대 보스(고블린 킹, 드래곤 핀드, 아크리치, 차원의 핵) 공통 스탯 및 광선/장판 패턴 슬라이더 지원 |
| `SkillTuningWizardConfigurator.cs` | `SkillTuningWizardConfigurator` | 🧙‍♂️ 마법사 스킬 4종(화염구, 블리자드, 프로스트 노바, 체인 라이트닝) 전담 슬라이더 구성기: 블리자드 틱 데미지/반경/지속시간/틱주기/감속강도/오한유지/볼텍스 On-Off/장판 투명도(`🎨 장판 투명도: 10~100%`) 실시간 튜닝 & 영구 저장 |
| `SkillTuningMagicHitEffectConfigurator.cs`| `SkillTuningMagicHitEffectConfigurator`| 💥 마법 3종 피격 이펙트 튜닝: 화염구 폭발 투명도(10~100%)·시간(0.1~1.0s), 서리폭발 링 투명도(10~100%)·시간(0.1~1.0s), 연쇄번개 스파크 투명도(10~100%)·시간(0.05~0.8s) 실시간 슬라이더 & JSON 영구 저장 |
| `SkillTuningCompanionConfigurator.cs`| `SkillTuningCompanionConfigurator`| 👥 AI 동료 8종 슬라이더(최종 공격력, 패시브 보정, 주변 반경, 안착거리, 이속배율, 전사/궁수 사거리, 경호 타겟팅) 생성 헬퍼 |
| `SkillTuningCharacterScaleConfigurator.cs`| `SkillTuningCharacterScaleConfigurator`| 🧍 캐릭터 외형 크기 튜닝: 전사/궁수/마법사 3대 영웅 외형 및 무기/그림자 크기(0.8x~2.2x) 실시간 뷰 & 동료 동기화 슬라이더 |
| `SkillTuningUiScaleConfigurator.cs`       | `SkillTuningUiScaleConfigurator`       | 🖥️ UI & 폰트 상세 크기 튜닝: 첫화면(전체/폰트), 인게임 HUD(마스터/재화/머리위체력바/경험치바/HUD체력바), 3지선다(카드/헤더), 각 폰트(HUD/3지선다/대미지) 10종 실시간 조절 & 기본값 복원 |
| `SkillTuningMagnetConfigurator.cs`        | `SkillTuningMagnetConfigurator`        | 🧲 자석 오브 샌드박스 튜닝: 몬스터 처치 시 자석 오브 드롭 확률(1/N, 1~500) 슬라이더, 즉시 스폰 테스트 버튼, 화면 내 구슬/보석 전역 진공 흡수 즉시 발동 테스트 버튼 |
| `SkillTuningPassiveConfigurator.cs` | `SkillTuningPassiveConfigurator` | 🧬 9종 패시브 스킬 샌드박스 슬라이더 행 생성 및 실시간 핫리로드 연동 헬퍼 |
| `SkillTuningResetController.cs` | `SkillTuningResetController` | 🗑️ 샌드박스 진행도 선택 초기화 컨트롤러: 재화(골드/보석 0), 동료(궁수/전사 제거), 영구 성장 스킬(성좌/메타샵 초기화), 마법 대장간(룬/결정체/리포지 초기화) 4대 항목 선택적 리셋 & 2단계 클릭(더블클릭 확인) 안전장치 탑재 |
| `SkillTuningSliderFactory.cs` | `SkillTuningSliderFactory` | 슬라이더 + [-]/[+] 버튼 + 키보드 숫자 직접 입력창(`InputField`) 완벽 결합 양방향 동기화 팩토리 |
| `SkillTuningWizardStaffConfigurator.cs` | `SkillTuningWizardStaffConfigurator` | 🪄 **마법사 지팡이 8방향 세부조정 모듈**: 동, 남동, 남, 남서, 서, 북서, 북, 북동 8방향 툴바 + 가로(X)/세로(Y)/각도(Z)/소팅순서/크기비율/스프라이트반전 6종 정밀 슬라이더 + 좌우 반대편 대칭 복사(Mirror) + 현재/전체 리셋 + 실시간 플레이어 시선 프리뷰 고정 연동 |
| `SkillLiveApplier.cs` | `SkillLiveApplier` | 스킬 수치 실시간 핫리로드 및 플레이어 보유 패시브 레벨 비례 스탯 실시간 동기화 |
| `SkillTuningPersistenceHelper.cs` | `SkillTuningPersistenceHelper` | 샌드박스 튜닝 데이터 저장([파일에 저장]), 리셋([기본값 복원]), 핫리로드 및 자석 오브 드롭률(`VacuumDropChanceDenominator`) 영속화 전담 헬퍼 |
| `SkillTuningMemoryCache.cs` | `SkillTuningMemoryCache` | L1~L5 레벨 간 이동 시 각 레벨별 커스텀 튜닝 수치를 메모리에 보존/복원하는 세션 캐시 |
| `SkillConfigRepository.cs` | `SkillConfigRepository` | 📁 스킬/몬스터 설정 JSON 저장소 (개발자 로컬 경로 제거, 릴리즈 빌드 `Resources` 우선 로드 / 에디터·개발 빌드 로컬 오버라이드) |
| `UnityPlayerPrefsSettingsStorage.cs` | `UnityPlayerPrefsSettingsStorage` | `GameSettings`용 Unity `PlayerPrefs` 스토리지 구현체 |
| `DevSkillSelectorUiView.cs` | `DevSkillSelectorUiView` | 🛠️ 인게임 개발자 콘솔: 마법사 Only 진화 궁극기 4종(인페르노 화염구, 글레이셜 카타클리즘, 블리자드 노바, 기가스톰 체인) 및 액티브/패시브 실시간 레벨링, 모바일 친화적 대형 버튼/볼드 폰트, ScrollRect 터치 스크롤 뷰 지원 |
| `DevCheatButtonHelper.cs` | `DevCheatButtonHelper` | 💎 개발자 치트 모듈: 모바일 터치 최적화 대형 버튼/헤더 폰트, 보석 3종(+10), 전체보석(+50), 무적, 풀피, 몬스터전멸, 배속, 골드(+1000), 페이즈점프, AI 동료 실시간 소환/해제, **🌟 Act 2 아케인 코어 소환(스포너 자동 바인딩 & 피격 테스트) + Row 10/11 공성 몬스터 4종(공성 골렘, 자폭 고블린, 철갑 방패병, 해골 박격포병) 원클릭 즉시 소환 버튼 탑재** |

---

### 8. Audio, Background & Mobile Touch
| 카테고리 | 파일명 | 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- | :--- |
| **Audio** | `SoundManagerView.cs` | `SoundManagerView` | 🌟 **Phase 1 마스터 오디오 매니저**: Unity `AudioMixer`(`HappyShootMixer.mixer` Master/BGM/SFX/UI 4버스 + 로그 dB + `Normal`/`Paused` 스냅샷), `AudioPackCatalogAsset` 3단 폴백(에셋 클립 오파괴 차단), 32+4(UI) SFX 풀, 상황별 BGM 자동 전환, **보너스: HP 25% 미만 심박 경고음 & 최종 러시 긴장도 BGM 피치** |
| | `AudioPackCatalogAsset.cs` | `AudioPackCatalogAsset` | 🌟 **Phase 1 교체 친화 오디오 팩 카탈로그 (`ScriptableObject`)**: 31 SFX + 8 BGM + AudioMixer/그룹/스냅샷 1클릭 스왑 (`Assets/Resources/Audio/AudioPackCatalog.asset`) |
| | `BgmCrossfadePlayer.cs` | `BgmCrossfadePlayer` | 🌟 **Phase 1 듀얼 `AudioSource` 크로스페이드 BGM 플레이어**: `Time.unscaledDeltaTime` 0-GC 이퀄파워 크로스페이드 및 부드러운 피치 보간 |
| | `ProceduralAudioHelper.cs` | `ProceduralAudioHelper` | 0-GC 루프 BGM 생성기 및 31종 전 SFX 절차적 안전 폴백 생성기 |
| **Core Utils & Art** | `TimeScaleManager.cs` | `TimeScaleManager` | ⏱️ 중앙 Pause Reason Stack, HitStop/배속 통합, 씬 로드 자동 리셋 관리자 (`Time.timeScale` 경합 원천 차단) |
| | `SortingLayerHelper.cs` | `SortingLayerHelper` | 🌟 **Phase 1 6단계 Sorting Layer(`Background`/`GroundDecal`/`Drops`/`Actors`/`VfxProjectiles`/`WorldUi`) 캐싱 & 5cm 정밀도 0-GC Y-Sorting 계산기** |
| | `HitFlashMaterialHelper.cs` + `SpriteUnlitHitFlash.shader` | `HitFlashMaterialHelper` | 🌟 **Phase 1 LDR 전용 0-GC 피격 플래시**: URP HDR OFF 환경에서도 선명한 순백/황금 플래시 출력 (`MaterialPropertyBlock` 공유 머티리얼) |
| | `ArtPackCatalogAsset.cs` + `SpriteAtlasProvider.cs` | `ArtPackCatalogAsset`, `SpriteAtlasProvider` | 🌟 **Phase 1 2D 아트 팩 카탈로그 & 아틀라스 파사드**: 4대 `SpriteAtlas` v2 (`Atlas_Characters`, `Atlas_Monsters`, `Atlas_SkillsVfx`, `Atlas_WorldDrops`) + 71 스프라이트 원클릭 스왑 & 프로덕션 `File.ReadAllBytes` 제거 |
| | `FontHelper.cs` | `FontHelper` | 🌟 **Phase 3 번들 한국어 SDF 폰트 로더**: `HappyShootKR_SDF` (`Pretendard-Bold` 1024×1024, 642 글리프), 공유 1-Pass 아웃라인 머티리얼(`HappyShootKR_SDF_Outline.mat`), `HappyShootIcons_SpriteAsset` 캐싱 (OS 폰트 의존성 0) |
| | `WarriorSkillSpriteHelper.cs` / `WizardSpriteHelper.cs` | `WarriorSkillSpriteHelper`, `WizardSpriteHelper` | 전사/마법사 스킬 및 VFX 절차적 스프라이트 캐시 헬퍼 |
| **Gems & FX** | `ExpGemView.cs` / `GemStoneView.cs` | `ExpGemView`, `GemManagerView`, `GemStoneView`, `GemStoneManagerView` | 경험치 보석·영구 보석 3종 풀링 및 자석 흡수 프레젠테이션 뷰 (`Drops` 레이어) |
| | `BloodEaterManagerView.cs` / `BossLaserBeamManagerView.cs` / `ArcaneExplosionManagerView.cs` | 각 스킬/보스 VFX 매니저 | 흡혈 참격 VFX, 보스 레이저 빔(`VfxProjectiles`, 발사 펀치/쉐이크), 구형 호환 스텁 |
| | `ProceduralSkillAudioHelper.cs` | `ProceduralSkillAudioHelper` | 고유 스킬 및 도트뎀 사운드 합성기 (스텔라 레인 크리스탈, 인페르노 폭발, 화염/전기 도트음) |
| **Background** | `BackgroundManager.cs` | `BackgroundManager` | 무한 배경 타일링: 3x3 그리드(72m x 72m) 0-GC 랩어라운드 + **🌟 Phase 1 마차 탈출 고속 자동 스크롤(`SetAutoScrollVelocity`, -14 ➔ -22 m/s) 및 먼지 1.35x 패럴랙스 연동** |
| | `BackgroundTileView.cs` | `BackgroundTileView` | 개별 배경 타일 렌더러 (`Background` 레이어 `-100`, 24m x 24m) |
| | `BackgroundSpriteHelper.cs` | `BackgroundSpriteHelper` | 🏛️ 2.5D 아이소메트릭 던전 석판 4종 (`SpriteAtlasProvider` 아틀라스 우선 + 프로시저럴 폴백) |
| | `BackgroundAmbientDustView.cs` | `BackgroundAmbientDustView` | 전장 깊이감 28개 앰비언트 부유 먼지 (`Background` 레이어 `-10`, 마차 탈출 1.35x 패럴랙스 스크롤 지원) |
| | `CameraFollowView.cs` | `CameraFollowView` | 🌟 **Phase 1 드리프트 완전 분리 카메라**: `_basePosition` / `_shakeOffset` / `_kickOffset` 분리, `unscaledDeltaTime` `trauma²` Perlin 쉐이크, 방향성 킥(`TriggerDirectionalKick`), `SnapToTarget()`, **보너스: 보스 처치 드라마틱 줌 펀치(`TriggerZoomPunch`)** |
| **Mobile** | `TouchJoystickView.cs` | `TouchJoystickView` | 📱 모바일 순수 플로팅 가상 터치 조이스틱: 손 뗄 시 100% 은닉, 터치 시 동적 생성, PC 마우스 간섭 차단 |
| | `TouchJoystickSpriteHelper.cs` | `TouchJoystickSpriteHelper` | 조이스틱 베이스 링(160x160) & 노브(64x64) 절차적 생성 헬퍼 |
| | `MobilePauseButtonView.cs` | `MobilePauseButtonView` | 모바일 우측 상단 SafeArea 인게임 터치 전용 일시정지 버튼 (**Phase 3: 68×68 엄지 친화 타겟 + TMP/스프라이트 아이콘**) |

### 9. Side-Scrolling Dimension Corridor Mode (3rd Clear Secret Mode)
| 파일명 | 주요 컴포넌트 / 헬퍼 | 설명 |
| :--- | :--- | :--- |
| `DimensionPortalView.cs` | `DimensionPortalView` | 🌀 3회차 보스3(사령왕 리치) 격파 시 스폰되는 차원 포탈. 커스텀 고화질 포탈 스프라이트(`Portal/portal.png`), 유기적 호흡 맥동, 2중 역회전 오라, 진입 시 이동키 입력 잠금(InputLock) 및 정밀 결정론적 나선 흡수 연출 |
| `SideScrollModeController.cs`| `SideScrollModeController` | 🚀 횡스크롤 모드 마스터 컨트롤러: 징검다리 낙하/2회 목숨(❤️❤️) 연동, 마법사 단독 질주(동료 일시 은닉), 탑다운 배경/스포너 100% 은폐, 300m 게이지 HUD, 탈락/승리 연계 |
| `SideScrollPlatformManager.cs`| `SideScrollPlatformManager`| 🌉 입체 징검다리 플랫폼(3.3m 발판, 1.7m 틈새 심연, -1.8f~+0.6f 5단 높낮이) 및 낙하 감지: 1회 추락 시 발판 정중앙 안전 장소 리스폰(❤️💔), 2회 추락 시 탈락 룰 전담 관리자 |
| `SideScrollBackgroundView.cs`| `SideScrollBackgroundView` | 🌌 횡스크롤 전용 100% 불투명 솔리드 우주 백드롭(-60), 3중 패럴랙스(성운 0.15x, 부유 모놀리스 0.45x, 솔리드 차원 그리드) |
| `SideScrollMonsterSpawner.cs`| `SideScrollMonsterSpawner`| 👾 횡스크롤 대량 몬스터 떼스폰: 0.5초마다 지상 슬라임 5~8마리 팩 + 골렘 및 공중 박쥐 편대 쇄도 스케줄러 |
| `UnstableVoidCrystalView.cs` | `UnstableVoidCrystalView` | 💥 차원 불안정 폭발 수정: 타격 시 반경 6m 내 모든 적을 일망타진하는 연쇄 폭발 기믹 |
| `SpeedBoostRingView.cs` | `SpeedBoostRingView` | ⚡ 피버 초가속 링: 통과 시 3.5초간 이동속도 1.7배 상승 + 적 100뎀 로드킬 충격파 버프 |
| `DimensionalVoidCoreView.cs` | `DimensionalVoidCoreView` | 🔮 300m 도달 시 출현하는 거대 차원 핵 보스 뷰: 도망치지 않는 고정형 아레나 보스, 도메인 MonsterEntity 연동으로 모든 스킬/동료 자동 타겟팅 피격, 머리 위 전용 체력바, 근접 전투 피해, 보석/골드 대폭발 격파 연출 |
| `PlayerInputHandler.cs` | `PlayerInputHandler` | 🕹️ 횡스크롤 점프(Space/W/Up/Dpad Up 속도 12.0f, 중력 -28f, 바닥 착지) & 탑다운 대시(Space) 지원 & 발판 중심 안전 리스폰 좌표 등록 & `IsInputLocked` & `TryJump()` & 팝업 닫기/일시정지 직후 오발동 방지 `SuppressActionInputs` 지원 |
| `CompanionView.cs` | `CompanionView` | 👥 횡스크롤 모드 진입 시 마법사 단독 질주를 위해 자동 은닉, 일반 탑다운 복귀 시 정상 복구 |

---

[🔙 메인 APP_MAP으로 돌아가기](../../APP_MAP.md)

- [BossSpriteHelper.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/BossSpriteHelper.cs): Phase 1~3 삼대 보스(Boss1 마그마 로드, Boss2 거미/비룡, Boss3 리치킹) 스프라이트 로딩 전담 헬퍼
- [CustomResourceSpriteLoader.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/CustomResourceSpriteLoader.cs): 보석류(루비/에메랄드/자수정), 경험치 구슬(Exp1/Exp2), 황금 코인, 차원 포탈(`Portal/portal.png`), 자석 오브(`VacuumOrb/vacuum_orb.png`) 고화질 스프라이트 로딩 전담 헬퍼
- [PlayerDashController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerDashController.cs): 플레이어 대시 물리(Ease-Out 감속 곡선), 쿨타임 제어, 고스트 트레일 잔상 스폰 및 **Phase 3 온보딩 튜토리얼 연동 `OnDashed` 이벤트** 발행 컨트롤러
- [PlayerDashGhostTrail.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerDashGhostTrail.cs): 대시 이동 시 생성되는 반투명 고스트 트레일 잔상 페이드아웃 뷰 컴포넌트
- [PlayerDashChargeIndicatorView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Player/PlayerDashChargeIndicatorView.cs): 캐릭터 머리 위 대시 충전 점(살짝 푸른빛 하얀 점 1~3개) 부유 인디케이터 (고깔모자 팁 겹침 방지 최적 Y=1.45m 배치)
- [MobileDashTouchZoneView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/MobileDashTouchZoneView.cs): 모바일 화면 우측 45% 전역 터치존: 탑다운 모드에서는 대시(Dash), 횡스크롤 모드에서는 점프(Jump)로 동적 전환 트리거
- [VacuumOrbView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Gems/VacuumOrbView.cs): 몬스터 처치 시 1/N 확률로 드롭되는 영롱한 진공 자석 크리스탈 오브 (압도적 1.8m 스케일, 네온 오라 맥동, 교차 회전 오비탈 링, 십자 스타 플레어, 3색 반짝이 파티클, 2.5D 마법진 및 그림자)
- [VacuumOrbSpriteFactory.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Gems/VacuumOrbSpriteFactory.cs): 자석 오브용 96x96 절차적 다면체 마법 크리스탈, 오라, 궤도 링, 스타 플레어, 스파클, 바닥 마법진 무할당 메모이제이션 팩토리
- [VacuumBannerTextView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Gems/VacuumBannerTextView.cs): 자석 오브 습득 시 순간 정지 시간 동안 화면에 팝업되는 눈부신 배너 텍스트 팝업 (펀치 바운스, 헤일로 플레어 후광, 골드/시안 네온 글로우 & 부유 페이드아웃)
- [SkillTuningMagnetConfigurator.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningMagnetConfigurator.cs): 샌드박스 패널 내 자석 오브 드롭 확률(1/N), 순간 정지 시간(0.00~0.50s), 4대 텍스트 프리셋(VACUUM!, STORM!, ALL!, SURGE!) 선택기, 오브 즉시 스폰 테스트 및 화면 내 보석 전역 진공 흡수 테스트 버튼 생성기
- [SkillTuningWizardStaffConfigurator.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/UI/SkillTuningWizardStaffConfigurator.cs): 🪄 전투 샌드박스 마법사 지팡이 8방향 정밀 위치/회전/크기/반전/소팅오더 튜닝 전담 컴포넌트 (8방향 퀵 툴바, 6종 정밀 슬라이더, 좌우 대칭 복사, 기본값 복원, 실시간 플레이어 방향 고정 프리뷰)

---

## 🌀 8. 횡스크롤 차원 모드 시스템 (HappyShoot.View.SideScroll)

- [SideScrollModeController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollModeController.cs): 3페이즈 클리어 포탈 진입 시 활성화되는 횡스크롤 차원 모드 마스터 컨트롤러. 300m 질주, 배너 알림 타이머, 2회 추락 탈락 시 GameOver 분기, 종료 시 입력/스탯/카메라(9.0f)/비활성 동료(`FindObjectsInactive.Include`) 완전 복원.
- [SideScrollPlatformManager.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollPlatformManager.cs): 5단계 가변 높이(-1.8f~+0.6f) 플랫폼, 3.3m 발판 너비 & 1.7m 틈새 심연, 넉넉한 착지 스윕 판정, 1회 추락 시 발판 정중앙 안전 장소 리스폰(❤️💔), 2회 추락 탈락 규칙, 심연(-10.5f) 완전 추락 소멸 연출 총괄.
- [SideScrollMonsterSpawner.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollMonsterSpawner.cs): 화면 우측 화면 밖(20m+ 전방)에서 대규모 몬스터 군단(슬라임 러셔, 골렘 선봉, 박쥐 파동), 불안정한 공허 수정, 가속 링, 보석 소나기를 스폰하고 뷰를 즉시 동기화. 300m 보스전 시 고정형 MonsterEntity와 DimensionalVoidCoreView를 결합하여 자동 타겟팅 연동.
- [DimensionPortalView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/DimensionPortalView.cs): 사령왕 리치 처치 시 바닥에 등장하는 차원 균열 포탈 뷰. 커스텀 고화질 포탈 스프라이트, 유기적 호흡 맥동(XY 위상차 스케일링), 크로마틱 틴트 펄스 및 플레이어 진입 감지/횡스크롤 모드 전환 트리거.
- [SideScrollBackgroundView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollBackgroundView.cs): 성운, 심연 산맥, 시공간 왜곡 별무리로 구성된 3중 패럴랙스 횡스크롤 배경 뷰.
- [UnstableVoidCrystalView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/UnstableVoidCrystalView.cs): 타격 시 0.6초 후 대폭발(반경 5.5m, 350 데미지)을 일으켜 몬스터 무리를 일망타진하는 전략 오브젝트.
- [SpeedBoostRingView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SpeedBoostRingView.cs): 통과 시 3.5초간 이속 +70% 폭풍 질주, 로드킬 충격파, 0.05초 간격의 찬란한 비전 고스트 트레일 잔상(Afterimage Ghost Trail) 연출.
- [SideScrollGoldCoinView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/SideScrollGoldCoinView.cs): 횡스크롤 모드 전용 필드 골드 코인 뷰. 몬스터 사망 시 통통 튀며 스폰, 플레이어 자석 흡수, 경험치 3지선다 팝업 방해 없이 대량의 골드 누적.
- [DimensionalVoidCoreView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/SideScroll/DimensionalVoidCoreView.cs): 300m 도달 시 등장하는 차원의 핵 최종 보스. 고정형 배치로 도망 방지, MonsterEntity 연동으로 플레이어/동료 스킬 자동 타겟팅, 머리 위 전용 체력바, 근접 타격 판정, 파괴 시 최종 승리 트리거.
- [MonsterTrainingDummyHelper.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Monsters/MonsterTrainingDummyHelper.cs): 테스트/샌드박스용 훈련 허수아비 및 박쥐 스폰 전담 분리 헬퍼.

---

## 🛡️ 10. Act 2 요새 수호 디펜스 시스템 (HappyShoot.View.Bastion)

- [ArcaneCoreView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreView.cs): 🌟 **Act 2 마스터 아케인 코어 프레젠테이션 뷰**. 부유 보빙, 피격/파괴 연출, 0-GC 재사용 버퍼 기반 3대 공전 포탑 자동 사격, **5.5m 수호 오라 버프(+20% ATK/+15% SPD/+5 HP/s) 실시간 적용/해제**, **슈퍼노바 실제 광역/전멸 데미지 & 바깥 넉백 + 충격파 VFX**.
- [ArcaneCoreAuraRingView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreAuraRingView.cs): 🌀 **반경 5m 수호 오라 데칼 링 뷰**. 2.5D 타원 압축(Y 0.65x), 초당 -15° 부드러운 연속 회전, 펄스 알파 브리딩, 플레이어 진입 시 시각적 밝기 강조.
- [ArcaneCoreHealthBarView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreHealthBarView.cs): 📊 **수정 머리 위 3D 월드 스페이스 체력바 & 마력 슈퍼노바 게이지**. 배경 프레임 + 아웃라인, 옐로우 대미지 딜레이 캐치업 슬라이더, 체력 구간별 컬러 시프트(시안 $\rightarrow$ 주황 $\rightarrow$ 레드), 25% 이하 경고 펄스, `💎 3,000 / 3,000 (100%)` 텍스트 표기, **체력바 하단에 황금빛/보라색 마력 에너지 게이지 바(`_energyFillImage`) 탑재 및 100% 충전 시 `💥 SUPERNOVA READY! (100%)` 점멸 알림**.
- [ArcaneCoreSpriteFactory.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreSpriteFactory.cs): 💎 **0-GC 절차적 크리스탈 텍스처 팩토리**. 128x192 다이아몬드 면분할 크리스탈, 256x256 룬 오라 서클, 32x32 파편 스프라이트 메모이제이션 캐시 제공.
- [BastionDefenseController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/BastionDefenseController.cs): 🌟 **Act 2 요새 수호 마스터 컨트롤러**. 120초 다이나믹 공성 웨이브 타임라인, 영혼 마력 충전, 120초 최종 초신성 전멸 후 **코어 참조(`SetActiveCore(null)`)·오라 버프 완전 해제** 뒤 차원 마차 레일슈터로 안전 전환.
- [ArcaneCoreWarningVignetteView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/ArcaneCoreWarningVignetteView.cs): 🚨 **코어 위기 화면 비네트 경고 뷰**. 코어 체력 30% 이하 시 화면 테두리에 붉은색 사이렌 맥동 펄스 경고(Blur 완전 배제, 0-GC 절차적 방사형 그라디언트 1 DrawCall), 코어 파괴 시 암전 플래시 연출.
- [DimensionalCarriageView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/DimensionalCarriageView.cs): 🌟 **Act 2 Step 5 차원 마차 프레젠테이션 뷰**. `ChassisVisual` 자식 오브젝트 분리(노면 럼블 진동이 루트 좌표를 덮어쓰지 않도록 수정), 듀얼 바퀴 회전, 3인 원정대 마운트 좌표 동기화, 피격 플래시 & 폭발 파괴 연출.
- [DimensionalCarriageSpriteHelper.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/DimensionalCarriageSpriteHelper.cs): 💎 **0-GC 차원 마차 절차적 스프라이트 생성기**. 32x24 픽셀 섀시 본체(철제 림, 마법 룬 트림, 전면 램프) + 12x12 4-스포크 룬 바퀴 + 수평 초고속 속도선(Speed Lines) 정적 캐싱.
- [CarriageEscapeProgressBarView.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/CarriageEscapeProgressBarView.cs): 📊 **인게임 상단 탈출 진행도 UI**. 0%~100% 게이지 및 미니 마차 아이콘이 차원 포탈 아이콘으로 실시간 전진, 잔여 시간 카운트다운(45.0s), 마차 내구도 HP 실시간 색상 변환(초록 $\rightarrow$ 주황 $\rightarrow$ 빨강) 게이지.
- [RailShooterEscapeController.cs](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Bastion/RailShooterEscapeController.cs): 🚂 **Act 2 Step 5 피날레 레일슈터 탈출 총괄 컨트롤러**. 45초 타임라인 시퀀서, 탈출 중 플레이어/동료 이동 잠금(`IsInputLocked`/`IsMountedOnCarriage`), **추격 몬스터 접촉 & 적 투사체 마차 피격 연동**, 탈출 완료/파괴 시 상태 완전 해제.



