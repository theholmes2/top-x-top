# 로컬 레벨업·경험치·힘 투자 UI 개발계획

2026-12-05 · 탑x탑 dev · 구현 승인 전 초안. 수치와 화면 배치는 프로토타입 제안이다.

## 1. 플레이어가 보게 될 변화

처치한 순간 XP 바가 오른다. 필요량을 넘으면 같은 Tick에 레벨과 포인트가 오르고 남은 XP가 다음 바에 표시된다. 화면의 **힘 +**를 한 번 누르면 미사용 스탯 포인트 1을 소비한다. 확정된 공격력은 다음 타격 순간부터 적용된다. 난이도를 바꿔도 같은 플레이 세션의 성장값을 이어 쓴다. 이번 로컬 시연은 Play 종료 시 초기화한다. 서버 구간 정산·저장·복원은 [별도 합의](서버_성장_구간정산_보류.md)를 따른다.

## 2. 성장 규칙과 제안값

| 항목 | 제안 | 검증 조건 |
|---|---|---|
| 시작 | 레벨 1, 현재 XP와 미사용 포인트 0. 힘과 공격력은 기존 PlayerStatsConfig에서 읽음 | 현재 에셋의 힘 0, 공격력 8로 시작 |
| 레벨 L → L+1 | 필요 XP = 20 + 10 × (L−1), 최대 레벨 100 | 필요량 양수, 증가분 음수 금지. 레벨 100은 XP 0·만렙 표시 |
| 레벨당 지급 | 스탯 포인트 3, 스킬 포인트 1 | 오른 레벨 수만큼 각각 지급. 첫 화면은 스킬 포인트 잔액만 표시하고 소비 기능은 후속 |
| 처치당 XP | 슬라임 5, 쥐 8, 고블린 12, 늑대 16, 골렘 25 | 종류별 에셋에 명시. 음수는 설정 오류, 0은 무보상 |
| 힘 투자 | 1포인트 → 힘 +1, 현재 공격력 +2. 힘 상한 300 | 초기 힘을 공격력에 재가산하지 않는다. 잔액·힘 상한·공격력 표현 범위를 클릭마다 재검사 |

XP와 임계값 계산은 long으로 수행한다. 현재 XP에 이번 정수 보상을 합산한 뒤, 다음 레벨 필요량을 차감할 수 있는 동안 반복한다. 반복 횟수는 남은 레벨 수 이내다. 마지막 레벨 도달분의 포인트까지 지급하고 초과 XP는 버린다. Root는 시작 전에 최대 레벨까지의 포인트 합계가 저장 타입 범위 안인지, 힘 상한이 초기 힘 이상인지 확인한다. 투자 시 최종 공격력이 int 범위를 넘으면 차감 없이 거절한다.

**예시.** 레벨 1에서 XP 55를 받으면 20과 30을 차감해 레벨 3, XP 5/40, 스탯 6, 스킬 2가 된다. 힘을 한 번 올리면 스탯 5, 힘 1, 공격력 10이다. 위력 1000‰·방어력 0인 다음 타격은 HP가 충분할 때 피해 10이다.

## 3. 처치에서 다음 타격까지

1. 현재 SimulationTickGlue.CommitStrike는 타격 대상의 대여 State를 보관해 피해와 쿨타임을 확정한다. 양수 피해만 CombatHitBus에 알리고 finally에서 사망한 대상에 대해 EnemySpawnGlue.TryBeginDeath를 호출한다.
2. TryBeginDeath에 예상 EnemyState 인수를 받는 경로를 추가한다. CommitStrike가 보관한 State와 현재 대여 State의 참조 일치, HP 0, 활성 목록 소속을 모두 확인한다. 적 ID와 카탈로그 XP를 지역 값으로 확보한다. 활성 목록 제거와 점유 해제를 확정한 직후, 표시 순서 갱신이나 애니메이션·풀 반환보다 먼저 EnemyDefeatedBus에 한 번 방송한다. 기존 ReleaseActive에 섞인 RefreshDisplayOrder는 이 경로에서 논리 확정 뒤 별도로 수행한다. 표시 실패는 진단하고 사망 정리까지 진행한다.
3. 동일 대여 재호출은 이미 활성 목록에서 빠져 거절된다. 재대여한 개체에 이전 State로 요청하면 거절된다. 난이도 교체, 일반 Despawn, 사망 모션 완료와 Scope 종료의 풀 반환은 처치 방송을 호출하지 않는다. 향후 즉사도 실제 생존 대상을 사망시킨 뒤 같은 State로 이 진입점을 호출한다.
4. 전투 시작 전에 연결한 성장 소비자가 확정 XP를 즉시 적용한다. 처치당 최종 상태 통지는 1회다. HP 변화, 피격 방송, UI 표시, 사망 애니메이션 종료는 XP 지급 트리거로 사용하지 않는다.
5. 버튼 → ViewModel → 성장 Brick에서 동기적으로 재검사 → 포인트·힘·공격력 모두 변경 → 최종 값 한 번 통지 → R3로 화면 갱신. 차감과 공격력 변경 사이에는 이벤트나 await를 두지 않는다. 중복 리스너는 제거하며, 각각의 유효한 연속 클릭은 개별 투자로 처리한다.
6. AttackBrick.TryAttack은 이미 실행할 때마다 attacker.Attack을 읽는다. 같은 PlayerState 인스턴스를 주입하므로 선딜 예약 후 투자해도 다음 실제 타격에 반영된다. 확정된 이전 피해와 쿨타임에는 소급하지 않는다.

## 4. 구현할 C# 목록

경로 기준은 Assets/Scripts다. 메서드명은 현재 구현을 기준으로 적었고 신규 API 이름은 제안이다.

| 수정할 기존 파일 | 현재 위치와 변경할 책임 |
|---|---|
| Enemy/EnemyStatsConfig.cs | BaseDefense 옆에 처치 XP 정수 killXp와 읽기 속성 KillXp 추가. Validate에서 음수 거절. 클래스 설명도 처치 XP 포함으로 수정 |
| Enemy/EnemyCatalogGlue.cs | Definition 생성자가 받는 ID·프리팹·전투 수치에 KillXp 추가. 유효성 검사 후 고정값으로 보관. GetRequired(id)가 같은 정의에서 보상을 제공 |
| Enemy/EnemySpawnGlue.cs | 생성자에 Scope의 처치 버스 주입. TryBeginDeath·ReleaseActive 경계를 3절대로 변경. 기존 두 인수 진입점이 필요한 동기 호출자는 현재 State를 캡처하는 래퍼로 유지하되, 예약·지연 경로는 예상 State를 반드시 전달 |
| Simulation/SimulationTickGlue.cs | CommitStrike의 finally에서 TryBeginDeath(target, state, nowMs) 호출. 피해 계산·피격 버스·후딜·페이드 순서는 현재 흐름 유지 |
| Simulation/CombatCompositionRoot.cs | ValidateSceneReferences에 성장 Config·View 검사 추가. RegisterEnemiesAndSpawn에서 KillXp 매핑. Configure에서 RegisterPlayer가 만든 동일 객체를 RegisterCombat 및 신규 RegisterGrowth로 전달. 버스 1개를 spawner와 성장 소비자가 공유. BuildCallback에서 첫 Tick 전 구독·View.Bind, Scope 종료 시 정리 |

| 추가할 파일 | 소유 데이터와 주요 API |
|---|---|
| Player/PlayerGrowthConfig.cs | ScriptableObject. 레벨 상한·필요 XP 기본량/증가량·레벨당 두 포인트·힘 상한/공격 증가량 제공. Validate는 설정 범위를 검사. Root가 숫자만 Brick에 전달 |
| Player/PlayerGrowthBrick.cs | 플레이어당 하나. 레벨·현재 XP·두 잔액만 소유. Strength와 Attack은 주입한 PlayerState에서 조회. RequiredXp, CanInvestStrength, GrantKillXp(int), TryInvestStrength(), Changed 제공. 성공 투자 시 기존 ChangeStrength와 ChangeAttack을 각각 한 번 호출. 모든 필드 확정 후 소비자 통지, 관찰자 실패 격리 |
| Combat/EnemyDefeatedBus.cs | 확정 사실의 동기 방송. Publish(EnemyId id, int killXp), 구독 및 해제. 대여 객체를 구독자가 보관할 필요가 없도록 값만 전달. 기존 CombatHitBus의 소비자별 예외 격리 방식을 따른다 |
| Player/PlayerGrowthViewModel.cs | Unity 비의존. Brick.Changed를 구독하고 화면에 필요한 값만 담은 읽기 전용 R3 상태 하나를 제공. 현재/필요 XP·만렙·레벨·두 잔액·힘·공격력·버튼 가능 여부를 묶어 게시. InvestStrength()는 Brick에 위임. Dispose에서 모델 구독과 R3 자원 정리 |
| Player/PlayerGrowthView.cs | 씬 MonoBehaviour. Bind/Unbind/Render에서 TMP_Text, 채움 Image, Button 연결. 버튼은 VM 명령 한 번 호출. 재바인딩·파괴 시 앞선 구독 및 버튼 리스너 해제 |

Root의 RegisterGrowth에서 처치 버스와 Brick을 잇는 작은 구독을 소유하고 DisposeCallback에서 해제한다. 전투 발행자는 성장·UI를 참조하지 않는다. Brick과 ViewModel에는 Scene·ScriptableObject·DI 컨테이너를 전달하지 않는다. PlayerState.ChangeStrength, CharacterState.ChangeAttack, AttackBrick.TryAttack, SkillUseBrick과 EnemyPoolGlue는 기존 API를 재사용한다. 이후 장비 등 다른 경로에서 힘·공격력이 변경되는 기능을 추가할 때는 해당 변경도 성장 표시 통지에 연결해야 한다.

## 5. 에셋·씬 연결과 표시 수명

- 신규 Assets/Configs/Player/PlayerGrowthConfig.asset을 SampleScene의 CombatCompositionRoot에 연결한다. Assets/Configs/Enemy 아래 SlimeStatsConfig, RatStatsConfig, GoblinStatsConfig, WolfStatsConfig, GolemStatsConfig 각각에 XP를 입력한다. 기존 EnemyCatalogConfig가 가리키는 에셋을 그대로 쓴다.
- Assets/Scenes/SampleScene.unity의 기존 DifficultyHUD Canvas 안에 좌측 상단 GrowthPanel을 추가한다. 난이도 선택 영역과 겹치지 않게 배치하고 암전 오버레이 아래에 둔다. 레벨 텍스트, XP 수치와 수평 Filled Image, 미사용 스탯/스킬 포인트, 힘, 공격력, 힘 + 버튼을 PlayerGrowthView 직렬화 필드에 연결한다. Root에는 View 한 개만 연결한다. UI 이벤트 시스템과 CanvasScaler를 재사용한다.
- 성장 모델·버스·VM은 같은 전투 Scope 수명이다. 화면이 숨겨져도 모델은 처치 보상을 받는다. 재표시·재바인딩 첫 프레임에는 최신 값을 그린다. 잔액 0·힘 상한·공격력 한계에서 버튼을 비활성화하며 입력 시점에도 같은 조건을 검사한다. 만렙은 MAX와 가득 찬 바를 표시해 분모 0을 피한다.
- Root는 누락된 설정과 참조 필드명을 시작 시 진단한다. 유효한 전투 중 View 렌더 오류는 이미 확정한 처치·투자를 되돌리지 않는다. 별도 Update나 프레임별 XP 검사 없이 운용한다.

## 6. 승인 후 검증 및 발표 증거

| 단계 | 재현과 합격 기준 |
|---|---|
| Unity 없는 Brick 검사 | XP 0·19·20·55를 독립 초기 상태에 적용. 19+1, 한 번에 여러 레벨, 마지막 레벨 초과·만렙 추가 처치, 음수 설정, 공격력 오버플로를 검사. 잔액 1에서 두 번 클릭하면 첫 투자만 성공. 상한에서 실패한 클릭 전후 세 값 동일 |
| 단독 VM 검사 | 테스트 PlayerState·Brick에 VM만 연결하고 R3 발행 값 기록. 55 XP와 힘 + 예시 수치, 버튼 활성/비활성, 투자 중간값 미노출, Dispose 뒤 통지 중단 확인. 플레이 없이 실행할 반복 가능한 검사 코드를 기존 Docs/Validation 방식으로 보관 |
| 전투 통합 | 비치명·0 피해는 XP 0, 치명타 1회는 정의값 1회. 같은 죽은 대상 재처리, 사망 연출 실패·즉시 반환, 난이도 전환으로 제거, 재대여 뒤 옛 State 요청은 추가 XP 0. 새 대여 처치는 새 보상. 즉사 경로는 공통 진입점 직접 호출로 확장 계약 검사 |
| 공격 전후 | 같은 공격자, 방어력 0, 충분한 HP, 위력 1000‰로 투자 전 8·후 10 비교. 예약 후 타격 전 투자도 확인. 처치 방송의 별도 소비자가 예외를 던져도 XP·사망 정리 각 1회 |
| 실제 UI | Play Mode에서 슬라임 4회 처치해 레벨 2·XP 0/30·스탯 3·스킬 1 확인. 힘 + 세 번 후 힘 3·공격력 14·잔액 0과 버튼 비활성 확인. 난이도 전환, 패널 숨김/재표시, 재바인딩 뒤 클릭 1회당 차감 1. PC 마우스·터치 입력 경로 및 좁은 화면에서 바·버튼·기존 난이도 UI 겹침 확인 |
| 회귀·기록 | 최신 Unity 컴파일, 기존 전투·스폰·풀·난이도 검사 재실행. Docs/Validation에서 Definition 생성 또는 스포너를 직접 조립하는 기존 검사에도 명시적 테스트 XP와 테스트 버스를 공급한다. 설정값·처치 전후 수치·타격 결과를 로그와 화면 캡처로 기록. 에디터와 실기기 결과를 구분한다 |

구현 순서는 성장 규칙 단독 검증 → 적 정의 및 처치 연결 → ViewModel 단독 검증 → 씬 UI 바인딩 → 전투·화면 통합 검증이다. 현재 산출물은 검토용 설계 문서다.

## 7. 후속 무기 기획 합의 (2026-12-06)

- **초기 장착 기준은 헌터 레벨 하나다.** 시작 무기는 레벨 1부터 쓸 수 있다. 민첩 등 힘 외에 실제로 선택할 수 있는 투자처가 생기면, 무기의 특성에 맞춰 일부 무기에 요구 스탯을 추가한다.
- **후속 예시 — 민첩 단검.** 민첩에 투자해 요구치를 충족하면 단검을 장착할 수 있고, 그 단검을 들었을 때 인간형 적을 더 잘 잡는 구상이다. 민첩은 장착 자격을, 인간형 상대의 이점은 단검의 전투 특성을 담당한다. 요구 민첩 수치와 인간형 상대 효과는 밸런스 테스트에서 정한다.
- **비교용 예시 — 힘 대검.** 힘 요구치를 충족한 헌터가 무거운 대검을 장착하는 구상이다. 두 예시 모두 장착 시 요구 스탯을 소비하지 않는다.
