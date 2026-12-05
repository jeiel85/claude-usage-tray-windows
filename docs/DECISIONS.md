# 결정 기록

되돌리기 어려운 결정(보안·데이터 형식·공개 API·인프라·주요 의존성)과 그 이유를 남긴다.

## D-1. 자동 업데이트는 배포 PC 의 오프라인 키로 서명한다 (2026-11-18, #290, v1.67.3)

**문제.** PC 앱은 GitHub Release 의 `ClaudeUsageTray.exe` 를 같은 릴리스의 `SHA256.txt` 로만 확인하고 카운트다운 뒤 자동 설치했다. 해시가 exe 와 같은 곳에 있으니 전송 중 손상만 막을 뿐 출처는 증명하지 못한다. GitHub 계정·토큰·워크플로의 Action 중 하나만 탈취돼도 모든 사용자 PC 에서 코드를 실행할 수 있었다 — 보안 감사에서 PC 를 장악할 수 있는 유일한 현실적 경로였다.

**선택지.**

| | 막는 것 | 비용 |
|---|---|---|
| A. 배포 PC 의 오프라인 키 (채택) | GitHub 계정이 탈취돼도 막는다 | 무료. 릴리스마다 배포 PC 에서 서명 한 단계, 키 백업 |
| B. GitHub Actions 보호 환경의 키 | 자산 바꿔치기·Action 탈취 | 무료·완전 자동. 계정 탈취는 못 막는다 |
| C. Authenticode 코드 서명 | A 와 비슷 + SmartScreen | 월 요금·신원 확인, 개인 가용성 불확실 |
| 현행 유지 | 전송 손상만 | — |

**결정.** A. 릴리스는 원래 이 PC 에서 에이전트가 진행하므로 서명 단계를 붙이기 쉽고, 막는 범위가 가장 넓다.

**방식.**
- 키: ECDSA P-256(.NET 기본 제공, 추가 의존성 없음). 개인키는 메인 체크아웃 `.keystore/update-signing.pem`(PKCS#8, AES-256·PBKDF2 60만 회로 암호화) + 비밀번호 `.keystore/update-signing.properties`, 둘 다 git 제외. 백업은 `G:\내 드라이브\모바일 앱 개발\Claude Usage Tray\릴리즈 키스토어\`. 공개키는 `UpdateSignature.PublicKeyPem` 에 내장.
- 서명 내용: `"claude-usage-tray-update/v1\n<버전 x.y.z>\n<exe SHA-256 소문자>\n"` 을 SHA-256 으로 서명(IEEE P1363, 64바이트) → base64 → 릴리스 자산 `ClaudeUsageTray.exe.sig`. 버전을 묶어 예전에 서명된 exe 를 더 높은 태그로 다시 올리는 되돌리기를 막는다.
- 앱(`UpdateService.SelectUpdate`): exe 와 `.sig` 가 모두 있는 가장 새 릴리스만 업데이트로 본다. 받은 뒤 서명이 맞지 않으면 파일을 지우고 설치하지 않는다. 검증 없이 설치하는 경로는 없앴다(사용자가 직접 누른 경우도).
- 배포: 태그 push → CI 가 릴리스 생성 → 배포 PC 에서 `pwsh tools/sign-release.ps1 v<버전>`. 스크립트는 자산을 CI 가 올렸는지, 태그 커밋이 `origin/master` 에 있는지, 해시가 SHA256.txt 와 같은지, 키가 이 버전을 받을 앱(직전 버전 태그)이 내장한 공개키와 짝인지 확인한 뒤에만 서명한다.
- `SHA256.txt` 는 계속 올린다 — v1.67.2 이하 앱은 그것으로 v1.67.3 을 받는다(서명을 보는 첫 버전까지는 옛 방식).

**결과·주의.**
- 서명을 빠뜨리면 v1.67.3 이상 사용자는 그 버전을 받지 못한다(조용히 "최신"). 릴리스 확인에 `.sig` 자산 확인이 들어간다(`AGENTS.md`).
- 개인키를 잃으면 이후 버전을 자동 업데이트로 낼 수 없다 — 사용자가 새 키를 내장한 버전을 손으로 받아야 한다. 키 교체(아직 계획 없음)는 그때 앱·스크립트를 함께 바꿔야 한다. 앱은 가장 새 서명 릴리스만 고르므로(`SelectUpdate`), 교체 릴리스를 건너뛴 옛 앱이 새 키로만 서명된 최신 릴리스를 고르면 검증에 실패하고 계속 막힌다(Codex 리뷰 P2). 그래서 교체 뒤에도 **옛 키 서명을 `ClaudeUsageTray.exe.sig` 로 계속 붙이고**, 새 키 서명은 새 앱만 찾는 다른 자산 이름(예: 키 ID 를 넣은 `ClaudeUsageTray.exe.<키 ID>.sig`)으로 붙인다 — 옛 앱은 어느 최신 릴리스든 바로 검증한다. 옛 키 서명은 그 키를 내장한 버전의 사용자가 남아 있는 동안 유지한다. `sign-release.ps1` 은 지금 직전 태그의 키와 맞추므로, 교체 때 두 자산을 만드는 모드를 넣는다.
- 배포 PC 가 장악되면 키도 잃는다. 이 결정은 GitHub 쪽 탈취를 막는 것이고, 배포 PC 보안을 대신하지 않는다.

## D-2. 휴대폰 앱 화면 검사는 JVM(Robolectric + Roborazzi)에서, 골든 이미지 비교 없이 (2026-12-06, #246)

**문제.** 휴대폰 앱 화면은 디버그 `DesignPreviewActivity` 를 에뮬레이터에 띄워 눈으로만 봤다. 4개 언어·큰 글꼴에서 글자가 잘리거나 단어 중간에서 줄이 바뀌는 회귀를 잡을 자동 검사가 없었다(#367 크레딧 줄의 긴 금액이 실제로 이름을 "Console cred|its" 로 쪼갰다). 이 PC 는 램이 부족해 에뮬레이터를 자주 못 띄우고, CI 에는 기기가 없다.

**선택지.**

| | 장점 | 단점 |
|---|---|---|
| A. Robolectric 4.14.1 + Roborazzi 1.29.0, 단위 테스트로 (채택) | 기기·에뮬레이터 없이 `testGithubDebugUnitTest` 안에서 돈다(CI 포함). 네이티브 그래픽(`@GraphicsMode NATIVE`)이라 실제 글꼴로 측정·렌더 | 테스트 의존성 5개·Gradle 플러그인 1개. 실기기와 픽셀 단위로 같지는 않다 |
| B. 에뮬레이터 계측 테스트(`androidTest`) | 실제 기기와 같다 | 이 PC 램으로는 자주 못 돌리고 CI 에 에뮬레이터 비용 |
| C. Paparazzi | JVM, 빠름 | layoutlib 이 AGP·compileSdk 36 조합에 민감하다(묶음 D 가 AGP 를 올리는 중). Compose 시맨틱스(접근성 검사)를 같이 쓰기 어렵다 |
| D. A + 저장한 PNG 와 비교(verify) | 시각 회귀까지 자동 | Windows·Linux(CI) 글꼴 렌더 차이로 매번 흔들린다. 골든 갱신 부담 |

**결정.** A, 그리고 PNG 비교(D)는 하지 않는다. 판정은 픽셀이 아니라 **의미 검사**로 한다: 각 텍스트의 레이아웃 결과로 잘림(maxLines 초과, 고정 크기 상자 넘침, 줄 폭 > 텍스트 폭)·말줄임·라틴 단어/숫자 중간 줄바꿈이 없는지, 모노그램이 접근성 트리에 없는지, 사용량 막대마다 진행률·상태 설명이 있는지(`ScreenLayoutTest`, 4개 언어 × 글꼴 1.0·2.0, 폭 360dp). PNG 는 `-Proborazzi.test.record=true` 일 때만 `mobile/app/build/outputs/roborazzi/` 에 남겨 사람이 본다.

**방식·주의.**
- Compose 테스트는 `src/testDebug/` 에 둔다 — `createComposeRule` 은 `debugImplementation ui-test-manifest` 의 빈 액티비티가 필요하고, release 단위 테스트(release.yml 의 `test*ReleaseUnitTest`)에는 그게 없다.
- 시맨틱스의 `GetTextLayoutResult` 는 문단을 최대 폭으로 다시 배치한 결과라, 그 자체의 `hasVisualOverflow` 는 실제 그림과 다르다(폭은 늘 넘침으로 나오고, CJK 는 줄바꿈 위치가 다를 수 있음). 그래서 위의 세 조건으로 나눠 본다.
- 화면 전체(`HomeScreen`)는 업데이트 배너의 네트워크 요청과 무한 갱신 루프 때문에 그리지 않고, 내부 컴포저블(`AccountCardView`·`PcRow`·`DisplaySettings`)을 직접 그린다.
- 첫 적용에서 실제로 고친 것: 큰 글꼴에서 모노그램 글자 잘림(dp 고정), 연결 상태 칩 잘림(줄바꿈 허용), 요금제 칩·크레딧 금액이 이름을 단어 중간에서 쪼갬(`BesideOrBelow` — 자리가 모자라면 아래 줄로).
