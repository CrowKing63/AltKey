# AltKey AGENTS Guide

이 문서는 `C:\Users\UITAEK\AltKey`에서 작업하는 에이전트용 실행 지침이다. 모든 수정은 아래 규칙을 따른다.

## 1. 최우선 원칙
- 모든 기능 구현·수정에서 가장 먼저 묻는다: **"이 변경이 접근성 향상에 도움이 되는가?"**
- 접근성 개선 효과가 불명확하면, 동작 추가보다 사용성·가독성·조작 가능성 개선을 우선 검토한다.

## 2. 자동완성·한글 입력 보호
- 자동완성/한글 조합 관련 코드를 수정하기 전에 `docs/auto-complet/CORE-LOGIC-PROTECTION.md`의 **§2 "절대 건드리지 말 것"** 목록만 먼저 확인한다. 이 문서가 해당 영역의 권위 있는 지침이다.
- 한글 음절의 유니코드 코드포인트를 **수동 계산하지 않는다.** 항상 `tools/hangul/hangul_calc.py`를 실행하여 ground truth를 확보한다 (스킬: `hangul-composition-calc`).

## 3. 제품 범위
- 이 프로젝트는 **한국어 사용자 전용** 가상 키보드다.

## 4. 빌드·테스트 규칙
- 단위 테스트: `AltKey.Tests\AltKey.Tests.csproj` (`dotnet test`)
- 수동 검증(커밋 전): 호스트에서 디버그 exe를 실행하는 대신 **Windows Sandbox**에서 Release publish로 검증한다. 샌드박스는 깨끗한 환경이라 최초 설치 동작(기본값, 설정 마이그레이션)도 그대로 확인된다.
- **수동 검증을 필요로 하는 코드 수정은 완료 시점까지 아래 1~3번 레시피로 샌드박스용 번들(`dist/AltKey-sandbox`)을 만들어 전달하는 것까지 포함한다.**
- **번들은 폴더 단위로 전달하고 zip으로 압축하지 않는다** — 샌드박스는 `dist/AltKey-sandbox` 폴더를 그대로 드래그해 사용한다.
  1. `release.yml`과 동일한 레시피로 publish (샌드박스에 .NET 런타임이 없어 self-contained 필수):
     - 메인: `dotnet publish AltKey/AltKey.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:SandboxTestBuild=true -o dist/AltKey-sandbox`
     - Tools: 같은 인자에 `-o dist/AltKey-sandbox/Tools` (§6.5의 exe 탐색 순서와 일치).
     - **`-p:SandboxTestBuild=true`(샌드박스 전용)**: `SANDBOX_TEST` 상수를 정의해 관리자 권한 체크를 건너뛴다 — 샌드박스는 모든 프로세스가 관리자라 이 플래그 없으면 자동완성(Unicode 모드)이 강제 OFF된다. 실제 관리자 모드 동작(VirtualKey 강제)을 검증할 때만 빼고 빌드한다.
  2. exe 옆에 포터블용 `config.json` 생성 (`scripts/package-portable.ps1`과 동일) — `layouts`는 publish가 이미 복사하므로(`AltKey.csproj`의 Content 항목) 별도 복사 불요, 복사하면 `layouts/layouts` 중첩이 생긴다. 데이터가 샌드박스 내 exe 폴더에 모이니 테스트 후 폴더를 드래그해 밖으로 빼내 검사할 수 있다.
  3. 실행: PowerShell에서 `windowsandbox.exe dist\AltKey-sandbox` 또는 폴더를 샌드박스 창에 드래그&드롭.
- 사용자 변수 조정 기능은 **슬라이더 대신 `NumericAdjuster` 기반**으로 구현한다.

## 5. 테스트 작성 규칙
- 테스트는 **기능별로 폴더/파일 분리**한다(예: `InputLanguage/`, `Services/`). 한 파일은 **400줄 이하**.
- 새 테스트는 **기능별로 맞는 파일에만** 추가한다.
- 공통 slots·contexts·팩토리는 `KoreanInputModuleTestBase.cs`에, 재사용 도우미(`FakeInputService`, `KoreanDictionaryTestable`, `EnglishDictionaryTestable`, `TestSlotFactory`)는 `TestHelpers.cs`의 `public` 타입으로 제공된다.

## 6. 커밋 메시지 규칙
- 커밋 메시지는 **한국어**로 쉽게 작성한다.
- 형식: `type(scope): 설명` (예: `feat(ac-bigram): ...`, `fix(autocomplete): ...`).
- 본문은 선택 사항이며, 제목 한 줄로 핵심이 드러나게 쓴다.

## 7. 작업 판단용 빠른 체크리스트
작업 전·중 아래를 빠르게 점검한다.

1. 접근성 향상에 실제로 도움이 되는가?
2. 자동완성/한글 조합/IME 핵심 보호 영역을 건드리는가? (건드리면 §2 문서 확인)
3. 주석은 작성하지 않는다 — 코드로 의도를 드러낸다. (§8)
4. `AltKey.Tools` 분리 아키텍처를 거스르지 않는가?
5. 테스트 위치·파일 길이 규칙을 지켰는가?
6. 필요한 빌드/테스트/도구 실행 검증을 했는가? (수동 검증이 필요하면 §4 샌드박스 번들까지 만든 것인가?)

## 8. 주석 작성 금지
- 모든 코드 파일(.cs, .xaml, .csproj, .ps1, .py, .yml)에서는 주석을 작성하지 않는다. (`//`, `/* */`, `///`, `#`, `<!-- -->`, `<# #>` 전부 금지)
- 의도가 필요하면 문서·설계 문서(docs/, Wiki)나 코드 자체(명확한 이름·단순한 구조)로 드러낸다. 주석은 금지된 것이며, 필요가 생기면 문서로 옮긴다.
- 커밋 전 `python tools/check_comments.py`를 실행해 주석이 없는지 확인한다. Git pre-commit 훅도 같은 검사를 자동 실행한다.
- 예외는 지정하지 않는다. 도구의 사용법 문서가 필요하면 .md로 작성한다.
