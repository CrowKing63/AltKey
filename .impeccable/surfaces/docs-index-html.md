---
version: 1
slug: "docs-index-html"
primary_target: "docs/index.html"
related_targets: ["docs/feedback.html","docs/about-story.html"]
---

# docs/index.html — Surface Brief

## Scope and Mode

- Primary: docs/index.html(메인). Related: docs/feedback.html, docs/about-story.html — styles.css/헤더/네비 공유, 같은 세계로 적응.
- Mode: Persuade — 첫 방문자가 "나에게 맞는가"를 판단하고 설치/다운로드에 이른다.
- 성격: 시각 세계 완전 교체(기존 glassmorphism = 안티레퍼런스). 제품 진실·콘텐츠 사실·링크·스크린샷·영상·4테마 모델은 보존.

## Audience · Job · Action · Proof · Constraints

- 청중: 물리 키보드로 입력하기 어려운 사람(마우스·터치·스위치), 보호자, 안정적인 한글 입력을 원하는 한국어 사용자.
- 임무: 수 초 안에 "마우스·터치·스위치로 한글을 직접 조립하는 키보드"임을 이해하고 설치 경로를 찾는다.
- 주 action: 설치/다운로드(Microsoft Store, GitHub Releases) — 첫 뷰포트에 노출.
- 근거: 실제 스크린샷(docs/assets/AltKey_*.png), 트레일러+재생목록 3영상(YouTube), 위키 매뉴얼 24페이지, FAQ 11문항, 에세이, README 사실.
- 제약: 정적 HTML/CSS/JS(빌드 없음), 4테마(system/light/dark/high-contrast), 한국어 전용, 라벤더 브랜드 액센트, 로고 assets/altkey-logo.png, 후기·통계·언론 보도 제조 금지.

## Chosen Direction · Memorable Moment

- 한글 서체 시멘트(IMPECCABLE'S PICK — grounded 목록 최상위; seed key 190a2e73).
- 세계: 한글 서체 목록서 — 자모 분해 다이어그램, 기본선 그리드, 시멘트 플레이트; 따뜻한 종이 바닥, 잉크 흑색, 라벤더 액센트.
- 기억할 순간: 첫 뷰포트에서 ㄱ + ㅏ → 가가 오케스트레이션된 한 순간으로 조립 — 제품 메커니즘(앱 내 한글 조합)을 오프닝 actos로 증명.

## Direction Contract

THESIS: 홈페이지는 SaaS 랜딩이 아니라 한글 서체 시멘트 목록서다 — 섹션은 시멘트 플레이트, 조합 메커니즘(자모→음절)이 히어로다. 카테고리 기본인 split hero(문구+스크린샷+배지 행)를 거부한다.

OWN-WORLD: 따뜻한 종이 바닥, 잉크 흑색 본문, 라벤더 #C4B5FD 브랜드 액센트 + 텍스트용 진한 라벤더, 절제된 홍색 하나; 명조 디스플레이(Noto Serif KR) + 고딕 본문(Pretendard); 기본선 그리드와 헤어드라인 플레이트 테두리; 자모 다이어그램이 구조 그래픽. 다크 = 따뜻한 잉크 night register(기존 틸 대체 — 사용자에게 알림, 토큰으로 되돌릴 수 있음).

STORY: 방문자는 한글이 조립되는 것을 보고 "네이티브로, 안정적으로 조합한다"는 믿음에 이르고, 플레이트(원리·화면·영상·색인·FAQ)를 읽고, 첫 뷰포트의 Store·Releases와 마지막 colophon에서 action한다.

FIRST VIEWPORT: 왼쪽 — 시멘트 제명 + 리드 + 다운로드 액션(Store primary, Releases secondary) + 정직한 크롬(버전, Windows 10/11, 줄 그은 고정 필드); 오른쪽 — 기본선 그리드 위 큰 자모 다이어그램(ㄱ ㅏ → 가), 오케스트레이션된 조립 한 순간(reduced-motion: 정적).

FORM: IMPECCABLE'S PICK 카드 — 내 grounded 목록 최상위(position 1); seed key 190a2e73. 챌린저 6종 전부 declined; 규율 흡수: 정직한 크롬(미니홈피), 상태는 mark·색 아님(컷팅 벤치), 한 순간의 전개(미우라), 고정 필드(티켓).

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance.

## Unresolved Decisions

- 정직한 크롬의 버전/릴리스 날짜 — 인쇄 전 repo에서 실측(1.9.0?).
- Pretendard/Noto Serif KR CDN 로드 — 폴백 스택은 시스템 폰트.
- 히어로 다이어그램 대화성(재현) — 기본: 자동 1회.
