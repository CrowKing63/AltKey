# AI 텍스트 처리 프리셋

> **프로젝트**: AltKey — AI 도구 탭 프리셋 (방식 A: 설정에서 프리셋 선택)
> **상태**: 구현 완료 (수동 검증 대기)
> **관련 문서**: `docs/archive/feature-ai/FUTURE-layout-editor-action.md` (레이아웃 키 AI 액션 할당 — 이번 범위 밖, 그대로 유효)

## 배경 (현재 동작)

| 항목 | 현재 동작 | 코드 위치 |
|---|---|---|
| AI 버튼(✨) 실행 | 선택 텍스트 캡처 → 단일 고정 프롬프트 → 결과를 선택 영역 대체 | `MainViewModel.cs:593` `ExecuteAiCoreAsync` |
| 프롬프트 출처 | `AiDefaultPrompt` 단일 문자열 (기본값: 한→영 번역 지시) | `AppConfig.cs:91` |
| 프롬프트 편집 | 설정 → AI 도구 탭 TextBox + AltKey.Tools 독립 편집기 | `SettingsWindow.xaml:687`, `AiPromptEditorWindow.xaml.cs:45,52` |
| 프롬프트 동기화 | Tools 편집기 저장 → `ToolsReloadSignalService` 알림 → 설정 VM 갱신 | `ToolsReloadSignalService.cs:88`, `SettingsViewModel.cs:327-338` |
| 레이아웃 키 AI 액션 | `AiAction(prompt)` 모델 존재, 명시 프롬프트 우선 경로 | `MainViewModel.cs:676-682` |
| 가드레일 | 모든 프롬프트에 `OutputOnlyGuardrail` 자동 추가 | `AiService.cs:16-18,138-141` |

문제: AI 버튼이 항상 번역 프롬프트 하나로만 동작한다. 교정·늘려 쓰기·말투 조절 같은 고정 작업도 사용자가 프롬프트를 직접 편집해야 한다.

## 목표

- 자주 쓰이는 고정 작업을 설정(AI 도구 탭)에서 고르는 프리셋으로 제공한다.
- v1 프리셋: 영번역, 다듬기, 늘리기, 톤 3종(캐주얼·전문적·공식적) + 커스텀 프롬프트(프리셋 사용 토글 분기).
- AI 버튼(✨)은 단일 버튼 그대로 유지하고, 선택된 프리셋의 프롬프트로 실행한다.
- 기존 사용자 동작을 보존한다: 기본 프리셋은 영번역이고, 프롬프트를 커스텀으로 바꿔 둔 사용자는 "프리셋 사용" 꺼짐 분기로 이어간다. 단, 번역 문구 자체는 새 문구로 개선된다 (의도된 변경 — 설계 결정 기록 참조).

비목표 (v1):
- AI 버튼 길게 누르기식 버튼 패널(방식 B) — v1 후 프리셋 전환 빈도가 높으면 승격 후보.
- 영어→한국어 번역 방향.
- 레이아웃 키에 프리셋 할당(`AiAction`) — 위 관련 문서의 미래 계획으로 둔다.

## 설계

### 1. 설정 모델 — `AppConfig.AiPresetId` + `AiPresetUseEnabled`

```csharp
public string AiPresetId { get; set; } = "translate";
public bool AiPresetUseEnabled { get; set; } = true;
```

- 문자열 ID: 내장 6종 `translate` / `proofread` / `expand` / `tone_casual` / `tone_professional` / `tone_formal`.
- "직접 입력"은 ID가 아니라 `AiPresetUseEnabled=false` 분기다 — "프리셋 사용" 켜기/끄기 토글이 내장 프리셋과 커스텀 프롬프트를 나눈다 (사용자 피드백: 세그먼트 7셀 → 6셀 3+3 대칭 + 토글).
- `AiBackend`(문자열) 선례를 따른다. JSON에 키가 없는 구 설정은 역직렬화 시 속성 초기값을 받는다.

### 2. `AiPresetCatalog` (신규 — `AltKey/Models/AiPresetCatalog.cs`)

| ID | 라벨 | 프롬프트 (초안) |
|---|---|---|
| `translate` | 영번역 | "다음 한국어 텍스트를 문맥에 맞게 자연스러운 영어로 번역해 줘. 의미와 어조는 유지하고, 직역보다 자연스럽게 읽히는 표현을 써." (재작성) |
| `proofread` | 다듬기 | "다음 텍스트의 맞춤법, 문법, 띄어쓰기를 바로잡아 줘. 의미는 유지하고 틀린 부분만 고쳐." |
| `expand` | 늘리기 | "다음 짧은 메모를 완전한 문장과 자연스러운 단락으로 늘려 써 줘. 핵심 의미는 유지해." |
| `tone_casual` | 캐주얼 | "다음 텍스트의 말투를 친근하고 캐주얼하게 바꿔 줘. 의미는 유지해." |
| `tone_professional` | 전문적 | "다음 텍스트를 전문적이고 깔끔한 비즈니스 말투로 다듬어 줘. 의미는 유지해." |
| `tone_formal` | 공식적 | "다음 텍스트를 공식하고 격식 있는 문체로 바꿔 줘. 의미는 유지해." |

- `AiPresetCatalog`는 ID·라벨·프롬프트 상수와 `ResolvePrompt(AppConfig config, string explicitPrompt)` 순수 함수를 정의한다. `CustomId`는 마이그레이션 정규화용으로만 보존 (라벨 상수는 토글 도입으로 불요).
- `ResolvePrompt` 우선순위: 명시 프롬프트(비어 있지 않음) → `AiPresetUseEnabled=false`면 `AiDefaultPrompt` → 내장 ID 조회 → 그 외(미지/빈 ID) `AiDefaultPrompt`.
- 가드레일은 카탈로그에 포함하지 않는다 — `AiService.BuildSystemPromptWithGuardrail`이 종래대로 추가.
- 번역 문구는 재작성본이다. 구 기본값("너는 전문 번역가야. 문맥을 파악해서 영어 정서에 맞게 자연스럽게 의역해 줘.")은 마이그레이션 비교용 레거시 상수(`LegacyTranslatePrompt`)로만 카탈로그에 보존한다.
- `AppConfig.AiDefaultPrompt` 초기값도 새 번역 문구로 교체 — 커스텀 프롬프트 상자의 기본 내용. 기존 설정의 저장본은 역직렬리로 그대로 들어오므로 영향 없다.
- 라벨의 정본은 카탈로그, XAML의 `Content`는 이 라벨과 일치시켜야 한다 (일치 검증은 수동 체크리스트).

### 3. `AiService` 프롬프트 해석

- 현재 `AiDefaultPrompt`를 직접 읽는 두 지점 — 로컬 경로(`AiService.cs:33`)와 API 경로(`AiService.cs:46-51`) — 를 `AiPresetCatalog.ResolvePrompt` 호출로 교체.
- 빈 프롬프트 오류 문구(`:35,:51`)를 프리셋 맥락에 맞게 개정: "커스텀 프롬프트가 비어 있습니다. 설정 → AI 도구 탭에서 프롬프트를 입력하거나 프리셋 사용을 켜세요." (프리셋 사용 끄기 + 입력 비어 있는 상황에서 발생)
- `TestConnectionAsync`(`:121-125`)는 명시 프롬프트를 넘기므로 프리셋 해석의 영향을 받지 않는다.

### 4. 마이그레이션 (`ConfigService.Load`)

`MigrateAiBackend`(`ConfigService.cs:84-102`)의 "JSON 키 존재 여부 검사" 패턴을 따르고, 저장 트리거는 `SoundPresetMigratedV2` 패턴(`:33-38,56-59`)을 따른다:

- JSON에 `ai_preset_use_enabled` 키 있음 → no-op (신형 설정).
- `ai_preset_id` 키만 있음 (토글 도입 전 중간 빌드 설정) → 값이 `custom`이면 정규화: `AiPresetId="translate"` + `AiPresetUseEnabled=false` + 저장. 내장 ID면 no-op.
- 두 키 모두 없음 (구 설정) + `AiDefaultPrompt`가 비어 있거나 레거시 번역 문구(`LegacyTranslatePrompt`)·새 번역 문구(`TranslatePrompt`)와 동일 → 기본 상태(켜기/translate) 유지 (저장 불필요 — 멱등). 프롬프트 키가 아예 없는 설정은 역직렬화 초기값(새 번역 문구)을 받으므로 새 문구 비교도 필요하다 — 없으면 `{}` 최소 설정이 오탐으로 꺼짐에 묶인다. 이 경우 실행 문구는 새 번역 문구로 동작한다: 기존 기본값 사용자는 업그레이드 후 새 문구를 받는다 (의도된 개선).
- 두 키 모두 없음 + `AiDefaultPrompt`가 다름 (사용자 커스텀) → `AiPresetUseEnabled=false` + changed 표시 → 저장 (기존 커스텀 동작 보존 — 구 버전은 프롬프트 하나만 쓰므로 "항상 커스텀" = 토글 끄기와 등가).

별도 마이그레이션 플래그는 두지 않는다 — 키 존재 자체가 마커다 (첫 저장 후 키 생김). 단 `EnsureHeaderButtonDefaults` 등 다른 기본값 보정이 저장을 유발할 수 있으므로 검증은 파일 내용이 아니라 `Current` 값으로 한다.

### 5. 설정 UI (`SettingsWindow.xaml` AI 도구 탭)

AI 도구 탭 하단 공통 설정 블록(`:684-695`) 상단에 프리셋 그룹을 넣는다 — 기존 "공통 설정" 섹션 제목 행은 제거 (사용자 피드백).

- "프리셋 사용" 토글 행: 라벨 + `SegmentGroupStyle` Border 켜기/끄기 2셀 (`SoundEnabled` 선례 `:545-546` — bool 직접 바인딩 + `InvBool`). TabIndex 68~69.
- "프리셋" 행: 라벨 + `SegmentGroupStyle` Border → 세로 `StackPanel`에 `WrapPanel` 2줄, 내장 6셀 3+3 (1줄 동작: 영번역·다듬기·늘리기, 2줄 톤: 캐주얼·전문적·공식적). 단일 줄은 폭이 넓어 라벨을 민다(샌드박스 실측) → 2줄; 7셀(직접 입력 포함)의 3+4 불균형은 토글 분기로 해결해 3+3 대칭 확보 (사용자 피드백).
- 프리셋 행 Border `IsEnabled="{Binding AiPresetUseEnabled}"` — 끄기 시 세그먼트 흐림.
- 순서: 영번역, 다듬기, 늘리기 / 캐주얼, 전문적, 공식적. `GroupName="AiPreset"`, 프록시 bool 바인딩(아래 6번). TabIndex 70~75 (탭 간 중복은 기존 패턴).
- 각 셀 `AutomationProperties.Name`: "AI 프리셋: 영번역" 등.
- 기존 프롬프트 TextBox(`:687`) + "프롬프트 편집기 열기" 버튼(`:688-694`)은 항상 노출 — `IsEnabled="{Binding AiPresetUseEnabled, Converter={StaticResource InvBool}}"` (끄기일 때만 편집 가능, 켜기일 때 흐리되 읽힘).
- 기존 라벨 "기본 프롬프트 (AI 동작 지시)"(`:686`) → "커스텀 프롬프트 (AI 동작 지시)".

### 6. `SettingsViewModel`

- `[ObservableProperty] private string aiPresetId = "translate";` + `[ObservableProperty] private bool aiPresetUseEnabled = true;`
- 프록시 bool 6개 — `SoundIsOne`... 패턴(`:72-78`) 그대로: `AiPresetIsTranslate` ~ `AiPresetIsToneFormal`. 토글은 `SoundEnabled` 선례대로 bool 직접 바인딩이라 프록시 불요.
- `OnAiPresetIdChanged`: `_isLoading` 가드 → `_configService.Update(c => c.AiPresetId = value)` → 프록시 6개 fan-out OnPropertyChanged (`OnSoundPresetChanged` `:631-646` 선례 — fan-out 누락 시 프록시 선택이 낡아 보인다).
- `OnAiPresetUseEnabledChanged`: `_isLoading` 가드 → `_configService.Update(c => c.AiPresetUseEnabled = value)`.
- `LoadFromConfig`(`:431 부근`): `AiPresetId`, `AiPresetUseEnabled` 추가.
- `OnConfigChanged` 필터(`:329-332`): `nameof(AppConfig.AiPresetId)`, `nameof(AppConfig.AiPresetUseEnabled)` 추가.
- `OnAiDefaultPromptChanged`(`:911`)는 그대로 유지 — 커스텀 프롬프트 저장 경로.

### 7. `MainViewModel` 공지 문구

- `:645` "선택된 텍스트를 읽을 수 없습니다. 다시 선택한 뒤 AI 버튼(번역)을 누르세요." → "선택된 텍스트를 읽을 수 없습니다. 텍스트를 선택한 뒤 AI 버튼을 다시 누르세요."
- 이유: "(번역)"은 활성 프리셋이 번역이 아닌 경우 거짓이 된다.

### 8. AltKey.Tools 프롬프트 편집기 문구

- `AiPromptEditorWindow.xaml:37,40,58`의 "기본 AI 프롬프트" 표현 → "커스텀 프롬프트"로 (이 필드는 '프리셋 사용'이 꺼져 있을 때 실행에 쓰이는 커스텀 프롬프트의 저장소다).
- 바인딩·저장은 불변 (`:45,52`가 종래대로 `AiDefaultPrompt` 읽기/쓰기).
- 동기화 흐름(Tools 저장 → `ToolsReloadSignalService` → 메인 앱)은 그대로 동작: 프리셋 사용 켜기 중에는 편집해도 실행에 영향 없고, 끄기면 반영된다.

### 실행 상태 흐름 (AI 버튼)

1. ✨ 누름 → `ExecuteAiCoreAsync("")` (명시 프롬프트 빈 문자열)
2. 선택 텍스트 캡처 — 기존 로직 무변경 (`MainViewModel.cs:604-642`)
3. `AiService.ProcessTextAsync(text, "")` → `ResolvePrompt`: 명시 프롬프트 → (끄기면 `AiDefaultPrompt`) → `AiPresetId` 내장 프롬프트 또는 폴백
4. 가드레일 추가 → 로컬/API 호출 → 결과로 대체 — 무변경
- 레이아웃 키 `AiAction(prompt)` 경로: 명시 프롬프트가 우선이라 프리셋 해석을 우회 — 무변경.

## 제약

- 자동완성·한글 조합·제안 바 무변경 → `CORE-LOGIC-PROTECTION.md` §2 freeze 규칙 해당 없음 (컴플라이언스 표 불요).
- 구현 코드는 주석 금지(AGENTS.md §8) — 커밋 전 `python tools/check_comments.py`.
- 작업 트리에 사용자의 미커밋 수정이 `SettingsViewModel.cs`·`SettingsWindow.xaml`에 있다 (로컬 AI 다운로드 버튼 토글 영역). 이번 플랜의 수정 영역(공통 설정 섹션, AI 프록시)과 겹치는 파일이므로 구현 시 해당 수정 위에 merge하고, 커밋은 이번 작업 파일만 명시적 `git add`로 staged 한다.

## 수정 파일

| 파일 | 변경 |
|---|---|
| `AltKey/Models/AppConfig.cs` | `AiPresetId`, `AiPresetUseEnabled` 속성 추가 |
| `AltKey/Models/AiPresetCatalog.cs` (신규) | ID·라벨·프롬프트 카탈로그 + `ResolvePrompt` |
| `AltKey/Services/ConfigService.cs` | `ai_preset_use_enabled`·`ai_preset_id` 키 부재 마이그레이션 |
| `AltKey/Services/AiService.cs` | 프롬프트 해석 2지점 → 카탈로그, 오류 문구 |
| `AltKey/ViewModels/SettingsViewModel.cs` | `AiPresetId`·`AiPresetUseEnabled` + 프록시 6 + fan-out + LoadFromConfig + 필터 |
| `AltKey/Views/SettingsWindow.xaml` | 프리셋 사용 토글 + 프리셋 세그먼트 2줄(3+3) + 프롬프트 상자 비활성화 분기 + 라벨 |
| `AltKey/ViewModels/MainViewModel.cs` | `:645` 공지 문구 |
| `AltKey.Tools/AiPromptEditorWindow.xaml` | 문구 ("커스텀 프롬프트") |
| `AltKey.Tests/Services/AiPresetCatalogTests.cs` (신규) | `ResolvePrompt` 단위 테스트 |
| `AltKey.Tests/Services/AiPresetMigrationTests.cs` (신규) | 마이그레이션 테스트 |
| `AltKey.Tests/Settings/AiPresetSegmentProxyTests.cs` (신규) | 프록시 테스트 |

## 테스트 계획

신규 파일 (기능별 폴더 분리, 각 400줄 이하):

1. `AltKey.Tests/Services/AiPresetCatalogTests.cs` — `ResolvePrompt` 순수 함수: 내장 ID → 카탈로그 프롬프트, `custom` → `AiDefaultPrompt`, 명시 프롬프트 우선, 미지/빈 ID → `AiDefaultPrompt` 폴백. 네트워크 불요.
2. `AltKey.Tests/Services/AiPresetMigrationTests.cs` — `AiBackendMigrationTests` 하네스(`PathResolver.OverrideDataDir` + 임시 디렉터리 + `ConfigService`) 그대로: 구 설정 + 레거시 기본 번역 문구 → translate, 구 설정 + 커스텀 프롬프트 → custom(저장 반영), `ai_preset_id` 명시된 설정 → 그대로 보존, 빈 프롬프트/`{}` 최소 설정 → translate.
3. `AltKey.Tests/Settings/AiPresetSegmentProxyTests.cs` — `SettingsSegmentProxyTests` 하네스(`CreateSettingsViewModel` 헬퍼는 로컬 사본): 프록시 set → `AiPresetId` + config 기록, `AiPresetId` set → 프록시 7개 반영, `IsAiPresetCustom` 전환 확인.

기존 테스트 조사 결과: `AiDefaultPrompt`/`ai_default_prompt`를 참조하는 테스트는 없다 (grep 확인) → 기존 테스트 수정 불요. `MainViewModel.cs:645` 공지 문구가 테스트에서 참조 여부는 구현 시 grep로 재확인한다.

## 수동 검증 체크리스트

(AGENTS.md §4 레시피로 `dist/AltKey-sandbox` 번들 생성 후 검증 — 샌드박스에 .NET 런타임 없으므로 self-contained publish)

1. 설정 → AI 도구 탭: "프리셋 사용" 토글 + 프리셋 6셀(3+3)이 창 폭 620px에서 라벨과 겹치지 않고 모두 읽히며 터치 목표(≥32px) 유지.
2. 각 프리셋 선택 → `config.json`의 `ai_preset_id` 값 갱신 확인.
3. "프리셋 사용" 끄기 → 프리셋 세그먼트 흐림 + 프롬프트 상자·편집기 버튼 활성화 / 켜기 → 세그먼트 활성 + 상자 흐림.
4. 늘리기 선택 → 메모장에 짧은 메모 선택 → AI 버튼 → 늘리기 결과 붙여넣기.
5. 영번역 선택 → 같은 절차 → 영어 번역 결과 (기존 동작 보존).
6. 마이그레이션: (a) 커스텀 프롬프트 구 설정(`ai_preset_id`·`ai_preset_use_enabled` 키 없음) 복사 → 앱 시작 → `ai_preset_use_enabled=false` + 프롬프트 보존, (b) 레거시 기본 번역 문구 구 설정 → 켜기/translate 기본 + 새 번역 문어로 동작.
7. AltKey.Tools 프롬프트 편집기: 저장 → 메인 앱 설정에 반영 (프리셋 사용 끄기일 때 실행에 반영).
8. 공지: 선택 없이 AI 버튼 → "선택된 텍스트를 읽을 수 없습니다..." 공지 ("(번역)" 없음).
9. 샌드박스 최초 설치: 기본 `config.json`에 `ai_preset_id=translate`, `ai_preset_use_enabled=true`로 생성.

## 가정·오픈 질문

가정:
- v1 번역 방향은 한→영 단일 (영→한은 v2 후보).
- 방식 A(설정 선택)로 v1 구현, 방식 B(AI 버튼 길게 누르기 패널)는 전환 빈도 검증 후 승격 후보.
- `AiDefaultPrompt`를 직접 입력 저장소로 재사용 (Tools 편집기·동기화 흐름 보존).

오픈 질문:
- 내장 프롬프트 문구(표 초안) 최종 다듬기 — 구현 시 가능.
- ⚠️ 작업 트리에 `SettingsViewModel.cs`/`SettingsWindow.xaml` 사용자 미커밋 수정 존재 — 구현 시 덮어쓰지 말고 위에 merge.

## 설계 결정 기록

- 요약 프리셋 → 늘려 쓰기로 대체: AltKey 용도는 타이핑 부담 감소이고 요약은 읽기 보조라 제품에 맞지 않음 (사용자).
- 톤 세 번째 = 공식적: 친근한 톤은 캐주얼이 이미 맡고 중립 톤은 "원본 유지"에 가까움 (사용자 승인).
- 번역 방향: v1은 한→영만 (사용자).
- 방식 A 선택: 설정 단일 버튼으로 시작, 방식 B는 승격 후보 (사용자).
- "커스텀" → UI 라벨 "직접 입력": 평이한 한글 이름 규칙 (사용자 확정).
- 내장 프롬프트 미리보기: v1 미노출 (사용자, 제안 승인).
- 번역 문구: 기존 기본값 그대로 유지안은 기각 → 새 문구 재작성 (사용자: "더 적절하게 새로 써"). 구 문구는 마이그레이션 비교용 레거시 상수로만 보존 — 이전의 "기존 동작 동일성(문구 보존)" 설계 안은 이 결정으로 대체된다.
- 번역 프롬프트의 역할 문("너는 전문 번역가야") 제거: single-shot 호출에 페르소나 유도 이점이 없고, 지시 파인 로컬 모델(Gemma E2B-it)은 직접 지시로 충분하며, 나머지 5개 프리셋과 "다음 텍스트를 … 해 줘 + 제약" 구조로 통일 (사용자 확정).
- 커스텀 저장소 = `AiDefaultPrompt` 재사용: Tools 편집기·설정 재로딩 동기화 무변경 (설계).
- 프롬프트 상자 노출/숨김(Visibility) → 항상 노출 + 프리셋 사용 꺼짐 시 비활성화(`IsEnabled`): 커스텀 프롬프트를 항상 읽을 수 있게 (사용자 피드백).
- 프리셋 세그먼트 단일 줄 → 2줄: 세그먼트가 길어 라벨이 밀리는 문제 해결 (사용자 피드백). 직접 입력을 세그먼트 밖 "프리셋 사용" 토글로 빼내 6셀 3+3 대칭을 확보하고 "직접 입력은 프리셋이 아니다"라는 의미를 명확화 (사용자 피드백).
- 프리셋 라벨 3글자 통일 + "공통 설정" 행 제거 (사용자): 영번역·다듬기·늘리기 — 셀 폭 균일 + 1줄 동작/2줄 톤 구분. 번역 라벨은 뜻풀이 후보도 검토했으나 사용자가 영번역 결정 (번역 의미 보존 + 한→영 방향 노출). ID는 하위 호환을 위해 영문 유지 (translate/proofread/expand).