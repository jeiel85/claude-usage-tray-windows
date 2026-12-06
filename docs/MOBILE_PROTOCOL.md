# 휴대폰 앱 연동·PC 동기화 프로토콜 v1 (#220·#222·#223·#225·#262)

휴대폰 앱(`mobile/`)과 각 PC의 트레이 앱 사이 계약입니다. 구조는 [Homebase](https://github.com/jeiel85/homebase)의
Mobile Protocol v1(`docs/MOBILE_PROTOCOL.md`, DECISIONS M-1~M-25)을 따릅니다. 형식은 [`mobile-protocol/`](mobile-protocol/)의
픽스처로 고정하며, .NET(`MobileProtocolGoldenTests`)과 Kotlin(`ProtocolTest`)이 같은 파일을 검증합니다.
[`usage-snapshot.served.v1.json`](mobile-protocol/usage-snapshot.served.v1.json)은 손으로 만든 객체가 아니라, 페어링한 PC 서버가
`/api/v1/live` 로 실제로 보낸 첫 프레임입니다(`MobileServedSnapshotTests`, #320 — 공급자 쪽 쿼터 생성 → 피드 → 서버). 휴대폰
`ProtocolTest.served_live_frame_becomes_account_cards` 가 이 파일을 계정 카드로 묶어, 새 공급자가 휴대폰을 연결하지 않고도 카드가 되는지 봅니다.
의도적으로 형식을 바꿀 때는 `CUT_UPDATE_GOLDEN=1 dotnet test`로 픽스처를 다시 쓰고, 호환이 깨지면 `schema`를 올립니다.

## 전체 구조

```
 PC A (계정 X) ─┐                         ┌─ 계정 X 카드: PC A + PC B
 PC B (계정 X) ─┼── 각 PC에 직접 연결 ──► 휴대폰 앱 ──┤   (할당량: 가장 최근 관측 / 오늘 토큰: 합계)
 PC C (계정 Y) ─┘   (중계 서버 없음)          └─ 계정 Y 카드: PC C
```

- 휴대폰은 PC마다 QR로 한 번씩 페어링하고, 앱이 화면에 보이는 동안 PC마다 WebSocket 하나를 엽니다.
- PC는 새로 수집하지 않습니다. 이미 갱신 주기마다 조회하는 사용량을 그대로 넘기므로 API 호출 수가 늘지 않습니다.
- **계정 묶기**: PC는 원시 계정 ID 대신 `SHA-256("cut-mobile-v1|account|<provider>|<계정 키>")`만 보냅니다.
  같은 계정이면 어느 PC에서도 같은 해시가 되어 앱이 한 카드로 합치고, 다른 계정은 절대 합쳐지지 않습니다.
  - Claude: `orgUuid|accountUuid`(`accountUuid`를 못 읽으면 `orgUuid`). Team·Enterprise 조직은 여러 사람이 `orgUuid`를 공유하므로 사람 단위로 나누려고 `accountUuid`를 붙입니다.
  - Codex: `~/.codex/auth.json`의 `account_id|user_id`.
  - Antigravity·OpenCode: 계정을 알 수 없어 `…|device|<provider>|<pcId>`로 해시하고 `accountScope: "device"`로 보냅니다.
    앱은 이것을 PC별 카드로 따로 보입니다(서로 다른 계정을 "알 수 없음"으로 합치지 않게).
- **할당량은 합치지 않고 고릅니다**: 계정 단위 값(서버가 어느 PC에나 같은 값을 줌)이라, 데이터가 있는 관측 중 가장 최근 것을 씁니다.
  API가 실패한 PC(`hasData: false`)는 다른 PC의 정상 값을 지우지 않습니다. 리셋 시각이 지난 창은 0%로 보입니다.
- **오늘 토큰은 더합니다**: 각 PC 로컬 로그에서 센 기기 단위 값입니다.

## 연결 경로

HTTP/1.1 + WebSocket, 요청당 연결 하나(`Connection: close`). 인증은 모든 경로에서 같은 Bearer 토큰입니다. 기본 포트 **47830**(Homebase 47820과 겹치지 않게).

| transport | 주소 | 암호화 | PC 바인딩 · 허용 상대 | 설정 |
|---|---|---|---|---|
| `lan` | 기본 게이트웨이가 있는 어댑터의 사설 IPv4 | TLS 1.2/1.3, 자체 서명 ECDSA P-256. 앱은 `certSha256`(DER의 SHA-256)과 일치하는 인증서만 받음 | 그 LAN IP · 같은 서브넷의 사설 주소 | `MobileLan` |
| `tailscale` | MagicDNS 이름, 100.x IP | 평문(WireGuard가 암호화) | tailnet IP · 100.64.0.0/10과 루프백 | `MobileTailscale` |
| `cloudflare` | `*.trycloudflare.com`(Quick Tunnel) 또는 설정한 호스트명, 443 | TLS(Cloudflare 공인 인증서, 시스템 CA로 검증·핀 없음) | 127.0.0.1 평문 리스너 · 루프백(커넥터가 연결) | `MobileCloudflare` (#225) |
| `loopback` | 127.0.0.1 | 평문 | 루프백 | `MobileBindLoopback`(개발·에뮬레이터 전용, 설정 파일에서만) |

- 와일드카드(0.0.0.0)에는 바인딩하지 않습니다. 주소가 바뀌면 30초 안에 다시 바인딩합니다.
- 방화벽: 연결 창의 **방화벽 규칙 추가(관리자)** 버튼이 규칙 두 개를 넣습니다 — LAN(원격 LocalSubnet, **개인 프로필만**), Tailscale(원격 100.64.0.0/10). 둘 다 이 exe·TCP 포트로 한정합니다.
- 경로 선택(앱): PC 서브넷 안의 LAN → (휴대폰 Tailscale VPN이 켜져 있으면) Tailscale → Cloudflare → 나머지 순으로 모두 시도합니다. 같은 순위에서는 마지막 성공 경로를 먼저 씁니다.
- 경로 갱신: 앱은 연결할 때마다 `GET /api/v1/endpoints`로 현재 경로를 받아 저장합니다(DHCP 변경, Tailscale 켬). 연결하기 전에 바뀐 경로(Quick Tunnel 새 주소)는 [경로 갱신 푸시](#경로-갱신-푸시-225-homebase-m-23)로 받습니다.

### Cloudflare Tunnel (#225, Homebase M-17)

Tailscale 없이 밖에서 닿는 경로입니다. 설정 → 연결 → **밖에서도 연결(Cloudflare Tunnel)**을 켜면 트레이 앱이 `cloudflared`를 하위 프로세스로 띄웁니다.

- 커넥터가 Cloudflare로 **바깥 연결만** 열고 `http://127.0.0.1:<포트>`로 넘깁니다. 인바운드 포트·방화벽 규칙이 필요 없습니다. 루프백 리스너 자체는 경로로 알리지 않습니다(`MobileBindLoopback`일 때만).
- **Quick Tunnel**(기본): 계정·도메인 없이 `*.trycloudflare.com` 임시 주소를 받습니다. 주소는 커넥터 로그에서 읽고(`api.trycloudflare.com`은 커넥터가 부르는 API 주소라 제외), **앱을 다시 시작할 때마다 바뀝니다**. Cloudflare는 Quick Tunnel을 테스트용·가용성 무보장으로 안내합니다.
- **이름 있는 터널**: Cloudflare 대시보드의 터널 토큰과 그 터널에 연결한 공개 호스트명을 넣으면 고정 주소를 씁니다. 토큰은 DPAPI(현재 사용자)로 감싸 `MobileCloudflareTokenProtected`에 저장하고, 커넥터에는 명령줄이 아닌 `TUNNEL_TOKEN` 환경 변수로 넘깁니다. 토큰만 있고 호스트명이 없으면 열지 않습니다(휴대폰에 줄 주소를 알 수 없음).
- 커넥터는 kill-on-close Job Object에 넣어 앱과 함께 종료되고, 실패하면 5초→15초→1분→5분 백오프로 다시 띄웁니다. 설치되어 있지 않으면 1분마다 다시 찾습니다(설치 폴더 → `%LOCALAPPDATA%\Microsoft\WinGet\Links` → PATH). 설정의 **설치 (winget)** 버튼이 `winget install --id Cloudflare.cloudflared`를 실행합니다.
- **노출 면**: 터널 주소를 아는 누구나 인증 없는 `/api/v1/pair`에 닿습니다(`/api/v1/info`도 v1.67.2부터 토큰이 필요합니다, #290). 페어링은 128비트 1회용 코드(5분)와 실패 잠금(QR이 떠 있는 동안 10회, 새 QR을 만들면 다시 셈)으로, 그 밖의 모든 API는 256비트 Bearer 토큰으로 보호합니다. 요청 본문 읽기에도 10초 제한이 있고, 동시 연결 수(32)는 경로(LAN·Tailscale·루프백)마다 따로 세어 터널로 들어온 연결이 LAN의 휴대폰 자리를 빼앗지 못합니다.

## 페어링 QR

QR 텍스트는 링크입니다([`pairing-link.v1.txt`](mobile-protocol/pairing-link.v1.txt)).

```
https://jeiel85.github.io/claude-usage-tray-windows/pair/#<base64url(UTF-8 JSON {cu, pcId, pcName, code, expiresAt, endpoints})>
```

- 오퍼는 fragment(`#`)에만 있어 서버로 가지 않습니다. `cu: 1`이 이 앱 QR 표시입니다(Homebase QR은 `hb`).
- 앱이 없으면 휴대폰 카메라가 [`docs/pair/`](pair/index.html) 설치 안내 페이지를 엽니다. 그 페이지의 **앱에서 열기**는 같은 내용을 `claudeusage://pair/<payload>`로 앱에 넘깁니다.
- 링크로 열린 경우 앱은 내용을 채워 두고 사용자가 **연결**을 눌러야 페어링합니다(웹 페이지가 임의 링크를 보낼 수 있으므로).
- 코드: 128bit, 5분, 1회용, 새 QR이 이전 것을 무효화, 5분에 10번 틀리면 잠금. 연결 창을 닫으면 코드도 버립니다. `expiresAt` 은 초 단위로 자릅니다(#253).

### 압축 오퍼 `cu: 2` (#253, `docs/DECISIONS.md` D-3)

같은 링크 접두어에 짧은 키의 JSON 을 담습니다([`pairing-offer.v2.json`](mobile-protocol/pairing-offer.v2.json), [`pairing-link.v2.txt`](mobile-protocol/pairing-link.v2.txt)).

```
{"cu":2,"i":pcId,"n":pcName,"c":code,"x":만료(유닉스 초),"h":LAN 인증서 SHA-256(base64url),"e":[["l","192.168.0.10"],["t","100.64.0.1",50000],["c","x.trycloudflare.com"]]}
```

- 경로 한 줄은 `[전송 약자, 호스트, 포트?]` — `l` LAN(TLS, 기본 47830), `t` Tailscale(평문, 47830), `c` Cloudflare(TLS, 443), `o` 루프백(평문, 47830). 포트가 기본값이면 생략합니다. 모르는 약자의 줄은 건너뜁니다.
- LAN 인증서는 서버 하나의 것이라 모든 LAN 줄이 `h` 하나를 함께 씁니다. 압축 형식에 담을 수 없는 오퍼(LAN 인증서가 여럿 등)는 `cu: 1` 로 냅니다(`PairingLink.BuildCompact`).
- 읽는 쪽은 줄마다 `cu: 1` 과 같은 경로 검사(휴대폰 `Endpoint.parse`, PC `PeerSyncClient.IsValidEndpoint`)를 거칩니다.
- **지금 PC 는 QR 에 `cu: 1` 을 계속 냅니다.** v1.78.0 부터 휴대폰 앱·PC 동기화·설치 안내 페이지가 `cu: 2` 를 읽고, PC 가 `cu: 2` 로 바꾸는 시점은 D-3 의 전환 조건을 따릅니다.

### 스캐너 실측 확인 (#253)

`ui/PairScanActivity`·`Views/PairingQr.cs` 를 바꾸거나 PC 가 QR 형식을 바꿀 때, JVM 디코드 시험(`PairingQrTests`)에 더해 실제 카메라 경로로 한 번 읽어 본다. 에뮬레이터는 여유 램이 4 GB 이상일 때만 띄운다(전역 지침).

1. PC 앱의 **휴대폰 연결** 창을 열고 QR 부분만 PNG 로 캡처한다(예: `qr.png`, 배율 100%·150% 두 장). 가장 촘촘한 경우를 보려면 LAN·Tailscale·Cloudflare 경로를 모두 켠다.
2. `emulator -avd <AVD> -camera-back imagefile:<qr.png 절대 경로>` — 뒤 카메라가 이 이미지를 비춘다(`emulator -help-camera-back`; 3D 장면에 붙이려면 `-camera-back virtualscene -virtualscene-poster wall=<png>`).
3. `adb install -r app-github-debug.apk` 후 앱에서 **QR 스캔**을 눌러 3초 안에 연결 확인 화면(PC 이름)이 뜨는지 본다. 같은 일을 PNG 마다 반복한다.
4. 결과(이미지·배율·인식 여부)를 PR 에 적는다. 이 PC(램 16 GB, 여유 1 GB 안팎)에서는 대개 4단계를 CI·실기기로 넘긴다 — 실기기면 PC 화면을 그대로 비춘다.

## REST

| 메서드 | 경로 | 인증 | 응답 |
|---|---|---|---|
| GET | `/api/v1/info` | Bearer(v1.67.2+, #290 — 이전엔 없음) | 200 `{schema, protocol, pcId, pcName, appVersion, os}` · 401 |
| POST | `/api/v1/pair` | 본문의 `code` | 200 `{schema, deviceId, token, pcId, pcName}` · 400 `invalid_code` · 410 `code_expired` · 429 `locked` |
| DELETE | `/api/v1/pair` | Bearer | 200 `{schema, deviceId, paired: false}` · 401 (#285) |
| GET | `/api/v1/endpoints` | Bearer | 200 `{schema, endpoints}`([`endpoints.v1.json`](mobile-protocol/endpoints.v1.json)) · 401 |
| GET | `/api/v1/usage` | Bearer | 200 `UsageSnapshot` · 401 |
| POST | `/api/v1/push` | Bearer | 200 `{schema, deviceId, registered: true}` · 400 `invalid_subscription` · 400 `push_host_not_allowed`(#344) · 401 |
| DELETE | `/api/v1/push` | Bearer | 200 `{schema, deviceId, registered: false}` · 401 |
| GET (WS) | `/api/v1/sync` | Bearer | PC 동기화 WebSocket(아래) |

`POST /api/v1/pair` 본문은 `{code, deviceName, deviceModel, kind?}` — `kind`는 `phone`(기본) 또는 `pc`(PC 동기화). 오류 응답은 항상 `{schema, error, message}`.
토큰은 256bit이며 PC는 SHA-256만 `%APPDATA%\ClaudeUsageTray\mobile\state.json`에 저장합니다. 앱은 Android Keystore AES-GCM으로 암호화해 둡니다.

`DELETE /api/v1/pair`는 토큰이 가리키는 기기 **자신의** 페어링만 철회합니다(#285). 휴대폰은 PC를 지울 때, PC 동기화는 연결한 PC를 지울 때 보냅니다 — 보내지 않으면 상대 목록에 옛 항목이 남아, 다시 연결하면 같은 기기가 두 번 보입니다.
이 경로를 모르는 옛 PC는 405를 돌려주므로, 휴대폰은 405·404면 예전처럼 `DELETE /api/v1/push`로 알림 구독만 지웁니다. 상대에게 닿지 않으면 이쪽에서만 지우고, 남은 항목은 상대 쪽에서 해제할 수 있습니다(같은 앱으로 다시 연결하면 같은 푸시 주소 규칙으로 정리됩니다).
앱을 지우거나 새로 설치하면 PC에 알릴 수단이 없습니다. 이름·기종이 같다고 자동으로 지우지는 않습니다(같은 기종·이름의 다른 휴대폰을 끊을 수 있음).

## Live (WebSocket)

`GET /api/v1/live`에 `Authorization: Bearer <token>`을 붙여 업그레이드합니다. 401은 업그레이드 전에 일반 HTTP로 돌아옵니다.
연결 직후 한 번, 그 뒤 사용량이 바뀔 때마다(=PC의 갱신 주기), 변화가 없으면 60초마다 `UsageSnapshot` 텍스트 프레임을 보냅니다.
서버는 전송 전마다 페어링 상태를 다시 확인하고, 트레이에서 해제된 휴대폰은 close `1008 "revoked"`로 끊습니다(앱은 401과 같게 처리).

## UsageSnapshot ([`usage-snapshot.v1.json`](mobile-protocol/usage-snapshot.v1.json))

| 필드 | 의미 |
|---|---|
| `schema` | 1. 다르면 앱은 반쪽 파싱하지 않고 "버전 불일치"로 멈춤 |
| `ts`, `pcId`, `pcName`, `appVersion` | 보낸 PC. `pcName`은 PC 설정의 'PC 이름'(비우면 컴퓨터 이름)이라 바뀔 수 있습니다 — 앱은 받을 때마다 저장된 이름을 갱신합니다(#271). PC 구분은 `pcId`로만 합니다 |
| `providers[]` | 화면에서 켠 provider(DeepSeek 은 키가 저장돼 있을 때)만, 6시간 안에 관측한 것만 |
| `providers[].provider` | `claude`·`codex`·`opencode`·`antigravity`·`100milionseek`. `100milionseek` 은 DeepSeek 무료 API 의 일일 토큰 한도(#318): 계정 키는 API 키 지문(`accountScope` `account`), 쿼터는 short 창 하나(`shortUsagePercent`·`shortResetAt`=UTC 자정·`shortWindowMinutes` 1440), `today` 없음. 앱은 이름 "DeepSeek" 으로 보여 준다(모르는 provider 도 같은 경로로 그려지므로 예전 앱은 "100milionseek" 카드) |
| `providers[].accountHash`, `accountScope` | 위 "계정 묶기" 참고(`account`·`device`) |
| `providers[].accountLabel` | 표시 이름. Claude는 사용자가 PC 설정에서 붙인 계정 별명(#307), 없으면 "이름 · 팀 조직"(`~/.claude.json`), Codex는 이름(`~/.codex/auth.json` id_token의 `name`, 이메일 꼴이면 생략·64자 제한, #266 — ChatGPT에서 이름을 바꿔도 Codex가 토큰을 새로 받기 전까지는 옛 이름이 보임). 이메일·UUID는 넣지 않음 |
| `providers[].observedAt`, `errorKind` | 이 PC가 마지막으로 조회한 시각, 실패 종류(빈 값 = 성공). `auth_failed`(#320, 지금은 DeepSeek 키 거절)는 PC에서 키·로그인을 다시 넣어야 풀리는 상태 — 피드는 직전 쿼터를 잇지 않고, 앱은 카드에 "그 PC 설정에서 키를 다시 넣어 주세요"와 PC 이름을 보입니다(값이 없어도 카드를 숨기지 않음). 그 밖의 값(`source_error`·`api_error` 등)은 일시 실패로 보고 앱이 따로 표시하지 않습니다 |
| `appVersion` 안내 | 앱 PC 탭은 `appVersion` 이 `PcVersions.RECOMMENDED_MIN`(1.68.0) 보다 낮은 PC에 업데이트 안내를 보입니다(#299) — 그 전 PC는 날씨 예보 같은 일상 알림도 `warning` 으로 보내 휴대폰에서 울립니다. 읽을 수 없는 버전은 안내하지 않습니다 |
| `providers[].quota` | 다중 PC 동기화와 같은 `UsageSyncQuotaSnapshot`(사용률은 0~1 비율). Antigravity 는 `paidTierName`·`tierName`, `aiCredits`·`aiCreditsMinimum`, `models[].groupName`·`groupDescription` 을 함께 싣고 앱은 그룹별 헤더·모델 요약·크레딧 잔액을 표시한다. 창 길이(#272): OpenCode `openCode.{rolling,weekly,monthly}.windowMinutes`(300·10080·리셋 한 달 전부터의 분)와 Antigravity `models[].windowMinutes`(창 이름·버킷 꼬리로 PC 가 정한 값, 모르면 생략)를 PC 의 시간선 규칙 그대로 싣고, 앱은 이 값을 쓴다 — 없으면(예전 PC) 앱이 같은 규칙으로 추론한다. 크레딧(#365, 휴대폰 피드에만): Claude 는 `consoleCredits`(`remainingMinor`·`grantedMinor` 통화 최소 단위, `exponent` 소수 자릿수, `currency`, `expiresAt`·`grantedAt` — Console 을 연결한 PC 만), Codex 는 `codexCredits`(`balance` 숫자, `unlimited`). 없으면 필드 생략. `creditsObservedAtUtc`(선택)는 그 PC 가 크레딧을 읽은 시각 — 할당량 조회가 실패해 직전 할당량을 이어 보낼 때 `observedAtUtc` 는 옛 할당량 시각이라 이 값이 더 늦다. 앱은 같은 계정 카드의 PC 중 그 필드를 보낸 쿼터에서 `creditsObservedAtUtc`(없으면 `observedAtUtc`)가 가장 최근인 것을 따로 고른다 |
| `providers[].today` | 오늘 이 PC의 토큰·세션·요청 수와 그 PC의 현지 날짜 `date`(없으면 생략). 앱은 휴대폰의 오늘 날짜와 같은 것만 더함 — 밤새 꺼진 PC의 어제 합계가 섞이지 않게 |

## 앱 푸시 알림 (#222, Homebase M-19·M-21·M-25)

QR로 PC를 연결하면 알림도 함께 연결됩니다. 토픽 이름을 정하거나 입력할 필요가 없습니다.

1. 앱은 휴대폰의 UnifiedPush 배포자(보통 ntfy 앱)에서 엔드포인트를 받고, P-256 키쌍과 16바이트 auth를 만듭니다(Keystore로 감싸 저장). 배포자가 하나면 첫 PC 연결 때 자동으로 켭니다.
2. 앱은 연결된 모든 PC에 `POST /api/v1/push` `{schema, endpoint, p256dh, auth, mutedCategories?}`([`push-subscription.v1.json`](mobile-protocol/push-subscription.v1.json))로 등록합니다. 엔드포인트가 바뀔 때, 페어링 직후, 실시간 연결이 될 때마다 다시 등록합니다.
3. PC는 알림마다 RFC 8291(`aes128gcm`)로 암호화해 엔드포인트로 POST합니다. 중계 서버(ntfy.sh)는 암호문만 봅니다. `TTL` 86400초, `Urgency`는 경고·심각이면 `high`.
   - 429: `Retry-After`(기본 60초, 최대 1시간) 동안 그 엔드포인트를 쉼. 404·410: 구독 삭제(앱이 다음 연결 때 다시 등록).
   - 같은 엔드포인트를 가진 다른 기기 항목은 같은 휴대폰의 옛 페어링이므로 철회합니다(알림 중복 방지).
   - PC 는 공인 호스트로만 보냅니다(#340, SSRF 방지): 엔드포인트가 로컬·사설 주소(`localhost`·`.local`·`.internal`, 사설·CGNAT·링크 로컬 IP)면 등록을 `400 push_host_not_allowed` 로 거부하고(v1.72.13~v1.77.0 PC 는 `invalid_subscription` + 메시지 `Endpoint host is not allowed.`), 앱은 두 응답 모두 "사설망의 자체 호스팅 푸시 서버로는 보내지 않음, 공개 서버를 쓰라" 는 안내로 알림 설정에 보입니다. 보낼 때도 DNS 를 푼 실제 접속 IP 를 다시 검사합니다(이름이 사설 IP 로 풀리면 거부).
   - 시스템 프록시(#344): 프록시를 거치면 PC 가 직접 닿는 곳은 프록시라, 그 연결이 OS 에 설정된 프록시와 호스트·포트가 같을 때만 프록시 자체(사내 10.x 등)는 허용하고 **목적지 호스트**를 같은 규칙으로 검사합니다. 목적지를 이 PC 에서 풀 수 없거나 사설 IP 로 풀리면 프록시에 연결하지 않습니다.
4. **기존 ntfy 토픽 이전**: 앱 푸시를 등록한 휴대폰이 있으면 PC는 평문 토픽으로 보내지 않습니다. 앱 푸시가 모두 실패했거나 등록된 휴대폰이 없을 때만 토픽으로 보냅니다(iOS·앱 미설치 호환). 휴대폰이 그 범주를 껐으면 토픽으로도 보내지 않습니다.

복호화된 메시지([`push-message.v1.json`](mobile-protocol/push-message.v1.json)):

| 필드 | 의미 |
|---|---|
| `schema` | 1 |
| `id`, `pcId`, `pcName` | 알림 id, 보낸 PC. 앱은 페어링하지 않은 PC의 메시지를 버림 |
| `category` | `usage`·`exhaustion`·`rate_limit`·`reset`·`weather`·`test`. 앱의 "받을 알림" 스위치 단위 |
| `priority` | `info`·`warning`·`critical`. 앱은 `warning`·`critical` 만 소리·진동('중요 알림' 채널), `info` 는 조용히('일반 알림') 보입니다(#297). PC 는 사용량 90·100%·레이트 리밋·공식 기상 특보에만 `warning` 이상을 씁니다 |
| `title`, `body` | 표시할 평문 |
| `eventKey`, `eventToleranceSec` | 사건 키(예전 ntfy `sequence_id`, #175). 여러 PC가 같은 사건을 보내면 앱이 한 번만 띄움 — 접두사가 같고 시각 차가 허용 오차(+59초) 안이면 같은 사건 |
| `clickUrl` | 날씨 알림의 예보 링크(https만) |
| `ts` | 생성 시각 |
| `provider`, `accountHash`, `accountLabel` | 어느 계정의 알림인지(#262). 사용량 피드의 `providers[].provider`·`accountHash`·`accountLabel`과 같은 값(계정 키를 모르면 `device` 해시). 날씨·테스트 알림과 예전 PC에는 없음. `accountLabel`이 없는 계정(이름을 모르는 Codex, OpenCode·Antigravity)은 PC 이름으로 보임 |
| `replaceKey` | 선택(#265). 같은 계정(`accountHash`, 없으면 `pcId`)·같은 키의 알림은 앱이 알림창에서 앞의 것을 바꿔 씀(Android 알림 tag). 지금은 사용량 알림만 `usage\|<서비스>\|<창>`(예: `usage\|claude\|short`) — 50→75→90% 가 한 줄로 남습니다. 알림센터 기록은 따로 남음 |
| `resetAt`, `depletionAt` | 선택(#265). 본문에 적은 초기화·예상 소진 시각을 **PC 현지 오프셋**을 붙인 ISO 8601로(예: `2026-11-14T15:30:00+09:00`). 사용량·레이트 리밋(`rate_limit`) 알림은 본문이 리셋(풀리는) 시각을 적었을 때만 `resetAt`, 조기 소진 알림은 둘 다. 앱은 그 시각의 자기 시간대 오프셋이 다를 때만(출장 등) 본문을 자기 시간대·언어로 다시 만들고(`PushLocalTime`), 같으면 PC 본문을 그대로 씁니다. 예전 앱·예전 PC 는 PC 본문 그대로 |

앱은 알림 보조 문구와 알림센터에 `accountLabel`을, 없으면 `pcName`을 보입니다 — 같은 계정을 여러 PC가 보면 중복 제거 뒤 남는 PC 이름은 먼저 도착한 쪽일 뿐이라 계정이 더 정확합니다. `provider`가 있으면 알림 강조색을 그 서비스 색으로 칠합니다.
계정 필드는 종단 암호화되는 앱 푸시에만 싣고, 평문 ntfy 토픽에는 넣지 않습니다.

Claude 계정 별명(#307)이 있으면 PC 가 `accountLabel` 에 별명을 싣고 `title` 앞에 `[별명] ` 을 붙입니다(예: `[회사] Claude 90% · 5시간 한도`). Android 12 이상은 화면 위로 뜨는 알림·접힌 알림에서 보조 문구를 보여 주지 않아서, 알림이 뜰 때도 어느 계정인지 보이게 제목 맨 앞에 둡니다. 앱은 따로 처리하지 않습니다(예전 앱도 그대로 보임).

두 구현이 맞는지는 [`push-message.v1.aes128gcm.txt`](mobile-protocol/push-message.v1.aes128gcm.txt)로 확인합니다. .NET이 RFC 8291 부록 A의 서버 키·salt로 위 메시지를 암호화하고, Kotlin 테스트가 부록 A의 휴대폰 키로 복호화합니다.

### 경로 갱신 푸시 (#225, Homebase M-23)

휴대폰은 연결에 성공해야 `/api/v1/endpoints`를 읽으므로, 앱 재시작으로 Quick Tunnel 주소가 바뀌면 그 경로로만 닿던 휴대폰은 새 주소를 알 수 없습니다. 그래서 PC가 새 경로를 같은 앱 푸시로 조용히 보냅니다(알림 없음).

- **언제**: 15초마다 경로 목록을 보고, 두 번 연속 같고(터널이 리스너보다 늦게 열리는 시작 직후를 기다림) **그 휴대폰에 알린 적 없는 경로가 있을 때만** 보냅니다. 경로가 빠지기만 하면 보내지 않습니다. 받지 못한 휴대폰에만 5분 뒤 다시 보냅니다. 기억은 메모리에만 있어 앱 재시작마다 한 번 다시 보냅니다.
- **형식**([`push-endpoints.v1.json`](mobile-protocol/push-endpoints.v1.json)): `{schema, kind: "endpoints", pcId, data, mac}`. `data`는 `{schema, pcId, ts, endpoints}` JSON의 base64url, `mac`은 그 바이트의 HMAC-SHA256이고 키는 **그 기기 토큰의 SHA-256(원시 32바이트)**입니다(PC는 해시만 저장하므로 그대로 씀).
- **왜 서명하나**: 휴대폰의 푸시 키는 모든 PC가 공유하므로 복호화만으로는 보낸 PC를 알 수 없습니다. 서명이 없으면 한 PC가 다른 PC의 경로를 자기 주소로 바꿔 그 PC의 토큰을 받아 낼 수 있습니다.
- **앱**: 페어링한 PC의 토큰으로 MAC과 안팎 `pcId`를 확인하고, 그 PC에서 마지막으로 반영한 푸시의 `ts`(PC 시계)보다 새것만 저장합니다(늦게 온 중복이 옛 경로를 되살리지 않게). 실시간 연결은 재시도할 때마다 저장된 경로를 다시 읽습니다.
- 휴대폰 알림(배포자)이 꺼져 있으면 이 푸시를 받을 수 없으므로, Quick Tunnel만으로 연결된 휴대폰은 PC 앱 재시작 뒤 다시 페어링해야 합니다. 고정 주소(이름 있는 터널)는 이 문제가 없습니다.

## PC 동기화 (#223)

공유 폴더 없이 PC끼리 직접 사용량을 주고받습니다.

- **동기화 코드** = 휴대폰 QR과 같은 일회용 링크(5분·1회용). PC A의 설정 → 연결 → "이 PC의 동기화 코드 복사"(또는 휴대폰 연결 창의 같은 버튼) → PC B의 설정 → 연결에 붙여 넣기 → B가 `POST /api/v1/pair`에 `kind: "pc"`로 페어링하고 토큰을 DPAPI로 감싸 `peers.json`에 저장합니다.
- **연결**: B → A `GET /api/v1/sync` WebSocket(Bearer). B가 여는 쪽이라 A만 B에서 닿으면 됩니다(B의 포트·방화벽은 필요 없음). 경로는 LAN(TLS 핀) → Tailscale → Cloudflare(공인 인증서) 순.
- **프레임**: 양쪽 모두 `{schema: 1, kind: "sync", fromPcId, fromPcName, snapshots: UsageSyncSnapshot[]}`를 연결 직후, 표가 바뀔 때, 변화가 없으면 60초마다 보냅니다. 받은 쪽은 `fromPcName`으로 목록 이름(연결한 PC의 `peers.json`, 연결해 온 PC의 기기 항목)을 갱신합니다(#271). `snapshots`는 공유 폴더 동기화 파일과 **같은 형식·같은 계정 해시**라, 받은 쪽은 기존 선택 규칙(`SelectQuotaCandidates`·`MergeLocalTotals`)을 그대로 씁니다.
- **가십**: 각 PC는 (원래 PC, provider)별 최신 스냅샷 표를 갖고, 받은 것 중 더 새로운 것만 반영하며, 바뀌면 모든 연결로 다시 보냅니다. 그래서 B·C가 A에만 연결해도 B와 C가 서로의 값을 갖습니다. 자기 원본 값은 다른 PC를 거쳐 돌아와도 받지 않고, 24시간 넘은 관측·5분 넘는 미래 시각은 버립니다.
- **계정 별명(#313)**: Claude 스냅샷에는 선택 필드 `accountAlias: {keyHash, alias, updatedAtUtc}` 가 붙습니다. `keyHash` 는 별명 키(`orgUuid|accountUuid`)의 `BuildAccountHash("claude", 키)` — 스냅샷의 `accountHash` 는 조직 단위라 팀 조직에서는 다른 사람의 스냅샷도 같이 오므로 받는 PC 는 자기 키 해시와 같을 때만 따릅니다. 더 최근 `updatedAtUtc` 가 이기고 (같으면 문자열 순서), `alias` 가 빈 문자열이면 지운 것입니다. 별명 기록이 없는 PC 는 필드를 싣지 않습니다(예전 PC 와 같은 모양 — 예전 PC 는 이 필드를 무시). 따른 별명은 그 PC 설정에 저장되고 그 PC 의 스냅샷으로 다시 나갑니다. 공유 폴더 동기화도 같은 스냅샷입니다.
- **Claude Code가 없는 PC**: 계정 키(orgUuid)가 없으면 그룹에서 할당량을 가장 최근에 관측한 Claude 계정을 대신 보여 줍니다.
- **해제**: A의 연결 탭(또는 휴대폰 연결 창)에서 B를 해제하면 다음 전송 전에 1008 `revoked`로 끊기고, B는 다시 연결하지 않습니다. 반대로 B가 연결 탭에서 A를 지우면 A에 `DELETE /api/v1/pair`를 보내 A의 목록에서도 B가 빠집니다(#285, A가 꺼져 있거나 옛 버전이면 A에 남음).
- **한계**: PC끼리 같은 LAN·Tailscale로 닿거나, A가 Cloudflare Tunnel을 켜 두어야 합니다. A가 Quick Tunnel만 쓰면 A의 앱이 다시 시작될 때 주소가 바뀌어 B가 끊깁니다(경로 갱신 푸시는 휴대폰만 받음) — 이때는 새 코드로 다시 연결하거나, A에 고정 주소(이름 있는 터널)를 쓰세요. 그 밖의 경우 기존 공유 폴더 동기화를 함께 쓸 수 있습니다 — 두 경로의 값은 한 목록으로 합쳐지고, 같은 PC가 두 경로로 들어오면 더 새로운 하나만 씁니다.
