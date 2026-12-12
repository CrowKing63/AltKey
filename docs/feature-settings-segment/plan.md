# 설정 창 세그먼트 컨트롤 전환 계획

상태: 구현 완료 — 수동 검증 대기 (샌드박스 번들 전달 후 사용자 확인까지 커밋 보류)
목업: 같은 폴더의 `mockup.html` (브라우저 인터랙션 + 렌더링 검증 완료)

## 배경

설정 창의 "고르기"류 컨트롤이 원이 있는 라디오, 네모 체크박스, 드롭다운 콤보 세 가지 컨트롤 언어로 흩어져 있다. 사용자의 조작 환경은 포인팅 디바이스 우선(터치·시선)이고, 체크박스 네모(~18px)가 가장 약한 터치 타겟이다. 또한 enum 콤보 4개가 멤버 이름(영문)을 그대로 노출한다.

### 현재 인벤토리

**메인 창 (SettingsWindow.xaml)**

| 그룹 | 현재 컨트롤 | 바인딩 | 행 | 비고 |
|---|---|---|---|---|
| 테마 | 라디오 ×4 | ThemeIsSystem/Light/Dark/HighContrast (proxy bool) | 179-188 | TabIndex 10-13, 첫 번째에 x:Name=AppearanceFirstFocusable |
| 재질 | 라디오 ×3 | MaterialIsPlastic/Metal/Wood (proxy bool) | 193-195 | IsEnabled=IsMaterialEnabled (고대비에서 비활성), TabIndex 14-16 |
| 키 사운드 스타일 | 라디오 ×7 | SoundIsOne..Seven (proxy bool, SoundPreset int) | 510-516 | GroupName=SoundPreset, Visibility=SoundEnabled, TabIndex 39-45 |
| AI 텍스트 처리 | 라디오 ×2 | IsLocalAi (OneWay + Checked 핸들러) | 597-605 | GroupName=AiBackend, 핸들러 SettingsWindow.xaml.cs:30-34 |
| 켜기/끄기 체크박스 ×14 | CheckBox | AlwaysOnTop(204), ActiveOpacityEnabled(225), IdleOpacityEnabled(241, IsEnabled=CanUseIdleOpacity), RunOnStartup(415, x:Name=BehaviorFirstFocusable, Visibility=IsPackagedStartup 반전), SkipCloseConfirm(443), ClipboardCloseAfterPaste(456), KeyRepeatEnabled(469), DwellEnabled(491), SoundEnabled(503), TtsEnabled(538, x:Name=A11yFirstFocusable), TtsOnHover(543, IsEnabled=TtsEnabled), ReducedMotionEnabled(556), KeyboardA11yNavigationEnabled(564), SwitchScanEnabled(576) | — | |
| 기본 레이아웃 | ComboBox | AvailableLayouts (ObservableCollection — 사용자 데이터, 동적) | 258 | 세그먼트 불가, 콤보 유지 |
| LiveRegion 공지 모드 | ComboBox | SwitchScanAnnounceModes (고정 enum ×3) | 587 | Off/SelectionOnly/EveryMove 영문 노출 |

**포커스 가시화 서브 창 (FocusA11ySettingsWindow.xaml)**

| 항목 | 현재 컨트롤 | 바인딩 | 행 | 비고 |
|---|---|---|---|---|
| 탐색 범위 | ComboBox | KeyboardA11yNavigationScopes (고정 enum ×3) | 52 | KeysOnly/KeysAndSuggestions/AllControls 영문 노출 |
| 포커스 이동 시 현재 포커스 공지 | CheckBox | KeyboardA11yAnnounceFocus | 61-63 | |
| 탐색 종료 키 | TextBox | KeyboardA11yExitKey | 57 | 유지 |

**스위치 스캔 서브 창 (SwitchScanSettingsWindow.xaml)**

| 항목 | 현재 컨트롤 | 바인딩 | 행 | 비고 |
|---|---|---|---|---|
| 스캔 방식 | ComboBox | SwitchScanModes (고정 enum ×3: Linear/RowColumn/Manual) | 60 | IsEnabled=SwitchScanEnabled |
| 제안 스캔 우선순위 | ComboBox | SwitchScanSuggestionPriorities (고정 enum ×2: BeforeKeyboard/AfterKeyboard) | 93 | IsEnabled=SwitchScanEnabled |
| 2스위치 모드 사용 | CheckBox | SwitchScanTwoSwitch | 54 | IsEnabled=SwitchScanEnabled |
| 끝에서 처음으로 이어서 스캔 | CheckBox | SwitchScanWrapEnabled | 82 | IsEnabled=SwitchScanEnabled |
| 자동완성 제안/현재 단어 포함 | CheckBox | SwitchScanIncludeSuggestions | 87 | IsEnabled=SwitchScanEnabled |
| NumericAdjuster ×4, 키 매핑 TextBox ×5 | | SwitchScanIntervalMs 외 | 45/65/71/77, 102-106 | 유지 |

### 문제

1. 터치 타겟: 체크박스 네모 ~18px — 32px 기준 미달.
2. 영문 enum 노출: 콤보 4개(메인 1 + 서브 3) 모두 DisplayMemberPath/converter 없이 멤버 이름 그대로.
3. 컨트롤 언어 불일치: 같은 "고르기" 의미에 라디오/체크박스/콤보 세 형태가 섞여 있다.

### 검증된 호출 지점·결합도

- enum 배열 프로퍼티(SettingsViewModel.cs:140-143)의 소비자는 XAML 콤보 4개뿐 — 테스트·AltKey.Tools 참조 0건 → 전환 후 삭제 안전.
- 기존 테스트(AccessibilitySafetyTests, WindowOpacityProfileTests, Services/SoundSettingsTests)는 VM·config 레벨 프로퍼티(SoundPreset, ActiveOpacityEnabled, SwitchScanMode 등)를 참조하고 UI 컨트롤을 참조하지 않는다 → 컨트롤 전환의 영향 없음, 초록 기대.
- proxy bool 패턴 확인: SoundIsOne..Seven(VM:71-77), ThemeIs*(223-226), MaterialIs*(228-230) — 모두 `set { if (value) ...; }` guard-true 패턴.
- fan-out 지점 확인: OnThemeModeChanged(428-437), OnMaterialModeChanged(439-447), OnSoundPresetChanged(595-603), OnKeyboardA11yNavigationScopeChanged(661-665), OnSwitchScanModeChanged(727-731), OnSwitchScanSuggestionPriorityChanged(799-803), OnSwitchScanAnnounceModeChanged(805-809).

## 목표

1. 설정 창(메인 + 서브 2개)의 모든 "고르기"류 컨트롤을 세그먼트 컨트롤로 통일.
2. 터치 타겟 32px 이상 확보 (셀 min-height 34px).
3. enum 값을 한글 라벨로 노출.
4. 접근성 보존: 라디오 버튼 automation peer, 키보드 포커스, 스크린 리더 공지.
5. VM 프로퍼티 시맨틱 불변 — 설정 키, 기본값, 저장 경로는 그대로.

## 설계

### 컨트롤 방식 — RadioButton을 세그먼트로 스타일링

셀마다 RadioButton(같은 GroupName = 한 그룹). 별도 사용자 컨트롤을 만들지 않는 이유:

- AutomationPeer(라디오 버튼 + 선택 상태), 키보드 포커스 모델이 그대로 보존된다 — 새 컨트롤/AutomationPeer 작업 불필요.
- 같은 GroupName 배타성이 오늘과 동일하게 동작.
- 그룹마다 명시적 GroupName 부여 — 켜기/끄기 쌍은 `"OnOff:<프로퍼티명>"`처럼 고유 이름. (같은 탭에 켜기/끄기 그룹이 여러 개라 컨테이너 기본 그룹화에 의존하면 위험.)

시각: 컨테이너 Border(모서리 반경, SettingsBorder 테두리, SettingsHighlight 배경), 셀 사이 구분선, 선택 셀 = AccentBrush 배경 + SettingsFg 전경.

- 전경 선택 근거: DataGridCell 선택 선례(SettingsControls.xaml:96-99, AccentBrush + SettingsFg). ComboBoxItem 선택(:58-61)은 Black 전경 하드코딩이라 따르지 않는다 — 다크 테마에서 테마 안전하지 않다. AccentBrush 실측: 라이트 #405B9AD4(반투명), 다크 #4A6FA5CC(반투명), 고대비 #FF0000FF — SettingsFg(#FF141420 / #EEFFFFFF / #FFFFFFFF)와 어떤 테마든 대비 확보.
- 셀: min-height 34px, padding 12,6, 라디오 원 제거, IsChecked 트리거 → 강조.
- IsEnabled=False 트리거(색 옅어짐) 필수 — 재질 그룹(고대비 비활성)과 서브 창 게이팅 컨트롤(SwitchScanEnabled 등)이 실제로 비활성화된다.
- IsKeyboardFocused 시각(아웃라인), IsMouseOver 은은한 배경 피드백(색만 — hover 의존 기능 없음).

스타일 위치: Themes/SettingsControls.xaml에 keyed 스타일 추가. App.xaml:12에서 앱 전역 병합이라 서브 창이 자동 상속. keyed 스타일은 독립 정의(전경 명시) — 암시적 RadioButton 스타일(:26-28)에 의존하지 않는다.

### 바인딩 패턴

**(a) 기존 라디오 그룹 (테마/재질/사운드/AI): 바인딩 불변, 시각만 교체.** VM 무수정. AI 백엔드는 OneWay + Checked 핸들러 패턴 유지(SettingsWindow.xaml.cs:30-34).

**(b) 켜기/끄기 체크박스 → 라디오 ×2:** 직접 바인딩 + InverseBooleanConverter(Convert/ConvertBack 모두 존재 — Converters/InverseBooleanConverter.cs:9-13). IsChecked는 기본 TwoWay(기존 ThemeIs* 라디오가 같은 패턴으로 동작 중). 수렴 검증: 사용자가 끄기 셀 클릭 → ConvertBack(true)=false → X=false, 그룹이 켜기 셀을 해제하며 쓰는 값도 false(동일). 외부에서 X=true 설정 시 그룹 해제로 쓰는 값도 true로 수렴 — [ObservableProperty] setter가 동일 값을 걸러낸다. 메인 창에는 InvBool 리소스가 이미 등록되어 있음(SettingsWindow.xaml:22); 서브 창 2개는 Window.Resources에 추가 필요.

**(c) enum 콤보 → 세그먼트:** 멤버당 proxy bool(ThemeIsSystem 패턴: `set { if (value) X = enum멤버; }`) + 기존 On*Changed partial 안에 OnPropertyChanged(proxy) 추가. 프록시 11개:

| enum | 프록시 | fan-out 지점 |
|---|---|---|
| SwitchScanAnnounceMode ×3 | AnnounceModeIsOff/IsSelectionOnly/IsEveryMove | OnSwitchScanAnnounceModeChanged(805) |
| KeyboardA11yNavigationScope ×3 | ScopeIsKeysOnly/IsKeysAndSuggestions/IsAllControls | OnKeyboardA11yNavigationScopeChanged(661) |
| SwitchScanMode ×3 | ScanModeIsLinear/IsRowColumn/IsManual | OnSwitchScanModeChanged(727) |
| SwitchScanSuggestionPriority ×2 | PriorityIsBeforeKeyboard/IsAfterKeyboard | OnSwitchScanSuggestionPriorityChanged(799) |

콤보 제거 후 enum 배열 프로퍼티 4개(VM:140-143) 완전 삭제 — 소비자 0건 검증됨.

### 한글 라벨

- LiveRegion (사용자 확정): 끄기 | 선택만 | 이동마다
- 서브 창 (사용자 확정):
  - 탐색 범위: 키만 | 키+제안 | 모든 컨트롤
  - 스캔 방식: 순차 | 행·열 | 수동
  - 제안 스캔 우선순위: 제안 먼저 | 제안 나중에
- 켜기/끄기: 켜기 | 끄기
- AutomationProperties.Name은 그룹 문맥 포함: "<설정명> 켜기/끄기", "<그룹명>: <멤버>". 켜기/끄기 셀만 Content로 두면 같은 탭의 여러 그룹에서 "켜기" 만 읽혀 모호해진다. (기존 라디오의 "테마 시스템", "키 사운드 스타일: 1" 패턴 확장.)

### 키보드·탭 순서·포커스 앵커

- TabIndex는 탭별 순차 재번호, 상대 순서 보존. 기존 중복(31 ×2 — 419/434, 50 ×2 — 529/542)과 AI 탭 라디오의 TabIndex 부재(597-605)를 같이 정리.
- x:Name 앵커는 각 탭 첫 세그먼트의 첫 셀로 이동: AppearanceFirstFocusable(테마), BehaviorFirstFocusable(자동 실행 세그먼트 — 컨테이너에 Visibility 바인딩 유지, 숨겨진 셀은 IsVisible=false → FocusFirstControlInSelectedTab의 MoveFocus 폴백이 오늘과 동일하게 동작), A11yFirstFocusable(TTS), AdvancedFirstFocusable(TextBlock — 변경 없음). 코드 비하인드 로직(SettingsWindow.xaml.cs:69-95)은 수정 불필요.

### 발견된 기존 결함 (이번에 함께 수정 — 사용자 확정)

- OnThemeModeChanged(428-437)가 ThemeIsHighContrast 변경을 알리지 않는다 → 프로그램 방식으로 테마가 바뀌면 고대비 라디오가 갱신되지 않는다.
- OnSoundPresetChanged(595-603)가 SoundIs* 변경을 알리지 않는다 → 프로그램 방식 SoundPreset 변경(불러오기/복원/마이그레이션) 시 사운드 스타일 라디오가 갱신되지 않는다.
- 전환하려는 컨트롤 자체의 결함이라 fan-out 2줄 추가로 함께 고친다.

### 순서

1. SettingsControls.xaml 세그먼트 스타일
2. 메인 창 XAML (라디오 4그룹 시각, 체크박스 14→세그먼트, LiveRegion 세그먼트)
3. 서브 창 XAML 2개
4. VM 프록시 + fan-out + 배열 프로퍼티 삭제
5. TabIndex/x:Name/AutomationProperties.Name 정리
6. `dotnet test`
7. 샌드박스 번들 수동 검증

### 범위 밖

- 기본 레이아웃 콤보 (ObservableCollection — VM:220-221, 307-311, 414-415, 사용자 데이터).
- NumericAdjuster, 버튼, TextBox, ProgressBar, 헤더 칩 템플릿.
- LayoutEditorWindow, CloseToTrayConfirmWindow, AltKey.Tools 컨트롤 (사용자 확정 범위 = 설정 메인 + 서브 2개).

## 제약

### 동결 규칙 준수

이 변경은 설정 UI만 건드린다 — 자동완성/한글 조합/IME/입력 주입 경로와 무관.

| CORE-LOGIC-PROTECTION.md §2 규칙 | 적용 여부 |
|---|---|
| §2 전 규칙 (조합 상태 머신, 후보 파이프라인, 입력 주입 등) | 해당 없음 — 설정 UI 전용 변경 |

### 기타

- 주석 금지 (AGENTS.md §8) — 커밋 전 `python tools/check_comments.py`.
- 테마 레이어링: 모든 브러시 DynamicResource → 라이트/다크/고대비/머티리얼 자동 추종. 새 브러시 키 도입 없음.
- 설정 키/config 스키마/기본값/저장 경로: 무변경.
- 전역 핫키 추가 없음 (포인팅 디바이스 우선 기본값).

## 수정 파일

| 파일 | 변경 |
|---|---|
| AltKey/Themes/SettingsControls.xaml | 세그먼트 keyed 스타일(셀 + 컨테이너), disabled/focus/hover 트리거 |
| AltKey/Views/SettingsWindow.xaml | 라디오 4그룹 시각 교체, 체크박스 14→세그먼트, LiveRegion 콤보→세그먼트, TabIndex/x:Name/AutomationProperties.Name |
| AltKey/Views/FocusA11ySettingsWindow.xaml | 탐색 범위 콤보→세그먼트, 체크박스→세그먼트, InvBool 리소스 추가 |
| AltKey/Views/SwitchScanSettingsWindow.xaml | 콤보 2→세그먼트, 체크박스 3→세그먼트, InvBool 리소스 추가 |
| AltKey/ViewModels/SettingsViewModel.cs | enum 프록시 11개 + fan-out, enum 배열 프로퍼티 4개 삭제, 기존 결함 fan-out 2건 |
| AltKey/Controls/SegmentFocusRing.cs | 신규 — 포커스 링을 키보드 포커스에서만 표시 (attached behavior) |
| AltKey/Converters/SegmentSizeConverter.cs | 신규 — 셀 크기 FontSize 비례 컨버터 |
| docs/feature-settings-segment/mockup.html | 설계 ground truth (이번 커밋에 추가) |

SettingsWindow.xaml.cs: 수정 없음 (핸들러·앵커 로직 유지).

## 테스트 계획

- 기존 테스트는 VM·config 레벨만 참조(UI 컨트롤 0건 — 검증 완료) → 파일 수정 불필요, 전체 초록 기대.
- `dotnet test AltKey.Tests/AltKey.Tests.csproj` 실행.
- 신규 테스트(권장): enum 프록시 fan-out 검증 — 프록시 set → enum 프로퍼티·config 변경, enum 프로퍼티 set → 프록시 get 반사. WindowOpacityProfileTests의 VM 레벨 패턴을 따르고, 파일 위치는 구현 시 AltKey.Tests 디렉터리 구조(기능별 폴더 규칙) 확인 후 결정.

## 수동 검증 체크리스트 (샌드박스 번들 — AGENTS.md §4 레시피)

`dist/AltKey-sandbox` 생성(publish 레시피 + layouts 복사 + config.json) 후 Windows Sandbox에서 실행:

1. 외형 탭: 테마/재질 세그먼트가 라이트/다크/고대비에서 정상 렌더, 선택 상태 즉시 반영, 테마 전환 실시간 적용. 고대비에서 재질 그룹 비활성 시각 + 안내 문구.
2. 켜기/끄기 세그먼트: 상시 위/투명도/사운드 등 토글 동작, 게이팅 보존(사운드 끄면 스타일·볼륨 숨김, TTS 끄면 hover·속도 비활성, 유휴 CanUseIdleOpacity).
3. 보조기능 탭: LiveRegion 세그먼트 한글 라벨(끄기 | 선택만 | 이동마다), 기본값 = 선택만.
4. AI 탭: 백엔드 세그먼트 + 로컬/외부 API 섹션 Visibility 토글 보존.
5. 서브 창: 탐색 범위/스캔 방식/우선순위 세그먼트 + 한글 라벨, SwitchScanEnabled를 끄면 비활성.
6. 키보드: 탭별 Tab 순서, 탭 전환 시 첫 제어점(첫 세그먼트 셀) 포커스, 포커스 시각.
7. 스크린 리더 확인: 셀 공지가 automation name 문맥 포함("자동 실행 켜기" 등) + "라디오 버튼, 선택됨".
8. 터치: 셀 탭 타겟 32px 이상.
9. 설정 보존: 변경 → 창 닫기 → 재오픈 시 값 유지.
10. 자동 실행 세그먼트: 비패키징 빌드에서는 노출, 스토어 버전 경로(IsPackagedStartup 반전 Visibility)는 바인딩 코드 무변경이라 동일 동작 — 패키징 빌드가 있으면 별도 확인.

## 가정·오픈 질문

1. 켜기/끄기 세그먼트 = 그룹당 탭 정지 2개. 오늘 라디오 그룹도 셀 수만큼 탭 정지(테마 4개)라 같은 모델 — 1스톱 + 화살표 이동은 WPF 비표준 + 추가 작업. 기본안: 2스톱 유지.
2. AltKey.Tools 범위 밖 (사용자 정의 범위 = 설정 메인 + 서브 2개).
3. 행 높이 증가(체크박스 행 ~30px → 세그먼트 행 ~44px) — 창은 ScrollViewer 기반이라 수용 가능. 밀도 변화는 사용자 시각 판단 항목.

## 설계 결정 기록

- 2026-12-12 사용자: "고르기"류 모든 설정(라디오/체크박스/enum 콤보)을 세그먼트 컨트롤로 전환. 이유: 보는 것도 선택하기 더 편함.
- 2026-12-12 사용자: iOS식 토글 스위치 제안 거부. 이유: 일관성 — 전부 세그먼트 언어로 통일.
- 2026-12-12 사용자: 범위에 서브 창(포커스 가시화, 스위치 스캔) 포함.
- 2026-12-12 사용자: LiveRegion 공지 모드 = 세그먼트 + 한글 라벨(끄기 | 선택만 | 이동마다).
- Judy 정정: LiveRegion을 최초 "동적 목록"으로 오분류 — 실제로는 고정 enum(SwitchScanAnnounceMode ×3). 동적 콤보는 기본 레이아웃(ObservableCollection)뿐 → 콤보 유지.
- Judy: 선택 셀 브러시 = AccentBrush + SettingsFg(DataGridCell 선택 선례). ComboBoxItem의 Black 전경 하드코딩은 다크 테마에서 테마 안전하지 않아 미따름.
- 2026-12-12 사용자: 서브 창 라벨 문구 Judy 제안 원문 확정 — 키만 | 키+제안 | 모든 컨트롤 / 순차 | 행·열 | 수동 / 제안 먼저 | 제안 나중에.
- 2026-12-12 사용자: 기존 결함 fan-out 수정(ThemeIsHighContrast, SoundIs*) 포함 확정. (Judy 제안 → 승인)
- 2026-12-12 Judy 구현 완료: 스타일 2종 + 메인 창 라디오 4그룹·체크박스 14개·LiveRegion 콤보·AI 라디오 세그먼트 전환, 서브 창 콤보 3·체크박스 4 전환, VM 프록시 11개 + fan-out 4조 + 결함 2건 + 배열 프로퍼티 4 삭제. TabIndex 중복(31×2, 50×2) 정리 + AI 탭 TabIndex 부여. 테스트 473/473 통과(신규 SettingsSegmentProxyTests 8개), 주석 검사 통과.
- 2026-12-12 사용자 샌드박스 1차 확인 피드백 → 수정 3건:
  - 검은 테두리 = 키보드 포커스 링(FocusRing, SettingsFg색). WPF가 마우스 클릭도 키보드 포커스로 처리해서 클릭한 셀에 링이 상시 잔존 → 마우스 입력 시에는 링 미표시, 키보드 포커스일 때만 표시(SegmentFocusRing attached behavior: 창 단위 마우스/키보드 입력 추적 + 셀 단위 ShowRing 트리거).
  - 1줄 행 전환(라벨 좌 · 세그먼트 우, DockPanel — "항상 표시" 행 패턴): 테마, 재질, 사운드 스타일, LiveRegion 공지 모드, 탐색 범위, 스캔 방식, 제안 스캔 우선순위. 재질 행은 IsEnabled을 DockPanel로 올려 라벨까지 함께 비활성 시각화.
  - 셀 크기 FontSize 비례화(SegmentSizeConverter: MinHeight=×2.5, Padding=×0.95/0.4, 컨테이너 Padding=×0.25) + 기본 축소(높이 34→30, 패딩 (14,6)→(11.4,4.8) @ base 12px). 폰트 배율(80~220%)에 따라 비례 확대/축소.