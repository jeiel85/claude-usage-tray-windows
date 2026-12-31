# Changelog

모든 주요 변경 사항을 이 파일에 기록합니다.
[Keep a Changelog](https://keepachangelog.com/ko/1.0.0/) 형식을 따릅니다.

## [1.84.1] - 2027-01-01

<!-- ko -->
휴대폰 앱의 알림 목록을 고친 버전입니다. PC 앱은 버전 번호만 바뀝니다 (#409).

### 수정
- **휴대폰**: 알림 목록에서 작년에 받은 알림에 PC 이름이 보이지 않던 문제를 고쳤습니다. 날짜에 붙던 연도를 빼고, 글꼴을 크게 쓰거나 이름이 길어 한 줄에 들어가지 않으면 시각을 다음 줄에 보여 줍니다.
- **휴대폰**: 연말에 내년 초의 초기화 시각이 연도까지 붙어 길어지던 것도 함께 고쳤습니다.
<!-- /ko -->

<!-- en -->
Fixes the notification list in the phone app. On the PC only the version number changes (#409).

### Fixed
- **Phone**: Alerts received last year did not show the PC's name in the notification list. The year is no longer added to the date, and when a large font or a long name does not fit on one line, the time moves to the next line.
- **Phone**: Late in December, reset times in early January no longer include the year either.
<!-- /en -->

## [1.84.0] - 2026-12-31

<!-- ko -->
PC 와 휴대폰 앱의 화면을 "게이지가 주인공"이라는 기준으로 다시 만들었습니다. 기능과 설정값은 그대로입니다 (#403).

### 변경
- **팝업**: 고른 서비스의 사용량을 큰 숫자와 굵은 막대로 보여 주고, 그 아래에 "시간보다 13%p 여유"처럼 지금 속도를 한 문장으로 알려 줍니다. 나머지 서비스는 막대가 든 목록으로 한눈에 비교하고, 누르면 위쪽에 펼쳐집니다.
- 시간보다 앞서 쓴 부분은 막대에서 노랑으로 표시됩니다. Claude 에만 있던 표시가 모든 서비스에 적용됩니다.
- **설정 창**: 왼쪽 메뉴와 넓은 화면으로 바꾸고, 항목마다 설명을 붙였습니다.
- **트레이**: 아이콘이 둥근 게이지로 바뀌고, 우클릭 메뉴가 어두운 화면과 앱 언어를 따릅니다.
- **대화상자**: 업데이트·확인·Console 비용·휴대폰 연결 창의 모양을 맞췄습니다.
- **휴대폰**: 계정 카드마다 첫 사용량을 크게 보여 주고 PC 와 같은 속도 문장을 붙였습니다. 막대는 70%·90%에서 색이 바뀌는 대신 PC 처럼 시간보다 앞선 부분만 노랑이고, 90%부터는 숫자가 빨강입니다.
- 서비스 표식을 두 글자(Cl·Cx·Oc·Ds·Ag)로 바꿔 Claude 와 Codex 가 구분됩니다.
<!-- /ko -->

<!-- en -->
The PC and phone screens have been rebuilt around the gauges. Features and saved settings are unchanged (#403).

### Changed
- **Popup**: The selected service shows its usage as a large number and a thick bar, with one sentence about your pace, such as "13 pts under pace". The other services are listed with their own bars; click one to open it at the top.
- The part of a bar that is ahead of time is now yellow for every service, not only Claude.
- **Settings**: A menu on the left, a wider window, and a short description for each option.
- **Tray**: The icon is now a round gauge, and the right-click menu is dark and follows the app language.
- **Dialogs**: The update, confirmation, Console cost and phone connection windows now share one look.
- **Phone**: Each account card shows its first limit large, with the same pace sentence as the PC. Instead of changing colour at 70% and 90%, bars turn yellow only where usage is ahead of time, and the number turns red from 90%.
- Service marks now use two letters (Cl, Cx, Oc, Ds, Ag), so Claude and Codex are easy to tell apart.
<!-- /en -->

## [1.83.0] - 2026-12-22

<!-- ko -->
PC 팝업·설정 창과 휴대폰 앱의 디자인을 새로 맞췄습니다. 화면 틀은 무채색으로 바꾸고, 색은 서비스 표시·게이지 막대·상태에만 씁니다 (#392).

### 변경
- 제목·버튼·링크·토큰 수에 섞여 있던 보라·파랑·주황을 빼서 게이지가 먼저 보입니다. 퍼센트와 토큰 수는 모두 같은 글자색이고, Claude 크레딧 막대도 노랑 대신 Claude 색입니다.
- 창마다 달랐던 버튼 색을 통일했습니다. 주 버튼은 흰색, 나머지는 선만 있는 버튼입니다.
- 흐리게 보이던 안내 문구를 더 밝게 해 읽기 쉽습니다.
- 휴대폰 앱의 서비스 색이 PC 와 같아졌습니다(Claude 보라, OpenCode 주황). 막대는 70% 전까지 서비스 색이고, 70%부터 노랑, 90%부터 빨강입니다.

### 수정
- 설정 창에서 선택한 탭의 오른쪽 모서리가 잘려 보이던 문제를 고쳤습니다.
- OpenCode 안내 문구가 길면 끝이 잘리던 문제를 고쳤습니다.
<!-- /ko -->

<!-- en -->
The PC popup, settings windows and phone app have a new, shared design. The frame is now neutral, and colour is used only for service marks, gauge bars and status (#392).

### Changed
- Purple, blue and orange are gone from titles, buttons, links and token counts, so the gauges stand out. Percentages and token counts all use the same text colour, and the Claude credit bars are in the Claude colour instead of yellow.
- Buttons now look the same in every window: the main button is white and the others are outlined.
- Dim notes are brighter and easier to read.
- Service colours in the phone app now match the PC (Claude violet, OpenCode orange). Bars use the service colour up to 70%, then yellow from 70% and red from 90%.

### Fixed
- The right corners of the selected tab in Settings were cut off.
- Long OpenCode notes were cut off at the end.
<!-- /en -->

## [1.82.0] - 2026-12-22

<!-- ko -->
설치 파일이 생겼습니다. 지금 쓰는 분은 그대로 두어도 업데이트를 계속 받고, 원하면 설치 파일로 옮길 수 있습니다 (#390).

### 추가
- 설치 파일 `ClaudeUsageTray-Setup.exe`: 관리자 권한 없이 본인 전용 위치에 설치하고, 시작 메뉴에 넣고, Windows 앱 목록에서 제거할 수 있습니다. Windows 시작 시 자동 실행은 설치할 때 고릅니다.
- .NET 런타임이 없는 PC 에서는 설치할 때 알려 줍니다. 전에는 앱이 켜지지 않는 이유를 알기 어려웠습니다.
- 다른 폴더에서 exe 만 받아 쓰던 분이 설치하면 자동 실행이 새 위치로 바뀌고, 설정과 사용 기록은 그대로 이어집니다. 휴대폰 연결용 방화벽 규칙은 다시 추가해야 해서 앱이 한 번 알려 줍니다.

### 수정
- Claude Code 를 쓰지 않아 `~/.claude` 폴더가 없는 PC 에서 설정이 저장되지 않던 문제를 고쳤습니다.

### 변경
- 앱이 .NET 10 에서도 실행됩니다. .NET 9 는 2026-11-10 에 지원이 끝났으니 [.NET Desktop Runtime 10](https://dotnet.microsoft.com/download/dotnet/10.0/runtime)(x64)을 권합니다.
<!-- /ko -->

<!-- en -->
There is now an installer. If you already use the app you can leave it as it is and keep getting updates, or move to the installer whenever you like (#390).

### Added
- An installer, `ClaudeUsageTray-Setup.exe`: it installs without admin rights to a folder only you can change, adds a Start menu entry, and can be removed from the Windows app list. You choose during setup whether the app starts with Windows.
- The installer tells you when the .NET runtime is missing. Before, the app just did not start and it was hard to tell why.
- If you had been running the plain exe from another folder, installing moves the start-with-Windows entry to the new location and keeps your settings and history. The phone connection's firewall rules have to be added again, so the app reminds you once.

### Fixed
- Settings were not saved on PCs without a `~/.claude` folder, such as those without Claude Code.

### Changed
- The app also runs on .NET 10. Support for .NET 9 ended on 2026-11-10, so [.NET Desktop Runtime 10](https://dotnet.microsoft.com/download/dotnet/10.0/runtime) (x64) is recommended.
<!-- /en -->

## [1.81.3] - 2026-12-22

<!-- ko -->
이 PC 의 다른 계정이 앱 파일을 바꿔치기할 수 있던 틈을 막은 보안 버전입니다. 업데이트를 권합니다 (#388).

### 보안
- 앱이 불러오는 DLL(SQLite·WebView2)을 임시 폴더(`%TEMP%`) 대신 본인만 쓸 수 있는 폴더에 두고, 실행할 때마다 내용이 맞는지 확인합니다. 코드 샌드박스 같은 도구가 임시 폴더를 다른 계정에 열어 둔 PC 에서는 그 계정이 DLL 을 바꿔 내 권한으로 실행시킬 수 있었습니다.
- 업데이트 파일과 교체 스크립트도 본인 전용 폴더에서 처리해, 서명을 확인한 뒤에 바뀔 수 없습니다.
- 업데이트한 exe 가 임시 폴더의 권한을 달고 설치되던 문제를 고쳤습니다. 이미 그렇게 설치된 exe 의 권한은 이 버전이 처음 실행될 때 스스로 바로잡습니다.
<!-- /ko -->

<!-- en -->
A security release: it closes a gap that let another account on the same PC replace files this app runs. Updating is recommended (#388).

### Security
- The DLLs the app loads (SQLite, WebView2) now live in a folder only you can write to instead of `%TEMP%`, and their contents are checked at every start. On PCs where a tool such as a code sandbox opens the temp folder to other accounts, those accounts could have replaced a DLL and had it run as you.
- Update files and the script that installs them are handled in that private folder too, so they cannot be changed after the signature check.
- An updated exe no longer keeps the temp folder's permissions. If yours already has them, this version corrects them the first time it runs.
<!-- /en -->

## [1.81.2] - 2026-12-22

<!-- ko -->
보안을 강화한 버전입니다. 낯선 네트워크에서 연결 정보가 새거나, 이 앱을 거쳐 PC 에 접근하는 길을 더 좁혔습니다. 업데이트를 권합니다 (#386).

### 보안
- **PC 동기화·휴대폰 연결의 토큰 보호**: Tailscale 이 꺼져 있거나 상대가 내 Tailscale 네트워크에 없으면 연결 토큰이 지금 붙은 Wi-Fi 로 암호화되지 않은 채 나갈 수 있었습니다. 이제 Tailscale 로만 나가고, 아니면 연결하지 않습니다. 네트워크가 정한 프록시도 쓰지 않습니다.
- PC 동기화 코드로 연결할 때 답한 PC 가 코드의 PC 인지 확인하고, 연결을 해제한 PC 가 보내는 값은 바로 버립니다.
- 앱 안의 로그인 창(Claude Console·OpenCode)에서 파일 다운로드·다른 프로그램 실행·위치 등 권한 요청·https 가 아닌 페이지를 막습니다.
- 알려진 취약점(GHSA-2m69-gcr7-jv3q)이 있는 SQLite 구성 요소를 새 버전으로 바꿨습니다.
- 자동 업데이트는 정확히 x.y.z 형식의 버전만 받고, 푸시 알림 주소 검사는 IPv6 안에 숨긴 사설 주소도 거릅니다.

### 문서
- 설치 폴더는 본인만 쓸 수 있는 곳이어야 한다는 안내와 확인 방법을 README 에 넣었습니다.
<!-- /ko -->

<!-- en -->
A security release: it narrows the ways a hostile network could capture connection details or reach your PC through this app. Updating is recommended (#386).

### Security
- **Connection tokens for PC sync and the phone app**: when Tailscale was off, or the other PC was not in your tailnet, the token could leave unencrypted over whatever Wi-Fi you were on. These connections now go out over Tailscale only, or not at all, and never through a proxy chosen by the network.
- Joining with a PC sync code now checks that the PC that answers is the one in the code, and data from a PC you have unlinked is dropped right away.
- The in-app sign-in windows (Claude Console, OpenCode) block downloads, launching other programs, permission requests such as location, and pages that are not https.
- Updated the bundled SQLite component, which had a known vulnerability (GHSA-2m69-gcr7-jv3q).
- Automatic updates accept only exact x.y.z versions, and the push address check also catches private addresses hidden inside IPv6.

### Documentation
- The README now explains that the install folder should be writable only by you, and how to check.
<!-- /en -->

## [1.81.1] - 2026-12-22

<!-- ko -->
Claude API 가 잠시 막혔다 풀린 뒤 사용량이 드물게만 갱신되던 문제를 고쳤습니다.

### 수정
- **막힘이 풀려도 쿨다운이 반복되던 문제**: Claude API 가 429(요청 제한)나 403(권한 오류)을 한 번 돌려주면, 그 뒤 조회가 성공해도 쿨다운이 매번 다시 걸렸습니다. 403 이었다면 앱을 다시 켤 때까지 90분에 한 번만 갱신됐습니다. 이제 성공하면 바로 평소 간격으로 돌아갑니다.
- 구독 결제 실패 등으로 받은 403("currently not allowed")은 고정 90분 대신 5분부터 시작해 10·20·30분으로 늘려 다시 확인합니다. 결제를 고치면 더 빨리 돌아옵니다 (#375).
- 5시간 창이 끝나 게이지가 0% 인데 "추가 사용 소진" 문구가 남을 수 있던 문제를 고쳤습니다 (#375).
- 다중 모니터에서 API 키별 비용 창이 옆 화면에 걸치지 않고 팝업과 같은 화면에 열립니다 (#384).

### 개선
- API 키별 비용: 키가 많아 응답이 나뉘어도 끝까지 읽어 합칩니다. 다 읽지 못하면 합계가 적을 수 있다고 알리고, Console 의 조회 방식이 바뀐 경우를 로그아웃과 구분해 안내합니다 (#384).
- v1.80.0 에서 없앤 Cloudflare Tunnel 설정(저장된 터널 토큰 포함)을 설정 파일과 백업에서 바로 지웁니다 (#381).
- 휴대폰 앱: Cloudflare Tunnel 로만 연결했던 PC 에 다시 연결하는 방법을 안내합니다 (#381).
- Claude API 가 막힌 시각·이유와 풀린 시각을 진단 로그에 남깁니다(상태 코드만, #375).
<!-- /ko -->

<!-- en -->
Fixes usage updating only rarely after the Claude API had briefly refused requests.

### Fixed
- **Cooldown that kept coming back**: after a single 429 (rate limit) or 403 (permission error) from the Claude API, every later successful check started the cooldown again. After a 403, usage updated only once every 90 minutes until the app was restarted. A successful check now returns to the normal interval right away.
- A 403 "currently not allowed" (for example after a failed subscription payment) is checked again after 5, then 10, 20 and 30 minutes instead of a fixed 90, so usage comes back sooner once the payment is fixed (#375).
- "Extra usage exhausted" could stay on screen after the 5-hour window had ended and the gauge was back at 0% (#375).
- With several monitors, the API cost window opens on the same screen as the popup instead of straddling the next one (#384).

### Improved
- API cost per key: all pages are read and added up when there are many keys. If some could not be read, the window says the total may be low, and a change in how Console serves costs is told apart from being signed out (#384).
- Settings of the Cloudflare Tunnel path removed in v1.80.0, including the stored tunnel token, are now deleted from the settings file and its backup right away (#381).
- Phone app: a PC that was connected only through Cloudflare Tunnel now explains how to connect again (#381).
- The diagnostic log records when and why the Claude API was blocked and when it recovered (status codes only, #375).
<!-- /en -->
## [1.81.0] - 2026-12-10

<!-- ko -->
Console 크레딧 줄을 누르면 API 키별 이번 달 비용을 볼 수 있습니다.

### 추가
- **API 키별 이번 달 비용 창**: 팝업의 "Console 크레딧" 줄을 누르면 Console 키 목록의 '비용' 칸과 같은 이번 달(UTC 월초부터) API 키별 비용·요청 수·비율과 합계, 집계 시각을 보여 줍니다. "Console 에서 보기" 로 웹 비용 화면을 열 수 있습니다 (#382).
- 이 값은 크레딧 사용 내역이 아닙니다. 크레딧 지급 이후 키별 비용 합계와 실제로 크레딧에서 빠진 금액이 맞지 않아, 크레딧 막대는 키별로 나누지 않고 그대로 둡니다. 최근 사용은 몇 시간 늦게 반영됩니다.
<!-- /ko -->

<!-- en -->
Click the Console credits row to see this month's cost per API key.

### Added
- **API cost per key this month**: clicking "Console credits" in the popup opens a window with this month's (since the 1st, UTC) cost, request count and share per API key — the same numbers as the Cost column in the Console key list — plus the total and when Console last aggregated them. "Open in Console" opens the cost page (#382).
- These are costs, not a breakdown of the credit. The per-key total since the credit was granted did not match what was deducted from the credit, so the credit bar is not split by key. Recent usage can take a few hours to appear.
<!-- /en -->
## [1.80.0] - 2026-12-08

<!-- ko -->
밖에서 휴대폰·다른 PC와 연결하는 경로를 Tailscale 하나로 정리했습니다. Cloudflare Tunnel 경로를 없앴습니다.

### 변경
- **Cloudflare Tunnel 경로 제거**: 설정 → 연결의 "밖에서도 연결 (Cloudflare Tunnel)"을 없앴습니다. 터널 주소를 아는 누구나 PC의 페어링 주소에 닿을 수 있었고, 통신이 Cloudflare 서버에서 한 번 풀려(사용량·연결 토큰 포함) 지나갔으며, 기본 임시 주소는 PC 앱을 다시 켤 때마다 바뀌었습니다. 이제 집 밖에서는 PC와 휴대폰(또는 두 PC) 모두 Tailscale을 켜 두면 연결됩니다. 같은 Wi-Fi 연결과 휴대폰 알림은 그대로입니다 (#379).
- 터널로만 밖에서 보던 휴대폰은 Tailscale을 켜면 다시 붙습니다. 처음 연결할 때 PC의 Tailscale이 켜져 있었다면 다시 연결(QR)하지 않아도 되고, 휴대폰 알림이 켜져 있으면 PC가 새 버전으로 시작할 때 현재 경로를 휴대폰에 보내 줍니다.
- 설정 파일에 남아 있던 터널 설정(암호화된 토큰 포함)은 지웁니다. 같은 Wi-Fi·Tailscale을 모두 끄고 터널만 쓰던 PC는 휴대폰 연결이 꺼지지 않도록 Tailscale을 켭니다.
- 휴대폰 앱: 연결 안내·연결 실패·개인정보 문구에서 Cloudflare를 뺐습니다. 옛 PC가 보내는 터널 경로는 건너뜁니다.
<!-- /ko -->

<!-- en -->
Connecting from outside home now goes through Tailscale only; the Cloudflare Tunnel path is gone.

### Changed
- **Cloudflare Tunnel path removed**: "Connect from anywhere (Cloudflare Tunnel)" under Settings → Connect is gone. Anyone who knew the tunnel address could reach the PC's pairing endpoint, traffic (usage and connection tokens included) was decrypted once on Cloudflare's servers, and the default temporary address changed every time the PC app restarted. To connect from outside, turn on Tailscale on both the PC and the phone (or both PCs). Same-Wi-Fi connections and phone alerts are unchanged (#379).
- A phone that only reached the PC through the tunnel reconnects once Tailscale is on. If the PC had Tailscale on when you paired, no new QR scan is needed, and with phone alerts on the PC sends its current paths to the phone when the new version starts.
- Leftover tunnel settings (including the encrypted token) are removed from the settings file. A PC that had Wi-Fi/LAN and Tailscale both off and relied on the tunnel gets Tailscale turned on so the phone link doesn't silently switch off.
- Phone app: Cloudflare is dropped from the pairing hint, connection error and privacy text. Tunnel paths sent by older PCs are skipped.
<!-- /en -->

## [1.79.2] - 2026-12-07

<!-- ko -->
앱 아이콘을 새로 그렸습니다(PC·휴대폰).

### 개선
- **새 앱 아이콘**: 막대 셋이던 아이콘을 보라색 사용량 다이얼과 호박색 바늘로 다시 그렸습니다(디자인: Codex). PC 실행 파일·바로 가기 아이콘은 작은 크기(16·32px)에서도 알아보도록 단순판을 따로 두었고, 휴대폰은 원·둥근 사각 등 런처 모양 어디서나 잘리지 않으며 Android 13 이상의 테마 아이콘(단색)도 지원합니다. 트레이의 사용량 게이지 아이콘은 그대로입니다 (#374).
<!-- /ko -->

<!-- en -->
New app icon (PC and phone).

### Improved
- **New app icon**: the three-bar icon is redrawn as a violet usage dial with an amber pointer (design: Codex). The PC executable and shortcut icon has a simplified version that stays readable at 16 and 32 px; on the phone it fits every launcher mask (circle, rounded square…) and supports Android 13+ themed (monochrome) icons. The tray usage-gauge icon is unchanged (#374).
<!-- /en -->

## [1.79.1] - 2026-12-07

<!-- ko -->
Claude 5시간 게이지가 초기화 뒤에도 지난 창의 %에 멈춰 있던 문제를 고쳤습니다.

### 수정
- 사용량 조회가 막혀(구독 결제 실패 등으로 403) 마지막으로 받은 값을 보이는 동안 5시간·7일 창의 초기화 시각이 지나면, 끝난 창의 사용률(예: 50%)이 그대로 남던 문제 — 이제 새 값을 받기 전까지 0% 로 내리고 초기화 시각을 비웁니다(Codex 와 같은 규칙) (#372).
- 팝업·트레이 메뉴의 새로고침이 403 권한 오류 뒤 90분 대기를 건너뛰지 못해, 결제를 고친 뒤 눌러도 바뀌지 않던 문제 — 이제 바로 다시 확인합니다. 429 대기 시간은 그대로 지킵니다 (#372).
- 403 이 처음 보인 시각을 모를 때 히스토리 첫날로 잡아 "90일째 지속" 이라고 하던 문제 — 이 계정이 마지막으로 성공한 시각보다 이르게 잡지 않습니다. 안내 문구에 구독 결제 상태도 원인 후보로 넣었습니다 (#372).
<!-- /ko -->

<!-- en -->
Fixed the Claude 5-hour gauge staying at the previous window's percentage after it reset.

### Fixed
- While usage could not be fetched (403, e.g. after a failed subscription payment) and the last received values were shown, a 5-hour or 7-day window whose reset time had passed kept its old percentage (e.g. 50%). It now drops to 0% with no reset time until new values arrive, the same rule Codex uses (#372).
- Refresh in the popup and tray menu could not skip the 90-minute wait after a 403 permission error, so pressing it after fixing the payment changed nothing. It now checks again right away; the 429 wait is still honored (#372).
- When the first 403 time was unknown it was estimated from the first history day, showing "inactive for 90 days". It is never earlier than this account's last successful fetch, and the notice now also names the subscription payment as a possible cause (#372).
<!-- /en -->

## [1.79.0] - 2026-12-06

<!-- ko -->
남은 개선 항목 정리 — 응답 형식 변화에 견디는 파싱, Codex 오류 표시, 크레딧 시각.

### 개선
- **형식 변화에 견딤**: Claude 사용량 응답·세션 로그, Codex 응답·로그, Antigravity 토큰 갱신, Console 크레딧, OpenCode DB 에서 필드 하나의 형식이 바뀌어도(null·문자열·범위 밖 시각) 그 필드만 건너뛰고 나머지 값은 그대로 보입니다. 예전에는 응답 전체나 로그 줄 전체가 버려졌습니다 (#86).
- 읽지 못해 건너뛴 로그 줄은 개수와 첫 사유를 진단 로그에 한 번만 남깁니다 (#86).
- **크레딧 시각**: 사용량 조회가 실패해 직전 값을 이어 보내는 PC 의 크레딧은, 이어 받은 사용량의 옛 시각 대신 크레딧을 읽은 시각으로 비교합니다. 여러 PC 가 같은 계정의 Codex·Console 크레딧을 읽을 때 더 오래된 잔액이 골라지지 않습니다(PC·휴대폰, 휴대폰 프로토콜 선택 필드 `creditsObservedAtUtc`).

### 수정
- Codex 사용량을 읽지 못하면(세션 폴더 없음·읽기 오류) 팝업이 "사용 기록 없음" 처럼 보이던 문제 — 이제 Codex 섹션에 실패 이유가 빨간 줄로 나옵니다 (#86).
- Claude 세션 로그의 토큰 값 하나가 비어 있으면 그 줄의 입력 토큰만 합계에 남아 세션·시간대별 합계가 어긋나던 문제 (#86).
<!-- /ko -->

<!-- en -->
Remaining follow-ups — parsing that survives format changes, Codex error display, credit read time.

### Improved
- **Survives format changes**: when one field changes type (null, string, out-of-range time) in the Claude usage response or session logs, Codex responses or logs, Antigravity token refresh, Console credits or the OpenCode DB, only that field is skipped and every other value still shows. Previously the whole response or log line was dropped (#86).
- Log lines that could not be read are counted and logged once to the diagnostic log with the first reason (#86).
- **Credit time**: a PC that keeps its previous usage after a failed read now compares its credits by when it read them, not by the older usage time. With several PCs reading the same account's Codex or Console credits, an older balance is no longer picked (PC and phone; optional phone protocol field `creditsObservedAtUtc`).

### Fixed
- When Codex usage could not be read (no sessions folder, read error) the popup looked like "no usage" — the Codex section now shows the reason in red (#86).
- An empty token value in a Claude session log left only that line's input tokens in the totals, so session and hourly totals disagreed (#86).
<!-- /en -->

## [1.78.0] - 2026-12-06

<!-- ko -->
하드닝 이슈 일괄 대응 — 열려 있던 하드닝 후보 28건의 항목을 모두 확인해 고치거나 근거와 함께 정리했습니다.

### 추가
- 설정 > 트레이에 **OpenCode 사용량 연결·다시 로그인·연결 해제** 줄을 추가했습니다(계정 전환용) (#118).
- 세션 목록에서 잘린 세션을 "+N개 더" 툴팁으로 볼 수 있고, 툴팁에서 **세션 제목을 숨기는 설정**이 생겼습니다 (#145).
- 휴대폰 설정 > 화면에 막대 위 흰 시간 마커가 무엇인지 설명을 넣었고, TalkBack 이 게이지를 "42% 사용, 기간의 60% 지남" 처럼 읽습니다 (#272).

### 개선
- **업데이트**: 자리를 비운 사이에 새 버전이 나오면 자동 설치 카운트다운이 뜹니다. 대화상자를 건드리면 카운트다운이 멈추고, 다운로드 중에도 취소할 수 있습니다. 다른 버전으로 바꿔도 이 버전이 모르는 설정이 지워지지 않습니다 (#89 #97).
- **알림**: 사용 제한 알림에 풀리는 시각이 나옵니다. 휴대폰 알림의 초기화 시각은 휴대폰 시간대로 표시하고, 같은 창의 50→75→90% 알림은 쌓이지 않고 한 줄로 바뀝니다(늦게 도착한 낮은 단계 알림은 알림센터에만 남깁니다) (#265).
- 앱을 다시 켠 직후 API 가 막혀 있어도 마지막 Claude 사용량이 보이고, 복사해 온 세션 기록도 오늘 사용량에 셉니다. Claude 요금제를 바꾸면 다시 로그인하지 않아도 배지가 따라 바뀝니다 (#99 #149).
- 설정 창·휴대폰 연결 창이 낮은 화면에서도 작업 영역 안에 들어오고(QR 이 스크롤 없이 보임), 슬라이더를 끄는 동안 저장이 반복되지 않습니다 (#97 #253).
- **동기화**: 바뀐 것 없는 빈 스냅샷은 덜 쓰고, Codex·Antigravity 계정 식별자로 다른 계정 값이 섞이지 않게 하며, 시간대가 다른 PC 의 값도 읽고, 공급자별 동기화 실패를 상태 줄에 보입니다. 다른 PC 에서 받은 Claude 추가 사용 문구가 이 PC 언어를 따릅니다 (#113 #158 #344 #353).
- **Console 크레딧**: 새로 읽으면 휴대폰에 바로 반영하고, 일시 실패에도 마지막 값을 유지합니다. 응답 형식이 바뀌면 설정에 안내하고, 기간이 섞인 시간선은 숨깁니다. 팝업에서 다시 연결이 실패하면 이유를 보이고, 로그인 창이 떠 있는 동안 팝업이 닫히지 않습니다 (#356 #361).
- OpenCode 로컬 DB 형식이 바뀌면 "오늘 사용 없음" 대신 형식 변화 안내를 보입니다 (#115).
- 휴대폰이 OpenCode·Antigravity 시간선 길이를 PC 가 보낸 값으로 그립니다(예전 PC 는 지금처럼 추론) (#272).
- 휴대폰 앱이 앞으로 PC 가 낼 더 작은 페어링 QR(가장 촘촘한 경우 QR 버전 23 → 15)을 미리 읽습니다. PC 는 옛 휴대폰 앱을 위해 아직 지금 QR 을 냅니다 (#253).
- 휴대폰 앱: 글자 대비를 높였고, 큰 글꼴이나 긴 금액에서 이름·칩·글자가 잘리던 곳을 고쳤습니다. 하루 넘게 소식이 없는 PC 의 크레딧은 카드에 표시하지 않습니다 (#246 #363 #367).
- 휴대폰 자동 업데이트: 앱을 보고 있어 미뤄진 설치는 앱을 닫을 때 다시 시도하고, 남은 설치 세션을 정리하며, 마지막 자동 설치 결과를 설정에 보여 줍니다 (#283).
- 휴대폰 앱 빌드를 Android Gradle Plugin 8.13 으로 올려 API 36 을 공식 지원하는 조합으로 빌드하고, Play 번들에 네이티브 디버그 기호를 넣도록 설정했습니다(지금 들어 있는 라이브러리는 기호 없이 배포돼 실을 기호가 없습니다). 릴리스 워크플로가 Play 번들의 패키지명·targetSdk·권한을 검사합니다 (#280).

### 수정
- 사내 프록시를 쓰는 PC 에서 휴대폰 푸시 발송이 막히던 문제를 고쳤습니다. 사설망 푸시 서버(자체 호스팅 ntfy 등)는 여전히 거부하지만, 휴대폰 알림 설정에 그 이유가 보입니다 (#344).
- 늦게 도착한 알림이 바뀐 PC 이름을 예전 이름으로 되돌리지 않습니다 (#274).
- Play 스토어가 없는 기기에서 휴대폰 '지금 확인' 이 "잠시 뒤 다시" 를 반복하지 않습니다 (#250 #288).
- 휴대폰 앱의 PC 권장 버전을 1.76.1 로 올렸습니다(그보다 옛 PC 에는 업데이트 안내가 뜹니다).
<!-- /ko -->

<!-- en -->
Hardening sweep — every item of the 28 open hardening-candidate issues was checked and either fixed or closed with its reason.

### Added
- Settings > Tray has an **OpenCode usage connect / sign in again / disconnect** row, for switching accounts (#118).
- Sessions cut from the list show in a "+N more" tooltip, and a new setting **hides session titles** in tooltips (#145).
- Phone Settings > Display explains the white time marker on the bars, and TalkBack reads a gauge as "42% used, 60% of the period elapsed" (#272).

### Improved
- **Updates**: a new version found while you are away opens the auto-install countdown. Touching the dialog stops the countdown, and a download can be cancelled. Switching to another version no longer drops settings that version does not know (#89 #97).
- **Alerts**: rate-limit alerts say when the limit lifts. Phone alerts show reset times in the phone's time zone, and the 50→75→90% alerts of one window replace each other instead of piling up (a late, older one goes to the notification center only) (#265).
- The last Claude usage shows right after a restart even while the API is blocked, and copied-in session logs count toward today. The plan badge follows a Claude plan change without signing in again (#99 #149).
- The settings and phone-connect windows fit short screens (the QR shows without scrolling), and dragging a slider no longer saves on every step (#97 #253).
- **Sync**: unchanged empty snapshots are written less often, Codex and Antigravity account ids keep other accounts' values apart, PCs in other time zones are read, and per-provider sync failures show in the status line. Claude extra-usage text received from another PC follows this PC's language (#113 #158 #344 #353).
- **Console credits**: a fresh read reaches the phone right away and the last value survives a temporary failure. A changed response format is reported in settings, and a timeline mixing periods is hidden. A failed reconnect from the popup says why, and the popup stays open while the sign-in window is up (#356 #361).
- A changed OpenCode local database format shows a notice instead of "no usage today" (#115).
- The phone draws OpenCode and Antigravity timelines with the window lengths the PC sends (older PCs: inferred as before) (#272).
- The phone app already reads the smaller pairing QR a later PC will show (densest case: QR version 23 → 15). PCs keep showing today's QR for older phone apps (#253).
- Phone app: higher text contrast, and names, chips and text no longer clip with large fonts or long amounts. Credits from a PC silent for over a day are not shown (#246 #363 #367).
- Phone auto-update: an install postponed because the app was on screen retries when you leave it, leftover install sessions are cleaned up, and settings show the last auto-install result (#283).
- The phone app builds with Android Gradle Plugin 8.13, a combination that officially supports API 36, and the Play bundle is set to carry native debug symbols (the only native library today ships without them, so there are none to include yet). The release workflow checks the Play bundle's package, targetSdk and permissions (#280).

### Fixed
- Phone push from a PC behind a corporate proxy no longer fails. Push servers on a private network (self-hosted ntfy and the like) are still refused, and the phone's alert settings now say why (#344).
- A late alert no longer turns a renamed PC back to its old name (#274).
- On devices without the Play Store, the phone's "Check now" no longer keeps saying "try again later" (#250 #288).
- The phone app's recommended PC version is now 1.76.1 (older PCs get an update notice).
<!-- /en -->

## [1.77.0] - 2026-12-05

<!-- ko -->
### 추가
- **휴대폰 앱에 크레딧 표시 (#365)**: PC 팝업에만 보이던 크레딧을 휴대폰 계정 카드에도 보입니다.
  - Claude 카드: **Console 크레딧**(Max 의 "API credit" 같은 Console 프로모션 크레딧) — 남은 금액 / 지급액, 만료일, 쓴 비율 막대와 지급일→만료일 시간선. Console 을 연결한 PC 가 있어야 보입니다.
  - Codex 카드: **Codex 크레딧** 잔액(또는 무제한).
  - 같은 계정의 PC 가 여럿이면 크레딧은 그 값을 보낸 PC 중 가장 최근 것을 씁니다(사용량 막대를 보낸 PC 와 달라도 됩니다). 문구는 휴대폰 언어로 표시합니다.
  - PC 와 휴대폰 앱이 모두 이 버전이어야 보입니다. PC 설정의 크레딧 줄 숨김은 PC 화면에만 적용됩니다.

### 수정
- **Claude 추가 사용이 꺼져 있어도 휴대폰·다른 PC 에 금액과 꺼진 이유가 보입니다 (#353)** — 추가 사용을 한 번이라도 켠 계정이면 PC 팝업처럼 "금액 · 꺼진 이유" 줄을 함께 보냅니다.
- 휴대폰에서 Antigravity 로그인이 만료된 PC 가 같은 계정 카드에서 갈라져 나오지 않습니다 (#363).
- 설정 '윈도우 시작 시 자동 실행' 을 'Windows 시작 시 자동 실행' 으로 고쳤고, 휴대폰 중국어 알림 분류 설명의 용어를 PC 와 맞췄습니다 (#361).
<!-- /ko -->

<!-- en -->
### Added
- **Credits on the phone app (#365)**: Credits that only the PC popup showed now appear on the phone's account cards.
  - Claude card: **Console credits** (Console promotional credits such as Max's "API credit") — remaining / granted, expiry date, a bar of the share used and a grant-to-expiry timeline. Needs a PC connected to Console.
  - Codex card: **Codex credits** balance (or unlimited).
  - With several PCs on one account, the credits come from the most recent PC that sent them (it may differ from the PC that supplied the usage bars). Text follows the phone's language.
  - Both the PC and the phone app need this version. Hiding credit rows in the PC settings affects the PC screen only.

### Fixed
- **Claude extra usage shows its amount and why it is off on the phone and other PCs even when it is disabled (#353)**, for accounts that ever enabled it — the same row as the PC popup.
- On the phone, a PC whose Antigravity sign-in expired no longer splits off from the account card (#363).
- Settings now say "Windows" instead of "윈도우" for start-up in Korean, and a Chinese notification category description on the phone uses the PC's term (#361).
<!-- /en -->

## [1.76.1] - 2026-12-02

<!-- ko -->
### 수정
- **같은 Google 계정을 쓰는 PC들의 Antigravity 카드가 휴대폰에서 한 카드로 합쳐집니다 (#362)** — PC가 휴대폰에 Antigravity 사용량을 보낼 때 계정 정보를 싣지 않아, 같은 계정이어도 PC마다 "계정을 확인할 수 없어 PC별로 표시" 카드로 따로 나왔습니다. 이제 Antigravity 로그인 정보의 Google 계정 이메일로 계정을 알아봅니다. 휴대폰에는 이메일 원문이 아니라 해시만 보냅니다. 같은 계정의 PC들이 모두 이 버전이어야 합쳐집니다.
- 일시적인 조회 실패로 휴대폰 카드에서 그 PC 가 잠깐 사라지지 않게 했고, Antigravity 에서 계정을 바꾼 직후 예전 계정의 값이 새 계정 카드에 섞이지 않게 했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Antigravity cards from PCs on the same Google account now merge into one card on the phone (#362)** — PCs sent Antigravity usage to the phone without an account, so each PC showed its own "account unknown, shown per PC" card. The app now identifies the account by the Google account email in the Antigravity sign-in data; only a hash of it is sent to the phone. All PCs on the account need this version to merge.
- A temporary fetch failure no longer drops that PC from the phone card, and switching accounts in Antigravity no longer labels the previous account's usage with the new account.
<!-- /en -->

## [1.76.0] - 2026-11-30

<!-- ko -->
### 추가
- **Console 크레딧 시간선 (#359)**: Console 크레딧 막대에 크레딧을 받은 날부터 만료일까지 지난 비율을 세로선으로 표시합니다. 막대(쓴 비율)가 선보다 앞서 있으면 만료 전에 바닥나는 속도입니다.
- **간단히 보기 시간선 (#359)**: 작업 표시줄 위에 띄우는 간단히 보기의 공급자 줄(Claude·Codex·OpenCode·DeepSeek·Antigravity) 막대에도 시간선을 표시합니다. 여러 창을 묶어 보이는 Antigravity 는 퍼센트를 낸 창(가장 많이 쓴 창)의 시간선입니다.

### 변경
- **게이지 이름 정리 (#359)**: `5시간 윈도우`·`7일 윈도우`·`주간 윈도우` 를 `5시간`·`7일`·`주간` 으로, 창 길이를 모를 때의 `단기/장기 윈도우` 를 `단기/장기 한도` 로 줄였습니다. 설정의 `5시간 윈도우 임계값` 은 `5시간 한도 임계값` 입니다. 중국어·일본어도 같은 기준으로 바꿨고 영어는 그대로입니다.
- Claude 추가 크레딧 막대는 사용량 응답에 기간·초기화 시각이 없어 시간선을 그리지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Console credit timeline (#359)**: The Console credit bar now shows a marker for how much of the time between the grant date and the expiry date has passed. If the bar (share used) is ahead of the marker, the credits will run out before they expire.
- **Compact view timeline (#359)**: The provider rows in the compact view pinned above the taskbar (Claude, Codex, OpenCode, DeepSeek, Antigravity) now show the timeline marker too. For Antigravity, which rolls several windows into one figure, the marker belongs to the window that set the figure (the most used one).

### Changed
- **Shorter gauge names (#359)**: Korean, Chinese and Japanese gauge names drop the word "window" (for example `5시간 윈도우` → `5시간`, unknown-length windows → `단기/장기 한도`). English labels are unchanged.
- The Claude extra credits bar has no timeline because the usage response carries no period or reset time.
<!-- /en -->

## [1.75.1] - 2026-11-27

<!-- ko -->
### 제거
- **ChatGPT 이미지 생성 줄 (#357)**: Codex 섹션의 `ChatGPT 이미지 생성 N회 남음` 줄을 뺐습니다. ChatGPT 가 주는 값(`conversation/init` 의 `limits_progress`)은 이미지를 실제로 만든 뒤에도 늘 요금제 최대치(Plus 120회)와 "지금부터 24시간 뒤 초기화" 였습니다. 사용량을 세지 않는 한도 값이라 표시가 틀린 정보였습니다. 이 값을 읽던 `curl.exe` 호출도 함께 없앴습니다. Codex 추가 한도(이미지 생성 이름의 한도 포함)는 그대로입니다.
<!-- /ko -->

<!-- en -->
### Removed
- **ChatGPT image generation row (#357)**: Removed the `ChatGPT image generation — N left` row from the Codex section. The value ChatGPT returns (`limits_progress` in `conversation/init`) stayed at the plan maximum (120 on Plus) with a reset "24 hours from now" even right after generating an image, so it is a limit, not remaining usage, and the row was wrong. The `curl.exe` call that read it is gone too. Codex additional limits (including image generation limits) are unchanged.
<!-- /en -->

## [1.75.0] - 2026-11-27

<!-- ko -->
### 추가
- **Claude Console 크레딧 표시 (#354)**: Max 구독에 딸린 `API credit (Max)` 같은 Console(platform.claude.com) 프로모션 크레딧을 Claude 섹션에 `$57.80 남음 / $100.00 · 12-10 만료` 와 쓴 비율 게이지로 보입니다. 이 크레딧은 claude.ai 의 추가 사용(`추가 크레딧`)과 다른 돈이고, Claude Code 로그인 토큰으로는 읽을 수 없어 설정 > 트레이 > `Console 연결` 에서 앱 전용 창으로 Console 에 한 번 로그인합니다(브라우저 쿠키는 읽지 않음). 로그인이 풀리면 팝업에 `다시 연결` 이 나타나고, 연결 해제로 앱의 Console 세션을 지울 수 있습니다.
- **크레딧 줄별 표시 선택 (#354)**: 설정 > 트레이 > 표시 옵션의 `크레딧 표시` 에서 Claude 추가 크레딧·Console 크레딧·Codex 크레딧·Antigravity AI 크레딧 줄을 하나씩 골라 숨길 수 있습니다(기본 모두 켜짐, 추가 사용 전용 모드의 주 게이지는 숨기지 않음).

### 변경
- **Antigravity AI 크레딧 0 숨김 (#354)**: 크레딧이 0 이면 줄을 보이지 않습니다. 크레딧을 산 적 없는 계정에도 늘 `0` 이 보였습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Claude Console credits (#354)**: Console (platform.claude.com) promotional credits, such as the `API credit (Max)` that comes with Max, now show in the Claude section as `$57.80 left / $100.00 · expires 12-10` with a used-share gauge. They are separate from claude.ai extra usage (`Extra credits`) and Claude Code's sign-in token cannot read them, so you sign in to Console once in an app-only window from Settings > Tray > `Connect Console` (browser cookies are not read). When the sign-in expires the popup offers `Reconnect`, and Disconnect clears the app's Console session.
- **Per-row credit display (#354)**: `Show credits` under Settings > Tray > Display options lets you hide the Claude extra credits, Console credits, Codex credits and Antigravity AI credits rows one by one (all on by default; the main gauge of extra-only mode stays).

### Changed
- **Antigravity AI credits hidden at 0 (#354)**: The row no longer shows when the balance is 0. Accounts that never bought credits always saw `0`.
<!-- /en -->

## [1.74.0] - 2026-11-27

<!-- ko -->
### 추가
- **Codex 크레딧 잔액 표시 (#351)**: Codex 상세에 `Codex 크레딧` 줄을 더했습니다. 이미 부르는 `wham/usage` 응답의 `credits.balance` 를 읽으므로 요청이 늘지 않고, 무제한 계정은 `무제한` 으로 표시합니다.
- **Claude 추가 크레딧 게이지 상시 표시 (#351)**: 추가 사용을 켠 적 있는 계정은 꺼져 있어도 `사용액 ÷ 월 한도` 게이지와 꺼진 이유(`크레딧 없음`·`한도 도달`·`꺼짐`)를 보입니다. 알림·추가 사용 전용 모드는 켜져 있을 때만 동작합니다(기존과 같음).

### 수정
- **Claude 추가 사용 금액 단위 (#351)**: `extra_usage` 의 `monthly_limit`·`used_credits` 는 통화 최소 단위(`decimal_places: 2`)인데 `2,300 크레딧` 처럼 그려졌습니다. 이제 `$0.00 / $23.00` 처럼 금액으로 표시합니다(통화 정보가 없는 옛 응답은 크레딧 개수 그대로).
- **Antigravity 구분선 두 줄 (#351)**: 0% 주간 막대의 빈 트랙 바로 아래에 크레딧 구분선이 있어 선이 두 줄로 보였습니다. 크레딧 줄 위 구분선을 빼고 여백으로만 나눕니다.
<!-- /ko -->

<!-- en -->
### Added
- **Codex credit balance (#351)**: Added a `Codex credits` row to the Codex details, read from `credits.balance` in the existing `wham/usage` response (no extra request). Unlimited accounts show `Unlimited`.
- **Claude extra credits gauge always visible (#351)**: Accounts that have ever enabled extra usage now see a `spent ÷ monthly limit` gauge and the reason it is off (`No credits`, `Limit reached`, `Off`) even while disabled. Alerts and extra-only mode still run only when it is enabled.

### Fixed
- **Claude extra usage amount units (#351)**: `monthly_limit`/`used_credits` in `extra_usage` are minor currency units (`decimal_places: 2`) but were shown as `2,300 credits`. They now show as money, e.g. `$0.00 / $23.00` (older responses without a currency keep the credit count).
- **Antigravity double divider (#351)**: The empty track of a 0% weekly bar sat right above the credits divider and read as two lines. The divider above the credits row is removed; spacing alone separates it.
<!-- /en -->
## [1.73.1] - 2026-11-24

<!-- ko -->
### 개선
- **Antigravity 게이지 레이아웃을 Claude 기준으로 정렬 (#346)**
  - **중복 요약 줄 제거 및 라벨 툴팁 이동**: Claude·Codex 주 게이지(#224)와 동일하게 Antigravity 게이지 막대 아래의 중복 `사용 · 잔량` 줄을 없애고 `AntigravityGaugeLabel` 툴팁으로 옮겨 세로 공간을 줄였습니다.
  - **글자 크기·간격 통일**: `AntigravityGaugeLabel` 글자 크기를 Claude·Codex와 같은 `11.5pt`로 맞추고 행(`10px`)·그룹 및 크레딧 구분선 여백을 정리했습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Align Antigravity gauge layout with Claude (#346)**
  - **Remove duplicate summary line below bars**: Moved the redundant `used · left` (`Summary`) line from beneath each Antigravity gauge bar into the `AntigravityGaugeLabel` tooltip, matching Claude and Codex main gauges (#224) and reducing vertical height.
  - **Harmonize typography and spacing**: Matched `AntigravityGaugeLabel` font size to Claude/Codex (`11.5pt`) and aligned row (`10px`) and divider margins.
<!-- /en -->

## [1.73.0] - 2026-11-24

<!-- ko -->
### 개선
- **Antigravity 사용량 표시 영역 개편 (#345)**
  - **PC 팝업 그룹별 정리 및 이름 잘림 해소**: 각 모델 그룹(`Gemini 모델`, `Claude · GPT 모델`, `Gemini 4 Argon` 등)을 구분선·그룹 제목·서버 포함 모델 목록(`groups[].description`)으로 묶고, 그룹 안의 창(`5시간`·`주간`)은 주 게이지 규칙(`Auto` 창 이름 + `*` 오른쪽 `DockPanel` 줄바꿈)으로 바꿔 절대 시각 표시나 긴 그룹명에서도 이름이 말줄임으로 잘리지 않습니다.
  - **미사용 창 표시**: `Claude and GPT models` 처럼 아직 사용하지 않아 `resetTime` 없이 내려오는 알려진 창(`5h`·`weekly`, 잔량 100%)도 설정을 켜면 `0% · 미사용` 으로 표시합니다(트레이 대표값·최근 사용 판정은 그대로 유지).
  - **Google AI 크레딧 최소 사용 조건·하단 배치 정비**: `loadCodeAssist` 의 `minimumCreditAmountForUsage` 미만일 때 크레딧 줄 아래에 최소 기준 안내(`50 이상부터 초과 사용 가능` 등, 4개 언어)를 표시하고, 하단 공식 수치 안내와 동기화 출처 줄이 겹치지 않도록 세로로 분리했습니다.
  - **요청 식별자 갱신**: `ClientUserAgent` 를 최신 데스크톱 앱(`antigravity/hub/2.34.0`)으로 올렸습니다(4xx 거부 시 기존 폴백 유지).
  - **휴대폰 앱 Antigravity 카드 정비**: Android 앱에서도 그룹 구분·포함 모델 요약·중복 없는 창 라벨·미사용 표기·플랜 배지(`Google AI Pro` 등)·Google AI 크레딧 잔액과 최소 사용 기준 안내를 함께 표시합니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Antigravity usage display overhaul (#345)**
  - **Grouped layout and non-truncating window rows on PC**: each model group (`Gemini Models`, `Claude and GPT models`, `Gemini 4 Argon`, etc.) now renders with a separator, group header, and server model list (`groups[].description`), while window rows inside a group follow the main-gauge layout (`Auto` short window label + `*` right-aligned `DockPanel` wrap) so names no longer truncate with ellipsis even with long group names or clock reset times.
  - **Untouched windows shown as unused**: known-window buckets (`5h`, `weekly`) returned at 100% remaining without a `resetTime` (such as unused `Claude and GPT models`) now appear as `0% · unused` when enabled, without affecting the tray percentage or active-provider detection.
  - **Google AI credits minimum notice & footer separation**: surfaces a localized notice when `GOOGLE_ONE_AI` credits are below `minimumCreditAmountForUsage`, and stacks the Antigravity footer note and sync source vertically so they cannot overlap.
  - **Updated client identity**: bumped `ClientUserAgent` to `antigravity/hub/2.34.0` (with existing legacy fallback on 4xx rejection).
  - **Android Antigravity card alignment**: shows plan badge (`paidTierName`/`tierName`), grouped sections with model summaries, deduplicated window labels, `unused` state, and Google AI credit balance + minimum threshold notice on mobile.
<!-- /en -->

## [1.72.14] - 2026-11-24

<!-- ko -->
### 버그 수정
- **PC 동기화에서 스냅샷 128개를 넘으면 나머지가 전달되지 않던 문제 (#342)**: v1.72.13(#340)부터 받는 PC 가 한 프레임에서 128개만 합치는데, 보내는 쪽은 표 전체를 한 프레임에 실어 129번째부터는 재전송·하트비트로도 상대에게 닿지 않았습니다. 이제 128개씩 나눠 여러 프레임으로 보냅니다(연결한 쪽·연결된 쪽 모두).
<!-- /ko -->

<!-- en -->
### Fixed
- **PC sync dropped every snapshot past the 128th (#342)**: since v1.72.13 (#340) a receiving PC merges at most 128 snapshots per frame, but senders put the whole table in one frame, so entries beyond 128 never reached the peer, even on resends. Senders now split the table into frames of at most 128 (both the connecting and the hosting side).
<!-- /en -->

## [1.72.13] - 2026-11-23

<!-- ko -->
### 보안
- **PowerShell 명령 인젝션·시스템 바이너리 절대 경로 고정 (#340)**: 방화벽 설정(UAC 관리자 권한)과 업데이트 교체 스크립트의 PowerShell 작은따옴표 이스케이프가 유니코드 곡선 따옴표(`U+2018`–`U+201B`)까지 모두 처리하도록 보강했습니다. `powershell.exe`·`netsh.exe`·`winget.exe` 실행 시 앱 폴더의 파일이 가로채지 못하도록 시스템 절대 경로로 고정했습니다.
- **비-Tailscale CGNAT 환경 평문 바인딩 차단 (#340)**: 통신사 CGNAT 등 Tailscale 이 아닌 `100.64.0.0/10` 어댑터에 평문 HTTP 서버가 열리지 않도록 Tailscale 인터페이스에서만 바인딩합니다.
- **휴대폰 API·PC 동기화·푸시 발송 보안 강화 (#340)**:
  - 푸시 구독 등록·발송 시 로컬/사설 IP(SSRF)와 자동 HTTP 리다이렉트를 차단하고, 중복 기기 정리는 엔드포인트와 `P256dh` 공개키가 모두 같을 때만 수행합니다.
  - `/api/v1/sync` 는 페어링된 PC 기기만 허용(휴대폰 토큰 403)하고, 가십 테이블·프레임 크기와 식별자 길이에 상한을 두었습니다.
  - PC·Android 양쪽에서 엔드포인트 호스트 메타문자 및 전송 유형별 TLS·핀 불변식을 강제했습니다.
  - `MobileApiServer` 가 브라우저 교차 출처 요청(`Origin` 헤더 403, `POST` 비-JSON 415)을 차단하고, 비인증 핸드셰이크 슬롯을 인증된 WebSocket 슬롯과 분리했습니다.
- **업데이터·동기화·릴리스 워크플로 방어 심층화 (#340)**: PC/Android 업데이터에 다운로드 크기 상한·HTTPS 스킴 검증을 추가하고, `UsageSyncService.SanitizePathPart` 의 `..` 경로 탐색과 Android `PushReceiver` stale-token 해제 브로드캐스트 스팸을 완화했습니다. `release.yml` 은 최상단 권한을 `contents: read` 로 낮추고 모든 Action 을 커밋 SHA 로 고정했습니다.
<!-- /ko -->

<!-- en -->
### Security
- **PowerShell quote escaping & absolute system binary paths (#340)**: hardened PowerShell single-quote escaping in the elevated firewall setup and update swap script to escape Unicode curly single quotes (`U+2018`–`U+201B`) in addition to ASCII `'`. Resolved `powershell.exe`, `netsh.exe`, and `winget.exe` via absolute system paths to prevent local binary planting.
- **Prevent cleartext HTTP binding on non-Tailscale CGNAT adapters (#340)**: restricted Tailscale listener discovery to Tailscale interfaces rather than any `100.64.0.0/10` network adapter.
- **Mobile API, PC sync, and push delivery hardening (#340)**:
  - Blocked non-public/loopback push subscription endpoints and disabled automatic HTTP redirects with connect-time public-IP verification (SSRF protection); required both `Endpoint` and `P256dh` to match when deduplicating re-paired devices.
  - Restricted `/api/v1/sync` to paired PC devices (`403` for phone tokens) and added entry, per-frame snapshot, and identifier length caps to `PeerSyncHub`.
  - Enforced strict endpoint host syntax and per-transport TLS/pin invariants on both PC (`PeerSyncClient`) and Android (`Endpoint.parse`).
  - Blocked browser cross-origin requests (`Origin` header → `403`, non-JSON `POST` → `415`) on `MobileApiServer` and isolated unauthenticated handshake slots from authenticated WebSocket slots.
- **Updater, sync, and release CI defense-in-depth (#340)**: enforced download size limits and HTTPS validation on PC/Android updaters, blocked dot-traversal in `UsageSyncService.SanitizePathPart`, throttled stale-token unregister broadcasts in Android `PushReceiver`, scoped `release.yml` to top-level `contents: read`, and pinned all GitHub Actions to commit SHAs.
<!-- /en -->

## [1.72.12] - 2026-11-22

<!-- ko -->
### 수정
- **업데이트 진단 로그의 확인 결과 줄이 깨져 보이던 문제 (#89)**: 1.72.11 에서 추가한 확인 결과 줄을 UTF-8 로 붙였는데, 업데이트 교체 스크립트가 이 파일을 UTF-16(PowerShell 기본값)으로 만들어 두어 한 번이라도 업데이트한 PC 에서는 그 줄이 알아볼 수 없는 글자로 보였습니다. 이제 파일의 인코딩을 따라 붙이고, 새 파일은 UTF-8 로 만듭니다. 앱 동작에는 영향이 없었습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Unreadable update-check lines in the update diagnostic log (#89)**: the check results added in 1.72.11 were appended as UTF-8, but the update swap script creates the file as UTF-16 (the PowerShell default), so on any PC that had updated once those lines showed as garbage. Lines now follow the file's encoding, and a new file is created as UTF-8. App behavior was not affected.
<!-- /en -->

## [1.72.11] - 2026-11-22

<!-- ko -->
### 개선
- **이미지 생성 잔여 횟수 조회 줄임 (#209)**: Codex 새로고침(기본 2분)마다 `curl` 프로세스를 띄워 ChatGPT 에 물었습니다. 같은 계정이면 10분 동안 마지막 응답을 다시 씁니다(그사이 초기화 시각이 지나면 그 값은 버림). 못 읽었을 때는 들고 있지 않고 다음 조회에서 다시 묻습니다.
- **공유 폴더 동기화가 옛 날짜 폴더를 정리 (#113)**: 공유 폴더에 계정·서비스·날짜·PC 별 스냅샷이 끝없이 쌓여 OneDrive 같은 동기화 프로그램이 계속 훑었습니다. 각 PC 가 하루 한 번, 14일이 지난 날짜 폴더의 스냅샷을 지우고 빈 폴더를 없앱니다(앱은 오늘·어제 폴더만 읽습니다).
- **PC 이름을 바꾸면 휴대폰·다른 PC 에 바로 보임 (#274)**: 사용량이 그대로면 다음 하트비트(60초)까지 옛 이름이 남았습니다. 이름을 저장하는 즉시 열린 연결로 한 번 보냅니다.
- **업데이트 확인 결과를 진단 로그에 남김 (#89)**: 확인 실패 사유가 툴팁 한 줄로만 남았습니다. 확인할 때마다 결과(새 버전·최신·실패 종류)를 `%TEMP%\claude_update_debug.log` 에 한 줄 쓰고, 파일이 512KB 를 넘으면 새로 시작합니다.
- **문서 (#113 #268)**: 다른 PC 에서 받은 사용량으로는 사용량 알림이 가지 않는다는 점, Codex 이름이 바뀌어도 토큰을 새로 받기 전까지 옛 이름이 보인다는 점을 적었습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Fewer image-generation lookups (#209)**: every Codex refresh (2 minutes by default) started a `curl` process to ask ChatGPT. The last answer is now reused for 10 minutes for the same account (dropped if its reset time passes meanwhile); a failed read is not kept, so the next refresh asks again.
- **Shared-folder sync cleans up old date folders (#113)**: snapshots per account, service, date and PC piled up forever in the shared folder, and sync clients such as OneDrive kept scanning them. Once a day each PC deletes snapshots in date folders older than 14 days and removes the empty folders (the app only reads today's and yesterday's).
- **A new PC name reaches phones and other PCs right away (#274)**: with unchanged usage the old name stayed until the next 60-second heartbeat. Saving the name now sends one update over open connections.
- **Update checks are written to the diagnostic log (#89)**: the reason a check failed only survived as one tooltip line. Each check now writes its result (new version, up to date, failure kind) to `%TEMP%\claude_update_debug.log`, which starts over past 512 KB.
- **Docs (#113 #268)**: usage alerts are not sent from usage received from another PC, and a Codex name change shows only after Codex gets a new token.
<!-- /en -->

## [1.72.10] - 2026-11-21

<!-- ko -->
### 개선
- **Claude 사용량 조회가 실패를 반복 두드리지 않음 (#99)**: 만료·무효 토큰으로 401(또는 서버 오류 5xx)이 이어지면 2분마다 같은 요청을 보냈습니다. 같은 토큰으로 실패가 이어지면 4·8·16·30분 쉬고, 토큰이 바뀌거나(Claude Code 갱신·재로그인) 조회가 성공하면 바로 다시 묻습니다. 화면에 보이는 오류 안내는 그대로입니다.
- **업데이트 진행·실패 문구 다국어 (#89)**: "Verifying...", "Restarting...", "Failed to launch the update installer" 가 영어로 나오던 것을 4개 언어로 바꾸고, 네트워크 오류 같은 원문은 "업데이트 다운로드 실패: …" 로 감싸 보여 줍니다.
- **다른 PC 값의 출처 문구가 언어 변경을 바로 따름 (#141)**: Claude·Codex 가 다른 PC 의 스냅샷을 보여 줄 때의 "○○의 … 스냅샷으로 표시 중" 이 언어를 바꿔도 다음 조회까지 옛 언어로 남았습니다.
- **세션 제목에 HTML 로 시작하는 프롬프트도 씀 (#145)**: `<` 로 시작하는 첫 프롬프트를 모두 버려 `<div>` 를 붙여 넣고 시작한 세션은 제목이 다른 줄로 밀렸습니다. 이제 Claude Code 의 래퍼 태그(`<command-name>`·`<system-reminder>` 등)만 거릅니다.
- **Codex 로그인 파일을 한 번만 읽음 (#268)**: 갱신마다 `~/.codex/auth.json` 을 요금제·계정·이름용으로 세 번 열던 것을, 파일이 바뀌지 않았으면 한 번 읽은 결과를 다시 씁니다.
- **테스트·릴리스 검사 보강 (#213 #283 #288)**: 언어 전역값을 쓰는 테스트가 같은 컬렉션에 있는지 검사하고, 릴리스 APK 에 백그라운드 자동 설치 권한·수신기가 있는지 확인하며, 휴대폰 versionCode 공식이 깨지는 버전 번호면 빌드를 멈춥니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Claude usage requests back off after repeated failures (#99)**: with an expired or invalid token the usage API kept answering 401 (or 5xx), and the app sent the same request every 2 minutes. Repeated failures with the same token now wait 4, 8, 16, then 30 minutes; a new token (Claude Code refresh or re-login) or a successful request retries right away. The error shown on screen is unchanged.
- **Localized update progress and failure messages (#89)**: "Verifying...", "Restarting..." and "Failed to launch the update installer" are now in all four languages, and raw errors such as network failures are shown as "Update download failed: …".
- **Sync source labels follow a language change (#141)**: the "Showing <PC> snapshot from …" label for Claude and Codex stayed in the old language until the next refresh.
- **Session titles keep prompts that start with HTML (#145)**: any first prompt starting with `<` was dropped, so a session started by pasting `<div>` got a later line as its title. Only Claude Code's wrapper tags (`<command-name>`, `<system-reminder>`, …) are skipped now.
- **Codex login file is read once (#268)**: each refresh opened `~/.codex/auth.json` three times (plan, account, name); the parsed result is now reused while the file is unchanged.
- **Test and release checks (#213 #283 #288)**: a check that tests using the global language share one collection, a release check that the APK keeps the background self-update permission and receiver, and a build failure when the version number would break the phone app's versionCode formula.
<!-- /en -->

## [1.72.9] - 2026-11-21

<!-- ko -->
### 개선
- **휴대폰 앱이 세로 화면을 필수로 요구하지 않음 (#288)**: QR 스캐너가 세로로 고정돼 있어 앱이 `android.hardware.screen.portrait` 를 필수 기능으로 선언한 것처럼 보였고, Google Play 게시 검사가 이를 "사용 가능 기기 제한" 으로 잡았습니다. 이 기능을 선택사항으로 선언했습니다. 화면 동작은 그대로이고, 릴리스 빌드가 필수 화면 방향 기능을 다시 요구하면 배포 단계에서 막습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **The phone app no longer requires a portrait screen (#288)**: the QR scanner is locked to portrait, which made the app look as if it required `android.hardware.screen.portrait`, and Google Play's pre-review check flagged it as limiting device availability. The feature is now declared optional. Screens behave the same, and the release build now fails if a required screen orientation feature comes back.
<!-- /en -->

## [1.72.8] - 2026-11-20

<!-- ko -->
### 개선
- **다중 PC 동기화 테스트 보강 (#157)**: 다른 PC 가 동기화 폴더에 남긴 OpenCode 공식 할당량(롤링·주간·월간)이 새로고침을 거쳐 이 PC 팝업에 그대로 보이는지 끝까지 확인하는 테스트를 넣었습니다. 앱 동작은 v1.72.7 과 같습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Multi-PC sync test (#157)**: a new end-to-end test checks that the OpenCode official quota (rolling, weekly, monthly) another PC writes to the sync folder shows up in this PC's popup after a refresh. The app behaves the same as v1.72.7.
<!-- /en -->

## [1.72.7] - 2026-11-20

<!-- ko -->
### 버그 수정
- **설정이 통째로 지워질 수 있던 문제 (#331)**: 설정 파일을 그 자리에서 덮어쓰던 것을 임시 파일에 쓴 뒤 바꿔 끼우도록 바꿨습니다. 직전 설정은 `.bak` 으로 남고, 파일이 깨져 있으면 그 파일을 옆에 보관한 채 `.bak` 에서 읽습니다(전에는 기본값으로 시작해 다음 저장이 모든 설정을 지웠습니다). 여러 곳에서 동시에 저장해도 한쪽 변경이 사라지지 않습니다.
- **"오늘 N개 세션"이 부풀던 문제 (#332)**: Claude Code 서브에이전트 기록을 별도 세션으로 세던 것을 원래 세션에 합칩니다. 세션 목록에 같은 세션이 두 번 보이지 않고, 토큰 합계는 그대로입니다.
- **동기화 폴더 [찾아보기] 창이 가려지던 문제 (#333)**: 폴더 선택 창이 뜨면 설정 창이 숨고 사용량 팝업이 그 위를 덮었습니다. 이제 설정 창 위에 뜨고, 고르는 동안 설정 창이 그대로 있습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Settings could be wiped (#331)**: the settings file used to be overwritten in place. It is now written to a temporary file and swapped in, the previous copy is kept as `.bak`, and a damaged file is set aside while the app reads `.bak` (before, it started from defaults and the next save erased every setting). Saves from several places at once no longer drop each other's changes.
- **"N sessions today" was too high (#332)**: Claude Code subagent transcripts were counted as separate sessions. They now join their parent session, so a session no longer appears twice in the list; token totals are unchanged.
- **The sync folder [Browse] dialog got covered (#333)**: opening it hid the settings window and the usage popup came up over the dialog. The dialog now opens over the settings window, which stays open while you choose.
<!-- /en -->

## [1.72.6] - 2026-11-20

<!-- ko -->
### 개선
- **하드닝 3차: 휴대폰 키 거절 표시·PC 버전 안내·DeepSeek 세션 정리 (#320 #299 #310 #237)**
  - 휴대폰 앱: DeepSeek 키가 거절되면 카드에 어느 PC 에서 키를 다시 넣어야 하는지 보입니다(전에는 값만 멈춰 이유를 알 수 없었습니다). PC 는 키 거절을 일시 실패와 구분해 보냅니다.
  - 휴대폰 앱 PC 탭: v1.68.0 보다 오래된 PC 에 업데이트 안내를 보입니다 — 그런 PC 는 날씨 예보 같은 일상 알림도 휴대폰에서 울립니다.
  - DeepSeek(100milionseek) 키를 바꾸거나 지우면 사이트의 이전 로그인 세션도 닫습니다.
  - 팝업 게이지의 시간선 마커를 한 요소로 묶었습니다(보이는 모양은 같습니다). PC 서버가 실제로 보내는 실시간 데이터를 휴대폰 파서로 읽는 테스트를 넣었습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Hardening, round 3: rejected key on the phone, PC version notice, DeepSeek session cleanup (#320 #299 #310 #237)**
  - Phone app: when the DeepSeek key is rejected, the card says which PC needs the key entered again (before, the value just stopped with no reason). The PC now reports a rejected key apart from a temporary failure.
  - Phone app PCs tab: PCs older than v1.68.0 get an update notice — such PCs make even routine alerts like weather forecasts ring on the phone.
  - Changing or removing the DeepSeek (100milionseek) key now also closes the previous sign-in session on the site.
  - The time marker on popup gauges is now a single shared element (it looks the same). A new test reads what the PC server actually sends live with the phone's parser.
<!-- /en -->

## [1.72.5] - 2026-11-20

<!-- ko -->
### 개선
- **하드닝 2차: 목록 막대 차오름·Codex 로그 스캔 비용·휴대폰 업데이트 알림 소리 (#325 #314 #299)**
  - Antigravity·Codex 추가 한도·Claude 모델 한도·DeepSeek 처럼 목록으로 그리는 막대도 새로고침 뒤 이전 길이에서 차오릅니다(전에는 행이 새로 만들어져 바로 바뀌었습니다).
  - Codex 세션 로그는 바뀐 파일만 다시 읽습니다. 이 PC(로그 1,251개·11GB)에서 새로고침마다 걸리던 로그 스캔이 17초에서 0.2초로 줄었고, 결과는 전부 읽을 때와 같습니다.
  - 휴대폰 앱(GitHub·Play): 업데이트 알림 중 소리를 내는 것은 사용자가 눌러야 진행되는 "설치 확인"뿐이고, "새 버전"·"업데이트했습니다"는 조용히 옵니다. 옛 업데이트 알림 채널은 새 채널로 바뀌며, 옛 채널을 꺼 두었다면 새 채널도 꺼진 채로 만들어집니다.
  - 새로고침 중 UI 가 멈추지 않는지(느린 읽기를 UI 스레드 밖에서 하는지) 재는 테스트를 넣었습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Hardening, round 2: list bar fill, Codex log scan cost, phone update notification sound (#325 #314 #299)**
  - Bars drawn as lists (Antigravity, Codex additional limits, Claude model limits, DeepSeek) now also fill from their previous length after a refresh (previously the rows were rebuilt and jumped to the new length).
  - Codex session logs are read again only when a file changed. On this PC (1,251 logs, 11 GB) the scan on every refresh went from 17 s to 0.2 s, with the same result as reading everything.
  - Phone app (GitHub and Play): among update notifications only "confirm the install", which waits for you, makes a sound; "new version" and "updated" arrive silently. The old update channel is replaced by new ones, created switched off if you had switched the old one off.
  - A new test checks that the UI keeps responding during a refresh (slow reads stay off the UI thread).
<!-- /en -->

## [1.72.4] - 2026-11-19

<!-- ko -->
### 개선
- **하드닝: 새로고침 겹침·DeepSeek 재시도·OpenCode 행 배치·알림 우선순위 (#325 #314 #310 #299 #237)**
  - 주기 갱신·설정 저장·수동 새로고침이 겹쳐도 사용량 읽기는 한 번만 돕니다. 도는 중에 들어온 요청은 끝난 뒤 한 번 더 읽어 바뀐 설정을 반영합니다(전에는 Codex 로그 스캔·OpenCode DB 읽기가 동시에 두 번 돌고, 먼저 끝난 쪽이 로딩 표시를 껐습니다).
  - DeepSeek(100milionseek) 확인이 실패하면(서버 오류·429·네트워크) 다음 시도까지 1·2·4·8·16·30분씩 쉬고, 429 의 `Retry-After` 가 더 길면 그만큼(최대 1시간) 기다립니다. 성공하거나 키를 바꾸면 바로 다시 시도합니다.
  - OpenCode 공식 할당량(롤링·주간·월간) 행이 Claude·Codex 행과 같은 규칙을 씁니다 — 라벨은 줄어들지 않고, 공간이 모자라면 초기화 문구만 오른쪽 정렬로 줄바꿈합니다.
  - 언어를 바꾸면 OpenCode·Codex 섹션 아래 안내 문구도 바로 새 언어로 바뀝니다(전에는 다음 새로고침까지 이전 언어).
  - 날씨 알림은 호출부마다 우선순위를 반드시 정하게 했고(빠뜨리면 휴대폰이 울리던 기본값 제거), 예보·조건 알림은 조용히·공식 특보만 울리는지 실제 경로로 확인하는 테스트를 넣었습니다.
  - 팝업 막대가 모두 차오름 애니메이션으로 묶였는지 보는 테스트, 키가 없을 때 통과 대신 '건너뜀'으로 보이는 DeepSeek 실물 테스트, 콘솔이 UTF-8 이 아니어도 한글 릴리스 노트에서 깨지지 않는 서명 스크립트(`tools/sign-release.ps1`).
<!-- /ko -->

<!-- en -->
### Improved
- **Hardening: overlapping refreshes, DeepSeek retries, OpenCode row layout, alert priorities (#325 #314 #310 #299 #237)**
  - Periodic, settings-save and manual refreshes no longer read usage twice at the same time. A request that arrives during a refresh runs once more afterwards so new settings still apply (previously the Codex log scan and OpenCode DB read could run twice in parallel, and the first to finish turned the loading indicator off).
  - When the DeepSeek (100milionseek) check fails (server error, 429, network), the next try waits 1, 2, 4, 8, 16, then 30 minutes; a longer `Retry-After` on 429 is honoured (up to 1 hour). Success or a new key retries right away.
  - OpenCode official quota rows (rolling, weekly, monthly) follow the same rule as the Claude and Codex rows: the label never shrinks, and only the reset text wraps, right-aligned, when space runs out.
  - Changing the language now updates the notes under the OpenCode and Codex sections immediately (previously they kept the old language until the next refresh).
  - Weather alerts must now state their priority at every call site (the default that made the phone ring when omitted is gone), and a test runs the real alert path to check that forecasts and condition alerts stay quiet while only official warnings ring.
  - New tests check that every popup bar is bound through the fill animation; the live DeepSeek test now shows as skipped instead of passing when no key is set; the signing script (`tools/sign-release.ps1`) no longer breaks on Korean release notes when the console is not UTF-8.
<!-- /en -->

## [1.72.3] - 2026-11-19

<!-- ko -->
### 개선
- **휴대폰 앱: 보여 줄 사용량이 없는 계정 카드를 숨깁니다 (#326)** — 로그인되지 않은 OpenCode 나 할당량을 읽지 못한 Antigravity 처럼 게이지도 오늘 토큰도 없는 카드가 "아직 서버 할당량 정보가 없습니다" 한 줄로 자리를 차지하던 것을 '계정' 탭에서 뺐습니다. 사용률이 0% 인 게이지는 그대로 보입니다.
  - 'PC' 탭에는 모든 PC가 그대로 나옵니다. 카드가 하나도 남지 않으면 "PC에서 사용량을 기다리는 중…" 안내가 나옵니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Phone app: account cards with nothing to show are hidden (#326)** — Cards with no gauge and no tokens today (a signed-out OpenCode, Antigravity without quota data) used to take up space with just "No quota data from the server yet". The Accounts tab now leaves them out. A gauge at 0% still shows.
  - The PCs tab still lists every PC. If no card is left, the "Waiting for usage from your PCs…" hint appears.
<!-- /en -->

## [1.72.2] - 2026-11-19

<!-- ko -->
### 개선
- **게이지 막대가 값이 바뀌면 차오릅니다 (#322)** — 새로고침으로 사용률이 바뀌면 막대가 이전 길이에서 새 길이로 약 0.6초 동안 부드럽게 늘어나거나 줄어듭니다. 팝업이 닫혀 있는 동안 바뀐 값은 다음에 팝업을 열 때 움직여 보여 줍니다.
  - 처음 열 때나 값이 그대로면 움직이지 않습니다. Windows 설정의 '애니메이션 효과'를 끄면 예전처럼 바로 바뀝니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Gauge bars now fill when the value changes (#322)** — When a refresh changes usage, each bar glides from its old length to the new one over about 0.6 s. Values that changed while the popup was closed animate the next time you open it.
  - Bars don't move on first open or when nothing changed. Turning off Windows "Animation effects" keeps the old instant update.
<!-- /en -->

## [1.72.1] - 2026-11-19

<!-- ko -->
### 개선
- **팝업의 DeepSeek 섹션 이름을 "DeepSeek" 으로 줄였습니다 (#321)** — "DeepSeek 무료 API" 가 다른 공급자 줄보다 길어 어색했습니다. 휴대폰 카드와 같은 이름입니다. 설정의 키 칸은 어떤 키인지 알 수 있게 "DeepSeek (100milionseek) API 키" 로 바꿨습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **The popup's DeepSeek section is now just "DeepSeek" (#321)** — "DeepSeek free API" was longer than the other provider rows. It now matches the phone card. The settings field reads "DeepSeek (100milionseek) API key" so it is clear which key goes there.
<!-- /en -->

## [1.72.0] - 2026-11-19

<!-- ko -->
### 추가
- **휴대폰 앱에서도 DeepSeek 무료 API 한도를 볼 수 있습니다 (#318)** — PC 설정에 100milionseek 키를 넣어 두면, 휴대폰 홈의 계정 목록에 "DeepSeek" 카드가 생겨 오늘 토큰 사용률과 초기화까지 남은 시간(UTC 자정 = 한국 시각 오전 9시)을 보여 줍니다. 여러 PC 가 같은 키를 쓰면 카드 하나로 묶입니다.
  - 휴대폰 앱을 이번 버전으로 업데이트하지 않아도 카드는 보이지만, 이름이 "100milionseek" 으로 나옵니다.
  - PC 에서 키를 지우면 휴대폰에서도 바로 사라집니다. 키 자체는 휴대폰으로 보내지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app now shows the DeepSeek free API allowance too (#318)** — With your 100milionseek key saved on the PC, the phone's account list gains a "DeepSeek" card with today's token usage and the time left until it resets (UTC midnight). PCs that use the same key share one card.
  - Phones that haven't updated to this version still show the card, named "100milionseek".
  - Removing the key on the PC removes the card from the phone right away. The key itself is never sent to the phone.
<!-- /en -->

## [1.71.1] - 2026-11-19

<!-- ko -->
### 수정
- **DeepSeek 게이지를 다른 게이지와 같은 모양으로 맞췄습니다 (#316)** — 막대가 다른 게이지보다 두 배 두껍게 그려지고, 이름이 "오늘 토큰…"으로 잘렸습니다. 이제 Claude·Codex 게이지와 같은 굵기이고, 이름은 잘리지 않으며 폭이 모자라면 초기화 시각만 다음 줄로 내려갑니다.
- **설정 > 트레이 탭 아래쪽이 잘리던 문제를 고쳤습니다 (#316)** — DeepSeek 키 칸이 들어간 뒤 "사용량 미니 패널 유지"·투명도 설정이 창 밖으로 밀려 보이지 않았습니다. 트레이·알림 탭도 일반 탭처럼 스크롤됩니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The DeepSeek gauge now looks like the other gauges (#316)** — Its bar was drawn twice as thick and its name was cut to "Today's tok…". It now has the same thickness as the Claude and Codex gauges, the name is never cut, and only the reset time wraps when space runs out.
- **The bottom of Settings > Tray is no longer cut off (#316)** — After the DeepSeek key field was added, "Keep the mini usage panel" and the opacity setting were pushed out of the window. The Tray and Alerts tabs now scroll like the General tab.
<!-- /en -->

## [1.71.0] - 2026-11-19

<!-- ko -->
### 개선
- **Claude 계정 별명이 PC 끼리 맞춰집니다 (#313)** — 같은 계정을 여러 PC 에서 쓸 때, 한 PC 에서 별명을 넣거나 바꾸거나 지우면 PC 동기화(직접 동기화·공유 폴더)로 연결된 다른 PC 도 다음 갱신 때 같은 별명을 씁니다. 지금까지는 PC 마다 따로라, 한 PC 에만 넣으면 휴대폰 계정 카드 이름이 별명과 원래 이름을 오가고 알림 제목의 `[별명]` 도 붙었다 안 붙었다 했습니다.
- 여러 PC 에서 다르게 넣었으면 가장 나중에 바꾼 별명을 따릅니다. 같은 팀 조직의 다른 사람이 붙인 별명은 따르지 않습니다.
- PC 동기화를 켜지 않았으면 지금처럼 PC 마다 따로입니다. 다른 PC 가 v1.71.0 이전 버전이면 별명을 주고받지 않습니다(동기화 자체는 그대로 됩니다).
<!-- /ko -->

<!-- en -->
### Improved
- **Claude account nicknames now stay the same across your PCs (#313)** — When several PCs watch the same account, setting, changing or clearing the nickname on one PC is picked up by the other PCs linked by PC sync (direct sync or a shared folder) at their next refresh. Until now each PC kept its own, so setting it on just one PC made the phone's account card switch between the nickname and the account name, and the `[nickname]` in alert titles came and went.
- If PCs were given different nicknames, the most recent change wins. Nicknames set by other people in the same team organization are not picked up.
- Without PC sync, each PC still keeps its own. PCs on versions before v1.71.0 don't exchange nicknames (sync itself still works).
<!-- /en -->

## [1.70.1] - 2026-11-19

<!-- ko -->
### 수정
- **설정을 저장하거나 새로고침할 때 창이 10초 넘게 멈추던 문제를 고쳤습니다 (#311)** — Codex 로컬 로그 읽기(이 PC 에서 11~17초)와 OpenCode 기록 읽기가 화면을 그리는 스레드에서 돌고 있었습니다. 이제 뒤에서 읽어, 새로고침 중에도 팝업·설정 창이 바로 반응합니다(측정: 최대 정지 14.2초 → 0.1초).

### 개선
- **DeepSeek 무료 API 한도를 OpenCode 와 따로 보여 줍니다 (#311)** — OpenCode 섹션 안에 끼어 OpenCode Go 한도처럼 보이던 게이지를 독립된 "DeepSeek 무료 API" 줄로 옮겼습니다. 접힌 줄에 사용률이 보이고, 누르면 게이지·초기화 시각·안내가 펼쳐집니다. OpenCode 로그인과는 관계없습니다.
- 설정 > 트레이의 키 칸 옆에 **[저장] 버튼**을 두었습니다. 키를 붙여넣으면 버튼이 켜지고, 누르거나 Enter 를 치면 저장한 뒤 안내를 보여 줍니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The windows no longer freeze for 10+ seconds when you save settings or refresh (#311)** — Reading the local Codex logs (11–17 s on the test PC) and the OpenCode history ran on the UI thread. They now run in the background, so the popup and Settings stay responsive while refreshing (measured: longest stall 14.2 s → 0.1 s).

### Improved
- **The DeepSeek free API allowance is shown separately from OpenCode (#311)** — The gauge that sat inside the OpenCode section, where it looked like an OpenCode Go quota, now has its own "DeepSeek free API" row. The collapsed row shows the usage; click it for the gauge, reset time and notices. It has nothing to do with signing in to OpenCode.
- The key field under Settings > Tray now has a **Save button**. It turns on once you paste a key; press it (or Enter) to save, and a confirmation appears.
<!-- /en -->

## [1.70.0] - 2026-11-19

<!-- ko -->
### 추가
- **Claude 계정에 별명을 붙일 수 있습니다 (#307)** — 개인·회사처럼 Claude 계정을 여럿 쓰면 계정 이름이 모두 본인 이름이라 휴대폰에서 어느 계정인지 구분하기 어려웠습니다. 설정 > 연결의 "Claude 계정 별명" 에 이름(최대 20자)을 넣으면 지금 로그인한 계정에만 붙고, 계정을 바꾸면 그 계정의 별명이 쓰입니다.
- 휴대폰 앱 알림은 제목 맨 앞에 `[별명]` 이 붙습니다(예: `[회사] Claude 90% · 5시간 한도`). 지금까지 계정 이름은 알림의 보조 문구에만 있어서, 화면 위로 뜨는 알림이나 접힌 알림에서는 보이지 않았습니다. 휴대폰 앱은 업데이트하지 않아도 됩니다.
- PC 팝업의 등급 배지 줄과 휴대폰 계정 카드에도 계정 이름 대신 별명이 보입니다. 팝업 툴팁에는 원래 계정 이름이 함께 보입니다. 비우면 계정 이름으로 돌아갑니다.
- ntfy 토픽으로 가는 알림에는 계정 정보를 싣지 않는 원칙대로 별명도 보내지 않습니다. 같은 계정을 여러 PC 가 보고 있으면 PC 마다 별명을 넣어 주세요.
<!-- /ko -->

<!-- en -->
### Added
- **Give your Claude accounts a nickname (#307)** — With several Claude accounts (personal, work), every account showed your own name, so the phone couldn't tell them apart. Enter a nickname (up to 20 characters) under Settings > Connect > "Claude account nickname"; it applies only to the account you're signed in to, and switching accounts switches to that account's nickname.
- Phone app alerts now start with `[nickname]` (e.g. `[Work] Claude 90% · 5h limit`). Until now the account name was only in the alert's subtext, which isn't shown when an alert pops up on screen or is collapsed. No phone app update needed.
- The popup's plan badge line and the phone's account cards also show the nickname instead of the account name; the popup tooltip still shows the account name. Clear it to go back to the account name.
- Like other account details, the nickname is not sent to plain ntfy topics. If several PCs watch the same account, set the nickname on each of them.
<!-- /en -->

## [1.69.0] - 2026-11-19

<!-- ko -->
### 추가
- **DeepSeek 무료 API(100milionseek) 오늘 토큰 한도 표시 (#306)** — 설정 > 트레이에 100milionseek API 키를 넣으면 OpenCode 상세에 "DeepSeek 무료 · 오늘" 게이지가 생깁니다. 사용률, 초기화 시각(UTC 자정 = 한국 시각 오전 9시), 시간선, 사용량·한도·요청 수, 보너스 한도가 끝나는 시각을 보여 줍니다.
  - 키는 암호화해 이 PC 에만 저장하고 100milionseek.top 에만 보냅니다. 키를 넣지 않으면 아무것도 보이지 않습니다.
  - 사이트 대시보드가 쓰는 비공개 API 를 읽으므로, 사이트가 바뀌면 "잠시 못 읽었습니다" 안내가 뜰 수 있습니다. 키가 바뀌었거나 지워졌으면 다시 넣으라고 알려 줍니다.
<!-- /ko -->

<!-- en -->
### Added
- **Today's token allowance for the DeepSeek free API (100milionseek) (#306)** — Enter your 100milionseek API key under Settings > Tray and the OpenCode details gain a "DeepSeek free · today" gauge: usage, reset time (UTC midnight), timeline marker, tokens used / allowance / requests, and when the bonus allowance ends.
  - The key is encrypted, stored only on this PC, and sent only to 100milionseek.top. Without a key nothing is shown.
  - It reads the private API behind the site's dashboard, so a site change may show "Couldn't read" until it is updated. If the key is rotated or deleted, you are asked to enter it again.
<!-- /en -->

## [1.68.2] - 2026-11-19

<!-- ko -->
### 수정
- **휴대폰에도 PC와 같은 Antigravity 한도만 보입니다 (#304)** — 설정 > 트레이의 "Antigravity 의 Claude·GPT 한도도 표시" 를 꺼 두어도 휴대폰 앱에는 Claude·GPT 창이 그대로 보였습니다. 이제 휴대폰에도 PC 팝업과 같은 창만 보내고, 설정을 바꾸면 다음 갱신을 기다리지 않고 바로 반영됩니다. 다른 PC 와의 동기화에는 계속 전체 값을 보내므로 각 PC 는 자기 설정대로 보여 줍니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The phone now shows the same Antigravity limits as the PC (#304)** — With "Also show Antigravity's Claude·GPT limits" turned off under Settings > Tray, the phone app still showed the Claude·GPT windows. The phone now receives only the windows the PC popup shows, and changing the setting updates the phone right away instead of at the next refresh. Syncing with other PCs still sends every window, so each PC shows them by its own setting.
<!-- /en -->

## [1.68.1] - 2026-11-19

<!-- ko -->
### 수정
- **새 버전이 연달아 나와도 업데이트는 한 번만 합니다 (#300)** — 트레이에 띄워 둔 채로 새 버전을 찾아 둔 뒤 그다음 버전이 또 나오면, 찾아 둔 버전을 설치하고 재시작하자마자 다음 버전으로 한 번 더 업데이트했습니다. 이제 받기 직전에 한 번 더 확인해 가장 새 버전을 바로 받습니다. 업데이트 창의 버전과 변경 내역도 그 버전으로 바뀝니다. 다시 확인하지 못하면(네트워크·GitHub 제한) 찾아 둔 버전을 그대로 받습니다.
- 버전을 눌러 확인할 때도 앞서 찾아 둔 결과를 쓰지 않고 실제로 다시 확인합니다. 확인에 실패하면 찾아 둔 업데이트 창을 엽니다.
- 업데이트 창이 열려 있는 동안 주기 확인이 새 버전을 찾으면, 창에는 옛 버전이 보이는데 실제로는 새 버전을 받던 문제도 함께 고쳤습니다.
- 새 버전이 나온 직후 서명이 올라오기 전 몇 분 동안은 여전히 바로 앞 버전을 받습니다. 서명된 업데이트만 설치하기 때문입니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Back-to-back releases now update only once (#300)** — If the tray had already found a new version and another one came out before you installed it, the app installed the one it had found and then updated again right after restarting. It now checks again just before downloading and goes straight to the newest version; the update window's version and notes switch to it. If that check fails (network, GitHub limits), it installs the version it had found.
- Clicking the version to check for updates now really checks again instead of reusing the earlier result. If the check fails, the update window for the version already found opens.
- Also fixed: when the periodic check found a newer version while the update window was open, the window showed the old version but downloaded the new one.
- For a few minutes after a release, before its signature is uploaded, you still get the version before it, because only signed updates are installed.
<!-- /en -->

## [1.68.0] - 2026-11-19

<!-- ko -->
### 개선
- **휴대폰 알림은 중요한 것만 소리·진동으로 알립니다 (#297)** — 지금까지는 50% 도달, 매일 날씨 예보까지 PC에서 오는 알림이 모두 진동했습니다. 이제 바로 봐야 하는 알림만 소리·진동을 내고, 나머지는 알림창과 상태 표시줄에 조용히 쌓입니다.
  - **소리·진동:** 사용량 90%·100%, 레이트 리밋(작업이 멈춤), 공식 기상 특보
  - **조용히:** 사용량 50·75%, 조기 소진 예측, 할당량 초기화, 날씨 매일 예보와 비·폭염·한파·강풍 알림, 테스트
  - 휴대폰 앱의 알림 채널이 종류별 6개에서 **'중요 알림'·'일반 알림'** 두 개로 바뀝니다. 설정 → 받을 알림 아래 '소리 설정'에서 각각의 소리를 바꿀 수 있습니다. Android 설정에서 꺼 둔 종류(예: 날씨)는 앱의 '받을 알림'에서 꺼진 것으로 옮겨집니다.
  - PC도 같은 기준으로 보냅니다(레이트 리밋은 중요, 날씨 예보·조건 알림은 낮은 우선순위). ntfy 토픽으로 받는 경우에도 그대로 적용됩니다. PC와 휴대폰 앱을 모두 이 버전으로 올려야 합니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Phone alerts only sound and vibrate when they matter (#297)** — Until now every alert from the PC vibrated, down to 50% usage and the daily weather forecast. Now only alerts that need you right away make a sound and vibrate; the rest arrive quietly in the shade and status bar.
  - **Sound and vibration:** usage at 90% and 100%, rate limits (work has stopped), official weather warnings
  - **Quiet:** usage at 50 / 75%, early-exhaustion estimates, quota resets, the daily forecast and rain / heat / cold / wind alerts, tests
  - The phone app's notification channels change from six per-kind channels to two: **Important alerts** and **Other alerts**. Change the sound of each from Settings → Notifications to receive → Sound settings. A kind you had turned off in Android's settings (e.g. weather) is carried over as switched off in the app's "Notifications to receive".
  - The PC sends with the same rule (rate limits important, weather forecasts and condition alerts lower priority), which also applies to ntfy topics. Update both the PC and the phone app.
<!-- /en -->

## [1.67.3] - 2026-11-18

<!-- ko -->
### 보안
- **자동 업데이트가 서명을 확인합니다 (#290)** — 지금까지는 같은 릴리스에 함께 올라간 SHA256 파일로만 확인해서, GitHub 계정이나 배포 도구가 탈취되면 바꿔 끼운 exe가 그대로 설치될 수 있었습니다. 이제 GitHub 밖에 있는 키로 서명한 업데이트만 설치합니다. 서명이 없거나 맞지 않으면 받은 파일을 지우고 설치하지 않습니다. 직접 '업데이트'를 눌러도 같습니다.
- 이 버전부터 확인이 시작됩니다. 이 버전 자체는 예전 방식(SHA256)으로 받습니다.
<!-- /ko -->

<!-- en -->
### Security
- **Automatic updates now check a signature (#290)** — Until now an update was checked only against the SHA256 file uploaded with the same release, so a hijacked GitHub account or release tool could get a swapped exe installed. Now only updates signed with a key kept outside GitHub are installed; if the signature is missing or wrong, the download is deleted and nothing is installed — also when you click Update yourself.
- Checking starts with this version; this version itself is still installed the old way (SHA256).
<!-- /en -->

## [1.67.2] - 2026-11-18

<!-- ko -->
### 보안
- **휴대폰 연결 서버를 더 단단하게 했습니다 (#290)** — 보안 감사에서 이 앱을 통해 PC를 장악할 경로는 찾지 못했고, 남은 약한 곳을 고쳤습니다.
  - **페어링 잠금:** 틀린 코드는 연결 QR이 떠 있는 동안만 셉니다. 새 QR을 만들면 다시 셉니다. Cloudflare 경로를 켠 PC에서 누군가 미리 틀린 코드를 보내 두면 5분 동안 연결할 수 없던 문제가 없어졌습니다.
  - **연결 자리:** 동시 연결 수(32)를 LAN·Tailscale·Cloudflare 경로마다 따로 셉니다. 인터넷에서 들어온 연결이 같은 집 휴대폰의 자리를 빼앗지 못합니다.
  - **PC 정보:** `/api/v1/info`(PC 이름·앱 버전·Windows 버전)는 이제 연결된 기기만 볼 수 있습니다. 휴대폰 앱은 이 경로를 쓰지 않아 달라지는 것은 없습니다.
  - 쓰이지 않던 옛 업데이터 프로젝트(`ClaudeUsageTray.Updater`)를 지웠습니다. SHA256 파일을 받지 못하면 검증 없이 설치하는 코드라, 다시 쓰이지 않게 없앴습니다.
<!-- /ko -->

<!-- en -->
### Security
- **Hardened the phone connection server (#290)** — A security audit found no way to take over the PC through this app; the remaining weak spots are fixed.
  - **Pairing lockout:** wrong codes are counted only while a pairing QR is shown, and a new QR starts a fresh count. On a PC with the Cloudflare path on, someone sending wrong codes in advance could block pairing for 5 minutes.
  - **Connection slots:** the 32 concurrent connections are now counted per path (LAN, Tailscale, Cloudflare), so connections from the internet cannot take the slots of phones on your home network.
  - **PC info:** `/api/v1/info` (PC name, app version, Windows version) now requires a paired device. The phone app does not use it, so nothing changes for you.
  - Removed the unused legacy updater project (`ClaudeUsageTray.Updater`), which installed without verification when the SHA256 file could not be fetched, so it cannot come back into use.
<!-- /en -->

## [1.67.1] - 2026-11-18

<!-- ko -->
### 수정
- **휴대폰에서 PC를 지우면 PC의 '연결된 휴대폰' 목록에서도 빠집니다 (#285)** — 지금까지 휴대폰에서 PC를 지우면 알림 구독만 해제되고 PC 쪽 연결은 남았습니다. 그래서 다시 연결하면 PC 목록에 같은 휴대폰이 두 번 보였습니다. 이제 휴대폰이 PC에 연결 해제를 함께 요청합니다(PC와 휴대폰 앱 모두 이 버전 이상일 때. PC가 이전 버전이면 예전처럼 알림 구독만 해제합니다). PC 동기화도 같습니다: 연결 탭에서 상대 PC를 지우면 상대 PC의 목록에서도 이 PC가 빠집니다. 지울 때 상대 PC가 꺼져 있었거나, 휴대폰 앱을 지우거나 새로 설치한 경우(예: v1.60.0 패키지명 변경)에는 알릴 수 없어 그대로 남습니다 — 휴대폰 연결 창에서 마지막 접속이 오래된 항목을 **연결 해제**하세요.
<!-- /ko -->

<!-- en -->
### Fixed
- **Removing a PC on the phone now also removes the phone from that PC's "Connected phones" list (#285)** — Until now removing a PC on the phone only cancelled its notifications; the PC kept the pairing. Pairing again then listed the same phone twice. Now the phone also asks the PC to unpair it (when both the PC and the phone app are on this version or later; an older PC only has its notification subscription removed, as before). PC sync works the same way: removing the other PC on the Connection tab also removes this PC from that PC's list. If the other PC was off at the time, or the phone app was uninstalled or reinstalled (for example the v1.60.0 package rename), it can't be told and the old entry stays — click **Revoke** on the entry with the old last-seen time in the phone connection window.
<!-- /en -->

## [1.67.0] - 2026-11-18

<!-- ko -->
### 추가
- **Google Play에서 설치한 휴대폰 앱도 새 버전이 나오면 알려 줍니다 (#284)** — 지금까지 Play 설치본은 업데이트 확인이 없어, Play 자동 업데이트를 꺼 두면 새 버전이 나온 것을 알 수 없었습니다. 이제 휴대폰의 Google Play 앱에 새 버전이 있는지 물어(테스트 트랙 참여자는 그 트랙 기준) 홈 화면 배너, 설정 → 앱 업데이트, 알림(버전마다 한 번)으로 알리고, 누르면 Play 스토어의 앱 페이지로 갑니다. 설치는 지금처럼 Google Play가 합니다. 알림은 설정 → 앱 업데이트의 스위치로 끌 수 있습니다. GitHub APK 설치본은 바뀌지 않았습니다.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app installed from Google Play now tells you when a new version is out (#284)** — Until now Play installs had no update check, so with Play's auto-update turned off you couldn't tell a new version had shipped. The app now asks the Google Play app on the phone whether a newer version is available (testers see their track's), shows it as a home-screen banner, in Settings → App updates and as one notification per version, and a tap opens the app's Play Store page. Google Play still does the installing. Turn the notification off with the switch in Settings → App updates. GitHub APK installs are unchanged.
<!-- /en -->

## [1.66.0] - 2026-11-18

<!-- ko -->
### 추가
- **휴대폰 앱이 새 버전을 백그라운드에서 자동으로 설치합니다 (#281, GitHub APK 설치본)** — 지금까지는 새 버전 알림을 보고 앱을 열어 '업데이트'를 누르고, 설치 화면에서 한 번 더 눌러야 했습니다. 이제 하루 한 번 확인할 때 새 버전이 있으면 받아서 SHA-256과 서명 키(이 앱과 같은 키인지)를 확인한 뒤, 앱을 쓰지 않을 때 Android 12 이상에서 확인 없이 설치하고 "업데이트했습니다" 알림을 한 번 띄웁니다. Android가 확인을 요구하면(Android 11 이하, '알 수 없는 앱 설치'를 아직 허용하지 않은 경우 등) "설치 준비됨" 알림을 누르면 바로 설치 확인 화면이 뜹니다. 설정 → 앱 업데이트의 '백그라운드에서 자동 설치'로 끌 수 있습니다(기본 켜짐). Play 설치본은 지금처럼 Google Play가 업데이트합니다.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app installs new versions in the background (#281, GitHub APK installs)** — Until now a new version meant a notification, opening the app, tapping Update and confirming in the installer. Now the daily check downloads a new version, verifies its SHA-256 and that it is signed with this app's key, and installs it while you aren't using the app — without a prompt on Android 12 and later — then shows one "Updated" notification. When Android asks for confirmation (Android 11 and earlier, or "Install unknown apps" not yet allowed), tapping the "Ready to install" notification opens the installer's confirmation directly. Turn it off with "Install updates in the background" in Settings → App updates (on by default). Play installs keep updating through Google Play.
<!-- /en -->

## [1.65.3] - 2026-11-17

<!-- ko -->
### 개선
- **휴대폰 앱이 Android 16(API 36)을 타겟팅합니다 (#278)** — Google Play는 새로 올리는 앱에 API 36 이상 타겟팅을 요구해, 이전 빌드로는 비공개 테스트 검토를 보낼 수 없었습니다. 화면·기능은 같습니다. Android 16 태블릿 등 큰 화면에서는 페어링 QR 스캐너가 세로로 고정되지 않고 기기 방향을 따릅니다.
<!-- /ko -->

<!-- en -->
### Improved
- **The phone app now targets Android 16 (API 36) (#278)** — Google Play requires new uploads to target API 36 or higher, so the previous build could not be sent for closed-testing review. Screens and features are unchanged. On large screens such as Android 16 tablets the pairing QR scanner follows the device orientation instead of staying in portrait.
<!-- /en -->

## [1.65.2] - 2026-11-17

<!-- ko -->
### 수정
- **아주 긴 계정 이름 때문에 휴대폰 알림이 사라지던 문제 (#265)** — 앱 푸시는 암호화 한도를 넘으면 본문·제목만 줄였기 때문에, 계정 이름이 비정상적으로 길면 알림이 통째로 버려졌습니다. 이제 계정 이름을 한 줄·64자로 줄여 싣습니다.

### 개선
- **릴리스가 날씨 서버 상태에 막히지 않습니다 (#238)** — 실제 Open-Meteo·MET Norway를 부르는 테스트를 별도 범주(`Network`)로 나눴습니다. 릴리스 빌드는 이 테스트 없이 진행하고, 결과는 막지 않는 별도 단계에 남깁니다. 로컬 `dotnet test`에서는 그대로 함께 돕니다.
- **릴리스 APK가 맞는 앱·채널인지 확인합니다 (#256)** — GitHub 릴리스에 붙는 APK의 패키지명이 `com.jeiel85.aiusage`인지, 앱 내 업데이트가 들어 있는 GitHub 빌드인지(`REQUEST_INSTALL_PACKAGES`) 검사해 다르면 릴리스를 멈춥니다.
- **세션 제목을 만들 때 긴 첫 프롬프트를 통째로 복사하지 않습니다 (#145)** — 80자를 넘는 순간 읽기를 멈추고, 이모지를 반으로 자르지 않습니다. 보이는 제목은 같습니다.
- 호출하는 곳이 없던 코드 세 곳(옛 사용량 적용 함수, 쓰기만 하던 Codex 퍼센트 필드, 옛 업데이트 설치 함수)을 지웠습니다 (#145, #113, #89).
<!-- /ko -->

<!-- en -->
### Fixed
- **Phone alerts no longer vanish because of a very long account name (#265)** — when an app push went over the encryption limit only the body and title were shortened, so an abnormally long account name made the whole alert get dropped. The account name is now cut to one line of 64 characters.

### Improved
- **Releases no longer stall on weather-server outages (#238)** — tests that call the real Open-Meteo and MET Norway APIs are now in their own category (`Network`). The release build runs without them and reports them in a separate, non-blocking step. A local `dotnet test` still runs them.
- **The release APK is checked for the right app and channel (#256)** — the APK attached to the GitHub release must have the package name `com.jeiel85.aiusage` and be the GitHub build with in-app updates (`REQUEST_INSTALL_PACKAGES`); otherwise the release stops.
- **Session titles no longer copy a long first prompt in full (#145)** — reading stops as soon as 80 characters are reached, and an emoji is never cut in half. Titles look the same.
- Removed three pieces of code nothing called (an old usage-apply method, a write-only Codex percent field, an old update-install method) (#145, #113, #89).
<!-- /en -->

## [1.65.1] - 2026-11-17

<!-- ko -->
### 수정
- **같은 Claude 계정을 쓰는 PC들이 휴대폰에서 한 카드로 합쳐집니다 (#275)** — 최근 Claude Code는 로그인 파일(`~/.claude/.credentials.json`)에 조직 ID를 적지 않습니다. 앱은 그 값으로만 계정을 알아봐서, 휴대폰 계정 탭에 Claude 카드가 PC마다 따로 "계정을 확인할 수 없어 PC별로 표시"로 나왔습니다. 이제 Claude Code가 계정 정보를 두는 `~/.claude.json`에서도 읽어, PC 3대 중 1대가 계정 A·2대가 계정 B면 카드 2개로 보입니다. 같은 계정의 PC들이 모두 이 버전이어야 합쳐집니다.
- **PC 간 동기화가 다른 계정의 PC까지 한 계정으로 묶던 문제 (#275)** — 같은 원인으로 공유 폴더·동기화 코드 동기화가 모든 PC를 한 계정으로 보아, 다른 계정 PC의 오늘 토큰을 더하거나 API 조회가 실패할 때 다른 계정의 할당량을 대신 보여 줄 수 있었습니다. 이제 계정별로 나뉩니다. 사용량 기록의 계정 구분, 계정 전환 감지, 같은 ntfy 토픽을 쓰는 다른 계정 알림의 구분도 함께 바로잡힙니다.
- 계정을 모르던 동안 쌓인 Claude 사용량 기록(차트·자동 목표)은 그 PC가 처음 알게 된 계정으로 이어지므로 초기화되지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **PCs on the same Claude account merge into one card on the phone again (#275)** — recent Claude Code no longer writes the organization ID to its login file (`~/.claude/.credentials.json`), which is the only place the app looked. The account stayed unknown, so the phone's Accounts tab showed one Claude card per PC marked "Account not identified — shown per PC". The app now also reads `~/.claude.json`, where Claude Code keeps the account profile: one PC on account A and two on account B now show two cards. All PCs on an account need this version to merge.
- **PC-to-PC sync no longer lumps different accounts together (#275)** — for the same reason, shared-folder and sync-code sync treated every PC as one account, so it could add another account's tokens to today's total or show another account's quota when the API call failed. Sync is now split by account again, and so are usage history, account-switch detection and alerts from different accounts on one ntfy topic.
- Claude usage history recorded while the account was unknown (chart, auto goal) carries over to the first account the PC identifies, so it does not reset.
<!-- /en -->

## [1.65.0] - 2026-11-16

<!-- ko -->
### 추가
- **PC에 이름을 붙일 수 있습니다 (#271)** — 설정 → 연결 탭 맨 위 '이 PC 이름'에 적은 이름이 휴대폰 앱·다른 PC의 동기화 목록·공유 폴더 동기화·ntfy 알림(본문 끝 "— 이름")에 `DESKTOP-…` 대신 보입니다. 비우면 지금처럼 컴퓨터 이름을 씁니다. 바꾸면 다시 시작하지 않아도 1분 안에 휴대폰과 다른 PC에 반영됩니다(휴대폰은 페어링 때 받은 이름을 그대로 두던 것을 이제 연결할 때마다 갱신합니다).
- **휴대폰에서 PC별 별칭 (#271)** — 휴대폰 앱 PC 탭의 ⋮ 메뉴 → '이름 바꾸기'로 그 휴대폰에서만 쓰는 이름을 붙입니다. 별칭은 PC 목록·계정 카드의 PC 칩·알림·알림센터에 우선 보이고, PC 카드에는 PC가 보내는 이름도 함께 보입니다. 칸을 비우면 PC 이름으로 돌아갑니다.
<!-- /ko -->

<!-- en -->
### Added
- **Name your PC (#271)** — the new "This PC's name" field at the top of Settings → Link replaces `DESKTOP-…` on the phone app, other PCs' sync lists, shared-folder sync and ntfy alerts (the "— name" line). Leave it empty to keep the computer name. A change reaches phones and other PCs within a minute without a restart (the phone used to keep the name it got at pairing; it now updates it on every connection).
- **Per-PC aliases on the phone (#271)** — PCs tab → ⋮ → Rename gives a PC a name used on that phone only. The alias shows first in the PC list, the account cards' PC chips, alerts and the notification center, and the PC card still shows the name the PC sends. Clear the field to go back to the PC's name.
<!-- /en -->

## [1.64.0] - 2026-11-16

<!-- ko -->
### 추가
- **휴대폰 앱 게이지에도 시간선이 보입니다 (#269)** — PC 팝업처럼 각 게이지에 이번 창이 얼마나 흘렀는지 알려 주는 흰 세로 마커를 그립니다. 막대가 마커보다 앞서 있으면 이번 창을 평소보다 빨리 쓰고 있다는 뜻입니다. 5시간·주간 창과 추가 한도는 PC가 보내는 창 길이로, OpenCode는 롤링 5시간·주간 7일·월간(초기화 한 달 전부터)으로, Antigravity는 창 종류(주간·5시간)로 위치를 잡습니다. 창 길이를 모르거나 이미 초기화된 창에는 위치를 지어내지 않고 마커를 그리지 않습니다. PC 쪽 변경은 없어 예전 PC와도 그대로 동작합니다.
<!-- /ko -->

<!-- en -->
### Added
- **Time-line marker on the phone's gauges (#269)** — like the PC popup, each gauge now has a white vertical marker showing how much of the window has passed. A bar ahead of its marker means you're using this window faster than an even pace. The position uses the window length the PC already sends for 5-hour/weekly and extra limits, OpenCode's rolling 5 hours, weekly 7 days and monthly (from one month before the reset), and Antigravity's window kind (weekly, 5h). When the length is unknown or the window has already reset, no marker is drawn rather than a guessed one. Nothing changed on the PC, so older PCs work as before.
<!-- /en -->

## [1.63.1] - 2026-11-16

<!-- ko -->
### 개선
- **Codex도 휴대폰에서 계정 이름으로 보입니다 (#266)** — v1.62.0에서 알림을 계정 이름으로 구분했지만 Codex는 이름이 없어 PC 이름이 보였습니다. 이제 Codex 로그인 정보의 이름을 휴대폰 계정 카드·알림·알림센터에 보입니다. 이메일은 보내지 않고(이름을 정하지 않아 이메일만 있는 계정은 지금처럼 PC 이름), ntfy 토픽에도 넣지 않습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Codex accounts are named on the phone too (#266)** — v1.62.0 named alerts by account, but Codex had no name so the PC was shown. The phone's account card, alerts and notification center now show the name from the Codex login. Emails are never sent (an account with only an email still shows the PC), and nothing is added to the ntfy topic.
<!-- /en -->

## [1.63.0] - 2026-11-16

<!-- ko -->
### 추가
- **휴대폰 앱: 샘플 데이터로 둘러보기 (#261)** — PC를 연결하기 전에도 앱이 무엇을 보여 주는지 볼 수 있습니다. 첫 화면의 **샘플 데이터로 둘러보기**를 누르면 계정·PC 화면을 예시 PC 3대의 사용량으로 보여 줍니다. 위쪽 안내에서 **끝내기**를 누르거나 뒤로 가기를 하면 돌아오고, PC를 추가하면 샘플은 사라집니다. 샘플은 화면에만 보이며 PC·네트워크·알림 기록에는 아무것도 남기지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Phone app: Try with sample data (#261)** — see what the app shows before pairing a PC. **Try with sample data** on the first screen fills the Accounts and PCs tabs with three example PCs. **End** in the banner (or Back) returns, and adding a PC replaces the sample. The sample is only shown on screen; nothing is stored, sent or added to the alert history.
<!-- /en -->

## [1.62.0] - 2026-11-16

<!-- ko -->
### 개선
- **휴대폰 알림이 PC 대신 계정으로 구분됩니다 (#262)** — 알림 위의 작은 글씨가 보낸 PC 이름이 아니라 그 알림의 계정 이름(예: `김민준 · Acme Corp`)으로 바뀌고, 알림 색이 서비스 색(Claude 주황, Codex 초록)으로 칠해집니다. 알림센터에도 계정 이름이 보입니다. 계정 정보는 암호화된 앱 푸시에만 실리고 ntfy 토픽에는 보내지 않습니다. Codex는 표시할 이름이 이메일뿐이라 지금처럼 PC 이름이 보입니다.
- **알림 문구를 다시 썼습니다 (#262)** — 제목만 봐도 무엇이 몇 %인지 알 수 있게 `Claude 90% · 5시간 한도`처럼 바꾸고, 본문에는 `15:30 초기화 · 3h 12m 남음`처럼 초기화 시각을 적습니다(Windows 알림·ntfy·휴대폰 공통, 4개 언어).

### 수정
- 사용량 알림 본문에 점이 두 번 찍히던 문제(`· · 3h 12m 후 초기화`)와 조기 소진 알림 본문이 `(원래 초기화:  · 3h 후 초기화)`로 깨지던 문제를 고쳤습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Phone alerts now name the account, not the PC (#262)** — the small text above an alert is the account it is about (e.g. `Jane Doe · Acme Corp`) instead of the PC that sent it, and alerts are tinted with the service's color (Claude orange, Codex green). The notification center shows the account too. The account travels only in the encrypted app push, never the ntfy topic. Codex has no display name other than an email, so Codex alerts still show the PC.
- **Rewritten alert text (#262)** — titles say what and how much at a glance (`Claude 90% · 5h limit`) and the body gives the reset time (`Resets at 15:30 · 3h 12m left`). Applies to Windows notifications, ntfy and the phone, in all four languages.

### Fixed
- Usage alerts printed a doubled separator (`· · resets 3h 12m`), and the early-exhaustion body was garbled (`(original reset:  · resets 3h)`).
<!-- /en -->

## [1.61.1] - 2026-11-16

<!-- ko -->
### 내부
- **Google Play용 빌드에 업로드 키 서명을 붙였습니다 (#256)** — Play 빌드는 GitHub 빌드와 다른 키(Play 업로드 키)로 서명됩니다. 릴리스마다 서명된 Play 번들도 함께 만들어집니다(Play Console 업로드용, GitHub 릴리스에는 붙지 않음). 앱 기능과 GitHub APK는 바뀐 점이 없습니다.
<!-- /ko -->

<!-- en -->
### Internal
- **The Google Play build is now signed with its upload key (#256)** — a different key from the GitHub build's. Each release also produces a signed Play bundle (for Play Console upload; not attached to the GitHub release). No app changes; the GitHub APK is unchanged.
<!-- /en -->

## [1.61.0] - 2026-11-16

<!-- ko -->
### 변경
- **휴대폰 앱을 GitHub 빌드와 Google Play 빌드로 나눴습니다 (#257)** — Google Play 출시를 준비하는 작업입니다. Play에서 받는 앱은 Play가 업데이트하므로 앱 안 업데이트 기능과 그 권한을 뺐습니다(Play 정책). GitHub Releases의 APK는 **지금과 똑같이** 앱 안에서 새 버전을 확인하고 설치합니다.
  - 두 빌드는 서명 키가 달라 서로 업데이트되지 않습니다. 나중에 Play 버전으로 바꾸려면 GitHub 버전을 지우고 Play에서 설치한 뒤 PC를 다시 연결해야 합니다.
  - Play 버전은 아직 출시되지 않았습니다. 지금 설치본은 그대로 쓰시면 됩니다.
<!-- /ko -->

<!-- en -->
### Changed
- **The phone app now comes as a GitHub build and a Google Play build (#257)** — groundwork for a Play release. Play updates the apps it installs, so the Play build leaves out the in-app updater and its permission (Play policy). The APK on GitHub Releases **works as before**: it checks for and installs new versions itself.
  - The two builds are signed with different keys, so neither updates the other. To switch to the Play version later, uninstall the GitHub version, install from Play and add your PCs again.
  - The Play version is not out yet. Keep using your current install.
<!-- /en -->

## [1.60.0] - 2026-11-15

<!-- ko -->
### 변경
- **휴대폰 앱의 패키지 이름이 `com.jeiel85.aiusage`로 바뀌었습니다 (#254)** — Google Play 출시에 앞서 앱 패키지 이름을 정리했습니다. Android는 패키지 이름이 다르면 다른 앱으로 보기 때문에, 이번 버전은 기존 앱의 **업데이트가 아니라 새 앱으로** 설치됩니다.
  - **옮기는 방법**: 새 앱을 설치합니다. 기존 앱의 업데이트 알림으로 받아도 새 앱으로 따로 설치됩니다. PC 트레이의 '휴대폰 연결'로 PC를 다시 추가한 다음 기존 앱을 삭제하세요. 연결한 PC, 설정, 알림 기록은 옮겨지지 않습니다.
  - 기존 앱이 남아 있으면 새 앱 홈에 **이전 앱 삭제** 안내가 뜹니다. 두 앱이 모두 연결돼 있으면 같은 알림이 두 번 오기 때문입니다.
  - PC 앱에는 바뀐 점이 없습니다. PC의 휴대폰 연결 창 '연결된 휴대폰'에 남은 기존 항목은 **연결 해제**하세요. ntfy 앱에 기존 앱의 구독이 남아 있으면 ntfy에서 지우면 됩니다.
<!-- /ko -->

<!-- en -->
### Changed
- **The phone app's package name is now `com.jeiel85.aiusage` (#254)** — the package name was settled ahead of a Google Play release. Android treats a different package name as a different app, so this version installs **as a new app, not as an update** of the old one.
  - **To move over**: install the new app (the old app's update prompt also installs it as a separate app), add your PCs again with Connect phone in the PC tray, then uninstall the old app. Paired PCs, settings and alert history do not carry over.
  - While the old app is still installed, the new app shows a **Remove old app** notice on its home screen — with both paired, every alert would arrive twice.
  - Nothing changes in the PC app. In the PC's Connect phone window, **Disconnect** the old entry under Connected phones. If the ntfy app still lists the old app's subscription, delete it there.
<!-- /en -->

## [1.59.2] - 2026-11-15

<!-- ko -->
### 개선
- **휴대폰 연결 QR이 훨씬 잘 찍힙니다 (#251)** — 연결 QR에는 PC로 가는 경로가 모두 들어가 칸이 77~109개로 촘촘합니다. 지금까지는 이 QR을 작은 칸에 줄여 그려서 칸 하나가 2픽셀 안팎이었고, 그마저 굵기가 들쭉날쭉해 휴대폰을 아주 가까이 대야 겨우 읽혔습니다.
  - **PC**: QR을 더 크게(최대 360) 그리고, 칸 하나가 화면 픽셀 정수배가 되도록 1:1로 표시합니다. 화면 배율(125%·150% 등)이 바뀌면 다시 그립니다. 같은 조건의 인식 시뮬레이션에서 예전 QR은 휴대폰을 아주 가까이 대야 읽혔지만, 새 QR은 그 절반쯤 떨어진 거리에서도 읽힙니다.
  - **휴대폰 앱**: 'QR 스캔' 화면이 초점을 계속 맞추고(연속 초점), 밝기를 화면 가운데 QR 기준으로 맞춥니다. 어두운 창 속 흰 QR이 하얗게 날아가지 않습니다.
  - 휴대폰 기본 카메라로 찍어도 앱 연결 화면이 열립니다. 앱 안 스캐너가 잘 안 될 때 써 보세요.
<!-- /ko -->

<!-- en -->
### Improved
- **The phone pairing QR is much easier to scan (#251)** — the pairing QR carries every path to the PC, so it is dense (77–109 modules). It used to be shrunk into a small box, leaving each module about 2 pixels wide and unevenly sized, so the phone had to be held very close to read it.
  - **PC**: the QR is larger (up to 360) and drawn 1:1 with every module an exact whole number of screen pixels. It is redrawn when the display scale (125%, 150%, …) changes. In a scan simulation under the same conditions, the old QR only read with the phone very close; the new one reads from about twice that distance.
  - **Phone app**: the Scan QR screen now focuses continuously and meters on the QR in the middle, so the white code on the dark window no longer blows out.
  - The phone's own camera app also opens the pairing screen, if the in-app scanner struggles.
<!-- /en -->

## [1.59.1] - 2026-11-15

<!-- ko -->
### 개선
- **휴대폰 앱 업데이트를 설정에서 바로 설치합니다 (#247)** — 지금까지는 설정에서 '지금 확인'으로 새 버전을 찾아도, 설정에서 나와 홈 위쪽 배너를 다시 눌러야 설치할 수 있었습니다. 이제 '지금 확인'으로 새 버전을 찾으면 업데이트 창이 그 자리에서 바로 열립니다. 새 버전이 있으면 설정의 업데이트 카드에 **새 버전 — 업데이트** 버튼도 보입니다. 홈 배너와 같은 창이라 어느 쪽에서 눌러도 똑같이 설치됩니다.

### 수정
- **PC 탭의 ⋮ 메뉴가 카드 글자를 가리는 것처럼 보이던 문제를 고쳤습니다 (#248)** — 메뉴가 카드와 같은 색이라 카드에 구멍이 뚫린 것처럼 보였습니다. 이제 메뉴가 테두리와 그림자가 있는 밝은 창으로 뜨고, 삭제 아이콘이 붙습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Phone app updates install straight from Settings (#247)** — until now, finding a new version with Check now in Settings still meant leaving Settings and tapping the banner at the top of the home screen. Check now now opens the update dialog right away when it finds a new version, and the update card in Settings shows a **new version — Update** button whenever one is available. It is the same dialog as the home banner, so either way installs the same.

### Fixed
- **The ⋮ menu on the PCs tab no longer looks like it covers the card's text (#248)** — the menu had the card's own colour, so it looked like a hole cut into the card. It now opens as a lighter popup with a border and shadow, with a delete icon.
<!-- /en -->

## [1.59.0] - 2026-11-15

<!-- ko -->
### 개선
- **휴대폰 앱 화면을 더 가볍고 읽기 쉽게 다듬었습니다 (#244)**
  - **계정 카드**: 사용량 막대 하나가 세 줄에서 두 줄로 줄었습니다. 창 이름과 초기화 시각이 한 줄에, 퍼센트는 오른쪽에 크게 표시됩니다. 퍼센트는 70%부터 막대와 같은 색(주황·빨강)으로 바뀌어 급한 항목이 바로 보입니다.
  - 서비스마다 색이 다른 머리글자 아이콘이 붙어 카드를 한눈에 구분할 수 있습니다. 오늘 사용량과 PC 목록은 구분선 아래로 옮겼습니다.
  - **위쪽**: 탭이 알약 모양 전환 버튼으로 바뀌었고, 제목 아래에 "PC 3대 중 1대 연결됨" 같은 연결 요약이 보입니다. PC 추가는 + 아이콘으로 옮겼습니다.
  - **PC 탭**: 연결 상태가 색 배지(연결됨·다시 시도 중·연결 안 됨)로 보입니다. '삭제'는 실수로 누르지 않도록 ⋮ 메뉴 안으로 넣었고, 목록 끝에 'PC 추가' 버튼이 생겼습니다.
  - 설정과 알림센터도 같은 카드·배지·스위치 모양으로 맞췄습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **The phone app looks lighter and reads faster (#244)**
  - **Account cards**: each usage bar now takes two lines instead of three — the window name and reset time on one line with the percentage large at the right, the bar below. From 70% the percentage takes the bar's colour (amber, red), so the urgent one stands out.
  - Each service has a coloured initial, so cards are told apart at a glance. Today's totals and the PC list sit below a divider.
  - **Top bar**: the tabs are now a pill-shaped switch, and a line under the title sums up the connections ("1 of 3 PCs live"). Adding a PC moved to a + icon.
  - **PCs tab**: the connection state is a coloured badge (live, retrying, not connected). Remove moved into the ⋮ menu so it isn't tapped by accident, and the list ends with an Add PC button.
  - Settings and the notification center use the same cards, badges and switches.
<!-- /en -->

## [1.58.2] - 2026-11-15

<!-- ko -->
### 수정
- **휴대폰의 ntfy에 이 앱 구독이 두 개씩 남던 문제를 고쳤습니다 (#242)** — 앱을 지우고 다시 설치하거나 알림을 다시 등록하면, 예전 등록이 ntfy에 그대로 남아 '구독한 주제'에 같은 앱이 여러 번 보였습니다. 이제 다시 등록할 때 이전 등록을 먼저 해제하고, 예전 등록으로 알림이 오면 그 등록을 ntfy에서 지웁니다.
  - 이미 남아 있는 예전 구독은 그쪽으로 알림이 한 번 오면 저절로 사라집니다. 바로 지우려면 ntfy에서 길게 눌러 구독을 취소해도 됩니다.
  - PC 설정의 휴대폰 목록에 같은 휴대폰이 두 번 보이면, 예전 것(마지막 접속이 오래된 것)을 해제해 주세요.
<!-- /ko -->

<!-- en -->
### Fixed
- **The phone's ntfy no longer keeps two subscriptions for this app (#242)** — after reinstalling the app or turning alerts on again, the old registration stayed in ntfy, so the same app showed up more than once under subscribed topics. The app now unregisters the previous registration before registering again, and removes an old registration from ntfy when an alert arrives on it.
  - An old subscription that is already there disappears the next time an alert reaches it. To remove it now, long-press it in ntfy and unsubscribe.
  - If the phone list in the PC's settings shows the same phone twice, revoke the older one (the one last seen longer ago).
<!-- /en -->

## [1.58.1] - 2026-11-14

<!-- ko -->
### 개선
- **휴대폰 앱이 이제 정식 서명으로 배포되고, 앱 안에서 자동 업데이트됩니다 (#240)** — 지금까지 릴리스의 휴대폰 앱(APK)은 빌드할 때마다 서명 키가 바뀌는 임시(디버그) 서명이라, 새 버전이 나와도 앱 안에서 업데이트할 수 없었습니다. 이번 버전부터 고정된 정식 키로 서명하고, 앱이 하루 한 번 확인하는 `update.json`도 함께 올라갑니다.
  - **한 번만 직접 다시 설치해 주세요**: 지금 쓰는 앱(디버그 서명)은 Android가 서명이 다른 APK를 업데이트로 받아 주지 않습니다. 앱을 지우고 이 릴리스의 `ClaudeUsageTray-Mobile.apk`를 설치한 뒤 PC를 다시 추가하면, 그다음 버전부터는 앱 안에서 **업데이트**를 눌러 설치됩니다. 앱의 업데이트 창도 이 방법을 안내합니다.
  - 정식 빌드는 크기를 줄이는 최적화(R8)를 거쳐 APK가 더 작습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **The phone app is now properly signed and updates itself from inside the app (#240)** — until now the phone app (APK) in each release was signed with a temporary (debug) key that changed with every build, so new versions could not be installed as in-app updates. From this version on it is signed with a fixed release key, and the `update.json` the app checks once a day is published with it.
  - **Reinstall once by hand**: Android won't accept an update signed with a different key than the installed (debug-signed) app. Uninstall the app, install this release's `ClaudeUsageTray-Mobile.apk` and add your PCs again; from the next version on, tap **Update** inside the app. The app's update dialog explains this too.
  - The release build is optimized (R8), so the APK is smaller.
<!-- /en -->

## [1.58.0] - 2026-11-14

<!-- ko -->
### 추가
- **휴대폰 앱에 알림센터가 생겼습니다 (#235)** — 홈 위쪽 종 아이콘을 누르면 PC가 보낸 휴대폰 알림을 최신순으로 다시 볼 수 있습니다. 알림창에서 지운 알림이나, 앱 알림 권한이 꺼져 있어 뜨지 않았던 알림도 여기에 남습니다.
  - 마지막으로 열어 본 뒤 새로 온 알림은 종 아이콘에 개수로 표시되고, 목록에서 **새 알림**으로 구분됩니다.
  - 알림마다 종류·보낸 PC·시각·내용이 보이고, 링크가 있는 알림(날씨)은 눌러서 예보를 엽니다. **모두 지우기**로 비울 수 있습니다.
  - 최근 30일·최대 200건을 이 휴대폰에만 보관합니다(PC나 다른 곳으로 보내지 않습니다). 설정에서 끈 종류와, 여러 PC가 보낸 같은 경고의 중복은 남기지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app has a notification center (#235)** — tap the bell at the top of the home screen to see the alerts your PCs sent, newest first. Alerts you swiped away, or that never showed because the app's notifications were off, are still there.
  - Alerts that arrived since you last opened it are counted on the bell and marked **New** in the list.
  - Each alert shows its kind, the PC that sent it, the time and the text; alerts with a link (weather) open the forecast when tapped. **Clear all** empties the list.
  - The last 30 days (up to 200 alerts) are kept on this phone only — nothing is sent anywhere. Kinds you turned off in Settings, and the same alert sent by several PCs, are not kept twice.
<!-- /en -->

## [1.57.1] - 2026-11-14

<!-- ko -->
### 수정
- **사용량 팝업에서 창 이름이 퍼센트와 겹치던 문제를 고쳤습니다 (#234)** — v1.56.0에서 글씨를 키운 뒤, 초기화 시각이 길게 붙으면 "7일 윈도우25%"처럼 창 이름이 퍼센트 위로 겹쳐 보였습니다(Claude 5시간·7일, Codex 단기·장기).
  - 창 이름은 이제 줄어들지 않고 항상 온전히 보입니다.
  - 초기화 문구는 다른 줄들과 같은 크기로 맞췄고, 그래도 자리가 모자라면(일본어·영어 이름, "(예상)" 표기 등) 시각을 자르지 않고 오른쪽 아래 줄로 넘깁니다. 이때 "(11-21 22:04)" 같은 날짜·시각은 둘로 갈리지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Window names no longer overlap the percentage in the usage popup (#234)** — after v1.56.0 enlarged the text, a long reset time could push the window name on top of the percentage ("7-Day Window25%") on the Claude 5-hour/7-day and Codex short/long rows.
  - The window name now always shows in full.
  - The reset text is back to the same size as the other rows; if it still doesn't fit (Japanese/English names, the "(estimated)" note), it wraps to a right-aligned second line instead of being cut off, and a date-time like "(11-21 22:04)" stays together.
<!-- /en -->

## [1.57.0] - 2026-11-14

<!-- ko -->
### 수정
- **QR 연결 창이 메인 팝업 뒤에 숨던 문제 (#232)** — 설정 → 연결 → **휴대폰 연결… (QR 표시)**를 누르면 QR 창이 맨 앞에 뜹니다. 지금까지는 QR 창이 열리는 순간 설정 창이 스스로 숨고, 그 바람에 사용량 팝업이 다시 앞으로 올라와 QR 창을 가렸습니다. 이제 설정 창은 QR 창 같은 자기 창이 열려 있는 동안 숨지 않고, QR 창을 닫으면 설정 창으로 돌아옵니다.

### 참고
- 1.54.0·1.55.0·1.56.0은 따로 배포되지 않았습니다. 아래 세 버전의 변경 내용(Cloudflare Tunnel 연결, 휴대폰 앱 자동 업데이트·설정 화면 등)이 이번 릴리스에 함께 들어 있습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The QR pairing window opened behind the main popup (#232)** — Settings → Connect → **Connect phone… (show QR)** now opens the QR window in front. Before, the Settings window hid itself the moment the QR window opened, and the usage popup came back to the front and covered it. Settings now stays open while one of its own windows (like the QR window) is open, and you return to Settings when you close it.

### Note
- 1.54.0, 1.55.0 and 1.56.0 were not released on their own. Their changes (Cloudflare Tunnel connections, phone app self-update and Settings screen, and more — see below) ship in this release.
<!-- /en -->

## [1.56.0] - 2026-11-14

<!-- ko -->
### 추가
- **휴대폰 앱에 설정 화면이 생겼습니다 (#230)** — 홈 위쪽 톱니바퀴를 누르면 열립니다. Homebase 앱과 같은 구성입니다.
  - **알림**: 휴대폰 알림 켜기와 받을 알림 종류. '알림' 탭에 있던 것을 옮겨서, 홈 탭은 **계정·PC** 두 개가 됩니다(좌우로 밀어 넘기기는 그대로).
  - **화면**: 초기화 시각을 "2h 13m 후" 대신 "오후 3:20"처럼 시각으로 보기(오늘이 아니면 날짜도), 앱을 보는 동안 화면 켜 두기(남는 휴대폰을 사용량 화면으로 세워 둘 때), 앱 언어(Android 13 이상 — Android 설정의 앱 언어 화면을 엽니다).
  - **업데이트**: 앱 업데이트 켜기/끄기·지금 확인·설치된 버전(#228).
  - **정보**: 이 버전의 변경 내용, PC 프로그램 받기, GitHub 저장소, 문제 신고(앱·Android 버전을 미리 채움), 오픈소스 라이선스, 데이터 처리 안내.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app has a Settings screen (#230)** — tap the gear at the top of the home screen. Same layout as the Homebase app.
  - **Notifications**: turn phone alerts on and pick which kinds to receive. Moved from the Alerts tab, so the home screen now has two tabs, **Accounts** and **PCs** (swiping still works).
  - **Display**: show reset times as clock times ("resets 3:20 PM", with the date when it isn't today) instead of "resets in 2h 13m"; keep the screen on while the app is open (for a spare phone standing as a usage display); app language (Android 13+, opens Android's per-app language screen).
  - **Updates**: app updates on/off, check now, installed version (#228).
  - **About**: what's new in this version, get the PC app, GitHub repository, report a problem (app and Android versions filled in), open-source licenses, how data is handled.
<!-- /en -->

## [1.55.0] - 2026-11-14

<!-- ko -->
### 추가
- **휴대폰 앱이 스스로 새 버전을 확인하고 업데이트합니다 (#228)** — Homebase·Markleaf 앱과 같은 방식입니다.
  - 하루 한 번 GitHub Releases에서 새 버전을 확인하고, 새 버전이 나오면 계정 탭 위 배너와 Android 알림(버전당 한 번)으로 알립니다.
  - 배너나 알림을 누르면 변경 내용을 보고 **업데이트**를 누를 수 있습니다. 앱이 APK를 받아 SHA-256을 대조한 뒤 Android 설치 화면으로 넘깁니다. 설치는 내가 누를 때만 진행됩니다.
  - 알림 탭 → **앱 업데이트**에서 끄거나 **지금 확인**할 수 있습니다.
  - **처음 한 번은 직접 설치해야 합니다**: Android는 같은 서명 키로 만든 APK만 업데이트로 설치합니다. 앱 서명 키를 등록한 뒤 나오는 첫 정식 서명 APK를 한 번 지우고 다시 설치하면(연결한 PC는 다시 추가), 그다음부터 앱 안에서 업데이트됩니다. 지금의 임시(디버그) 서명 앱에서는 업데이트 창이 이 방법을 안내합니다. 서명 키 준비 방법은 `docs/MOBILE_UPDATES.md`에 있습니다.
<!-- /ko -->

<!-- en -->
### Added
- **The phone app checks for new versions and updates itself (#228)** — the same way the Homebase and Markleaf apps do.
  - Once a day it checks GitHub Releases. When a new version is out, it shows a banner above the Accounts tab and an Android notification (once per version).
  - Tap the banner or notification to see what changed and tap **Update**. The app downloads the APK, checks its SHA-256 and hands it to the Android installer. Nothing installs until you tap.
  - Turn it off or **Check now** under Alerts → **App updates**.
  - **Install manually once**: Android only installs an update signed with the same key. After the app signing key is set up, uninstall once and install the first properly signed APK (paired PCs need to be added again); from then on updates install from inside the app. On the current temporary (debug-signed) app, the update dialog explains this. Setting up the signing key is described in `docs/MOBILE_UPDATES.md`.
<!-- /en -->

## [1.54.0] - 2026-11-14

<!-- ko -->
### 추가
- **Tailscale 없이 밖에서도 휴대폰·다른 PC가 연결됩니다 — Cloudflare Tunnel (#225)** — 설정 → **연결** → **밖에서도 연결 (Cloudflare Tunnel)**을 켜면 이 앱이 Cloudflare의 `cloudflared`를 함께 실행해, 집 밖의 휴대폰(LTE 등)에서도 사용량을 실시간으로 봅니다. Homebase와 같은 방식입니다.
  - **포트·방화벽 설정이 필요 없습니다**: 이 PC가 Cloudflare로 바깥 연결만 엽니다.
  - **계정 없이 바로 쓸 수 있습니다**: 기본은 임시 주소(`*.trycloudflare.com`)이며, 이 앱을 다시 시작할 때마다 주소가 바뀝니다. 휴대폰 알림(ntfy 앱)이 켜져 있으면 PC가 새 주소를 서명된 푸시로 보내 휴대폰이 알아서 따라갑니다(화면에 알림은 뜨지 않습니다).
  - **고정 주소도 됩니다**: Cloudflare 계정·도메인이 있으면 "고정 주소 사용"에 터널 토큰과 호스트명을 넣으세요. 토큰은 이 Windows 사용자만 풀 수 있게 암호화해 저장합니다.
  - `cloudflared`가 없으면 같은 줄의 **설치 (winget)** 버튼으로 설치합니다(Windows가 관리자 승인을 물을 수 있습니다).
  - 휴대폰 앱은 같은 Wi-Fi → Tailscale(켜져 있을 때) → Cloudflare 순으로 되는 경로를 자동으로 고릅니다. PC 동기화 코드도 Cloudflare 경로로 연결됩니다.
  - 주의: 터널 주소를 아는 사람은 PC 이름·앱 버전을 볼 수 있습니다. 사용량을 보려면 QR의 1회용 코드(5분)로 받은 토큰이 있어야 합니다.

### 개선
- **휴대폰 앱의 계정·PC·알림 탭을 좌우로 밀어 넘길 수 있습니다 (#227)** — 탭을 눌러도 되고, 화면을 옆으로 밀어도 됩니다. 탭마다 스크롤 위치가 따로 유지됩니다.
<!-- /ko -->

<!-- en -->
### Added
- **Phones and other PCs connect from anywhere without Tailscale — Cloudflare Tunnel (#225)** — Turn on Settings → **Connect** → **Connect from anywhere (Cloudflare Tunnel)** and this app runs Cloudflare's `cloudflared` alongside, so a phone away from home (mobile data, etc.) sees usage live. Same approach as Homebase.
  - **No port or firewall setup**: this PC only dials out to Cloudflare.
  - **Works without an account**: by default it uses a temporary address (`*.trycloudflare.com`) that changes each time this app restarts. With phone alerts (the ntfy app) on, the PC sends the new address in a signed push and the phone follows it on its own (no notification is shown).
  - **Fixed address too**: with a Cloudflare account and domain, enter the tunnel token and hostname under "Use a fixed address". The token is stored encrypted so only this Windows user can read it.
  - If `cloudflared` is missing, the **Install (winget)** button on the same line installs it (Windows may ask for administrator approval).
  - The phone app picks the path that works: same Wi-Fi → Tailscale (when on) → Cloudflare. PC sync codes also connect over Cloudflare.
  - Note: anyone who knows the tunnel address can see the PC name and app version. Seeing usage needs the token issued for the QR's one-time code (5 minutes).

### Improved
- **Swipe between the phone app's Accounts, PCs and Alerts tabs (#227)** — tap a tab or swipe sideways. Each tab keeps its own scroll position.
<!-- /en -->

## [1.53.0] - 2026-11-14

<!-- ko -->
### 추가
- **휴대폰(Android) 앱에서 여러 PC의 사용량을 계정 단위로 실시간으로 봅니다 (#220)** — 설정 → **연결** → **이 PC에 연결 허용**을 켜고 **휴대폰 연결… (QR 표시)**를 누르면 QR이 나옵니다. 휴대폰 앱으로 스캔하면 그 PC가 등록되고, 앱이 화면에 보이는 동안 사용량이 바뀔 때마다 바로 반영됩니다. 연결 구조는 Homebase의 휴대폰 연동을 그대로 따릅니다.
  - **계정 단위로 묶입니다**: 같은 계정을 쓰는 PC들은 한 카드로 합쳐집니다(PC 3대 중 2대가 계정 A, 1대가 계정 B면 카드 2개). 할당량은 가장 최근에 관측한 PC 값을 쓰고, 오늘 토큰은 PC마다 더합니다. Claude는 계정(조직+사용자), Codex는 로그인 계정으로 구분하며, 계정을 알 수 없는 Antigravity·OpenCode는 잘못 합치지 않도록 PC별로 따로 보입니다.
  - **중계 서버 없이 직접 연결합니다**: 같은 Wi-Fi에서는 QR에 담긴 PC 인증서만 믿는 TLS로, 밖에서는 Tailscale로 붙습니다.
  - **보안**: QR 코드는 5분·1회용이고 5분에 10번 틀리면 잠깁니다. PC는 토큰의 해시만 저장하고, 원시 계정 ID·이메일은 휴대폰에 보내지 않습니다.
  - **방화벽**: 연결 창의 **방화벽 규칙 추가(관리자)**를 한 번 누르면 이 exe·포트로 한정한 규칙(LAN은 '개인' 네트워크에서만)을 넣습니다. 기본은 꺼져 있고, 켜야 포트(47830)를 엽니다.
  - **휴대폰 앱 설치**: 이 릴리스의 `ClaudeUsageTray-Mobile.apk`를 휴대폰에서 받아 설치합니다(Android 8.0+). 앱이 없을 때 PC의 QR을 휴대폰 카메라로 찍으면 설치 안내 페이지가 열립니다.
- **QR 연결만으로 휴대폰 알림까지 연결됩니다 (#222)** — 휴대폰에 ntfy 앱이 있으면 PC를 QR로 연결하는 순간 알림도 켜집니다. 토픽 이름을 정하거나 입력할 필요가 없습니다.
  - 사용량 경고·조기 소진·레이트 리밋·초기화·날씨 알림이 휴대폰 앱으로 옵니다. 내용은 PC에서 종단 암호화(RFC 8291)되어 ntfy 서버는 암호문만 봅니다.
  - 여러 PC가 같은 계정의 같은 사건을 보내도 휴대폰에는 한 번만 뜹니다.
  - 앱의 **알림** 탭에서 받을 알림 종류를 고르면 PC가 보내기 전에 거릅니다.
  - **기존 ntfy 토픽 이전**: 앱 알림을 받는 휴대폰이 있으면 PC는 평문 토픽으로 보내지 않습니다. 토픽은 앱 알림이 실패하거나 앱이 없을 때(iOS 등)의 대체 경로로만 쓰입니다. 설정 → 알림에 지금 어느 경로로 가는지 표시됩니다.
- **공유 폴더 없이 '동기화 코드'로 PC끼리 사용량을 합칩니다 (#223)** — 한 PC의 설정 → 연결 → **이 PC의 동기화 코드 복사**를 누르고, 다른 PC의 같은 화면에 붙여 넣으면 두 PC가 직접 연결됩니다.
  - 한 PC에만 연결해도 그룹 전체가 공유됩니다(B·C가 A에 연결하면 B와 C도 서로의 값을 받습니다).
  - **Claude Code가 없는 PC도** 그룹의 다른 PC가 본 Claude 사용량을 보여 줍니다.
  - 같은 Wi-Fi·LAN이나 Tailscale로 닿아야 합니다. 다른 네트워크의 PC는 기존 공유 폴더 동기화를 함께 쓸 수 있고, 두 경로의 값은 하나로 합쳐집니다.

### 개선
- **설정 창과 사용량 창을 정리했습니다 (#224)**
  - 설정 창 제목을 "설정"으로 바꾸고 폭을 넓혀 탭이 잘리지 않게 했습니다. 설명 글자도 조금 키웠습니다.
  - 휴대폰·PC 동기화·공유 폴더 동기화를 새 **연결** 탭에 모았습니다. 일반 탭이 짧아졌습니다.
  - ntfy 탭을 **알림** 탭에 합쳤습니다.
  - 사용량 창: 게이지 아래에 같은 숫자를 한 번 더 쓰던 요약 줄은 라벨에 마우스를 올리면 보이게 옮겼습니다. 토큰 수는 "2.5M"처럼 줄여 보이고 정확한 값은 툴팁에 남겼습니다. 위아래 두 군데 있던 설정 버튼은 위쪽 하나만 남겼습니다.
<!-- /ko -->

<!-- en -->
### Added
- **See every PC's usage per account, live, in the Android phone app (#220)** — Open Settings → **Connect**, turn on **Allow connections to this PC**, and click **Connect phone… (show QR)**. Scan the QR with the phone app to add the PC; while the app is on screen, usage changes show up right away. The design follows Homebase's phone link.
  - **Grouped by account**: PCs that use the same account are merged into one card (three PCs, two on account A and one on account B → two cards). Quota uses the most recent observation; today's tokens are added up across PCs. Claude is identified by account (organization + user), Codex by its login; Antigravity and OpenCode can't be identified, so they appear per PC instead of being merged by mistake.
  - **Direct, no relay server**: on the same Wi-Fi via TLS that trusts only the PC certificate from the QR; away from home via Tailscale.
  - **Security**: QR codes work once for 5 minutes and lock after 10 wrong tries. The PC stores only token hashes and never sends raw account IDs or emails.
  - **Firewall**: one click on **Add firewall rules (admin)** adds rules limited to this exe and port (LAN on Private networks only). Off by default; port 47830 opens only when it's on.
  - **Install the phone app**: download `ClaudeUsageTray-Mobile.apk` from this release on the phone (Android 8.0+). Without the app, scanning the PC's QR with the phone camera opens an install guide.
- **Pairing by QR also sets up phone alerts (#222)** — With the ntfy app on the phone, alerts turn on the moment a PC is paired. No topic to choose or type.
  - Usage thresholds, early exhaustion, rate limits, resets and weather alerts arrive in the phone app, end-to-end encrypted on the PC (RFC 8291); the ntfy server only sees ciphertext.
  - When several PCs report the same event for one account, the phone shows it once.
  - Choose which alerts to receive in the app's **Alerts** tab; PCs filter before sending.
  - **Old ntfy topic migrated**: when a phone receives app alerts, the PC stops posting to the plaintext topic. The topic remains only as a fallback when app delivery fails or there's no app (e.g. iOS). Settings → Alerts shows which path is in use.
- **Sync PCs with a 'sync code' instead of a shared folder (#223)** — Click **Copy this PC's sync code** in Settings → Connect on one PC and paste it on another PC's same screen; the two PCs link directly.
  - Linking to one PC shares with the whole group (if B and C link to A, B and C also get each other's values).
  - **A PC without Claude Code** still shows the Claude usage the group observed.
  - PCs must reach each other over the same Wi-Fi/LAN or Tailscale. For PCs on other networks, keep using shared-folder sync alongside; values from both paths are merged.

### Improved
- **Cleaner settings and usage windows (#224)**
  - The settings window is titled "Settings" and is wider so tabs no longer clip; descriptions are slightly larger.
  - Phone, PC sync and shared-folder sync now live in a new **Connect** tab, so the General tab is shorter.
  - The ntfy tab is merged into **Alerts**.
  - Usage window: the summary line that repeated the gauge's numbers moved into the label's tooltip; token counts show as "2.5M" with the exact value in a tooltip; the duplicate settings button at the bottom is gone (the one at the top remains).
<!-- /en -->

## [1.52.0] - 2026-11-11

<!-- ko -->
### 추가
- **Claude 섹션에 계정 이름과 조직이 함께 보입니다 (#218)** — 등급 배지 뒤에 Claude 클라이언트 왼쪽 아래와 같은 이름·조직을 흐린 색으로 붙입니다. 예: `Claude Team 5x · 김민준 · Acme Corp`. 개인 계정과 회사 계정을 오갈 때 지금 보는 할당량이 어느 계정 것인지 바로 알 수 있습니다.
  - 이 PC의 `~/.claude.json`에 Claude Code가 받아 둔 프로필을 읽습니다. 토큰이나 네트워크 호출은 쓰지 않습니다.
  - 조직 이름은 팀·엔터프라이즈 조직일 때만 보입니다. 개인 구독은 조직 이름이 이메일로 자동 생성되는 경우가 있어서 숨깁니다. 이메일은 어디에도 보이지 않습니다.
  - 줄이 늘어나지 않습니다. 길면 말줄임으로 자르고, 마우스를 올리면 전체 문구가 보입니다.
  - 계정을 바꾸면 다음 새로고침 때 반영됩니다. 프로필을 읽지 못하면 지금처럼 등급만 보입니다.
  - 설정 → 트레이 → 표시 옵션의 **Claude 계정 이름·조직 표시**로 끌 수 있습니다(기본 켜짐). 화면을 캡처해 공유할 때 실명·회사명을 가리려면 끄세요.
<!-- /ko -->

<!-- en -->
### Added
- **The Claude section now shows your account name and organization (#218)** — The same name and organization the Claude app shows in its bottom-left corner are added after the plan badge in a muted color, for example `Claude Team 5x · Jane Doe · Acme Inc`. If you switch between a personal and a work account, you can tell at a glance whose quota you're looking at.
  - It reads the profile Claude Code keeps in `~/.claude.json` on this PC. No token or network call is used.
  - The organization shows only for Team or Enterprise organizations. Personal plans can have an organization name generated from your email, so it's hidden for them. Your email is never shown.
  - The badge stays on one line. Long text is cut off with an ellipsis, and hovering shows the full text.
  - Switching accounts shows up on the next refresh. If the profile can't be read, only the plan badge shows, as before.
  - Turn it off under Settings → Tray → Display options → **Show Claude account name and organization** (on by default), for example before sharing a screenshot.
<!-- /en -->

## [1.51.1] - 2026-11-10

<!-- ko -->
### 수정
- **자석으로 붙은 사용량 창이 기본 위치처럼 가장자리에서 살짝 띄워집니다 (#216)** — 1.51.0 은 창을 화면 가장자리에 딱 붙였고, 트레이 모서리 기본 위치는 조금 띄워 두어 붙인 위치가 기본 위치와 달랐습니다. 이제 기본 위치와 같은 간격으로 붙으므로, 오른쪽 아래 구석에 붙이면 기본 위치와 정확히 같은 자리에 놓입니다. 기본 화면·미니 화면 모두 같습니다.
  - 기본 화면의 그림자가 화면 밖이나 작업표시줄, 옆 모니터로 잘려 나가지 않습니다.
  - 끌기를 마친 뒤 화면 안으로 들이는 처리와 높이가 바뀔 때 가장자리를 지키는 처리도 같은 간격을 씁니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **A snapped usage window now keeps the same small gap from the edge as its default position (#216)** — 1.51.0 snapped the window flush against the screen edge, while the default tray-corner position leaves a small gap, so a snapped window never lined up with the default. It now snaps with the same gap, so snapping it into the bottom-right corner puts it exactly at the default position. This applies to both the regular and mini views.
  - The regular view's shadow is no longer cut off at the screen edge or drawn over the taskbar or a neighboring monitor.
  - Pulling the window back on screen after a drag and keeping it on an edge when its height changes use the same gap.
<!-- /en -->

## [1.51.0] - 2026-11-10

<!-- ko -->
### 추가
- **사용량 창을 끌면 화면 가장자리에 자석처럼 붙습니다 (#214)** — 기본 화면과 미니 화면 모두, 창이 놓인 모니터의 상하좌우 가장자리나 작업표시줄 경계에서 16px 안으로 끌면 그 가장자리에 붙고, 더 끌면 떨어집니다.
  - 기본 화면은 그림자 자리인 바깥 투명 여백을 빼고, 눈에 보이는 테두리를 가장자리에 맞춥니다.
  - 모니터가 여러 대면 창이 놓인 모니터의 가장자리를 씁니다.

### 수정
- **미니 화면이 디스플레이 배율 100%가 아닐 때 가장자리에서 어긋나던 문제를 고쳤습니다 (#214)** — 위치 계산에 화면 픽셀과 앱 좌표가 섞여 있었습니다. 이제 같은 픽셀 기준으로 계산합니다.
- **옮겨 둔 기본 화면이 트레이 모서리로 되돌아가지 않습니다 (#214)** — 이전에는 공급자 행을 눌러 창 높이가 바뀌면 트레이 모서리로 되돌아갔습니다. 이제 옮긴 자리를 지키고, 아래·오른쪽 가장자리에 붙여 둔 창은 높이가 바뀌어도 그 가장자리에 남습니다. 설정 창을 닫을 때도 옮긴 자리에 그대로 있습니다. 다른 모니터로 옮긴 창의 최대 높이는 그 모니터 기준으로 맞춥니다. 트레이 아이콘을 다시 눌러 열면 지금처럼 트레이 모서리에서 열립니다.
- 끌기를 마쳤을 때 창이 화면 밖으로 나가 있으면, 이제 기본 화면도 미니 화면처럼 작업 영역 안으로 들어옵니다.
<!-- /ko -->

<!-- en -->
### Added
- **The usage window now snaps to screen edges like a magnet while you drag it (#214)** — In both the regular and mini views, dragging the window within 16px of any edge of its monitor, including the taskbar edge, snaps it to that edge. Keep dragging to pull it away.
  - The regular view lines up its visible border with the edge, not the transparent shadow margin around it.
  - With several monitors, it snaps to the edges of the monitor the window is on.

### Fixed
- **The mini view no longer lands slightly off the screen edges when display scaling isn't 100% (#214)** — Its position math mixed screen pixels with app coordinates. Both now use the same pixels.
- **A moved regular view no longer jumps back to the tray corner (#214)** — Clicking a provider row used to send it back there when the window height changed. It now stays where you put it. A window attached to the bottom or right edge stays on that edge when its height changes. Closing the settings window no longer moves it either. On another monitor, its maximum height follows that monitor. Opening it again from the tray icon still opens it at the tray corner.
- If the window ends up partly off screen when you finish dragging, the regular view is now pulled back inside the work area, just like the mini view.
<!-- /en -->

## [1.50.1] - 2026-10-28

<!-- ko -->
### 수정
- **Codex 상세의 ChatGPT 이미지 생성 줄이 "Ch…" 로 잘리던 문제를 고쳤습니다 (#210)** — 남은 횟수와 초기화 시각을 한 줄에 몰아 두어 이름이 두 글자만 보였습니다. 이제 윗줄에 `ChatGPT 이미지 생성 · 120회 남음`, 아랫줄에 `23h 58m 후 초기화 (10-29 17:47)` 를 다른 한도의 요약 줄과 같은 모양으로 보여 줍니다. 초기화 시각을 모르면 아랫줄은 나오지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The ChatGPT image generation line in Codex details no longer gets cut down to "Ch…" (#210)** — The remaining count and reset time were squeezed onto the same line, leaving room for only two letters of the name. The name and `120 left` now sit on the first line and `resets 23h 58m (10-29 17:47)` on its own line below, styled like the summary line of the other limits. The second line is hidden when the reset time is unknown.
<!-- /en -->

## [1.50.0] - 2026-10-28

<!-- ko -->
### 수정
- **Codex 상세에 ChatGPT 이미지 생성 남은 횟수가 실제로 나옵니다 (#206)** — 이전 버전의 이미지 생성 게이지는 Codex 사용량 응답에 이미지 한도가 따로 실려 올 때만 그려졌는데, 실제 응답에는 그 값이 없어 한 번도 나오지 않았습니다. 이제 ChatGPT 웹이 쓰는 값을 같은 Codex 로그인으로 읽어 `ChatGPT 이미지 생성 · 120회 남음 · 1d 0h 후 초기화` 처럼 보여 줍니다.
  - 서버가 총 한도는 알려주지 않아 사용률 게이지 없이 남은 횟수만 보여 줍니다. 아직 쓰지 않았다면 초기화 시각은 "지금부터 24시간 뒤"로 표시됩니다.
  - 이 요청은 Windows 에 기본으로 들어 있는 `curl.exe` 로 보냅니다. 앱의 일반 요청 방식은 이 주소에서만 Cloudflare 가 막기 때문입니다. 로그인 정보는 명령줄에 남기지 않습니다.
  - 값을 읽지 못하면 이 줄만 숨기고, Codex 사용량·로그인 안내는 그대로입니다.
  - Codex 에서 만든 이미지가 이 횟수에서 함께 빠지는지는 아직 확인되지 않았습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Codex details now actually show your remaining ChatGPT image generations (#206)** — The image generation gauge in earlier versions only appeared when the Codex usage response carried a separate image limit, and real responses never do, so it never showed up. The app now reads the value ChatGPT on the web uses, with the same Codex sign-in, and shows it as `ChatGPT image generation · 120 left · resets in 1d 0h`.
  - The server doesn't report the total limit, so there's no usage gauge, only the remaining count. If you haven't used any yet, the reset time shows as 24 hours from now.
  - This request goes through the `curl.exe` that ships with Windows, because Cloudflare blocks the app's usual request method on this address only. Your sign-in token is never put on a command line.
  - If the value can't be read, only this line is hidden; Codex usage and the sign-in notice are unaffected.
  - It isn't confirmed yet whether images made in Codex count against this number.
<!-- /en -->

## [1.49.0] - 2026-10-16

<!-- ko -->
### 추가
- **Antigravity 상세에 Gemini 4 Argon 주간 한도를 별도 게이지로 보여줍니다 (#204)** — Antigravity 앱의 사용량 화면처럼, 공유 한도(Gemini 모델 · Claude·GPT 모델) 아래에 `Gemini 4 Argon · 주간` 게이지가 따로 나옵니다.
  - Google 이 Argon 한도를 Antigravity 데스크톱 앱이 보내는 요청에만 알려 주기 때문에, 이제 앱도 같은 방식으로 요청합니다. 서버가 거부하면 이전 방식으로 다시 요청해 기존 게이지는 그대로 받습니다.
  - Argon 을 쓸 수 없는 계정에서는 이 게이지가 나오지 않습니다.
  - 트레이 숫자는 지금처럼 공유 한도 기준입니다. Argon 을 다 써도 다른 모델은 계속 쓸 수 있기 때문이며, Claude 의 모델 한정 한도·Codex 추가 한도와 같은 규칙입니다.
  - 다중 PC 동기화로 받은 값도 같은 이름으로 보입니다.
<!-- /ko -->

<!-- en -->
### Added
- **Antigravity details now show the Gemini 4 Argon weekly limit as its own gauge (#204)** — Like the usage screen in the Antigravity app, a separate `Gemini 4 Argon · Weekly` gauge appears below the shared limits (Gemini models · Claude and GPT models).
  - Google only reports the Argon limit to requests made the way the Antigravity desktop app makes them, so the app now asks the same way. If the server refuses, it asks again the previous way so the existing gauges still arrive.
  - Accounts that can't use Argon don't get this gauge.
  - The tray number still follows the shared limits. Using up Argon doesn't stop you from using other models, and Claude's model-specific limits and Codex's extra limits follow the same rule.
  - Values received through multi-PC sync show the same name.
<!-- /en -->

## [1.48.2] - 2026-10-13

<!-- ko -->
### 수정
- **Codex·OpenCode 사용량 데이터에 이상한 값 하나가 섞여도 나머지는 그대로 읽습니다 (#201)** — 지금까지는 Codex 공식 사용량 응답의 한 칸(예: 추가 한도의 초기화 시각)이 비어 있거나 숫자가 아니기만 해도 응답 전체를 버리고 로컬 로그로 바꿔 보여 줬습니다. Codex 로그 한 줄과 OpenCode 요청 한 건도 같은 이유로 통째로 집계에서 빠졌습니다. 이제 그 칸만 "값 없음"으로 두고 나머지 게이지·토큰·비용은 평소대로 보여 줍니다.
- 앱이 Codex 로그인 파일을 읽는 동안에도 Codex 가 로그인 정보를 저장하거나 로그아웃할 수 있게 파일을 엽니다. 앱은 이 파일에 쓰지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **One odd value in Codex or OpenCode usage data no longer throws away the rest (#201)** — Until now, if a single field in the official Codex usage response (for example, the reset time of an extra limit) came back empty or non-numeric, the whole response was dropped and the app fell back to local logs. A Codex log line or an OpenCode request with such a value was also left out of the totals entirely. Now only that field is treated as missing, and the other gauges, tokens and costs are shown as usual.
- The Codex sign-in file is now opened so that Codex can still save its sign-in or sign out while the app is reading it. The app never writes to this file.
<!-- /en -->

## [1.48.1] - 2026-10-13

<!-- ko -->
### 수정
- **Codex 로그인이 만료되면 그 사실을 알려 줍니다 (#198)** — Codex 로그인 토큰이 만료돼 공식 사용량 조회가 거부되면, 앱은 지금까지 아무 말 없이 로컬 로그로 바꿔 보여 줬습니다. 로그 값은 그 PC 에서 Codex 를 써야 생기므로 게이지가 옛 값이나 빈 값이 되고, 공식 조회에서만 오는 모델별 추가 한도(Spark 등)는 이유 없이 사라진 채 출처만 `Local Log` 로 바뀌었습니다. 이제 Codex 상세에 `이 PC 의 Codex 로그인이 만료됐습니다…` 안내가 나옵니다. Codex 를 실행하면 로그인이 갱신되고, 그래도 안 되면 Codex 에 다시 로그인하면 됩니다.
- 안내는 서버가 로그인을 거부했을 때만 나옵니다. 거부 응답이라도 원인이 여럿인 경우(접근 차단 등)에는 이 PC 의 로그인이 실제로 만료됐을 때만 띄우고, 네트워크가 잠깐 끊긴 경우에는 띄우지 않습니다.
- 기본 게이지는 계속 보이고(이 PC 로그나 다중 PC 동기화 값), 빨간 오류로 표시하지 않습니다. 조회 중 예기치 않은 오류가 나면 이전 안내는 지웁니다.
- 앱은 로그인 토큰을 직접 갱신하거나 Codex 로그인 파일에 쓰지 않습니다. 앱이 갱신하면 Codex 쪽 로그인이 풀릴 수 있기 때문입니다.
- 일본어 화면의 "오늘 Codex 사용 기록 없음" 문구에 한글이 섞여 있던 것을 고쳤습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The app now tells you when your Codex sign-in has expired (#198)** — When the Codex sign-in token expired and the official usage request was rejected, the app silently switched to local logs. Local logs only exist where Codex is used on that PC, so the gauges could show old or empty values, and per-model extra limits (such as Spark), which only come from the official request, disappeared without explanation while the source changed to `Local Log`. The Codex details now show `This PC's Codex sign-in has expired…`. Running Codex refreshes the sign-in; if that does not help, sign in to Codex again.
- The notice only appears when the server rejects the sign-in. For rejections that can have other causes (such as access blocks), it appears only when this PC's sign-in has actually expired, and it never appears for a brief network outage.
- The main gauges keep showing (from this PC's logs or multi-PC sync) and are not marked as an error. If the check fails unexpectedly, the previous notice is cleared.
- The app never refreshes the sign-in token or writes to the Codex sign-in file itself, because doing so could sign Codex out.
- Fixed Korean characters mixed into the Japanese "no Codex usage today" text.
<!-- /en -->

## [1.48.0] - 2026-10-12

<!-- ko -->
### 추가
- **OpenCode 상세에 요금제·한도 도달·추가 사용·크레딧·구독 상태를 보여줍니다 (#196)** — OpenCode 콘솔이 이미 알려 주던 값을 콘솔 화면과 같은 규칙으로 옮겼습니다.
  - 배지가 `OpenCode Go Plus` 를 구분합니다(Go Plus 는 한도가 4배).
  - 창을 다 쓰면 게이지 아래에 `주간 한도 도달 · 3d 4h 후 재개` 처럼 다시 쓸 수 있는 때를 알려 줍니다. 추가 사용이 켜져 있으면 `… 동안 크레딧으로 계속 사용` 으로 나옵니다.
  - `추가 사용 켜짐 · 크레딧 $12.34` — 크레딧은 콘솔처럼 작업공간 관리자에게만 보입니다.
  - 갱신 결제 실패·결제 조치 필요(빨간색), 해지 예정(`Go 구독 10/19 종료`), Go Plus → Go 전환 예정을 한 줄로 알려 줍니다.
  - 구독이 일시정지·결제 승인 대기·갱신 처리 중·재승인 필요 상태면 "Go 할당량을 찾지 못했습니다" 대신 그 이유를 보여 줍니다.
- 위 값도 다중 PC 동기화에 포함됩니다. 다른 PC 의 관측으로 게이지를 그릴 때 같은 줄이 함께 나옵니다.
<!-- /ko -->

<!-- en -->
### Added
- **OpenCode details now show the plan, limit-reached state, extra usage, credits and subscription status (#196)** — Values the OpenCode console already reports are shown with the console's own rules.
  - The badge tells `OpenCode Go Plus` apart (Go Plus has 4× the limits).
  - When a window is used up, a line below the gauges says when you can use Go again, e.g. `Weekly limit reached · Go resumes in 3d 4h`, or `… using credits for the next …` when extra usage is on.
  - `Extra usage on · Credits $12.34` — like the console, credits are shown to workspace admins only.
  - Renewal payment failures and required payment actions (in red), a scheduled cancellation (`Go subscription ends 10/19`) and a Go Plus → Go switch are shown on one line.
  - When the subscription is paused, awaiting payment approval, processing renewal or needs reauthorization, the popup shows that reason instead of "No OpenCode Go quota found".
- These values are included in multi-PC sync, so the same lines appear when the gauges come from another PC's observation.
<!-- /en -->

## [1.47.0] - 2026-10-12

<!-- ko -->
### 변경
- **Antigravity 는 기본으로 Gemini 한도만 보여줍니다 (#194)** — 상세 화면에 Gemini 5시간·주간 두 줄만 나오고, 트레이 숫자와 자동 모드 판정도 Gemini 창 기준입니다. Claude·GPT 한도도 보려면 설정 > 트레이 > 표시 옵션의 `Antigravity 의 Claude·GPT 한도도 표시` 를 켜세요. 꺼 두면 Antigravity 에서 Claude·GPT 를 써서 그 한도가 차도 앱에는 나오지 않습니다.
<!-- /ko -->

<!-- en -->
### Changed
- **Antigravity now shows only the Gemini limits by default (#194)** — The details show just the Gemini 5-hour and weekly rows, and the tray figure and auto mode follow the Gemini windows. To see the Claude and GPT limits too, turn on `Also show Antigravity's Claude and GPT limits` under Settings > Tray > Display options. While it is off, using up those limits through Claude or GPT in Antigravity does not show in the app.
<!-- /en -->

## [1.46.2] - 2026-10-12

<!-- ko -->
### 수정
- **OpenCode Go 사용량 게이지가 다시 나옵니다 (#188)** — OpenCode 가 9월 22일 Go 사용량 화면을 새 콘솔(`opencode.ai/console`)로 옮기면서, 앱이 읽던 예전 페이지가 새 콘솔로 넘어가 게이지를 읽지 못하고 로그인해도 연결되지 않았습니다. 이제 새 콘솔에서 롤링·주간·월간 사용률과 초기화 시각을 읽습니다.
- 새 콘솔 로그인이 필요하면 `OpenCode 로그인` 버튼이 나타납니다. 예전 페이지로 로그인해 두었어도 한 번 더 로그인해야 할 수 있습니다.
- 로그인은 됐지만 Go 구독이 없는(또는 해지·일시정지된) 계정이면 로그인 버튼 아래에 그 이유를 알려 줍니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **OpenCode Go usage gauges are back (#188)** — On September 22 OpenCode moved Go usage to the new console (`opencode.ai/console`). The old page the app read now forwards to the new console, so the gauges could not be read and signing in never connected. The app now reads the rolling, weekly and monthly usage and reset times from the new console.
- If the new console needs you to sign in, the `Sign in to OpenCode` button appears. Even if you signed in through the old page, you may need to sign in once more.
- If you are signed in but the account has no Go subscription (or it was cancelled or paused), the reason now appears below the sign-in button.
<!-- /en -->

## [1.46.1] - 2026-10-12

<!-- ko -->
### 수정
- **개발용 테스트가 이 PC 의 실제 설정·사용 기록을 덮어쓰지 않습니다 (#186)** — 소스에서 테스트를 돌리면 `~/.claude` 의 설정·사용 기록·날씨 알림 기록과 OpenCode 웹 로그인 세션이 바뀌고, Claude 토큰이 만료된 때에는 로그인 파일까지 갱신될 수 있었습니다. 테스트는 이제 임시 폴더만 쓰고, 테스트 중에 트레이 앱이 몰래 실행되지도 않습니다. 앱 자체의 동작은 바뀌지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Developer tests no longer overwrite this PC's real settings and usage history (#186)** — Running the test suite from source used to rewrite the settings, usage history and weather-alert records under `~/.claude` and the OpenCode web sign-in session, and could even refresh the Claude login file when its token had expired. Tests now use temporary folders only, and the tray app no longer starts silently during tests. The app itself behaves exactly as before.
<!-- /en -->

## [1.46.0] - 2026-10-12

<!-- ko -->
### 추가
- **Claude 의 모델별 주간 한도도 게이지로 보여줍니다 (#187)** — Claude 는 5시간·7일 한도 말고도 특정 모델에만 거는 주간 한도(예: `Sonnet`, 프로모션 기간의 `Fable`)를 따로 둡니다. Claude 상세에서 7일 게이지 아래에 이런 한도가 한 줄씩(예: `Fable · 주간`) 사용률·초기화 시각·시간선과 함께 나옵니다. 모델 이름은 서버가 준 이름을 그대로 씁니다.
- 모델별 한도도 다중 PC 동기화에 포함됩니다. 이 PC 의 Claude 조회가 실패해 다른 PC 의 값을 쓸 때 모델별 한도도 함께 보여줍니다.

### 변경
- 응답에 있었지만 화면에 쓰이지 않던 Opus/Sonnet 주간 값은 위 목록으로 합쳤습니다. 같은 모델이 두 곳에 다 오면 한 줄만 그립니다.
<!-- /ko -->

<!-- en -->
### Added
- **Claude's per-model weekly limits now get their own gauges (#187)** — Besides the 5-hour and 7-day limits, Claude enforces weekly limits that apply to a single model (e.g. `Sonnet`, or `Fable` during a promotion). They now appear below the 7-day gauge in the Claude details, one row each (e.g. `Fable · Weekly`), with usage, reset time and the timeline marker. Model names are shown as the server provides them.
- Per-model limits are included in multi-PC sync, so when this PC's Claude fetch fails and another PC's values are used, the per-model limits come along.

### Changed
- The Opus/Sonnet weekly values that were already in the response but never shown are merged into the list above. A model reported in both places is drawn once.
<!-- /en -->

## [1.45.0] - 2026-10-12

<!-- ko -->
### 추가
- **Antigravity 상세에 Google AI 크레딧 잔액을 보여줍니다 (#190)** — Google AI Pro·Ultra 는 한도를 다 쓴 뒤 일부 모델을 크레딧으로 이어 쓸 수 있습니다. 게이지 아래에 `Google AI 크레딧 · 1,234` 한 줄로 잔액이 나오고, 크레딧 대상이 아닌 계정에는 나오지 않습니다. 다 쓴 경우는 0 으로 표시합니다.
- 크레딧 잔액도 다중 PC 동기화에 포함됩니다.

### 수정
- 그 요금제에서 계량하지 않는 창(`disabled`)이 "0% 사용" 게이지로 그려지던 문제를 고쳤습니다. 주간 한도를 다 써서 막혔는데도 5시간 창이 비어 있는 것처럼 보일 수 있었습니다.
- 잔여 비율 없이 수량만 오거나 값이 없는 창을 "하나도 안 씀" 으로 그리던 문제를 고쳤습니다. 이제 사용률을 지어내지 않고 그 창을 그리지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Antigravity details now show your Google AI credit balance (#190)** — Google AI Pro and Ultra can keep using some models with credits after reaching a limit. The balance appears below the gauges as `Google AI Credits · 1,234`, and is hidden for accounts that are not eligible for credits. A used-up balance shows as 0.
- The credit balance is included in multi-PC sync.

### Fixed
- Fixed windows the plan does not meter (`disabled`) being drawn as "0% used" gauges. The 5-hour window could look empty even while the weekly limit was used up and requests were blocked.
- Fixed windows that come with a quantity instead of a remaining fraction, or with no value at all, being drawn as unused. The app no longer makes up a usage figure and leaves those windows out.
<!-- /en -->

## [1.44.0] - 2026-10-12

<!-- ko -->
### 추가
- **Codex 이미지 생성 등 추가 한도도 게이지로 보여줍니다 (#182)** — Codex 는 5시간·주간 한도 말고도 이미지 생성 같은 기능별 한도를 따로 겁니다. Codex 상세에서 기본 게이지 아래에 이런 한도가 창마다 한 줄씩(예: `이미지 생성 · 주간`) 사용률·초기화 시각·시간선과 함께 나옵니다. 이름을 모르는 새 한도는 서버가 준 이름으로 표시합니다.
- 추가 한도도 다중 PC 동기화에 포함됩니다. 이 PC 에서 Codex 로그인이 만료돼 있어도 다른 PC 가 본 값을 보여줍니다.

### 수정
- Codex 세션 로그에 추가 한도 기록이 섞여 있으면 그 값이 5시간 게이지를 덮어쓸 수 있던 문제를 고쳤습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Codex extra limits such as image generation now get their own gauges (#182)** — Besides the 5-hour and weekly limits, Codex enforces separate per-feature limits like image generation. They now appear below the main gauges in the Codex details, one row per window (e.g. `Image generation · Weekly`), with usage, reset time and the timeline marker. New limits the app doesn't know yet are shown with the name the server provides.
- Extra limits are included in multi-PC sync, so a PC whose Codex login has expired still shows what another PC saw.

### Fixed
- Fixed extra-limit entries in the Codex session logs being able to overwrite the 5-hour gauge.
<!-- /en -->

## [1.43.0] - 2026-10-12

<!-- ko -->
### 변경
- **Gemini CLI 설정을 Antigravity 설정으로 통합했습니다 (#183)** — Google 이 Gemini CLI 를 Antigravity CLI 로 전환했고(2026-06-18 부터 개인 계정 요청 중단), 앱 설정에는 Gemini CLI 만 있고 Antigravity 는 없었습니다.
  - 설정 > 표시할 에이전트 선택에서 `Gemini CLI` 대신 `Antigravity` 를 켜고 끌 수 있습니다. 이전에는 Antigravity 섹션을 끌 방법이 없었습니다.
  - 설정 > 트레이 표시 기준에서 `Antigravity` 를 고를 수 있습니다. 트레이 게이지는 가장 많이 소진된 창(모델 그룹 × 주간·5시간)을 보여 주고, 트레이 메뉴와 툴팁(`AG`)에도 Antigravity 가 나옵니다.
  - 자동 모드에서는 최근 5시간 안에 Antigravity 를 썼을 때(5시간 창 사용률이 0보다 클 때) 고릅니다. 주간 창은 한 번 쓰면 일주일 내내 0보다 커서 근거로 삼지 않습니다 — 며칠 전 사용분만으로 오늘 쓰는 다른 에이전트를 밀어내지 않게 했습니다.
  - 기존 설정은 자동으로 옮겨집니다. Antigravity 는 이전처럼 계속 보이고, `Gemini CLI` 로 고정해 둔 트레이 표시 기준은 `Antigravity` 로 바뀝니다.

### 제거
- **Gemini CLI 섹션** — Antigravity CLI 는 사용 기록을 다른 위치·형식으로 남겨 이 섹션으로는 더 이상 집계되지 않습니다. 팝업 섹션, 트레이 메뉴 항목, 로컬 로그 파서를 함께 정리했습니다.
<!-- /ko -->

<!-- en -->
### Changed
- **Gemini CLI settings are now Antigravity settings (#183)** — Google has replaced Gemini CLI with Antigravity CLI (personal accounts stopped being served on 2026-06-18), yet the app settings still listed Gemini CLI and had no Antigravity entry.
  - Settings > Select agents to display now has `Antigravity` in place of `Gemini CLI`. Previously there was no way to hide the Antigravity section.
  - Settings > Tray Display Base now offers `Antigravity`. The tray gauge shows the most-used window (model group × weekly/5-hour), and Antigravity also appears in the tray menu and tooltip (`AG`).
  - Auto mode picks Antigravity only when you used it in the last 5 hours (5-hour window usage above 0). The weekly window stays above 0 for a whole week after any use, so it is not used as a signal — usage from days ago no longer pushes aside the agent you are using today.
  - Existing settings migrate automatically. Antigravity stays visible as before, and a tray display base pinned to `Gemini CLI` becomes `Antigravity`.

### Removed
- **Gemini CLI section** — Antigravity CLI records usage in a different location and format, so this section could no longer count it. The popup section, tray menu item and local log parser were removed.
<!-- /en -->

## [1.42.0] - 2026-10-08

<!-- ko -->
### 추가
- **Claude 로그인이 만료되면 팝업에서 바로 다시 로그인할 수 있습니다 (#180)** — "로그인이 만료됐습니다" 또는 "액세스 토큰이 없습니다" 안내 아래에 `터미널에서 로그인` 버튼이 나옵니다. 누르면 새 터미널 창에서 `claude auth login` 이 실행되고, 브라우저에서 로그인을 마치면 사용량이 자동으로 다시 표시됩니다.
- 이 PC 에 Claude Code CLI 가 설치되어 있지 않으면 버튼이 `Claude Code 설치 후 로그인` 으로 바뀝니다. 누르면 공식 설치 스크립트(`irm https://claude.ai/install.ps1 | iex`, 관리자 권한 불필요)로 설치한 뒤 이어서 로그인합니다. 설치가 실패하면 창이 닫히지 않고 원인과 도움말 링크를 보여줍니다.
- 로그인을 마치면 다음 자동 갱신을 기다리지 않고 바로 사용량을 다시 불러옵니다.
<!-- /ko -->

<!-- en -->
### Added
- **Sign back in to Claude right from the popup when your login expires (#180)** — A `Sign in via terminal` button now appears under the "Login expired" / "No access token" message. It runs `claude auth login` in a new terminal window; once you finish signing in in the browser, usage shows up again automatically.
- If the Claude Code CLI isn't installed on this PC, the button becomes `Install Claude Code and sign in`. It installs the CLI with the official script (`irm https://claude.ai/install.ps1 | iex`, no admin rights needed) and then signs you in. If the install fails, the window stays open with the error and a help link.
- Once you finish signing in, usage reloads right away instead of waiting for the next auto-refresh.
<!-- /en -->

## [1.41.15] - 2026-10-08

<!-- ko -->
### 개선
- **Claude 토큰 갱신 보강 (#177 후속, 코드 리뷰 반영)**
  - 서버가 저장된 scope 를 거부(400)하면 이전처럼 scope 없이 한 번 더 요청해, 갱신이 영구히 막히지 않게 했습니다.
  - 서버가 비정상적으로 긴 대기 시간을 줘도 최대 6시간까지만 기다립니다.
  - 재로그인이 필요한 상태에서 다음 재시도가 일시 제한으로 막혀도 "다시 로그인하세요" 안내를 유지합니다.
  - 자격 파일의 scope 형식이 예상과 달라도 로그인이 풀린 것으로 오인하지 않습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Claude token refresh hardening (#177 follow-up, from code review)**
  - If the server rejects the stored scope (400), the request is retried once without scope as before, so refresh can't get stuck permanently.
  - An abnormally long server Retry-After is capped at 6 hours.
  - The "sign in again" message stays when a later retry is rate-limited after the refresh token was rejected.
  - An unexpected `scopes` format in the credentials file no longer makes the login look missing.
<!-- /en -->

## [1.41.14] - 2026-10-08

<!-- ko -->
### 수정
- **Claude 로그인 토큰이 만료된 뒤 사용량이 "아직 확인하지 못했습니다" 에 계속 머물던 문제 (#177)** — Claude Code CLI 를 한동안 쓰지 않아 토큰이 만료되면 앱이 직접 갱신하는데, 갱신이 실패해도 2분마다 쉬지 않고 다시 시도해 토큰 서버가 요청을 계속 거절(429)하는 상태에 빠졌습니다. 이제 갱신이 실패하면 5분부터 시작해 최대 60분까지 간격을 늘려 기다리고, 서버가 알려준 대기 시간도 지킵니다. 다시 로그인하면 기다리지 않고 바로 갱신합니다. 갱신 요청도 Claude Code 와 같은 형식(scope 포함)으로 보냅니다.
- 갱신이 막힌 동안에는 영문 원문 오류 대신 이유와 다음 재시도 시각을 표시합니다(일시 제한 · 갱신 실패 · 재로그인 필요, 4개 언어).
<!-- /ko -->

<!-- en -->
### Fixed
- **Claude usage stayed at "Usage not retrieved yet" after the login token expired (#177)** — when the token expires (e.g. Claude Code CLI hasn't run for a while) the app refreshes it itself, but on failure it retried every 2 minutes without pause, which kept the token server rejecting requests (429). Failed refreshes now back off from 5 minutes up to 60 minutes and honor the server's Retry-After. Signing in again refreshes immediately without waiting. The refresh request now matches Claude Code's (includes scope).
- While refresh is blocked, the reason and next retry time are shown instead of the raw English error (rate-limited · refresh failed · sign-in required, 4 languages).
<!-- /en -->

## [1.41.13] - 2026-09-30

<!-- ko -->
### 수정
- **Codex 푸시 알림이 엉뚱한 때, 엉뚱한 내용으로 발송되던 문제 (#173)** — 세 가지를 고쳤습니다.
  - 할당량 초기화 알림이 Codex 인데도 "Claude 할당량 초기화됨" 문구로 나갔습니다. 이제 공급자 이름을 씁니다(4개 언어). Claude 문구는 그대로입니다.
  - 설정에서 끈 임계값(50/75/90/100%)도 Codex 는 발송했습니다. 이제 Claude 처럼 켠 임계값만 발송합니다.
  - 조회 실패 뒤 로그 폴백(0% 또는 옛 값)이 알림 기준값을 무너뜨려, 다음 정상 조회 때 50/75/90 알림이 한꺼번에 다시 나가거나 가짜 "초기화" 알림이 나갔습니다. 이제 사용량 창을 설명하는 실제 관측으로만 기준값을 갱신하고, 같은 창 안에서 값이 내려가는 폴백은 무시하며, 서버가 준 리셋 시각이 지났을 때만 초기화로 봅니다(로그에 리셋 시각이 없어 추정한 값의 경과는 증거로 쓰지 않습니다).
- **여러 PC 가 같은 ntfy 토픽으로 같은 알림을 각자 발송하던 문제 (#175)** — 기존 중복 검사는 PC 이름이 붙은 본문을 비교해서 다른 PC 의 알림과는 절대 일치하지 않았습니다. 이제 공급자·종류·임계값·창 리셋 시각·계정으로 만든 사건 키를 ntfy `sequence_id` 로 발행하고, 발송 전에 토픽 캐시(12시간)에서 같은 사건이 있는지 확인합니다. 서로 다른 계정의 알림이 서로를 막지 않도록 계정 식별자의 해시를 키에 넣습니다(원문은 남기지 않습니다). 계정을 알 수 없으면(API 키 모드 등) 이 설치의 무작위 기기 ID(처음 한 번 만들어 `~/.claude/claude-usage-tray-device-id` 에 저장) 해시를 대신 넣어, 다른 PC 와는 중복을 걸러내지 않되 같은 PC 의 알림은 재시작 뒤에도 계속 걸러냅니다. 할당량 초기화 알림은 감지 시각 대신 끝난 창의 리셋 시각으로 사건을 식별하므로, 초기화를 자고 넘겨 늦게 깬 PC 도 다른 PC 가 이미 보낸 같은 알림을 다시 보내지 않습니다. 레이트 리밋 알림은 감지한 시각이 아니라 세션 로그에 찍힌 기록 시각으로 사건을 식별하므로, 앱을 다시 켜서 같은 기록을 30분 넘게 뒤에 또 읽어도 이미 보낸 알림을 다시 보내지 않습니다. 확인이 실패하거나 서버가 키를 거부하면 알림을 잃지 않도록 그대로 발송합니다.

### 개선
- 날씨 알림도 같은 방식으로 다른 PC 와의 중복을 걸러냅니다(위치·날짜가 같은 알림). 중복 방지 키는 PC 의 지역 설정과 무관하게 만듭니다(예전 문자열 서식은 독일어·프랑스어 설정에서 좌표가 "37,57", 태국어 설정에서 연도가 불교력으로 달라졌습니다. 영어·한국어 설정에서는 글자 하나 달라지지 않아 기존 발송 기록이 그대로 유효합니다). 날짜도 PC 의 "오늘" 이 아니라 예보 자체의 날짜(위치의 현지 날짜)를 쓰고, 강풍 알림의 6시간 쿨다운 창은 UTC 기준으로 자릅니다 — 시간대가 다른 PC 가 다른 날의 알림을 같은 사건으로 착각해 삼키지 않도록 하기 위해서입니다. 강풍 창 경계가 UTC 로 옮겨져 업데이트 직후 강풍 조건이 이어지고 있으면 알림이 한 번 더 갈 수 있습니다.
- 테스트 알림은 중복 확인 없이 누를 때마다 발송됩니다(예전에는 3분 안에 다시 누르면 건너뛰었습니다).
- 알림 확인을 위해 ntfy 발송 전에 0~4초 무작위 대기가 있어 최대 4초 늦게 도착할 수 있습니다(Windows 알림은 즉시 표시).
- 한계: 두 PC 가 약 2초 안에 동시에 감지하면 둘 다 보낼 수 있습니다(Android·웹 ntfy 앱은 한 알림으로 합치고 iOS 는 해당 없음). 창 리셋 시각을 모르는 알림은 그 동시 감지가 분 경계를 걸치면 합쳐지지 않을 수 있습니다. 완전히 막으려면 한 PC 에서만 "이 PC에서 ntfy 알림 발송"을 켜세요.
<!-- /ko -->

<!-- en -->
### Fixed
- **Codex push notifications were sent at the wrong time with the wrong content (#173)** — three fixes:
  - The quota-reset alert said "Claude quota reset" even for Codex. It now uses the provider's name (4 languages). The Claude wording is unchanged.
  - Codex sent every threshold (50/75/90/100%) even the ones turned off in settings. It now sends only the enabled thresholds, like Claude.
  - After a failed fetch, the log fallback (0% or a stale value) broke the alert baseline, so the next good fetch re-sent 50/75/90 all at once or sent a false "quota reset". The baseline now moves only on observations that actually describe the usage window, ignores fallback values that go down inside the same window, and treats a window as reset only once the server-provided reset time has passed (an elapsed estimated reset time is not evidence).
- **Several PCs sharing one ntfy topic each sent the same alert (#175)** — the old duplicate check compared the message body, which carries the PC name, so it never matched another PC's alert. An event key built from provider, kind, threshold, window reset time and account is now published as the ntfy `sequence_id`, and the topic's cache (12 h) is checked for the same event before sending. A hash of the account identifier is part of the key so alerts from different accounts never suppress each other (the raw identifier is never sent). If the account can't be determined (e.g. API-key mode), a hash of a random per-installation device ID (created once and stored in `~/.claude/claude-usage-tray-device-id`) is used instead, so such a PC is never de-duplicated against other PCs but its own alerts stay de-duplicated across restarts. A quota-reset alert is identified by the reset time of the window that just ended instead of the time it was detected, so a PC that slept through the reset does not re-send an alert another PC already sent. A rate-limit alert is identified by the time recorded in the session log rather than the time it was detected, so restarting the app and re-reading the same entry more than 30 minutes later does not re-send an alert that was already sent. If the check fails or the server rejects the key, the alert is sent anyway so it is never lost.

### Improved
- Weather alerts are de-duplicated across PCs the same way (same location and date). The de-duplication key no longer depends on the PC's regional settings (the old string format turned coordinates into "37,57" under German/French settings and the year into the Buddhist era under Thai settings; under English/Korean settings it is unchanged character for character, so existing sent-alert records stay valid). The date is now the forecast's own date (the location's local date) rather than the PC's "today", and the wind alert's 6-hour cooldown window is cut in UTC, so PCs in different time zones never mistake different days' alerts for the same event. The wind window boundary moves from local time to UTC, so an ongoing windy condition may trigger one extra alert right after updating.
- Test notifications skip the duplicate check and are sent every time you press the button (previously a second press within 3 minutes was skipped).
- A random 0–4 s wait before sending to ntfy means alerts can arrive up to 4 s later (the Windows toast is immediate).
- Limitation: if two PCs detect the same event within about 2 seconds, both can send (Android and web ntfy apps merge them into one notification; iOS does not). For alerts without a known window reset time, that simultaneous detection may not be merged when it straddles a minute boundary. To rule it out completely, enable "Send ntfy notifications from this PC" on one PC only.
<!-- /en -->

## [1.41.12] - 2026-09-24

<!-- ko -->
### 수정
- **Claude Code 보다 트레이가 먼저 뜬 PC 에서 로그인해도 구독 등급이 재시작 전까지 반영되지 않던 문제** — 자격 파일 감시는 앱 시작 시점에 `~/.claude` 폴더가 있어야 시작되므로, 그 뒤 로그인하면 변경 이벤트가 오지 않아 구독 배지와 "구독 중이면 0% 여도 Claude 섹션 표시" 판정이 옛 상태로 고정됐습니다. 정기 새로고침(기본 2분)마다 구독 상태를 다시 확인합니다. 파일을 쓰는 도중이라 읽지 못한 순간에는 직전 값을 유지해 섹션이 깜빡이지 않습니다.
- **Codex 요금제가 "guest"(로그인하지 않은 체험)일 때도 유료 구독으로 판정하던 문제** — 무료로 봅니다.

### 개선
- 자격 파일을 다른 프로그램이 쓰는 중에도 읽을 수 있도록 공유 모드로 엽니다.
- Gemini CLI 섹션 표시 규칙을 다른 공급자와 같은 형태의 판정 함수로 정리했습니다(동작 변화 없음).
- 읽는 곳이 없던 `IsSubscriptionActive` 필드와 호출부 없는 `GetSubscriptionType` 을 제거했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **On a PC where the tray app started before Claude Code was ever used, logging in later didn't update the subscription tier until restart** — the credentials-file watcher only starts if `~/.claude` exists at launch, so no change event arrived and the plan badge plus the "keep the Claude section visible at 0% when subscribed" rule stayed stale. The subscription is now re-checked on every scheduled refresh (2 min by default); if the file can't be read at that moment (mid-write), the previous state is kept so the section doesn't flicker.
- **A Codex plan type of "guest" (signed-out trial) was treated as a paid subscription** — it now counts as free.

### Improved
- The credentials file is opened in shared mode so it can be read while another program is writing it.
- The Gemini CLI section visibility rule is now a standalone predicate shaped like the other providers' (no behavior change).
- Removed the unread `IsSubscriptionActive` field and the unused `GetSubscriptionType`.
<!-- /en -->

## [1.41.11] - 2026-09-24

<!-- ko -->
### 수정
- **자정 직후 다른 PC 의 할당량을 놓치던 문제** — 동기화 폴더가 날짜별로 나뉘어 있어, 자정을 막 넘긴 시점에는 어제 23시대에 다른 PC 가 올린 여전히 유효한 값을 읽지 못했습니다. 오늘 폴더에 할당량이 아직 없을 때만 어제 폴더도 함께 읽어 "24시간 이내" 관측을 날짜 경계에서 놓치지 않습니다.
- **다른 PC 값의 출처 문구가 어제 값을 방금 값처럼 보여주던 문제** — "○○의 23:40 스냅샷으로 표시 중" 처럼 시각만 적어, 최대 24시간 전 관측을 쓰는 최후 폴백에서 오독될 수 있었습니다. 오늘 관측이 아니면 날짜를 함께 표시합니다(Claude·Codex·Antigravity 출처 문구, OpenCode "갱신 대기 중" 안내).
- **Antigravity 최후 폴백이 모든 모델이 이미 리셋된 값까지 후보로 삼던 문제** — 이제 아직 리셋되지 않은 모델이 하나라도 있을 때만 다른 PC 값을 씁니다.
- **방금 리셋된 창의 값이 몇 분간 그대로 보이던 문제** — 다른 PC 가 13:58 에 올린 값은 14:00 리셋 직후에도 신선도 기준(기본 5분) 안이라 리셋 전 % 가 표시될 수 있었습니다. 신선한 값도 창이 유효한지 확인합니다.
- **출처 문구의 관측 시각이 서머타임 전환을 넘으면 1시간 어긋나던 문제** — 관측 시각을 시스템 시간대로 변환합니다.

### 개선
- **다중 PC 최후 폴백 선택 규칙을 한 곳으로 통합** — Claude·Codex·OpenCode·Antigravity 가 각자 다른 모양으로 구현하던 "신선한 값, 없으면 창이 유효한 최후 관측" 규칙을 동기화 서비스 하나로 모았습니다. 다음 provider 를 추가하거나 규칙을 고칠 때 일부만 바뀌는 회귀를 막습니다.
- **Antigravity 표시를 끈 PC 에서 다른 PC 값으로 섹션이 다시 켜지지 않도록 게이트 추가**(현재 설정 UI 에는 토글이 없어 동작 변화 없음).
<!-- /ko -->

<!-- en -->
### Fixed
- **Another PC's quota was missed right after midnight** — the sync folder is split by date, so just past midnight the still-valid value another PC uploaded at 23:xx the previous day was not read. When today's folder has no quota yet, yesterday's folder is read as well so observations within the last 24 hours survive the date boundary.
- **The synced-source caption made yesterday's value look current** — "Showing X snapshot from 23:40" carried only the time, which is misleading now that the last-resort fallback uses observations up to 24 hours old. The date is added when the observation is not from today (Claude/Codex/Antigravity source captions and the OpenCode "awaiting refresh" notice).
- **The Antigravity last-resort fallback accepted snapshots whose models had all reset** — another PC's value is now used only while at least one model is still inside its window.
- **A just-reset window kept showing its old value for a few minutes** — a value another PC uploaded at 13:58 was still within the freshness limit (5 min by default) right after a 14:00 reset, so the pre-reset percentage could be shown. Fresh values are now window-checked too.
- **The source caption's observation time was off by an hour across a daylight-saving change** — the observation time is now converted through the system time zone.

### Improved
- **One shared selection rule for the multi-PC last-resort fallback** — Claude, Codex, OpenCode and Antigravity each implemented "fresh value, else the latest observation whose window is still open" in a different shape; it now lives in the sync service, so future changes or new providers can't update only some of them.
- **Gate so a PC with Antigravity hidden doesn't re-enable the section from another PC's value** (no behavior change today: the settings UI has no such toggle yet).
<!-- /en -->

## [1.41.10] - 2026-09-18

<!-- ko -->
### 개선
- **Codex·Gemini CLI "오늘의 토큰" 타일에서 항상 비어 있는 캐시 쓰기 타일 제거** — 두 공급자 모두 API 특성상 cache write 개념이 없어 이 타일은 구조적으로 항상 "—" 만 표시했습니다. 4타일(2×2)에서 입력/출력/캐시 읽기 3타일(1행)로 바꿔 빈 타일이 팝업 스크롤만 늘리던 문제를 없앴습니다.
- **입력/출력/캐시 읽기 타일도 값이 없을 때(오늘 아직 그 항목이 발생하지 않은 경우) 개별적으로 숨김** — 이전에는 값이 없어도 "—" 로 표시해 자리를 차지했습니다. 이제 셋 중 일부만 비어 있으면 그 타일만 접히고 나머지가 왼쪽으로 붙으며, 전부 비어 있으면 행 전체가 사라집니다.

### 참고
- Claude 섹션은 값이 없을 때 "—" 대신 "0" 을 표시하는 다른 방식이라 이번 변경에서 제외했습니다. OpenCode 섹션은 Codex·Gemini 와 동일한 "—" 방식을 쓰지만 이번 요청 범위에 포함되지 않아 그대로 두었습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Removed the always-empty cache-write tile from the Codex/Gemini CLI "today's tokens" grid** — neither provider's API exposes a cache-write concept, so that tile structurally always read "—". The grid changed from 4 tiles (2×2) to 3 tiles (Input/Output/Cache Read) in a single row, so the empty tile no longer grows the popup's scroll height.
- **Input/Output/Cache Read tiles now hide individually when they have nothing to show** (e.g. that metric hasn't happened yet today) — previously an empty metric still rendered as a "—" placeholder taking up space. Now if only some are empty, only those tiles collapse and the rest pack to the left; if all are empty, the whole row disappears.

### Notes
- The Claude section shows "0" instead of "—" for empty metrics (a different pattern), so it was left out of this change. OpenCode uses the same "—" pattern as Codex/Gemini but wasn't in scope for this request, so it's unchanged for now.
<!-- /en -->

## [1.41.9] - 2026-09-18

<!-- ko -->
### 수정
- **Antigravity 는 "초기화 절대 시간 표시" 설정을 켜도 눈에 보이는 변화가 없던 문제** — v1.41.8 에서 설정값 자체는 Antigravity 로 전달되게 고쳤지만, 실제로는 게이지 막대에 마우스를 올려야만 뜨는 툴팁에만 절대 시각을 추가해 사용자가 체감할 수 없었습니다(다른 공급자는 모두 눈에 보이는 라벨이 바뀝니다). 이제 Claude·Codex·OpenCode 와 동일하게 리셋 라벨에 직접 괄호로 절대 시각이 붙습니다.

### 참고
- 라벨에 절대 시각까지 붙으면 "그룹 · 창" 형태의 긴 이름이 잘릴 수 있지만(#139), 이름 칸은 이미 말줄임표 + 전체 이름 툴팁으로 이 경우를 감당하도록 되어 있어 그대로 재사용했습니다. 게이지 툴팁은 다른 공급자와 같은 페이스 문구만 남기고 절대 시각 중복 표시는 제거했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Turning on "show absolute reset time" produced no visible change for Antigravity** — v1.41.8 fixed the setting value reaching Antigravity's view model, but the absolute time was only added to a tooltip that only appears on hovering the gauge bar, so users couldn't actually see it (every other provider changes a visible label). Antigravity's reset label now appends the absolute time in parentheses directly, matching Claude/Codex/OpenCode.

### Notes
- Appending the absolute time can now truncate the long "group · window" row name (#139), but the name column already had character-ellipsis trimming plus a full-name tooltip for exactly this case, so it was reused as-is. The gauge tooltip now only shows the same pace text other providers use — the duplicate absolute-time line was removed.
<!-- /en -->

## [1.41.8] - 2026-09-18

<!-- ko -->
### 수정
- **초기화 절대 시간 표시 설정이 Antigravity·OpenCode 에는 적용되지 않던 문제** — 설정 > "초기화 절대 시간 표시" 토글이 Claude·Codex 리셋 라벨에는 정상 반영되지만, Antigravity·OpenCode 는 토글과 무관하게 항상 같은 방식으로만 표시됐습니다(Antigravity 는 행 라벨이 항상 상대 시간뿐이고 툴팁은 항상 절대 시각을 붙였으며, OpenCode 의 롤링/주간/월간 라벨은 항상 절대 시각을 붙였습니다). 두 ViewModel 이 `FormatResetLabel` 호출 시 절대 시각 여부를 하드코딩해 설정값을 아예 받지 않은 게 원인이었습니다. 이제 두 공급자 모두 같은 설정값을 그대로 전달받습니다.

### 참고
- Antigravity 는 행 이름이 "그룹 · 창" 형태라 절대 시각까지 붙이면 이름이 잘리는 문제(#139)가 있어, 라벨 자체에는 여전히 절대 시각을 붙이지 않고 설정이 켜졌을 때만 툴팁에 절대 시각 줄을 추가합니다(꺼져 있으면 Claude·Codex 와 마찬가지로 어디에도 절대 시각이 붙지 않습니다). OpenCode 는 Claude·Codex 와 동일하게 라벨에 직접 괄호로 절대 시각을 붙이거나 뗍니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The "show absolute reset time" setting never reached Antigravity or OpenCode** — the toggle in Settings correctly changed Claude's and Codex's reset labels, but Antigravity and OpenCode always displayed the same way regardless of it (Antigravity's row label was always relative-only while its tooltip always showed the absolute time; OpenCode's Rolling/Weekly/Monthly labels always showed the absolute time). Both view models hardcoded whether to show the absolute stamp when calling `FormatResetLabel`, so the setting was never actually read. Both providers now receive the same setting value Claude and Codex do.

### Notes
- Antigravity's row name is a "group · window" combo (e.g. "Gemini Models · Weekly"), so appending the absolute time would truncate it (#139) — the row label itself still stays relative-only, and the absolute time is added to the tooltip only when the setting is on (when it's off, nothing shows it, same as Claude/Codex). OpenCode matches Claude/Codex exactly: the absolute time is appended in parentheses directly on the label when the setting is on, and omitted when it's off.
<!-- /en -->

## [1.41.7] - 2026-09-18

<!-- ko -->
### 수정
- **Codex Direct API 가 존재하지 않는 도메인·잘못된 스키마로 출시 이래 단 한 번도 성공한 적 없던 문제** — `api.openai-v2.com` 은 DNS 에 등록조차 안 된 도메인이었고, `auth.json` 토큰 경로(#148)와 응답 파싱 스키마도 실제 서버와 달랐습니다. 세 문제가 겹쳐 이 PC 에 유효한 Codex 로그인이 있어도 항상 로컬 세션 로그로만 조용히 폴백했습니다. 실제 codex CLI 가 쓰는 `chatgpt.com/backend-api/wham/usage` 엔드포인트와 `ChatGPT-Account-Id` 헤더, 실제 응답 스키마(`rate_limit.primary_window`/`secondary_window`)에 맞춰 다시 구현했습니다. 이 엔드포인트는 계정 단위 값을 돌려주므로, Claude 와 마찬가지로 다른 PC 에서 쓴 Codex 사용량도 이제 정상적으로 반영됩니다.

### 참고
- 여러 대의 PC 중 Codex 를 실제로 쓰지 않는 PC 에서도, 이 PC 에 유효한 Codex 로그인만 있으면 이제 계정 전체의 실제 사용량을 직접 보여줍니다(OneDrive 다중 PC 동기화 폴더에 의존하지 않습니다).
<!-- /ko -->

<!-- en -->
### Fixed
- **The Codex Direct API path had never succeeded once since it shipped, due to a nonexistent domain and a mismatched response schema** — `api.openai-v2.com` wasn't even registered in DNS, and both the `auth.json` token path (#148) and the response parsing schema didn't match the real server. Combined, this meant the app always fell back silently to the local session log even when this PC had a valid Codex login. Rewrote it against the endpoint the real codex CLI uses (`chatgpt.com/backend-api/wham/usage`), the required `ChatGPT-Account-Id` header, and the actual response schema (`rate_limit.primary_window`/`secondary_window`). Since this endpoint returns account-level data, Codex usage from other PCs now shows up correctly, the same way Claude already does.

### Notes
- On any PC with a valid Codex login — even one that doesn't actively use Codex — the account's real usage now shows directly, without depending on the OneDrive multi-PC sync folder.
<!-- /en -->

## [1.41.6] - 2026-09-15

<!-- ko -->
### 수정
- **Antigravity 최후 폴백 스냅샷의 모델이 전부 리셋을 지났을 때 빈 섹션·0% 게이지가 뜨던 문제** — v1.41.5 에서 넓힌 최후 폴백이 최대 24시간 전 관측치를 받다 보니, 그 안의 모델이 전부 리셋된 경우가 실제로 생겼습니다. 보여줄 모델도 없고 로컬에 실제 에러도 없다면 폴백 자체가 없었던 것으로 되돌려 섹션을 숨깁니다. 로컬에 로그인 필요 같은 진짜 에러가 있다면, 모델이 하나도 없어도 그 에러 안내는 계속 보여줍니다(섹션 전체가 하나의 표시 여부 값으로 묶여 있어, 자칫하면 에러까지 함께 가려질 수 있었습니다).

### 참고
- v1.41.5 의 다중 PC 동기화 최후 폴백 확장에 대한 리뷰 후속 조치입니다. 화면 흐름은 대부분 그대로이고, 위에 적은 좁은 경우(폴백 모델이 전부 만료)만 다듬었습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **An Antigravity last-resort snapshot whose models had all reset could leave an empty section with a misleading 0% gauge** — since v1.41.5's widened fallback can now pull in observations up to 24h old, every model bucket inside one could genuinely have reset by the time it's shown. When there's nothing left to show and no real local error, the fallback is now treated as if it were never available (the section stays hidden). If there IS a genuine local error (e.g. needs login), it still shows even when no model rows survive — the whole section shares one visibility flag, so clearing it unconditionally would have hidden the error message too.

### Notes
- Follow-up from review on v1.41.5's multi-PC sync last-resort fallback. Most of the user-facing flow is unchanged; only the narrow case above (every fallback model already expired) was refined.
<!-- /en -->

## [1.41.5] - 2026-09-15

<!-- ko -->
### 수정
- **다중 PC 동기화 중 Claude 만 다른 PC 값을 최후 폴백으로 쓸 수 있어, Codex·OpenCode·Antigravity 는 원본 PC 가 잠자기·종료 상태로 신선도 기준(기본 5분)만 지나도 게이지가 사라지던 문제** — v1.41.4 에서 Claude 에만 추가했던 "당일 관측치면 오래됐어도 창이 아직 유효한 한 최후 폴백으로 쓴다" 로직을 세 provider 에도 동일하게 적용했습니다. Codex·Antigravity 는 계정 단위 할당량을, OpenCode 는 공식 웹 콘솔 값을 다른 PC 가 관측한 그대로(최대 24시간) 보여줍니다.

### 참고
- 최후 폴백을 넓히면서 두 가지를 함께 다잡았습니다. (1) Codex·Antigravity 는 이 PC 의 실제 로그인 필요·조회 실패 같은 에러가 있으면, 폴백 값이 있어도 그 에러 안내를 가리지 않습니다. (2) OpenCode 는 롤링·주간·월간 창 중 하나라도 그 사이 리셋됐으면 스냅샷 전체를 버리고, Antigravity 는 모델별로 리셋 시각이 지난 행만 개별적으로 숨깁니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Only Claude could use another PC's stale-but-still-valid quota as a last resort during multi-PC sync — Codex, OpenCode, and Antigravity gauges would go blank as soon as the source PC had been asleep or off longer than the default 5-minute freshness window** — the "use today's observation even if it's stale, as long as its window hasn't reset" fallback added for Claude in v1.41.4 now applies to all three. Codex/Antigravity show the other PC's account-level quota, and OpenCode shows its official web-console figures, exactly as observed there (up to 24h old).

### Notes
- Widening the fallback came with two safeguards. (1) For Codex/Antigravity, a genuine local error on this PC (needs login, query failed) is never hidden behind a fallback value. (2) OpenCode discards the whole cached snapshot if any of its rolling/weekly/monthly windows has reset in the meantime, while Antigravity instead hides only the individual model rows whose own reset time has passed.
<!-- /en -->

## [1.41.4] - 2026-09-07

<!-- ko -->
### 수정
- **다중 PC 동기화 중인데도 로컬 API 가 실패하면 무조건 "자동 재시도"만 뜨던 문제** — 동기화된 다른 PC 의 quota 를 폴백으로 쓰는 기능은 이미 있었지만, 신선도 기준(기본 5분, 최대 60분)을 넘기면 무조건 버려졌습니다. 그런데 403 permission_error 쿨다운은 90분이라, 두 PC 가 동시에 이 쿨다운에 걸리면 정작 필요한 순간에 폴백도 못 쓰는 공백이 있었습니다(실측: 한 PC 의 마지막 관측이 87분 전). 사용량 %는 창이 리셋되기 전까지 증가만 하므로, 그 창이 아직 유효하다면 당일 관측치는 오래됐어도 "적어도 이만큼은 썼다"는 유효한 하한입니다 — 창이 이미 리셋된 스냅샷만 걸러내고 최후 폴백으로 씁니다.

### 참고
- 로컬 API 가 실제로 끊긴 경우(로그인 필요·권한 거부 등)의 안내는 최후 폴백 값이 있어도 그대로 뜹니다 — 폴백은 숫자만 채울 뿐, 실제 문제를 가리지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Multi-PC sync showed only a bare "retrying" message even when another PC's quota was available** — the sync fallback already existed, but any snapshot older than the freshness window (5 min by default, capped at 60) was discarded outright. The 403 permission_error cooldown is 90 minutes, though, so when two PCs hit that cooldown around the same time, the fallback had nothing to use right when it mattered most (observed: one PC's last successful reading was 87 minutes stale). Usage percentage only rises until its window resets, so a same-day reading is still a valid lower bound as long as that window hasn't reset yet — snapshots whose window has already reset are filtered out before being used as a last resort.

### Notes
- A genuine local failure (needs login, permission denied, etc.) still shows its real notice even when a last-resort value is available — the fallback only fills in the number, it never hides an actual problem.
<!-- /en -->

## [1.41.3] - 2026-08-28

<!-- ko -->
### 수정
- **구독 중이어도 오늘 Codex 를 쓰지 않으면 Codex 섹션이 사라지던 문제** — 섹션을 화면에 남길지 정하는 조건이 `5시간 창 사용률 · 오류` 만 봤습니다. Codex 의 5시간 창은 초기화 시각이 지나면 통째로 버려져 0% 가 되므로, 오늘 Codex 를 쓰지 않은 날에는 두 조건이 모두 거짓이라 `데이터 없는 공급자 자동 숨김`(기본 켜짐)과 맞물려 아직 살아 있는 주간 창(실측 21% · 09-02 초기화)과 `ChatGPT Plus` 배지를 손에 든 채로 Codex 가 팝업에서 통째로 사라졌습니다. 주간 창 사용률, 아직 살아 있는 창을 알고 있다는 사실, 오늘 토큰 기록, 그리고 유료 구독 중이라는 사실(`~/.codex/auth.json` id_token 의 `chatgpt_plan_type`)도 표시 근거로 인정합니다.

### 참고
- 화면에 보이는 값은 달라지지 않습니다. 사라지던 섹션이 그대로 남을 뿐입니다.
- `free` 등급과 로그아웃(API 키 모드 포함) 상태는 구독으로 치지 않습니다. 구독 여부는 세션 로그에 남은 과거 요금제가 아니라 **지금 로그인된 계정**(`~/.codex/auth.json`)에서만 읽습니다 — 로그의 `plan_type` 은 날짜와 무관하게 남아 로그아웃 뒤에도 사라지지 않기 때문입니다.
- 다만 로그아웃 전에 받아 둔 창이 아직 초기화 전이면, 그 창이 끝날 때까지는 게이지가 남습니다(최대 주간 창 하나).
<!-- /ko -->

<!-- en -->
### Fixed
- **The Codex section disappeared on a day without Codex use, even on a paid plan** — The rule deciding whether to keep the section on screen looked only at the five-hour window percentage and errors. Codex drops a five-hour window whole once its reset time passes, so it reads 0%; on a day without Codex use both conditions were false, and together with `Hide providers without data` (on by default) the whole Codex section vanished — while a still-live weekly window (measured 21%, resetting 09-02) and the `ChatGPT Plus` badge were sitting right there. The weekly window percentage, knowing a window is still live, today's token record, and an active paid subscription (`chatgpt_plan_type` in the `~/.codex/auth.json` id_token) now count as something to show.

### Notes
- No displayed value changes. The section that used to disappear simply stays.
- A `free` plan or a signed-out state (including API-key mode) does not count as a subscription. Subscription status is read only from **the currently signed-in account** (`~/.codex/auth.json`), never from the plan type left in session logs — that one survives sign-out, since it is picked up regardless of date.
- A window fetched before signing out still shows until it resets, though (at most one weekly window).
<!-- /en -->

## [1.41.2] - 2026-08-26

<!-- ko -->
### 수정
- **구독 중이어도 그날 첫 사용 전에는 Claude 섹션이 사라지던 문제** — 섹션을 화면에 남길지 정하는 조건이 `오늘 토큰 · 5시간 창 사용률 · 오류` 만 봤습니다. 아직 Claude 를 쓰지 않은 아침에는 셋 다 0 이라, `데이터 없는 공급자 자동 숨김`(기본 켜짐)과 맞물려 `Claude Max 5x` 등급도 이미 받아 둔 게이지(5시간 2% · 7일 70%)도 손에 든 채로 Claude 가 팝업에서 통째로 사라졌습니다. 받아 둔 공식 할당량과 유료 구독 중이라는 사실(`~/.claude/.credentials.json` 의 `subscriptionType`)도 표시 근거로 인정합니다.

### 참고
- 화면에 보이는 값은 달라지지 않습니다. 사라지던 섹션이 그대로 남을 뿐입니다.
- `free` 등급과 로그아웃 상태는 구독으로 치지 않습니다 — 이 경우 종전대로 숨겨집니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The Claude section disappeared before the day's first use, even on a paid plan** — The rule deciding whether to keep the section on screen looked only at today's tokens, the five-hour window percentage, and errors. On a morning when Claude hasn't been used yet all three are zero, so together with `Hide providers without data` (on by default) the whole Claude section vanished — while the `Claude Max 5x` badge and the already-fetched gauges (5-hour 2%, 7-day 70%) were sitting right there. A fetched official quota, and an active paid subscription (`subscriptionType` in `~/.claude/.credentials.json`), now count as something to show.

### Notes
- No displayed value changes. The section that used to disappear simply stays.
- A `free` plan or a signed-out state does not count as a subscription — those stay hidden as before.
<!-- /en -->

## [1.41.1] - 2026-08-25

<!-- ko -->
### 수정
- **다른 PC 에서만 OpenCode 를 쓰면 그 게이지가 이 PC 화면에서 사라지던 문제** — 동기화로 받은 OpenCode Go 공식 할당량은 정상적으로 넘어와 적용까지 되는데, 섹션을 화면에 남길지 정하는 조건이 `오늘 요청 수 · 이 PC 의 이번 달 로컬 기록 · 오류` 만 보고 있었습니다. 이 PC 에서 OpenCode 를 쓰지 않으면 셋 다 없어서, `데이터 없는 공급자 자동 숨김`(기본 켜짐)과 맞물려 게이지 값을 손에 들고도 OpenCode 가 팝업에서 통째로 사라졌습니다. 받은 공식 할당량과, 그 값이 시효를 넘겨 `기기명의 15:02 값 · 갱신 대기 중` 안내로 바뀐 경우도 표시 근거로 인정합니다.

### 참고
- 1.38.9 에서 고친 것은 같은 증상의 다른 경로(다른 PC 의 합산 토큰이 버려지던 문제)로, 관측한 PC 도 그날 토큰이 0 이면 여전히 섹션이 사라졌습니다.
- 화면에 보이는 값은 달라지지 않습니다. 사라지던 섹션이 그대로 남을 뿐입니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **OpenCode gauges vanished on a PC that only receives them** — The official OpenCode Go quota synchronized from another PC arrived and was applied correctly, but the rule deciding whether to keep the section on screen looked only at today's request count, this PC's local usage for the month, and errors. On a PC where OpenCode is never used none of the three exist, so together with `Hide providers without data` (on by default) the whole OpenCode section disappeared even though the gauge values were already in hand. A received official quota — and the `<device> value from 15:02 · awaiting refresh` notice it turns into once it passes its lifetime — now counts as something to show.

### Notes
- The 1.38.9 fix covered a different path to the same symptom (another PC's merged token totals being discarded); the section still disappeared whenever the observing PC had no tokens that day.
- No displayed value changes. The section that used to disappear simply stays.
<!-- /en -->

## [1.41.0] - 2026-08-20

<!-- ko -->
### 추가
- **내 구독 등급이 화면에 나옵니다** — 각 에이전트 상세를 펼치면 이름 아래에 `Claude Max 5x`, `ChatGPT Plus`, `OpenCode Go` 같은 배지가 붙습니다. Claude 는 Max 안에서도 5x·20x 로 한도가 4배 차이 나므로 배수까지 함께 표시합니다.
- Codex 배지는 오늘 Codex 를 아직 쓰지 않아 세션 로그에 사용량이 없을 때도 로그인 정보에서 요금제를 읽어 채웁니다.
- 설정 → 표시 옵션의 `Codex 플랜 배지 표시` 가 `구독 등급 배지 표시` 로 바뀌어 모든 에이전트의 배지를 함께 켜고 끕니다. 예전에 이 항목을 꺼 두었다면 그 설정이 그대로 유지됩니다.

### 참고
- 등급을 알 수 없는 경우에는 `ChatGPT plan` 같은 빈 껍데기 문구 대신 배지를 표시하지 않습니다. Gemini CLI 는 등급을 알 수 있는 로컬 자료가 없어 배지가 없습니다.
- **구독 만료일은 표시하지 않습니다** — Claude 는 앱이 쓰는 토큰으로 결제 정보를 볼 수 없고, Codex 는 만료 정보가 갱신되지 않아 이미 지난 날짜가 남아 있습니다. 잘못된 날짜를 보여 주는 대신 표시하지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Your subscription plan is now on screen** — expanding an agent's details shows a badge such as `Claude Max 5x`, `ChatGPT Plus`, or `OpenCode Go` under its name. Claude Max comes in 5x and 20x with a 4x difference in limits, so the multiplier is shown too.
- The Codex badge is filled in from the local sign-in file when today's session logs carry no usage yet.
- Settings → Display options renamed `Show Codex plan badge` to `Show subscription plan badge`; it now toggles every agent's badge at once, and an existing "off" choice is preserved.

### Notes
- When the plan cannot be determined the badge is hidden rather than showing a placeholder like `ChatGPT plan`. Gemini CLI has no local source for its tier, so it has no badge.
- **Renewal/expiry dates are not shown** — Claude's Claude Code token cannot read billing data, and Codex's expiry claim is not refreshed (it still carries a date from two months ago while the plan is active). A wrong date is worse than none.
<!-- /en -->

## [1.40.0] - 2026-08-20

<!-- ko -->
### 추가
- **`오늘 N개 세션` 을 누르면 그 세션들이 목록으로 펼쳐집니다** — 줄마다 프로젝트 이름, 브랜치, 오늘 그 세션이 쓴 토큰, 마지막 활동 시각이 나옵니다. 최근 활동 순으로 정렬되고, 최근 10분 안에 기록이 있는 세션은 초록 점으로 구분합니다. 줄에 마우스를 올리면 그 세션의 첫 프롬프트와 전체 경로를 볼 수 있습니다. 기본은 접힌 상태라 기존 화면 높이는 그대로입니다.
- 워크트리에서 돌린 세션은 마지막 폴더 이름(`auto-update-logic-3db433` 같은 해시 이름) 대신 저장소 이름으로 표시하고, 어느 워크트리인지는 브랜치로 구분합니다.
- 다중 PC 동기화로 다른 PC 의 세션이 합계에 섞여 있으면, 목록 아래에 `다른 PC 세션 N개는 목록에 없음` 이라고 적습니다(트랜스크립트는 그 PC 에만 있어 목록으로 만들 수 없습니다).

### 참고
- 이 수는 **지금 실행 중인 세션이 아니라 오늘 기록이 남은 세션**의 수입니다. 세션 종료는 트랜스크립트에 남지 않아 정확한 "활성" 판정은 불가능하며, 초록 점은 "최근 10분 안에 기록이 있었다"는 뜻입니다.
<!-- /ko -->

<!-- en -->
### Added
- **Clicking `N session(s) today` expands the list of those sessions** — each row shows the project name, branch, tokens that session spent today, and its last activity time. Rows are ordered by most recent activity, and sessions written to within the last 10 minutes get a green dot. Hovering a row reveals its first prompt and full path. The list starts collapsed, so the popup keeps its current height.
- Sessions run from a worktree are listed under the repository name instead of the hash-suffixed worktree folder (`auto-update-logic-3db433`); the branch tells the worktrees apart.
- When multi-PC sync mixes other devices into the session count, the list notes `N session(s) from other PCs not listed` — their transcripts live on those PCs and cannot be listed here.

### Note
- The count is **sessions with activity recorded today, not sessions running right now**. Transcripts do not record when a session ends, so "active" cannot be determined exactly; the green dot means "written to within the last 10 minutes".
<!-- /en -->

## [1.39.2] - 2026-08-12

<!-- ko -->
### 변경
- **Antigravity 게이지가 5시간 → 주간 순으로 고정됩니다** — 사용량이 많은 순으로 세우고 있어서 새로고침할 때마다 네 칸의 자리가 뒤바뀌었고, 5시간·주간이 섞여 나와 Claude·Codex 와 읽는 방식이 달랐습니다. 이제 모델 그룹별로 묶고 그 안에서 짧은 창이 위로 갑니다.
- **게이지 아래에 `45% 사용 · 잔량 55%` 요약이 추가됐습니다** — Claude·Codex 게이지에만 있던 한 줄입니다.
- **게이지 툴팁이 페이스 문구로 통일됐습니다** — `시간 50% 경과 · 사용 45% · 5%p 여유` 처럼 Claude·Codex 와 같은 내용을 보여주고, 리셋 절대 시각은 그 아래 줄에 남습니다.
- **상세 맨 아래에 데이터 출처 안내가 생겼습니다** — 다른 에이전트와 같은 자리입니다. 다른 PC 가 올린 값을 보고 있을 때는 오른쪽에 그 PC 와 관측 시각을 적습니다.
<!-- /ko -->

<!-- en -->
### Changed
- **Antigravity gauges are pinned to 5-hour → weekly order** — They were sorted by usage, so the four rows swapped places on every refresh and the 5-hour and weekly windows came out interleaved, unlike Claude and Codex. Rows are now grouped by model group, shortest window first.
- **Each gauge carries a `45% used · 55% remaining` summary line** — the single line that previously existed only on the Claude and Codex gauges.
- **Gauge tooltips now show the same pace text as the other agents** — `Time 50% · Used 45% · 5pp behind`, with the absolute reset stamp on the line below.
- **The detail ends with a data-source note** — same position as the other agents. When another PC's snapshot is on screen, that device and observation time are shown on the right.
<!-- /en -->

## [1.39.1] - 2026-08-12

<!-- ko -->
### 변경
- **Antigravity 상세가 다른 에이전트와 같은 모양으로 표시됩니다** — 혼자만 별도 카드 안에 그려져 제목·퍼센트·리셋 시각이 따로 놀았습니다. 이제 Claude·Codex·OpenCode 와 같은 한 줄 구성(`이름 · 사용률 · 리셋까지 남은 시간` + 게이지)을 씁니다. 요금제 이름은 Codex 의 플랜 배지와 같은 자리에 놓았고, 창 목록 안의 별도 스크롤도 없앴습니다.
- **Antigravity 게이지에도 시간선이 표시됩니다** — 창이 얼마나 흘렀는지 알려 주는 세로 마커를 다른 에이전트와 같은 모양으로 추가했습니다. 마커보다 게이지가 앞서 있으면 이번 창을 평소보다 빨리 쓰고 있다는 뜻입니다. 창 길이(주간·5시간)를 알 수 없는 항목에는 위치를 지어내지 않고 마커를 그리지 않습니다.
- **창 이름을 `Gemini 모델 · 주간` 처럼 줄였습니다** — 퍼센트가 사용률인데 이름은 `잔여량` 이라 값이 반대로 읽혔고, 이름이 길어 잘리기도 했습니다. 리셋 시각의 절대 표기(`(08-14 18:44)`)는 한 줄을 넘기므로 게이지 툴팁으로 옮겼습니다. 전체 이름도 툴팁에서 볼 수 있습니다.
<!-- /ko -->

<!-- en -->
### Changed
- **The Antigravity detail now matches the other agents** — It was the only section drawn inside its own card, with the name, percentage and reset time each on a separate line. It now uses the same single-row layout as Claude, Codex and OpenCode (`name · usage · time to reset` plus a gauge). The plan name sits where Codex shows its plan badge, and the separate scrollbar inside the window list is gone.
- **The Antigravity gauges show a timeline marker** — The vertical marker for how far the window has elapsed is now drawn the same way as for the other agents. A gauge ahead of the marker means the window is being consumed faster than the clock. Entries whose window length is unknown get no marker rather than an invented position.
- **Window names are shortened to `Gemini Models · Weekly`** — The percentage is usage, but the name said `Remaining`, so the value read backwards; the long names were also being truncated. The absolute reset stamp (`(08-14 18:44)`) does not fit on one line and moved to the gauge tooltip, which also carries the full name.
<!-- /en -->

## [1.39.0] - 2026-08-11

<!-- ko -->
### 수정
- **Antigravity 게이지가 사전 설정 없이는 뜨지 않던 문제** — 사용량을 조회하기도 전에 사용자가 직접 만들어야 하는 OAuth client 파일을 요구해, 그 파일이 없는 대부분의 PC 에서 섹션이 조용히 사라졌습니다. 파일을 만들려면 실행 중인 `language_server.exe` 의 400MB 메모리 덤프를 떠서 값을 뽑아내야 했습니다. 그런데 Windows 자격 증명 관리자에는 refresh token 뿐 아니라 **아직 유효한 access token 이 함께** 저장돼 있어서, 이 과정 자체가 필요 없었습니다. 이제 저장된 토큰을 먼저 쓰고, 만료됐을 때만 설치된 `language_server.exe` 에서 client 값을 자동으로 찾아 갱신합니다. Antigravity 에 로그인만 되어 있으면 **설정할 것이 없습니다.**

### 변경
- **Antigravity 사용량이 앱 화면과 같은 게이지로 표시됩니다** — 기존에는 `retrieveUserQuota` 가 주는 모델별 요청 잔량을 보여줘서, Antigravity 의 `Models & Usage` 화면에 있는 게이지와 서로 다른 값이었습니다. 이제 같은 출처(`retrieveUserQuotaSummary`)를 사용해 `Gemini Models` 와 `Claude and GPT models` 각각의 **주간·5시간 잔여량** 네 칸을 그대로 보여줍니다.
- **아직 쓰지 않은 창도 표시합니다** — 사용률이 0% 인 항목을 목록에서 빼고 있어서, 그 주에 아무것도 쓰지 않았으면 상세를 펼쳐도 빈 화면이었습니다. Antigravity 앱은 이 경우에도 100% 게이지를 보여줍니다.
- **트레이 게이지는 가장 많이 쓴 창을 기준으로 합니다** — 창마다 한도가 따로 걸리므로 평균을 쓰면 급한 제약이 가려집니다(주간 90% + 5시간 0% → 45%로 표시되던 문제).
- **게이지 이름이 앱 언어로 표시됩니다** — 서버는 이름을 영어로만 내려주므로 `Gemini 모델 · 주간 잔여량` 처럼 네 가지 언어로 옮겨 보여줍니다. 아직 모르는 항목이 오면 서버가 준 문구를 그대로 씁니다.
- Antigravity 를 실행하지 않아도 조회됩니다. 앱의 로컬 서버가 아니라 Google 백엔드를 직접 호출합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The Antigravity gauge never appeared without manual setup** — Before reading any usage, the app demanded an OAuth client file that users had to create themselves, so on most PCs the section simply vanished. Producing that file meant taking a 400MB memory dump of the running `language_server.exe` and extracting the values by hand. Yet the Windows Credential Manager already stores **a still-valid access token** alongside the refresh token, which made the whole procedure unnecessary. The stored token is now used first, and the client values are located automatically from the installed `language_server.exe` only when the token has expired. If you are signed in to Antigravity, **there is nothing to configure.**

### Changed
- **Antigravity usage now shows the same gauge as the app itself** — The old call (`retrieveUserQuota`) returned per-model request allowances, which did not match the gauge on Antigravity's `Models & Usage` screen. The app now reads the same source (`retrieveUserQuotaSummary`) and shows the four windows verbatim: weekly and five-hour remaining for `Gemini Models` and for `Claude and GPT models`.
- **Windows you have not used yet are kept on screen** — Rows at 0% usage were filtered out, so during a week with no activity the expanded view was blank. Antigravity itself shows a full gauge in that situation.
- **The tray gauge follows the most consumed window** — Each window carries its own limit, so averaging hides the binding constraint (90% weekly + 0% five-hour used to read as 45%).
- **Gauge labels follow the app language** — The server sends these names in English only, so they are now translated into all four languages (for example `Gemini 모델 · 주간 잔여량`). Unrecognized entries keep the server's own wording.
- Usage is read even when Antigravity is not running, since the request goes to Google's backend rather than the app's local server.
<!-- /en -->

## [1.38.11] - 2026-08-11

<!-- ko -->
### 수정
- **PC 재부팅 뒤 OpenCode 로그인이 풀린 것처럼 보이던 문제** — 부팅 직후에는 네트워크가 아직 올라오지 않아 자동 조회의 탐색 자체가 실패하는데, 앱은 이 실패를 로그아웃과 똑같이 다뤄 `OpenCode 로그인` 버튼을 띄우고 30분 동안 재시도하지 않았습니다. 세션 쿠키는 멀쩡한데도 다시 로그인해야 하는 것처럼 보였습니다. 이제 서버가 로그인 페이지로 되돌린 경우에만 로그인이 풀린 것으로 판정하고, 탐색 실패·응답 없음처럼 확인 자체를 못 한 경우에는 버튼 대신 `공식 할당량을 잠시 못 읽었습니다 · 곧 다시 시도` 안내를 표시하며 1분부터 시작하는 짧은 간격으로 다시 확인합니다. 조용히 넘어가던 탐색 실패도 이유가 기록됩니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **OpenCode looked signed out after a PC reboot** — Right after boot the network is not up yet, so the automatic read's navigation fails outright, and the app treated that failure exactly like a sign-out: it showed the `Sign in to OpenCode` button and stopped retrying for 30 minutes, even though the session cookie was still valid. A sign-out is now recognized only when the server redirects to the login page. When the check itself could not be completed — navigation failure, no response — the button is replaced with `Couldn't read the official quota right now · retrying soon`, and the next check starts one minute later with a short back-off. Navigation failures that used to pass silently are now recorded with a reason.
<!-- /en -->

## [1.38.10] - 2026-08-10

<!-- ko -->
### 수정
- **동기화 값만 쓰는 PC에서 로그인이 풀린 것처럼 보이던 문제** — 다른 PC가 관측한 OpenCode 공식 할당량이 유효시간(최대 40분)을 넘기면 게이지가 사라지고 `OpenCode 로그인` 버튼이 노출됐습니다. 그 PC는 로그인한 적도, 할 이유도 없는데 로그인을 요구하는 화면이라 동기화가 끊긴 것으로 오해하기 쉬웠습니다. 이제 오늘 다른 PC가 관측한 이력이 있으면 버튼 대신 `기기명의 15:02 값 · 갱신 대기 중` 안내를 표시하고, 관측 이력이 아예 없을 때만 로그인 버튼을 남깁니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **A PC that only consumes synchronized values looked signed out** — Once the OpenCode official quota observed by another PC passed its lifetime (up to 40 minutes), the gauges disappeared and the `Sign in to OpenCode` button took their place, even though that PC had never signed in and had no reason to. The screen now shows `<device> value from 15:02 · awaiting refresh` whenever another PC observed the quota today, and keeps the sign-in button only when there is no observation at all.
<!-- /en -->

## [1.38.9] - 2026-08-10

<!-- ko -->
### 수정
- **다른 PC에서만 쓰는 공급자 섹션이 통째로 보이지 않던 문제** — 동기화 합계를 화면에 반영할지 판단할 때 "사용량이 있는 기기"가 2대 이상일 것을 요구했습니다. 이 PC에서 한 번도 쓰지 않은 공급자(예: OpenCode)는 기기 수가 1이 되어 다른 PC 값이 통째로 버려졌고, "데이터 없는 공급자 자동 숨김"과 맞물려 섹션 자체가 사라졌습니다. 이제 합계에 데이터가 있으면 기기 수와 무관하게 표시합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **A provider section was missing entirely when only another PC used it** — Applying synchronized totals required at least two devices with usage. A provider never used on this PC (for example OpenCode) produced a device count of one, so the other PC's totals were discarded, and combined with "hide providers without data" the section disappeared. Totals that contain data are now displayed regardless of device count.
<!-- /en -->

## [1.38.8] - 2026-08-10

<!-- ko -->
### 수정
- **OpenCode 로그인이 반복해서 풀린 것처럼 보이던 문제** — 자동 조회 때 WebView2가 이미 열고 있는 워크스페이스 주소를 WPF `Source`에 다시 지정하면 같은 값으로 처리되어 탐색이 시작되지 않았습니다. 20초 타임아웃을 로그인 해제로 잘못 표시하던 경로를 고쳐, 같은 주소에도 명시적으로 새 탐색을 실행합니다.
- **OneDrive 동기화 파일이 있어도 다른 PC에 OpenCode 게이지가 나오지 않던 문제** — 공식 값의 5분 유효시간이 30분 웹 재시도와 2분 폴링·클라우드 전송 지연보다 짧아 다른 PC가 읽을 기회를 놓쳤습니다. 마지막 정상 관측 시각을 보존하면서 OpenCode에만 최대 40분의 제한된 보조 유효시간을 적용하고, 롤링 초기화가 지난 값은 즉시 폐기합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **OpenCode repeatedly appeared signed out** — Assigning the already-open workspace URL to the WPF WebView2 `Source` again was treated as an unchanged value, so no navigation started. The resulting 20-second timeout was incorrectly presented as a sign-out. Automatic reads now explicitly navigate even when the URL is unchanged.
- **OpenCode gauges did not appear on another PC despite a synchronized OneDrive file** — The five-minute official-value lifetime was shorter than the 30-minute web retry plus two-minute polling and cloud transfer delay, leaving the receiving PC little opportunity to read it. OpenCode now preserves the original observation time and uses a bounded 40-minute fallback, while immediately rejecting values after the rolling reset.
<!-- /en -->

## [1.38.7] - 2026-08-10

<!-- ko -->
### 추가
- **OpenCode 공식 사용량 다중 PC 동기화** — 한 PC에서 읽은 OpenCode Go 공식 롤링·주간·월간 사용률과 초기화 시각을 기존 공유 폴더 스냅샷에 포함합니다. 현재 PC에서 공식 값을 읽지 못하면 5분 이내에 다른 PC가 관측한 최신 값으로 같은 게이지와 시간선을 표시합니다.

### 보안
- **인증 정보는 동기화 대상에서 제외** — OpenCode 로그인 쿠키, 웹 세션, 워크스페이스 URL은 공유하지 않습니다. 로컬 토큰 합계는 기존처럼 PC별 스냅샷을 병합합니다.
<!-- /ko -->

<!-- en -->
### Added
- **Multi-PC sync for official OpenCode usage** — Official OpenCode Go rolling, weekly, and monthly utilization and reset times observed on one PC are now included in the existing shared-folder snapshot. If the current PC cannot read official usage, it displays the newest value observed by another PC within five minutes, including matching gauges and timelines.

### Security
- **Authentication data stays local** — OpenCode sign-in cookies, web sessions, and workspace URLs are never synchronized. Local token totals continue to be merged from per-device snapshots as before.
<!-- /en -->

## [1.38.6] - 2026-08-10

<!-- ko -->
### 수정
- **OpenCode 로그인 버튼이 존재하지 않는 주소를 열던 문제** — 앱이 로그인과 자동 조회를 현재 404인 `https://opencode.ai/workspace`에서 시작하고 있었습니다. OpenCode 공식 페이지가 연결하는 정상 로그인 진입점 `https://opencode.ai/auth`를 사용하도록 수정했습니다.
- **OpenCode 로그인이 5분 뒤 풀린 것처럼 보이던 문제** — 로그인 후 확인한 `https://opencode.ai/workspace/{id}/go` 주소를 보존하지 않아 캐시 만료 때 다시 404로 이동하고, 조회 실패를 로그인 해제로 표시했습니다. 성공한 워크스페이스 주소를 엄격히 검증해 앱 데이터에 저장하고 자동 새로고침과 앱 재시작에서 재사용합니다. 기존 앱 전용 WebView2 쿠키 저장소는 그대로 유지합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The OpenCode sign-in button opened a nonexistent URL** — Sign-in and automatic reads started at `https://opencode.ai/workspace`, which now returns 404. The app now uses `https://opencode.ai/auth`, the valid sign-in entry point linked by the official OpenCode site.
- **OpenCode appeared signed out after five minutes** — The successful `https://opencode.ai/workspace/{id}/go` route was discarded, so cache expiry navigated back to the 404 and presented the read failure as a sign-out. Successful workspace routes are now strictly validated, stored in app data, and reused for automatic refreshes and app restarts. The existing app-owned WebView2 cookie store remains unchanged.
<!-- /en -->

## [1.38.5] - 2026-08-10

<!-- ko -->
### 개선
- **OpenCode 상세 화면에서 중복 기간 통계 제거** — 공식 롤링·주간·월간 할당량 게이지 아래에 별도로 표시되던 로컬 DB 기준 `최근 5시간`, `최근 7일`, `이번 달` 누적 행과 중복 할당량 문구를 제거했습니다. 공식 게이지, 오늘의 토큰 타일, 데이터 출처만 남겨 Claude·Codex와 같은 정보 밀도로 정리했습니다. 로컬 기간 집계 자체는 비활성 공급자 판정을 위해 내부적으로 유지합니다.
- **OpenCode 공식 게이지에 시간선 추가** — Claude·Codex와 동일한 현재 시간 위치선을 롤링·주간·월간 게이지에 추가했습니다. 롤링은 5시간, 주간은 7일, 월간은 실제 달 길이를 기준으로 매초 위치를 갱신하며 만료된 창에는 표시하지 않습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Removed duplicate period totals from the OpenCode details** — Removed the local-database `Last 5 hours`, `Last 7 days`, and `This month` rows and the redundant quota caption below the official rolling, weekly, and monthly gauges. The panel now keeps only the official gauges, today's token tiles, and the data-source note, matching the information density of Claude and Codex. Local period aggregation remains available internally for inactive-provider detection.
- **Added timelines to the official OpenCode gauges** — Added the same current-time marker used by Claude and Codex to the rolling, weekly, and monthly gauges. Positions update every second using a 5-hour rolling window, a 7-day weekly window, and the actual calendar-month length; expired windows hide the marker.
<!-- /en -->

## [1.38.4] - 2026-08-10

<!-- ko -->
### 개선
- **OpenCode 게이지를 Claude·Codex와 같은 모습으로 통일** — OpenCode Go의 롤링·주간·월간 사용량에서 별도의 큰 배경 카드를 제거하고, 각 항목을 다른 공급자와 같은 `이름 / 사용률+초기화 / 얇은 게이지` 구조와 간격으로 정리했습니다. OpenCode 제목 행도 로그인된 경우 요청 횟수 대신 롤링 사용률을 표시하며, 주황색 게이지에는 다른 공급자와 같은 방향의 그라데이션을 적용했습니다.
- **OpenCode 초기화 문구 중복 제거** — `초기화 · 3시간 후 초기화`처럼 같은 의미가 반복되던 문구를 Claude·Codex와 동일한 초기화 표기로 맞췄습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Matched OpenCode gauges to the Claude and Codex presentation** — Removed the separate large background card around OpenCode Go rolling, weekly, and monthly usage. Each item now follows the same `label / percentage + reset / slim gauge` structure and spacing as the other providers. When signed in, the OpenCode header shows rolling usage instead of request count, and its orange gauge now uses the same gradient direction as the other providers.
- **Removed duplicate OpenCode reset wording** — Reset labels no longer repeat the same meaning, such as `Resets · resets in 3 hours`, and now use the same reset format as Claude and Codex.
<!-- /en -->

## [1.38.3] - 2026-08-10

<!-- ko -->
### 수정
- **OpenCode 로그인 창이 화면 밖에 남아 보이지 않던 문제** — WebView2 초기화를 위해 창을 화면 밖에 한 번 표시한 뒤 자동 중앙 배치에 맡겼지만, 이미 표시된 WPF 창은 위치를 다시 계산하지 않아 그대로 숨을 수 있었습니다. 로그인할 때 현재 모니터 작업 영역의 중앙 좌표를 직접 계산해 창을 복원하고 전면 활성화합니다. 음수 좌표를 쓰는 보조 모니터와 작은 작업 영역도 처리합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The OpenCode sign-in window could remain invisible off-screen** — The window was first shown outside the desktop to initialize WebView2 and then relied on automatic centering, but WPF does not reposition a window that has already been shown. Sign-in now restores the window, calculates explicit centered coordinates inside the current monitor's work area, and brings it to the foreground. Negative-coordinate secondary monitors and small work areas are covered as well.
<!-- /en -->

## [1.38.2] - 2026-08-10

<!-- ko -->
### 추가
- **OpenCode Go 실제 사용량 게이지** — 앱 전용 로그인 창에서 OpenCode에 한 번 로그인하면 공식 콘솔이 제공하는 롤링·주간·월간 사용률과 초기화 시각을 트레이 팝업에 표시합니다. Chrome·Edge 프로필이나 기존 브라우저 쿠키는 읽지 않으며 로그인 세션은 앱 전용 WebView2 데이터 폴더에 격리합니다.
- **안전한 로컬 통계 폴백** — 로그인하지 않았거나 웹 인증·내부 응답 파싱이 실패해도 OpenCode 로컬 DB의 토큰·요청·비용 통계는 그대로 표시합니다. 임의 퍼센트는 다시 만들지 않습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Actual OpenCode Go usage gauges** — After a one-time sign-in in the app-owned login window, the tray popup shows the rolling, weekly, and monthly usage percentages and reset times supplied by the official OpenCode console. The app does not read Chrome or Edge profiles or reuse existing browser cookies; its session stays isolated in an app-owned WebView2 data folder.
- **Safe local-statistics fallback** — OpenCode token, request, and cost totals from the local database remain available when the user has not signed in or web authentication/internal-response parsing fails. No estimated percentage is reintroduced.
<!-- /en -->

## [1.38.1] - 2026-08-10

<!-- ko -->
### 개선
- **OpenCode 사용량을 실제 할당량처럼 보이게 하던 추정 퍼센트 제거** — 기존 막대는 오늘 출력 토큰을 최근 7일 중 가장 많이 쓴 날과 비교했을 뿐인데, 일반 할당량 막대와 같은 모양이라 남은 무료 한도로 오해할 수 있었습니다. OpenCode가 무료·Zen 총량을 로컬 DB에 제공하지 않으므로 임의 퍼센트를 더 이상 만들지 않습니다.
- **OpenCode 기간별 실제 누적 사용량 추가** — 로컬 DB에서 최근 5시간·7일·이번 달의 토큰, 요청 수, 기록된 비용을 집계해 표시합니다. 오늘 사용이 없어도 기간 내 기록이 있으면 OpenCode 패널을 유지합니다.
- **OpenCode 무료·Go 한도 소진 상태 표시** — OpenCode가 저장한 `FreeUsageLimitError` 또는 `GoUsageLimitError`와 `retry-after`를 읽어, 한도가 실제로 유효한 동안 소진 상태와 초기화 시각을 표시합니다. 재시도 시각이 지난 오류는 현재 한도 소진으로 표시하지 않습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Removed the estimated percentage that made OpenCode usage look like a real quota** — The old bar only compared today's output tokens with the busiest day in the previous seven days, but its quota-style presentation could be mistaken for remaining free allowance. OpenCode does not expose free or Zen quota totals in its local database, so the app no longer invents a percentage.
- **Added actual OpenCode usage totals by period** — The panel now aggregates tokens, request count, and recorded cost from the local database for the last five hours, seven days, and current month. It remains available when there is no usage today but the selected periods contain records.
- **Added OpenCode free and Go limit status** — Stored `FreeUsageLimitError` / `GoUsageLimitError` data and `retry-after` are used to show an active limit and its reset time. Expired retry windows are not presented as a current limit.
<!-- /en -->

## [1.38.0] - 2026-08-07

<!-- ko -->
### 수정
- **오늘 요청이 없는 PC 에서 Codex 시간선이 막대 오른쪽 끝에 박히던 문제** — 시간선(지금이 창의 어디쯤인지 알려주는 세로 마커)의 위치는 리셋 시각에서 역산하는데, 리셋이 이미 지난 값을 "100% 경과"로 잘라서 쓰고 있었습니다. Codex 사용량을 로컬 로그에서 읽을 때 며칠 전 세션의 이미 끝난 창을 그대로 집어 오기 때문에, 오늘 Codex 를 쓰지 않은 PC 는 항상 이 상태였습니다. 같은 화면에서 리셋 표시는 비어 있는데 시간선만 100% 였습니다. 이제 지금이 창 밖이면 위치를 지어내지 않고 마커를 숨기며, 이미 끝난 창의 사용률도 함께 버립니다.
- **끝난 창의 사용률이 계속 표시되던 문제** — 위와 같은 원인으로, 며칠 전에 찍힌 "69% 사용" 같은 숫자가 오늘 것처럼 남아 있었습니다.
- **`resets_at` 이 0 이거나 로그가 며칠 전 것일 때 리셋 시각이 과거로 계산되던 문제** — 0 을 그대로 받으면 1970년이 되고, 리셋 추정치의 기준 시각도 날짜를 보지 않아 옛날 로그의 첫 줄이 잡혔습니다. 둘 다 시간선을 오른쪽 끝으로 밀던 경로입니다.
- **앱 종료 중 언어 변경이 예외를 내던 문제** — 언어 변경 이벤트는 정적 이벤트라 구독을 해제하지 않으면 화면이 사라진 뒤에도 붙어 있었습니다.

### 추가
- **에이전트 전체 다중 PC 동기화** — 지금까지는 Claude 의 할당량만 다른 PC 값으로 채워졌고, Codex·Gemini CLI·OpenCode 는 스냅샷을 저장만 하고 아무도 읽지 않았으며 Antigravity 는 동기화 자체가 없었습니다. 이제 계정 단위로 내려오는 할당량(Codex·Antigravity)은 이 PC 에 데이터가 없을 때 다른 PC 가 관측한 값으로 채웁니다. 어느 PC 에서 보든 같은 사용률과 같은 시간선 위치가 나옵니다. 창 길이(주간/5시간)도 함께 동기화하므로 주간 창 계정에서도 마커가 제자리에 섭니다.
- **Antigravity 다중 PC 동기화** — 모델별 잔여 할당량과 등급이 기기 간에 공유됩니다. 이 PC 에서 Antigravity 에 로그인하지 않았어도 다른 PC 가 올린 값으로 같은 패널을 볼 수 있습니다.

### 개선
- **Gemini CLI·OpenCode 막대가 합산 기준으로 바뀜** — 이 둘은 서버 할당량이 없어 "최근 가장 많이 쓴 날" 대비로 막대를 그립니다. 여러 PC 를 합산하면 숫자는 합계인데 막대만 이 PC 몫이라 어긋나 있었습니다. 이제 막대도 합산 토큰으로 계산합니다. 기기마다 기준이 다른 값이라 percent 자체는 기기 간에 주고받지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The Codex timeline marker sat pinned to the far right on PCs with no requests today** — The marker's position is derived backwards from the reset time, and a reset that had already passed was clamped to "100% elapsed". Reading Codex usage from local logs picks up the most recent `rate_limits` regardless of date, so a PC that hasn't used Codex today always landed in that state — showing a blank reset label next to a 100%-elapsed marker. When the current moment falls outside the window, the marker is now hidden rather than placed somewhere invented, and the finished window's usage is discarded with it.
- **Usage from an already-closed window kept showing** — Same cause: a "69% used" figure recorded days ago stayed on screen as if it were today's.
- **Reset times computed into the past from `resets_at: 0` or from older logs** — A literal 0 became 1970, and the estimated-reset anchor ignored the date, so the first line of an old log was used. Both pushed the marker to the far right.
- **Language changes threw during shutdown** — The language-changed event is static, and the subscription was never released, so it stayed attached after the window was gone.

### Added
- **Multi-PC sync for every agent** — Only Claude's quota was ever read back from other PCs; Codex, Gemini CLI, and OpenCode wrote snapshots nobody read, and Antigravity had no sync at all. Account-level quotas (Codex, Antigravity) now fill in from whichever PC observed them when the local machine has nothing, so the usage figure and timeline position match on every PC. Window length (weekly / 5-hour) travels with the quota, so the marker lands correctly on weekly-window accounts too.
- **Antigravity multi-PC sync** — Per-model remaining quota and tier are shared between machines. A PC that isn't signed in to Antigravity can show the same panel from another PC's reading.

### Improved
- **Gemini CLI and OpenCode bars now reflect merged totals** — Neither has a server quota, so their bars are drawn against your busiest recent day. With several PCs merged, the numbers were a sum while the bar showed only this machine's share. The bar is now computed from the merged tokens. The percentage itself is never exchanged between machines, since each one measures against its own baseline.
<!-- /en -->

## [1.37.1] - 2026-08-06

<!-- ko -->
### 수정
- **예보 제공처가 "자동"이면 모델 선택이 무시되던 문제** — 설정에서 제공처를 자동으로 둔 채 예보 모델만 바꾸면, 화면에는 선택된 것으로 보이고 설정도 저장되지만 실제 조회에는 반영되지 않았습니다. 제공처 기본값이 자동이라 모델만 바꾸는 것이 가장 자연스러운 조작인데, 그 경로가 통째로 동작하지 않았습니다. 한국에서는 기본 모델이 실제보다 2~3도 낮게 잡히기 때문에(8월 6일 서울 기준 자동 35.3°C 대 ECMWF 37.8°C) 폭염 알림이 갈지 말지가 이 설정에 달려 있습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Model selection was ignored when the forecast source was "Automatic"** — Leaving the source on Automatic and changing only the model appeared to work and was saved to settings, but never reached the actual request. Since Automatic is the default source, changing just the model is the natural thing to do — and that path did nothing at all. In Korea the default model reads 2–3°C low (35.3°C vs ECMWF's 37.8°C for Seoul on 6 August), which decides whether a heat alert is sent.
<!-- /en -->

## [1.37.0] - 2026-08-06

<!-- ko -->
### 수정
- **폭염·한파·비 알림이 매시간 반복 발송되던 문제** — 같은 알림을 두 번 보내지 않으려고 쓰는 열쇠값에 시각이 "시간 단위"로 들어가 있어서, 한 시간이 지나면 같은 내용이 새 알림으로 취급됐습니다. 실제로 폭염이 이어지는 날에는 하루에 열 번 넘게 같은 알림이 나갔습니다. 이 세 알림은 그날 하루 예보 하나만 보고 판정하므로, 이제 하루에 한 번만 보냅니다. 현재 풍속으로 판정하는 강풍 알림은 6시간 간격을 유지합니다.
- **발송 기록이 무한히 쌓이던 문제** — 오래된 기록을 지우는 코드가 실제로는 공식 특보 기록만 통째로 지우고 나머지는 전혀 지우지 않았습니다. 그래서 기록 파일은 계속 커지고, 정작 공식 특보는 중복 방지가 풀려 같은 특보가 반복 발송될 수 있었습니다. 이제 발송 시각을 함께 남겨 7일이 지난 기록만 정리합니다. 기존 기록은 자동으로 새 형식으로 옮겨집니다.
- **앱 종료 중 예외로 종료 절차가 중단되던 문제** — 중복 실행 방지용 잠금을 해제하는 코드가, 종료가 다른 스레드에서 시작된 경우 예외를 던져 이후 정리 과정이 통째로 건너뛰어졌습니다.

### 추가
- **예보 제공처와 모델 선택** — 설정 → 날씨 탭에서 예보를 어디서 받을지 고를 수 있습니다. 기존 Open-Meteo 에 더해 MET Norway 를 쓸 수 있고, Open-Meteo 안에서는 ECMWF·NOAA GFS·DWD ICON·UK Met Office·JMA·MET Norway 모델을 직접 지정할 수 있습니다. 고른 소스가 응답하지 않으면 다른 소스로 자동 전환합니다.
- **일본 기상청(JMA) 공식 특보** — 일본 위치에서 기상청이 발표한 경보를 받습니다. 주의보는 한 지역에 백 건 넘게 걸리는 일이 흔해 알리지 않고, 경보와 특별경보만 발송합니다.

### 개선
- **한국에서 기온이 실제보다 낮게 잡히던 문제 해결 수단** — 기상청(KMA) 이 2026년 3월 말 예보 모델을 바꾸면서 Open-Meteo 로 오던 한국 데이터가 끊겼고, 그 결과 자동 선택이 일본 JMA 모델로 넘어가 있었습니다. 8월 6일 서울 기준으로 자동 선택은 34.8°C 인데 ECMWF 는 37.8°C, NOAA GFS 는 38.4°C 였습니다. 폭염·한파 알림은 기준 온도를 넘는지로 판정하므로 이 차이가 알림 발송 여부를 바꿉니다. 이제 모델을 직접 고를 수 있습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Heat, cold, and rain alerts fired every hour** — The key used to avoid sending the same alert twice included the hour, so once an hour passed the identical alert counted as new. On a stretch of hot days that meant more than ten identical notifications a day. These three alerts are decided from a single daily forecast, so they now go out once per day. Wind alerts, which read the current observed speed, keep their 6-hour interval.
- **The sent-alert log grew without bound** — The cleanup code only ever deleted official-warning entries and never touched the rest. The file kept growing, while official warnings lost their duplicate protection and could be re-sent repeatedly. Entries now carry a timestamp and are pruned after 7 days; existing records migrate automatically.
- **An exception during shutdown aborted the rest of the cleanup** — Releasing the single-instance lock threw when shutdown began on a different thread, skipping everything after it.

### Added
- **Forecast source and model selection** — Settings → Weather now lets you choose where forecasts come from. MET Norway joins Open-Meteo as a source, and within Open-Meteo you can pick the ECMWF, NOAA GFS, DWD ICON, UK Met Office, JMA, or MET Norway model directly. If the chosen source returns nothing, another one takes over automatically.
- **Official JMA warnings for Japan** — Locations in Japan now receive warnings issued by the Japan Meteorological Agency. Advisories are omitted (a single region routinely carries over a hundred), leaving warnings and emergency warnings.

### Improved
- **A way out of under-reported temperatures in Korea** — When the KMA switched forecast models in late March 2026, its data stopped reaching Open-Meteo, and automatic selection quietly fell back to Japan's JMA model. For Seoul on 6 August, automatic selection read 34.8°C while ECMWF read 37.8°C and NOAA GFS 38.4°C. Heat and cold alerts trigger on crossing a fixed threshold, so that gap decides whether an alert is sent at all. You can now pick the model yourself.
<!-- /en -->

## [1.36.2] - 2026-08-06

<!-- ko -->
### 수정
- **Codex 사용량 막대에 시간선이 보이지 않던 문제** — 시간선(지금이 창의 어디쯤인지 알려주는 세로 마커)의 위치를 언제나 5시간/7일 창 기준으로 계산하고 있었습니다. Codex 는 계정에 따라 주간 창을 쓰기 때문에, 이 경우 진행률이 음수로 나와 0 으로 잘리면서 마커가 막대 왼쪽 끝에 숨어 한 번도 보이지 않았습니다. 이제 응답이 알려주는 실제 창 길이로 계산합니다.

### 개선
- **Codex 막대에도 페이스 툴팁 추가** — 막대에 마우스를 올리면 Claude 와 같이 "시간 67% 경과 · 사용 61% · 6%p 여유" 형태로 지금 페이스를 알려줍니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The timeline marker never appeared on Codex usage bars** — The marker's position (showing where you are within the current window) was always computed against a 5-hour / 7-day window. Codex uses a weekly window on some accounts, where that math goes negative and clamps to zero — pinning the marker to the far-left edge, out of sight. It now uses the window length the API actually reports.

### Improved
- **Pace tooltip on Codex bars** — Hovering a Codex bar now shows the same pace readout as Claude: "Time 67% · Used 61% · 6pp behind".
<!-- /en -->

## [1.36.1] - 2026-08-04

<!-- ko -->
### 수정
- **오늘의 토큰이 실제 사용량보다 훨씬 적게 집계되던 문제** — 세션 파일이 계속 기록되는 동안에는 "직전 조회 이후 새로 쓰인 부분"만 더해 오늘 총량으로 표시하고, 그 값을 그대로 히스토리에 덮어썼습니다. 작업 중일수록 어긋나서 실측에서는 캐시 읽기가 실제의 1/3 수준까지 떨어졌고, 7일 추이 차트와 비용 추정치도 함께 낮게 나왔습니다. 이제 오늘 기록이 있을 수 있는 파일만 골라 매번 전체를 다시 읽어, 몇 번을 새로고침해도 같은 총량이 나옵니다. 시간대별 차트가 경로에 따라 캐시 토큰을 빼먹던 문제도 함께 고쳤습니다.
- **로그인이 풀렸는데 "API 응답 대기 중"으로만 표시되던 문제** — Claude Code 가 로그아웃하면서 액세스 토큰을 빈 값으로 남기는 경우가 있는데, 앱이 이를 토큰이 있는 것으로 보고 인증 없이 요청을 보냈습니다. 그 응답(429)을 일시적 제한으로 오해해 "잠시 후 자동 재시도" 안내만 반복하며 사용량이 0% 로 고정됐습니다. 이제 빈 토큰을 로그인 필요 상태로 인식하고 로그인 안내를 표시합니다.
- **할당량을 못 받아온 상태를 "0% 사용 · 잔량 100%"로 표시하던 문제** — 한 번도 조회에 성공하지 못한 상태에서 여유가 가득한 것처럼 보였습니다. 이제 조회 전에는 "—"와 안내 문구로 구분해 표시합니다.

### 개선
- 트랜스크립트 스캔을 백그라운드 스레드로 옮겨, 새로고침 중 창이 잠깐 멈추던 현상을 없앴습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Today's token count was far lower than actual usage** — While a session file was still being written, the app summed only the bytes added since the previous scan, showed that as the day's total, and overwrote history with it. The more you worked, the further it drifted — measured on real data, cache-read tokens fell to about a third of actual, dragging the 7-day chart and cost estimate down with them. It now re-reads every file that could hold today's entries in full, so repeated refreshes produce the same total. The hourly chart, which dropped cache tokens on one of the two code paths, is consistent again.
- **A signed-out state showed only "waiting for API response"** — Claude Code can leave the access token as an empty value when signing out. The app treated that as a real token, sent an unauthenticated request, and read the resulting 429 as a temporary limit — so it kept showing "retrying automatically" with usage stuck at 0%. An empty token is now recognized as signed-out and shows sign-in guidance.
- **An unfetched quota was shown as "0% used · 100% remaining"** — Before any successful fetch, the app looked like it had full headroom. It now shows "—" with an explanatory line until a quota is actually retrieved.

### Improved
- Transcript scanning moved off the UI thread, removing a brief freeze during refresh.
<!-- /en -->

## [1.36.0] - 2026-07-23

<!-- ko -->
### 추가
- **자동 업데이트 켜기/끄기와 대기 시간 설정** — 설정 → 일반 탭에 "새 버전을 자동으로 설치" 토글과 대기 시간 슬라이더(10~300초, 기본 60초)를 추가했습니다. 끄면 업데이트 창은 그대로 뜨되 카운트다운 없이 직접 실행해야 합니다. 자동 설치를 끄면 대기 시간 슬라이더도 함께 비활성화됩니다.

### 개선
- **설정 일반 탭 스크롤** — 항목이 늘어 창 높이 상한을 넘기면서 마지막 항목이 잘리던 문제를 막기 위해, 일반 탭에 스크롤을 추가했습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Auto-update toggle and wait-time setting** — Settings → General now has an "Install new versions automatically" toggle and a wait-time slider (10–300s, default 60s). With it off, the update window still appears but installs only when you press the button yourself. Turning it off also disables the wait-time slider.

### Improved
- **Scrolling in the General settings tab** — As settings piled up, the tab exceeded the window height cap and silently clipped the last item. The tab now scrolls.
<!-- /en -->

## [1.35.2] - 2026-07-23

<!-- ko -->
### 보안
- **무결성 검증이 불가능한 릴리스는 자동 설치하지 않습니다** — 릴리스에 SHA256 체크섬 파일이 첨부되지 않은 경우, 지금까지는 검증을 조용히 건너뛰고 그대로 설치했습니다. 이제 이런 릴리스에서는 카운트다운 자동 설치를 하지 않고 업데이트 창에 안내를 표시하며, 사용자가 직접 "지금 업데이트"를 누른 경우에만 진행합니다. 다운로드도 시작하기 전에 판단하므로 불필요한 내려받기가 없습니다.
<!-- /ko -->

<!-- en -->
### Security
- **Releases that can't be verified are never installed unattended** — When a release ships without a SHA256 checksum file, the app used to skip verification silently and install anyway. Such releases now skip the countdown auto-install and show a notice in the update window; the install proceeds only if you press "Update Now" yourself. The check happens before the download starts, so nothing is fetched needlessly.
<!-- /en -->

## [1.35.1] - 2026-07-23

<!-- ko -->
### 수정
- **업데이트 교체에 실패하면 앱이 사라지던 문제** — 교체 스크립트가 기존 실행 파일을 먼저 삭제한 뒤 새 파일을 옮기는 구조여서, 삭제만 성공하고 이동이 실패하면(파일 잠금·권한 문제 등) 앱이 통째로 없어졌습니다. 이제 기존 파일을 백업으로 물러 두고 교체하며, 실패하면 원래 버전을 제자리로 되돌려 다시 실행합니다.
- **업데이트 실행기를 시작하지 못해도 앱이 종료되던 문제** — 교체 스크립트를 띄우지도 못한 상태에서 앱을 종료해 아무것도 남지 않던 동작을 고쳐, 오류를 알리고 앱을 그대로 유지합니다.

### 개선
- 교체 스크립트가 종료할 프로세스 이름을 대상 실행 파일에서 유도하도록 정리해, 다른 이름으로 설치된 경우에도 올바르게 동작합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **The app could disappear when the update swap failed** — The swap script deleted the existing executable before moving the new one into place, so a successful delete followed by a failed move (file lock, permissions) left no app at all. It now moves the original aside as a backup and, on any failure, restores it and relaunches the previous version.
- **The app no longer exits when the installer fails to start** — It used to shut down even when the swap script never launched, leaving nothing running. It now surfaces the error and keeps running.

### Improved
- The swap script derives the process name to stop from the target executable instead of hardcoding it.
<!-- /en -->

## [1.35.0] - 2026-07-23

<!-- ko -->
### 추가
- **업데이트 모달 자동 적용 카운트다운** — 업데이트 창이 뜨면 60초 카운트다운이 시작되고, 그 안에 아무것도 누르지 않으면 자동으로 설치가 진행됩니다. 카운트다운 중 "이번 버전 건너뛰기"나 "지금 업데이트"를 누르면 즉시 처리되고, 창을 닫으면 자동 적용이 취소됩니다.

### 개선
- **앱 시작 시 업데이트 확인 신뢰성 개선** — 사용량 조회가 끝나기를 기다리지 않고 시작 직후 독립적으로 확인하며, 부팅 직후 네트워크가 아직 준비되지 않아 실패하면 15초·1분·3분 간격으로 재시도합니다. 이전에는 첫 시도가 실패하면 다음 확인이 24시간 뒤였습니다.
- **확인 결과가 화면에 보이도록 수정** — 새 버전을 찾아도 아무 표시가 없던 문제를 고쳐, 시작 시 새 버전을 찾으면 업데이트 창을 바로 띄우고 백그라운드 확인 결과는 푸터에 표시합니다. 좌하단 버전에 마우스를 올리면 마지막 확인 시각과 결과를 볼 수 있습니다.
- **자동 업데이트 반복 방지** — 자동 적용이 끝내 반영되지 않은 버전은 다음 실행에서 자동 재시도 대신 직접 실행하도록 안내해, 다운로드와 재시작이 반복되는 상황을 막습니다.
- **업데이트 창을 잠시 치워둘 수 있도록 개선** — 업데이트 창의 항상 위 고정을 해제하고 최소화 버튼(—)을 추가해, 다른 작업을 하는 동안 창이 계속 위에 떠 있지 않습니다. 최소화해도 카운트다운은 계속 흐르므로, 자동 적용을 멈추려면 창을 닫거나 "이번 버전 건너뛰기"를 누르면 됩니다.
<!-- /ko -->

<!-- en -->
### Added
- **Auto-apply countdown in the update dialog** — When the update window opens, a 60-second countdown starts and the update installs automatically if you do nothing. Pressing "Skip This Version" or "Update Now" during the countdown takes effect immediately, and closing the window cancels the auto-apply.

### Improved
- **More reliable update check at startup** — The check now runs independently instead of waiting for the usage refresh to finish, and retries after 15s, 1m, and 3m when it fails because the network isn't up yet right after boot. Previously a single failed attempt meant no further check for 24 hours.
- **Check results are actually visible** — Finding a new version used to leave no trace on screen. The startup check now opens the update window directly, background checks show the result in the footer, and hovering the version in the bottom-left shows the last check time and outcome.
- **Guard against repeated auto-updates** — If an automatic update never takes effect, the next launch asks you to run it manually instead of retrying automatically, preventing a download-and-restart loop.
- **The update window can be set aside** — It no longer stays pinned above every other window, and a minimize button (—) was added. The countdown keeps running while minimized, so close the window or press "Skip This Version" to stop the auto-apply.
<!-- /en -->

## [1.34.12] - 2026-07-15

<!-- ko -->
### 개선
- **릴리스 빌드 워크플로우를 Node 24 런타임으로 갱신** — GitHub Actions의 Node 20 지원 종료 경고를 제거하기 위해 릴리스 자동화에 쓰는 액션(checkout·setup-dotnet·upload/download-artifact·gh-release)을 Node 24 버전으로 올렸습니다. 앱 동작에는 변화가 없습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Updated the release workflow to Node 24 runtimes** — Bumped the GitHub Actions used by release automation (checkout, setup-dotnet, upload/download-artifact, gh-release) to their Node 24 versions to clear the Node 20 deprecation warnings. No change to app behavior.
<!-- /en -->

## [1.34.11] - 2026-07-15

<!-- ko -->
### 수정
- **Codex 사용량 창 라벨이 실제 기간과 어긋나던 문제 수정** — ChatGPT가 rate_limits 구조를 바꿔 주간(7일) 창을 `primary`로 내려보내면서, 트레이가 이를 "단기 윈도우"로 잘못 표시하던 문제를 고쳤습니다. 이제 `window_minutes`를 읽어 창 길이에 맞는 라벨("주간 윈도우"·"5시간 윈도우" 등)을 표시하고, 여러 창이 오면 짧은 창부터 순서대로 배치합니다. 창이 하나뿐이면 두 번째 게이지는 숨깁니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed Codex usage window labels not matching the actual period** — After ChatGPT changed its rate_limits to send the weekly (7-day) window as `primary`, the tray mislabeled it as "Short window". The tray now reads `window_minutes` and shows a length-accurate label ("Weekly window", "5-hour window", etc.), ordering multiple windows shortest-first and hiding the second gauge when only one window is present.
<!-- /en -->

## [1.34.10] - 2026-07-15

<!-- ko -->
### 수정
- **Codex 토큰 집계가 "—"로 멈추던 문제 수정** — ChatGPT 사용량 응답에서 장기 윈도우(`rate_limits.secondary`)가 `null`로 바뀌면서 로컬 세션 로그 파싱이 예외로 중단돼, 입력·출력·캐시 토큰이 모두 "—"로 표시되던 버그를 고쳤습니다. null 윈도우를 안전하게 처리하도록 파서를 보강해 토큰 집계가 정상 복구됩니다.

### 개선
- **Codex 사용량 조회 상태 표시 추가** — 토큰 데이터를 아직 불러오는 중이면 "불러오는 중", 오늘 사용 기록이 없으면 "오늘 사용 없음"으로 구분해 안내하고, 데이터가 없을 때 "—" 타일 4개 대신 안내 문구를 표시합니다. 토큰 4타일 노출 기준도 퍼센트가 아닌 실제 토큰 유무로 통일했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed Codex token totals getting stuck at "—"** — When ChatGPT's usage response began returning the long window (`rate_limits.secondary`) as `null`, the local session-log parser threw and skipped every token line, showing input/output/cache tokens as "—". The parser now handles the null window safely and token totals are restored.

### Improved
- **Added Codex usage loading / empty states** — The token area now shows "Loading…" while data is still being read and "No usage today" when there is none, instead of a row of four "—" tiles. Tile visibility is now driven by actual token data rather than the usage percentage.
<!-- /en -->

## [1.34.9] - 2026-07-13

<!-- ko -->
### 개선
- **고정 사용량 미니 스트립을 더 평평하게 다듬고 가장자리 스냅을 추가** — 고정 사용량 모드에서 바깥 카드 테두리와 그림자를 제거하고, 에이전트 이름·게이지·퍼센트만 남긴 얇은 스트립으로 정리했습니다. 드래그하면 화면 가장자리에 자석처럼 붙고, 투명도 설정은 그대로 유지됩니다. #85
<!-- /ko -->

<!-- en -->
### Improved
- **Flattened the pinned usage strip and added edge snapping** — The pinned usage mode now drops the outer card frame and shadow, leaving only the agent name, gauge, and percentage in a thin strip. Dragging now snaps the strip to the nearest screen edge, and the opacity setting still applies. #85
<!-- /en -->

## [1.34.8] - 2026-07-13

<!-- ko -->
### 수정
- **설정창 투명도 슬라이더 초기화 예외 수정** — 미니 패널 투명도 슬라이더가 XAML 초기화 중 값을 밀어 넣으면서 `SettingsWindow` 생성 시 `NullReferenceException` 이 나던 회귀를 수정했습니다. 슬라이더는 이제 초기화가 끝난 뒤에만 저장 로직을 타며, 설정 창이 예외 없이 열립니다. #83

### 개선
- **고정 사용량 미니 스트립을 더 납작하게 정리** — 고정된 팝업 모드를 위아래로 길게 쌓지 않고, 시계 위에 얹히는 낮은 스트립 형태로 다시 다듬었습니다. 이제 헤더와 푸터는 접히고, 에이전트 이름과 게이지만 보이며 설정은 트레이 메뉴에서 열 수 있습니다. 투명도 설정은 그대로 유지됩니다. #84
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed the settings-window opacity slider initialization crash** — The mini panel opacity slider was triggering a `NullReferenceException` while the XAML was still initializing. The slider now waits until initialization finishes before saving, so the settings window opens normally again. #83

### Improved
- **Refined the pinned usage view into a flatter mini strip** — The pinned popup mode no longer stacks into a tall panel. It now appears as a low strip above the taskbar clock with only agent names and gauges visible. The header and footer collapse, Settings moved to the tray menu, and opacity control remains available. #84
<!-- /en -->

## [1.34.7] - 2026-07-13

<!-- ko -->
### 개선
- **사용량 전용 미니 패널과 투명도 설정 추가** — 팝업에서 날씨, 히스토리 차트, 푸터를 덜어낸 반투명 미니 패널 모드를 추가하고, 미니 패널 투명도는 설정에서 50%~100% 범위로 조절할 수 있게 했습니다. #82
<!-- /ko -->

<!-- en -->
### Improved
- **Added a usage-only mini panel and opacity control** — The popup now has a translucent mini panel mode that strips out weather, history charts, and the footer, and the mini panel opacity can be adjusted from 50% to 100% in settings. #82
<!-- /en -->

## [1.34.6] - 2026-07-13

<!-- ko -->
### 개선
- **작업표시줄 위 팝업 고정 옵션 추가** — 포커스를 잃어도 닫히지 않는 반투명 팝업 모드를 설정에서 켜고 끌 수 있게 했습니다. 기본 트레이 클릭/자동 숨김 동작은 그대로 유지됩니다. #81
<!-- /ko -->

<!-- en -->
### Improved
- **Added an optional sticky popup mode above the taskbar** — You can now turn on a slightly translucent popup mode that stays open even after focus is lost. The default tray-click-and-hide behavior remains unchanged. #81
<!-- /en -->

## [1.34.5] - 2026-07-13

<!-- ko -->
### 개선
- **Codex 사용량 게이지에 그라데이션 적용** — Codex의 단기/장기 사용량 막대를 Claude와 같은 톤의 그라데이션으로 바꿔, 다중 에이전트 팝업에서 색감이 덜 평면적으로 보이도록 정리했습니다. 기능 동작은 그대로고 시각 스타일만 개선했습니다. #80
<!-- /ko -->

<!-- en -->
### Improved
- **Added gradient styling to the Codex usage gauges** — The Codex short/long usage bars now use a Claude-like gradient so the multi-agent popup feels more visually consistent and less flat. Behavior is unchanged; this is a visual-only refinement. #80
<!-- /en -->

## [1.34.4] - 2026-07-11

<!-- ko -->
### 개선
- **Claude 외 Codex 사용량 게이지에 시간선 오버레이 추가** — Claude에만 있던 시간선 마커를 Codex의 단기/장기 사용량 막대에도 적용해, 현재 시점을 진행 막대 위에서 바로 확인할 수 있게 했습니다. Codex도 Claude와 같은 5시간/7일 리셋 구조를 쓰므로 동일한 시간선 표현을 공유합니다. #79
<!-- /ko -->

<!-- en -->
### Improved
- **Added a time-marker overlay to the Codex usage gauges** — The time marker that previously existed only on Claude is now shown on Codex's short/long usage bars too, so the current moment is visible directly on the progress bars. Codex uses the same 5-hour/7-day reset structure as Claude, so it now shares the same time-line treatment. #79
<!-- /en -->

## [1.34.3] - 2026-07-09

<!-- ko -->
### 추가
- **멀티 PC 사용량 스냅샷 동기화 추가** — 설정의 `다중 PC 동기화`에서 공유 폴더를 지정하면 각 PC가 민감정보 없는 일일 표시용 스냅샷만 저장하고, 오늘 사용량은 장치별 최신 스냅샷을 합산해 표시합니다. Claude API가 한 PC에서 실패하거나 쿨다운 중이어도 다른 PC의 신선한 quota 스냅샷을 읽어 5시간/7일 사용량 표시를 유지합니다. 원본 로그, OAuth 토큰, 자격증명은 동기화하지 않으며 계정 식별자는 해시로만 저장합니다. #78
<!-- /ko -->

<!-- en -->
### Added
- **Added multi-PC usage snapshot sync** — A new `Multi-PC Sync` settings section lets you choose a shared folder. Each PC writes only non-sensitive daily display snapshots, and today's local usage is shown by merging the latest snapshot per device. If the Claude API fails or is in cooldown on one PC, the tray can still show a fresh quota snapshot from another PC for the 5-hour/7-day windows. Raw logs, OAuth tokens, and credentials are never synced, and account identity is stored only as a hash. #78
<!-- /en -->

## [1.34.2] - 2026-07-09

<!-- ko -->
### 수정
- **7일·추가 크레딧 사용량 막대 두께 정상화** — 7일 윈도우 막대와 추가 크레딧(Extra Usage) 막대가 5시간 막대보다 얇게 잘려 보이던 문제를 수정했습니다. 막대를 담는 행이 고정 높이(6px)로 묶여 있어, 8px로 그려지는 시간 마커 오버레이(7일)와 4px 막대+여백(추가 크레딧)이 아래쪽에서 잘린 것이 원인입니다. 두 행을 5시간 막대와 동일하게 `Auto` 높이로 바꿔 같은 두께로 표시되도록 했습니다. v1.34.0에서 시간 마커 오버레이를 추가할 때 5시간 행만 갱신되고 7일 행에 예전 고정 높이가 남아 있던 회귀입니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Normalized the 7-day and extra-credit usage bar thickness** — Fixed the 7-day window bar and the extra-credit (Extra Usage) bar rendering thinner (clipped) than the 5-hour bar. The row hosting each bar was pinned to a fixed 6px height, clipping the 8px time-marker overlay (7-day) and the 4px bar-plus-margin (extra credit) at the bottom. Both rows now use `Auto` height like the 5-hour bar, so they render at the same thickness. This was a regression from v1.34.0, where adding the time-marker overlay updated only the 5-hour row and left the old fixed height on the 7-day row.
<!-- /en -->

## [1.34.1] - 2026-07-08

<!-- ko -->
### 수정
- **시간 진행률 마커 — 윈도우 초반 과장 완화** — 리셋 직후처럼 경과 시간이 아주 짧을 때(5시간 윈도우 5분 미만, 7일 윈도우 2시간 미만) 사용량이 시간을 크게 앞지른 것처럼 막대가 대부분 주황으로 보이던 문제를 완화했습니다. 이 구간에서는 소진 예측과 동일한 하한을 적용해 페이스 판정(초과색·빠름/여유 문구)을 유보하고, 툴팁에 "페이스 측정 중"으로 표시합니다. 함께 Claude 뷰모델의 미사용 새로고침 로직(중복 죽은 코드)을 제거해 내부를 정리했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Time-progress marker — less exaggeration early in the window** — When very little time has elapsed (under 5 min in the 5-hour window, under 2 h in the 7-day window), the bar no longer looks mostly amber as if usage had raced far ahead of elapsed time. In that range it applies the same lower bound as the depletion estimate, holding off the pace verdict (amber overflow / ahead-behind wording) and showing "measuring pace" in the tooltip. Also removed the unused refresh logic in the Claude view model (dead duplicate) as cleanup.
<!-- /en -->

## [1.34.0] - 2026-07-08

<!-- ko -->
### 추가
- **5시간·7일 사용량 막대에 시간 진행률 마커 오버레이 추가** — 사용량 막대 위에 현재 시각이 윈도우의 어디쯤인지를 흰 세로선(마커)으로 표시하고, 사용 속도가 시간 경과를 앞지른 구간만 주황으로 칠해 "지금 페이스가 빠른지 여유로운지"를 육안으로 바로 알 수 있게 했습니다. 시간 진행률은 리셋 시각에서 역산(경과 = 1 − 남은시간 / 윈도우 길이)하며 기존 1초 카운트다운 타이머에 얹어 부드럽게 갱신됩니다. 마커에 마우스를 올리면 `시간 31% 경과 · 사용 41% · 10%p 빠름`처럼 시간 경과 대비 사용량 페이스 요약(4개 언어)이 표시됩니다.
<!-- /ko -->

<!-- en -->
### Added
- **Time-progress marker overlay on the 5-hour and 7-day usage bars** — A white vertical marker now shows where the current moment sits within each window, and only the portion where usage has outpaced elapsed time is filled amber — so you can tell at a glance whether you're burning fast or have room to spare. Time progress is derived from the reset time (elapsed = 1 − remaining / window length) and updates smoothly on the existing 1-second countdown timer. Hovering the marker shows a pace summary in all four languages, e.g. `Time 31% · Used 41% · 10pp ahead`.
<!-- /en -->

## [1.33.8] - 2026-07-03

<!-- ko -->
### 수정
- **업데이트 모달이 열리지 않던 문제 수정 + 상단 배너 제거** — 상단 초록색 "새 버전 업데이트" 배너를 제거하고, 업데이트는 좌하단 버전 클릭 → 모달로만 안내하도록 단순화했습니다. 모달이 뜨지 않던 근본 원인도 수정했습니다: `UpdateDialog` 를 (항상 숨는) `Topmost` 팝업의 `Owner` 로 지정하던 탓에, 팝업이 포커스를 잃고 숨는 순간 소유된 모달까지 함께 숨겨져 `ShowDialog()` 가 무한 대기하고 이후 클릭이 전부 무반응이 되던 문제였습니다. 이제 모달은 Owner 없이 `Topmost` + 화면 중앙으로 독립 표시되며, 백그라운드 업데이트 확인은 UI 를 가로채지 않고 캐시만 갱신합니다. 모달 표시 실패 시 원인을 조용히 삼키지 않고 버전 옆에 노출합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed the update modal not opening + removed the top banner** — Removed the green "new version" banner at the top; updates now surface only via the bottom-left version click → modal. Also fixed the underlying reason the modal never appeared: the `UpdateDialog` was set as the `Owner` of the always-`Topmost` popup, so the instant the popup lost focus and hid itself, the owned modal was hidden with it — leaving `ShowDialog()` blocked forever and every later click unresponsive. The modal is now shown ownerless as a `Topmost`, screen-centered window, and background update checks only refresh the cache instead of hijacking the UI. Modal display failures are surfaced next to the version instead of being silently swallowed.
<!-- /en -->

## [1.33.7] - 2026-07-03

<!-- ko -->
### 수정
- **"No access token found" 오류 안내 개선** — 액세스 토큰을 찾지 못했을 때 막연한 원문 대신, 터미널에서 Claude Code에 로그인(`claude` → `/login`)한 뒤 앱을 재시작하라는 구체적 안내를 4개 언어로 표시하도록 했습니다. 내부 sentinel 문자열을 상수화(`UsageApiService.NoTokenError`)해 매직 스트링을 제거하고, 사용자가 원문을 보지 않도록 회귀 방지 테스트를 추가했습니다. 새 PC/데스크톱 앱만 사용해 CLI 로그인 이력이 없어 `claudeAiOauth` 블록이 없던 환경에서 원인을 즉시 파악할 수 있습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Clearer "No access token found" guidance** — When no access token is available, the tray now shows an actionable, localized message (in all four languages) telling you to log in to Claude Code in a terminal (`claude` → `/login`) and restart the app, instead of the raw internal string. The internal sentinel is now a constant (`UsageApiService.NoTokenError`) to remove the magic string, with a regression test ensuring the raw text is never surfaced. This makes the cause obvious on new-PC / desktop-app-only setups that never ran the CLI login and therefore lacked the `claudeAiOauth` block.
<!-- /en -->

## [1.33.6] - 2026-06-19

<!-- ko -->
### 수정
- **업데이트 배너 문구 정리** — 상단 업데이트 배너에서 다시 표시되던 "클릭하여 설치" 안내를 제거했습니다. 배너 클릭 및 왼쪽 하단 버전 클릭 동작은 유지하며, 4개 언어 문구가 간결한 업데이트 알림만 표시하도록 회귀 방지 테스트를 추가했습니다. #77
<!-- /ko -->

<!-- en -->
### Fixed
- **Cleaned up the update banner copy** — Removed the reintroduced "click to install" prompt from the top update banner. The banner and bottom-left version click behavior are unchanged, and a regression test now keeps all four localized update messages concise. #77
<!-- /en -->

## [1.33.5] - 2026-06-19

<!-- ko -->
### 수정
- **버전 클릭 업데이트 모달 동작 복구** — 왼쪽 하단 버전 텍스트 또는 업데이트 배너 클릭 시 이미 확인된 업데이트 정보를 재사용해 `UpdateDialog` 모달을 바로 열도록 했습니다. 배너 클릭이 GitHub 재조회에 의존하던 흐름을 분리하고, 모달 중복 표시를 방지해 다운로드 진행 경로를 안정화했습니다. #76
<!-- /ko -->

<!-- en -->
### Fixed
- **Restored version-click update modal behavior** — Clicking the bottom-left version text or the update banner now reuses the already detected update info and opens the `UpdateDialog` modal directly. The banner no longer depends on a second GitHub check, and duplicate update dialogs are prevented for a steadier download flow. #76
<!-- /en -->

## [1.33.4] - 2026-06-19

<!-- ko -->
### 수정
- **안정성 회귀 복구** — v1.33.0 이후 느슨해진 `PropertyChanged` 처리로 트레이 아이콘이 무관한 상태 변경에도 과도하게 재생성되던 문제를 수정했습니다. `ClaudeViewModel` 구독을 복구하고 상태 메뉴/아이콘 갱신 대상을 필요한 속성으로 제한했습니다. #75
- **Extra Usage 표시 복구** — 화면은 `ClaudeVm.*` 바인딩을 사용하지만 실제 갱신은 `MainViewModel` 필드에만 쓰이던 불일치를 정리해 Extra Credits/Extra Usage 표시가 다시 동기화되도록 했습니다. #75
- **WPF 통합 테스트 hang 수정** — 테스트 전용 STA Dispatcher 호스트를 추가해 `RefreshAsync_SetsLastUpdatedLabel` 테스트가 메시지 펌프 없이 멈추지 않도록 했고, 릴리즈 워크플로에 `dotnet test` 게이트를 추가했습니다. #75
<!-- /ko -->

<!-- en -->
### Fixed
- **Stability regression recovery** — Restored focused `PropertyChanged` handling after v1.33.0 so unrelated state changes no longer redraw the tray icon excessively. `ClaudeViewModel` subscriptions are restored and menu/icon refreshes are limited to relevant properties. #75
- **Extra Usage display restored** — Fixed the mismatch where the UI read `ClaudeVm.*` bindings while live refresh still wrote only to `MainViewModel` fields, keeping Extra Credits/Extra Usage synchronized again. #75
- **WPF integration test hang fixed** — Added a dedicated STA Dispatcher host for WPF tests so `RefreshAsync_SetsLastUpdatedLabel` no longer hangs without a message pump, and added a `dotnet test` gate to the release workflow. #75
<!-- /en -->

## [1.33.3] - 2026-06-18

<!-- ko -->
### 수정
- **트레이 아이콘 갱신 중 GDI+ 예외로 전역 오류창이 표시되는 문제 수정** — `Bitmap.GetHicon()`으로 생성한 네이티브 HICON을 `Icon.Clone()` 후 `DestroyIcon()`으로 즉시 해제해 GDI 리소스 누수를 막았습니다. 아이콘 재그리기가 일시적으로 실패하더라도 기존 아이콘을 유지하고 앱이 크래시되지 않도록 보호했습니다. #74
<!-- /ko -->

<!-- en -->
### Fixed
- **Global error dialog shown after a GDI+ tray icon redraw failure** — Native HICON handles created by `Bitmap.GetHicon()` are now cloned and immediately released with `DestroyIcon()` to prevent GDI resource leaks. If tray icon redraw fails transiently, the app keeps the previous icon instead of crashing. #74
<!-- /en -->

## [1.33.2] - 2026-06-17

<!-- ko -->
### 수정
- **업데이트 모달 팝업(UpdateDialog)이 표시되지 않고 배너만 노출되는 문제 수정** — `ShowUpdateDialog()`에서 `dialog.Show()` + `Activate()` 대신 `ShowDialog()`로 전환하여 모달 동작을 보장하고, 현재 표시 중인 Topmost Window를 Owner로 지정하여 Z-order 충돌을 해결했습니다. 다이얼로그 생성/표시 실패 시에도 앱이 크래시되지 않고 배너가 fallback으로 동작합니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Update modal popup (UpdateDialog) not shown — only banner appeared** — Changed `ShowUpdateDialog()` from `dialog.Show()` + `Activate()` to `ShowDialog()` to guarantee modal behavior, and set the active Topmost Window as Owner to resolve Z-order conflicts. Added error handling so the app doesn't crash on dialog show failure — the banner serves as a graceful fallback.
<!-- /en -->

## [1.33.1] - 2026-06-17

<!-- ko -->
### 수정
- **예상치 못한 API 에러 메시지(raw 응답 본문)가 팝업에 그대로 노출되는 문제 수정** — "Cannot read image.png (this model does not support image input)" 같은 현상이 일시적인 API 게이트웨이 오류로 인해 발생할 수 있음을 식별하여, `ParseFriendlyError`가 `error.type`을 기준으로 permission_error/모델 비호환 오류를 자동 감지하고 사용자 친화적 메시지로 대체합니다. JSON 에러 본문 파싱을 Release 빌드에서도 수행하도록 개선했습니다.
### 개선
- **`ApiPermissionDenied` 다국어 문자열 추가** — 권한/모델 비호환 API 오류 발생 시 표시할 공통 메시지 (ko/zh/ja/en).
<!-- /ko -->

<!-- en -->
### Fixed
- **Raw API error body exposed in popup for unexpected errors** — Detected a class of transient API gateway errors (e.g., "Cannot read image.png (this model does not support image input)") that leaked into `ClaudeVm.ErrorMessage`. `ParseFriendlyError` now inspects `error.type` to detect permission_error / model-capability errors and substitutes a user-friendly message. JSON error-body parsing is now enabled in Release builds too.
### Improved
- **Added `ApiPermissionDenied` localized string** — Common message shown for permission/model-capability API errors (ko/zh/ja/en).
<!-- /en -->

## [1.33.0] - 2026-06-17

<!-- ko -->
### 개선
- **MainViewModel→ClaudeViewModel 완전 위임** — MainViewModel에 남아있던 Claude 관련 [ObservableProperty] 14개를 제거하고 ClaudeViewModel으로 완전 이관. SyncClaudeVm() 브릿지(53줄) 삭제, XAML 바인딩을 ClaudeVm.*로 변경. Claude 데이터의 단일 소유자가 ClaudeViewModel로 확정됨.
<!-- /ko -->

<!-- en -->
### Improved
- **Full delegation from MainViewModel to ClaudeViewModel** — Removed 14 Claude-related [ObservableProperty] from MainViewModel, fully delegating to ClaudeViewModel. Deleted SyncClaudeVm() bridge (53 lines), changed XAML bindings to ClaudeVm.* prefix. ClaudeViewModel is now the single source of truth for Claude data.
<!-- /en -->

## [1.32.5] - 2026-06-17

<!-- ko -->
### 변경
- **조기소진 푸시 알림 우선순위 하향** — 열심히 타이핑 중일 때 핸드폰이 계속 울리지 않도록 진동/소리 없는 조용한 알림(priority 2, low)로 변경했습니다.
<!-- /ko -->

<!-- en -->
### Changed
- **Lowered early exhaustion push notification priority** — Changed to silent notification (priority 2, low) with no vibration/sound so the phone doesn't keep buzzing during active typing.
<!-- /en -->

## [1.32.4] - 2026-06-04

<!-- ko -->
### 수정
- **날씨 ntfy 알림 클릭 URL 404 수정** — meteoblue URL 구조 변경으로 `/widget/interactive/` 경로가 404를 반환하여 `/week/` 경로로 변경했습니다.
### 개선
- **테마 적용 다이얼로그로 교체** — 업데이트 체크 실패 시 표시되던 기본 Windows MessageBox를 앱 테마를 따르는 `DarkMessageBox`로 교체했습니다.
- **업데이트 오류 인라인 표시** — 업데이트 다운로드 실패 시 별도 MessageBox 대신 UpdateDialog 내부에 에러 메시지를 표시하도록 변경했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed weather ntfy click URL 404** — Meteoblue URL structure changed, causing `/widget/interactive/` paths to return 404; changed to `/week/` path.
### Improved
- **Themed dialog for update prompts** — Replaced the default Windows MessageBox with a `DarkMessageBox` that matches the app's theme for update check failure prompts.
- **Inline update error display** — Update download errors are now shown inline within the UpdateDialog instead of a separate MessageBox.
<!-- /en -->

## [1.32.3] - 2026-06-02

<!-- ko -->
### 수정
- **조기 소진 알림 오발송 수정** — 소진 속도가 빨라졌을 때만 푸시 알림을 받도록 했으나, 새 5시간 주기 시작 시 속도 변화와 무관하게 알림이 발송되던 버그를 수정했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Fixed early exhaustion false notification** — Push notifications were intended to fire only when the usage rate accelerated, but a bug caused them to fire on every new 5-hour cycle start regardless of rate change. Removed the unconditional new-cycle trigger.
<!-- /en -->

## [1.32.2] - 2026-06-01

<!-- ko -->
### 개선
- **업데이트 체크 실패 시 Releases 페이지 안내** — GitHub API 오류(RateLimit, Timeout, API Error)로 버전 확인이 불가능할 때, Releases 페이지에서 직접 다운로드할 수 있도록 MessageBox로 열람 여부를 묻는 UX를 추가했습니다. 네트워크 오류는 제외(웹페이지도 못 열기 때문).
<!-- /ko -->

<!-- en -->
### Improved
- **Releases page prompt on update check failure** — When version check fails due to GitHub API errors (RateLimit, Timeout, API Error), a MessageBox now asks whether to open the Releases page for manual download. Network errors are excluded (the web page wouldn't load either).
<!-- /en -->

## [1.32.1] - 2026-06-01

<!-- ko -->
### 개선
- **ntfy 푸시 메시지에 PC 이름 표시** — 모든 ntfy 푸시 알림 본문 하단에 발송 PC 이름(`Environment.MachineName`)을 자동으로 추가하여 여러 PC에서 동일 토픽을 사용할 때 어느 PC의 알림인지 식별할 수 있습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **PC name in ntfy push messages** — Automatically appends the sending PC name (`Environment.MachineName`) to the body of every ntfy push notification, so users can identify which PC sent the alert when using the same topic across multiple machines.
<!-- /en -->

## [1.32.0] - 2026-05-29

<!-- ko -->
### 개선
- **MainViewModel God Object 리팩토링** — 2,100+ 라인의 MainViewModel을 6개 공급자별 ViewModel(Claude, Codex, Gemini, OpenCode, Antigravity, Weather)로 분해하여 단일 책임 원칙(SRP)을 준수하고 유지보수성을 대폭 개선했습니다.
- **계산 로직 분리** — `UsageCalculator` 클래스로 핵심 계산 로직(조기 소진 예측, 비용 산정, 리셋 시간 포맷 등)을 추출하여 단위 테스트 가능한 순수 함수로 분리했습니다.
- **단위 테스트 강화** — 111개 단위 테스트 추가(UsageCalculator 31개, ViewModel 내부 로직 29개, 기존 51개 포함).
- **통합 테스트 기반** — `MainViewModelIntegrationTests` 8개 통합 테스트 추가로 전체 VM 오케스트레이션 검증 기반 마련.
<!-- /ko -->

<!-- en -->
### Improved
- **MainViewModel God Object Refactoring** — Decomposed the 2,100+ line MainViewModel into 6 provider-specific ViewModels (Claude, Codex, Gemini, OpenCode, Antigravity, Weather), following the Single Responsibility Principle and greatly improving maintainability.
- **Calculation Logic Extraction** — Extracted core calculation logic (depletion prediction, cost estimation, reset time formatting, etc.) into the `UsageCalculator` class as testable pure functions.
- **Unit Test Coverage** — Added 111 unit tests (31 for UsageCalculator, 29 for ViewModel internals, plus 51 existing).
- **Integration Test Foundation** — Added 8 integration tests (`MainViewModelIntegrationTests`) to validate full VM orchestration.
<!-- /en -->

## [1.31.6] - 2026-05-29

<!-- ko -->
### 개선
- **조기 소진 예상 알림 반복 발송 방지** — 같은 5시간 주기 내에서 사용량이 줄어 예상 소진 시각이 늦춰져도 계속 푸시 알림이 반복되던 문제를 수정했습니다. 이제 예상 소진 시각이 **이전보다 당겨졌을 때만** 알림을 발송하며, 늦춰지거나 동일한 경우에는 알림을 보내지 않습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Prevent Repeated Early-Exhaustion Alerts** — Fixed an issue where push notifications kept firing repeatedly within the same 5-hour cycle even as the estimated depletion time shifted later due to reduced usage. Now alerts are sent **only when the estimated depletion time moves earlier**; no notification is sent if the estimate stays the same or moves later.
<!-- /en -->

## [1.31.5] - 2026-05-28

<!-- ko -->
### 개선
- **API 할당량 에이전트 행 간격 일관성 확보** — OpenCode 섹션의 바텀 마진이 다른 에이전트 섹션(Claude, Codex, Antigravity)의 바텀 마진(`8px`)과 달리 `0px`로 되어 있던 간격 불일치를 수정하였습니다. OpenCode 섹션의 마진을 `0,0,0,8`로 통일함으로써 모든 에이전트 행이 시각적으로 대칭을 이루어 훨씬 균형 있고 정돈된 레이아웃을 구축했습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Consistent Vertical Spacing for Agent Rows** — Corrected a margin inconsistency where the OpenCode section's bottom margin was set to `0px` instead of `8px` like the other agent sections (Claude, Codex, Antigravity). Unifying this margin to `8px` ensures perfectly symmetrical spacing, yielding a more polished and visually balanced quota layout.
<!-- /en -->

## [1.31.4] - 2026-05-28

<!-- ko -->
### 개선
- **Antigravity 활성 모델 리스트 프리미엄 3단 레이아웃 개편** — 모델명 텍스트(`DisplayName`)와 사용률 라벨(`UsageLabel`)이 가로 영역이 좁아 겹치거나 잘리던 문제를 해결하기 위해, 개별 아이템 템플릿을 **1행: 모델명 & 사용률, 2행: ProgressBar, 3행: 초기화 정보**의 3단 가로 확장 구조로 개편했습니다. 모델명이 100% 한눈에 노출되며, 말줄임표 안전 장치 탑재 및 우측 하단 은은한 초기화 정보 배치로 극상의 가독성과 프리미엄 심미성을 구축했습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Premium 3-row Layout for Antigravity Model Items** — Resolves text overlaps and clipped model names by transitioning individual item templates into a **3-tier layout: Row 1 for Model Name & Usage Label, Row 2 for ProgressBar, and Row 3 for Reset Time**. This layout ensures model names are fully visible with safe text trimming, delivering maximized legibility and a highly polished UI.
<!-- /en -->

## [1.31.3] - 2026-05-28

<!-- ko -->
### 개선
- **팝업 레이아웃의 근본적 스크롤 마이그레이션 (Grid + ScrollViewer)** — 여러 공급자를 활성화하거나 모델이 많을 때 화면 가용 영역(WorkArea)을 넘어 하단이 잘리는 현상을 구조적으로 해결하기 위해 팝업 전체 레이아웃을 **고정 헤더 + 스크롤 메인 + 고정 푸터**의 3단 Grid 아키텍처로 개편했습니다. 윈도우 최대 높이에 도달하면 얇고 미려한 다크 스크롤바가 자동 활성화되어 어떤 해상도에서도 화면 잘림 현상이 원천 차단됩니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Structural Scroll Migration (Grid + ScrollViewer)** — Redesigned the main popup structure into a 3-tier Grid layout featuring a **fixed header, scrollable main content, and fixed footer**. When the dynamic height hits the WorkArea's limit, a sleek dark main ScrollViewer automatically takes over, structurally preventing screen overflow and ensuring usability on all monitor resolutions.
<!-- /en -->

## [1.31.2] - 2026-05-28

<!-- ko -->
### 개선
- **Antigravity 모델 다수 노출 시 화면 잘림 방지** — 사용률이 0% 초과인 활성 모델이 다수 존재할 때 메인 사용량 팝업 창이 너무 길어져 화면 경계 밖으로 잘리는 문제를 해결하기 위해 모델 목록을 MaxHeight="180" 제한이 적용된 ScrollViewer로 래핑하여 쾌적한 스크롤 조회를 제공함.
<!-- /ko -->

<!-- en -->
### Improved
- **Prevent screen overflow for long Antigravity model lists** — Resolves popup height overflow by wrapping the model list in a ScrollViewer capped at MaxHeight="180" with vertical scrolling, ensuring the popup fits comfortably on all screens when many active models are shown.
<!-- /en -->

## [1.31.1] - 2026-05-28

<!-- ko -->
### 개선
- **Antigravity 모델 목록 필터링 및 아코디언 접기 기능 추가** — Antigravity 모델 목록 중 사용률이 0% 초과인 모델만 노출하도록 필터링하여 불필요한 공백을 줄이고, 다른 공급자들과 마찬가지로 접었다 펼 수 있는 아코디언 접기 및 브랜드 전체 사용 비율 % 노출을 지원하여 UI 가독성과 일관성을 극대화함.
<!-- /ko -->

<!-- en -->
### Improved
- **Antigravity model list filtering and accordion collapse** — Filters out models with 0% usage to reduce layout clutter, and introduces interactive accordion folding and aggregate brand usage percentage just like other providers to maximize UI readability and consistency.
<!-- /en -->

## [1.31.0] - 2026-05-28

<!-- ko -->
### 추가
- **Antigravity 모델별 쿼터 패널** — Google Antigravity IDE(2.0)의 모델별 사용량과 리셋 시간을 트레이 팝업에 표시. Windows Credential Manager의 OAuth 토큰을 활용해 `daily-cloudcode-pa.googleapis.com/v1internal:retrieveUserQuota`를 1시간마다 자동으로 갱신하며, Gemini 2.5/3.x, Claude Sonnet/Opus 4.6, GPT-OSS 120B 등 모델별 잔여 비율과 다음 리셋 시각을 progress bar 로 렌더. Antigravity 미설치/미로그인 PC에서는 섹션이 자동으로 숨겨짐.
<!-- /ko -->

<!-- en -->
### Added
- **Antigravity per-model quota panel** — Surfaces Google Antigravity IDE (2.0) per-model usage and reset times in the tray popup. Reads the OAuth token from Windows Credential Manager and polls `daily-cloudcode-pa.googleapis.com/v1internal:retrieveUserQuota` (hourly auto-refresh), rendering per-model remaining fractions and next reset times as progress bars for Gemini 2.5/3.x, Claude Sonnet/Opus 4.6, GPT-OSS 120B, and more. The section auto-hides on PCs where Antigravity is not installed or signed in.
<!-- /en -->

## [1.30.7] - 2026-05-23

<!-- ko -->
### 변경
- **ntfy 알림 우선순위 분배** — 모든 알림이 우선순위 4(고정)로 발송되던 것을 알림 종류와 임계값에 따라 1~5 단계로 분산. 100% 소진은 urgent(5)로 알림음 반복, 50%는 low(2)로 조용히 표시되며, Rate Limit과 Quota Reset은 low(2), 조기 소진은 high(4)로 설정. 날씨 특보는 기존 우선순위 유지.
<!-- /ko -->

<!-- en -->
### Changed
- **ntfy notification priority differentiation** — All notifications previously sent at fixed priority 4 are now differentiated by type and threshold across 1–5 levels. 100% exhaustion triggers urgent(5) with repeated sound, 50% is low(2) and collapsed, Rate Limit and Quota Reset are low(2), early exhaustion is high(4). Weather alerts retain their existing priority.
<!-- /en -->

## [1.30.6] - 2026-05-23

<!-- ko -->
### 수정
- **테스트 빌드 및 코드 안정성 개선** — xUnit1031 규칙 위반으로 인한 테스트 프로젝트 빌드 실패 수정, 트레이 아이콘 GDI+ Bitmap 누수 해결, SHA256 업데이트 검증 실패 시 엄격하게 예외 발생, 날씨 알림 처리 중 예외를 무단 삼키던 빈 catch 블록 제거, 루트 폴더 미사용 오류 덤프 파일 정리.
<!-- /ko -->

<!-- en -->
### Fixed
- **Test build and code stability improvements** — Fixed test project build failure caused by xUnit1031 rule violations, resolved tray icon GDI+ Bitmap leak, made SHA256 update verification throw on failure, removed empty catch blocks that silently swallowed weather alert exceptions, cleaned up unused error dump file in root folder.
<!-- /en -->

## [1.30.5] - 2026-05-21

<!-- ko -->
### 개선
- **작은 화면에서 팝업 자동 접기** — work area 높이가 800px 이하인 작은 화면(노트북 등)에서 사용량 팝업을 열 때 모든 에이전트 섹션을 접은 상태로 시작. Claude 상세를 펼치면 팝업이 찌그러지는 문제를 방지하며, 사용자가 원하는 공급자를 클릭하여 직접 펼칠 수 있음.
<!-- /ko -->

<!-- en -->
### Improved
- **Auto-collapse popup on small screens** — When the work area height is 800px or less (laptops etc.), the usage popup now opens with all agent sections collapsed. This prevents the popup from becoming cramped when Claude's detail section is expanded. Users can tap any provider row to expand it manually.
<!-- /en -->

## [1.30.4] - 2026-05-21

<!-- ko -->
### 추가
- **조기 소진 푸시 알림** — 토큰 소진 속도가 예상보다 빨라 5시간 윈도우 하단에 조기 소진 라벨이 표시될 때, Windows 알림 및 ntfy 푸시 알림을 발송. 예상 소진 시각과 원래 초기화 시간을 비교하여 알려주며, 동일 윈도우 내에서는 중복 발송되지 않음.
<!-- /ko -->

<!-- en -->
### Added
- **Early exhaustion push notification** — When token consumption outpaces the 5-hour window and triggers the early exhaustion label, a Windows toast and ntfy push notification is now sent. The alert includes the predicted exhaustion time and original reset time for comparison. Duplicate alerts within the same window are suppressed.
<!-- /en -->

## [1.30.3] - 2026-05-20

<!-- ko -->
### 개선
- **초기화 시간 10분 미만 시 초 단위 카운트다운 표시** — 리셋 시간이 10분 미만 남았을 때 "9m 59s"와 같이 초 단위로 정밀하게 표시하여 사용자가 정확한 초기화 시점을 파악할 수 있도록 개선. API 요청은 기존 2분 주기를 유지하면서 화면 표시만 1초마다 갱신.
<!-- /ko -->

<!-- en -->
### Improved
- **Seconds-precision countdown when reset time is under 10 minutes** — When the quota reset time is less than 10 minutes away, the display now shows precise second-level countdown (e.g., "9m 59s") instead of rounding to minutes. The API polling interval remains unchanged at 2 minutes; only the display updates every second.
<!-- /en -->

## [1.30.2] - 2026-05-20

<!-- ko -->
### 개선
- **에이전트 아코디언 모두 접기 허용** — 메인 팝업에서 에이전트별 상세 사용량을 아코디언 방식으로 표시할 때, 기존에는 반드시 하나 이상 펼쳐져 있어야 했던 제약을 제거. 이제 펼쳐진 섹션을 다시 클릭하면 접히며, 모든 섹션을 동시에 접을 수 있음.
<!-- /ko -->

<!-- en -->
### Improved
- **Allow collapsing all agent accordion sections** — Removed the constraint that required at least one agent detail section to remain expanded in the main popup. Clicking an already-expanded section now collapses it, allowing all sections to be collapsed simultaneously.
<!-- /en -->

## [1.30.1] - 2026-05-19

<!-- ko -->
### 수정
- **알림 본문 에이전트명 중복 제거** — Codex 등 타 에이전트 사용량 알림 본문에 `[Codex] Codex`처럼 에이전트명이 중복 표시되던 버그 수정. 이제 `[Codex] 사용량` 형식으로 간결하게 표시됨.
<!-- /ko -->

<!-- en -->
### Fixed
- **Removed duplicated agent name in notification body** — Fixed a bug where the agent name appeared twice (e.g. `[Codex] Codex`) in usage alerts for non-Claude providers. Now displays as `[Codex] Usage`.
<!-- /en -->

## [1.30.0] - 2026-05-19

<!-- ko -->
### 변경
- **알림 본문에 에이전트 이름 표시** — 사용량 알림 본문에 에이전트 이름(Claude, Codex, Gemini CLI 등)이 `[Claude]`, `[Codex]` 형식으로 표시되어 어떤 에이전트의 알림인지 즉시 구분 가능.
<!-- /ko -->

<!-- en -->
### Changed
- **Agent name in notification body** — Usage alert body now displays the agent name (Claude, Codex, Gemini CLI, etc.) in `[Claude]`, `[Codex]` format for immediate identification.
<!-- /en -->

## [1.29.9] - 2026-05-18

<!-- ko -->
### 변경
- **알림 제목을 다중 에이전트 환경에 맞게 일반화** — 사용량 알림(Windows balloon · ntfy) 제목을 "Claude 사용량 알림" → "에이전트 사용량 알림"으로 변경. Claude 외에 Codex/Gemini CLI 등 다른 에이전트 임계값 알림도 모두 같은 제목으로 발송되므로 더 정확한 표현으로 통일.
- **에이전트 이름 표기 정상화** — Codex/Gemini CLI 임계값 알림 본문에서 공급자 이름이 내부 키 그대로(`codex`, `gemini-cli`) 소문자로 출력되던 문제를 수정. 이제 본문에 "Codex가 90%에 도달했습니다", "Gemini CLI가 90%에 도달했습니다"처럼 사람이 읽기 좋은 표기로 표시됨.
- **다국어 적용** — 알림 제목과 ntfy 안내 문구를 ko/zh/ja/en 모두 동일한 흐름으로 갱신.
<!-- /ko -->

<!-- en -->
### Changed
- **Generalized notification title for the multi-agent setup** — Usage alert title (Windows balloon · ntfy) renamed from "Claude Usage Alert" → "Agent Usage Alert". Threshold alerts now fire for Codex/Gemini CLI as well, so the title is updated to cover all monitored agents.
- **Proper-cased agent names in alert body** — Threshold alerts for Codex/Gemini CLI previously printed the internal kind string (`codex`, `gemini-cli`) verbatim. The body now reads "Codex reached 90%" / "Gemini CLI reached 90%" instead.
- **Localized everywhere** — Updated the notification title and ntfy onboarding copy across ko/zh/ja/en.
<!-- /en -->

## [1.29.8] - 2026-05-15

<!-- ko -->
### 추가
- **날씨 알림 테스트 버튼** — 설정 > 날씨 탭에 "날씨 알림 테스트" 버튼 추가. 현재 날씨 데이터로 알림을 즉시 전송하여 ntfy 연동 상태를 ping처럼 확인 가능.
- **ntfy 날씨 알림 상세화** — 기존에 ntfy 메시지가 "오늘의 날씨" 제목만 전달하던 문제를 수정. 이제 최저/최고 기온, 현재 기온, 체감 온도, 강수확률이 모두 포함된 상세 메시지가 전송됨.
- **ntfy 날씨 알림 클릭 링크** — 날씨 알림(일간 예보, 기상 상태 경고, 공식 경보) 클릭 시 Meteoblue 날씨 상세 페이지로 이동.
- **다국어 문자열 4종 추가** — `WeatherDailyTemp`, `WeatherCurrentTemp`, `WeatherFeelsLike`, `TestWeatherNotification`/`TestWeatherHint`/`TestWeatherNoLocation`/`TestWeatherNoData` (ko/zh/ja/en).

### 수정
- **기상 상태 경고 ntfy 메시지 누락** — 비/폭염/한파/풍 경고 시 ntfy에 경고 제목만 전송되던 문제를 수정. 실제 경고 내용이 메시지 본문에 포함됨.
<!-- /ko -->

<!-- en -->
### Added
- **Weather alert test button** — Added "Test weather alert" button in Settings > Weather tab. Sends an immediate notification with current weather data, useful for verifying ntfy integration like a ping.
- **Detailed ntfy weather notifications** — Fixed issue where ntfy messages only contained the "Today's Weather" title. Now includes daily low/high, current temperature, feels-like temperature, and precipitation probability.
- **Clickable weather links in ntfy** — Weather notifications (daily forecast, condition alerts, official warnings) now include a click URL that opens the Meteoblue weather detail page.
- **4 new localization strings** — `WeatherDailyTemp`, `WeatherCurrentTemp`, `WeatherFeelsLike`, `TestWeatherNotification`/`TestWeatherHint`/`TestWeatherNoLocation`/`TestWeatherNoData` (ko/zh/ja/en).

### Fixed
- **Condition alert ntfy message missing detail** — Rain/heat/cold/wind warnings only sent the alert title to ntfy instead of the actual warning content. Now the full message body is included.
<!-- /en -->

## [1.29.7] - 2026-05-15

<!-- ko -->
### 수정
- **7일 사용추이 차트가 카드 밖으로 삐져나오는 문제** — 팝업이 숨겨진 상태에서 백그라운드 새로고침이 차트 갱신을 트리거하면 `Canvas.ActualWidth`가 아직 0이어서 코드가 폴백 폭(288px)으로 막대/날짜 라벨을 그렸습니다. 실제 카드 내부 가용 폭은 약 252px이라 약 36px 만큼 카드 오른쪽 경계 밖으로 콘텐츠가 튀어나왔습니다(WPF `Canvas`는 기본적으로 자식을 클리핑하지 않음).
  - `HistoryCanvas`에 `ClipToBounds="True"` 적용해 어떤 상황에서도 카드 안에 머물도록 안전망 추가.
  - `Canvas.SizeChanged`에서 차트를 재렌더링해 폭이 잡힐 때 정확한 크기로 다시 그림.
  - `ActualWidth`가 너무 작으면 즉시 그리지 않고 SizeChanged를 기다리도록 변경(잘못된 크기로 자식을 만들지 않음).
<!-- /ko -->

<!-- en -->
### Fixed
- **7-day usage chart overflowing the card** — When a background refresh triggered chart redraw while the popup was hidden, `Canvas.ActualWidth` was still 0, so the code used the 288px fallback to lay out bars and date labels. The actual content width inside the card is ~252px, so bars and labels spilled ~36px past the right edge (WPF `Canvas` does not clip children by default).
  - Added `ClipToBounds="True"` on `HistoryCanvas` as a safety net.
  - Re-render the chart on `Canvas.SizeChanged` so it draws at the correct width once layout settles.
  - Skip drawing when `ActualWidth` is too small instead of seeding children at a wrong size — `SizeChanged` will trigger the real draw.
<!-- /en -->

## [1.29.6] - 2026-05-14

<!-- ko -->
### 수정
- **날씨 아이콘 여전히 안 보이던 문제** — WPF는 Segoe UI Emoji의 컬러 글리프(COLR)를 렌더링하지 못해 검은 윤곽선만 그려졌고, 어두운 배경(`#2D2F45`) 위에서 사실상 보이지 않았습니다. 또한 🌧/🌫/🌤 등 high-plane(U+1F3xx) 이모지는 폰트 fallback이 안 잡혔습니다.
  - 아이콘 폰트를 `Segoe UI Symbol`(모노크롬 BMP 심볼 폰트)로 교체하고 밝은 색상(`#F1F5F9`) 지정.
  - 아이콘 문자를 BMP 범위(U+2600–U+26FF, U+2744)로 정리: ☀ / ⛅ / ☁ / ☂ / ☔ / ❄ / ⚡.
<!-- /ko -->

<!-- en -->
### Fixed
- **Weather icon still invisible** — WPF doesn't render Segoe UI Emoji's COLR color glyphs, so the icon was drawn as black outlines that were nearly invisible on the dark `#2D2F45` background. High-plane emoji (🌧/🌫/🌤, U+1F3xx) also failed font fallback.
  - Switched the icon TextBlock to `Segoe UI Symbol` (monochrome BMP symbol font) with an explicit light Foreground.
  - Collapsed icon set to BMP-only glyphs (U+2600–U+26FF, U+2744): ☀ / ⛅ / ☁ / ☂ / ☔ / ❄ / ⚡.
<!-- /en -->

## [1.29.5] - 2026-05-14

<!-- ko -->
### 개선
- **현재 위치 도시 수준으로 표시** — 📍 버튼으로 현재 위치를 지정할 때 Nominatim의 structured `address` 필드에서 city/town/county 우선으로 추출해, "헬로소프트 ..., 294-7, 하안로, ..., 광명시, 경기도, ..., 대한민국" 같은 긴 전체 주소 대신 "광명시"만 저장합니다.
- **기존 긴 주소도 도시명만 표시** — 이전 버전에서 저장된 긴 주소도 팝업·트레이에서는 시/구/군 접미어를 자동 인식하여 도시 부분만 노출합니다. 설정 화면에서 📍를 다시 누르면 저장값 자체도 짧게 갱신됩니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Current location shown at city level** — When 📍 picks the current location, we now read Nominatim's structured `address` (city → town → county → state) instead of the full `display_name`, so the saved location is "Seoul" rather than the full street/building/postcode chain.
- **Existing long addresses are trimmed for display** — Locations stored as the full display_name in earlier versions are now displayed at city granularity in the popup and tray tooltip (suffixes like 시/구/군/City/Town/市/区 are recognized). Re-tapping 📍 in settings updates the saved value itself.
<!-- /en -->

## [1.29.4] - 2026-05-14

<!-- ko -->
### 수정
- **날씨 아이콘 두부글자 렌더링** — 기본 폰트(Segoe UI)에 이모지 글리프가 없어 빈 사각형(□)으로 표시되던 문제 수정. 아이콘 TextBlock에 `FontFamily="Segoe UI Emoji"`를 지정하여 ☀ 🌧 ⛅ 등이 정상 렌더링됩니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Weather icon rendered as tofu** — The default font (Segoe UI) lacks the emoji glyphs, so the popup weather card showed an empty square (□). Applied `FontFamily="Segoe UI Emoji"` to the icon TextBlock so ☀ 🌧 ⛅ etc. render correctly.
<!-- /en -->

## [1.29.3] - 2026-05-14

<!-- ko -->
### 개선
- **팝업 날씨 카드 디자인 정리** — 헤더 아래에 떠 있던 한 줄 텍스트를 제거하고, "API 할당량" 섹션과 같은 레벨에 "오늘의 날씨" 섹션을 추가했습니다. 기상 아이콘, 위치, 기온, 상태가 카드 형태로 표시되어 전체 디자인과 톤이 일치합니다.
- **트레이 툴팁에 현재 날씨 노출** — 툴팁 길이 제한을 63자 → 127자로 확장(Vista+ NotifyIcon 한도)하여 에이전트 사용량 뒤에 잘리지 않고 날씨 줄이 표시됩니다. 위치는 짧은 형식(첫 구역명)을 사용합니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Popup weather card redesign** — Replaced the floating single-line text under the header with a proper "Today's Weather" section at the same level as "API Quota". The card now shows a condition icon, short location, temperature, and condition label in a layout consistent with the rest of the popup.
- **Current weather in tray tooltip** — Bumped the tooltip cap from 63 → 127 chars (Vista+ NotifyIcon limit) so the weather line no longer gets truncated after the agent usage summary. The tooltip uses a short location form (first segment) to stay readable.
<!-- /en -->

## [1.29.2] - 2026-05-14

<!-- ko -->
### 추가
- **사용량 팝업에 현재 날씨 표시** — 날씨가 활성화되고 위치가 설정된 경우, 팝업 헤더 아래에 현재 기온과 기상 상태를 표시합니다 (`📍 Seoul 22°C Clear`).
### 개선
- **위치 검색 UX 개선** — 검색 버튼과 현재 위치(📍) 버튼을 검색창과 한 줄로 배치하여 공간을 절약하고 직관성을 높였습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Weather display in usage popup** — When weather is enabled and location is set, shows current temperature and condition below the popup header (`📍 Seoul 22°C Clear`).
### Improved
- **Location search UX** — Search button and current-location (📍) button now sit in a single row with the search box for a cleaner, more compact layout.
<!-- /en -->

## [1.29.1] - 2026-05-14

<!-- ko -->
### 개선
- **날씨 탭 레이아웃 개선** — 탭 최대 높이를 720px로 확장하고 내부에 ScrollViewer를 추가하여 콘텐츠가 짤리지 않도록 수정했습니다.
- **현재 위치 사용 버튼 추가** — Windows Geolocator API로 현재 위치를 가져오고, Nominatim reverse geocoding으로 주소명을 조회하여 날씨 위치로 지정할 수 있습니다.
- TargetFramework를 `net9.0-windows` → `net9.0-windows10.0.17763.0`으로 변경 (Geolocator API 지원)
<!-- /ko -->

<!-- en -->
### Improved
- **Weather tab layout** — Increased max height to 720px and added ScrollViewer to prevent content clipping.
- **Use Current Location button** — Fetches current position via Windows Geolocator API and resolves address name using Nominatim reverse geocoding.
- Changed TargetFramework from `net9.0-windows` to `net9.0-windows10.0.17763.0` for Geolocator API support.
<!-- /en -->

## [1.29.0] - 2026-05-14

<!-- ko -->
### 추가
- **날씨 알림 및 트레이 날씨 정보 표시 (#63)** — 설정 창에 날씨 탭을 추가하고, Open-Meteo Geocoding으로 수동 위치 검색을 지원합니다.
  - Open-Meteo Forecast API로 현재 날씨(기온, 체감온도, 기상 상태, 풍속)와 3일 예보를 조회합니다.
  - 트레이 툴팁에 위치명, 현재기온, 기상 상태를 표시합니다 (`Seoul 22°C 맑음`).
  - 매일 오전 지정 시각에 일일 예보 알림을 Windows 알림 + ntfy 경로로 발송합니다.
  - 조건 기반 알림: 강수확률, 폭염, 한파, 강풍 임계값 초과 시 알림을 발송합니다.
  - 미국 위치에서 NWS(미국 기상청) 공식 기상 특보를 조회하여 새 특보 발생 시 알림을 발송합니다.
  - 중복 알림 방지를 위한 dedup 키 캐시를 포함합니다.
  - 다국어(ko, zh, ja, en) 35개 날씨 문자열을 추가했습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Weather alerts and tray weather display (#63)** — Added a Weather tab in Settings with manual location search via Open-Meteo Geocoding.
  - Fetches current weather (temperature, feels-like, condition, wind) and 3-day forecast from Open-Meteo Forecast API.
  - Displays location name, temperature, and weather condition in tray tooltip (`Seoul 22°C Clear`).
  - Sends daily forecast alerts at a user-configurable time via Windows notifications + ntfy.
  - Condition-based alerts for rain probability, heat, cold, and wind thresholds.
  - NWS (National Weather Service) official alerts for US locations.
  - Dedup key cache prevents duplicate notifications.
  - Added 35 weather localization strings in ko, zh, ja, en.
<!-- /en -->

## [1.28.4] - 2026-05-14

<!-- ko -->
### 수정
- **7일 사용 추이 자정 이후 추가 바 표시 버그 수정** — 자정 이후 히스토리 데이터가 8일치로 반환될 수 있던 문제를 `.Take(days)` 안전장치로 해결했습니다.
- **설정 창 footer 레이아웃 개선** — disclaimer 텍스트와 링크 버튼을 가로 3열에서 세로 2단으로 재배치하여 텍스트가 충분한 가로폭을 확보하도록 했습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **7-day trend chart extra bar after midnight** — Added `.Take(days)` safeguard to prevent more than N days from being returned after midnight edge cases.
- **Settings footer layout improved** — Restructured from a cramped 3-column horizontal layout to a 2-row vertical stack so the disclaimer text has full width.
<!-- /en -->

## [1.28.3] - 2026-05-13

<!-- ko -->
### 추가
- **설정 창 footer에 프로젝트 페이지(GitHub.io) 링크 추가** — footer 우측에 "프로젝트 페이지 ↗" 링크를 추가하여 GitHub.io 프로젝트 페이지에 쉽게 접근할 수 있습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Project page (GitHub.io) link in Settings footer** — Added a "Project Page ↗" link in the footer to provide quick access to the GitHub.io project page.
<!-- /en -->

## [1.28.2] - 2026-05-13

<!-- ko -->
### 개선
- **소진 예측 문구 개선** — "추세대로면 ~경 소진" → "이 속도면 ~경 조기 소진" 으로 변경하여 예상보다 빠르게 소진될 수 있다는 경고 의미를 강화했습니다.
<!-- /ko -->

<!-- en -->
### Improved
- **Depletion forecast wording** — Changed Korean wording from "추세대로면" to "이 속도면 ... 조기 소진" (all 4 locales updated) to emphasize early-depletion warning.
<!-- /en -->

## [1.28.1] - 2026-05-09

<!-- ko -->
### 수정
- **타임존 보정 (오늘 사용량 0 표시 버그)** — KST(UTC+9) 등 UTC 외 타임존에서 자정~오전 9시 사이에 시작된 Claude 세션이 "오늘 사용량" 통계와 7일 차트의 오늘 막대에서 누락되던 문제를 수정했습니다. API의 5h/7d 윈도우는 정상 응답을 받았지만 로컬 세션 스캔이 UTC 날짜 기준으로 필터링되어 "오늘 기록된 사용량이 없습니다"가 표시되는 모순이 발생했습니다.

### 기술
- `SessionMonitor.ScanTodayUsage`: `DateTime.UtcNow.Date` → `DateTime.Today`, 타임스탬프 비교를 `ToUniversalTime()` → `ToLocalTime()` 로 전환.
- `HistoryService` (`RecordTodayCore` / `GetLastCore` / `GetRecentMaxTotalTokensCore` / `TrimOldEntries`): "오늘" 키와 cutoff 를 모두 로컬 시간 기준으로 통일.
- `UsagePopup.DrawHistoryChart`: 차트의 "오늘" 하이라이트 키도 로컬 날짜 기준으로 변경.
<!-- /ko -->

<!-- en -->
### Fixed
- **Timezone Handling (Today's Usage Showing Zero)** — Fixed an issue where Claude sessions started between local midnight and 9 AM (in non-UTC time zones such as KST/UTC+9) were excluded from "Today's Usage" totals and the today bar in the 7-day chart. The API-driven 5h/7d windows reported usage correctly, but local session scanning filtered by UTC date, producing the contradictory "No usage recorded today" placeholder.

### Technical
- `SessionMonitor.ScanTodayUsage`: switched `DateTime.UtcNow.Date` → `DateTime.Today` and timestamp comparison from `ToUniversalTime()` → `ToLocalTime()`.
- `HistoryService` (`RecordTodayCore` / `GetLastCore` / `GetRecentMaxTotalTokensCore` / `TrimOldEntries`): unified "today" keys and cutoffs to local time.
- `UsagePopup.DrawHistoryChart`: today-highlight key also now uses local date.
<!-- /en -->

---

## [1.28.0] - 2026-05-08

<!-- ko -->
### 수정
- **"조직 OAuth API 미활성" 안내가 24시간 지나도 똑같이 보이던 문제** — 기존 분기는 시간 추적 없이 문자열 패턴(`HTTP 403 + permission_error + currently not allowed`) 만 보고 *"24시간 후에도 동일하면..."* 이라는 유예 톤 안내문을 무한 반복 표시했습니다. 이제 첫 감지 시각을 settings 에 영속화해 24h 미만이면 기존 유예 안내, 24h 이상이면 *"X시간/일째 지속 중 — console.anthropic.com 에서 워크스페이스 설정을 확인하거나 Anthropic 지원에 문의하세요"* 식의 에스컬레이션 안내로 자동 전환합니다. API 가 정상 응답을 주거나 다른 종류의 에러로 전이되면 추적 상태가 자동 정리됩니다.

### 기술
- `NotificationSettings.OAuthNotAllowedFirstSeenUtc` (`DateTime?`) 신규 영속화 필드 — 미감지 상태에서는 `null`. 디스크 쓰기는 상태 전이(미감지→감지, 감지→해소) 시에만 발생하며 폴링 2분마다 매번 쓰지 않습니다.
- `MainViewModel.ResolveOAuthNotAllowedNote()` / `ClearOAuthNotAllowedFirstSeenIfNeeded()` / `EstimateOAuthNotAllowedFirstSeenUtc()` 신규 private helper. 성공 분기, 다른 permission_error 분기, 다른 에러 분기 모두에서 추적 상태를 정리합니다. 쿨다운 분기는 OAuth 와 무관해 추적 상태를 유지합니다.
- **첫 감지 시각 추정 휴리스틱** — 새 버전이 설치되어 처음 OAuth-not-allowed 가 감지될 때 history DB 에 24h+ 전 사용 기록이 있으면 사용자가 이미 그만큼 앱을 써온 것으로 간주, `firstSeen` 을 가장 오래된 history 시점(자정 UTC)으로 추정해 곧바로 에스컬레이션 톤으로 진입합니다. history 가 비어있거나 모든 기록이 24h 이내라면 신규 사용자로 보고 `firstSeen=now` 로 잡아 기존 유예 톤을 유지. 이로써 *"24시간이 지났는데도 똑같은 안내가 나오네"* 가 패치 이후에도 24시간 더 이어지지 않습니다.
- `Loc.ApiOAuthNotAllowedEscalatedNote(elapsedLabel)` + `Loc.ElapsedDurationLabel(span)` ko/zh/ja/en 4개 언어 추가. 경과 시간은 2일 미만이면 시간, 그 이상이면 일 단위로 자연스럽게 표기.
- `MainViewModel.SaveSettings` 에서 새 객체 직렬화 시 `OAuthNotAllowedFirstSeenUtc = existing.OAuthNotAllowedFirstSeenUtc` 보존 라인 추가 — 설정창 저장으로 추적 시각이 사라지지 않도록 보장.
<!-- /ko -->

<!-- en -->
### Fixed
- **"Organization OAuth API not active" notice no longer freezes in grace-period tone past 24h** — the old branch only matched strings (`HTTP 403 + permission_error + currently not allowed`), with no time tracking, so the *"if it persists past 24 hours..."* grace-tone note kept showing forever. The first-seen timestamp now persists in settings; under 24h shows the original grace-tone note, past 24h auto-escalates to *"Organization OAuth API has been inactive for X hours/days — past the new-account grace window. Review your workspace settings at console.anthropic.com or contact Anthropic support."* The tracker is cleared automatically on a successful API response or a different error type.

### Technical
- `NotificationSettings.OAuthNotAllowedFirstSeenUtc` (`DateTime?`) — new persisted field, `null` when not tripped. Disk writes happen only on state transitions (clear→set, set→clear), not on every 2-min poll.
- New private helpers `MainViewModel.ResolveOAuthNotAllowedNote()` / `ClearOAuthNotAllowedFirstSeenIfNeeded()` / `EstimateOAuthNotAllowedFirstSeenUtc()`. Success branch, other-permission_error branch, and generic-error branch all clear the tracker. Cooldown branch leaves it alone (cooldown is unrelated to OAuth).
- **First-seen estimation heuristic** — when this build is freshly installed and OAuth-not-allowed trips for the first time, the helper checks the history DB for usage records older than 24h. If found, `firstSeen` snaps to the oldest history date (midnight UTC) so the escalated tone shows immediately. If history is empty or all entries are within 24h (genuinely new user), `firstSeen=now` so the original grace-tone note still gets its first day. This prevents *"the notice has been the same for 24 hours"* from extending another 24h post-upgrade.
- `Loc.ApiOAuthNotAllowedEscalatedNote(elapsedLabel)` + `Loc.ElapsedDurationLabel(span)` added in ko/zh/ja/en. Elapsed time renders in hours under 2 days, in days afterwards.
- `MainViewModel.SaveSettings` now propagates `OAuthNotAllowedFirstSeenUtc = existing.OAuthNotAllowedFirstSeenUtc` when persisting a new settings instance — prevents the tracker from being wiped when the user saves the Settings window.
<!-- /en -->

---

## [1.27.0] - 2026-05-07

<!-- ko -->
### 추가
- **ntfy 가이드 README 섹션** — README 에 `<a id="ntfy-guide"></a>` 앵커가 있는 본격 ntfy 가이드 섹션 작성. 앱 설치 / 토픽 보안 (20자+ 권장 이유) / 앱 구독 / 트레이 입력 / 테스트 / 멀티-PC / FAQ 까지 한 페이지로 정리. v1.24.0 에서 압축한 "ntfy 가이드 ↗" 링크가 실제로 클릭 가능한 가이드를 가리키지 않던 문제를 해소.
- **표시 옵션 토글 2종** (설정 → 트레이 탭 하단 "표시 옵션" 섹션):
  - **Codex 플랜 배지 표시** (기본 ON) — Codex 섹션 위쪽의 "ChatGPT Plus" / "ChatGPT Pro" 같은 플랜명 라벨을 끌 수 있음.
  - **리셋 라벨에 절대 시각 병기** (기본 OFF) — `1h 23m 후 리셋` → `1h 23m 후 리셋 (18:30)` 처럼 상대 카운트다운에 절대 시각을 병기. 같은 날이 아닌 리셋(7일 윈도우 등)은 `MM/dd HH:mm` 으로 표시. 토글 즉시 4개 reset 라벨이 raw 시간값에서 재포맷되어 API 재호출 없이 반영.

### 변경
- **설정 창 "ntfy 가이드 ↗" 링크의 실제 목적지 수정** — `https://ntfy.sh` 단순 홈으로 이동하던 것을 `README#ntfy-guide` 앵커로 변경 (라벨이 이미 "가이드"였는데 도착지는 다운로드 페이지였던 부조리 해소).

### 수정
- **Popup footer 가 긴 업데이트 메시지에 우측 ⚙/Quit 버튼이 가려지던 문제 수정** — footer Grid 가 ColumnDefinitions 없이 좌/우 StackPanel 을 같은 셀에 겹쳐 두던 구조였습니다. "GitHub API 한도 초과 (HH:mm 에 재시도 가능) — 또는 Releases 페이지에서 직접 받기" 같은 긴 메시지가 표시되면 우측 ⚙ 버튼을 가려 클릭 불가능했던 케이스. 이제 `Auto / * / Auto` 3-컬럼 Grid + 메시지 `TextWrapping="Wrap"` 조합으로, 메시지가 길면 두 줄로 줄바꿈되고 ⚙/Quit 버튼은 항상 우측에서 보호됩니다.
- **설정 창에도 v1.26.0 의 우하단 자동 앵커 적용** — popup 은 이미 `SizeChanged` 시 우하단 모서리로 재정렬되었지만, 설정 창은 같은 처리가 빠져 있어 탭 전환/언어 변경 등으로 컨텐츠 높이가 바뀌면 작업표시줄을 침범하는 동일한 증상이 있었습니다. 이제 `SettingsWindow` 도 `SizeChanged += AnchorToTrayCorner` 로 동일 패턴이 적용되어, 어떤 탭/언어 조합에서도 항상 작업표시줄 바로 위에 정렬됩니다.

### 기술
- `NotificationSettings.ShowCodexPlanBadge` (default `true`), `ShowAbsoluteResetTime` (default `false`) 신규 영속화 필드.
- `MainViewModel.FormatResetLabel` 을 `static` → 인스턴스 메서드로 전환 — `ShowAbsoluteResetTime` 토글을 읽기 위함. 동시에 4개 raw `DateTimeOffset?` 필드(`_rawClaudeShortResetAt` 등)를 도입해 토글 즉시 라벨 재계산.
- `partial void OnShowAbsoluteResetTimeChanged` 핸들러로 토글 변경 시점에 4개 reset 라벨을 raw 값에서 즉시 재포맷.
<!-- /ko -->

<!-- en -->
### Added
- **ntfy guide section in README** — README now hosts a full ntfy walkthrough at `<a id="ntfy-guide"></a>`: app install, topic-name security rationale (why 20+ chars), subscription, tray input, testing, multi-PC behavior, and FAQ. Closes the v1.24.0 gap where the compacted "ntfy guide ↗" link pointed at no real guide.
- **Two display option toggles** (Settings → Tray tab → "Display options"):
  - **Show Codex plan badge** (default ON) — toggles the green "ChatGPT Plus" / "ChatGPT Pro" label above the Codex section.
  - **Show absolute reset time alongside countdown** (default OFF) — turns `resets in 1h 23m` into `resets in 1h 23m (18:30)`. Resets on a different date render as `MM/dd HH:mm`. The four reset labels re-format from cached raw `DateTimeOffset` values the moment the toggle flips — no API call needed.

### Changed
- **Settings "ntfy guide ↗" link points where it claims** — previously navigated to `https://ntfy.sh`, now opens `README#ntfy-guide`. (The label said "guide" but the destination was the download page.)

### Fixed
- **Popup footer no longer hides the ⚙/Quit buttons when the update-check message is long** — the footer Grid had no ColumnDefinitions, so the left and right StackPanels overlapped in the same cell. Long status text like "GitHub API rate limit (retry after HH:mm) — or download from the Releases page" pushed past the right edge and covered the ⚙ button, making it unclickable. Footer is now a 3-column Grid (`Auto / * / Auto`) with `TextWrapping="Wrap"` on the status message — long messages wrap to a second line, and the ⚙/Quit buttons stay anchored on the right.
- **Settings window now auto-anchors to bottom-right too (v1.26.0 parity)** — the popup re-anchored on `SizeChanged` since v1.26.0, but the settings window was missing the same handler. Switching tabs or language could grow the content and push the window into the taskbar. `SettingsWindow` now uses the same `SizeChanged + AnchorToTrayCorner` pattern as `UsagePopup`, so it always sits flush above the taskbar regardless of tab/language.

### Technical
- `NotificationSettings.ShowCodexPlanBadge` (default `true`), `ShowAbsoluteResetTime` (default `false`) — new persisted fields.
- `MainViewModel.FormatResetLabel` changed from `static` to instance method so it can read `ShowAbsoluteResetTime`. Four raw `DateTimeOffset?` fields (`_rawClaudeShortResetAt` etc.) added to enable on-toggle re-format without an API round-trip.
- `partial void OnShowAbsoluteResetTimeChanged` recomputes the four reset labels from raw values when the toggle flips.
<!-- /en -->

---

## [1.26.0] - 2026-05-07

<!-- ko -->
### 수정
- **Popup 이 컴팩트 → 펼침 시 작업표시줄을 침범하던 문제 수정** — v1.25.0 의 Focus + Compact Rows 모델에서 컴팩트 행을 클릭해 다른 공급자 detail 이 펼쳐지면 popup 높이가 늘어나면서 작업표시줄과 겹쳐 잘리는 현상이 있었습니다. 이제 popup 이 자체 `SizeChanged` 이벤트를 감지해 우하단 모서리 앵커를 자동 재계산합니다 — 펼침/접힘 시 popup 이 위로 자라거나 아래로 줄어 항상 작업표시줄 바로 위에 정렬됩니다.
- **`MaxHeight` 안전망 추가** — popup 최대 높이를 작업영역 높이로 자동 클램프(`SystemParameters.WorkArea.Height - 16`). 작은 모니터/공급자 4개 활성 같은 극단 케이스에서도 popup 이 화면 밖으로 밀려나지 않습니다.

### 추가
- **Codex 보조 윈도우 (secondary) 게이지 노출** — 그동안 `CodexUsageMonitor` 가 `rate_limits.secondary` 데이터까지 캡처하고 있었지만 UI 에 노출되지 않던 상태였습니다. 이제 Codex focused 시 단기 윈도우(primary, 기존) 와 장기 윈도우(secondary, 신규) 두 게이지가 Anthropic 의 5h/7d 처럼 나란히 표시됩니다. secondary 응답이 없는 플랜에서는 자동으로 숨김.
- **Codex Plan 라벨링** — 응답에 `plan_type` 이 있으면 "ChatGPT plan" 대신 "ChatGPT Plus" / "ChatGPT Pro" / "ChatGPT Team" 등 구체적인 플랜명을 표시. 사용자가 "내가 무엇 기준의 % 인지" 즉시 인식할 수 있습니다.
- **`ShortWindow` / `LongWindow` 4개 언어 라벨 추가** — Codex 처럼 윈도우 의미가 플랜별 가변일 때 사용. Anthropic 의 시간 기반 5시간/7일 라벨과는 분리.
<!-- /ko -->

<!-- en -->
### Fixed
- **Popup overlapped the taskbar when expanding from compact → focused** — In v1.25.0's Focus + Compact Rows model, clicking a compact row to expand a different provider made the popup grow taller, but its `Top` position stayed pinned, so the new content slid behind the taskbar and was clipped. The popup now hooks `SizeChanged` and re-anchors to the bottom-right corner whenever its height changes — the window grows upward or shrinks downward and always sits flush above the taskbar.
- **`MaxHeight` safety clamp** — The popup's max height is auto-clamped to the available work area (`SystemParameters.WorkArea.Height - 16`), so even on small displays with all four providers active the window can't be pushed off-screen.

### Added
- **Codex secondary-window gauge surfaced** — `CodexUsageMonitor` already captured `rate_limits.secondary` from the API/log payloads, but the data was never bound to the UI. The Codex section, when focused, now shows both a Short window (primary) and a Long window (secondary) gauge side by side — analogous to Anthropic's 5h/7d. The secondary gauge auto-hides on plans where the field isn't present.
- **Codex plan label** — When the response carries `plan_type`, the section now reads "ChatGPT Plus" / "ChatGPT Pro" / "ChatGPT Team" instead of the generic "ChatGPT plan", so the user immediately sees what tier the percentages refer to.
- **`ShortWindow` / `LongWindow` localized labels (4 languages)** added for cases where the window's semantic meaning is plan-dependent (vs Anthropic's strict 5h/7d).
<!-- /en -->

---

## [1.25.0] - 2026-05-07

<!-- ko -->
### 변경
- **Popup 레이아웃 = "Focus + Compact Rows" 모델** — 4개 에이전트가 모두 활성이어도 popup이 무한정 길어지지 않도록 한 번에 하나의 공급자만 상세 펼침. 나머지 3개는 32~40px 짜리 컴팩트 행(badge + name + 핵심 지표) 으로만 표시. 어느 행이든 클릭하면 해당 공급자로 focus 가 전환되고 즉시 펼쳐집니다.
  - **공간 효과**: 4개 활성 시 ~1150px → ~570~700px 정도로 줄어 1080p 에서도 스크롤 없이 들어옴
  - **글랜스 패턴**: 컴팩트 행에서도 핵심 % / 요청 횟수가 보임
  - **선택 영속화**: 클릭한 focus 는 `~/.claude/claude-usage-tray.json` 에 저장되어 앱 재시작 후에도 유지

### 추가
- **`NotificationSettings.FocusedProvider`** — 사용자 선택 영속화 필드. 빈 문자열은 자동 결정(Claude 우선, 비활성 시 첫 활성 공급자) 의미.
- **`MainViewModel.IsClaudeFocused / IsCodexFocused / IsGeminiFocused / IsOpenCodeFocused`** — XAML Visibility 바인딩용 부울 4개. `OnFocusedProviderChanged` partial 핸들러가 자동 동기화.
- **`EnsureValidFocusedProvider()`** — 사용자가 현재 focused 공급자를 표시 OFF 했을 때 자동으로 활성된 다른 공급자로 폴백.

### 기술
- 각 에이전트 섹션 = `<Button Style="AgentRowBtn">` (compact row, 항상 보임) + `<StackPanel Visibility="IsXxxFocused">` (detail body, focused 일 때만)
- `AgentRowBtn` 스타일: hover 시 `#1A1D2E` 배경, 라운드 8px, padding 10x8 — 클릭 가능 affordance
<!-- /ko -->

<!-- en -->
### Changed
- **Popup layout reworked into a "Focus + Compact Rows" model** — When all 4 agents are active, the popup no longer balloons. Only one provider expands its detail at a time; the other three render as 32-40 px compact rows (badge + name + key metric). Click any row to switch focus and instantly expand it.
  - **Space win**: 4 active providers go from ~1150 px → ~570-700 px — fits comfortably on 1080 p without scrolling
  - **Glance friendly**: compact rows still show the key %/request-count
  - **Persistence**: the focused provider is saved to `~/.claude/claude-usage-tray.json` and survives restart

### Added
- **`NotificationSettings.FocusedProvider`** — persisted user choice. Empty string means auto-determine (Claude first, then the first enabled provider).
- **`MainViewModel.IsClaudeFocused / IsCodexFocused / IsGeminiFocused / IsOpenCodeFocused`** — bool ObservableProperties for XAML Visibility binding. `OnFocusedProviderChanged` partial keeps them in sync.
- **`EnsureValidFocusedProvider()`** — auto-rotates focus to another enabled provider if the user disables the currently-focused one.

### Technical
- Each agent section is now `<Button Style="AgentRowBtn">` (compact row, always visible) + `<StackPanel Visibility="IsXxxFocused">` (detail body, only when focused).
- `AgentRowBtn` style: hover background `#1A1D2E`, 8 px corner radius, 10x8 padding — clear clickable affordance.
<!-- /en -->

---

## [1.24.2] - 2026-05-07

<!-- ko -->
### 수정
- **"업데이트 확인 실패" 가 원인을 가리던 문제 수정** — 기존 catch block 이 변수 없이 예외를 통째로 삼키고 있어, GitHub API 무인증 한도(60/hour/IP) 초과나 네트워크 단절 같은 서로 다른 원인이 모두 같은 일반 메시지로 표시되었습니다. 이제 원인이 4 가지 카테고리로 분류되어 각각 명확한 안내가 표시됩니다:
  - **GitHub API rate limit 초과**: 재시도 가능 시각(`X-RateLimit-Reset` / `Retry-After` 헤더 기반)을 같이 보여주며, "Releases 페이지에서 직접 다운로드" 대안 안내
  - **네트워크 도달 불가**: "인터넷 연결 확인" 안내
  - **타임아웃**: "잠시 후 재시도" 안내
  - **그 외 GitHub API 에러**: HTTP 상태 코드 + Releases 페이지 안내
- 분류되지 않은 예외도 `ex.Message` 의 80자 prefix 가 같이 표시되어 진단이 가능해집니다.

### 개선
- **HttpClient 타임아웃을 100초 → 15초로 단축** — 업데이트 확인이 멈춘 줄 알 정도의 긴 기본 타임아웃을 줄여서 사용자 체감 응답성 향상.
- **표시 시간 3초 → 5초로 연장** — 새 안내문구는 이전보다 정보량이 많아져 충분히 읽을 시간 확보.
- **`UpdateCheckException` + `UpdateCheckErrorKind` enum 신설** — 향후 다른 화면에서도 같은 분류 기반으로 라우팅 가능하도록 공개 타입으로 노출.
<!-- /ko -->

<!-- en -->
### Fixed
- **"Update check failed" was hiding the actual reason** — The previous `catch` block discarded the exception variable, so completely different causes (GitHub API unauthenticated rate limit at 60/hour/IP, network failures, transient API errors) all surfaced as the same generic message. Failures are now classified into 4 categories with specific guidance:
  - **GitHub API rate-limited**: shows the retry-after time (from `X-RateLimit-Reset` / `Retry-After` headers) plus a hint to download from the Releases page directly
  - **Network unreachable**: prompts the user to check the internet connection
  - **Timeout**: suggests retrying shortly
  - **Other GitHub API error**: shows the HTTP status code with a Releases-page fallback hint
- Unclassified exceptions now include the first 80 characters of `ex.Message` so users can self-diagnose or report meaningfully.

### Improved
- **HttpClient timeout shortened from 100 s → 15 s** — The default felt like the app was hung. Faster perceived responsiveness on update checks.
- **Failure message display time extended from 3 s → 5 s** — The new categorized notices carry more information; users need a beat longer to read them.
- **Publicly exposed `UpdateCheckException` and `UpdateCheckErrorKind`** so future surfaces can route by failure category as well.
<!-- /en -->

---

## [1.24.1] - 2026-05-07

<!-- ko -->
### 개선
- **403 `permission_error` 안에서 "신규 계정/조직 OAuth 미활성" 케이스 분리 안내** — Anthropic 응답 본문이 "currently not allowed" 패턴을 포함하면(예: "OAuth authentication is currently not allowed for this organization"), 기존의 영구 권한 부족 안내 대신 일시적 검증 게이트임을 알리는 메시지로 분기합니다. "신규 계정/플랜 검증 진행 중일 수 있으며 24시간 후에도 동일하면 워크스페이스 설정/Anthropic 지원 문의 권장" 톤. 4개 언어 모두 추가.
- **403 발생 시 backoff 6시간 → 90분으로 단축** — 신규 계정의 OAuth API 활성화는 보통 수시간~24시간 안에 풀리는 일시 게이트이므로, 6시간 backoff 는 활성화 시점을 너무 늦게 잡습니다. 90분으로 줄여서 활성화 후 평균 ~45분, 최대 90분이면 게이지가 자동 채워지도록 조정.
<!-- /ko -->

<!-- en -->
### Improved
- **403 `permission_error` now distinguishes the "new-account / org OAuth not active yet" case** — When Anthropic's response body contains the `"currently not allowed"` pattern (e.g. "OAuth authentication is currently not allowed for this organization"), the popup shows a softer note framing this as a likely temporary verification gate rather than a permanent block. Wording: "OAuth API for this organization isn't active yet — likely a new-account or plan-verification gate. If it persists past 24 hours, check workspace settings or contact Anthropic support." (4 languages).
- **403 backoff shortened from 6 hours to 90 minutes** — New-account OAuth API activation typically clears within a few hours to 24 hours, so a 6-hour backoff was too long: it would miss the activation window. 90 minutes keeps the average detection latency under ~45 minutes (max 90 min) so the gauges auto-populate soon after activation.
<!-- /en -->

---

## [1.24.0] - 2026-05-07

<!-- ko -->
### 변경
- **설정 창 4탭 구조로 재배치 — 스크롤 제거** — 기존엔 일반/트레이 카드 위에 알림/ntfy 탭이 겹쳐 있어 세로로 길어 스크롤이 발생했습니다. 이제 모든 설정이 동일한 메타포(탭) 안에 들어가며, 폭 360→400px, `MaxHeight=640`로 한 화면에 들어옵니다. 카드↔탭↔footer 가 섞여 있던 시각적 혼선이 해소됩니다.
- **ntfy 탭 압축** — 3줄짜리 단계별 가이드를 "ntfy 가이드 ↗" 단일 링크로 압축. 토픽 입력과 발송 토글, 보안 경고만 한 화면에 노출. 학습 표면이 아니라 조작 표면에 집중.
- **footer 신설** — 면책 문구를 footer 영역으로 이동하고, 우측에 **"기본값 복원"** 링크를 추가했습니다 (사용자 입력 ntfy 토픽은 보존).

### 추가
- **"저장됨 ✓" 인디케이터** — 설정 변경이 영속화되는 순간 헤더에 ✓ 가 짧게 페이드인 → 페이드아웃하여 저장 사실을 시각적으로 알립니다 (별도 저장 버튼 없는 자동 저장 모델 보강).
- **트레이 표시 기준 콤보의 비활성 항목 disable** — "표시 공급자" 체크에서 꺼진 공급자는 트레이 표시 기준 드롭다운에서 자동으로 흐려집니다(클릭 불가). 현재 트레이 모드가 disable 상태가 되면 자동(Auto)으로 폴백.
<!-- /ko -->

<!-- en -->
### Changed
- **Settings window restructured into 4 tabs — scroll removed** — Previously the General / Tray cards stacked above the Alerts / ntfy tabs forced the window to scroll. Everything now lives inside the same tab metaphor; width 360→400px with `MaxHeight=640` keeps every tab on a single screen. The earlier mix of cards / tabs / footer is gone.
- **ntfy tab compacted** — The three-line step-by-step guide is replaced by a single "ntfy guide ↗" link. The tab now focuses on the topic input, send toggle, and security warning — operating surface, not teaching surface.
- **Footer added** — The disclaimer moves to a real footer, and a **"Reset defaults"** link sits on the right (user-entered ntfy topic is preserved).

### Added
- **"Saved ✓" indicator** — Whenever a setting change is persisted, a green ✓ briefly fades in/out next to the header. Reinforces the auto-save model (no explicit save button).
- **Tray-mode dropdown items disabled when their provider is hidden** — Providers unchecked under "Visible providers" are now greyed out (and unclickable) in the "Tray display mode" dropdown. If the currently-selected mode becomes disabled, it falls back to Auto automatically.
<!-- /en -->

---

## [1.23.0] - 2026-05-07

<!-- ko -->
### 추가
- **비-Claude 공급자에 4타일 "오늘의 토큰" 패널 추가** — Codex / Gemini CLI / OpenCode 섹션도 Claude와 동일한 입력 / 출력 / 캐시 읽기 / 캐시 쓰기 4타일 그리드를 표시합니다. 각 공급자가 캐시 쓰기 개념을 지원하지 않는 경우(Codex, Gemini)는 해당 타일에 "—"를 표시합니다.
- **Gemini CLI 요청 횟수 / OpenCode 요청 횟수를 섹션 헤더 옆 인라인으로 표시** — 4타일 영역을 토큰 데이터에 집중시키고 카운터는 메타 정보로 분리.

### 수정
- **Gemini CLI 파서 전면 재작성** — 이전 파서는 `tokens.output` 만 읽고 시간대별 집계를 파일 mtime으로 잘못 계산했습니다. 새 파서는 실제 Gemini CLI v3 로그 스키마(`type:"gemini"` 라인 + 메시지 단위 `timestamp` + `tokens.{input,output,cached,thoughts,tool}`)를 정확히 파싱하여 입력 / 출력 / 캐시 읽기 토큰을 모두 집계하고, 시간대별 차트도 메시지 timestamp 기준으로 정확하게 표시합니다.
- **Codex / Gemini / OpenCode 의 7일 history 가 쌓이지 않던 문제 수정** — 기존에는 Claude 만 `HistoryService.RecordToday()` 를 호출하고 다른 공급자는 누락되어 있었습니다. 이제 모든 공급자가 자기 scope에 자동으로 일별 history를 기록합니다 (provider별 별도 JSON 파일).

### 개선
- **`HistoryService` multi-scope 구조로 리팩터링** — 4개 공급자가 병렬 refresh 시 각자 자기 scope 에 안전하게 기록할 수 있도록 내부 저장소를 다중 scope dict 로 확장. 활성 scope(차트 바인딩이 보는 곳) 와 무관하게 임의 scope 에 기록 가능. 기존 공개 메서드(`SetScope`, `RecordToday`, `GetLast`, `GetRecentMaxTotalTokens`)는 호환성 유지를 위해 그대로 두고 scope-explicit 오버로드를 추가.
- **Gemini / OpenCode 트레이 게이지 비율을 자기 공급자 history 기준으로 계산** — 이전엔 활성 scope(주로 Claude)의 7일 최대값을 분모로 써서 비율이 낮게 표시되던 문제 해결.

### 테스트
- **Gemini 파서 단위 테스트 추가** — 실제 Gemini CLI 로그 스키마에 맞춘 합성 픽스처로 4가지 시나리오(전 토큰 합산, 사용자 라인/과거 라인/손상 JSON 무시, 오늘 데이터 없음, 메시지 timestamp 기반 hourly bucketing) 검증.
<!-- /ko -->

<!-- en -->
### Added
- **4-tile "Today's tokens" panel for non-Claude providers** — Codex / Gemini CLI / OpenCode sections now mirror Claude's grid with input / output / cache-read / cache-write tiles. Tiles show "—" where a provider has no concept of that token type (e.g. Codex and Gemini have no cache-write).
- **Gemini / OpenCode request counts moved to inline meta beside the section header**, freeing the 4-tile area for token data.

### Fixed
- **Full rewrite of the Gemini CLI parser** — The old parser only read `tokens.output` and bucketed hourly by file mtime (very wrong for long sessions). The new parser walks the real Gemini CLI v3 schema (`type:"gemini"` lines + per-message `timestamp` + `tokens.{input,output,cached,thoughts,tool}`) and aggregates input / output / cache-read tokens accurately, with hourly bucketing driven by message timestamps.
- **7-day history was never recorded for Codex / Gemini / OpenCode** — Only the Claude refresh path called `HistoryService.RecordToday()`. Each provider now records into its own scope automatically, so the per-provider history JSON files actually accumulate over time.

### Improved
- **`HistoryService` refactored to a multi-scope store** so the four parallel `Refresh*Async` methods can each write into their own provider scope without contention. The active scope (chart binding) is decoupled from per-provider records. Existing public methods are preserved verbatim; new scope-explicit overloads are additive.
- **Gemini / OpenCode tray gauge percentages now use each provider's own 7-day max** as the denominator, instead of the active scope's max (usually Claude's), which previously produced misleadingly low percentages.

### Tests
- **Added unit tests for the Gemini parser**, with synthetic fixtures that match the real Gemini CLI schema. Covers all-token aggregation, ignoring user / past-day / malformed JSON lines, no-usage-today fallback, and message-timestamp-driven hourly bucketing.
<!-- /en -->

---

## [1.22.5] - 2026-05-07

<!-- ko -->
### 수정
- **업데이트 팝업의 스크롤바가 윈도우 기본 회색으로 노출되던 문제 수정** — 다크 ScrollBar 스타일이 SettingsWindow에만 로컬로 정의되어 있어 UpdateDialog는 윈도우 기본 스크롤바가 그대로 보였습니다. 다크 ScrollBar 스타일을 `App.xaml`로 승격해 앱 전역 implicit 스타일로 적용했습니다.
- **업데이트 팝업의 텍스트 캐럿/선택 색상 테마 일치** — 릴리즈 노트 RichTextBox의 캐럿(`#A78BFA`)과 텍스트 선택(`#8B5CF6`)이 다크 보라톤으로 통일됩니다. 릴리즈 노트 본문에 포함될 수 있는 하이퍼링크도 같은 보라톤(hover 시 밝게)으로 표시됩니다.
- **트레이 팝업 새로고침 버튼 툴팁이 윈도우 기본(흰 배경)으로 노출되던 문제 수정** — `App.xaml`에 다크 ToolTip 전역 implicit 스타일(`#1A1D2E` 배경, `#F1F5F9` 글자, `#2D2F45` 테두리, 라운드 6px)을 추가해 모든 ToolTip이 다크 톤으로 일관 표시됩니다.

### 개선
- **다크 ScrollBar/ToolTip 스타일 일원화** — SettingsWindow에 중복 정의되어 있던 ScrollBar/Thumb 스타일을 제거하고 `App.xaml`의 전역 정의 한 곳에서 관리합니다. 향후 추가되는 윈도우/팝업도 자동으로 다크 테마를 따르게 됩니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Update popup scrollbar showed Windows default light-gray** — The dark `ScrollBar` style was scoped locally to `SettingsWindow.xaml`, so `UpdateDialog.xaml` fell through to the OS default chrome. The style is now promoted to `App.xaml` as an application-wide implicit style.
- **Update popup text caret / selection now match the dark theme** — The release-notes `RichTextBox` now uses the purple caret (`#A78BFA`) and selection (`#8B5CF6`) tones consistent with the rest of the app. Any hyperlinks rendered inside the release notes are themed with the same purple (lighter on hover).
- **Tray popup refresh-button tooltip showed Windows default white** — A dark `ToolTip` implicit style is added to `App.xaml` (`#1A1D2E` background, `#F1F5F9` foreground, `#2D2F45` border, 6px rounded), so every tooltip across the app stays on-theme.

### Improved
- **Unified dark scrollbar / tooltip styling** — The duplicated `ScrollBar`/`Thumb` styles previously living inside `SettingsWindow.xaml` are removed. There is now a single source of truth in `App.xaml`, and any new window/popup picks up the dark theme automatically.
<!-- /en -->

---

## [1.22.4] - 2026-05-07

<!-- ko -->
### 수정
- **첫 429 응답에서 빨간 에러 박스가 뜨던 잔존 버그 수정** — v1.22.3의 쿨다운 분기는 호출 "전" 상태(`skipApi`)로 판정하다 보니 429를 받은 그 호출에서는 항상 빨간 박스로 떨어지고, 다음 새로고침부터만 회색 안내가 나왔습니다. 이제 호출 "후" 갱신된 `_apiRetryAfter` 기준으로 판정해 **첫 429부터 즉시** 회색 톤 "API 응답 대기 중 — HH:MM 자동 재시도"로 일관 표시됩니다.
- **`Retry-After` 헤더 누락 케이스 보강** — 서버가 429를 돌려주면서 `Retry-After`를 안 주거나 파싱 실패한 경우, 앱이 backoff를 못 걸어 같은 429를 2분마다 다시 두드리던 문제를 수정했습니다. 이제 헤더가 없어도 **기본 5분 backoff**가 자동 적용됩니다.

### 개선
- **403 `permission_error` 전용 안내 추가 (4개 언어)** — 토큰 스코프가 부족해 사용량 API 접근이 막힌 계정의 경우, 빨간 raw JSON 대신 친절한 회색 안내문구로 대체합니다 (예: "이 계정의 OAuth 토큰에는 사용량 API 권한이 없습니다 — 5h/7d 게이지는 표시되지 않으며, 로컬 토큰 집계는 정상 동작합니다"). 동일 응답이 반복되지 않도록 **6시간 backoff**도 함께 적용해 부수적으로 IP-기반 429에 걸리는 악순환을 차단합니다.
- **에러 메시지 truncate 80자 → 200자 확장** — Anthropic 응답 본문이 잘려서 진단이 어려웠던 케이스 대응. 이제 `permission_error` 같은 메시지가 한눈에 들어옵니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **First-429 still showed the red error box** — The cooldown branch added in v1.22.3 was evaluated *before* the API call, so the very call that received the 429 always landed in the red branch and only subsequent refreshes were softened. The decision is now based on the *post-call* `_apiRetryAfter`, so even the first 429 routes immediately to the soft gray "Waiting for API — auto retry at HH:MM" note.
- **Missing `Retry-After` header case** — When the 429 response came back without (or with an unparseable) `Retry-After`, no backoff was applied and the app kept hammering the endpoint every 2 minutes. A **default 5-minute backoff** is now applied as a fallback.

### Improved
- **Dedicated 403 `permission_error` notice (4 languages)** — Accounts whose OAuth tokens lack the usage-API scope no longer see a red raw JSON dump. Instead a friendly gray note explains the situation (e.g. "This account's OAuth token lacks permission for the usage API — 5h/7d gauges will not appear, but local token aggregation continues to work."). A **6-hour backoff** is also applied so the same 403 isn't re-hammered every 2 minutes (this also stops the secondary IP-based 429 it used to trigger).
- **Error message truncate raised 80 → 200 chars** — Anthropic error bodies were previously cut off mid-message, hiding key diagnostic info such as `permission_error` codes. The full short-message tail is now visible.
<!-- /en -->

---

## [1.22.3] - 2026-05-07

<!-- ko -->
### 수정
- **공급자별 "오늘 사용 기록 없음" 메시지 중복 표시 제거** — Codex / Gemini CLI / OpenCode 섹션에서 회색 placeholder 안내문구와 동일한 내용이 빨간색 에러 텍스트로 한 번 더 표시되던 문제를 수정했습니다. "오늘 사용 기록 없음"은 정보성 상태로 분류하여 placeholder만 노출되도록 했습니다.
- **Windows 10 환경의 빈 Error Panel(연한 주황색 박스) 표시 수정** — `HasError=true`이지만 `ErrorMessage`가 비어 있을 때 상단에 빈 박스가 그려지던 문제를 수정했습니다. 이제 표시할 메시지가 없으면 패널 자체가 렌더링되지 않습니다.

### 개선
- **Claude API 일시 제한(쿨다운) 표시 톤 다운** — Anthropic 사용량 API가 429를 돌려주는 동안에는 빨간 에러 박스 대신 "API 응답 대기 중 — HH:MM에 자동 재시도" 형식의 회색 안내만 표시합니다. 캐시된 사용량 수치는 그대로 유지되어 새 계정/계정 전환 직후 화면이 과도하게 경고처럼 보이지 않습니다.
<!-- /ko -->

<!-- en -->
### Fixed
- **Removed duplicate "no usage today" messages** — In the Codex / Gemini CLI / OpenCode sections, the same notice was being shown twice (once as a gray placeholder, once as a red error). "No usage today" is now treated as informational and only the placeholder is shown.
- **Empty Error Panel artifact on Windows 10** — When `HasError=true` but `ErrorMessage` was empty, an empty pinkish-orange box could appear above the API quota section under WPF transparency on Windows 10. The panel is now bound to the message string and stays collapsed when there is nothing to show.

### Improved
- **Softer Claude API cooldown indicator** — While the Anthropic usage endpoint is throttling (HTTP 429), the popup no longer raises a red error box. It shows a subdued gray note "Waiting for API — auto retry at HH:MM" and keeps the last known usage figures so the screen stays informative right after a fresh login or account switch.
<!-- /en -->

---

## [1.22.2] - 2026-05-04

<!-- ko -->
### 수정
- **SQLite 네이티브 라이브러리 번들 추가** — `SQLitePCLRaw.bundle_e_sqlite3` 패키지를 명시적으로 추가하고, `IncludeNativeLibrariesForSelfExtract=true` 설정으로 단일 실행 파일에 네이티브 라이브러리가 포함되도록 수정했습니다.
- **앱 시작 시 SQLite 초기화** — `App.OnStartup`에서 `SQLitePCL.Batteries.Init()`를 호출하여 OpenCode DB 접근 전 SQLitePCLRaw가 초기화되도록 수정했습니다.
- **예외 처리에서 UI 상태 갱신 누락 수정** — 각 공급자(Claude, Codex, Gemini, OpenCode)의 데이터 갱신 중 예외 발생 시 `UpdateOverallStatus()`가 호출되지 않아 Error Panel이 잘못 표시되던 문제를 수정했습니다.
<!-- /ko -->

---

## [1.22.1] - 2026-05-04

<!-- ko -->
### 수정
- **SQLite 초기화 오류 수정** — `Microsoft.Data.Sqlite.Core`를 `Microsoft.Data.Sqlite`로 변경하여 SQLitePCLRaw 번들이 자동으로 포함되도록 수정했습니다. 이제 OpenCode DB 접근 시 "You need to call SQLitePCL.raw.SetProvider()" 오류가 발생하지 않습니다.
- **Error Panel 잔여 표시 버그 수정** — SQLite 오류로 인해 상단에 표시되던 어두운 네모(Error Panel)가 더 이상 나타나지 않습니다.
<!-- /ko -->

---

## [1.22.0] - 2026-05-04

<!-- ko -->
### 수정
- **Extra Usage 인디케이터 표시 버그 수정** — 사용량이 0이거나 특정 공급자가 비활성화된 경우에도 노란색 인디케이터가 잘못 표시되는 문제를 수정했습니다. 이제 Extra Usage 섹션이 `ExtraUsageEnabled` 또는 `IsExtraOnlyMode` 상태일 때만 표시되고, 사용량이 0일 때는 퍼센트 텍스트와 인디케이터가 숨겨집니다.
<!-- /ko -->

---

## [1.21.12] - 2026-04-30

<!-- ko -->
### 기능 추가
- **공급자별 표시 여부 수동 설정** — 이제 설정 화면에서 각 에이전트(Claude, Codex, Gemini, OpenCode)를 개별적으로 켜거나 끌 수 있습니다. 사용하지 않는 에이전트는 트레이와 팝업에서 완전히 제외할 수 있습니다.
### 개선
- **자동 모드 정교화** — '자동' 트레이 표시 모드가 사용자가 수동으로 활성화한 에이전트 중에서만 사용량을 감지하여 작동하도록 개선되었습니다.
<!-- /ko -->

<!-- en -->
### Added
- **Manual Provider Visibility Control** — You can now individually enable or disable each AI agent (Claude, Codex, Gemini, OpenCode) in the Settings window. Unchecked agents will be hidden from the tray and popup.
### Improved
- **Refined 'Auto' Mode** — The "Automatic" tray display logic now only considers agents that have been manually enabled by the user.
<!-- /en -->

---

## [1.21.11] - 2026-04-30

<!-- ko -->
### 개선
- **사용량 없음 UI 일관성 강화** — 모든 공급자(Claude 포함)가 오늘 사용량이 없을 때 게이지와 통계를 그대로 유지하면서 하단에 "오늘 기록된 사용량이 없습니다"라는 안내를 일관되게 표시하도록 수정했습니다.
- **포인터 문서 구조 확립** — `GEMINI.md`를 `AGENTS.md`로 연결되는 포인터로 설정하여 지침 관리 체계를 단일화했습니다.
<!-- /ko -->
