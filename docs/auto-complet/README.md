# `docs/auto-complet/` — 한국어 자동완성 가드레일 + 완료된 개선 이력

> 이 폴더는 **AltKey의 가장 취약한 서브시스템인 한국어 자동완성**을 AI 에이전트가 안전하게 유지·보수·개선할 수 있도록 만든 자료 모음이다.
>
> **배경**: 이 기능은 설계-구현-회귀를 4번 반복한 끝에 겨우 안정화되었다. (1) "절대 건드리면 안 되는 것"을 명시한 가드레일과 (2) 이미 해결된 개선 작업의 이력을 분리해 보존한다.

---

## 현재 상태 (2026-12-12 기준)

- **[CORE-LOGIC-PROTECTION.md](CORE-LOGIC-PROTECTION.md) §2 "절대 건드리지 말 것"**은 현재도 유효한 하드 프리즈 규칙이다. 자동완성/한글 조합 코드를 수정하려면 먼저 읽어야 한다.
- **TASK-01 ~ TASK-11은 `docs/archive/auto-complet/`로 이동되어 이력으로만 보존한다.** 기존 TASK 파일은 AI 에이전트가 기본 흐름으로 다시 순회할 필요 없다.

---

## 목차

| 파일 | 성격 | 상태 |
|---|---|---|
| [CORE-LOGIC-PROTECTION.md](CORE-LOGIC-PROTECTION.md) | **필수 참조**: §2의 하드 프리즈 규칙 | 유효 |
| [findings-overview.md](findings-overview.md) | 2026-04-18 분석으로 찾은 버그·개선점 요약 표 | 전 항목 해결 완료 |
| [docs/archive/auto-complet/](../archive/auto-complet/) | TASK-01 ~ TASK-11 (완료 이력 + TASK-11 계획) | 아카이브 |

---

## 사용 흐름 (에이전트 지시용)

1. 자동완성/한글 조합 코드를 수정하기 전에 [CORE-LOGIC-PROTECTION.md](CORE-LOGIC-PROTECTION.md) §2를 확인한다.
2. 사용자가 **새로운** 자동완성 버그·개선점을 지시한 경우에만 이 폴더에 새 파일을 추가한다 (번호 이어 붙이기 — 마지막은 TASK-11, 다음은 TASK-12-*). 기존 TASK 파일들은 아카이브된 이력이므로 참조만 한다.
3. 변경 후 `AltKey.Tests`의 `HangulComposerTests`, `KoreanInputModuleTests`, `KoreanDictionaryTests`, `WordFrequencyStoreTests`를 **반드시 실행**하여 회귀를 확인한다.
4. 작업이 완료되면 새 TASK 파일은 `docs/archive/auto-complet/`로 이동한다 (PLAN-INDEX.md의 완료 이력 관례).

---

## 작성·갱신 규칙

- 각 `TASK-XX-*.md`는 **단일 파일 32K 토큰 한도**를 넘기지 않는다 (대략 100KB 텍스트 이하).
- 새 버그·개선점이 발견되면 번호를 이어 붙여(TASK-12-*, TASK-13-*) 한 파일 한 관심사로 유지한다.
- `CORE-LOGIC-PROTECTION.md`의 "절대 건드리지 말 것" 목록은 **버그가 실제로 고쳐졌을 때**만 축소한다. 임의 삭제 금지.
