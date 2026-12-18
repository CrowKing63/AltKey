# 클립보드 패널 검색 필드

> 상태: 구현 완료 + 수동 검증 중 결함 2건 수정 (2026-12-18 — §10, 테스트 522개 통과, 샌드박스 번들 재전달 — **재검증 대기**) | 작성: 2026-12-18
> 관련 문서: `mockup.html` (확정 안 1:1 목업 — 헤더 내장 안 포함 기각 후보 전체), `../archive/feature-panel-size-consistency/plan.md` (H=400 표준 — **이 계획이 높이 값을 436으로 대체**), `../archive/feature-scratchpad/plan.md` (패드 입력 대상 판별의 원형)

## 1. 배경 (현재 동작)

| 항목 | 현재 |
|---|---|
| 클립보드 패널 | 360×400. 행 구조: 헤더 30px(드래그 바 + 정렬/전체 삭제/닫기) → 칩 스트립 38px(고정 항목 있을 때만) → 리스트 `*`(행 pitch 46px) |
| 빠른 메모 패널 | 600×400. H=400은 `feature-panel-size-consistency` 계획의 표준 (짧은 화면에서 겹침이 패딩 안에만 오도록 420 대신 400 선택) |
| 리스트 용량 | 고정 있음 316px → 6행+40px, 없음 354px → 7행+32px |
| 검색 기능 | 없음 — 히스토리/고정 모두 전체 표시 |
| 가상 키보드 텍스트 입력 | `KeyboardViewModel.ScratchPadForegroundBox` — 빠른 메모 전용. 패드가 표시 중 + 포그라운드가 자체 프로세스 창 + `IsScratchPadTarget`(외부 포그라운드 시퀀스 일치)일 때 패드 TextBox 반환 |
| 패드 입력 체인 | `KeyPressed`에서 box 존재 → `ApplyScratchPadSubmode` → VK_HANGUL은 `forceUnicode: true` → 자체 프로세스 분기 스킵 → separator/조합 경유 → `InputMode.Unicode` 강제 + `ConfigureTextBox` + box 포커스 → `AutoCompleteService.OnKey` 조립 → `SendAtomicReplace`/`SendUnicode`(SendInput)가 포커스된 box에 도달 |
| 전제 | `MainWindow.xaml:11` `ShowActivated="False"` — 가상 키 탭이 키보드 창을 포그라운드로 가져오지 않아 패드/외부 앱 포커스가 유지됨 |
| 붙여넣기 플로우 | 행 클릭 → `PrepareInputTarget`(패드 대상이면 true) → 아니면 `RestoreInputForeground`(이전 외부 앱 복원) → Ctrl+V |
| 제안 바 위치 | `KeyboardView.xaml` 내부 (키보드 창) — `SuggestionBarViewModel.PrepareInputTarget = EnsureScratchPadInputTarget` |

호출 지점 전수 (grep 확인): `ScratchPadForegroundBox` 선언 `KeyboardViewModel.cs:514`, 사용 `KeyboardViewModel.cs:637, 1159, 1167`, `MainViewModel.cs:115, 241, 255`. `EnsureScratchPadInputTarget` 배선: `MainViewModel.cs:268`(제안 바), `269`(클립보드 VM).

## 2. 목표

- 클립보드 패널에 검색 필드 추가 — 히스토리 + 고정 항목을 검색어로 필터.
- 텍스트 입력은 빠른 메모와 동일 방식: 가상 키보드 한글 조립이 검색 칸으로 직접 유입되게.
- 리스트 높이 유지: 검색 행 높이만큼 패널 높이를 늘리고, 높이 통일 규칙(두 패널 동일 높이)에 따라 빠른 메모도 함께 436으로.

## 3. 설계

### 3.1 레이아웃 — 전용 검색 행

```
헤더 (30px)          드래그 바 | 정렬 · 전체 삭제 · ✕
검색 행 (36px)       [ 검색 입력 칸 — 전폭 340px, 높이 30px, 상하 마진 3 ]
칩 스트립 (38px)     고정 항목 (조건부 — 기존과 동일)
리스트 (*)           히스토리
```

- 행은 헤더와 칩 스트립 사이에 영구 배치 (고정 항목 유무와 무관하게 항상 표시 — 상태 의존적 등장 없음).
- 입력 칸: 전폭, `Height="30"`, `Margin="0,3"`. 배경 `SettingsHighlight`, CornerRadius 8, 테두리 없음, placeholder "검색"(`SettingsFgHint`), 글자 `SettingsFg`, 캐럿 `SettingsFg`, FontSize 13 (패널 내 행 텍스트와 동일 — 인패널 일관성).
- `AutomationProperties.Name="클립보드 검색 입력"`, `UpdateSourceTrigger=PropertyChanged`.
- 패널 열 때 입력 칸 자동 포커스 안 함 — 패널 목적은 항목 선택(포인터 우선)이고, 열자마자 키 탭이 검색어 입력으로 이어지는 것을 막음. 패드(입력면 목적, onShow에서 포커스)와 의도적으로 다름.

### 3.2 높이 — 400 → 436, 두 패널 통일 + 단일 출처

- 검색 행 36px만큼 패널 높이를 늘려 리스트 용량을 동일하게 유지:

| 상태 | 현재 (H=400) | 검색 행 + H=436 |
|---|---|---|
| 고정 있음 | 316px → 6행+40px | 316px → 6행+40px (동일) |
| 고정 없음 | 354px → 7행+32px | 354px → 7행+32px (동일) |

- 식: 리스트 = H − 16(상하 마진) − 30(헤더) − 36(검색 행) − [38(칩 행)]. H가 행 높이만큼 늘어나면 식의 H와 행이 상쇄되어 리스트 불변.
- 값의 단일 출처: `Themes/Generic.xaml`에 `<sys:Double x:Key="PanelStandardHeight">436</sys:Double>` 추가, 두 XAML의 `Height`는 `{StaticResource PanelStandardHeight}` 참조 (폭은 각자 유지: 360/600). 두 패널이 나란히 열릴 때 높이 통일 규칙을 코드 구조로 보장 — 주석 금지라 관례 문서화만으로는 어긋나기 쉬움.
- 짧은 화면(768 노트북) 트레이드오프: 기존 표준은 "여유 396 < 400 → 4px 겹침(패딩 안)"이었으나 436이면 약 40px 겹침(키보드 하단 행 일부). 사용자 화면(작업 영역 1659×960)에서는 발생하지 않고, 드래그로 회피 가능 — §7 A3 참조.

### 3.3 필터링

- `ClipboardViewModel`에 `[ObservableProperty] private string _searchQuery = "";` — `OnSearchQueryChanged` → `RefreshItems()`.
- 판별: `public static bool MatchesQuery(string text, string query)` — query trim 후 비어 있으면 전부, `text.Contains(query, StringComparison.OrdinalIgnoreCase)`. `FormatCopiedAt`의 public static 선례를 따라 VM에서 직접 테스트 가능하게.
- 적용 범위: `RefreshItems`의 고정·히스토리 소스 양쪽에 동일한 필터. (확정 2026-12-18: 함께 필터)
- 칩 스트립: 필터 후 고정 0건이면 기존 `ShowFavoritesSection` 데이터 기반대로 스트립 숨김 (신규 팝인 아님 — 기존 조건부 동작 재사용).
- 빈 상태 문구: query 비어 있지 않은데 결과 0건 → `EmptyStateMessage = "검색 결과가 없습니다"`. 기존 메시지("아직 복사한 항목이 없습니다")는 query 비 있을 때 유지.
- 패널 열 때 query 초기화: `ClipboardPanelWindow`의 기존 `IsVisibleChanged`(show 분기)에서 `_viewModel.SearchQuery = ""`.
- Escape: 현재는 무조건 닫기. 변경 — query 비어 있지 않으면 먼저 지우고(열림 유지), 두 번째 Escape에 닫기.
- 지우기 버튼 (2026-12-18 추가): ✕(24×24, `RowActionButtonStyle` 재사용)가 입력 칸 우측 끝에 고정 — query 비어 있지 않을 때만 표시(`InvBoolToVis`). 클릭 시 query를 지우고 입력 칸 포커스 복귀(`Focusable=False` — 클릭이 포커스를 빼앗지 않음). TextBox 우측 패딩 32로 버튼 영역 예약(레이아웃 시프트 없음). 키보드 경로는 기존 Escape 유지.

### 3.4 입력 라우팅 — 빠른 메모 방식 일반화

핵심: 현재 box 공급자와 대상 판별이 패드 전용이므로 클립보드 검색 칸이 동일한 경로를 타려면 (a) 병렬 공급자+대상 추적, (b) `KeyPressed` 분기의 box 참조 확장, (c) 포커스 회수 배선이 필요하다.

**(a) 대상 추적 — `AutoCompleteService`에 패드 3종미러 추가**

- `MarkClipboardSearchFocused(long externalForegroundSequence)` / `IsClipboardSearchTarget(long seq)` / `EndClipboardSearchSession()` — 패드의 `_padFocusSequence` 추적과 동일한 시퀀스 방식, 서브모드 로직 없음(패드 전용).
- **상호 배타**: 각 `Mark*`가 반대편 시퀀스를 -1로 리셋 — "마지막 포커스가 입력 대상" (last-focus-wins). 패드와 검색 칸이 같은 외부 시퀀스에서 번갈아 포커스될 때 양쪽 모두 대상이 되어 공급자 우선순위가 모호해지는 것을 차단.
- 시퀀스 방식인 이유: `IsKeyboardFocused`는 다른 창 활성화 시 풀린다 — 실제 키보드 창 탭·행 클릭 플로우에서 포커스가 흔들려도 대상 판별이 유지되어야 함. 패드가 검증한 메커니즘 그대로.

**(b) 공급자 + `KeyPressed` 분기 확장 — `KeyboardViewModel`**

- 새 프로퍼티: `public Func<TextBox?>? ClipboardSearchBox { get; set; }` — 조건: 클립보드 패널 표시 중 + 포그라운드 자체가 프로세스 + `IsClipboardSearchTarget(시퀀스)`.
- `KeyPressed`에서 `var inputBox = ScratchPadForegroundBox?.Invoke() ?? ClipboardSearchBox?.Invoke();` 계산 후 분기 적용:

| 지점 | 현재 | 변경 |
|---|---|---|
| L637-639 `ApplyScratchPadSubmode` | `scratchPadBox` | **변경 없음** (패드 전용 — 검색 대상일 때 서브모드 세션 강제 금지) |
| L641-647 VK_HANGUL `forceUnicode` | `scratchPadBox is not null` | `inputBox is not null` |
| L661 자체 프로세스 조기 분기 | `scratchPadBox is null` | `inputBox is null` (검색 대상이면 이 분기 스킵 → 조립 경로) |
| L686-699 separator 포커스 | `scratchPadBox` | `inputBox` |
| L701-708 모드 강제·ConfigureTextBox·포커스 | `scratchPadBox` | `inputBox` |
| L1159 `OnForegroundChangedForIme` IME 동기화 스킵 | pad box null 체크 | `(pad ?? search) is null` |
| L1167 `OnImeStateChanged` 동기화 스킵 | pad box null 체크 | 동일 |

- `MainViewModel.cs:115`(자동완성 끄기 시 처리)도 합성 조건으로 확장. `ApplyScratchPadSubmode`는 패드 세션 비활성 시 no-op이므로 그대로 두면 검색 대상+패드 세션 없음 → else 분기(IME 상태 동기화)가 탐 — 허용 가능, 별도 처리 안 함.

**(c) 배선 — `MainViewModel` + 창 코드비하인드**

- `ClipboardSearchBox` 와이어링: 패널 표시 + `IsClipboardSearchTarget` + `IsOwnProcessWindow(fg)` → `_clipboardPanelWindow.SearchBox` (패드 와이어링 `MainViewModel.cs:241`의 거울).
- `ClipboardPanelWindow`: 검색 칸 `x:Name="SearchBox"` 노출(패드 `InputBox` 선례), `GotKeyboardFocus` → `OnSearchBoxFocused` 이벤트 → MainViewModel이 `MarkClipboardSearchFocused(_profileService.ExternalForegroundSequence)`.
- 클립보드 패널 등록(`MainViewModel.cs:271`)에 `onHide: () => _autoCompleteService.EndClipboardSearchSession()` 추가 (패드 `EndScratchPadSession` 미러). 외부 앱 전환은 시퀀스 불일가로 자동 만료.
- `Host_PreviewMouseDown` 미러: `ScratchPadWindow`가 호스트(키보드 창) 클릭 시 패드 box를 재포커스하는 핸들러(`ScratchPadWindow.xaml.cs:41`)와 동일 것을 `ClipboardPanelWindow`에 추가 — 대상 판별이 검색이면 SearchBox 재포커스. (보조 안전망 — `KeyPressed`의 매 키 포커스 복구와 함께 동작)

**(d) `PrepareInputTarget` — 두 배선은 다르게 (중요)**

- `clipboardViewModel.PrepareInputTarget`: **패드 전용 유지**. 검색 대상까지 true를 반환하면 `PasteItem`이 `RestoreInputForeground`를 건너뛰어 Ctrl+V가 검색 칸으로 간다 — 행 클릭의 의미는 "외부 앱에 붙여넣기"이기 때문이다.
- `suggestionBarViewModel.PrepareInputTarget`: 일반화 — `EnsurePanelInputTarget`: 패드 대상 → 기존 패드 플로우, else 검색 대상 → 클립보드 패널 `EnsureForeground` + `ConfigureTextBox` + SearchBox 포커스, else false. 제안 수락 시 `SendAtomicReplace`의 SendInput이 검색 칸에 도달하도록 보장.

**(e) 행 클릭 시 조합 확정**

- 검색어 조합 중(미확정 자모 존재) 행을 클릭하면 붙여넣기 대상 복원과 조합 상태(`TrackedOnScreenLength`)가 어긋남 — 다음 조립이 외부 앱 텍스트를 BS할 위험.
- 대응: `ClipboardViewModel`에 `Action? FinalizeCompositionBeforePaste` 콜백 추가(MainViewModel이 `_autoCompleteService.OnSeparator()`로 배선 — `OnSeparator`는 상태 확정·학습·트래킹 리셋만 하고 SendInput하지 않음), `PasteItem` 최상에서 호출.
- 패드의 붙여넣기 버튼에도 동일 잠재 엣지가 있음 — 같은 콜백을 패드 VM에도 배선할지 여부는 §7 A5.

### 3.5 검색어 필터 세부

- 대소문자 무시 부분 일치. 자모 초성 검색은 수동 검증 중 추가 확정 — 딕셔너리 충실 버전 (§10.2).
- 결과 내 일치 부분 하이라이트는 범위 밖.

## 4. 제약 — §2 핵심 보호 준수 표

`docs/auto-complet/CORE-LOGIC-PROTECTION.md` §2 대상별 대조:

| 보호 규칙 | 이 계획의 대응 |
|---|---|
| `HangulComposer` 내부 알고리즘 | 미변경 — 라우팅 확장만, 조립 로직 불침투 |
| `KeyPressed → OnKey → HandleKey` 순서 | 미변경 — 공급자 확장은 box null 여부를 바꿀 뿐 파이프라인 순서 불변 |
| `TrackedOnScreenLength` 1:1 동기화 | 패드와 동일한 `SendAtomicReplace` 경로 사용. 물리 키보드로 검색 칸을 직접 편집해 조합 중 텍스트가 어긋나는 엣지는 패드 TextBox에도 동일 노출 — 신규 아님 |
| `SendAtomicReplace` 단일 SendInput | 미변경 |
| `InputService.Mode` 결정 | 미변경 |
| 조합키 판별 `HasActiveModifiersExcludingShift` | 미변경 |
| `jamo == null` 시 `FinalizeComposition` 미호출 | 미변경 |
| `AutoCompleteService` 얇은 래퍼 규율 | 신규 멤버는 대상 추적 상태(`_padFocusSequence` 동류 UI 상태) — 조립 로직 아님, `IInputLanguageModule` 위임 구조 불변 |
| `IsSeparatorKey` | 미변경 — 분리자 키 집합을 넓히지 않는다(VM 현행 구현은 VK_SPACE만 확인, 구두점은 모듈 내부 `KoreanInputModule.IsSeparator`가 처리). 검색 칸에서 Enter는 separator(조합 확정)로 동작하고 VK_RETURN은 단일행 TextBox에서 무효 — 의도된 동작 |
| VK_HANGUL 통합 경로 | `ToggleInputLanguage` 내부 미변경 — `forceUnicode` 트리거 조건만 확장. 패드 세션 비활성 시 `_scratchPadSubmode` 미러 갱신은 inert |
| 자동완성 기본 OFF | 미변경 — 검색 입력은 자동완성 토글과 독립 (조합 주입은 Unicode 트랙, 제안 표시는 기존 게이트 그대로) |

기타 제약:

- 두 패널 높이 연동은 `PanelStandardHeight` 단일 출처로 구조화 — XAML에 리터럴 436을 다시 박지 않는다.
- `AnchoredPanelsLayout`/`AnchoredPanelService`는 창 Width/Height를 동적으로 읽으므로 배치 로직 변경 불요. 나란히 열림 총너비 360+600+4=964 ≤ 작업 영역 — 불변.
- 검색 기능은 헤더 버튼과 무관 — 기존 클립보드 버튼 활성화 조건에 영향 없음.
- 수동 검증 필요한 변경 — 완료 시 샌드박스 번들(§4 레시피)까지 전달.

## 5. 수정 파일

| 파일 | 변경 |
|---|---|
| `AltKey/Themes/Generic.xaml` | `PanelStandardHeight` (sys:Double 436) 추가 |
| `AltKey/Views/ClipboardPanelWindow.xaml` | `Height` → StaticResource, 검색 행(RowDefinition 36) + 입력 칸 + 지우기 버튼(✕, `InvBoolToVis`, 우측 패딩 32 예약) 추가 |
| `AltKey/Views/ClipboardPanelWindow.xaml.cs` | `SearchBox` 노출, `OnSearchBoxFocused` 이벤트, Escape 분기(query 클리어 우선), `Host_PreviewMouseDown` 미러, show 시 query 초기화, `ClearSearch_Click` |
| `AltKey/Views/ScratchPadWindow.xaml` | `Height` → StaticResource |
| `AltKey/ViewModels/ClipboardViewModel.cs` | `SearchQuery` + `OnSearchQueryChanged`, `MatchesQuery` (public static), `EmptyStateMessage` 분기, `FinalizeCompositionBeforePaste` 콜백 |
| `AltKey/Services/AutoCompleteService.cs` | 클립보드 검색 대상 3종 + 상호 배타 |
| `AltKey/ViewModels/KeyboardViewModel.cs` | `ClipboardSearchBox` 프로퍼티, §3.4(b) 표의 분기 확장 |
| `AltKey/ViewModels/MainViewModel.cs` | 공급자 와이어링, `OnSearchBoxFocused` 구독, 클립보드 등록 `onHide`, `EnsurePanelInputTarget` 일반화(제안 바용), `FinalizeCompositionBeforePaste` 배선 |
| `AltKey.Tests/Clipboard/ClipboardViewModelSearchTests.cs` (신규) | `MatchesQuery` 단위 테스트 |
| `AltKey.Tests/Clipboard/ClipboardSearchTargetTests.cs` (신규) | 대상 추적 3종·상호 배타·시퀀스 불일치 (`ScratchPadSubmodeTests`의 Fake/Testable 하네스 미러) |
| `AltKey.Tests/AnchoredPanels/AnchoredPanelsLayoutTests.cs` | 픽스처 H 400→436 (L11-12) + 높이 파생 어설션 재계산: 하반부_위에(296), 정확히_중심선(520−400−4), 복수_아래 rowBottom(+400 ×3), 복수_위 rowBottom/rowTop(±400). 폴백·클램프 테스트(117~140)도 높이 파생 확인 |
| `docs/archive/feature-panel-size-consistency/plan.md` | H=436 대체 포인터 한 줄 |

테스트 하네스 비고: `ClipboardViewModel` 생성자가 `WpfApp.Current.Dispatcher.Invoke`를 사용해 유닛 테스트에서 직접 생성 불가 — 필터 로직은 public static으로 분리해 테스트하고, VM 배선은 수동 검증으로 확인한다. `AnchoredPanelsLayoutTests`의 픽스처는 실 패널 치수를 미러하는 관례( archived 계획 §수정 파일)를 따라 436으로 갱신.

## 6. 테스트 계획

- 신규 단위: `MatchesQuery`(대소문자 무시, trim, 빈 query→전부, 한글 부분 일치, query보다 긴 텍스트), 대상 추적(mark/check/clear, 상호 배타, 시퀀스 불일치→false, End 후 false).
- 갱신: `AnchoredPanelsLayoutTests` 픽스처+파생 어설션.
- 전체 스위트: `dotnet test AltKey.Tests/AltKey.Tests.csproj` — §5 체크리스트의 `HangulComposerTests`·`KoreanInputModuleTests` 녹색 포함.
- 수동 시나리오 4종(§2 체크리스트): "해+ㅆ → 했", "ㄷㅏㄹㄱ → 닭", "화사 3회 BS → 빈 필드", "엔터 조합 중 → 다음 줄" — 검색 행 추가가 조합 경로를 바꾸지 않는지 확인.

## 7. 수동 검증 체크리스트 (샌드박스 번들)

1. 패널 열기 — 검색 행 표시, 리스트 행 수 현재와 동일(고정 6행/없음 7행), 칩 스트립 조건부 동작 불변.
2. 빠른 메모 열기 — 높이 436, 두 패널 나란히 열림 시 상/하단 정렬 일치.
3. 물리 키보드 검색어 입력 — 히스토리·고정 동시 필터, 무관 항목 사라짐, 결과 0건 시 "검색 결과가 없습니다".
4. 가상 키보드 한글 입력 검색 칸 — 조립·제안·확정 모두 검색 칸에 반영, 한/영 토글이 내부 서브모드 전환.
5. 검색어 조합 중 행 클릭 — 조합 확정(검색어 남음) 후 외부 앱에 붙여넣기, 다음 입력이 외부 텍스트를 지우지 않음.
6. 행 클릭 붙여넣기 — 검색 칸 포커스 상태에서 외부 앱 복원·Ctrl+V 정상, 패널 열림 유지 옵션 시 검색어 보존.
7. 패드+클립보드 동시 — 검색 칸↔패드 box 포커스 전환 시 가상 키보드 입력 대상이 따라감, 패널 hide 후 재열림 시 입력 대상 초기화.
8. Escape·지우기 버튼 — query 있으면 Escape 클리어(패널 유지), 없으면 닫기. ✕ 버튼은 query 있을 때만 표시되고 클릭 시 클리어·캐럿이 입력 칸으로 복귀하며 레이아웃 시프트 없음. 패널 재열림 시 query 비어 있음.
9. 관리자(VirtualKey 모드) 변형 — 검색 입력·붙여넣기 플로우 동일 동작.
10. 자동완성 OFF 상태 — 검색 입력은 동작, 제안 바 미표시(기존 게이트).
11. (가능 시) 768급 짧은 화면 — 겹침 범위 확인(§3.2 트레이드오프).
12. 조합 이어짐 수정(§10.1) — 외부 앱(가상 키 모드)에서 "가나다" 입력 후 구분자 없이 검색 칸(또는 패드 입력 칸)으로 포커스 이동 → ㄱ 입력 시 새 조합이 나와야지 "닭"이 나오면 안 됨. 외부 앱 A→B 전환 후 제안 바가 이전 조립으로 오염되지 않는지 포함. 동일 문맥 내 재포커스(제안 바 클릭 후 복귀)에서는 조합이 유지되어야 함.
13. 자모 검색(§10.2) — "ㄱ" → "간다" 매칭(첫 음절 초성), "가ㄴ" → "가나다" 매칭, "가"/"ㄱㅏ" → "강산" 매칭(초성+중성 성분, 종성 무관), "ㄱㄴ"은 불일치, 영문 검색 불변.

## 8. 가정·오픈 질문

- **A1. 고정 항목 필터 여부** — 확정: 함께 필터 (사용자 확인 2026-12-18). 필터 후 고정 0건이면 칩 스트립 숨김(기존 데이터 기반 동작).
- **A2. Enter → 첫 결과 붙여넣기** — v1 미포함(행 클릭이 주 경로). 키보드 접근 사용자에게는 가치 있을 수 있어 옵션으로 남김.
- **A3. 짧은 화면 겹침** — H=400 표준의 근거(768 노트북에서 패딩 내 4px)가 436이면 약 40px 겹침으로 커짐. 사용자 화면(960)에서는 무관 + 드래그 회피 가능 — 높이 인상 결정에 따른 수용 트레이드오프로 기록. 거부 시 대안: 검색 행 30px 축소(입력 칸 24 → 터치 정확도 재악화).
- **A4. 검색 칸 글자 크기** — 고정 13px(패널 내 행 텍스트와 동일). 빠른 메모는 스케일 폰트(`ScaledSettingsBodyLargeFontSize`)를 쓰므로 패널 간 일관성은 이미 갈라져 있음 — 글자 크기 설정 연동은 별도 결정.
- **A5. 패드 붙여넣기 버튼 조합 엣지** — §3.4(e)의 동일 수정을 패드에도 배선할지 여부.

## 9. 설계 결정 기록

- **헤더 내장 검색 칸(드래그 바 옆)** — 기각. 폭 360이면 143px(한글 약 9자), 440으로 넓혀도 190px·높이 24px로 터치 정확도 낮고 헤더가 어수림 (목업 `mockup.html`의 "헤더 내장" 변형).
- **검색 행 + 패널 높이 400 유지** — 기각. 리스트 1행 감소(고정 없음 기준 7→6행) — 사용자가 명시적으로 배제한 손실 (목업 "검색 행 · 높이 400" 변형).
- **검색 행 + 높이 436** — 확정. 전폭 30px 입력 칸, 리스트 용량 불변, 높이 통일은 두 패널 동시 인상으로 유지 (사용자: "함께 높여야 해").
- **H=400 표준 대체** — `feature-panel-size-consistency`의 400을 이 계획의 436이 대체 (구간: 검색 행 36px). 구 문서에 포인터 추가.
- **높이 단일 출처** — XAML 리터럴 동기화 관례(주석 금지 시대) 대신 `PanelStandardHeight` 리소스.
- **입력 대상 판별 시퀀스 방식** — `IsKeyboardFocused` 대신 패드 검증 시퀀스 추적 미러 + 상호 배타 (마지막 포커스 우선).
- **클립보드 `PrepareInputTarget` 패드 전용 유지** — 행 클릭 붙여넣기는 외부 앱 대상이여야 함 (검색 대상이 이를 가로채면 안 됨).
- **고정 항목 필터 범위** — 함께 필터 확정 (사용자 확인 2026-12-18). 검색 동작 일관성 우선, 필터 후 고정 0건이면 칩 스트립 숨김.

## 10. 수동 검증 중 발견된 결함과 수정 (2026-12-18)

### 10.1 조합 상태 이어짐 (버그 1)

**현상**: 외부 앱에서 가상 키 모드로 조립 중("가나다"에서 "다" 조합 상태) 검색 칸(또는 패드 입력 칸)으로 포커스를 옮기면 이어서 입력할 때 이전 조립이 이어져 깨진 글자("다"+ㄱ → "닭")가 출력된다.

**원인 추적**:

- `KoreanInputModule.HandleKey`의 VirtualKey 분기(KoreanInputModule.cs:101-105)는 입력 대상과 무관하게 자모 tap마다 `_composer.Feed`를 호출한다 — `HangulComposer`는 포커스 문맥과 생애주기가 없는 전역 미러가 된다.
- 포커스 이동 체인(`GotKeyboardFocus` → `OnSearchBoxFocused`/`OnInputBoxFocused` → `Mark*Focused`) 어디에도 조합 상태 초기화가 없다.
- 다음 키 입력 시 `KeyPressed`에서 box 대상이면 `InputMode.Unicode`가 강제되어(KoreanViewModel.cs:708) Unicode 트랙이 이전 조합 상태를 이어서 조립한다 — `HangulComposer.FeedChoseong`(HangulComposer.cs:177-181)이 종성 없는 "다"에 ㄱ을 종성으로 붙여 "닭"을 `SendAtomicReplace`로 주입.
- 모드 무관: Unicode 모드 외부 앱 입력도 같은 `Feed`를 타므로 동일 오염.
- 패드도 동일 구조로 동일 결함을 갖는다(`BeginScratchPadSession`/`ApplyScratchPadSubmode`는 서브모드 불일치 시에만 동작 — 평시 no-op).
- 추가 발견: 외부 앱 A → 외부 앱 B 전환 시에도 미러가 이어져 제안 바 오염 + 학습이 켜진 모드에서 garbage 단어 학습.

**수정**:

- `AutoCompleteService.MarkScratchPadFocused`/`MarkClipboardSearchFocused`: 이전 시퀀스와 새 시퀀스가 다르면(첫 마크 -1 포함) `_module.CancelComposition()`. 동일 시퀀스 재마크(제안 바 클릭 등 자체 창 경유 복귀)는 skip — box 대상 중에는 `composer.Current == box 조립 텍스트` 미러 불변식이 필요하므로 매 재포커스 리셋은 `SendAtomicReplace` BS 계산을 어긋나게 한다.
- `KeyboardViewModel.OnForegroundChangedForIme`: 디퍼드 람다에서 포그라운드가 외부 프로세스면 `CancelComposition()` — 외부 문맥 진입 시 이전 조립은 OS 프리에딧과 함께 죽은 것이므로 취소하는 것이 맞다. external↔external, box→external 오염 모두 차단.
- `CancelComposition` 선택 이유: 학습 미수행(`RecordWord` 없음 — `KoreanInputModuleSuggestionTests.CancelComposition_does_not_learn_word` 기존 테스트가 보장), 컨텍스트 클리어, `ResetTrackedLength`. 대안으로 거론된 `OnSeparator` 방식은 stale 조립을 단어 학습하고 `_suggestionContext`에 컨텍스트를 이관해 초기화 목적이 아니라 오염 이식이 되어 기각.
- 취소 후 box에 이전 텍스트가 남아도 후속 입력은 조립 꼬리에만 작동(BS 수 = composer 기준)하므로 추가 동작은 정확하다.

**수정 파일**: `AutoCompleteService.cs` (Mark 2종), `KeyboardViewModel.cs` (`OnForegroundChangedForIme`).

### 10.2 자모 검색 미작동 (버그 2)

**현상**: 리스트에 "간다"가 있어도 검색 칸에 "ㄱ"을 입력해도 걸리지 않는다.

**원인**: `MatchesQuery`가 `Contains` 문자열 리터럴 부분 일치뿐이다 — "ㄱ"은 조립 음절 텍스트의 substring이 아니다.

**수정 — 딕셔너리 충실 버전 (사용자 결정 2026-12-18) → 같은 날 해체 정규화로 개선**: `KoreanDictionary.MatchesJamoQuery` (public static).

초안(규칙 기반): 단일 자모 → 첫 음절 초성 일치, 음절+자모("가ㄴ") → prefix + 다음 음절 초성 일치. 같은 날 추가 피드백("초성+중성 입력은 완전히 일치하는 경우에만 검색된다 — 단어 제안 방식과 다르다")으로 **해체 정규화 방식**으로 대체:

- 쿼리와 텍스트 양쪽을 호환 자모 시퀀스로 정규화(음절 → NFD 분해 → `CompatibilityJamoMap`으로 호환 자모 매핑, 비한글 문자는 그대로) 후 **텍스트 시작 기준 접두사 일치**.
- 기존 두 규칙은 모두 특수케이스로 함의됨: 단일 자모 = 첫 위치 해체 접두사, 음절+자모 = 음절 경계를 넘는 해체 접두사("가ㄴ" → "ㄱㅏㄴ" ⊑ "ㄱㅏㄴㅏㄷㅏ").
- 신규 동작: 초성+중성 성분 매칭 — "가"(조립 음절) 또는 "ㄱㅏ"(원자모) 모두 "강산"/"간다"의 첫 음절 성분(ㄱㅏ, 종성 무관)과 접두사 일치. 입력 경로(가상 키보드 조립 vs 원자모)와 무관하게 동일 결과.
- 순수 자모 복수("ㄱㄴ")는 불일치 유지 — 해체 시퀀트 "ㄱㄴ"이 "ㄱㅏㄴㅏ"의 접두사가 아님. 딕셔너리 동작과 동일.
- 위치 범위는 텍스트 시작 유지(확정된 초성 매칭 범위와 일관 — "오늘 가나다"는 "ㄱ" 불일치). 중간 위치 리터럴/영문 부분 일치는 `Contains(OrdinalIgnoreCase)` 경로가 담당.
- `ClipboardViewModel.MatchesQuery`: `Contains` OR `MatchesJamoQuery` — 영문/리터럴 경로는 불변.
- 동등성: 초안(a) 규칙 기반 테스트 전부 그대로 통과(해체 정규화는 하위 호환).

**수정 파일**: `KoreanDictionary.cs` (`MatchesJamoQuery`), `ClipboardViewModel.cs` (`MatchesQuery`).

### 10.3 테스트

- `ClipboardViewModelSearchTests`: 자모 케이스 6건 추가 (단일 자모 첫 음절, 첫 음절 외 위치 불일치, 음절+자모, 자모 복수 불일치, 영문 유지, 원자모 텍스트 Contains 경로).
- `ClipboardSearchTargetTests`: Mark 취소 2건 (시퀀스 변경 → 취소, 동일 시퀀스 → 유지).
- 전체 스위트 522개 통과 (기존 514 + 신규 8). 기존 Mark 테스트 6건은 clean 모듈에서 no-op이라 영향 없음.
- 외부↔외부 취소(§10.1 VM 훅)는 WinEvent+디스패처 통합 경로라 단위 테스트 대신 수동 검증(§7 12)으로 확인한다.