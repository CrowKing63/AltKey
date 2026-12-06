# 상단바 탭 미리보기 UI 개선 계획

- 상태: 계획(미구현)
- 작성: 2026-12-06
- 동반 파일: `mockup.html` (같은 폴더) — A(현재 행 목록) / B(미리보기+탭 선택) 비교, 시나리오 3종(현재 설정 · 좌우 8개 · 숨김 버튼) 전환 가능

## 배경 (현재 동작)

| 항목 | 현재 동작 |
| --- | --- |
| 상단바 탭 구조 | `AltKey/Views/SettingsWindow.xaml:338` 부근 — 좌측/우측 상단바 행 목록(ItemsControl, `HeaderButtonRowTemplate` `SettingsWindow.xaml:46`) + "상세 편집 진입" 섹션 |
| 행 구성 | 체크박스(표시 여부), 36×28 아이콘 칩, 이름+툴팁/접근성 이름, 기본/커스텀 배지, `◄ 우측 ►`/`◄ 좌측 ►` 위치 토글(`SettingsWindow.xaml.cs:106` 라벨 로직), ▲▼ 이동, 커스텀만 편집/복제/삭제 |
| 실제 상단바 | `AltKey/Views/KeyboardView.xaml:129`~ — 높이 28, 좌측: 타이틀 "AltKey" + 좌측 칩(32×28) / 중앙: ←↑ [드래그 바 필 36×4] ↓→(화살표 18×18, opacity 0.78) / 우측: 우측 칩 + 접기(32×28) + 닫기(32×28, 오른쪽 끝 모서리 0,16,16,0) |
| 데이터 소스 | `SettingsViewModel.HeaderButtons`(`SettingsViewModel.cs:156`), Position별 필터 `LeftHeaderButtons`/`RightHeaderButtons`(`:158`) |
| 편집 커맨드 | 전부 기존 것 재사용 가능: `MoveHeaderButtonUp/Down`(MoveWithinSide), `ToggleHeaderButtonPosition`(MoveToOtherSideEnd), `SaveHeaderButtons`(검증+저장), `AddCustomHeaderButton`/`EditCustomHeaderButton`(AltKey.Tools IPC), `Duplicate`/`Remove`(`SettingsViewModel.cs:1027` 부근) |
| 한도 | 좌/우 표시 최대 8개씩, 커스텀 최대 10개(`HeaderButtonConfig.cs:18`~). 초과 시 메시지 + 설정값 복원(`TryValidateHeaderButtonLayout`, `SettingsViewModel.cs:983` 부근) |
| 라이브 반영 | `SaveHeaderButtons` → `ConfigService.Update` → `ConfigChanged` → `MainViewModel.RebuildHeaderButtons`(`MainViewModel.cs:314`, `:716`~) → 실제 상단바 즉시 갱신 |

문제:
- 행 목록만으로는 실제 상단바가 어떻게 생겼는지 한눈에 알 수 없고, 버튼이 많아지면 스크롤이 길어진다.
- 행의 순서/좌우와 실제 바의 위치 사이에 시각적 연결이 없어 "어디에 놓이는지"를 머릿말로 매핑해야 한다.
- 이름·툴팁·접근성 이름 정보가 행 텍스트에 흩어져 있어 "하나 골라서 상세 보기" 구조가 없다.

## 목표

- 상단바 탭의 행 목록을 "현재 설정대로 실제 상단바를 그대로 렌더링한 미리보기"로 대체한다.
- 미리보기는 드래그 바를 기준으로 렌더를 2줄로 나눈다 — 줄 사이에 별도 구획을 두지 않는다.
- 미리보기 칩을 탭해서 선택 → 아래 툴바에서 순서·좌우·표시·속성 편집.
- 숨겨진 버튼도 흐린 칩으로 보여줘서 다시 켤 수 있게 한다.
- 새 설정 서피이스 추가 안 함, 드래그&드롭 안 함(터치 우선), 새 인라인 편집기 안 함(AltKey.Tools IPC 유지).

## 설계

### 미리보기 패널

- 배경/칩 색상은 실제 상단바 브러시를 재사용한다(`KeyboardBg` 배경, `TitleFg` 칩 전경, `HeaderBarHoverBg` 호버) — 테마/재질을 자동 따라가고 새 테마 키는 만들지 않는다.
- 2줄 분할(드래그 바 = 필 중앙 기준):

| 줄 | 구성 (왼쪽 → 오른쪽) |
| --- | --- |
| 1줄 | AltKey 타이틀 마크(정적, 흐림) · 좌측 칩(순서대로) · ← · ↑ · 필 좌반쪽 |
| 2줄 | 필 우반쪽 · ↓ · → · 우측 칩(순서대로) · 접기 ▲ · 닫기 ✕ |

- 중앙 가구(화살표, 필 반쪽)와 접기/닫기는 상호작용 없음, 흐림(opacity 약 0.5) — 맥락 표시 전용.
- 두 줄 사이에는 별도 구분 구획을 두지 않는다 — 미세한 헤어라인(또는 간격) 정도만. (2026-12-06 사용자 피드백: "가운데에 따로 렌더할 필요 없음")
- 칩:
  - 시각 크기 = 실제와 동일한 32×28. 아이콘 = `EffectiveIconText`, 글꼴 14. 텍스트형 아이콘("제안" "P↟" "P↡" "Ā")은 11.5 semibold.
  - 히트 영역은 ≥32×32(패딩/마진으로 확장) — 터치 우선 원칙.
  - 숨김: opacity 0.35 + 1px 점선 외곽. 클릭 가능(다시 켜짐).
  - 선택: 2px 링 + 연한 배경 물들임. 링 브러시 = `KeyFgHold` 재사용(다크 #C4B5FD 라벤더 / 라이트 #4C1D95 — 테마를 따라감, 새 테마 키 없음).
- 탭 순서 = 시각 순서(1줄 → 2줄). 칩은 Focusable=True — 실제 상단바 칩은 Focusable=False이지만 미리보기는 키보드/스크린리더 조작이 가능해야 한다.

### 선택 툴바 (패널 아래, 선택이 있을 때만 표시)

버튼 최소 높이 32. 전부 기존 커맨드 재사용.

| 버튼 | 연결 | 비고 |
| --- | --- | --- |
| ◀ 순서 / 순서 ▶ | `MoveHeaderButtonUp/Down` (MoveWithinSide) | ◀=위, ▶=아래. 양 끝에서는 비활성 |
| ◄ 좌측으로 / 우측으로 ► | `ToggleHeaderButtonPosition` (MoveToOtherSideEnd) | 저장 시 한도 검증 → 초과 시 메시지 + 복원 |
| 표시 끄기 / 표시 켜기 | `Visible` 토글 → `SaveHeaderButtons` | 기존 검증 경로 동일 |
| 편집 (커스텀만) | `EditCustomHeaderButton` → AltKey.Tools IPC | 인라인 편집기 없음 — Tools 분리 유지 |
| 복제 (커스텀만) | `DuplicateCustomHeaderButton` | 최대 10개 검사 |
| 삭제 (커스텀만) | `RemoveCustomHeaderButton` | 기존 예/아니오 확인 대화상자 유지 |

- 상세 행(툴바 버튼 아래): 아이콘 + 이름 + 기본/커스텀 + 좌우 + 위치 + 표시 여부 + (커스텀: `DescribeHeaderButtonAction` 결과, `SettingsViewModel.cs:948`~) — 기존 행 목록에 있던 이름/툴팁/접근성 이름 정보를 여기로 옮긴다.
- 칩 툴팁 = `EffectiveTooltip`, 자동화 이름 = `EffectiveAccessibleName`.

### 상태·배선

- 신규(`SettingsViewModel`): `SelectedHeaderButton`(HeaderButtonConfig?) + `SelectHeaderButtonCommand` — 선택된 칩을 다시 누르면 해제.
- 미리보기는 기존 `LeftHeaderButtons`/`RightHeaderButtons`에 바인딩. 컬렉션 변경 알림은 이미 발생하므로 별도 배선 없음.
- 선택 링은 칩 ↔ `SelectedHeaderButton` 일치 비교로 표현(동등성 컨버터 또는 동등한 방식).
- 모든 변경은 기존 커맨드 → `SaveHeaderButtons` → `ConfigChanged` 경로를 타므로 실제 상단바 라이브 반영이 자동으로 따라온다. 새 저장 경로 없음.

### 행 목록 처리

- `HeaderButtonRowTemplate`과 좌/우 행 목록 ItemsControl은 제거한다.
- "상세 편집 진입" 섹션(새 커스텀 단축키 추가 + 한도 요약)은 그대로 유지한다.

## 제약

| 점검 | 결과 |
| --- | --- |
| CORE-LOGIC-PROTECTION.md §2 (자동완성/한글 조합/IME) | 해당 없음 — 설정 UI 레이어 변경. AutoComplete 칩은 미리보기의 설정 항목일 뿐이며 IsToggle 동작에는 관여하지 않음 |
| AltKey.Tools 분리 아키텍처 | 유지 — 속성 편집은 기존 IPC 실행 경로 사용, 로직 복제 없음 |
| 테마 계층 | 새 테마 키 없음 — 기존 브러시 재사용(선택 링도 `KeyFgHold`) |
| 옵션 서피이스 | 새 설정 없음 — 기존 토글/삭제/추가 유지 |
| 주석 금지(§8) | 구현 코드에 주석 없음 |

## 수정 파일

| 파일 | 변경 |
| --- | --- |
| `AltKey/Views/SettingsWindow.xaml` | 상단바 탭 콘텐츠 교체: 미리보기 패널(2줄 분할) + 선택 툴바 템플릿 추가, `HeaderButtonRowTemplate`·행 목록 제거, 상세 편집 진입 유지 |
| `AltKey/ViewModels/SettingsViewModel.cs` | `SelectedHeaderButton`/`SelectHeaderButtonCommand` 추가, 상세 행 속성 |
| `AltKey.Tests/HeaderButton/HeaderButtonPreviewSelectionTests.cs` (신규) | 아래 테스트 계획 |

## 테스트 계획

신규 파일 `AltKey.Tests/HeaderButton/HeaderButtonPreviewSelectionTests.cs`(400줄 이하):
1. `SelectHeaderButtonCommand` 선택 → 해제 토글.
2. ◀▶ 순서 이동이 좌우 경계를 존중(MoveWithinSide 양 끝 no-op).
3. 좌우 이동/표시 토글의 한도 초과 → 거부 + 설정값 복원(기존 `TryValidateHeaderButtonLayout` 경로).
4. 숨김 칩도 선택 가능하고 다시 켜짐.
5. 상세 행 텍스트: 내장 = 툴팁, 커스텀 = `DescribeHeaderButtonAction` 결과.

기존 테스트 감사: `HeaderButtonRowTemplate`/`SettingsWindow` XAML을 직접 참조하는 테스트는 없다(grep 확인). `AltKey.Tests/HeaderButton/`의 기존 테스트는 모델 레벨(`HeaderButtonEnsureBuiltInsTests` 등)이라 영향 없음.

빌드: `dotnet test AltKey.Tests\AltKey.Tests.csproj`.

## 수동 검증 체크리스트

AGENTS.md §4 레시피로 샌드박스 번들(`dist/AltKey-sandbox`, self-contained + `SandboxTestBuild` + layouts + 포터블 config.json)을 만들어 검증:
1. 설정 → 상단바 탭: 미리보기가 실제 상단바와 일치(순서/아이콘/좌우) — 실제 상단바(펼친 상태)와 나란히 비교.
2. 2줄 분할: 1줄 끝 ←↑ + 필 좌반쪽, 2줄 시작 필 우반쪽 + ↓→, 우측 그룹 끝에 접기/닫기. 줄 사이 별도 구획 없음.
3. 칩 탭 → 링 + 툴바. ◀▶ 순서 변경 → 실제 상단바가 즉시(live) 바뀜.
4. 좌우 이동, 표시 끄기/켜기, 숨김 칩 점선 표현과 재 활성화.
5. 한도 초과(좌/우 8개, 커스텀 10개) → 메시지 + 복원.
6. 커스텀: 편집 → AltKey.Tools 창 열림, 복제, 삭제 확인 대화상자.
7. 새 커스텀 단축키 추가 → 삽입 위치(설정 버튼 앞).
8. 테마/재질 변경(라이트/다크/시스템, 재질 3종) → 미리보기 색이 따라옴.
9. 터치: 칩 탭 대상 ≥32, 호버 의존 없음.
10. Narrator: 칩 접근성 이름/툴팁 낭독, 툴바 포커스 이동.
11. 키보드: Tab 탐색, Enter/Space로 선택.

## 가정·미해결 질문

가정 (이대로 진행하며, 다르면 말씀):
- 행 목록은 미리보기 + 선택 툴바로 완전 대체. 이름/툴팁/접근성 이름 정보는 상세 행 + 칩 자동화 이름으로 유지.
- 숨김 칩 표현(점선 + 35% 흐림)으로 충분.
- 미리보기의 중앙 고정 요소(화살표/필 반쪽)와 접기/닫기는 상호작용 없음.
- 선택 링은 `KeyFgHold` 재사용(새 테마 키 없음).

미해결:
- 1줄에 AltKey 타이틀 마크를 넣을지(충실도 vs 단순함) — 목업은 정적 흐림 마크로 포함.
- 미리보기 칩 크기를 창 배율(60~200%)에 따라 스케일링할지 — 현재는 실제 크기 고정 + 히트 영역 확장 쪽으로 기울임.
- 줄 사이 미세 헤어라인 vs 순수 간격 — 목업 보고 결정.

## 설계 결정 기록

- 2026-12-06 (사용자 피드백): 두 줄 사이에 별도 구분 구획(화살표+필 밴드) 안을 제시했었다 → 거부. 드래그 바 기준 분할 렌더로 변경: 1줄 오른쪽 끝에 ←↑ + 필 좌반쪽, 2줄 왼쪽 시작에 필 우반쪽 + ↓→를 이어 붙이고 줄 사이에 별도 구획을 두지 않는다.
- 2026-12-06 (사용자 피드백): 미리보기의 좌·우 버튼 갯수 라벨(카운트 캡) 제거 — 한도 정보는 '상세 편집 진입'의 요약 문구로 충분.
- 드래그&드롭 순서 이동 채택 안 함 — 터치 우선 원칙(호버/드래그 의존 금지) + 기존 커맨드 재사용 가성비.
- 인라인 속성 편집기 채택 안 함 — AltKey.Tools 분리 아키텍처, 로직 복제 회피.