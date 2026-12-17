# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- 물리 키보드로 입력하기 어려운 사람(운동 접근성)이 마우스·터치·외부 스위치만으로 입력한다.
- 그들을 위해 키보드를 설정하고 함께 쓰는 보호자·지원자.
- 안정적인 한글 입력과 적은 입력 부담(자동완성, 한/영 상태 관리)을 원하는 한국어 Windows 사용자.

홈페이지 방문자는 AltKey를 처음 듣고 "내게 맞는인가, 어떻게 gotten인가"를 판단해야 하는 첫 방문자다.

## Product Purpose

AltKey는 Windows에서 한국어 사용자 전용으로 가는 커스터마이징 화상 키보드다. 마우스·터치·스위치만으로 한글 입력과 자주 쓰는 작업을 처리하게 한다. 홈페이지의 성공 = 방문자가 수 초 안에 "나에게 맞는 키보드"임을 이해하고 설치/다운로드 action에 이른다.

## Positioning

일반 화상 키보드와 달리 앱 내부에 한글 조합 엔진(KoreanInputModule)을 직접 포함해 한글을 직접 조합·전송하므로, Windows 한/영 상태가 흔들리기 쉬운 환경에서도 입력이 더 안정적이다. 입력 도구(AltKey.Tools)는 메인 앱과 분리해 안정성을 확보하고, CPU에서 도는 로컬 AI(Gemma 4 E2B)를 내장한다.

## Operating Context

- 배포: Microsoft Store와 GitHub Releases(설치형/포터블). 공식 사이트는 GitHub Pages가 docs/ 폴더를 서빙하는 정적 페이지다.
- 매뉴얼: GitHub Wiki 한국어 페이지. 사용자 피드백은 사이트 피드백 페이지로 모른다.
- 에세이(about-story.html)는 외부 게재 원문 재게재로, 페이지 하단에 저작권 표기를 붙인다.

## Capabilities and Constraints

- 입력: 한글 조합, 한/영 전환, 빈도·빅그램 자동완성, 체류 클릭, 스위치 스캔, TTS, Sticky Keys, 키 반복, 클립보드 히스토리, 빠른 메모, 로컬/외부 AI 텍스트 처리, 앱별 레이아웃.
- 편집: AltKey.Tools(레이아웃·사용자 단어·상단바 단축키·AI 프롬프트·프로필 매핑 편집기).
- 사이트 제약: 정적 HTML/CSS/JS(빌드 단계 없음), 4테마 모델(system/light/dark/high-contrast), 한국어 전용 콘텐츠.
- 홈페이지의 주 action은 설치/다운로드(Microsoft Store, GitHub Releases).

## Brand Commitments

- 이름 AltKey. 로고는 docs/assets/altkey-logo.png — 브랜드 위치에 ☯ 이모지 사용 금지.
- 브랜드 액센트는 라벤더 #C4B5FD(라이트). 다크 테마는 자체 팔레트(틸 계열)를 쓴다 — 브랜드 불일치가 아닌 정상 설계.
- 사용자가 선택한 홈페이지 디자인 방향(바인딩): 차분한 에디토리얼 — 타이포 중심, 여백, 따뜻하고 미니멀(Bear/Notion 계열).
- 미니멀·현대적 UI 취향(Bear, Ulysses, Pancake 계열).

## Evidence on Hand

- 스크린샷: docs/assets/AltKey_*.png — 키보드 레이아웃(Basic/BasicPlus, 라이트/다크/재질/고대비), 설정 창 7탭, Tools 편집기 6종, 클립보드, 빠른 메모.
- 영상: 트레일러(YouTube NsBbQWfZLIU, 자동재생·음소거·반복 embed) + 기능 영상 재생목록 3종. docs/assets/AltKey_Trailer.mp4, AltKey_Trailer_Intro.png.
- 텍스트: README(기능 목록), 위키 매뉴얼 24페이지, FAQ 11문항, 에세이 원문.
- 없는 것: 사용자 후기, 사용 통계, 언론 보도, 가격 정책 —.future work가 지어내면 안 된다.

## Product Principles

1. 접근성 우선 — 사이트의 모든 변경은 접근성 향상에 도움이 되는지 검증된다.
2. 한국어 전용 — 콘텐츠·인터페이스·문서 전부 한국어.
3. 제품을 있는 그대로 — 실제 스크린샷·영상으로 증명, 과장이나 조작 금지.
4. 안정적인 입력 — 홈페이지 메시지는 "앱 내장 한글 조합, 안정적인 입력"이라는 사실에 rooted된다.

## Accessibility & Inclusion

- 4테마 모델(system/light/dark/high-contrast)은 필수 요구 — 고대비 테마가 리디자인 후에도 사용 가능해야 한다.
- 키보드/스크린리더 탐색, visible focus, prefers-reduced-motion 지원.
- 제품 사용자 자체가 접근성 사용자 — 사이트가 접근성의 모범이어야 한다.