# ❄️⚡ 서리폭발(Frost Nova) & 연쇄 번개(Chain Lightning) 고품질 에셋 연동 및 생동감 VFX 연출 계획서

## 1. 개요
형님께서 준비해주신 서리폭발 3장(`frost_ring.png`, `ice_frost_nova.png`, `ice_shard.png`)과 연쇄 번개 3장(`chainlightning_ready.png`, `icon_chain_lightning.png`, `lightning_spark.png`) 총 6장의 고화질 에셋을 전처리하여 엔진에 연동하고, 살아 숨쉬는 듯한 전자기 아크 플리커링과 룬 마법진 회전 팽창 VFX를 구현합니다.

---

## 2. 세부 구현 계획

### 2.1. 에셋 전처리 파이프라인 (`scratch/process_frost_lightning_assets.js`)
1. **서리 충격파 링 (`frost_ring.png` $\rightarrow$ `frost_ring_ready.png`)**:
   - 1024x1024 검은 배경 투명 알파 분리 및 언프리멀티플라이 보정.
   - 중앙 개방형 룬 링 대칭 보존 (피벗 `(0.5f, 0.5f)`).
2. **서리 룬 스톤 아이콘 (`ice_frost_nova.png` $\rightarrow$ `icon_frost_nova_ready.png`)**:
   - 1024x1024 라운드 사각 마스크 투명화 (UI 전용).
3. **얼음 크리스탈 샤드 (`ice_shard.png` $\rightarrow$ `ice_shard_ready.png`)**:
   - 1024x1024 다이아몬드 얼음 쐐기 투명 알파 분리.
4. **연쇄 번개 플라즈마 빔 (`chainlightning_ready.png`)**:
   - 1584x672 수평 빔 검은 배경 투명화 및 양 끝단 수평 페이드 마진 적용 (자연스러운 이음매).
5. **전자기 충격 스파크 버스트 (`lightning_spark.png` $\rightarrow$ `lightning_spark_ready.png`)**:
   - 1024x1024 4방향 전자기 방전 버스트 투명 알파 분리.
6. **번개 룬 스톤 아이콘 (`icon_chain_lightning.png` $\rightarrow$ `icon_chain_lightning_ready.png`)**:
   - 1024x1024 라운드 사각 마스크 투명화 (UI 전용).

---

### 2.2. 하이브리드 로더 확장 ([`CustomSkillSpriteLoader.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/CustomSkillSpriteLoader.cs))
- `GetOrCreateFrostNovaRingSprite()` (PPU 300f, 피벗 (0.5, 0.5))
- `GetOrCreateIceShardSprite()` (PPU 300f, 피벗 (0.5, 0.5))
- `GetOrCreateFrostNovaIconSprite()` (PPU 100f)
- `GetOrCreateLightningBeamSprite()` (PPU 180f, 피벗 (0.5, 0.5))
- `GetOrCreateLightningSparkSprite()` (PPU 300f, 피벗 (0.5, 0.5))
- `GetOrCreateChainLightningIconSprite()` (PPU 100f)
- 모든 로더는 파일 부재 시 기존 절차적 도트 그래픽으로 100% 안전한 자동 폴백(Fallback).

---

### 2.3. 스킬 아이콘 연결 ([`WizardSpriteHelper.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Utils/WizardSpriteHelper.cs))
- `GetOrCreateMagicIcon("frost_nova")` $\rightarrow$ `CustomSkillSpriteLoader.GetOrCreateFrostNovaIconSprite()` 우선 반환.
- `GetOrCreateMagicIcon("chain_lightning")` $\rightarrow$ `CustomSkillSpriteLoader.GetOrCreateChainLightningIconSprite()` 우선 반환.

---

### 2.4. 생동감 넘치는 고퀄리티 연출 ([`MagicSkillManagerView.cs`](file:///k:/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.View/Projectiles/MagicSkillManagerView.cs))
1. **⚡ 연쇄 번개 (Chain Lightning) "살아있는 플라즈마" 연출**:
   - **초고속 플래핑/플리커링 (`flipY` & `flipX` 랜덤 지터)**: 
     - 각 번개 세그먼트가 날아가는 동안 매 프레임(0.03초) 초고속으로 상하/좌우가 뒤집히며 전자기 전류가 파지직거리며 요동치는 비주얼 구현!
     - 세그먼트 두께가 전압에 따라 실시간 펄스(`width * Random.Range(0.85f, 1.2f)`).
   - **타격 노드 전자기 스파크 버스트**:
     - 번개가 적에게 꽂히는 순간 고해상도 `lightning_spark_ready`가 회전하며 팡 터지는 타격 임팩트 연출.
2. **❄️ 서리폭발 (Frost Nova) "재미있고 웅장한 빙결" 연출**:
   - **회전하는 고대 얼음 룬 마법진 팽창**:
     - 원형 충격파 링이 `TargetScale`로 폭발할 때 시계 방향으로 빠르게 회전(`+260°/s`)하면서 외곽 얼음 가시가 적을 베어 넘기는 다이내믹 팽창.
   - **블리자드 노바 이중 파동 역회전**:
     - 1차 링(+280°/s)과 2차 링(-220°/s)이 서로 엇갈리며 회전하는 환상적인 교차 연출.
   - **8방향 크리스탈 얼음 쐐기 비산**:
     - 폭발 순간 사방 8방향으로 날카로운 다이아몬드 얼음 쐐기(`ice_shard_ready`)가 고속 회전하며 튕겨 나감.
     - 몬스터 쇄빙(`MonsterShatteredEvent`) 시에도 화려하게 조각나며 흩어짐.

---

## 3. 검증 계획
- WSL Bash 환경에서 전처리 스크립트 실행 및 결과 확인.
- 도메인 단위 테스트(`TestHost.exe`) 124개 100% ALL PASS 확인.
- `MagicSkillManagerView.cs` 500줄 제한 엄격 준수.
- `APP_MAP.md` 및 `VIEW_MAP.md` 업데이트.
