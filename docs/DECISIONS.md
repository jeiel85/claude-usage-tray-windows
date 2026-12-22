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

## D-3. 페어링 QR 압축 형식(`cu: 2`)은 읽기부터 넣고, PC 표시는 나중에 바꾼다 (2026-12-06, #253, v1.78.0)

**문제.** 페어링 오퍼(`cu: 1`)는 키 이름이 길고, LAN 경로마다 같은 인증서 지문(hex 64자)을 되풀이하고, `expiresAt` 에 7자리 소수초를 싣는다. 경로가 많은 PC(LAN 2·Tailscale 이름·IP·Cloudflare)는 QR 버전 23(129칸)이 돼 작은 화면·낮은 배율에서 칸이 작아지고 인식이 떨어진다.

**측정**(오류 정정 L, 같은 오퍼; `PairingQrTests.Compact_offer_needs_a_much_smaller_qr` 가 가장 촘촘한 경우를 고정):

| 오퍼 | `cu: 1` | `cu: 2` |
|---|---|---|
| LAN 1 | 버전 15 | 버전 11 |
| LAN 1 + Tailscale 2 + Cloudflare | 버전 20 | 버전 14 |
| LAN 2 + Tailscale 2 + Cloudflare | 버전 23 | 버전 15 |
| LAN 2 + Tailscale 2 + 이름 있는 터널 | 버전 22 | 버전 14 |
| LAN 2 + Tailscale 2 (Cloudflare 경로 제거 뒤 가장 촘촘한 경우, #379 · 기본이 아닌 포트) | 버전 21 | 버전 14 |

**호환 조건.** QR 은 PC 가 만들고 휴대폰(또는 다른 PC)이 읽는다. 이미 설치된 휴대폰 앱은 `cu: 1` 만 읽으므로, PC 가 바로 `cu: 2` 를 내면 옛 앱이 QR 을 "이 앱 코드가 아님"으로 버린다.

**선택지.** A. 읽기 먼저(채택) — 이번 버전은 휴대폰·PC 동기화·설치 안내 페이지가 두 형식을 다 읽고, PC 는 `cu: 1` 을 계속 낸다. B. 바로 전환 — 옛 휴대폰 앱이 페어링하지 못한다. C. 하지 않음 — 측정상 실익(버전 6~8 감소)이 커서 버리기 아깝다.

**결정.** A. 형식은 `docs/MOBILE_PROTOCOL.md` "압축 오퍼", 픽스처 `docs/mobile-protocol/pairing-*.v2.*`. 담을 수 없는 오퍼(LAN 인증서가 여럿 등)는 `PairingLink.BuildCompact` 가 `cu: 1` 로 낸다. `expiresAt` 초 단위 자르기는 두 형식 모두에 지금 적용했다(읽는 쪽은 초만 쓴다).

**전환 조건.** PC 가 QR 을 `BuildCompact` 로 바꾸는 것은 v1.78.0 이상 휴대폰 앱이 Play·GitHub 양쪽에 나간 뒤, 페어링 화면의 "앱을 업데이트하세요" 안내(옛 앱이 QR 을 못 읽을 때)를 함께 넣는 별도 변경으로 한다. 그 전까지 `BuildCompact` 는 테스트와 이 기록에서만 쓴다.

## D-4. 밖에서는 Tailscale 로만 연결한다 — Cloudflare Tunnel 경로 제거 (2026-12-08, #379, v1.80.0)

**문제.** 휴대폰·PC 동기화의 외부 경로는 Tailscale 과 Cloudflare Tunnel(#225, v1.54.0) 두 가지였다. Cloudflare 경로는
- 터널 주소를 아는 누구나 인증 없는 `/api/v1/pair` 에 닿는 인터넷 노출면을 만들었다(코드 128bit·실패 잠금으로 막았지만 면 자체가 생김).
- TLS 가 Cloudflare 엣지에서 끝나 사용량 데이터와 Bearer 토큰이 Cloudflare 에서 평문이 된다.
- 기본값인 Quick Tunnel 은 PC 앱을 다시 켤 때마다 주소가 바뀌고, Cloudflare 도 테스트용·가용성 무보장으로 안내한다. 알림이 꺼진 휴대폰과 PC 동기화 상대는 그때마다 다시 연결해야 했다.
- `cloudflared` 하위 프로세스·재시작 백오프·winget 설치·토큰 보관 같은 유지 부담이 있었다.

**선택지.** A. 경로 제거, 밖에서는 Tailscale 만(채택). B. 기본 꺼짐으로 유지(현행) — 켠 사람에게는 위 문제가 그대로 남고 코드·문구 유지비도 남는다. C. 이름 있는 터널만 남김 — 주소 문제는 없어지지만 노출면·엣지 평문은 그대로다.

**결정.** A. 같은 Wi-Fi(LAN) 경로는 그대로 둔다. 잃는 것: Tailscale 없이 밖에서 보는 방법(Android 는 VPN 을 하나만 켤 수 있어 다른 VPN 을 쓰는 사람은 밖에서 연결할 수 없다). 알림(푸시)은 연결 경로와 무관해 영향이 없다.

**호환.** 전송 값 `cloudflare`·압축 약자 `c` 는 예약(재사용 금지). 옛 PC 가 보내거나 예전에 저장한 그 경로는 PC(`PeerSyncClient.Order`·`IsValidEndpoint`)와 휴대폰(`Endpoint.parse`) 모두 모르는 전송으로 건너뛴다. 설정의 터널 키 네 개(DPAPI 토큰 포함)는 `NotificationSettings.MigrateRemovedCloudflare` 가 읽을 때 지우고, LAN·Tailscale 을 모두 끈 채 터널만 쓰던 PC 는 Tailscale 을 켠다(인터넷보다 좁은 범위라 사용자가 연 범위를 넓히지 않음). PC 가 새 버전으로 다시 시작하면 경로 갱신 푸시가 알림을 켠 휴대폰에 현재 경로(LAN·Tailscale)를 한 번 보낸다.


## D-5. Tailscale 경로는 tailnet 밖으로 나갈 수 없을 때만 쓴다 (2026-12-22, #386, v1.81.2)

**문제.** `tailscale` 경로는 WireGuard 가 암호화한다는 전제로 평문 HTTP 에 Bearer 토큰을 싣는다. 그런데 연결하는 쪽은 그 전제를 확인하지 않았다. Tailscale 이 꺼져 있거나 상대가 이 tailnet 에 없으면 100.64.0.0/10 은 평범한 주소라 기본 게이트웨이(지금 붙은 Wi-Fi)로 나가고, `*.ts.net` 이름은 그 네트워크의 DNS 가 답한다. 시스템 프록시(WPAD 자동 검색 포함)도 네트워크가 정할 수 있다. 악의적인 Wi-Fi 는 토큰을 받아 사용량을 읽고 가짜 값을 넣을 수 있었다(PC 에서 코드를 실행하는 길은 아니다). 2026-12-22 실측: Tailscale 이 켜져 있어도 tailnet 에 없는 100.x 주소는 Wi-Fi 로 SYN 이 나갔고, Tailscale 주소에 묶으면 바로 `NetworkUnreachable` 이었다.

**선택지.** A. 연결하는 쪽이 확인(채택) — 프로토콜·이미 연결한 기기는 그대로. B. Tailscale 경로에도 TLS 핀 — 가장 튼튼하지만 QR·저장된 경로 형식이 바뀌고 옛 앱과 호환되지 않는다. C. MagicDNS 이름만 빼기 — IP 로 가는 누출이 남는다.

**결정.** A. PC 는 `TailnetConnection` 이 이름을 100.64.0.0/10 으로 풀릴 때만 받고 소켓을 자기 Tailscale 주소에 묶는다. 휴대폰은 Tailscale VPN 이 켜져 있을 때만 이 경로를 쓰고(`RouteSelector`) 이름은 `TailnetDns` 가 거른다. 두 쪽 모두 프록시·리다이렉트를 쓰지 않는다.

**남은 위험.** 휴대폰은 소켓을 VPN 에 묶지 않는다. 앱을 Tailscale 의 앱별 분할 터널링에서 뺀 경우처럼 VPN 이 켜져 있어도 이 앱의 트래픽이 VPN 을 타지 않으면 같은 누출이 남는다. 이것까지 막으려면 B 로 간다.

## D-6. 앱이 실행하는 파일은 `%TEMP%` 에 두지 않는다 (2026-12-22, #388, v1.81.3)

**문제.** exe 하나로 배포하려고 .NET 단일 파일을 쓰는데, 그 안의 네이티브 DLL(SQLite·WebView2 로더)은 `%TEMP%\.net` 에 풀리고 이미 있는 파일은 내용 확인 없이 불려 온다. 업데이트 exe 와 교체 스크립트도 `%TEMP%` 를 거쳤다. `%TEMP%` 는 보통 본인만 쓰지만, 코드 샌드박스 도구가 자기 계정에 수정 권한을 준 PC 가 실제로 있었다(2026-12-22 실측). 그 계정은 DLL 이나 서명을 확인한 뒤의 업데이트 파일을 바꿔 사용자 권한으로 코드를 실행할 수 있다. 같은 드라이브에서 옮긴 exe 는 `%TEMP%` 의 권한까지 달고 설치됐다.

**선택지.** A. 본인 전용 폴더(`%LOCALAPPDATA%\ClaudeUsageTray`, 상속을 끊은 권한)에 앱이 직접 풀고 내용을 확인(채택) — exe 하나 배포와 기존 자동 업데이트가 그대로다. B. 설치 파일로 바꿔 DLL 을 설치 폴더에 둠 — DLL 문제는 없어지지만 업데이트 파일을 어디에 두는지는 따로 고쳐야 하고, 배포·업데이트 방식 전환이 필요하다. C. `%TEMP%` 권한을 앱이 고침 — 다른 도구의 동작을 깨뜨린다.

**결정.** A. B 를 하더라도 `PrivateFolder` 는 업데이트 파일에 그대로 쓴다.

**남은 위험.** 진단 로그 두 개는 `%TEMP%` 에 남는다(실행하지 않는 파일이라 그대로 둠).
